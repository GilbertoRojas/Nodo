using System.Collections.Generic;
using UnityEngine;
using Nodo.Core;

// El cerebro de la historia. Arma un nivel de Levels.All, lee la entrada, mueve todo, revisa si se gana o se pierde
// y guarda el progreso. Reiniciar no recarga nada, por eso es instantáneo.
// Lo que se ve en pantalla (marcador, pausa, tarjeta final) lo maneja GameHud.
public class GameController : MonoBehaviour
{
    public enum Phase { Playing, Dying, Won }

    public const float SilenceToWin = 0.92f;   // cuánta sala hay que callar en los niveles de motor
    const float SlowFactor = 0.32f;            // cámara lenta mientras se ajusta una bocina

    NodoApp app;
    Camera cam;
    FieldView field;
    GameHud hud;
    Transform levelRoot;
    TuningPanel tuning;

    readonly List<SpeakerController> speakers = new List<SpeakerController>();
    readonly List<EcoController> ecos = new List<EcoController>();
    readonly List<SentinelView> sentinels = new List<SentinelView>();
    readonly List<SparkView> sparks = new List<SparkView>();
    readonly List<GateView> gates = new List<GateView>();
    readonly List<GhostView> ghosts = new List<GhostView>();
    readonly List<WallDef> ecoWalls = new List<WallDef>();
    readonly EmitterState[] em = new EmitterState[WaveField.MaxEmitters];
    ExitView exit;
    MotorView motor, motor2;
    SpeakerController selected;
    readonly PlayTracker tracker = new PlayTracker();

    float[] ts; int[] hs, phs;     // la configuración actual de las bocinas, como la pide LevelDef
    double clock;                  // el tiempo del nivel: con él laten las ondas
    float slow = 1f, dying, winTimer, silentTimer, synthMaster;
    float graceTimer;              // respiro entre etapas del jefe
    float sonarClock, sonarRadius; Vector2 sonarFrom; bool sonarOn;
    float blindShow;
    int sparksGot, deathsHere;
    string lastCause = "";
    float[] stageT; int[] stageH, stagePh; int stageAdjustments; float stageTime;

    public LevelDef Level { get; private set; }
    public int Index { get; private set; }
    public PlayerController Player { get; private set; }
    public Phase State { get; private set; }
    public int Stage { get; private set; }
    public int Restarts { get; private set; }
    public int Peeks { get; private set; }
    public bool Paused { get; private set; }
    public bool Blind { get; private set; }
    public float SilentRatio { get; private set; }
    public PlayTracker Tracker { get { return tracker; } }
    public NodoApp App { get { return app; } }
    public int SparksGot { get { return sparksGot; } }
    public double Clock { get { return clock; } }
    public List<SpeakerController> Speakers { get { return speakers; } }
    public List<EcoController> Ecos { get { return ecos; } }
    public bool SparkTaken(int i) { return sparks[i].Taken; }
    public FieldView Field { get { return field; } }

    public static GameController Create(NodoApp app, Transform root, RectTransform ui, int levelIndex, bool blind)
    {
        var go = new GameObject("Historia");
        go.transform.SetParent(root, false);
        var g = go.AddComponent<GameController>();
        g.app = app;
        g.cam = app.Cam;
        g.Blind = blind && SaveSystem.IsCleared(levelIndex);
        if (app.IsTouch) FloatingJoystick.Create(ui);
        g.hud = GameHud.Create(g, ui);
        g.tuning = TuningPanel.Create(g.hud.TuningParent);
        PointerService.Reset();
        PointerService.ShareWithJoystick = app.IsTouch;
        PointerService.Claims = g.TouchHitsSpeaker;
        g.Load(levelIndex);
        return g;
    }

    // ===================== Armar el nivel =====================

