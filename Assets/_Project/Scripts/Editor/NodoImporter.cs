#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Cada imagen y cada sonido que entra al proyecto se importa con los ajustes correctos, sin tocar nada a mano.
public class NodoImporter : AssetPostprocessor
{
    const string Art = "Assets/_Project/Art/Resources/", Audio = "Assets/_Project/Audio/Resources/", Icons = "Assets/_Project/Art/Iconos/";

    public override uint GetVersion() { return 4; }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Art) && !assetPath.StartsWith(Icons)) return;
        var t = (TextureImporter)assetImporter;
        bool icon = assetPath.StartsWith(Icons), big = assetPath.Contains("/Historia/") || assetPath.Contains("/Bitacora/");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = true;
        t.alphaIsTransparency = !big;
        t.npotScale = TextureImporterNPOTScale.None;
        t.mipmapEnabled = !icon && !big;              // los sprites se ven chiquitos: sin mipmaps se verían rasposos
        t.filterMode = big || icon ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.maxTextureSize = 2048;
        t.textureCompression = icon ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        t.isReadable = false;
        if (icon) return;
        TextureImporterPlatformSettings a = t.GetPlatformTextureSettings("Android");
        a.overridden = true;
        a.maxTextureSize = 2048;
        a.format = big ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
        t.SetPlatformTextureSettings(a);
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Audio)) return;
        var a = (AudioImporter)assetImporter;
        bool music = assetPath.Contains("/Musica/");
        a.forceToMono = !music;
        a.loadInBackground = music;
        AudioImporterSampleSettings s = a.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        s.quality = 0.55f;
        s.preloadAudioData = !music;
        a.defaultSampleSettings = s;
    }
}
#endif
