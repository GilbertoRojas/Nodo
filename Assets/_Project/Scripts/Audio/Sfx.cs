using UnityEngine;

// Los efectos de sonido. Un par de fuentes para los sonidos sueltos y una por cada sonido que se queda sonando.
public class Sfx : MonoBehaviour
{
    public static Sfx I;

    AudioSource shots, shotsLow;
    Loop eco, sentinel, wave, motor;
    float stepTimer, railTimer;

    class Loop
    {
        public AudioSource Source;
        public float Target, Max;
        public void Tick(float dt, float master)
        {
            float v = Mathf.Clamp01(Target) * Max * master;
            Source.volume = Mathf.MoveTowards(Source.volume, v, dt * 1.6f);
            if (Source.volume > 0.001f && !Source.isPlaying && Source.clip != null) Source.Play();
            if (Source.volume <= 0.001f && Source.isPlaying) Source.Stop();
        }
    }

    void Awake()
    {
        I = this;
        shots = Source(false);
        shotsLow = Source(false);
        eco = MakeLoop("eco_bucle", 0.55f);
        sentinel = MakeLoop("centinela_bucle", 0.35f);
        wave = MakeLoop("ola_bucle", 0.85f);
        motor = MakeLoop("motor_bucle", 0.6f);
    }

    AudioSource Source(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        return s;
    }

    Loop MakeLoop(string clip, float max)
    {
        AudioSource s = Source(true);
        s.clip = Res.Clip("Sfx/sfx_" + clip);
        s.volume = 0f;
        return new Loop { Source = s, Max = max };
    }

    static float Volume { get { return SaveSystem.Data.soundVolume; } }

    public void Play(string name, float volume = 0.8f, float pitch = 1f)
    {
        AudioClip c = Res.Clip("Sfx/sfx_" + name);
        if (c == null || Volume <= 0f) return;
        AudioSource s = Mathf.Approximately(pitch, 1f) ? shots : shotsLow;
        if (s == shotsLow) s.pitch = pitch;
        s.PlayOneShot(c, volume * Volume);
    }

    public void Button() { Play("boton", 0.7f); Haptics.Tick(); }
    public void Back() { Play("volver", 0.7f); Haptics.Tick(); }
    public void Panel() { Play("panel", 0.6f); }

    // Pasos suaves mientras Sil camina en silencio.
    public void Steps(bool walking, float dt)
    {
        if (!walking) { stepTimer = 0.08f; return; }
        stepTimer -= dt;
        if (stepTimer > 0f) return;
        stepTimer = 0.27f;
        Play("paso", 0.35f, Random.Range(0.92f, 1.1f));
    }

    // El tictac de una bocina que corre por su riel.
    public void Rail(float speed, float dt)
    {
        if (speed < 0.2f) { railTimer = 0f; return; }
        railTimer -= dt * Mathf.Clamp(speed, 1f, 12f);
        if (railTimer > 0f) return;
        railTimer = 0.42f;
        Play("riel", 0.4f);
    }

    // Los que se quedan sonando: 0 nada, 1 al máximo.
    public void EcoNear(float v) { eco.Target = v; }
    public void SentinelNear(float v) { sentinel.Target = v; }
    public void WaveNear(float v) { wave.Target = v; }
    public void Motor(float v) { motor.Target = v; }

    public void SilenceLoops() { eco.Target = sentinel.Target = wave.Target = motor.Target = 0f; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime, v = Volume;
        eco.Tick(dt, v); sentinel.Tick(dt, v); wave.Tick(dt, v); motor.Tick(dt, v);
    }
}
