using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Copia la onda. El juego genera un patrón de silencio a partir de una semilla y lo dibuja como contorno.
// El jugador mueve, afina y desfasa sus dos bocinas hasta que su silencio coincide.
// Se gana al sostener 90 % de coincidencia medio segundo. El reto del día usa la fecha como semilla.
public class ChallengeController : MonoBehaviour
{
    NodoApp app;
    RectTransform ui;
    FieldRenderer field;
    TargetRenderer target;
    Challenge challenge;
    bool daily;
    readonly List<SpeakerController> speakers = new List<SpeakerController>();
    SpeakerController selected;
    readonly PlayTracker tracker = new PlayTracker();
    TuningPanel tuning;

    double clock;
    float hold;
    float match, matchShown;
    bool solved;
    int hints;

    Image meter;
    Text percent, info, timeLabel, hintText;
    GameObject winPanel;

    public static ChallengeController Create(NodoApp app, Transform root, RectTransform ui, bool daily, ChallengeDifficulty difficulty)
    {
        var go = new GameObject("Copia la onda");
        go.transform.SetParent(root, false);
        var c = go.AddComponent<ChallengeController>();
        c.app = app;
        c.ui = ui;
        c.daily = daily;
        c.Build(daily ? SaveSystem.TodaySeed() : Environment.TickCount & 0x7fffffff, difficulty);
        return c;
    }

    void Build(int seed, ChallengeDifficulty difficulty)
    {
        challenge = ChallengeGenerator.Generate(seed, difficulty);

        var f = new GameObject("Campo");
        f.transform.SetParent(transform, false);
        f.AddComponent<SpriteRenderer>();
        field = f.AddComponent<FieldRenderer>();

        var t = new GameObject("Objetivo");
        t.transform.SetParent(transform, false);
        t.AddComponent<SpriteRenderer>();
        target = t.AddComponent<TargetRenderer>();
        target.Init(field.Field.Cols, field.Field.Rows);
        target.Target.SetEmitter(0, challenge.Target(0));
        target.Target.SetEmitter(1, challenge.Target(1));
        target.Target.SetEmitterCount(2);

        for (int i = 0; i < 2; i++)
        {
            SpeakerController s = SpeakerController.Create(transform, challenge.Speakers[i], "Bocina " + (i + 1));
            s.Configure(true, challenge.CanTune, challenge.CanPhase);
            s.Adjusted += (sp, kind) =>
            {
                tracker.Count();
                if (kind != "mover" && Sfx.I != null) Sfx.I.Click();
                UpdateInfo();
            };
            speakers.Add(s);
        }
        field.Field.SetEmitterCount(2);
        PointerService.RightHalfOnly = false;
        tracker.StartAttempt();
        BuildUI();
    }

    void BuildUI()
    {
        string title = daily ? "Reto del día · " + DateTime.Now.ToString("dd/MM") : "Reto libre · " + DifficultyName(challenge.Difficulty);
        UIKit.Label(ui, title, 40, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(1000f, 60f));
        UIKit.Label(ui, "Copia el contorno: mueve tus bocinas hasta que tu silencio quede justo adentro.", 26, UIKit.Muted, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(1300f, 40f));
        string can = "Aquí puedes: mover" + (challenge.CanTune ? " · cambiar tono" : "") + (challenge.CanPhase ? " · cambiar desfase" : "")
                     + (app.IsTouch ? "   (toca una bocina para ver sus botones)" : "   (clic en una bocina: 1 a 4 tono, Q y E desfase)");
        UIKit.Label(ui, can, 24, UIKit.Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(1500f, 36f));

        Image back = UIKit.Image(ui, "Medidor fondo", Res.Sprite("UI/ui_medidor_fondo"), Color.white);
        UIKit.Place(back.rectTransform, new Vector2(0f, 1f), new Vector2(120f, -120f), new Vector2(180f, 180f));
        meter = UIKit.Image(ui, "Medidor", Res.Sprite("UI/ui_medidor"), Color.white);
        UIKit.Place(meter.rectTransform, new Vector2(0f, 1f), new Vector2(120f, -120f), new Vector2(180f, 180f));
        meter.type = Image.Type.Filled;
        meter.fillMethod = Image.FillMethod.Radial360;
        meter.fillOrigin = (int)Image.Origin360.Top;
        meter.fillClockwise = true;
        percent = UIKit.Label(ui, "0%", 40, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(120f, -120f), new Vector2(170f, 60f));
        info = UIKit.Label(ui, "", 28, UIKit.Bone, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(340f, -250f), new Vector2(560f, 90f));
        timeLabel = UIKit.Label(ui, "", 28, UIKit.Muted, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(340f, -300f), new Vector2(560f, 40f));
        hintText = UIKit.Label(ui, "", 28, UIKit.Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(1300f, 50f));

        UIKit.IconButton(ui, Res.Sprite("UI/ui_pista"), "Pista", 24, Hint, new Vector2(1f, 1f), new Vector2(-300f, -70f), 76f);
        UIKit.IconButton(ui, Res.Sprite("UI/ui_repetir"), "Reiniciar", 24, Retry, new Vector2(1f, 1f), new Vector2(-180f, -70f), 76f);
        UIKit.TextButton(ui, "Menú", 36, () => app.ShowMenu(), new Vector2(1f, 1f), new Vector2(-65f, -55f), new Vector2(120f, 60f));

        tuning = TuningPanel.Create(ui);
        UpdateInfo();
    }

