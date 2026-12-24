using UnityEngine;

// El sonido de Nodo no es un archivo: cada bocina es un oscilador que suena en su tono
// (110 Hz por el número de tono). El volumen de todo depende del campo donde está Sil.
// Si Sil está en silencio casi no se oye nada, en el ruido se oye fuerte, y como el campo late,
// el sonido late igual. Va en la cámara, junto al AudioListener.
public class NodoSynth : MonoBehaviour
{
    const int Max = 8;
    readonly float[] freq = new float[Max];
    readonly float[] amp = new float[Max];
    readonly float[] ampNow = new float[Max];
    readonly double[] phase = new double[Max];
    volatile float master;
    volatile float volume = 0.8f;   // el de efectos, de las opciones
    volatile int count;
    volatile float alarmAmp;
    volatile float alarmFreq = 400f;
    float masterNow, alarmNow;
    double alarmPhase;
    double sampleRate = 48000.0;

    void Awake() { OnAudioChange(false); AudioSettings.OnAudioConfigurationChanged += OnAudioChange; }
    void OnDestroy() { AudioSettings.OnAudioConfigurationChanged -= OnAudioChange; }

    // Unos audífonos pueden trabajar a otra velocidad que la bocina del celular; sin esto las notas saldrían desafinadas.
    void OnAudioChange(bool device) { sampleRate = AudioSettings.outputSampleRate; }

    public void SetCount(int n) { count = Mathf.Clamp(n, 0, Max); }
    public void SetMaster(float m) { master = Mathf.Clamp01(m); }
    public void SetVolume(float v) { volume = Mathf.Clamp01(v); }
    public void SetAlarm(float hz, float a) { alarmFreq = hz; alarmAmp = Mathf.Clamp01(a); }

    public void SetVoice(int i, float hz, float a)
    {
        if (i < 0 || i >= Max) return;
        freq[i] = hz;
        amp[i] = a;
    }

    public void Silence()
    {
        master = 0f;
        alarmAmp = 0f;
    }

    // Esto corre en el hilo de audio: solo datos simples, nada de Unity.
    void OnAudioFilterRead(float[] data, int channels)
    {
        int n = count;
        float m = master * volume;
        float al = alarmAmp * volume;
        float alf = alarmFreq;
        if (n == 0 && masterNow < 0.0005f && alarmNow < 0.0005f && m <= 0.0005f && al <= 0.0005f) return;
        const double TwoPi = 2.0 * System.Math.PI;
        // el volumen se acerca poco a poco al pedido, para que no truene
        float k = 1f / (float)(sampleRate * 0.03);
        for (int i = 0; i < data.Length; i += channels)
        {
            masterNow += (m - masterNow) * k;
            alarmNow += (al - alarmNow) * k;
            float v = 0f;
            for (int s = 0; s < n; s++)
            {
                ampNow[s] += (amp[s] - ampNow[s]) * k;
                phase[s] += TwoPi * freq[s] / sampleRate;
                if (phase[s] > TwoPi) phase[s] -= TwoPi;
                v += (float)System.Math.Sin(phase[s]) * ampNow[s];
            }
            v *= masterNow * 0.10f;
            if (alarmNow > 0.0005f)
            {
                alarmPhase += TwoPi * alf / sampleRate;
                if (alarmPhase > TwoPi) alarmPhase -= TwoPi;
                v += (float)System.Math.Sin(alarmPhase) * alarmNow * 0.05f;
            }
            for (int c = 0; c < channels; c++) data[i + c] += v;
        }
    }
}