    public void Load(int index)
    {
        if (levelRoot != null) Destroy(levelRoot.gameObject);
        speakers.Clear(); ecos.Clear(); sentinels.Clear(); sparks.Clear(); gates.Clear(); ghosts.Clear(); ecoWalls.Clear();
        Index = index;
        Level = Levels.All[index];
        if (Blind) Blind = SaveSystem.IsCleared(index);
        levelRoot = new GameObject("Nivel " + (index + 1)).transform;
        levelRoot.SetParent(transform, false);

        field = FieldView.Create(levelRoot, cam, Level.Theme, Level.Width);
        FieldTheme th = field.Theme;
        foreach (WallDef w in Level.Walls)
        {
            WallView.Create(levelRoot, w, th.Wall, Level.HasMirror && Mathf.Abs(w.X - Level.MirrorX) < 0.01f);
            ecoWalls.Add(w);
        }
        for (int i = 0; i < Level.Speakers.Length; i++)
        {
            SpeakerController s = SpeakerController.Create(levelRoot, Level.Speakers[i], "Bocina " + (i + 1));
            s.Configure(Level.AllowMove, Level.AllowTune, Level.AllowPhase);
            s.Adjusted += OnAdjusted;
            speakers.Add(s);
            if (Level.Mirrored(i)) ghosts.Add(GhostView.Create(levelRoot, s, Level.MirrorX));
        }
        ts = new float[speakers.Count]; hs = new int[speakers.Count]; phs = new int[speakers.Count];
        foreach (EcoDef e in Level.Ecos)
        {
            EcoController eco = EcoController.Create(levelRoot, e, ecoWalls);
            eco.Vanished = OnEcoVanished;
            ecos.Add(eco);
        }
        foreach (SentinelDef s in Level.Sentinels) sentinels.Add(SentinelView.Create(levelRoot, s));
        for (int i = 0; i < Level.Sparks.Length; i++) sparks.Add(SparkView.Create(levelRoot, Level.Sparks[i], i));
        foreach (GateDef g in Level.Gates) gates.Add(GateView.Create(levelRoot, g));
        exit = Level.WinBySilence ? null : ExitView.Create(levelRoot, Level.ExitX, Level.ExitY, sparks.Count, th.Exit);
        motor = Level.MotorVisible ? MotorView.Create(levelRoot, new Vector2(Level.MotorX, Level.MotorY), Level.Stages != null, Level.Stages != null ? 3.0f : 2.7f) : null;
        motor2 = Level.Stages != null ? MotorView.Create(levelRoot, new Vector2(Level.Motor2X, Level.Motor2Y), true, 1.9f) : null;

        if (Player != null) Destroy(Player.gameObject);
        Player = PlayerController.Create(levelRoot);
        Player.Died += OnDied;
        Player.Place(new Vector2(Level.SpawnX, Level.SpawnY), Level.Width);

        Restarts = 0; Peeks = 0; Stage = 0; deathsHere = 0; lastCause = "";
        Paused = false;
        slow = 1f;
        stageT = null; stageAdjustments = 0; stageTime = 0f;
        app.Rig.Fit(Level.Width, Player.transform);
        app.Rig.Punch(1.16f);
        Begin(true);
        field.Reveal(Player.Position, 17f);
        if (Music.I != null) { Music.I.Play(Level.WinBySilence || Level.FrontSpeed > 0f ? "jefe" : Level.Chapter == 2 ? "capitulo2" : "capitulo1"); Music.I.SetDuck(1f); }
        hud.OnLevelLoaded();
    }

    // Deja todo en su lugar para un intento nuevo.
    void Begin(bool first)
    {
        State = Phase.Playing;
        clock = 0.0;
        silentTimer = 0f; winTimer = 0f; dying = 0f; sparksGot = 0;
        sonarClock = 0f; sonarOn = false;
        Player.ResetState();
        for (int i = 0; i < speakers.Count; i++)
        {
            speakers[i].ResetState();
            speakers[i].SetAwake(Level.Stages == null || i < Level.Stages[Stage].Awake);
            if (stageT != null) speakers[i].ForceState(stageT[i], stageH[i], stagePh[i]);
        }
        foreach (EcoController e in ecos) e.ResetState();
        foreach (SparkView s in sparks) s.ResetState();
        if (exit != null) exit.SetSparks(0);
        if (motor2 != null) motor2.Awake = Level.Stages[Stage].Second;
        Select(null);
        tracker.StartAttempt(stageAdjustments, stageTime);
        graceTimer = Stage > 0 ? 0f : 99f;
        field.Field.Gain = Stage > 0 ? 0f : 1f;
        blindShow = Blind ? (first ? 3f : Mathf.Max(blindShow, 1.5f)) : 0f;
        FillEmitters();
        foreach (GateView g in gates) g.ResetState(QuietAt(g.Def.SX, g.Def.SY));
        hud.OnAttempt();
    }

