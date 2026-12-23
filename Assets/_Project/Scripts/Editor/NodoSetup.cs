#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Menú Nodo en la barra de Unity. Deja listos los ajustes de compilación de Windows y Android
// y los ajustes de importación de las imágenes y sonidos.
public static class NodoSetup
{
    const string ArtRoot = "Assets/_Project/Art/Resources";
    const string AudioRoot = "Assets/_Project/Audio/Resources";

    [MenuItem("Nodo/Preparar proyecto para compilar")]
    public static void PrepareBuild()
    {
        PlayerSettings.companyName = "Gilberto";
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

        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.gilberto.nodo");

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtRoot + "/icon_app.png");
        if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;

        AssetDatabase.SaveAssets();
        Debug.Log("Nodo: proyecto listo para compilar (escena Game, horizontal, ícono y nombre).");
    }

    [MenuItem("Nodo/Aplicar ajustes de importación")]
    public static void ApplyImportSettings()
    {
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = path.Contains("Marca") ? 2048 : 1024;
            ti.SaveAndReimport();
            n++;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null) continue;
            ai.forceToMono = true;
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
            n++;
        }
        Debug.Log("Nodo: ajustes de importación aplicados a " + n + " archivos.");
    }

    [MenuItem("Nodo/Abrir la carpeta del guardado")]
    public static void OpenSaveFolder()
    {
        EditorUtility.RevealInFinder(Path.Combine(Application.persistentDataPath, "nodo_save.json"));
    }

    [MenuItem("Nodo/Borrar el guardado")]
    public static void DeleteSave()
    {
        string p = Path.Combine(Application.persistentDataPath, "nodo_save.json");
        if (File.Exists(p)) File.Delete(p);
        Debug.Log("Nodo: guardado borrado.");
    }
}
#endif
