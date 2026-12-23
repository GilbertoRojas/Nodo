using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Nodo.Core;

// Arranque de Nodo. Se crea solo al darle Play en la escena Game (no hay que arrastrar nada).
// Arma la cámara, la interfaz y el sonido, y cambia entre el menú y los modos de juego.
// Todo vive en una sola escena: cambiar de pantalla es destruir lo de la anterior y armar la nueva.
public class NodoApp : MonoBehaviour
{
    public const string Version = "1.0";
    public static NodoApp I;

    public Camera Cam { get; private set; }
    public NodoSynth Synth { get; private set; }
    public bool IsTouch { get; private set; }

    RectTransform safeRoot;
    RectTransform uiRoot;
    Transform worldRoot;
    Action back;
    Rect lastSafe;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (SceneManager.GetActiveScene().name != "Game") return;
        if (FindAnyObjectByType<NodoApp>() != null) return;
        new GameObject("Nodo").AddComponent<NodoApp>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        IsTouch = Application.isMobilePlatform;
        SaveSystem.Load();
        FieldRenderer.PaletteMode = SaveSystem.Data.colorMode;
        AudioListener.volume = SaveSystem.Data.volume;
        SetupCamera();
        SetupLight();
        SetupCanvas();
        new GameObject("Sfx").AddComponent<Sfx>();
        ShowMenu();
    }

    void SetupCamera()
    {
        Cam = Camera.main;
        if (Cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Cam = go.AddComponent<Camera>();
        }
        if (Cam.GetComponent<AudioListener>() == null) Cam.gameObject.AddComponent<AudioListener>();
        Cam.orthographic = true;
        Cam.clearFlags = CameraClearFlags.SolidColor;
        Cam.backgroundColor = FieldRenderer.Background;
        CameraFitter fitter = Cam.GetComponent<CameraFitter>();
        if (fitter == null) fitter = Cam.gameObject.AddComponent<CameraFitter>();
        fitter.Margin = 0.75f;
        Synth = Cam.gameObject.AddComponent<NodoSynth>();
    }

    // Una luz global 2D, por si los sprites usan el material con luz de URP 2D.
    void SetupLight()
    {
        var go = new GameObject("Luz global 2D");
        go.SetActive(false);
        Light2D l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Global;
        l.intensity = 1f;
        l.color = Color.white;
        FieldInfo fi = typeof(Light2D).GetField("m_ApplyToSortingLayers", BindingFlags.NonPublic | BindingFlags.Instance);
        if (fi != null)
        {
            SortingLayer[] layers = SortingLayer.layers;
            var ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++) ids[i] = layers[i].id;
            fi.SetValue(l, ids);
        }
        go.SetActive(true);
    }

    void SetupCanvas()
    {
        var cgo = new GameObject("Interfaz", typeof(RectTransform));
        cgo.layer = 5;
        Canvas canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        safeRoot = UIKit.Stretch(UIKit.Node(cgo.transform, "Zona segura"));
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && back != null) back();
        ApplySafeArea();
    }

    // En celulares con muesca, la interfaz no se mete debajo.
    void ApplySafeArea()
    {
        Rect s = Screen.safeArea;
        if (s == lastSafe || Screen.width == 0 || Screen.height == 0) return;
        lastSafe = s;
        safeRoot.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
        safeRoot.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
    }

    // Borra la pantalla anterior y deja una nueva lista.
    void Clear(Action onBack)
    {
        if (worldRoot != null) Destroy(worldRoot.gameObject);
        if (uiRoot != null) Destroy(uiRoot.gameObject);
        worldRoot = new GameObject("Mundo").transform;
        uiRoot = UIKit.Stretch(UIKit.Node(safeRoot, "Pantalla"));
        back = onBack;
        Synth.SetMaster(0f);
        Synth.SetAlarm(400f, 0f);
        if (Sfx.I != null) Sfx.I.EcoNear(0f);
        PointerService.Reset();
    }

    // ===================== Modos de juego =====================

    public void PlayStory(int level, bool blind)
    {
        Clear(null); // la historia maneja Esc con su pausa
        GameController.Create(this, worldRoot, uiRoot, level, blind);
    }

    public void PlayChallenge(bool daily, ChallengeDifficulty difficulty)
    {
        Clear(ShowMenu);
        ChallengeController.Create(this, worldRoot, uiRoot, daily, difficulty);
    }

    public void PlayPrediction()
    {
        Clear(ShowMenu);
        PredictionController.Create(this, worldRoot, uiRoot);
    }

    // ===================== Menú principal =====================

    public void ShowMenu()
    {
        Clear(null);
        MenuBackground.Create(worldRoot);
        RectTransform ui = uiRoot;

        Image logo = UIKit.Image(ui, "Logo", Res.Sprite("Marca/logo_nodo"), Color.white);
        UIKit.Place(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(900f, 315f));
        UIKit.Label(ui, "Escucha el silencio", 40, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(900f, 60f));

        float y = -20f, step = 290f, x0 = -step * 2.5f;
        UIKit.IconButton(ui, Res.Sprite("Modos/modo_historia"), "Historia", 30, ShowLevelSelect, new Vector2(0.5f, 0.5f), new Vector2(x0, y), 170f);

        string daily = SaveSystem.DailyDoneToday() ? "Reto del día (hecho)" : "Reto del día";
        Button db = UIKit.IconButton(ui, Res.Sprite("Modos/modo_copia"), daily, 30, () => PlayChallenge(true, ChallengeDifficulty.Medio),
                                     new Vector2(0.5f, 0.5f), new Vector2(x0 + step, y), 170f);
        int streak = SaveSystem.CurrentStreak();
        if (streak > 0)
            UIKit.Label(db.transform, "racha de " + streak + (streak == 1 ? " día" : " días"), 24, UIKit.Yellow, TextAnchor.MiddleCenter,
                        new Vector2(0.5f, 0f), new Vector2(0f, -22f), new Vector2(280f, 34f));

        UIKit.IconButton(ui, Res.Sprite("Modos/modo_copia"), "Reto libre", 30, ShowFreeChallenge, new Vector2(0.5f, 0.5f), new Vector2(x0 + step * 2f, y), 170f);
        UIKit.IconButton(ui, Res.Sprite("Modos/modo_adivina"), "Adivina el silencio", 30, PlayPrediction, new Vector2(0.5f, 0.5f), new Vector2(x0 + step * 3f, y), 170f);
        UIKit.IconButton(ui, Res.Sprite("Modos/modo_bitacora"), "Bitácora", 30, ShowBitacora, new Vector2(0.5f, 0.5f), new Vector2(x0 + step * 4f, y), 170f);
        UIKit.IconButton(ui, Res.Sprite("Modos/modo_mente"), "Tu mente", 30, ShowMind, new Vector2(0.5f, 0.5f), new Vector2(x0 + step * 5f, y), 170f);

        UIKit.TextButton(ui, "Opciones", 40, ShowOptions, new Vector2(0.5f, 0f), new Vector2(-330f, 110f), new Vector2(300f, 70f));
        UIKit.TextButton(ui, "Créditos", 40, () => ShowCredits(false, false), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(300f, 70f));
        UIKit.TextButton(ui, "Salir", 40, Quit, new Vector2(0.5f, 0f), new Vector2(330f, 110f), new Vector2(300f, 70f));
        UIKit.Label(ui, "v" + Version, 22, UIKit.Muted, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-90f, 30f), new Vector2(160f, 30f));
    }

    void ShowFreeChallenge()
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(uiRoot, "Reto libre"));
        UIKit.Backdrop(root, new Color(0f, 0f, 0f, 0.75f));
        Image p = UIKit.PanelBox(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 560f));
        UIKit.Label(p.transform, "Copia la onda", 54, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(800f, 70f));
        UIKit.Label(p.transform, "Mueve tus bocinas hasta que tu silencio coincida con el contorno.", 28, UIKit.Muted, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(800f, 70f));
        UIKit.BoxButton(p.transform, "Fácil · mover", 34, () => PlayChallenge(false, ChallengeDifficulty.Facil), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(560f, 80f));
        UIKit.BoxButton(p.transform, "Medio · mover, tono y desfase", 34, () => PlayChallenge(false, ChallengeDifficulty.Medio), new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(560f, 80f));
        UIKit.BoxButton(p.transform, "Difícil · el desfase también cuenta", 34, () => PlayChallenge(false, ChallengeDifficulty.Dificil), new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(560f, 80f));
        UIKit.TextButton(p.transform, "Volver", 32, () => Destroy(root.gameObject), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(240f, 50f));
    }

    void Quit()
    {
        SaveSystem.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ===================== Selección de niveles =====================

    bool blindToggle;

    public void ShowLevelSelect()
    {
        Clear(ShowMenu);
        MenuBackground.Create(worldRoot);
        RectTransform ui = uiRoot;
        UIKit.Label(ui, "Historia", 64, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(900f, 90f));
        SaveData d = SaveSystem.Data;
        for (int i = 0; i < Levels.Count; i++)
        {
            int idx = i;
            float x = (i % 4 - 1.5f) * 420f;
            float y = i < 4 ? 130f : -170f;
            bool locked = i >= d.unlocked;
            Button b = UIKit.BoxButton(ui, "", 30, () => PlayStory(idx, blindToggle), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(390f, 260f));
            b.interactable = !locked;
            Transform t = b.transform;
            UIKit.Label(t, (i + 1).ToString(), 64, locked ? UIKit.Muted : UIKit.Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(300f, 80f));
            UIKit.Label(t, Levels.All[i].Title, 34, locked ? UIKit.Muted : UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(370f, 50f));
            if (locked)
            {
                Image lk = UIKit.Image(t, "Candado", Res.Sprite("UI/ui_candado"), new Color(1f, 1f, 1f, 0.7f));
                UIKit.Place(lk.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(70f, 70f));
                continue;
            }
            for (int s = 0; s < 3; s++)
            {
                bool on = Seals.Has(d.seals[i], s);
                Image si = UIKit.Image(t, "Sello", Res.Sprite(on ? "UI/ui_sello_on" : "UI/ui_sello_off"), Color.white);
                UIKit.Place(si.rectTransform, new Vector2(0.5f, 0f), new Vector2((s - 1) * 70f, 70f), new Vector2(62f, 62f));
            }
            string extra = d.bestTime[i] > 0f ? "mejor " + UIKit.Seconds(d.bestTime[i]) : "";
            if (d.blind[i]) extra += (extra.Length > 0 ? "  ·  " : "") + "a ciegas: hecho";
            UIKit.Label(t, extra, 22, UIKit.Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(370f, 30f));
        }

        Button bt = UIKit.TextButton(ui, "", 36, null, new Vector2(0.5f, 0f), new Vector2(-250f, 120f), new Vector2(520f, 70f));
        Text bl = bt.GetComponent<Text>();
        Action refresh = () => bl.text = "A ciegas: " + (blindToggle ? "sí" : "no");
        bt.onClick.AddListener(() => { blindToggle = !blindToggle; refresh(); });
        refresh();
        UIKit.Label(ui, "Solo en niveles ya pasados. El campo se apaga a los 3 segundos.", 24, UIKit.Muted, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0f), new Vector2(-250f, 70f), new Vector2(800f, 40f));
        UIKit.TextButton(ui, "Volver", 40, ShowMenu, new Vector2(0.5f, 0f), new Vector2(330f, 110f), new Vector2(300f, 70f));
    }

    // ===================== Opciones =====================

    int resetPresses;

    public void ShowOptions()
    {
        Clear(ShowMenu);
        MenuBackground.Create(worldRoot);
        RectTransform ui = uiRoot;
        resetPresses = 0;
        UIKit.Label(ui, "Opciones", 64, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 90f));

        Text vol = UIKit.Label(ui, "", 44, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(600f, 70f));
        Action showVol = () => vol.text = "Volumen " + Mathf.RoundToInt(SaveSystem.Data.volume * 100f) + "%";
        showVol();
        UIKit.BoxButton(ui, "-", 60, () => SetVolume(-0.1f, showVol), new Vector2(0.5f, 0.5f), new Vector2(-380f, 220f), new Vector2(110f, 90f));
        UIKit.BoxButton(ui, "+", 60, () => SetVolume(0.1f, showVol), new Vector2(0.5f, 0.5f), new Vector2(380f, 220f), new Vector2(110f, 90f));

        Button colors = UIKit.BoxButton(ui, "", 38, null, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(860f, 90f));
        Text ct = colors.GetComponentInChildren<Text>();
        Action showColors = () => ct.text = "Colores: " + (FieldRenderer.PaletteMode == 1 ? "para daltonismo (azul y amarillo)" : "normales (verde y naranja)");
        showColors();
        colors.onClick.AddListener(() =>
        {
            FieldRenderer.PaletteMode = 1 - FieldRenderer.PaletteMode;
            SaveSystem.Data.colorMode = FieldRenderer.PaletteMode;
            SaveSystem.Save();
            showColors();
        });

        if (!Application.isMobilePlatform)
        {
            Button fs = UIKit.BoxButton(ui, "", 38, null, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(860f, 90f));
            Text ft = fs.GetComponentInChildren<Text>();
            Action showFs = () => ft.text = "Pantalla completa: " + (Screen.fullScreen ? "sí" : "no");
            showFs();
            fs.onClick.AddListener(() => { Screen.fullScreen = !Screen.fullScreen; ft.text = "Pantalla completa: " + (!Screen.fullScreen ? "sí" : "no"); });
        }

        Button reset = UIKit.BoxButton(ui, "Borrar mi progreso", 34, null, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(860f, 80f));
        Text rt = reset.GetComponentInChildren<Text>();
        reset.onClick.AddListener(() =>
        {
            resetPresses++;
            if (resetPresses == 1) { rt.text = "¿Seguro? Toca otra vez para borrar todo"; rt.color = UIKit.Orange; }
            else { SaveSystem.ResetAll(); rt.text = "Progreso borrado"; rt.color = UIKit.Bone; }
        });

        // Controles de las dos plataformas. Primero los del aparato en el que se está jugando.
        string pc = "Computadora: WASD o flechas para moverte · clic y arrastra las bocinas · 1 a 4 tono · Q y E desfase\n" +
                    "Tab cambia de bocina · R reinicia · Esc pausa";
        string cel = "Celular: pulgar izquierdo en espacio libre mueve a Sil · toca una bocina de cualquier lado y arrástrala\n" +
                     "Botones de abajo: tono y desfase · flecha circular reinicia · II pausa · botón atrás regresa";
        UIKit.Label(ui, "Controles", 34, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(900f, 50f));
        UIKit.Label(ui, IsTouch ? cel + "\n" + pc : pc + "\n" + cel,
                    24, UIKit.Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 215f), new Vector2(1800f, 120f));
        UIKit.TextButton(ui, "Volver", 40, ShowMenu, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(300f, 70f));
    }

    void SetVolume(float delta, Action refresh)
    {
        SaveSystem.Data.volume = Mathf.Clamp01(Mathf.Round((SaveSystem.Data.volume + delta) * 10f) / 10f);
        AudioListener.volume = SaveSystem.Data.volume;
        SaveSystem.Save();
        refresh();
        if (Sfx.I != null) Sfx.I.Click();
    }

    // ===================== Bitácora =====================

    public void ShowBitacora()
    {
        Clear(ShowMenu);
        MenuBackground.Create(worldRoot);
        RectTransform ui = uiRoot;
        UIKit.Label(ui, "Bitácora de descubrimientos", 60, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(1400f, 90f));
        UIKit.Label(ui, "Cada nivel que pasas abre una tarjeta con la física real que acabas de usar.", 28, UIKit.Muted, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(1400f, 50f));
        SaveData d = SaveSystem.Data;
        for (int i = 0; i < 8; i++)
        {
            int idx = i;
            bool open = d.cleared[i];
            float x = (i % 4 - 1.5f) * 420f;
            float y = i < 4 ? 120f : -200f;
            Button b = UIKit.IconButton(ui, Res.Sprite(open ? DiscoveryTexts.Images[i] : "Bitacora/bit_bloqueada"),
                                        open ? DiscoveryTexts.Titles[i] : "Pasa el nivel " + (i + 1), 26,
                                        () => ShowCard(idx), new Vector2(0.5f, 0.5f), new Vector2(x, y), 240f);
            RectTransform icon = (RectTransform)b.targetGraphic.transform;
            icon.sizeDelta = new Vector2(384f, 240f);
            ((RectTransform)b.transform).sizeDelta = new Vector2(390f, 300f);
            b.interactable = open;
        }
        UIKit.TextButton(ui, "Volver", 40, ShowMenu, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(300f, 70f));
    }

    void ShowCard(int i)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(uiRoot, "Tarjeta"));
        UIKit.Backdrop(root, new Color(0f, 0f, 0f, 0.8f));
        Image p = UIKit.PanelBox(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700f, 820f));
        Image img = UIKit.Image(p.transform, "Ilustracion", Res.Sprite(DiscoveryTexts.Images[i]), Color.white);
        UIKit.Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(390f, 40f), new Vector2(640f, 400f));
        UIKit.Label(p.transform, "Nivel " + (i + 1), 28, UIKit.Yellow, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1180f, -70f), new Vector2(880f, 40f));
        UIKit.Label(p.transform, DiscoveryTexts.Titles[i], 50, UIKit.Bone, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1180f, -130f), new Vector2(880f, 70f));
        UIKit.Label(p.transform, DiscoveryTexts.Bodies[i], 31, UIKit.Bone, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1180f, -420f), new Vector2(880f, 500f));
        UIKit.Label(p.transform, "Fuente: " + DiscoveryTexts.Sources[i], 22, UIKit.Muted, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(1180f, 60f), new Vector2(880f, 40f));
        UIKit.TextButton(p.transform, "Cerrar", 36, () => { Destroy(root.gameObject); back = ShowMenu; }, new Vector2(0f, 0f), new Vector2(390f, 70f), new Vector2(240f, 60f));
        back = () => { Destroy(root.gameObject); back = ShowMenu; };
    }

    // ===================== Tu mente en Nodo =====================

    public void ShowMind()
    {
        Clear(ShowMenu);
        MenuBackground.Create(worldRoot);
        RectTransform ui = uiRoot;
        SaveData d = SaveSystem.Data;
        UIKit.Label(ui, "Tu mente en Nodo", 60, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(1400f, 90f));

        RectTransform radarBox = UIKit.Node(ui, "Radar");
        UIKit.Place(radarBox, new Vector2(0.5f, 0.5f), new Vector2(-380f, -20f), new Vector2(600f, 600f));
        Image bg = UIKit.Image(radarBox, "Fondo", Res.Sprite("UI/ui_radar_fondo"), Color.white);
        UIKit.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f));
        RectTransform shape = UIKit.Node(radarBox, "Forma");
        UIKit.Place(shape, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f));
        RadarGraphic radar = shape.gameObject.AddComponent<RadarGraphic>();
        Color teal = UIKit.Teal;
        teal.a = 150f / 255f;
        radar.color = teal;
        radar.raycastTarget = false;

        int max = 10;
        foreach (int p in d.skillPoints) max = Mathf.Max(max, p);
        var values = new float[6];
        for (int i = 0; i < 6; i++) values[i] = d.skillPoints[i] / (float)max;
        radar.SetValues(values);

        for (int i = 0; i < 6; i++)
        {
            Vector2 c = RadarGraphic.Corner(i, 300f);
            Image ic = UIKit.Image(radarBox, Skills.Names[i], Res.Sprite("Habilidades/" + Skills.Icons[i]), Color.white);
            UIKit.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), c, new Vector2(84f, 84f));
        }

        int best = 0, total = 0;
        for (int i = 0; i < 6; i++) { total += d.skillPoints[i]; if (d.skillPoints[i] > d.skillPoints[best]) best = i; }
        string lines = "";
        for (int i = 0; i < 6; i++) lines += Skills.Names[i] + "   " + d.skillPoints[i] + "\n";
        UIKit.Label(ui, lines, 34, UIKit.Bone, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(420f, 120f), new Vector2(620f, 300f));

        string summary = total == 0
            ? "Todavía no hay práctica registrada. Juega un nivel y vuelve."
            : "Lo que más has practicado: " + Skills.Names[best].ToLower() + ".";
        summary += "\nRetos resueltos: " + d.challengesSolved + "   ·   racha del reto del día: " + SaveSystem.CurrentStreak();
        summary += "\nMejor puntaje en Adivina el silencio: " + d.predictBest + " de 15";
        UIKit.Label(ui, summary, 28, UIKit.Bone, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(420f, -140f), new Vector2(620f, 200f));
        UIKit.Label(ui, "Esto muestra cuánto has puesto a trabajar cada habilidad mientras juegas. No es una calificación ni mide tu inteligencia.",
                    24, UIKit.Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(1500f, 70f));
        UIKit.TextButton(ui, "Volver", 40, ShowMenu, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(300f, 70f));
    }

    // ===================== Créditos y final =====================

    public void ShowCredits(bool fromEnding, bool newCard)
    {
        Clear(ShowMenu);
        RectTransform ui = uiRoot;
        UIKit.Backdrop(ui, Color.black);
        RectTransform content = UIKit.Stretch(UIKit.Node(ui, "Contenido"));
        CanvasGroup g = UIKit.Group(content.gameObject);

        float y = -120f;
        if (fromEnding)
        {
            UIKit.Label(content, "Silencio.", 90, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1200f, 120f));
            y -= 110f;
            UIKit.Label(content, "El motor se calló y Sil por fin puede escucharse.", 34, UIKit.Muted, TextAnchor.MiddleCenter,
                        new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1400f, 60f));
            y -= 90f;
        }
        Image logo = UIKit.Image(content, "Logo", Res.Sprite("Marca/logo_nodo"), Color.white);
        UIKit.Place(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - 90f), new Vector2(520f, 182f));
        y -= 230f;
        string credits =
            "Un juego de Gilberto Rojas Juárez\n" +
            "Optativa I: Creación de videojuegos · Universidad Tecnológica de Puebla\n\n" +
            "Imágenes y efectos de sonido: dibujados y sintetizados por código para Nodo\n" +
            "Música: no hay archivos, cada bocina es un oscilador que suena en vivo\n" +
            "Fuente del logo: Poppins, SIL Open Font License\n" +
            "Hecho en Unity con C#";
        UIKit.Label(content, credits, 30, UIKit.Bone, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, y - 160f), new Vector2(1600f, 340f));
        if (newCard)
            UIKit.Label(content, "Nueva tarjeta en la Bitácora: Cancelación activa", 30, UIKit.Yellow, TextAnchor.MiddleCenter,
                        new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(1200f, 50f));
        UIKit.TextButton(content, "Volver al menú", 40, ShowMenu, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(420f, 70f));
        UiTween.Run(content.gameObject, fromEnding ? 2.5f : 0.4f, k => g.alpha = UiTween.Smooth(k));
    }
}