    static string DifficultyName(ChallengeDifficulty d)
    {
        return d == ChallengeDifficulty.Facil ? "Fácil" : (d == ChallengeDifficulty.Medio ? "Medio" : "Difícil");
    }

    void UpdateInfo()
    {
        info.text = "Ajustes " + tracker.Adjustments + "  ·  meta " + challenge.Par + (hints > 0 ? "  ·  pistas " + hints : "");
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (!solved)
        {
            clock += dt;
            tracker.Tick(dt);
            HandleInput();
        }
        WaveField f = field.Field;
        for (int i = 0; i < 2; i++) f.SetEmitter(i, speakers[i].State);
        field.Redraw(clock);
        target.Redraw(clock);
        match = PatternMatcher.Match(f.Envelope, target.Target.Envelope, f.Settings.EdgeMax);
        matchShown = Mathf.MoveTowards(matchShown, match, dt * 2f);
        meter.fillAmount = matchShown;
        meter.color = match >= ChallengeGenerator.MatchToWin ? UIKit.Yellow : Color.white;
        percent.text = Mathf.RoundToInt(matchShown * 100f) + "%";
        if (!solved) timeLabel.text = "Tiempo " + UIKit.Seconds(tracker.AttemptTime);

        if (!solved)
        {
            bool dragging = selected != null && selected.Dragging;
            hold = match >= ChallengeGenerator.MatchToWin && !dragging ? hold + dt : 0f;
            if (hold >= ChallengeGenerator.HoldToWin) Win();
        }

        // entre más cerca, más se calla
        app.Synth.SetCount(2);
        for (int i = 0; i < 2; i++) app.Synth.SetVoice(i, 110f * speakers[i].Harmonic, 1f);
        app.Synth.SetMaster(solved ? 0f : (1f - match) * 0.35f);
    }

