using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Todo lo que se ve encima del nivel: marcador, avisos, manita del tutorial, pausa y tarjeta final.
public class GameHud : MonoBehaviour
{
    GameController game;
    RectTransform ui, layer;
    Text title, info, bossText, hintText, toastText, peekLabel, stageText;
    Text cardNumber, cardName, cardStory;
    CanvasGroup cardGroup, hintGroup, toastGroup;
    RectTransform cardRt, hintRt;
    Image flash, bossFill, bossMark, slowVeil;
    GameObject bossRoot, pausePanel, summary;
    readonly Image[] stageDots = new Image[3];
    Button peekButton;
    float cardT = 99f, hintT, toastT, flashT;
    Color flashColor;
    float moved, bossShown;
    TutorialHand hand;

    public RectTransform TuningParent { get { return layer; } }
    public bool SummaryOpen { get { return summary != null; } }

    public static GameHud Create(GameController g, RectTransform ui)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Marcador"));
        var h = root.gameObject.AddComponent<GameHud>();
        h.game = g;
        h.ui = root;
        h.Build();
        return h;
    }

    void Build()
    {
        flash = UIKit.Image(ui, "Destello", null, Color.clear);
        UIKit.Stretch(flash.rectTransform);
        flash.rectTransform.offsetMin = Vector2.one * -400f; flash.rectTransform.offsetMax = Vector2.one * 400f;
        slowVeil = UIKit.Image(ui, "Camara lenta", null, Color.clear);
        UIKit.Stretch(slowVeil.rectTransform);
        slowVeil.rectTransform.offsetMin = Vector2.one * -400f; slowVeil.rectTransform.offsetMax = Vector2.one * 400f;
        layer = UIKit.Stretch(UIKit.Node(ui, "Capa"));

        UIKit.RoundButton(ui, "ic_pausa", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, () => game.SetPaused(!game.Paused), UIKit.TopRight, new Vector2(-66f, -56f), 88f);
        UIKit.RoundButton(ui, "ic_reiniciar", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, () => { if (game.State == GameController.Phase.Playing && !game.Paused) game.Restart(true); }, UIKit.TopRight, new Vector2(-168f, -56f), 88f);
        peekButton = UIKit.RoundButton(ui, "ic_ojo", UIKit.Violet, UIKit.Ink, () => game.Peek(), UIKit.TopRight, new Vector2(-270f, -56f), 88f);
        peekLabel = UIKit.Strong(peekButton.transform, "0", 26, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, -14f), new Vector2(80f, 34f));
        UIKit.Shade(peekLabel);

        title = UIKit.Shade(UIKit.Title(ui, "", 36, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(382f, -38f), new Vector2(700f, 50f)));
        info = UIKit.Shade(UIKit.Label(ui, "", 25, UIKit.Muted, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(382f, -78f), new Vector2(700f, 40f)));

        // medidor de silencio de los niveles de motor
        RectTransform b = UIKit.Place(UIKit.Node(ui, "Silencio"), UIKit.Top, new Vector2(0f, -54f), new Vector2(640f, 84f));
        bossRoot = b.gameObject;
        bossText = UIKit.Shade(UIKit.Strong(b, "", 28, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -16f), new Vector2(700f, 36f)));
        Image track = UIKit.Box(b, "Riel", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.9f), 0.42f);
        UIKit.Place(track.rectTransform, UIKit.Bottom, new Vector2(0f, 20f), new Vector2(560f, 30f));
        bossFill = UIKit.Box(track.transform, "Relleno", "caja_plana", 40f, UIKit.Mint, 0.32f);
        bossFill.rectTransform.anchorMin = Vector2.zero; bossFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        bossFill.rectTransform.offsetMin = new Vector2(5f, 5f); bossFill.rectTransform.offsetMax = new Vector2(-5f, -5f);
        bossMark = UIKit.Image(track.transform, "Meta", null, UIKit.Amber);
        UIKit.Place(bossMark.rectTransform, new Vector2(GameController.SilenceToWin, 0.5f), Vector2.zero, new Vector2(6f, 44f));
        for (int i = 0; i < 3; i++)
        {
            stageDots[i] = UIKit.Image(b, "Etapa", Res.Sprite("UI/circulo"), UIKit.PanelLight);
            UIKit.Place(stageDots[i].rectTransform, UIKit.Right, new Vector2(28f + i * 34f, -20f), new Vector2(24f, 24f));
        }

        // tarjeta de entrada: número, nombre y una línea de la historia
        cardRt = UIKit.Place(UIKit.Node(ui, "Entrada"), UIKit.Center, new Vector2(0f, 60f), new Vector2(1500f, 360f));
        cardGroup = UIKit.Group(cardRt.gameObject);
        cardGroup.blocksRaycasts = false;
        Image veil = UIKit.Box(cardRt, "Velo", "caja_sombra", 70f, new Color(0f, 0.01f, 0.04f, 0.9f), 2f);
        UIKit.Place(veil.rectTransform, UIKit.Center, Vector2.zero, new Vector2(1500f, 470f));
        cardNumber = UIKit.Strong(cardRt, "", 40, UIKit.Amber, TextAnchor.MiddleCenter, UIKit.Center, new Vector2(0f, 104f), new Vector2(900f, 60f));
        cardName = UIKit.Title(cardRt, "", 108, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, new Vector2(0f, 18f), new Vector2(1500f, 140f));
        cardStory = UIKit.Label(cardRt, "", 34, UIKit.Mint, TextAnchor.MiddleCenter, UIKit.Center, new Vector2(0f, -84f), new Vector2(1300f, 60f));

        // pista de cómo se juega el nivel
        Image hb = UIKit.Box(ui, "Pista", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.86f), 0.9f);
        hintRt = hb.rectTransform;
        hintGroup = UIKit.Group(hb.gameObject);
        hintGroup.blocksRaycasts = false;
        hintText = UIKit.Label(hintRt, "", 29, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(1180f, 80f));

        // aviso corto: por qué perdiste, etapa nueva
        RectTransform tr = UIKit.Place(UIKit.Node(ui, "Aviso"), UIKit.Center, new Vector2(0f, 150f), new Vector2(1300f, 90f));
        Image tb = UIKit.Box(tr, "Caja", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.9f), 0.9f);
        UIKit.Stretch(tb.rectTransform);
        toastGroup = UIKit.Group(tr.gameObject);
        toastGroup.blocksRaycasts = false;
        toastText = UIKit.Fit(UIKit.Label(tr, "", 32, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(1240f, 80f)), 18);
        toastGroup.alpha = 0f;
        hand = TutorialHand.Create(ui);
    }

    // ===================== Avisos del juego =====================

    public void OnLevelLoaded()
    {
        int i = game.Index;
        LevelDef lv = game.Level;
        if (summary != null) Destroy(summary);
        ShowPause(false);
        title.text = (i + 1) + ". " + lv.Title + (game.Blind ? "  ·  A ciegas" : "");
        cardNumber.text = "Capítulo " + lv.Chapter + "  ·  Nivel " + (i + 1);
        cardName.text = lv.Title;
        cardStory.text = LevelTexts.Story[i];
        cardT = 0f;
        moved = 0f;
        hintText.text = game.Blind ? "Memoriza el camino. A los tres segundos se apaga el campo. El ojo te deja verlo un momento." : LevelTexts.Hint(i, game.App.IsTouch);
        PlaceHint(lv.WinBySilence);
        hintT = 10.5f;
        bossRoot.SetActive(lv.WinBySilence);
        for (int k = 0; k < 3; k++) stageDots[k].gameObject.SetActive(lv.Stages != null);
        peekButton.gameObject.SetActive(game.Blind);
        peekLabel.text = "0";
        hand.Begin(game);
        RefreshInfo();
        RefreshStages();
    }

    public void OnAttempt() { RefreshInfo(); RefreshStages(); }
    public void OnRestart() { flashColor = game.Field.Theme.Line; flashT = 0.22f; hintT = Mathf.Max(hintT, 3f); }
    public void OnAdjusted(string kind) { RefreshInfo(); hand.OnAdjusted(kind); }
    public void OnSpark() { RefreshInfo(); }
    public void OnPeek() { peekLabel.text = game.Peeks.ToString(); }

    public void OnDied(string cause, int deaths)
    {
        flashColor = game.Field.Theme.Hot;
        flashT = 0.35f;
        if (deaths <= 2 || deaths % 5 == 0) Toast(LevelTexts.Cause(cause), 3.2f);
    }

    public void OnStage()
    {
        RefreshStages();
        flashColor = UIKit.Pink; flashT = 0.35f;
        CoreStage s = game.Level.Stages[game.Stage];
        Toast(s.Second ? "¡Tiene otro corazón! Despertó la otra bocina: llévala encima." : "¡Cambió de voz! Ahora canta en tono " + s.H1 + ". Síguelo antes de que suba el volumen.", 4.5f);
    }

    void Toast(string text, float time) { toastText.text = text; toastT = time; }

    // Va arriba, entre el marcador y los botones, para no tapar la sala. En los niveles de motor ese lugar
    // es del medidor de silencio y la pista baja.
    void PlaceHint(bool below)
    {
        float room = ui.rect.width - (game.Blind ? 850f : 740f);
        hintText.resizeTextForBestFit = false;
        float want = hintText.preferredWidth + 6f, w = Mathf.Min(want, below ? 1240f : Mathf.Max(room, 620f) - 70f);
        hintText.rectTransform.sizeDelta = new Vector2(w, 80f);
        if (want > w) UIKit.Fit(hintText, 18);
        UIKit.Place(hintRt, below ? UIKit.Bottom : UIKit.Top, below ? new Vector2(0f, 66f) : new Vector2(game.Blind ? 70f : 120f, -52f), new Vector2(w + 70f, 84f));
    }

    void RefreshStages()
    {
        if (game.Level == null || game.Level.Stages == null) return;
        for (int i = 0; i < 3; i++) stageDots[i].color = i < game.Stage ? UIKit.Mint : i == game.Stage ? UIKit.Amber : UIKit.PanelLight;
    }

    void RefreshInfo()
    {
        LevelDef lv = game.Level;
        if (lv == null) return;
        string s = "";
        if (lv.Sparks.Length > 0) s += "Chispas " + game.SparksGot + " de " + lv.Sparks.Length + "  ·  ";
        if (lv.ParAdjustments >= 0) s += "Ajustes " + game.Tracker.Adjustments + "  ·  meta " + lv.ParAdjustments;
        else s += UIKit.Seconds(game.Tracker.AttemptTime) + "  ·  meta " + lv.ParTime.ToString("0") + " s";
        if (game.Restarts > 0) s += "  ·  reinicios " + game.Restarts;
        info.text = s;
    }

    public void SetSilence(float ratio, float hold)
    {
        bossShown = Mathf.Lerp(bossShown, ratio, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
        bossFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(bossShown), 1f);
        bool ok = ratio >= GameController.SilenceToWin;
        bossFill.color = ok ? UIKit.Amber : UIKit.Mint;
        bossText.text = ok ? "¡Aguanta! " + Mathf.CeilToInt(Mathf.Clamp01(1f - hold) * 10f) / 10f + " s" : "Sala en silencio " + Mathf.RoundToInt(bossShown * 100f) + " %";
    }

    public void Tick(float dt)
    {
        // la tarjeta entra, se queda y se va; si el jugador ya se mueve, se va antes
        cardT += dt * (moved > 0.6f ? 2.2f : 1f);
        float a = Mathf.Clamp01(cardT / 0.25f) * Mathf.Clamp01((3.0f - cardT) / 0.5f);
        cardGroup.alpha = a;
        cardRt.anchoredPosition = new Vector2(0f, 60f + (1f - Mathf.Clamp01(cardT / 0.4f)) * -30f);
        cardName.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Mathf.Clamp01(cardT / 0.5f));
        if (game.Player != null) moved += game.Player.Speed * dt;

        hintT = Mathf.Max(0f, hintT - dt);
        bool tuningOpen = game.Speakers.Exists(s => s.Dragging);
        hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hintT > 0f && cardT > 1.2f && !tuningOpen && summary == null ? 1f : 0f, dt * 4f);
        // si el panel de ajuste está abajo, la pista se quita del camino
        toastT = Mathf.Max(0f, toastT - dt);
        toastGroup.alpha = Mathf.Clamp01(toastT / 0.4f);
        flashT = Mathf.Max(0f, flashT - dt);
        flash.color = UIKit.Alpha(flashColor, Mathf.Clamp01(flashT / 0.35f) * 0.38f);
        if (game.Level.ParAdjustments < 0 && game.State == GameController.Phase.Playing && !game.Paused) RefreshInfo();
        hand.Tick(dt, moved);
    }

    // ===================== Pausa =====================

    public void ShowPause(bool on)
    {
        if (pausePanel != null) { Destroy(pausePanel); pausePanel = null; }
        if (!on) return;
        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Pausa"));
        pausePanel = root.gameObject;
        UIKit.Backdrop(root, new Color(0.02f, 0.03f, 0.08f, 0.72f));
        Image p = UIKit.PanelBox(root, "Panel", UIKit.Center, Vector2.zero, new Vector2(760f, 790f));
        UIKit.Title(p.transform, "Pausa", 72, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -78f), new Vector2(600f, 90f));
        Text h = UIKit.Label(p.transform, LevelTexts.Hint(game.Index, game.App.IsTouch), 27, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -178f), new Vector2(640f, 100f));
        UIKit.Fit(h, 18);
        UIKit.BigButton(p.transform, "Continuar", 42, UIKit.Mint, () => game.SetPaused(false), UIKit.Top, new Vector2(0f, -300f), new Vector2(560f, 116f), "ic_jugar");
        UIKit.BigButton(p.transform, "Reiniciar", 36, UIKit.PanelLight, () => { game.SetPaused(false); game.Restart(true); }, UIKit.Top, new Vector2(0f, -426f), new Vector2(560f, 104f), "ic_reiniciar");
        UIKit.BigButton(p.transform, "Niveles", 36, UIKit.PanelLight, () => game.App.ShowLevels(game.Index / Levels.PerChapter), UIKit.Top, new Vector2(0f, -542f), new Vector2(560f, 104f), "ic_historia");
        UIKit.BigButton(p.transform, "Menú", 36, UIKit.PanelLight, () => game.App.ShowMenu(), UIKit.Top, new Vector2(0f, -658f), new Vector2(560f, 104f), "ic_casa");
        UIKit.Enter((RectTransform)p.transform.parent);
        if (Sfx.I != null) Sfx.I.Panel();
    }

    // ===================== Tarjeta final =====================

    public void ShowSummary(GameController.Result r)
    {
        LevelDef lv = game.Level;
        int i = game.Index;
        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Resumen"));
        summary = root.gameObject;
        Image bd = UIKit.Backdrop(root, Color.clear);
        UiTween.Run(bd.gameObject, 0.3f, k => bd.color = new Color(0.02f, 0.03f, 0.08f, 0.66f * k));
        Image p = UIKit.PanelBox(root, "Tarjeta", UIKit.Center, new Vector2(0f, -6f), new Vector2(1120f, 850f));
        Transform t = p.transform;
        UIKit.Strong(t, "Nivel " + (i + 1) + " superado", 32, UIKit.Mint, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -52f), new Vector2(900f, 44f));
        UIKit.Title(t, lv.Title, 66, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -112f), new Vector2(1000f, 84f));

        for (int s = 0; s < 3; s++)
        {
            bool on = Seals.Has(r.Seals, s);
            float x = (s - 1) * 270f;
            Image img = UIKit.Image(t, "Sello " + s, Res.Sprite(on ? "UI/sello_on" : "UI/sello_off"), Color.white);
            UIKit.Place(img.rectTransform, UIKit.Top, new Vector2(x, -250f), new Vector2(172f, 172f));
            UIKit.Strong(t, Seals.Names[s], 28, on ? UIKit.Amber : UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(x, -356f), new Vector2(270f, 40f));
            string how = s == 0 ? "" : s == 1 ? "sin reinicios" : lv.ParAdjustments >= 0 ? lv.ParAdjustments + (lv.ParAdjustments == 1 ? " ajuste o menos" : " ajustes o menos") : "en " + lv.ParTime.ToString("0") + " s o menos";
            UIKit.Label(t, how, 21, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(x, -390f), new Vector2(270f, 34f));
            RectTransform rt = img.rectTransform;
            rt.localScale = Vector3.zero;
            float delay = 0.25f + s * 0.3f;
            int n = s;
            UiTween.Run(img.gameObject, 0.42f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(on ? 2.1f : 0.6f, 1f, UiTween.Back(k)) * Mathf.Clamp01(k * 8f), null, delay);
            if (on) UiTween.Run(root.gameObject, 0.01f, null, () => { if (Sfx.I != null) Sfx.I.Play("sello", 0.7f, 0.9f + n * 0.12f); Haptics.Tap(); }, delay + 0.12f);
        }

        string line = UIKit.Seconds(game.Tracker.AttemptTime);
        if (r.Before > 0f) line += game.Tracker.AttemptTime < r.Before ? "   ·   ¡tu mejor tiempo!" : "   ·   tu mejor: " + UIKit.Seconds(r.Before);
        if (lv.ParAdjustments >= 0) line += "   ·   " + game.Tracker.Adjustments + (game.Tracker.Adjustments == 1 ? " ajuste" : " ajustes");
        if (game.Blind) line += "   ·   " + game.Peeks + (game.Peeks == 1 ? " vistazo" : " vistazos");
        UIKit.Fit(UIKit.Label(t, line, 30, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -446f), new Vector2(1000f, 46f)), 18);

        // qué habilidades puso a trabajar
        UIKit.Label(t, "Pusiste a trabajar", 24, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -504f), new Vector2(800f, 36f));
        int used = 0, j = 0;
        for (int k = 0; k < Skills.Count; k++) if (Skills.Has(lv.Skills, k)) used++;
        for (int k = 0; k < Skills.Count; k++)
        {
            if (!Skills.Has(lv.Skills, k)) continue;
            float x = (j++ - (used - 1) * 0.5f) * 236f;
            Image chip = UIKit.Box(t, Skills.Names[k], "caja_plana", 40f, UIKit.PanelLight, 0.72f);
            UIKit.Place(chip.rectTransform, UIKit.Top, new Vector2(x, -556f), new Vector2(226f, 60f));
            UIKit.Icon(chip.transform, Skills.Icons[k], SkillColors.Get(k), UIKit.Left, new Vector2(34f, 0f), 40f);
            UIKit.Fit(UIKit.Strong(chip.transform, Skills.Names[k], 23, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(138f, 0f), new Vector2(156f, 50f)), 14);
        }

        // premio
        if (r.Earned > 0)
        {
            RectTransform e = UIKit.Place(UIKit.Node(t, "Premio"), UIKit.Top, new Vector2(r.First ? -190f : 0f, -636f), new Vector2(360f, 70f));
            Image sp = UIKit.Image(e, "Chispa", Res.Sprite("Piezas/chispa"), UIKit.Hex("FFE08A"));
            UIKit.Place(sp.rectTransform, UIKit.Left, new Vector2(66f, 0f), new Vector2(72f, 72f));
            Text n = UIKit.Strong(e, "+0", 44, UIKit.Hex("FFE08A"), TextAnchor.MiddleLeft, UIKit.Left, new Vector2(214f, 0f), new Vector2(200f, 60f));
            int total = r.Earned;
            UiTween.Run(n.gameObject, 0.7f, k => n.text = "+" + Mathf.RoundToInt(total * k), null, 1.0f);
            UiTween.Run(root.gameObject, 0.01f, null, () => { if (Sfx.I != null) Sfx.I.Play("comprar", 0.55f); }, 1.0f);
        }
        if (r.First)
        {
            Button c = UIKit.CardButton(t, "Nueva tarjeta", UIKit.PanelLight, () => game.App.ShowLogbook(i), UIKit.Top, new Vector2(r.Earned > 0 ? 170f : 0f, -636f), new Vector2(420f, 72f));
            UIKit.Icon(c.transform, "ic_bitacora", UIKit.Sky, UIKit.Left, new Vector2(46f, 0f), 46f);
            UIKit.Fit(UIKit.Strong(c.transform, "Nueva en la Bitácora", 26, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(240f, 0f), new Vector2(320f, 60f)), 16);
        }

        // después de cada motor sigue la historia
        bool last = i + 1 >= Levels.Count, story = lv.WinBySilence;
        UIKit.RoundButton(t, "ic_casa", UIKit.PanelLight, UIKit.Bone, () => game.App.ShowMenu(), UIKit.Bottom, new Vector2(-430f, 88f), 104f);
        UIKit.RoundButton(t, "ic_reiniciar", UIKit.PanelLight, UIKit.Bone, () => game.Load(i), UIKit.Bottom, new Vector2(-308f, 88f), 104f);
        UIKit.BigButton(t, last ? "Ver el final" : "Siguiente", 44, UIKit.Mint, () => { if (story) game.App.NextAfterBoss(i); else game.Load(i + 1); }, UIKit.Bottom, new Vector2(130f, 88f), new Vector2(680f, 124f), "ic_jugar");
        UIKit.Enter((RectTransform)p.transform.parent);
        if (Sfx.I != null) Sfx.I.Panel();
    }
}

