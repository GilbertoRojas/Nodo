using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// El cerebro de la historia. Carga un nivel desde Levels.All, lee la entrada, mueve a Sil y a los ecos,
// reinicia al morir (sin recargar nada, por eso es instantáneo), detecta la meta, guarda el progreso
// y muestra la tarjeta de cierre. También maneja el modo A ciegas y la secuencia final.
public class GameController : MonoBehaviour
{
    NodoApp app;
    Camera cam;
    FieldRenderer field;
    PlayerController player;
    RectTransform ui;

    LevelDef level;
    int levelIndex;
    bool blindRequested;
    Transform levelRoot;
    readonly List<SpeakerController> speakers = new List<SpeakerController>();
    readonly List<EcoController> ecos = new List<EcoController>();
    readonly List<WallView> walls = new List<WallView>();
    ExitView exitView;
    MotorView motorView;
    SpeakerController selected;
    readonly PlayTracker tracker = new PlayTracker();

    double clock;
    float levelTime;
    int restarts;
    bool paused, completed, ending;
    float silentTimer;
    float masterSmooth;

    // A ciegas
    bool blind;
    float blindShow;
    int peeks;

    // Interfaz
    Text hudTitle, hudInfo, hint, bigTitle, peekLabel;
    Text silenceLabel;           // solo en el nivel 8: cuánto de la sala ya está en silencio
    const float SilenceToWin = 0.92f;
    Image flash;
    TuningPanel tuning;
    GameObject pausePanel, summaryPanel;
    Button peekButton;
    CanvasGroup hintGroup, titleGroup;
    float hintTimer, titleTimer, flashTimer;

    public static GameController Create(NodoApp app, Transform root, RectTransform ui, int levelIndex, bool blind)
    {
        var go = new GameObject("Historia");
        go.transform.SetParent(root, false);
        var g = go.AddComponent<GameController>();
        g.Init(app, ui, levelIndex, blind);
        return g;
    }

    void Init(NodoApp a, RectTransform uiRoot, int index, bool blindMode)
    {
        app = a;
        cam = a.Cam;
        ui = uiRoot;
        blindRequested = blindMode;

        var f = new GameObject("Campo");
        f.transform.SetParent(transform, false);
        f.AddComponent<SpriteRenderer>();
        field = f.AddComponent<FieldRenderer>();

        var p = new GameObject("Sil");
        p.transform.SetParent(transform, false);
        player = p.AddComponent<PlayerController>();
        player.Died += OnDied;

        PointerService.RightHalfOnly = app.IsTouch;
        PointerService.Reset();
        PointerService.Claims = TouchHitsSpeaker;
        if (app.IsTouch) FloatingJoystick.Create(ui);

        BuildUI();
        LoadLevel(index);
    }

    // ===================== Niveles =====================

    public void LoadLevel(int index)
    {
        if (levelRoot != null) Destroy(levelRoot.gameObject);
        speakers.Clear();
        ecos.Clear();
        walls.Clear();
        levelIndex = index;
        level = Levels.All[index];

        levelRoot = new GameObject("Nivel " + (index + 1)).transform;
        levelRoot.SetParent(transform, false);

        foreach (WallDef w in level.Walls) walls.Add(WallView.Create(levelRoot, w));
        for (int i = 0; i < level.Speakers.Length; i++)
        {
            SpeakerController s = SpeakerController.Create(levelRoot, level.Speakers[i], "Bocina " + (i + 1));
            s.Configure(level.AllowMove, level.AllowTune, level.AllowPhase);
            s.Adjusted += OnAdjusted;
            speakers.Add(s);
        }
        foreach (EcoDef e in level.Ecos)
        {
            EcoController eco = EcoController.Create(levelRoot, e, level.Walls);
            eco.Vanished = OnEcoVanished;
            ecos.Add(eco);
        }
        if (!level.WinBySilence) exitView = ExitView.Create(levelRoot, level.ExitX, level.ExitY);
        else exitView = null;
        motorView = level.MotorVisible ? MotorView.Create(levelRoot, level.MotorX, level.MotorY) : null;

        field.Field.SetEmitterCount(speakers.Count + 1);
        player.SetWalls(level.Walls);
        player.Place(new Vector2(level.SpawnX, level.SpawnY));

        clock = 0.0;
        levelTime = 0f;
        restarts = 0;
        selected = null;
        completed = false;
        ending = false;
        paused = false;
        silentTimer = 0f;
        peeks = 0;
        tracker.StartAttempt();

        blind = blindRequested && SaveSystem.IsCleared(index);
        blindShow = blind ? 3f : 0f;
        foreach (WallView w in walls) w.SetBright(blind);
        if (peekButton != null) peekButton.gameObject.SetActive(blind);

        if (summaryPanel != null) Destroy(summaryPanel);
        if (pausePanel != null) pausePanel.SetActive(false);

        hudTitle.text = "Nivel " + (index + 1) + " · " + level.Title + (blind ? "  ·  A ciegas" : "");
        if (silenceLabel != null) silenceLabel.gameObject.SetActive(level.WinBySilence);
        ShowBigTitle((index + 1) + ". " + level.Title);
        ShowHint(HintFor(index));
        UpdateHud();
    }

