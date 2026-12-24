using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Copia la onda. Se genera un patrón de silencio a partir de una semilla y se dibuja como contorno.
// El jugador mueve, afina y desfasa sus dos bocinas hasta que su silencio cae justo adentro.
// Se gana al sostener 90 % de coincidencia medio segundo. El reto del día usa la fecha como semilla: es el mismo para todos.
public class ChallengeController : MonoBehaviour
{
    NodoApp app;
    RectTransform ui;
    FieldView field;
    TargetView target;
    Challenge challenge;
    SpeakerPicker picker;
    readonly List<SpeakerController> speakers = new List<SpeakerController>();
    readonly PlayTracker tracker = new PlayTracker();
    bool daily, solved, paused;
    double clock;
    float hold, match, shown, solvedT;
    int hints;
    Image meter;
    Text percent, info, tip;
    CanvasGroup tipGroup;
    float tipT;

    public static ChallengeController Create(NodoApp app, Transform root, RectTransform ui, bool daily, ChallengeDifficulty difficulty)
    {
        var go = new GameObject("Copia la onda");
        go.transform.SetParent(root, false);
        var c = go.AddComponent<ChallengeController>();
        c.app = app; c.ui = ui; c.daily = daily;
        c.Build(daily ? SaveSystem.TodaySeed() : Environment.TickCount & 0x7fffffff, difficulty);
        return c;
    }

    void Build(int seed, ChallengeDifficulty difficulty)
    {
        challenge = ChallengeGenerator.Generate(seed, difficulty);
        app.Rig.Fit(16f, null);
        field = FieldView.Create(transform, app.Cam, daily ? DateTime.Now.DayOfYear % FieldTheme.Count : (int)difficulty);
        target = TargetView.Create(transform, app.Cam, field.Field, Color.white);
        for (int i = 0; i < 2; i++) target.Target.SetEmitter(i, challenge.Target(i));
        target.Target.SetEmitterCount(2);
        for (int i = 0; i < 2; i++)
        {
            SpeakerController s = SpeakerController.Create(transform, challenge.Speakers[i], "Bocina " + (i + 1));
            s.Configure(true, challenge.CanTune, challenge.CanPhase);
            s.Adjusted += (sp, kind) => { tracker.Count(); SpeakerPicker.Feedback(sp, kind); RefreshInfo(); };
            speakers.Add(s);
        }
        field.Field.SetEmitterCount(2);
        PointerService.Reset();
        tracker.StartAttempt();
        BuildUI();
        field.Reveal(Vector2.zero, 14f);
        if (Music.I != null) Music.I.Play("capitulo1");
        if (!SaveSystem.Data.challengeHelpSeen) ShowHelp();
    }

    static string NameOf(ChallengeDifficulty d) { return d == ChallengeDifficulty.Facil ? "Fácil" : d == ChallengeDifficulty.Medio ? "Medio" : "Difícil"; }

