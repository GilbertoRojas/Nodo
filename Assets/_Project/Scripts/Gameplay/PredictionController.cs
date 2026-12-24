using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Adivina el silencio. Se ven las crestas y los valles de cada bocina, pero no el campo.
// El jugador marca tres lugares donde cree que las ondas se cancelan y luego revela.
// Una marca al azar cae en silencio más o menos una de cada tres veces, así que quien razona se nota.
public class PredictionController : MonoBehaviour
{
    const int Rounds = 5, MarksPerRound = 3;

    NodoApp app;
    RectTransform ui;
    FieldView field;
    CrestView crests;
    Transform roundRoot;
    Prng rng;
    readonly List<SpeakerController> speakers = new List<SpeakerController>();
    readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> samples = new List<SpriteRenderer>();
    int round, score, roundScore;
    bool revealed, paused;
    double clock;
    Text roundLabel, scoreLabel, help;
    readonly Image[] pips = new Image[MarksPerRound];
    Button reveal, next;

    public static PredictionController Create(NodoApp app, Transform root, RectTransform ui)
    {
        var go = new GameObject("Adivina el silencio");
        go.transform.SetParent(root, false);
        var p = go.AddComponent<PredictionController>();
        p.app = app; p.ui = ui;
        p.Build();
        return p;
    }

