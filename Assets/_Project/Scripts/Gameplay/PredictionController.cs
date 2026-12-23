using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Adivina el silencio. Se ven las bocinas y sus crestas, pero no el campo.
// El jugador pone tres marcas donde cree que las ondas se cancelan, revela y gana puntos.
// Una marca al azar cae en silencio más o menos una de cada tres veces, así que quien razona se nota.
public class PredictionController : MonoBehaviour
{
    const int Rounds = 5;
    const int MarksPerRound = 3;

    NodoApp app;
    RectTransform ui;
    FieldRenderer field;
    CrestRenderer crests;
    Transform roundRoot;
    Prng rng;
    readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
    int round, score, roundScore;
    bool revealed;
    double clock;

    Text roundLabel, scoreLabel, help;
    Button revealButton, nextButton;
    GameObject endPanel;

    public static PredictionController Create(NodoApp app, Transform root, RectTransform ui)
    {
        var go = new GameObject("Adivina el silencio");
        go.transform.SetParent(root, false);
        var p = go.AddComponent<PredictionController>();
        p.app = app;
        p.ui = ui;
        p.Build();
        return p;
    }

    void Build()
    {
        rng = new Prng(Environment.TickCount & 0x7fffffff);
        var f = new GameObject("Campo");
        f.transform.SetParent(transform, false);
        f.AddComponent<SpriteRenderer>();
        field = f.AddComponent<FieldRenderer>();
        field.Visibility = 0f;

        var c = new GameObject("Crestas");
        c.transform.SetParent(transform, false);
        c.AddComponent<SpriteRenderer>();
        crests = c.AddComponent<CrestRenderer>();

        PointerService.RightHalfOnly = false;

        roundLabel = UIKit.Label(ui, "", 34, UIKit.Bone, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(260f, -50f), new Vector2(460f, 50f));
        scoreLabel = UIKit.Label(ui, "", 40, UIKit.Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(600f, 60f));
        help = UIKit.Label(ui, "", 28, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1500f, 90f));
        help.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);
        revealButton = UIKit.BoxButton(ui, "Revelar", 36, Reveal, new Vector2(1f, 0f), new Vector2(-170f, 70f), new Vector2(260f, 80f));
        nextButton = UIKit.BoxButton(ui, "Siguiente", 36, NextRound, new Vector2(1f, 0f), new Vector2(-170f, 70f), new Vector2(260f, 80f));
        UIKit.TextButton(ui, "Menú", 36, () => app.ShowMenu(), new Vector2(1f, 1f), new Vector2(-65f, -55f), new Vector2(120f, 60f));
        NewRound();
    }

    void NewRound()
    {
        if (roundRoot != null) Destroy(roundRoot.gameObject);
        roundRoot = new GameObject("Ronda").transform;
        roundRoot.SetParent(transform, false);
        marks.Clear();
        revealed = false;
        roundScore = 0;
        clock = 0.0;
        field.Visibility = 0f;
        crests.Alpha = 1f;

        // dos bocinas con el mismo tono, para que el patrón quede quieto
        WaveField f = field.Field;
        var e = new EmitterState[2];
        for (int tries = 0; tries < 50; tries++)
        {
            int h = rng.Range(0, 3) == 0 ? 1 : 2;
            float ax = rng.Range(-6.5f, -1.5f), ay = rng.Range(-3.5f, 3.5f);
            float bx = rng.Range(1.5f, 6.5f), by = rng.Range(-3.5f, 3.5f);
            e[0] = new EmitterState(ax, ay, h, 0);
            e[1] = new EmitterState(bx, by, h, rng.Range(0, 8));
            f.SetEmitter(0, e[0]);
            f.SetEmitter(1, e[1]);
            f.SetEmitterCount(2);
            f.Evaluate(0.0);
            float silent = f.SilentRatio();
            if (silent > 0.22f && silent < 0.4f) break;
        }
        for (int i = 0; i < 2; i++)
        {
            SpeakerController s = SpeakerController.Create(roundRoot, SpeakerDef.Fixed(e[i].X, e[i].Y, e[i].Harmonic, e[i].PhaseStep), "Bocina " + (i + 1));
            s.Configure(false, false, false);
        }
        crests.SetEmitters(e, new[] { UIKit.Blue + new Color(0.2f, 0.2f, 0.2f, 0f), UIKit.Yellow });

        roundLabel.text = "Ronda " + (round + 1) + " de " + Rounds;
        scoreLabel.text = "Puntos " + score;
        help.text = "Toca tres lugares donde creas que habrá silencio. Donde la cresta brillante de una bocina\ncruza el valle tenue de la otra, las ondas se cancelan.";
        revealButton.gameObject.SetActive(true);
        revealButton.interactable = false;
        nextButton.gameObject.SetActive(false);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        clock += dt;
        if (!revealed) HandleInput();
        field.Visibility = Mathf.MoveTowards(field.Visibility, revealed ? 1f : 0f, dt * 2f);
        crests.Alpha = Mathf.MoveTowards(crests.Alpha, revealed ? 0.35f : 1f, dt * 2f);
        field.Redraw(0.0);
        crests.Redraw(clock * 0.8);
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
            if (Vector2.Distance(marks[i].transform.position, w) < 0.45f)
            {
                Destroy(marks[i].gameObject);
                marks.RemoveAt(i);
                revealButton.interactable = marks.Count == MarksPerRound;
                return;
            }
        }
        if (marks.Count >= MarksPerRound) return;
        SpriteRenderer m = SpriteFactory.Add(roundRoot, "Marca", Res.Sprite("spr_marca"), 8, Color.white);
        m.transform.position = w;
        marks.Add(m);
        if (Sfx.I != null) Sfx.I.Click();
        revealButton.interactable = marks.Count == MarksPerRound;
    }

    void Reveal()
    {
        if (revealed || marks.Count < MarksPerRound) return;
        revealed = true;
        WaveField f = field.Field;
        foreach (SpriteRenderer m in marks)
        {
            Vector2 p = m.transform.position;
            bool silent = f.SampleAt(p.x, p.y, 0.0) < f.Settings.EdgeMax;
            if (silent) roundScore++;
            m.color = silent ? FieldRenderer.NodeColor : FieldRenderer.NoiseColor;
            m.transform.localScale = Vector3.one * 1.3f;
            FxBurst.Spawn(p, silent ? FieldRenderer.NodeColor : FieldRenderer.NoiseColor, 8, 1.8f);
        }
        score += roundScore;
        scoreLabel.text = "Puntos " + score + "   (+" + roundScore + ")";
        help.text = roundScore == 3 ? "¡Tres de tres! Leíste bien las crestas."
                  : roundScore == 0 ? "Ninguna en silencio. Fíjate dónde se cruzan cresta y valle."
                  : roundScore + " de 3 en silencio.";
        revealButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(true);
        nextButton.GetComponentInChildren<Text>().text = round + 1 < Rounds ? "Siguiente" : "Terminar";
        SaveSystem.AddPoints(Skill.Espacial, 1);
    }

    void NextRound()
    {
        round++;
        if (round < Rounds) { NewRound(); return; }
        Finish();
    }

    void Finish()
    {
        nextButton.gameObject.SetActive(false);
        SaveData d = SaveSystem.Data;
        bool record = score > d.predictBest;
        d.predictBest = Mathf.Max(d.predictBest, score);
        d.predictGames++;
        SaveSystem.Save();

        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Final"));
        endPanel = root.gameObject;
        UIKit.Backdrop(root, new Color(0f, 0f, 0f, 0.6f));
        Image p = UIKit.PanelBox(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 480f));
        UIKit.Label(p.transform, score + " de " + (Rounds * MarksPerRound), 90, UIKit.Yellow, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 120f));
        string msg = record ? "¡Tu mejor marca!" : "Tu mejor marca: " + d.predictBest;
        msg += "\nAl azar se sacan como 5. Arriba de eso ya estás leyendo las ondas.";
        UIKit.Label(p.transform, msg, 30, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(820f, 120f));
        UIKit.BoxButton(p.transform, "Otra vez", 32, () => app.PlayPrediction(), new Vector2(0.5f, 0f), new Vector2(-170f, 70f), new Vector2(280f, 70f));
        UIKit.BoxButton(p.transform, "Menú", 32, () => app.ShowMenu(), new Vector2(0.5f, 0f), new Vector2(170f, 70f), new Vector2(280f, 70f));
    }
}
