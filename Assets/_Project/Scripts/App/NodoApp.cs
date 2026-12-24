using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Nodo.Core;

// Arranque de Nodo. Se crea solo al darle Play en la escena Game (no hay que arrastrar nada).
// Arma la cámara, la interfaz y el sonido, y cambia de pantalla. Todo vive en una sola escena:
// cambiar de pantalla es destruir lo de la anterior y armar la nueva.
// Cada pantalla está en su archivo (Pantalla*.cs); son partes de esta misma clase.
public partial class NodoApp : MonoBehaviour
{
    public const string Version = "2.0";
    public static NodoApp I;

    public Camera Cam { get; private set; }
    public CameraRig Rig { get; private set; }
    public NodoSynth Synth { get; private set; }
    public bool IsTouch { get; private set; }
    public Transform World { get { return worldRoot; } }

    CanvasScaler scaler;
    RectTransform canvasRoot, safeRoot, uiRoot;
    Transform worldRoot;
    Image fade;
    Action back;
    Rect lastSafe;
    bool switching;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (SceneManager.GetActiveScene().name != "Game" || FindAnyObjectByType<NodoApp>() != null) return;
        new GameObject("Nodo").AddComponent<NodoApp>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = Application.isMobilePlatform ? 0 : 1;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        IsTouch = Application.isMobilePlatform;
        SaveSystem.Load();
        SetupCamera();
        SetupLight();
        SetupCanvas();
        new GameObject("Efectos").AddComponent<Fx>().transform.SetParent(transform, false);
        new GameObject("Sonidos").AddComponent<Sfx>().transform.SetParent(transform, false);
        new GameObject("Musica").AddComponent<Music>().transform.SetParent(transform, false);
        gameObject.AddComponent<AutoQuality>();
        ApplyOptions();
        // la primera vez se cuenta la historia y de ahí se entra directo a jugar
        if (!SaveSystem.Data.introSeen) Build(ShowIntro); else Build(BuildMenu);
        FadeFrom(1f, 0.6f);
    }

    // Lleva las opciones guardadas a donde se usan.
    public void ApplyOptions()
    {
        SaveData d = SaveSystem.Data;
        FieldTheme.ColorSafe = d.colorMode == 1;
        FieldView.Effects = !d.lessEffects;
        CameraRig.Shakes = !d.lessEffects;
        Haptics.Enabled = d.vibration;
        MoveInput.JoystickOnRight = d.leftHanded;
        AudioListener.volume = 1f;
        Synth.SetVolume(d.soundVolume);
    }

    void SetupCamera()
    {
        Cam = Camera.main;
        if (Cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            Cam = go.AddComponent<Camera>();
        }
        if (Cam.GetComponent<AudioListener>() == null) Cam.gameObject.AddComponent<AudioListener>();
        Cam.orthographic = true;
        Cam.clearFlags = CameraClearFlags.SolidColor;
        Cam.backgroundColor = UIKit.Ink;
        Rig = Cam.GetComponent<CameraRig>() ?? Cam.gameObject.AddComponent<CameraRig>();
        Synth = Cam.gameObject.AddComponent<NodoSynth>();
    }

    // Una luz global 2D, por si algún sprite usa el material con luz de URP 2D.
    void SetupLight()
    {
        var go = new GameObject("Luz global 2D");
        go.transform.SetParent(transform, false);
        go.SetActive(false);
        Light2D l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Global;
        l.intensity = 1f;
        l.color = Color.white;
        FieldInfo fi = typeof(Light2D).GetField("m_ApplyToSortingLayers", BindingFlags.NonPublic | BindingFlags.Instance);
        if (fi != null) fi.SetValue(l, Array.ConvertAll(SortingLayer.layers, x => x.id));
        go.SetActive(true);
    }

    void SetupCanvas()
    {
        var cgo = new GameObject("Interfaz", typeof(RectTransform)) { layer = 5 };
        cgo.transform.SetParent(transform, false);
        Canvas canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        cgo.AddComponent<GraphicRaycaster>();
        canvasRoot = (RectTransform)cgo.transform;
        safeRoot = UIKit.Stretch(UIKit.Node(canvasRoot, "Zona segura"));
        fade = UIKit.Image(canvasRoot, "Telon", null, UIKit.Ink);
        UIKit.Stretch(fade.rectTransform);
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
        ApplySafeArea();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && back != null && !switching) { if (Sfx.I != null) Sfx.I.Back(); back(); }
        ApplySafeArea();
        TickMenuWorld(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        SaveSystem.Tick(Time.unscaledDeltaTime);
    }

    void OnApplicationPause(bool away) { if (away) SaveSystem.Flush(); }
    void OnApplicationQuit() { SaveSystem.Flush(); }

    // En celulares con muesca, la interfaz no se mete debajo. También decide si la pantalla manda por alto o por ancho,
    // para que los 1920 x 1080 de referencia siempre quepan completos.
    void ApplySafeArea()
    {
        if (Screen.width == 0 || Screen.height == 0) return;
        Rect s = Screen.safeArea;
        if (s.width < 10f || s.height < 10f) s = new Rect(0, 0, Screen.width, Screen.height);
        scaler.matchWidthOrHeight = s.width / s.height >= 1920f / 1080f ? 1f : 0f;
        if (s == lastSafe) return;
        lastSafe = s;
        safeRoot.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
        safeRoot.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
    }

    // ===================== Cambiar de pantalla =====================

    // Cierra el telón, arma la pantalla nueva y lo abre.
    void Go(Action build)
    {
        if (switching) return;
        switching = true;
        fade.raycastTarget = true;
        UiTween.Run(fade.gameObject, 0.16f, k => fade.color = UIKit.Alpha(UIKit.Ink, k), () => { Build(build); switching = false; FadeFrom(1f, 0.26f); });
    }

    void Build(Action build)
    {
        Clear();
        build();
    }

    void FadeFrom(float a, float time)
    {
        fade.raycastTarget = false;
        UiTween.Run(fade.gameObject, time, k => fade.color = UIKit.Alpha(UIKit.Ink, a * (1f - k)));
    }

    // Borra la pantalla anterior y deja una nueva lista.
    void Clear()
    {
        if (worldRoot != null) { worldRoot.gameObject.SetActive(false); Destroy(worldRoot.gameObject); }
        if (uiRoot != null) { uiRoot.gameObject.SetActive(false); Destroy(uiRoot.gameObject); }
        menuField = null; menuSil = null; menuEcho = null;
        worldRoot = new GameObject("Mundo").transform;
        uiRoot = UIKit.Stretch(UIKit.Node(safeRoot, "Pantalla"));
        back = null;
        Synth.Silence();
        if (Fx.I != null) Fx.I.Clear();
        if (Sfx.I != null) Sfx.I.SilenceLoops();
        if (Music.I != null) { Music.I.SetDuck(1f); Music.I.SetNoise(0f); }
        PointerService.Reset();
        Time.timeScale = 1f;
    }

    // ===================== A dónde se puede ir =====================

    public void ShowMenu() { Go(BuildMenu); }
    public void ShowLevels() { ShowLevels(SaveSystem.NextLevel() / Levels.PerChapter); }
    public void ShowLevels(int chapter) { Go(() => BuildLevels(chapter)); }
    public void ShowModes() { Go(BuildModes); }
    public void ShowWorkshop() { Go(BuildWorkshop); }
    public void ShowLogbook(int card = -1) { Go(() => BuildLogbook(card)); }
    public void ShowMind() { Go(BuildMind); }
    public void ShowOptions() { Go(BuildOptions); }
    public void ShowCredits() { Go(BuildCredits); }

    // "back" se pone antes de armar la pantalla, porque la ayuda de la primera vez lo guarda para devolverlo al cerrarse.
    public void PlayStory(int level, bool blind) { Go(() => { GameController g = null; back = () => g.Back(); g = GameController.Create(this, worldRoot, uiRoot, level, blind); }); }
    public void PlayChallenge(bool daily, ChallengeDifficulty d) { Go(() => { back = ShowModes; ChallengeController.Create(this, worldRoot, uiRoot, daily, d); }); }
    public void PlayPrediction() { Go(() => { back = ShowModes; PredictionController.Create(this, worldRoot, uiRoot); }); }
    public void PlayTide() { Go(() => { TideController t = null; back = () => t.Back(); t = TideController.Create(this, worldRoot, uiRoot); }); }

    // Desde el menú o la lista de niveles. Quien salió antes de ver el intermedio lo ve al llegar al nivel 9.
    void StartLevel(int level, bool blind)
    {
        if (level == Levels.PerChapter && !SaveSystem.Data.middleSeen) Go(ShowMiddle);
        else PlayStory(level, blind);
    }

    // Después de callar un motor sigue un pedazo de la historia.
    public void NextAfterBoss(int index)
    {
        if (index == Levels.Count - 1) Go(ShowEnding);
        else if (!SaveSystem.Data.middleSeen) Go(ShowMiddle);
        else PlayStory(index + 1, false);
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
}