    // Le pone al campo las ondas de este instante. LevelDef.Emitters es la misma función que usa el solver.
    void FillEmitters()
    {
        for (int i = 0; i < speakers.Count; i++) { ts[i] = speakers[i].T; hs[i] = speakers[i].Harmonic; phs[i] = speakers[i].PhaseStep; }
        int n = Level.Emitters(em, ts, hs, phs, Stage, clock);
        WaveField f = field.Field;
        f.SetEmitterCount(n);
        for (int i = 0; i < n; i++) f.SetEmitter(i, em[i]);
    }

    bool QuietAt(float x, float y) { return field.Field.SampleAt(x, y, clock) < field.Field.Settings.EdgeMax; }

    // ===================== Cada cuadro =====================

    void Update()
    {
        if (Level == null) return;
        float real = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        bool running = State == Phase.Playing && !Paused;

        // cámara lenta mientras se ajusta una bocina: hay tiempo de pensar
        bool adjusting = running && SaveSystem.Data.slowAssist && ((selected != null && selected.Dragging) || Time.unscaledTime - tuning.LastTouch < 0.9f);
        slow = Mathf.MoveTowards(slow, adjusting ? SlowFactor : 1f, real * 5f);
        float dt = running ? real * slow : 0f;

        if (running)
        {
            if (Input.GetKeyDown(KeyCode.R)) { Restart(true); return; }
            HandleSelection();
            clock += dt;
            tracker.Tick(dt);
        }
        FillEmitters();
        WaveField f = field.Field;
        if (running) Step(f, dt);

        UpdateSight(running ? dt : 0f);
        if (Level.FrontSpeed > 0f) field.SetFront(Level.FrontX(clock), true);
        bool grid = ecos.Count > 0 || Level.WinBySilence;
        field.Redraw(clock, grid);
        if (running) for (int i = 0; i < ecos.Count; i++) ecos[i].Tick(Player, f, clock, dt);
        if (running && Level.WinBySilence) StepBoss(f, dt);

        Animate(Paused ? 0f : real, dt);
        if (State == Phase.Dying && !Paused) { dying -= real; if (dying <= 0f) { Restarts++; Begin(false); hud.OnRestart(); if (Sfx.I != null) Sfx.I.Play("renace", 0.6f); } }
        if (State == Phase.Won) StepWin(real);
        UpdateAudio(real);
        hud.Tick(real);
    }