    void Build()
    {
        rng = new Prng(Environment.TickCount & 0x7fffffff);
        app.Rig.Fit(16f, null, 0.95f, 1.05f);
        field = FieldView.Create(transform, app.Cam, 1);
        field.Visibility = 0f;
        crests = CrestView.Create(transform, app.Cam, new[] { UIKit.Sky, UIKit.Amber });
        PointerService.Reset();
        if (Music.I != null) Music.I.Play("menu");

        UIKit.RoundButton(ui, "ic_izq", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, () => app.ShowModes(), UIKit.TopLeft, new Vector2(66f, -56f), 88f, true);
        UIKit.Shade(UIKit.Title(ui, "Adivina el silencio", 36, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(484f, -38f), new Vector2(700f, 50f)));
        roundLabel = UIKit.Shade(UIKit.Label(ui, "", 25, UIKit.Muted, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(484f, -78f), new Vector2(700f, 40f)));
        scoreLabel = UIKit.Shade(UIKit.Title(ui, "", 56, UIKit.Amber, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -56f), new Vector2(500f, 80f)));
        UIKit.RoundButton(ui, "ic_info", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, ShowHelp, UIKit.TopRight, new Vector2(-66f, -56f), 88f);
        Image hb = UIKit.Box(ui, "Ayuda", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.86f), 0.9f);
        UIKit.Place(hb.rectTransform, UIKit.Bottom, new Vector2(-190f, 62f), new Vector2(1130f, 92f));
        help = UIKit.Fit(UIKit.Label(hb.transform, "", 28, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Center, new Vector2(80f, 0f), new Vector2(900f, 84f)), 16);
        for (int i = 0; i < MarksPerRound; i++) pips[i] = UIKit.Icon(hb.transform, "ic_adivina", UIKit.PanelLight, UIKit.Left, new Vector2(50f + i * 52f, 0f), 46f);
        reveal = UIKit.BigButton(ui, "Revelar", 38, UIKit.Mint, Reveal, UIKit.Bottom, new Vector2(550f, 62f), new Vector2(310f, 104f));
        next = UIKit.BigButton(ui, "Siguiente", 38, UIKit.Amber, NextRound, UIKit.Bottom, new Vector2(550f, 62f), new Vector2(310f, 104f));
        NewRound();
        if (!SaveSystem.Data.predictHelpSeen) ShowHelp();
    }

    void ShowHelp()
    {
        paused = true;
        SaveSystem.Data.predictHelpSeen = true;
        SaveSystem.Save();
        app.ShowHelp("Adivina el silencio", "ic_adivina", UIKit.Sky, new[]
        {
            "Cada bocina manda crestas (línea llena) y valles (línea de puntos).",
            "Donde la cresta de una cruza el valle de la otra, las ondas se borran: ahí hay silencio.",
            "Busca un cruce de línea llena con línea de puntos del otro color y toca ahí. Son tres marcas por ronda."
        }, () => paused = false);
    }

    void NewRound()
    {
        if (roundRoot != null) Destroy(roundRoot.gameObject);
        roundRoot = new GameObject("Ronda").transform;
        roundRoot.SetParent(transform, false);
        marks.Clear(); samples.Clear(); speakers.Clear();
        revealed = false;
        roundScore = 0;
        clock = 0.0;
        // dos bocinas con el mismo tono, para que el patrón quede quieto
        WaveField f = field.Field;
        var e = new EmitterState[2];
        for (int tries = 0; tries < 60; tries++)
        {
            int h = rng.Range(0, 3) == 0 ? 2 : 1;
            e[0] = new EmitterState(rng.Range(-6.5f, -2f), rng.Range(-3.4f, 3.4f), h, 0);
            e[1] = new EmitterState(rng.Range(2f, 6.5f), rng.Range(-3.4f, 3.4f), h, rng.Range(0, 8));
            for (int i = 0; i < 2; i++) f.SetEmitter(i, e[i]);
            f.SetEmitterCount(2);
            f.Evaluate(0.0);
            float s = f.SilentRatio();
            if (s > 0.22f && s < 0.4f) break;
        }
        for (int i = 0; i < 2; i++)
        {
            SpeakerController s = SpeakerController.Create(roundRoot, SpeakerDef.Fixed(e[i].X, e[i].Y, e[i].Harmonic, e[i].PhaseStep), "Bocina " + (i + 1));
            s.Configure(false, false, false);
            speakers.Add(s);
        }
        if (round == 0) ShowExample(f);
        roundLabel.text = "Ronda " + (round + 1) + " de " + Rounds;
        scoreLabel.text = score.ToString();
        help.text = round == 0 ? "Las marcas claras son un ejemplo: cresta con valle. Ahora busca tú otros tres cruces." : "Toca tres cruces de línea llena con línea de puntos del otro color.";
        reveal.gameObject.SetActive(true);
        next.gameObject.SetActive(false);
        RefreshPips();
    }

    // En la primera ronda se señalan dos cruces de verdad, para que se entienda qué buscar.
    void ShowExample(WaveField f)
    {
        int found = 0;
        for (int tries = 0; tries < 4000 && found < 2; tries++)
        {
            float x = rng.Range(-6.8f, 6.8f), y = rng.Range(-3.8f, 3.8f);
            EmitterState a = f.EmitterAt(0), b = f.EmitterAt(1);
            float da = Mathf.Sqrt((x - a.X) * (x - a.X) + (y - a.Y) * (y - a.Y)), db = Mathf.Sqrt((x - b.X) * (x - b.X) + (y - b.Y) * (y - b.Y));
            float lam = f.Settings.BaseWavelength / a.Harmonic;
            float ca = Mathf.Cos(2f * Mathf.PI * da / lam - a.PhaseStep * Mathf.PI / 4f), cb = Mathf.Cos(2f * Mathf.PI * db / lam - b.PhaseStep * Mathf.PI / 4f);
            if (!((ca > 0.995f && cb < -0.995f) || (ca < -0.995f && cb > 0.995f)) || da < 1.2f || db < 1.2f) continue;
            if (found == 1 && ((Vector2)samples[0].transform.position - new Vector2(x, y)).magnitude < 3f) continue;
            SpriteRenderer s = SpriteFactory.Add(roundRoot, "Ejemplo", Res.World("Piezas/onda", 1.15f), 9, new Color(1f, 1f, 1f, 0.9f));
            s.transform.position = new Vector3(x, y, 0f);
            samples.Add(s);
            found++;
        }
    }

    void RefreshPips()
    {
        for (int i = 0; i < MarksPerRound; i++) pips[i].color = i < marks.Count ? UIKit.Amber : UIKit.PanelLight;
        UIKit.Enable(reveal, marks.Count == MarksPerRound);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        clock += dt;
        if (!revealed && !paused) HandleInput();
        field.Visibility = Mathf.MoveTowards(field.Visibility, revealed ? 1f : 0f, dt * 2.2f);
        crests.Alpha = Mathf.MoveTowards(crests.Alpha, revealed ? 0.30f : 1f, dt * 2f);
        field.Redraw(0.0, false);
        // las crestas se quedan quietas: el cruce que se ve es el que cuenta
        crests.Redraw(field.Field, 0.0);
        foreach (SpeakerController s in speakers) s.Animate(clock, field.Field.Settings.BeatHz, dt);
        foreach (SpriteRenderer s in samples) { s.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin((float)clock * 5f)); if (revealed) s.enabled = false; }
        app.Synth.SetMaster(0f);
    }

    void HandleInput()
    {
        PointerService.Pointer p = PointerService.Read();
        if (!p.Down || p.StartedOverUI) return;
        Vector2 w = app.Cam.ScreenToWorldPoint(p.Screen);
        if (Mathf.Abs(w.x) > 8f || Mathf.Abs(w.y) > 4.5f) return;
        // tocar una marca la quita
        for (int i = 0; i < marks.Count; i++)
        {
            if ((marks[i].transform.position - (Vector3)w).magnitude > 0.55f) continue;
            Destroy(marks[i].gameObject);
            marks.RemoveAt(i);
            RefreshPips();
            if (Sfx.I != null) Sfx.I.Back();
            return;
        }
        if (marks.Count >= MarksPerRound) return;
        SpriteRenderer m = SpriteFactory.Add(roundRoot, "Marca", Res.World("Piezas/marca", 0.95f), 12, UIKit.Bone);
        m.transform.position = w;
        marks.Add(m);
        Fx.I.Ring(w, UIKit.Bone, 0.1f, 0.7f, 0.3f);
        if (Sfx.I != null) Sfx.I.Button();
        RefreshPips();
    }

    void Reveal()
    {
        if (revealed || marks.Count < MarksPerRound) return;
        revealed = true;
        WaveField f = field.Field;
        for (int i = 0; i < marks.Count; i++)
        {
            Vector2 p = marks[i].transform.position;
            bool ok = f.SampleAt(p.x, p.y, 0.0) < f.Settings.EdgeMax;
            if (ok) roundScore++;
            Color c = ok ? UIKit.Mint : UIKit.Coral;
            marks[i].color = c;
            pips[i].color = c;
            Fx.I.Burst(p, c, ok ? 14 : 7, ok ? 3.6f : 1.8f, 0.3f, ok);
            Fx.I.Ring(p, c, 0.2f, 1.2f, 0.5f);
        }
        score += roundScore;
        scoreLabel.text = score + "  (+" + roundScore + ")";
        help.text = roundScore == 3 ? "¡Tres de tres! Leíste bien las crestas." : roundScore == 0 ? "Ninguna. Busca línea llena con línea de puntos del otro color." : roundScore + " de 3 en silencio. Los canales son lo que había debajo.";
        reveal.gameObject.SetActive(false);
        next.gameObject.SetActive(true);
        next.GetComponentInChildren<Text>().text = round + 1 < Rounds ? "Siguiente" : "Terminar";
        if (Sfx.I != null) Sfx.I.Play(roundScore >= 2 ? "chispa" : "eco_hambre", 0.7f);
        SaveSystem.AddPoints(Skill.Espacial, 1);
    }

    void NextRound()
    {
        round++;
        if (round < Rounds) { NewRound(); return; }
        next.gameObject.SetActive(false);
        SaveData d = SaveSystem.Data;
        bool record = score > d.predictBest;
        d.predictBest = Mathf.Max(d.predictBest, score);
        d.predictGames++;
        int earned = score >= 12 ? Rewards.PredictGood : score >= 8 ? Rewards.PredictGood / 2 : 0;
        SaveSystem.AddSparks(earned);
        if (Sfx.I != null) Sfx.I.Play("ganar", 0.7f);
        string msg = (record ? "¡Tu mejor marca!" : "Tu mejor marca: " + d.predictBest) + "\nAl azar se sacan como 5. Arriba de eso ya estás leyendo las ondas.";
        app.ShowResult(ui, score + " de " + Rounds * MarksPerRound, new[] { "Más de 5", "Más de 8", "12 o más" }, new[] { score > 5, score > 8, score >= 12 }, msg, earned, "Otra vez", () => app.PlayPrediction(), () => app.ShowModes());
    }
}
