using UnityEngine;

// La música. Cambia de pista con un cruce suave y se "tapa" cuando Sil está en el ruido:
// en silencio se oye clara y en el ruido se oye como detrás de una pared.
public class Music : MonoBehaviour
{
    public static Music I;

    AudioSource a, b;
    AudioLowPassFilter fa, fb;
    bool useA = true;
    string current = "";
    float duck = 1f, duckTarget = 1f;
    float open = 1f, openTarget = 1f;
    float mixA, mixB, check;

    void Awake()
    {
        I = this;
        a = Make("Musica A", out fa);
        b = Make("Musica B", out fb);
    }

    AudioSource Make(string n, out AudioLowPassFilter f)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.volume = 0f;
        s.priority = 0;
        f = go.AddComponent<AudioLowPassFilter>();
        f.cutoffFrequency = 22000f;
        return s;
    }

    // name: menu, capitulo1, capitulo2, jefe, final. Vacío para callarla.
    public void Play(string name)
    {
        if (name == current) return;
        current = name;
        useA = !useA;
        AudioSource s = useA ? a : b;
        if (string.IsNullOrEmpty(name)) return;
        s.clip = Res.Clip("Musica/mus_" + name);
        if (s.clip == null) return;
        s.time = 0f;
        s.Play();
    }

    // Qué tan callado está donde anda Sil: 0 silencio, 1 ruido total.
    public void SetNoise(float e) { openTarget = 1f - Mathf.Clamp01(e); }

    // Baja la música para que se oiga otra cosa (pausa, historia, final).
    public void SetDuck(float v) { duckTarget = v; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        duck = Mathf.MoveTowards(duck, duckTarget, dt * 1.5f);
        open = Mathf.Lerp(open, openTarget, 1f - Mathf.Exp(-dt * 6f));
        bool any = !string.IsNullOrEmpty(current);
        mixA = Mathf.MoveTowards(mixA, any && useA ? 1f : 0f, dt / 1.4f);
        mixB = Mathf.MoveTowards(mixB, any && !useA ? 1f : 0f, dt / 1.4f);
        float v = MasterVolume * duck * Mathf.Lerp(0.55f, 1f, open);
        a.volume = v * Mathf.Sqrt(mixA);
        b.volume = v * Mathf.Sqrt(mixB);
        // al conectar unos audífonos Unity detiene todo lo que suena: la pista que toca se vuelve a prender
        check += dt;
        if (check > 1f)
        {
            check = 0f;
            AudioSource now = useA ? a : b;
            if (any && now.clip != null && !now.isPlaying) now.Play();
        }
        if (mixA <= 0f && a.isPlaying) a.Stop();
        if (mixB <= 0f && b.isPlaying) b.Stop();
        // el filtro se mueve en escala logarítmica, que es como oímos
        float cut = Mathf.Exp(Mathf.Lerp(Mathf.Log(420f), Mathf.Log(20000f), open * open));
        fa.cutoffFrequency = fb.cutoffFrequency = cut;
    }

    static float MasterVolume { get { return SaveSystem.Data.musicVolume * 0.62f; } }
}
