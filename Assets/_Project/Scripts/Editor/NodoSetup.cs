#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Menú Nodo en la barra de Unity: deja listos los ajustes de Windows y Android y compila para el celular o para la tienda.
public static class NodoSetup
{
    const string Icons = "Assets/_Project/Art/Iconos/";
    public const int VersionCode = 2;   // para la tienda: hay que subirlo de uno en uno en cada versión publicada

    [MenuItem("Nodo/1. Preparar proyecto para compilar", false, 1)]
    public static void PrepareBuild()
    {
        PlayerSettings.companyName = "Gilberto Rojas";
        PlayerSettings.productName = "Nodo";
        PlayerSettings.bundleVersion = NodoApp.Version;
        // solo la escena Game: todo lo demás se arma por código al darle Play
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Project/Scenes/Game.unity", true) };

        // horizontal, girando entre izquierda y derecha
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        NamedBuildTarget android = NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(android, "com.gilberto.nodo");
        PlayerSettings.Android.bundleVersionCode = VersionCode;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // la más nueva instalada (la tienda pide 36 o más)
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
        PlayerSettings.Android.renderOutsideSafeArea = true;
        PlayerSettings.Android.forceInternetPermission = false;

        // pantalla de carga con los colores del juego
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.043f, 0.059f, 0.110f);
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;

        PlayerSettings.runInBackground = false;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;

        ApplyIcons();
        HiddenSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Nodo: proyecto listo para compilar (escena Game, horizontal, versión " + NodoApp.Version + ", código " + VersionCode + ").");
    }

    static Texture2D Icon(string n) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Icons + n + ".png"); }

    // El ícono normal y el adaptable de Android (fondo y figura por separado, para que el teléfono le dé su forma).
    static void ApplyIcons()
    {
        Texture2D full = Icon("icono"), back = Icon("icono_fondo"), front = Icon("icono_figura");
        if (full == null) { Debug.LogWarning("Nodo: faltan los íconos en " + Icons); return; }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
        foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon i in icons)
            {
                if (i.minLayerCount >= 2 && back != null && front != null) i.SetTextures(new[] { back, front });
                else i.SetTextures(new[] { full });
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
    }

    // Ajustes que Unity no ofrece por código: la entrada clásica ("Both" da advertencias en Android) y apagar
    // las estadísticas y el diagnóstico del motor, que vienen prendidos. El juego promete no mandar datos.
    static void HiddenSettings()
    {
        Set("ProjectSettings", "activeInputHandler", 0);
        Set("ProjectSettings", "submitAnalytics", 0);
        Set("UnityConnectSettings", "InsightsSettings.m_EngineDiagnosticsEnabled", 0);
    }

    static void Set(string file, string name, int value)
    {
        Object asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/" + file + ".asset").FirstOrDefault();
        SerializedProperty p = asset == null ? null : new SerializedObject(asset).FindProperty(name);
        if (p == null) { Debug.LogWarning("Nodo: no encontré el ajuste " + name + " en " + file + ". Revísalo en Project Settings."); return; }
        if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value != 0;
        else p.intValue = value;
        p.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Nodo/2. Compilar APK para probar en el celular", false, 2)]
    public static void BuildApk()
    {
        PrepareBuild();
        EditorUserBuildSettings.buildAppBundle = false;
        Build("Compilados/Nodo.apk");
    }

    [MenuItem("Nodo/3. Compilar AAB para Play Store", false, 3)]
    public static void BuildAab()
    {
        PrepareBuild();
        if (!PlayerSettings.Android.useCustomKeystore)
        {
            EditorUtility.DisplayDialog("Falta tu firma", "Para la tienda el archivo debe ir firmado con tu propia llave.\n\nAbre Edit > Project Settings > Player > Android > Publishing Settings, crea tu keystore y vuelve a intentarlo.\n\nGuarda ese archivo y su contraseña en un lugar seguro: sin ellos no podrás actualizar el juego.", "Entendido");
            SettingsService.OpenProjectSettings("Project/Player");
            return;
        }
        EditorUserBuildSettings.buildAppBundle = true;
        Build("Compilados/Nodo.aab");
        EditorUserBuildSettings.buildAppBundle = false;
    }

    static void Build(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/_Project/Scenes/Game.unity" }, locationPathName = path, target = BuildTarget.Android, options = BuildOptions.None
        });
        if (r.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("Nodo: listo " + path + ", " + (new FileInfo(path).Length / 1048576f).ToString("0.0") + " MB");
            EditorUtility.RevealInFinder(path);
        }
        else Debug.LogError("Nodo: no se pudo compilar, revisa los errores de arriba.");
    }

    [MenuItem("Nodo/Reimportar arte y sonido", false, 40)]
    public static void Reimport()
    {
        AssetDatabase.ImportAsset("Assets/_Project/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset("Assets/_Project/Audio", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        Debug.Log("Nodo: arte y sonido reimportados.");
    }

    static string SavePath { get { return Path.Combine(Application.persistentDataPath, "nodo_save.json"); } }

    [MenuItem("Nodo/Guardado/Abrir su carpeta", false, 41)]
    public static void OpenSaveFolder() { EditorUtility.RevealInFinder(SavePath); }

    [MenuItem("Nodo/Guardado/Borrarlo (empezar de cero)", false, 42)]
    public static void DeleteSave()
    {
        SaveSystem.DeleteFiles();
        Debug.Log("Nodo: guardado borrado. La próxima vez sale la historia desde el inicio.");
    }

    [MenuItem("Nodo/Guardado/Abrir todos los niveles", false, 43)]
    public static void UnlockAll()
    {
        SaveSystem.Load();
        SaveSystem.Data.unlocked = SaveSystem.LevelCount;
        SaveSystem.Data.introSeen = true;
        SaveSystem.Save();
        Debug.Log("Nodo: los 16 niveles quedaron abiertos para probar.");
    }
}
#endif
