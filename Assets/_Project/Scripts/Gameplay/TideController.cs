using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Marea: el modo sin fin. Los canales no dejan de moverse y cada vez van más rápido.
// Hay que mantenerse en el silencio y juntar chispas. Un solo intento: cuando se cierra el aro, se acabó.
public class TideController : MonoBehaviour
{
    NodoApp app;
    RectTransform ui;
    FieldView field;
    PlayerController player;
    SpeakerController sa, sb;
    readonly List<SentinelView> guards = new List<SentinelView>();
    readonly List<SentinelDef> guardDefs = new List<SentinelDef>();
    SparkView spark;
    Text scoreText, bestText, waveText;
    CanvasGroup waveGroup;
    Image flash;
    double clock;
    float angleA, angleB, time, over, waveT, flashT, sparkAge, synth;
    int score, wave;
    bool dead, paused, finished;
    GameObject pausePanel;

    public int Score { get { return score; } }
    public bool Dead { get { return dead; } }
    public PlayerController Player { get { return player; } }

    public static TideController Create(NodoApp app, Transform root, RectTransform ui)
    {
        var go = new GameObject("Marea");
        go.transform.SetParent(root, false);
        var t = go.AddComponent<TideController>();
        t.app = app; t.ui = ui;
        t.Build();
        return t;
    }

    void Build()
    {
        app.Rig.Fit(16f, null);
        field = FieldView.Create(transform, app.Cam, 0);
        sa = SpeakerController.Create(transform, SpeakerDef.Fixed(-5f, 0f, 1), "Bocina A");
        sb = SpeakerController.Create(transform, SpeakerDef.Fixed(5f, 0f, 1), "Bocina B");
        sa.Configure(false, false, false); sb.Configure(false, false, false);
        angleA = Mathf.PI; angleB = 0.35f;
        PointerService.Reset();
        if (app.IsTouch) FloatingJoystick.Create(ui);

        flash = UIKit.Image(ui, "Destello", null, Color.clear);
        UIKit.Stretch(flash.rectTransform);
        UIKit.RoundButton(ui, "ic_pausa", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, () => SetPaused(!paused), UIKit.TopRight, new Vector2(-66f, -56f), 88f);
        UIKit.Shade(UIKit.Title(ui, "Marea", 36, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(382f, -38f), new Vector2(700f, 50f)));
        bestText = UIKit.Shade(UIKit.Label(ui, "", 25, UIKit.Muted, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(382f, -78f), new Vector2(700f, 40f)));
        Image chip = UIKit.Image(ui, "Chispa", Res.Sprite("Piezas/chispa"), UIKit.Hex("FFE08A"));
        UIKit.Place(chip.rectTransform, UIKit.Top, new Vector2(-58f, -58f), new Vector2(84f, 84f));
        scoreText = UIKit.Shade(UIKit.Title(ui, "0", 72, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Top, new Vector2(98f, -58f), new Vector2(200f, 90f)));
        waveText = UIKit.Shade(UIKit.Title(ui, "", 64, UIKit.Amber, TextAnchor.MiddleCenter, UIKit.Center, new Vector2(0f, 190f), new Vector2(1200f, 90f)));
        waveGroup = UIKit.Group(waveText.gameObject);
        waveGroup.blocksRaycasts = false;

        player = PlayerController.Create(transform);
        player.Died += OnDied;
        clock = 0.0;
        MoveSpeakers(0f);
        player.Place(CalmSpot(Vector2.zero, 0f, 3f, 0f), 16f);
        NextSpark();
        field.Reveal(player.Position, 15f);
        Announce("Junta chispas. No dejes el canal.");
        RefreshBest();
        if (Music.I != null) Music.I.Play("capitulo2");
        if (!SaveSystem.Data.tideHelpSeen) ShowHelp();
    }

    void ShowHelp()
    {
        paused = true;
        SaveSystem.Data.tideHelpSeen = true;
        SaveSystem.Save();
        app.ShowHelp("Marea", "ic_marea", UIKit.Coral, new[]
        {
            "Los canales de silencio se mueven solos. Quédate adentro y muévete con ellos.",
            "Cada chispa vale un punto. Aparecen donde va a haber silencio.",
            "Cada cinco chispas la marea sube: todo va más rápido y llegan centinelas. Solo hay un intento."
        }, () => paused = false);
    }

    void RefreshBest() { bestText.text = "Ola " + (wave + 1) + "  ·  tu récord: " + SaveSystem.Data.tideBest; }
    void Announce(string s) { waveText.text = s; waveT = 2.4f; }

    float Speed { get { return 0.10f + Mathf.Min(wave, 12) * 0.017f; } }