    string HintFor(int i)
    {
        bool touch = app.IsTouch;
        switch (i)
        {
            case 0: return touch ? "Arrastra el pulgar izquierdo para moverte. Camina por el verde."
                                 : "Muévete con WASD o las flechas. Camina por el verde.";
            case 1: return "En lo naranja se llena tu barra. Cruza rápido y descansa en el verde.";
            case 2: return "El verde oscuro también te cuida, pero ahí caminas más lento.";
            case 3: return touch ? "Toca una bocina y arrástrala por su riel. El otro pulgar mueve a Sil."
                                 : "Arrastra la bocina por su riel con el ratón.";
            case 4: return touch ? "Toca una bocina y elige su tono en los botones de abajo."
                                 : "Haz clic en una bocina y cambia su tono con las teclas 1 a 4.";
            case 5: return touch ? "Las flechas de abajo cambian el desfase sin mover la bocina."
                                 : "Q y E cambian el desfase sin mover la bocina.";
            case 6: return "Cuando los tonos no coinciden, el piso late. Espera tu ventana.";
            case 7: return "Calla al motor: pon una bocina encima de él, con su mismo tono y el desfase contrario (180°).";
        }
        return "";
    }

    // ===================== Ciclo =====================

    void Update()
    {
        if (level == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (Input.GetKeyDown(KeyCode.Escape) && !completed) SetPaused(!paused);
        bool running = !paused && !completed;
        if (running) { clock += dt; levelTime += dt; tracker.Tick(dt); }

        if (running)
        {
            if (Input.GetKeyDown(KeyCode.R)) Restart(true);
            HandleSelection();
        }

        WaveField f = field.Field;
        f.SetEmitter(0, level.MotorState);
        for (int i = 0; i < speakers.Count; i++) f.SetEmitter(i + 1, speakers[i].State);

        if (running) player.Tick(MoveInput.Read(), f, clock, dt, level.DamageScale);

        UpdateBlind(dt);
        field.Redraw(clock);

        if (running)
            foreach (EcoController e in ecos) e.Tick(player, f, clock, dt);

        CheckWin(f, dt);
        UpdateAudio(dt);
        UpdateUi(dt);
    }

    // Verdadero si el toque cae cerca de una bocina que se puede usar. Así se pueden tocar
    // las bocinas del lado izquierdo aunque ahí viva el joystick.
    bool TouchHitsSpeaker(Vector2 screen)
    {
        if (cam == null || completed) return false;
        Vector2 world = cam.ScreenToWorldPoint(screen);
        foreach (SpeakerController s in speakers)
            if (s != null && s.IsInteractive && Vector2.Distance(world, s.transform.position) < 1.3f) return true;
        return false;
    }

    void HandleSelection()
    {
        PointerService.Pointer p = PointerService.Read();
        Vector2 world = cam.ScreenToWorldPoint(p.Screen);
        if (p.Down && !p.StartedOverUI)
        {
            SpeakerController pick = null;
            float best = app.IsTouch ? 1.3f : 0.9f;
            foreach (SpeakerController s in speakers)
            {
                if (!s.IsInteractive) continue;
                float d = Vector2.Distance(world, s.transform.position);
                if (d < best) { best = d; pick = s; }
            }
            Select(pick);
            if (selected != null && selected.CanMove)
            {
                selected.BeginDrag();
                if (Sfx.I != null) Sfx.I.Drag();
            }
        }
        if (selected != null)
        {
            if (p.Held && selected.Dragging) selected.DragTo(world);
            if (p.Up) selected.EndDrag();
            if (Input.GetKeyDown(KeyCode.Alpha1)) selected.SetHarmonic(1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) selected.SetHarmonic(2);
            if (Input.GetKeyDown(KeyCode.Alpha3)) selected.SetHarmonic(3);
            if (Input.GetKeyDown(KeyCode.Alpha4)) selected.SetHarmonic(4);
            if (Input.GetKeyDown(KeyCode.Q)) selected.ChangePhase(-1);
            if (Input.GetKeyDown(KeyCode.E)) selected.ChangePhase(1);
        }
        // con el teclado, Tab cambia de bocina
        if (Input.GetKeyDown(KeyCode.Tab)) CycleSelection();
    }

    void CycleSelection()
    {
        var list = speakers.FindAll(s => s.CanTune || s.CanPhase);
        if (list.Count == 0) return;
        int i = selected == null ? -1 : list.IndexOf(selected);
        Select(list[(i + 1) % list.Count]);
    }

    void Select(SpeakerController s)
    {
        if (selected != null && selected != s) selected.EndDrag();
        selected = s;
        foreach (SpeakerController sp in speakers) sp.SetSelected(sp == selected);
        tuning.Show(completed ? null : selected);
    }

    void OnAdjusted(SpeakerController s, string kind)
    {
        tracker.Count();
        if (kind != "mover" && Sfx.I != null) Sfx.I.Click();
        UpdateHud();
    }

    void OnDied()
    {
        FxBurst.Spawn(player.transform.position, FieldRenderer.NoiseColor, 16, 3.5f);
        Restart(false);
    }

    void OnEcoVanished(EcoController e, bool burst)
    {
        FxBurst.Spawn(e.transform.position, burst ? UIKit.Orange : new Color(1f, 1f, 1f, 0.6f), burst ? 18 : 8, burst ? 4f : 1.5f);
        if (burst && Sfx.I != null) Sfx.I.EcoBurst();
    }

    public void Restart(bool manual)
    {
        if (completed) return;
        restarts++;
        clock = 0.0; // el latido arranca igual en cada intento
        silentTimer = 0f;
        player.ResetState();
        foreach (SpeakerController s in speakers) s.ResetState();
        foreach (EcoController e in ecos) e.ResetState();
        Select(null);
        tracker.StartAttempt();
        flashTimer = 0.25f;
        if (blind) blindShow = Mathf.Max(blindShow, 1.5f);
        UpdateHud();
    }

    void CheckWin(WaveField f, float dt)
    {
        if (completed || player.IsDead) return;
        if (level.WinBySilence)
        {
            if (motorView != null) motorView.Calm = Mathf.Clamp01(f.SilentRatio());
            float ratio = f.SilentRatio();
            if (silenceLabel != null)
            {
                silenceLabel.text = "Silencio " + Mathf.RoundToInt(ratio * 100f) + " %   ·   meta " + Mathf.RoundToInt(SilenceToWin * 100f) + " %";
                silenceLabel.color = ratio >= SilenceToWin ? UIKit.Yellow : UIKit.Bone;
            }
            silentTimer = ratio >= SilenceToWin ? silentTimer + dt : 0f;
            if (silentTimer >= 1f) Complete();
            return;
        }
        Vector2 ex = new Vector2(level.ExitX, level.ExitY);
        bool open = f.SampleAt(ex.x, ex.y, clock) < f.Settings.EdgeMax;
        if (exitView != null) exitView.Open = open;
        bool close = Vector2.Distance(player.transform.position, ex) < 0.45f;
        if (close && open && !paused) Complete();
    }

    void Complete()
    {
        completed = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate(); // un toque en la mano al ganar
#endif
        Select(null);
        int seals = Seals.Compute(restarts, tracker.Adjustments, level.ParAdjustments, levelTime, level.ParTime);
        float prevBest = SaveSystem.Data.bestTime[levelIndex];
        bool first = SaveSystem.CompleteLevel(levelIndex, levelTime, restarts == 0, seals, level.Skills);
        bool blindOk = false;
        if (blind)
        {
            SaveSystem.CompleteBlind(levelIndex, peeks);
            blindOk = peeks <= 1;
        }
        if (level.WinBySilence) { StartEnding(first); return; }
        ShowSummary(seals, first, prevBest, blindOk);
    }

    void UpdateBlind(float dt)
    {
        if (!blind) { field.Visibility = 1f; return; }
        blindShow = Mathf.Max(0f, blindShow - dt);
        float target = blindShow > 0f ? 1f : 0f;
        field.Visibility = Mathf.MoveTowards(field.Visibility, target, dt * 2.5f);
        if (completed) field.Visibility = 1f;
    }

    public void Peek()
    {
        if (!blind || completed) return;
        peeks++;
        blindShow = 1.2f;
        peekLabel.text = peeks.ToString();
    }

    // Si llega una llamada o se sale de la app a mitad del nivel, se pausa sola.
    void OnApplicationPause(bool appPaused)
    {
        if (appPaused && level != null && !completed && !ending && pausePanel != null) SetPaused(true);
    }

    public void SetPaused(bool value)
    {
        paused = value;
        if (paused) Select(null);
        pausePanel.SetActive(paused);
    }

    void UpdateAudio(float dt)
    {
        NodoSynth synth = app.Synth;
        float target = (paused || completed) ? 0f : player.LocalEnvelope * player.LocalEnvelope;
        if (ending) target = 0f;
        masterSmooth = Mathf.MoveTowards(masterSmooth, target, (ending ? 3f : 4f) * dt);
        synth.SetMaster(masterSmooth);
        synth.SetCount(speakers.Count + 1);
        synth.SetVoice(0, 110f * level.MotorHarmonic, level.MotorAmplitude);
        for (int i = 0; i < speakers.Count; i++)
            synth.SetVoice(i + 1, 110f * speakers[i].Harmonic, speakers[i].Amplitude);
        // el pitido de aguante (S3) sube de tono conforme se llena la barra
        float en = player.Endurance;
        synth.SetAlarm(400f + 800f * en, en > 0.05f && !completed && !paused ? en : 0f);

        if (Sfx.I != null)
        {
            Sfx.I.Steps(!paused && !completed && player.Band == FieldBand.Node && player.Speed > 0.6f, dt);
            float close = 0f;
            foreach (EcoController e in ecos)
            {
                if (!e.Alive) continue;
                float d = Vector2.Distance(e.transform.position, player.transform.position);
                close = Mathf.Max(close, 1f - d / 5f);
            }
            Sfx.I.EcoNear(paused || completed ? 0f : close);
        }
    }

    // ===================== Final =====================

    void StartEnding(bool first)
    {
        ending = true;
        app.Synth.Silence();
        if (Sfx.I != null) Sfx.I.EcoNear(0f);
        // el silencio es el premio: tres segundos sin nada, después los créditos
        UiTween.Run(gameObject, 3f, k => { }, () =>
        {
            app.ShowCredits(true, first);
        });
    }

    // ===================== Interfaz =====================

    void BuildUI()
    {
        // HUD arriba
        hudTitle = UIKit.Label(ui, "", 30, UIKit.Muted, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(380f, -36f), new Vector2(700f, 50f));
        hudInfo = UIKit.Label(ui, "", 28, UIKit.Bone, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(380f, -76f), new Vector2(700f, 44f));

        UIKit.IconButton(ui, Res.Sprite("UI/ui_repetir"), null, 0, () => { if (!completed && !paused) Restart(true); },
                         new Vector2(1f, 1f), new Vector2(-150f, -56f), 76f);
        Button pause = UIKit.TextButton(ui, "II", 52, () => SetPaused(!paused), new Vector2(1f, 1f), new Vector2(-56f, -56f), new Vector2(90f, 90f));
        pause.GetComponent<Text>().fontStyle = FontStyle.Bold;

        peekButton = UIKit.IconButton(ui, Res.Sprite("UI/ui_ojo"), null, 0, Peek, new Vector2(1f, 1f), new Vector2(-250f, -56f), 76f);
        peekLabel = UIKit.Label(peekButton.transform, "0", 26, UIKit.Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, -16f), new Vector2(80f, 30f));
        peekButton.gameObject.SetActive(false);

        // título grande y pista de controles
        bigTitle = UIKit.Label(ui, "", 76, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1600f, 120f));
        bigTitle.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
        titleGroup = UIKit.Group(bigTitle.gameObject);
        hint = UIKit.Label(ui, "", 32, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(1500f, 60f));
        hint.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        hintGroup = UIKit.Group(hint.gameObject);