// El color de cada habilidad, el mismo en todas las pantallas.
public static class SkillColors
{
    static readonly Color[] c = { UIKit.Mint, UIKit.Amber, UIKit.Sky, UIKit.Coral, UIKit.Bone, UIKit.Violet };
    public static Color Get(int i) { return c[i]; }
}

// La manita que enseña el gesto la primera vez: mover, arrastrar una bocina, cambiar tono o desfase.
public class TutorialHand : MonoBehaviour
{
    GameController game;
    RectTransform rt;
    CanvasGroup group;
    Image hand;
    string wait = "";
    float t;

    public static TutorialHand Create(RectTransform ui)
    {
        RectTransform root = UIKit.Place(UIKit.Node(ui, "Manita"), Vector2.zero, Vector2.zero, new Vector2(150f, 150f));
        var h = root.gameObject.AddComponent<TutorialHand>();
        h.rt = root;
        h.group = UIKit.Group(root.gameObject);
        h.group.blocksRaycasts = false;
        h.group.alpha = 0f;
        Image sh = UIKit.Icon(root, "ic_mano", new Color(0f, 0f, 0.03f, 0.6f), UIKit.Center, new Vector2(5f, -7f), 150f);
        sh.raycastTarget = false;
        h.hand = UIKit.Icon(root, "ic_mano", UIKit.Bone, UIKit.Center, Vector2.zero, 142f);
        return h;
    }