    void HandleInput()
    {
        PointerService.Pointer p = PointerService.Read();
        Vector2 world = app.Cam.ScreenToWorldPoint(p.Screen);
        if (p.Down && !p.StartedOverUI)
        {
            SpeakerController pick = null;
            float best = app.IsTouch ? 1.3f : 0.9f;
            foreach (SpeakerController s in speakers)
            {
                float d = Vector2.Distance(world, s.transform.position);
                if (d < best) { best = d; pick = s; }
            }
            Select(pick);
            if (selected != null) { selected.BeginDrag(); if (Sfx.I != null) Sfx.I.Drag(); }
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
        if (Input.GetKeyDown(KeyCode.Tab)) Select(speakers[selected == speakers[0] ? 1 : 0]);
        if (Input.GetKeyDown(KeyCode.R)) Retry();
    }

    void Select(SpeakerController s)
    {
        if (selected != null && selected != s) selected.EndDrag();
        selected = s;
        foreach (SpeakerController sp in speakers) sp.SetSelected(sp == selected);
        tuning.Show(selected);
    }

    // Marca en su riel dónde va la bocina que más lejos está, o dice qué le falta.
    void Hint()
    {
        if (solved) return;
        hints++;
        UpdateInfo();
        for (int i = 0; i < 2; i++)
        {
            SpeakerController s = speakers[i];
            if (s.Notch != challenge.TargetNotch[i])
            {
                s.ShowHint(Challenge.NotchT(challenge.TargetNotch[i]));
                hintText.text = "La marca muestra dónde va la bocina " + (i + 1) + ".";
                return;
            }
        }
        for (int i = 0; i < 2; i++)
        {
            if (speakers[i].Harmonic != challenge.TargetH[i])
            {
                hintText.text = "Las posiciones ya están. Prueba otro tono en la bocina " + (i + 1) + ".";
                return;
            }
        }
        if (challenge.CanPhase)
        {
            for (int i = 0; i < 2; i++)
            {
                if (speakers[i].PhaseStep != challenge.TargetPh[i])
                {
                    hintText.text = "Posiciones y tonos ya están. Ajusta el desfase de la bocina " + (i + 1) + ".";
                    return;
                }
            }
        }
        hintText.text = "Ya está todo en su lugar. Suelta la bocina y espera a que el medidor se llene.";
    }

    void Retry()
    {
        if (solved) return;
        foreach (SpeakerController s in speakers) { s.ResetState(); s.HideHint(); }
        Select(null);
        tracker.StartAttempt();
        clock = 0.0;
        hintText.text = "";
        UpdateInfo();
    }

    void Win()
    {
        solved = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate(); // un toque en la mano al ganar
#endif
        Select(null);
        foreach (SpeakerController s in speakers) s.HideHint();
        float time = tracker.AttemptTime;
        bool fast = time <= 90f;
        bool master = tracker.Adjustments <= challenge.Par + 2 && hints == 0;
        SaveSystem.Data.challengesSolved++;
        Skill sk = Skill.Espacial | Skill.Planeacion;
        if (challenge.CanTune) sk |= Skill.Flexibilidad;
        SaveSystem.AddPoints(sk, 1);
        if (daily) SaveSystem.RecordDaily();
        SaveSystem.Save();
        FxBurst.Spawn(Vector2.zero, UIKit.Yellow, 24, 5f);

        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Ganaste"));
        winPanel = root.gameObject;
        Image p = UIKit.PanelBox(root, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(900f, 520f));
        UIKit.Label(p.transform, daily ? "¡Reto del día resuelto!" : "¡Copiaste la onda!", 50, UIKit.Bone, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(850f, 70f));
        string[] names = { "Resuelto", "Rápido", "Plan maestro" };
        bool[] got = { true, fast, master };
        for (int i = 0; i < 3; i++)
        {
            Image img = UIKit.Image(p.transform, names[i], Res.Sprite(got[i] ? "UI/ui_sello_on" : "UI/ui_sello_off"), Color.white);
            UIKit.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(-240f + i * 240f, -180f), new Vector2(130f, 130f));
            UIKit.Label(p.transform, names[i], 26, got[i] ? UIKit.Yellow : UIKit.Muted, TextAnchor.MiddleCenter,
                        new Vector2(0.5f, 1f), new Vector2(-240f + i * 240f, -270f), new Vector2(230f, 36f));
            RectTransform rt = img.rectTransform;
            UiTween.Run(img.gameObject, 0.45f, k => rt.localScale = Vector3.one * UiTween.Back(k), null, 0.2f + i * 0.3f);
        }
        string stats = "Tiempo " + UIKit.Seconds(time) + "  ·  ajustes " + tracker.Adjustments + " (meta " + challenge.Par + ")";
        if (daily) stats += "\nRacha de " + SaveSystem.CurrentStreak() + (SaveSystem.CurrentStreak() == 1 ? " día" : " días") + ". Mañana hay otro.";
        UIKit.Label(p.transform, stats, 28, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(850f, 90f));
        ChallengeDifficulty d = challenge.Difficulty;
        UIKit.BoxButton(p.transform, "Otro reto", 32, () => app.PlayChallenge(false, d), new Vector2(0.5f, 0f), new Vector2(-170f, 70f), new Vector2(280f, 70f));
        UIKit.BoxButton(p.transform, "Menú", 32, () => app.ShowMenu(), new Vector2(0.5f, 0f), new Vector2(170f, 70f), new Vector2(280f, 70f));
    }
}
