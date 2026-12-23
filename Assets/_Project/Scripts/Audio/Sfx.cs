using UnityEngine;

// Los efectos de sonido que sí son archivos (S1, S2, S5, S6 y S7 de la tabla C.5).
public class Sfx : MonoBehaviour
{
    public static Sfx I;

    AudioSource oneShots;
    AudioSource ecoLoop;
    AudioClip step, drag, click, ecoNear, ecoBurst;
    float stepTimer;

    void Awake()
    {
        I = this;
        oneShots = gameObject.AddComponent<AudioSource>();
        oneShots.playOnAwake = false;
        ecoLoop = gameObject.AddComponent<AudioSource>();
        ecoLoop.playOnAwake = false;
        ecoLoop.loop = true;
        ecoLoop.volume = 0f;
        step = Res.Clip("Sfx/sfx_paso");
        drag = Res.Clip("Sfx/sfx_arrastre");
        click = Res.Clip("Sfx/sfx_bocina_afinada");
        ecoNear = Res.Clip("Sfx/sfx_eco_cerca");
        ecoBurst = Res.Clip("Sfx/sfx_eco_reventado");
        if (ecoNear != null) { ecoLoop.clip = ecoNear; }
    }

    void Play(AudioClip c, float v) { if (c != null) oneShots.PlayOneShot(c, v); }

    public void Click() { Play(click, 0.5f); }
    public void Drag() { Play(drag, 0.5f); }
    public void EcoBurst() { Play(ecoBurst, 0.8f); }

    // Pasos suaves mientras Sil camina en silencio.
    public void Steps(bool walkingInSilence, float dt)
    {
        if (!walkingInSilence) { stepTimer = 0.1f; return; }
        stepTimer -= dt;
        if (stepTimer <= 0f)
        {
            stepTimer = 0.32f;
            Play(step, 0.35f);
        }
    }

    // Zumbido del eco más cercano: 0 lejos, 1 encima.
    public void EcoNear(float closeness)
    {
        if (ecoLoop.clip == null) return;
        float v = Mathf.Clamp01(closeness) * 0.6f;
        ecoLoop.volume = Mathf.MoveTowards(ecoLoop.volume, v, Time.unscaledDeltaTime * 2f);
        if (ecoLoop.volume > 0.001f && !ecoLoop.isPlaying) ecoLoop.Play();
        if (ecoLoop.volume <= 0.001f && ecoLoop.isPlaying) ecoLoop.Stop();
    }
}