    void BuildUI()
    {
        UIKit.RoundButton(ui, "ic_izq", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, () => app.ShowModes(), UIKit.TopLeft, new Vector2(66f, -56f), 88f, true);
        UIKit.Shade(UIKit.Title(ui, daily ? "Reto del día · " + DateTime.Now.ToString("dd/MM") : "Copia la onda · " + NameOf(challenge.Difficulty), 36, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(484f, -38f), new Vector2(700f, 50f)));
        info = UIKit.Shade(UIKit.Label(ui, "", 25, UIKit.Muted, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(484f, -78f), new Vector2(700f, 40f)));

        // medidor de coincidencia
        RectTransform m = UIKit.Place(UIKit.Node(ui, "Medidor"), UIKit.Top, new Vector2(0f, -70f), new Vector2(140f, 140f));
        Image bg = UIKit.Image(m, "Fondo", Res.Sprite("UI/circulo"), UIKit.Alpha(UIKit.Ink, 0.92f));
        UIKit.Stretch(bg.rectTransform);
        Image tr = UIKit.Image(m, "Riel", Res.Sprite("UI/medidor"), UIKit.PanelLight);
        UIKit.Stretch(tr.rectTransform);
        meter = UIKit.Image(m, "Aro", Res.Sprite("UI/medidor"), UIKit.Mint);
        UIKit.Stretch(meter.rectTransform);
        meter.type = Image.Type.Filled;
        meter.fillMethod = Image.FillMethod.Radial360;
        meter.fillOrigin = (int)Image.Origin360.Top;
        percent = UIKit.Strong(m, "0", 40, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(120f, 60f));

        UIKit.RoundButton(ui, "ic_pista", UIKit.Amber, UIKit.Ink, Hint, UIKit.TopRight, new Vector2(-66f, -56f), 88f);
        UIKit.RoundButton(ui, "ic_reiniciar", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, Retry, UIKit.TopRight, new Vector2(-168f, -56f), 88f);
        UIKit.RoundButton(ui, "ic_info", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, ShowHelp, UIKit.TopRight, new Vector2(-270f, -56f), 88f);

        Image tb = UIKit.Box(ui, "Pista", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.88f), 0.9f);
        UIKit.Place(tb.rectTransform, UIKit.Center, new Vector2(0f, 330f), new Vector2(1180f, 84f));
        tipGroup = UIKit.Group(tb.gameObject);
        tipGroup.alpha = 0f; tipGroup.blocksRaycasts = false;
        tip = UIKit.Fit(UIKit.Label(tb.transform, "", 30, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(1120f, 76f)), 18);
        picker = new SpeakerPicker(speakers, app.Cam, TuningPanel.Create(ui), app.IsTouch);
        RefreshInfo();
    }

    void ShowHelp()
    {
        paused = true;
        SaveSystem.Data.challengeHelpSeen = true;
        SaveSystem.Save();
        string can = challenge.CanPhase ? "Arrastra las bocinas por su riel. Tócalas para cambiar su tono y su desfase." : "Arrastra las dos bocinas por su riel.";
        app.ShowHelp("Copia la onda", "ic_copia", UIKit.Amber, new[]
        {
            "La línea de guiones blancos es el canal que hay que copiar.",
            can,
            "Cuando tu canal de luz quede justo dentro de la línea, el medidor llega a 90 % y ganas."
        }, () => paused = false);
    }

    void Tip(string s, float time = 5f) { tip.text = s; tipT = time; }
    void RefreshInfo() { info.text = "Ajustes " + tracker.Adjustments + "  ·  meta " + challenge.Par + "  ·  " + UIKit.Seconds(tracker.AttemptTime) + (hints > 0 ? "  ·  pistas " + hints : ""); }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (!solved && !paused) { clock += dt; tracker.Tick(dt); picker.Tick(); RefreshInfo(); if (Input.GetKeyDown(KeyCode.R)) Retry(); }
        WaveField f = field.Field;
        for (int i = 0; i < 2; i++) { speakers[i].Animate(clock, f.Settings.BeatHz, dt); f.SetEmitter(i, speakers[i].State); if (speakers[i].Dragging && Sfx.I != null) Sfx.I.Rail(speakers[i].RailSpeed, dt); }
        field.Redraw(clock, true);
        target.Alpha = Mathf.MoveTowards(target.Alpha, solved ? 0f : 1f, dt * 2f);
        target.Redraw(clock);
        match = PatternMatcher.Match(f.Envelope, target.Target.Envelope, f.Settings.EdgeMax);
        shown = Mathf.Lerp(shown, match, 1f - Mathf.Exp(-dt * 9f));
        bool ok = match >= ChallengeGenerator.MatchToWin;
        meter.fillAmount = shown;
        meter.color = ok ? UIKit.Amber : Color.Lerp(UIKit.Coral, UIKit.Mint, Mathf.InverseLerp(0.4f, 0.88f, shown));
        percent.text = Mathf.RoundToInt(shown * 100f).ToString();
        tipT = Mathf.Max(0f, tipT - dt);
        tipGroup.alpha = Mathf.MoveTowards(tipGroup.alpha, tipT > 0f ? 1f : 0f, dt * 5f);

        if (!solved && !paused)
        {
            hold = ok && !picker.Dragging ? hold + dt : 0f;
            if (hold >= ChallengeGenerator.HoldToWin) Win();
        }
        else if (solved) { float b = solvedT; solvedT += dt; if (b < 0.9f && solvedT >= 0.9f) ShowWin(); }

        // entre más cerca, más se calla
        app.Synth.SetCount(2);
        for (int i = 0; i < 2; i++) app.Synth.SetVoice(i, 110f * speakers[i].Harmonic, 1f);
        app.Synth.SetMaster(solved || paused ? 0f : (1f - match) * 0.30f);
    }

    // Marca en su riel dónde va la bocina que está mal, o dice qué le falta.
    void Hint()
    {
        if (solved) return;
        hints++;
        RefreshInfo();
        for (int i = 0; i < 2; i++) if (speakers[i].Notch != challenge.TargetNotch[i]) { speakers[i].ShowHint(Challenge.NotchT(challenge.TargetNotch[i])); Tip("La marca muestra dónde va esa bocina."); return; }
        for (int i = 0; i < 2; i++) if (speakers[i].Harmonic != challenge.TargetH[i]) { picker.Select(speakers[i]); Tip("Las posiciones ya están. Prueba otro tono en esta bocina."); return; }
        if (challenge.CanPhase) for (int i = 0; i < 2; i++) if (speakers[i].PhaseStep != challenge.TargetPh[i]) { picker.Select(speakers[i]); Tip("Posiciones y tonos ya están. Falta el desfase de esta bocina."); return; }
        Tip("Ya está todo en su lugar. Suelta la bocina y espera a que se llene el medidor.");
    }

    void Retry()
    {
        if (solved) return;
        foreach (SpeakerController s in speakers) { s.ResetState(); s.HideHint(); }
        picker.Select(null);
        tracker.StartAttempt();
        clock = 0.0;
        RefreshInfo();
    }

    int earned;
    void Win()
    {
        solved = true;
        picker.Select(null);
        foreach (SpeakerController s in speakers) { s.HideHint(); Fx.I.Burst(s.Position, UIKit.Amber, 14, 4f, 0.3f, true); }
        field.Hit(Vector2.zero, 0.8f);
        Haptics.Win();
        if (Sfx.I != null) Sfx.I.Play("ganar", 0.8f);
        bool first = daily && !SaveSystem.DailyDoneToday();
        earned = first ? Rewards.Daily : Rewards.Challenge;
        SaveSystem.Data.challengesSolved++;
        SaveSystem.Data.sparks += earned;
        SaveSystem.AddPoints(Skill.Espacial | Skill.Planeacion | (challenge.CanTune ? Skill.Flexibilidad : Skill.None), 1);
        if (daily) SaveSystem.RecordDaily();
        SaveSystem.Save();
    }

    void ShowWin()
    {
        bool fast = tracker.AttemptTime <= 90f, master = tracker.Adjustments <= challenge.Par + 2 && hints == 0;
        string line = UIKit.Seconds(tracker.AttemptTime) + "   ·   " + tracker.Adjustments + (tracker.Adjustments == 1 ? " ajuste" : " ajustes") + " (meta " + challenge.Par + ")";
        if (daily) { int n = SaveSystem.CurrentStreak(); line += "\nRacha de " + n + (n == 1 ? " día" : " días") + ". Mañana hay otro."; }
        ChallengeDifficulty d = challenge.Difficulty;
        app.ShowResult(ui, daily ? "¡Reto del día resuelto!" : "¡Copiaste la onda!", new[] { "Resuelto", "Rápido", "Plan maestro" }, new[] { true, fast, master }, line, earned,
                       daily ? "Reto libre" : "Otro reto", () => app.PlayChallenge(false, d), () => app.ShowModes());
    }
}