    // Las dos bocinas dan vueltas por la orilla, cada una a su paso. Eso arrastra los canales sin que nunca se pierdan.
    static Vector2 Orbit(float a, float rx, float ry) { return new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry); }

    void MoveSpeakers(float dt)
    {
        angleA += dt * Speed;
        angleB -= dt * Speed * 0.73f;
        Vector2 a = Orbit(angleA, 6.9f, 3.7f), b = Orbit(angleB, 6.9f, 3.7f);
        // si se acercan demasiado, el patrón se vuelve una sola franja enorme: se empujan un poco
        Vector2 d = b - a;
        if (d.magnitude < 3.2f) { Vector2 push = d.normalized * (3.2f - d.magnitude) * 0.5f; a -= push; b += push; }
        sa.transform.localPosition = a;
        sb.transform.localPosition = b;
        WaveField f = field.Field;
        f.SetEmitter(0, sa.State);
        f.SetEmitter(1, sb.State);
        f.SetEmitter(2, new EmitterState(0f, -34f, 1, 0, 0.55f)); // el rugido de fondo, para que los canales no sean simétricos
        f.SetEmitterCount(3);
    }

    // Qué tan fuerte va a sonar un punto dentro de "ahead" segundos.
    float Future(Vector2 p, float ahead)
    {
        float a = angleA + ahead * Speed, b = angleB - ahead * Speed * 0.73f;
        Vector2 pa = Orbit(a, 6.9f, 3.7f), pb = Orbit(b, 6.9f, 3.7f), pm = new Vector2(0f, -34f);
        float k = 2f * Mathf.PI / 6f, da = k * (p - pa).magnitude, db = k * (p - pb).magnitude, dm = k * (p - pm).magnitude;
        float c = Mathf.Cos(da) + Mathf.Cos(db) + 0.55f * Mathf.Cos(dm), s = Mathf.Sin(da) + Mathf.Sin(db) + 0.55f * Mathf.Sin(dm);
        return Mathf.Sqrt(c * c + s * s) / 2.55f;
    }

    // Un punto callado, a cierta distancia de otro.
    Vector2 CalmSpot(Vector2 from, float min, float max, float ahead)
    {
        Vector2 best = from;
        float bestV = 9f;
        for (int i = 0; i < 220; i++)
        {
            Vector2 p = new Vector2(Random.Range(-7.2f, 7.2f), Random.Range(-3.8f, 3.8f));
            float d = (p - from).magnitude;
            if (d < min || d > max) continue;
            float v = Mathf.Max(Future(p, ahead), Future(p, ahead + 0.8f));
            if (v < bestV) { bestV = v; best = p; }
            if (v < 0.16f) break;
        }
        return best;
    }

    void NextSpark()
    {
        if (spark != null) Destroy(spark.gameObject);
        Vector2 p = CalmSpot(player.Position, 2.4f, 6.5f, 2.2f);
        spark = SparkView.Create(transform, new SparkDef(p.x, p.y), 0);
        sparkAge = 0f;
        Fx.I.Ring(p, UIKit.Hex("FFE08A"), 1.4f, 0.2f, 0.5f);
    }

    void AddGuard()
    {
        bool vertical = guards.Count % 2 == 0;
        float at = guards.Count % 4 < 2 ? 1f : -1f;
        var d = vertical ? new SentinelDef(3.4f * at, 3.8f, 3.4f * at, -3.8f, 9f, 0f) : new SentinelDef(-7f, 2.2f * at, 7f, 2.2f * at, 14f, 0f);
        // que no nazca encima de Sil
        for (int i = 0; i < 8; i++)
        {
            float x, y;
            d.At(clock, out x, out y);
            if ((new Vector2(x, y) - player.Position).magnitude > 3f) break;
            d.Offset += 0.125f;
        }
        guardDefs.Add(d);
        guards.Add(SentinelView.Create(transform, d));
    }

    void Update()
    {
        float real = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float dt = paused || dead ? 0f : real;
        clock += dt;
        time += dt;
        MoveSpeakers(dt);
        WaveField f = field.Field;
        if (dt > 0f)
        {
            player.ClearSolids();
            player.Tick(MoveInput.Read(), f, clock, dt, 0.8f);
            if (!dead) for (int i = 0; i < guards.Count; i++) if ((guards[i].Position - player.Position).magnitude < SentinelDef.KillRadius) { player.Kill("centinela"); break; }
            sparkAge += dt;
            if (!dead && (new Vector2(spark.Def.X, spark.Def.Y) - player.Position).magnitude < SparkDef.Radius) Collect();
            else if (!dead && sparkAge > 9f) NextSpark(); // si nadie la recoge, se va a otro lado
            player.Animate(real);
        }
        field.Redraw(clock, false);
        sa.Animate(clock, f.Settings.BeatHz, real);
        sb.Animate(clock, f.Settings.BeatHz, real);
        spark.Tick(real);
        foreach (SentinelView g in guards) g.Tick(clock, real);

        waveT = Mathf.Max(0f, waveT - real);
        waveGroup.alpha = Mathf.Clamp01(waveT / 0.5f);
        flashT = Mathf.Max(0f, flashT - real);
        flash.color = UIKit.Alpha(UIKit.Coral, flashT * 1.1f);
        bool live = dt > 0f;
        float e = player.LocalEnvelope;
        synth = Mathf.MoveTowards(synth, live ? e * e * 0.8f : 0f, real * 5f);
        app.Synth.SetCount(2);
        for (int i = 0; i < 2; i++) app.Synth.SetVoice(i, 110f, 1f);
        app.Synth.SetMaster(synth);
        app.Synth.SetAlarm(400f + 800f * player.Endurance, live && player.Endurance > 0.35f ? player.Endurance * 0.8f : 0f);
        if (Music.I != null) Music.I.SetNoise(live ? Mathf.InverseLerp(0.25f, 0.9f, e) : 0f);
        if (Sfx.I != null) Sfx.I.Steps(live && player.Band != FieldBand.Antinode && player.Speed > 0.7f, real);
        if (dead && !finished) { over += real; if (over > 1.0f) Finish(); }
    }

    void Collect()
    {
        score++;
        scoreText.text = score.ToString();
        Vector2 p = spark.transform.position;
        Fx.I.Burst(p, UIKit.Hex("FFE08A"), 12, 4f, 0.3f, true);
        Fx.I.Ring(p, UIKit.Hex("FFE08A"), 0.2f, 1.2f, 0.45f);
        player.View.Pop(0.28f);
        if (Sfx.I != null) Sfx.I.Play("chispa", 0.75f, 0.9f + 0.06f * (score % 5));
        Haptics.Tap();
        if (score % 5 == 0)
        {
            wave++;
            Announce("Sube la marea · ola " + (wave + 1));
            field.SetTheme(wave % FieldTheme.Count);
            field.Hit(player.Position, 0.7f);
            app.Rig.Shake(0.4f);
            if (Sfx.I != null) Sfx.I.Play("etapa", 0.5f);
            if (wave == 1 || wave == 3 || wave == 5) AddGuard();
        }
        RefreshBest();
        NextSpark();
    }

    void OnDied(string cause)
    {
        dead = true;
        flashT = 0.4f;
        Vector2 p = player.Position;
        Fx.I.Burst(p, player.View.BodyColor, 24, 6f, 0.36f);
        Fx.I.Ring(p, UIKit.Coral, 0.2f, 3f, 0.7f);
        field.Hit(p, 1f);
        app.Rig.Shake(0.9f);
        if (Sfx.I != null) Sfx.I.Play("muerte", 0.9f);
        Haptics.Hit();
    }

    void Finish()
    {
        finished = true;
        SaveData d = SaveSystem.Data;
        bool record = score > d.tideBest;
        d.tideBest = Mathf.Max(d.tideBest, score);
        d.tideGames++;
        int earned = Rewards.Tide(score);
        SaveSystem.AddPoints(Skill.Reflejos | Skill.Ritmo, 1);
        SaveSystem.AddSparks(earned);
        string line = (record && score > 0 ? "¡Nuevo récord!" : "Tu récord: " + d.tideBest) + "   ·   ola " + (wave + 1) + "   ·   " + UIKit.Seconds(time);
        app.ShowResult(ui, score == 1 ? "1 chispa" : score + " chispas", new[] { "5 chispas", "15 chispas", "30 chispas" }, new[] { score >= 5, score >= 15, score >= 30 }, line, earned, "Otra vez", () => app.PlayTide(), () => app.ShowModes());
    }

    // El botón de atrás del celular o Esc.
    public void Back() { if (finished) app.ShowModes(); else SetPaused(!paused); }

    void SetPaused(bool on)
    {
        if (dead) return;
        paused = on;
        if (Music.I != null) Music.I.SetDuck(on ? 0.45f : 1f);
        if (pausePanel != null) { Destroy(pausePanel); pausePanel = null; }
        if (!on) return;
        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Pausa"));
        pausePanel = root.gameObject;
        UIKit.Backdrop(root, new Color(0.02f, 0.03f, 0.08f, 0.72f));
        Image p = UIKit.PanelBox(root, "Panel", UIKit.Center, Vector2.zero, new Vector2(720f, 560f));
        UIKit.Title(p.transform, "Pausa", 72, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -84f), new Vector2(600f, 90f));
        UIKit.BigButton(p.transform, "Continuar", 42, UIKit.Mint, () => SetPaused(false), UIKit.Top, new Vector2(0f, -210f), new Vector2(540f, 116f), "ic_jugar");
        UIKit.BigButton(p.transform, "Empezar de nuevo", 36, UIKit.PanelLight, () => app.PlayTide(), UIKit.Top, new Vector2(0f, -340f), new Vector2(540f, 104f), "ic_reiniciar");
        UIKit.BigButton(p.transform, "Salir", 36, UIKit.PanelLight, () => app.ShowModes(), UIKit.Top, new Vector2(0f, -458f), new Vector2(540f, 104f), "ic_salir");
        UIKit.Enter((RectTransform)p.transform.parent);
    }

    void OnApplicationPause(bool outside) { if (outside && !dead && !paused) SetPaused(true); }

    void OnDestroy()
    {
        if (app != null && app.Synth != null) app.Synth.Silence();
        if (Sfx.I != null) Sfx.I.SilenceLoops();
        if (Music.I != null) { Music.I.SetNoise(0f); Music.I.SetDuck(1f); }
    }
}