    // Todo lo que puede cambiar la suerte de Sil en este cuadro.
    void Step(WaveField f, float dt)
    {
        Player.ClearSolids();
        ecoWalls.Clear();
        foreach (WallDef w in Level.Walls) { Player.AddSolid(w); ecoWalls.Add(w); }
        foreach (GateView g in gates)
        {
            g.Tick(QuietAt(g.Def.SX, g.Def.SY), dt);
            if (g.Blocks) { Player.AddSolid(g.Def.Door); ecoWalls.Add(g.Def.Door); }
        }
        Player.Tick(MoveInput.Read(), f, clock, dt, Level.DamageScale);
        if (State != Phase.Playing) return;
        Vector2 sil = Player.Position;

        if (Level.FrontSpeed > 0f && sil.x - SilTuning.Radius < Level.FrontX(clock)) { Player.Kill("ola"); return; }
        for (int i = 0; i < sentinels.Count; i++)
        {
            float x, y;
            Level.Sentinels[i].At(clock, out x, out y);
            if ((new Vector2(x, y) - sil).magnitude < SentinelDef.KillRadius) { Player.Kill("centinela"); return; }
        }
        foreach (SparkView s in sparks)
        {
            if (s.Taken || (new Vector2(s.Def.X, s.Def.Y) - sil).magnitude > SparkDef.Radius) continue;
            s.Take();
            sparksGot++;
            Fx.I.Gather(s.transform.position, new Vector2(Level.ExitX, Level.ExitY), UIKit.Hex("FFE08A"), 10);
            Fx.I.Ring(s.transform.position, UIKit.Hex("FFE08A"), 0.2f, 1.1f, 0.5f);
            Player.View.Pop(0.28f);
            if (Sfx.I != null) Sfx.I.Play("chispa", 0.8f, 0.92f + 0.12f * sparksGot);
            Haptics.Tap();
            if (exit != null) exit.SetSparks(sparksGot);
            hud.OnSpark();
        }
        if (exit != null)
        {
            exit.Open = sparksGot >= sparks.Count && QuietAt(Level.ExitX, Level.ExitY);
            if (exit.Open && (new Vector2(Level.ExitX, Level.ExitY) - sil).magnitude < 0.45f) Win();
        }
    }

    // Niveles de motor: se gana callando la sala. El núcleo además cambia de voz dos veces.
    void StepBoss(WaveField f, float dt)
    {
        if (graceTimer < 20f)
        {
            // después de cada etapa hay un respiro: el volumen general sube poco a poco
            graceTimer += dt;
            f.Gain = Mathf.Clamp01((graceTimer - 1.4f) / 5.0f);
        }
        else f.Gain = 1f;
        SilentRatio = f.SilentRatio();
        bool quiet = SilentRatio >= SilenceToWin;
        silentTimer = quiet ? silentTimer + dt : 0f;
        if (motor != null) motor.Calm = Mathf.Clamp01((SilentRatio - 0.25f) / 0.7f);
        if (motor2 != null) motor2.Calm = motor.Calm;
        hud.SetSilence(SilentRatio, silentTimer / 1f);
        if (silentTimer < 1f) return;
        silentTimer = 0f;
        if (Level.Stages != null && Stage + 1 < Level.Stages.Length) NextStage(); else Win();
    }

    void NextStage()
    {
        Stage++;
        CoreStage st = Level.Stages[Stage];
        for (int i = 0; i < speakers.Count; i++) speakers[i].SetAwake(i < st.Awake);
        if (motor2 != null) motor2.Awake = st.Second;
        // aquí se guarda la partida: si pierde, vuelve al inicio de esta etapa
        stageT = (float[])ts.Clone(); stageH = (int[])hs.Clone(); stagePh = (int[])phs.Clone();
        stageAdjustments = tracker.Adjustments; stageTime = tracker.AttemptTime;
        graceTimer = 0f;
        field.Field.Gain = 0f;
        foreach (EcoController e in ecos) if (!e.Alive) e.ResetState();
        Vector2 at = st.Second ? new Vector2(Level.Motor2X, Level.Motor2Y) : new Vector2(Level.MotorX, Level.MotorY);
        field.Hit(at, 1f);
        app.Rig.Shake(0.9f);
        Fx.I.Ring(at, UIKit.Coral, 0.5f, 7f, 1.1f);
        Fx.I.Burst(at, UIKit.Pink, 26, 7f, 0.4f);
        if (Sfx.I != null) Sfx.I.Play("etapa", 1f);
        Haptics.Hit();
        hud.OnStage();
    }

    void Animate(float real, float dt)
    {
        // en cámara lenta las cosas se animan a su ritmo, pero Sil y los paneles responden siempre
        float beat = field.Field.Settings.BeatHz;
        foreach (SpeakerController s in speakers) { s.Animate(clock, beat, real); if (s.Dragging && Sfx.I != null) Sfx.I.Rail(s.RailSpeed, real); }
        foreach (GhostView g in ghosts) g.Tick(real);
        foreach (SentinelView s in sentinels) s.Tick(clock, real);
        foreach (SparkView s in sparks) if (!s.Taken) s.Tick(real);
        if (exit != null) exit.Tick(real);
        if (motor != null) motor.Tick(clock, Level.Stages != null ? Level.Stages[Stage].H1 : Level.MotorHarmonic, real);
        if (motor2 != null) motor2.Tick(clock, Level.Stages[Stage].H2, real);
        if (State == Phase.Playing) Player.Animate(real);
    }

