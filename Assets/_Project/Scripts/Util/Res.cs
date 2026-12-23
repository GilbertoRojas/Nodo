using System.Collections.Generic;
using UnityEngine;

// Carga las imágenes y los sonidos desde las carpetas Resources:
// Assets/_Project/Art/Resources y Assets/_Project/Audio/Resources.
// Los sprites se crean aquí con su PPU, así no depende de cómo se importó cada imagen.
public static class Res
{
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    // PPU de la tabla C.1 de la guía. Las de interfaz usan 100.
    public static float PpuFor(string path)
    {
        switch (path)
        {
            case "spr_sil": return 256f;
            case "spr_bocina": return 320f;
            case "spr_anillo": return 400f;
            case "spr_eco": return 200f;
            case "spr_salida": return 200f;
            case "spr_motor": return 256f;
            case "spr_particula": return 256f;
            case "spr_marca": return 256f;
            default: return 100f;
        }
    }

    public static Sprite Sprite(string path)
    {
        Sprite s;
        // Si Unity descargó el sprite (cambio de escena), el caché guarda un objeto destruido: se vuelve a cargar.
        if (sprites.TryGetValue(path, out s) && s != null) return s;
        Texture2D t = Resources.Load<Texture2D>(path);
        if (t == null)
        {
            Debug.LogWarning("Nodo: no encontré la imagen " + path + " en Resources");
            s = SpriteFactory.WhiteCentered();
        }
        else
        {
            t.wrapMode = TextureWrapMode.Clamp;
            s = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f),
                                          PpuFor(path), 0, SpriteMeshType.FullRect);
            s.name = path;
        }
        sprites[path] = s;
        return s;
    }

    public static AudioClip Clip(string path)
    {
        AudioClip c;
        if (clips.TryGetValue(path, out c) && c != null) return c;
        c = Resources.Load<AudioClip>(path);
        if (c == null) Debug.LogWarning("Nodo: no encontré el sonido " + path + " en Resources");
        clips[path] = c;
        return c;
    }
}