        tuning = TuningPanel.Create(ui);

        silenceLabel = UIKit.Label(ui, "", 34, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(760f, 50f));
        silenceLabel.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        silenceLabel.gameObject.SetActive(false);

        // destello de pantalla al morir, no bloquea los toques
        flash = UIKit.Image(ui, "Destello", null, new Color(UIKit.Orange.r, UIKit.Orange.g, UIKit.Orange.b, 0f));
        UIKit.Stretch(flash.rectTransform);

        BuildPause();
    }

    void BuildPause()
    {
        RectTransform root = UIKit.Node(ui, "Pausa");
        UIKit.Stretch(root);
        UIKit.Backdrop(root, new Color(0f, 0f, 0f, 0.7f));
        UIKit.Label(root, "Pausa", 70, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(800f, 100f));
        UIKit.TextButton(root, "Continuar", 52, () => SetPaused(false), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(600f, 80f));
        UIKit.TextButton(root, "Reiniciar", 52, () => { SetPaused(false); Restart(true); }, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(600f, 80f));
        UIKit.TextButton(root, "Elegir nivel", 52, () => app.ShowLevelSelect(), new Vector2(0.5f, 0.5f), new Vector2(0f, -130f), new Vector2(600f, 80f));
        UIKit.TextButton(root, "Salir al menú", 52, () => app.ShowMenu(), new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(600f, 80f));
        pausePanel = root.gameObject;
        pausePanel.SetActive(false);
    }

    void ShowBigTitle(string text)
    {
        bigTitle.text = text;
        titleTimer = 2.5f;
    }

    void ShowHint(string text)
    {
        hint.text = text;
        hintTimer = string.IsNullOrEmpty(text) ? 0f : 7f;
    }

    void UpdateHud()
    {
        if (level == null) return;
        string info;
        if (level.ParAdjustments >= 0) info = "Ajustes " + tracker.Adjustments + "  ·  meta " + level.ParAdjustments;
        else info = "Meta " + level.ParTime.ToString("0") + " s";
        if (restarts > 0) info += "  ·  reinicios " + restarts;
        hudInfo.text = info;
    }

    void UpdateUi(float dt)
    {
        titleTimer = Mathf.Max(0f, titleTimer - dt);
        titleGroup.alpha = Mathf.Clamp01(titleTimer / 0.6f) * Mathf.Clamp01((2.5f - titleTimer) / 0.3f + 0.01f);
        hintTimer = Mathf.Max(0f, hintTimer - dt);
        hintGroup.alpha = Mathf.Clamp01(hintTimer / 0.8f);
        flashTimer = Mathf.Max(0f, flashTimer - dt);
        Color c = flash.color;
        c.a = 0.45f * (flashTimer / 0.25f);
        flash.color = c;
        if (level.ParAdjustments < 0 && !completed)
            hudInfo.text = "Tiempo " + levelTime.ToString("0.0") + " s  ·  meta " + level.ParTime.ToString("0") + " s" +
                           (restarts > 0 ? "  ·  reinicios " + restarts : "");
    }

    void ShowSummary(int seals, bool first, float prevBest, bool blindOk)
    {
        tuning.Show(null);
        RectTransform root = UIKit.Node(ui, "Resumen");
        UIKit.Stretch(root);
        summaryPanel = root.gameObject;
        UIKit.Backdrop(root, new Color(0f, 0f, 0f, 0.55f));
        Image panel = UIKit.PanelBox(root, "Tarjeta", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 760f));
        Transform p = panel.transform;

        UIKit.Label(p, "Nivel " + (levelIndex + 1) + " · " + level.Title, 52, UIKit.Bone, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 70f));

        // los tres sellos, aparecen uno por uno con un rebote
        for (int i = 0; i < 3; i++)
        {
            bool on = Seals.Has(seals, i);
            Image img = UIKit.Image(p, "Sello " + i, Res.Sprite(on ? "UI/ui_sello_on" : "UI/ui_sello_off"), Color.white);
            UIKit.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(-260f + i * 260f, -190f), new Vector2(150f, 150f));
            UIKit.Label(p, Seals.Names[i], 28, on ? UIKit.Yellow : UIKit.Muted, TextAnchor.MiddleCenter,
                        new Vector2(0.5f, 1f), new Vector2(-260f + i * 260f, -290f), new Vector2(250f, 40f));
            RectTransform rt = img.rectTransform;
            UiTween.Run(img.gameObject, 0.45f, k => rt.localScale = Vector3.one * UiTween.Back(k), null, 0.25f + i * 0.35f);
        }

        // números del intento
        string lines = "Tiempo " + UIKit.Seconds(levelTime);
        if (prevBest > 0f) lines += "   (mejor " + UIKit.Seconds(Mathf.Min(prevBest, levelTime)) + ")";
        lines += "\nReinicios " + restarts;
        if (level.ParAdjustments >= 0)
        {
            lines += "\nAjustes " + tracker.Adjustments + "  ·  meta " + level.ParAdjustments;
            if (tracker.TimeToFirst >= 0f) lines += "\nPensaste " + UIKit.Seconds(tracker.TimeToFirst) + " antes de tu primer ajuste";
        }
        else lines += "\nMeta de tiempo " + level.ParTime.ToString("0") + " s";
        if (blind) lines += "\nA ciegas con " + peeks + (peeks == 1 ? " vistazo" : " vistazos") + (blindOk ? ", ¡logrado!" : "");
        UIKit.Label(p, lines, 32, UIKit.Bone, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(820f, 220f));

        // habilidades que puso a trabajar
        UIKit.Label(p, "Pusiste a trabajar", 26, UIKit.Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(800f, 40f));
        int used = 0;
        for (int i = 0; i < Skills.Count; i++) if (Skills.Has(level.Skills, i)) used++;
        int k2 = 0;
        for (int i = 0; i < Skills.Count; i++)
        {
            if (!Skills.Has(level.Skills, i)) continue;
            float x = (k2 - (used - 1) * 0.5f) * 220f;
            Image ic = UIKit.Image(p, Skills.Names[i], Res.Sprite("Habilidades/" + Skills.Icons[i]), Color.white);
            UIKit.Place(ic.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, 185f), new Vector2(80f, 80f));
            UIKit.Label(p, Skills.Names[i], 24, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(x, 128f), new Vector2(210f, 34f));
            k2++;
        }

        if (first)
        {
            Image nb = UIKit.Image(p, "Nueva", Res.Sprite("Modos/modo_bitacora"), Color.white);
            UIKit.Place(nb.rectTransform, new Vector2(0f, 0f), new Vector2(70f, 60f), new Vector2(60f, 60f));
            UIKit.Label(p, "Nueva tarjeta en la Bitácora", 26, UIKit.Yellow, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(290f, 60f), new Vector2(360f, 40f));
        }

        UIKit.IconButton(p, Res.Sprite("UI/ui_repetir"), "Repetir", 24, () => LoadLevel(levelIndex), new Vector2(1f, 0f), new Vector2(-320f, 75f), 70f);
        UIKit.IconButton(p, Res.Sprite("UI/ui_siguiente"), "Siguiente", 24, NextLevel, new Vector2(1f, 0f), new Vector2(-110f, 75f), 70f);
        UIKit.TextButton(p, "Menú", 30, () => app.ShowMenu(), new Vector2(0.5f, 0f), new Vector2(60f, 55f), new Vector2(160f, 50f));

        CanvasGroup g = UIKit.Group(summaryPanel);
        UiTween.Run(summaryPanel, 0.3f, k => g.alpha = k);
    }

    void NextLevel()
    {
        if (levelIndex + 1 < Levels.Count) LoadLevel(levelIndex + 1);
        else app.ShowMenu();
    }

    void OnDestroy()
    {
        if (PointerService.Claims == (System.Func<Vector2, bool>)TouchHitsSpeaker) PointerService.Claims = null;
        if (app != null && app.Synth != null) app.Synth.SetMaster(0f);
        if (Sfx.I != null) Sfx.I.EcoNear(0f);
    }
}