    // Lo que se alcanza a ver: A ciegas y A oscuras.
    void UpdateSight(float dt)
    {
        if (State == Phase.Won) { field.Visibility = Mathf.MoveTowards(field.Visibility, 1f, Time.unscaledDeltaTime * 2f); field.SetSonar(Vector2.zero, 0f, 0f); return; }
        if (Level.SonarPeriod > 0f && !Blind)
        {
            field.Visibility = Mathf.MoveTowards(field.Visibility, clock < 2.2 ? 1f : 0f, Time.unscaledDeltaTime * 1.6f);
            sonarClock += dt;
            if (sonarClock >= Level.SonarPeriod || (!sonarOn && clock > 3.2))
            {
                sonarClock = 0f; sonarOn = true; sonarRadius = 0f; sonarFrom = Player.Position;
                if (dt > 0f && Sfx.I != null) Sfx.I.Play("sonar", 0.75f);
            }
            if (sonarOn) sonarRadius += dt * 8.5f;
            field.SetSonar(sonarFrom, sonarRadius, sonarOn ? Mathf.Clamp01(1.25f - sonarRadius / 26f) : 0f);
            return;
        }
        if (!Blind) { field.Visibility = 1f; return; }
        blindShow = Mathf.Max(0f, blindShow - dt);
        field.Visibility = Mathf.MoveTowards(field.Visibility, blindShow > 0f ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
    }

    public void Peek()
    {
        if (!Blind || State != Phase.Playing) return;
        Peeks++;
        blindShow = 1.2f;
        hud.OnPeek();
    }

    // ===================== Bocinas =====================

    // Verdadero si el toque cae cerca de una bocina que se puede usar, aunque esté del lado del joystick.
    bool TouchHitsSpeaker(Vector2 screen)
    {
        if (cam == null || State != Phase.Playing || Paused) return false;
        Vector2 w = cam.ScreenToWorldPoint(screen);
        foreach (SpeakerController s in speakers) if (s != null && s.IsInteractive && (w - s.Position).magnitude < 1.25f) return true;
        return false;
    }

    void HandleSelection()
    {
        PointerService.Pointer p = PointerService.Read();
        Vector2 world = cam.ScreenToWorldPoint(p.Screen);
        if (p.Down && !p.StartedOverUI)
        {
            SpeakerController pick = null;
            float best = app.IsTouch ? 1.3f : 0.95f;
            foreach (SpeakerController s in speakers)
            {
                if (!s.IsInteractive) continue;
                float d = (world - s.Position).magnitude;
                if (d < best) { best = d; pick = s; }
            }
            Select(pick);
            if (selected != null)
            {
                Haptics.Tap();
                if (selected.CanMove) { selected.BeginDrag(); if (Sfx.I != null) Sfx.I.Play("agarrar", 0.6f); }
            }
        }
        if (selected != null)
        {
            if (p.Held && selected.Dragging) selected.DragTo(world);
            if (p.Up) selected.EndDrag();
            for (int h = 1; h <= 4; h++) if (Input.GetKeyDown(KeyCode.Alpha0 + h)) selected.SetHarmonic(h);
            if (Input.GetKeyDown(KeyCode.Q)) selected.ChangePhase(-1);
            if (Input.GetKeyDown(KeyCode.E)) selected.ChangePhase(1);
        }
        if (Input.GetKeyDown(KeyCode.Tab)) CycleSelection(); // con el teclado, Tab cambia de bocina
    }

    void CycleSelection()
    {
        List<SpeakerController> list = speakers.FindAll(s => s.IsInteractive && (s.CanTune || s.CanPhase));
        if (list.Count == 0) return;
        Select(list[((selected == null ? -1 : list.IndexOf(selected)) + 1) % list.Count]);
    }

    public void Select(SpeakerController s)
    {
        if (selected != null && selected != s) selected.EndDrag();
        selected = s;
        foreach (SpeakerController sp in speakers) sp.SetSelected(sp == selected);
        if (tuning != null) tuning.Show(State == Phase.Playing ? selected : null);
    }

    void OnAdjusted(SpeakerController s, string kind)
    {
        tracker.Count();
        if (Sfx.I != null)
        {
            if (kind == "tono") Sfx.I.Play("tono_" + s.Harmonic, 0.6f);
            else if (kind == "fase") Sfx.I.Play("fase", 0.7f, 0.85f + s.PhaseStep * 0.05f);
        }
        if (kind != "mover") { Fx.I.Ring(s.Position, kind == "tono" ? UIKit.Amber : UIKit.Violet, 0.5f, 1.5f, 0.4f); Haptics.Tick(); }
        hud.OnAdjusted(kind);
    }

    // ===================== Perder y ganar =====================

    void OnDied(string cause)
    {
        if (State != Phase.Playing) return;
        State = Phase.Dying;
        dying = 0.62f;
        lastCause = cause;
        deathsHere++;
        Select(null);
        Vector2 p = Player.Position;
        Fx.I.Burst(p, Player.View.BodyColor, 20, 5.5f, 0.36f);
        Fx.I.Burst(p, field.Theme.Hot, 14, 3.5f, 0.42f);
        Fx.I.Ring(p, field.Theme.Crest, 0.2f, 2.4f, 0.6f);
        field.Hit(p, 1f);
        app.Rig.Shake(0.75f);
        if (Sfx.I != null) Sfx.I.Play("muerte", 0.85f);
        Haptics.Hit();
        hud.OnDied(cause, deathsHere);
    }

    void OnEcoVanished(EcoController e, bool burst)
    {
        Fx.I.Burst(e.transform.position, burst ? UIKit.Coral : UIKit.Alpha(UIKit.Bone, 0.7f), burst ? 22 : 9, burst ? 5f : 1.6f, 0.34f);
        if (burst) { Fx.I.Ring(e.transform.position, UIKit.Amber, 0.2f, 1.6f, 0.45f); app.Rig.Shake(0.35f); }
        if (Sfx.I != null) Sfx.I.Play(burst ? "eco_revienta" : "eco_hambre", 0.7f);
    }

    public void Restart(bool manual)
    {
        if (State == Phase.Won) return;
        if (State == Phase.Playing && manual) Restarts++;
        Begin(false);
        hud.OnRestart();
    }

    public void SetPaused(bool value)
    {
        if (State == Phase.Won) return;
        Paused = value;
        if (Paused) Select(null);
        if (Music.I != null) Music.I.SetDuck(Paused ? 0.45f : 1f);
        hud.ShowPause(Paused);
    }

    // El botón de atrás del celular o Esc: pausa el nivel y, si ya se ganó, regresa a los niveles.
    public void Back()
    {
        if (State != Phase.Won) SetPaused(!Paused);
        else if (hud.SummaryOpen) app.ShowLevels(Index / Levels.PerChapter);
    }

    // Si llega una llamada o se sale de la app a mitad del nivel, se pausa sola.
    void OnApplicationPause(bool out_) { if (out_ && Level != null && State != Phase.Won && !Paused) SetPaused(true); }

    void Win()
    {
        State = Phase.Won;
        winTimer = 0f;
        Select(null);
        Haptics.Win();
        Vector2 at = Level.WinBySilence ? Player.Position : new Vector2(Level.ExitX, Level.ExitY);
        if (Level.WinBySilence)
        {
            field.Field.Gain = 1f;
            field.Hit(new Vector2(Level.MotorX, Level.MotorY), 0.8f);
            if (Sfx.I != null) Sfx.I.Play("apagado", 1f);
            Music.I.Play("");
        }
        else
        {
            if (Sfx.I != null) Sfx.I.Play("ganar", 0.8f);
            Fx.I.Burst(at, field.Theme.Line, 26, 5.5f, 0.32f, true);
            Fx.I.Ring(at, field.Theme.Line, 0.4f, 3.2f, 0.8f);
            app.Rig.Punch(0.96f);
        }

        int seals = Seals.Compute(Restarts, tracker.Adjustments, Level.ParAdjustments, tracker.AttemptTime, Level.ParTime);
        float before = SaveSystem.Data.bestTime[Index];
        bool first;
        int earned = SaveSystem.CompleteLevel(Index, tracker.AttemptTime, Restarts == 0, seals, Level.Skills, out first);
        if (Blind) earned += SaveSystem.CompleteBlind(Index, Peeks);
        result = new Result { Seals = seals, Earned = earned, First = first, Before = before };
    }

    public struct Result { public int Seals, Earned; public bool First; public float Before; }
    Result result;

    // Sil entra a la salida, y luego sale la tarjeta. En los niveles de motor primero hay silencio.
    void StepWin(float real)
    {
        float before = winTimer;
        winTimer += real;
        if (!Level.WinBySilence)
        {
            Vector2 to = new Vector2(Level.ExitX, Level.ExitY);
            float k = Mathf.Clamp01(winTimer / 0.45f);
            Player.Position = Vector2.Lerp(Player.Position, to, 1f - Mathf.Exp(-real * 12f));
            Player.transform.localScale = Vector3.one * Mathf.Max(0.001f, 1f - k * k);
            Player.transform.Rotate(0f, 0f, -real * 420f * k);
            if (before < 0.8f && winTimer >= 0.8f) hud.ShowSummary(result);
            return;
        }
        Player.View.Tick(Vector2.zero, 0f, 0f, real);
        if (motor != null) motor.Calm = 1f;
        if (motor2 != null) motor2.Calm = 1f;
        if (before < 3.0f && winTimer >= 3.0f) hud.ShowSummary(result);
    }

    // ===================== Sonido =====================

    void UpdateAudio(float real)
    {
        NodoSynth synth = app.Synth;
        bool live = State == Phase.Playing && !Paused;
        float e = Player.LocalEnvelope;
        synthMaster = Mathf.MoveTowards(synthMaster, live ? e * e * 0.9f : 0f, 5f * real);
        synth.SetMaster(synthMaster);
        int n = field.Field.EmitterCount;
        synth.SetCount(n);
        for (int i = 0; i < n; i++) synth.SetVoice(i, 110f * em[i].Harmonic, Mathf.Min(1f, em[i].Amplitude));
        float en = Player.Endurance;
        synth.SetAlarm(400f + 800f * en, live && en > 0.35f ? en * 0.8f : 0f); // el pitido de aguante sube de tono conforme se cierra el aro

        if (Music.I != null) Music.I.SetNoise(live ? Mathf.InverseLerp(0.25f, 0.9f, e) : 0f);
        if (Sfx.I == null) return;
        Sfx.I.Steps(live && Player.Band != FieldBand.Antinode && Player.Speed > 0.7f, real);
        float eco = 0f, sen = 0f;
        foreach (EcoController x in ecos) if (x.Alive) eco = Mathf.Max(eco, 1f - ((Vector2)x.transform.position - Player.Position).magnitude / 5f);
        foreach (SentinelView s in sentinels) sen = Mathf.Max(sen, 1f - (s.Position - Player.Position).magnitude / 5f);
        Sfx.I.EcoNear(live ? eco : 0f);
        Sfx.I.SentinelNear(live ? sen : 0f);
        Sfx.I.WaveNear(live && Level.FrontSpeed > 0f ? 1f - (Player.Position.x - Level.FrontX(clock)) / 14f : 0f);
        Sfx.I.Motor(live && motor != null ? (1f - motor.Calm) * 0.9f : 0f);
    }

    void OnDestroy()
    {
        if (app != null && app.Synth != null) app.Synth.Silence();
        if (Sfx.I != null) Sfx.I.SilenceLoops();
        if (Music.I != null) { Music.I.SetNoise(0f); Music.I.SetDuck(1f); }
    }
}