    public void Begin(GameController g)
    {
        game = g;
        t = 0f;
        bool seen = SaveSystem.IsCleared(g.Index);
        wait = seen || g.Blind ? "" : g.Index == 0 && g.App.IsTouch ? "caminar" : g.Index == 3 ? "mover" : g.Index == 4 ? "tono" : g.Index == 5 ? "fase" : "";
    }

    public void OnAdjusted(string kind) { if (kind == wait) wait = ""; }

    public void Tick(float dt, float moved)
    {
        if (wait == "caminar" && moved > 1.6f) wait = "";
        bool on = wait != "" && game.State == GameController.Phase.Playing && !game.Paused;
        t += dt;
        bool show = on && t > 2.6f;
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, dt * 4f);
        if (group.alpha <= 0f || !on) return;
        float k = Mathf.Repeat(t * 0.55f, 1f), slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.2f) / 0.55f)), press = k > 0.12f && k < 0.85f ? 0.88f : 1f;
        Vector2 screen;
        if (wait == "caminar")
        {
            float side = MoveInput.JoystickOnRight ? 0.80f : 0.17f;
            screen = new Vector2(Screen.width * (side + 0.07f * slide), Screen.height * 0.30f);
        }
        else
        {
            SpeakerController s = game.Speakers.Find(x => wait == "mover" ? x.IsInteractive && x.CanMove : x.IsInteractive);
            if (s == null) return;
            Vector2 a = s.Position, b = a;
            if (wait == "mover") { float to = s.T > 0.5f ? s.T - 0.45f : s.T + 0.45f; b = new Vector2(s.Def.PosX(to), s.Def.PosY(to)); }
            screen = game.App.Cam.WorldToScreenPoint(Vector2.Lerp(a, b, slide));
        }
        Vector2 local;
        var parent = (RectTransform)rt.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out local);
        rt.anchoredPosition = local + new Vector2(parent.rect.width * parent.pivot.x, parent.rect.height * parent.pivot.y) + new Vector2(12f, -46f);
        rt.localScale = Vector3.one * press;
    }
}
