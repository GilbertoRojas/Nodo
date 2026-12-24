using System.Collections.Generic;
using UnityEngine;

// Carga y guarda en memoria las imágenes, los sonidos y los materiales que viven en las carpetas Resources.
// Los sprites se arman aquí, por código, para controlar su tamaño exacto sin depender de los ajustes de importación.
public static class Res
{
    static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static Texture2D Texture(string path)
    {
        Texture2D t;
        if (textures.TryGetValue(path, out t) && t != null) return t;
        t = Resources.Load<Texture2D>(path);
        if (t == null) Debug.LogWarning("Nodo: falta la imagen " + path);
        textures[path] = t;
        return t;
    }

    static Sprite Make(string key, string path, float pixelsPerUnit, Vector4 border)
    {
        Sprite s;
        if (sprites.TryGetValue(key, out s) && s != null) return s;
        Texture2D t = Texture(path);
        if (t == null) return null;
        s = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        s.name = path;
        sprites[key] = s;
        return s;
    }

    // Para la interfaz: 100 pixeles por unidad, que es lo que espera el Canvas.
    public static Sprite Sprite(string path) { return Make(path, path, 100f, Vector4.zero); }

    // Para el mundo: un sprite que mide "width" unidades de ancho.
    public static Sprite World(string path, float width)
    {
        Texture2D t = Texture(path);
        return t == null ? null : Make(path + "@" + width.ToString("0.###"), path, t.width / width, Vector4.zero);
    }

    // Una caja que se estira en nueve partes: las esquinas no se deforman. border va en pixeles de la imagen.
    public static Sprite Sliced(string path, float border, float pixelsPerUnit = 100f)
    {
        return Make(path + "#" + border + "/" + pixelsPerUnit, path, pixelsPerUnit, Vector4.one * border);
    }

    public static AudioClip Clip(string path)
    {
        AudioClip c;
        if (clips.TryGetValue(path, out c) && c != null) return c;
        c = Resources.Load<AudioClip>(path);
        if (c == null) Debug.LogWarning("Nodo: falta el sonido " + path);
        clips[path] = c;
        return c;
    }

    // Un material nuevo a partir de un shader de la carpeta Shaders.
    public static Material Material(string shader)
    {
        Shader s = Resources.Load<Shader>("Shaders/" + shader);
        if (s == null) { Debug.LogError("Nodo: falta el shader " + shader); return null; }
        return new Material(s);
    }

    public static Font Font(string name) { return Resources.Load<Font>("Fuentes/" + name); }
}
