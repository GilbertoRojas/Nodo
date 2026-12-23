using NUnit.Framework;
using Nodo.Core;

public class WaveFieldTests
{
    WaveField Make() { return new WaveField(32, 18, 16f, 9f, new FieldSettings()); }

    // ===== Pruebas del día 1 =====

    [Test]
    public void DosEmisoresIgualesYOpuestosEnElMismoLugarSeCancelan()
    {
        var f = Make();
        f.SetEmitter(0, new EmitterState(0f, 0f, 2, 0));
        f.SetEmitter(1, new EmitterState(0f, 0f, 2, 4)); // 4 pasos son PI
        Assert.Less(f.SampleAt(3f, 2f, 0.0), 0.001f);
    }

    [Test]
    public void DosEmisoresEnFaseSeSumanEnElPuntoMedio()
    {
        var f = Make();
        f.SetEmitter(0, new EmitterState(-2f, 0f, 2, 0));
        f.SetEmitter(1, new EmitterState(2f, 0f, 2, 0));
        Assert.Greater(f.SampleAt(0f, 0f, 0.0), 0.999f);
    }

    [Test]
    public void MismoTonoDaUnPatronQuieto()
    {
        var f = Make();
        f.SetEmitter(0, new EmitterState(-3f, 0f, 2, 0));
        f.SetEmitter(1, new EmitterState(3f, 0f, 2, 2));
        float a = f.SampleAt(1.3f, 0.7f, 0.0);
        float b = f.SampleAt(1.3f, 0.7f, 5.17);
        Assert.AreEqual(a, b, 0.001f);
    }

    [Test]
    public void TonosDistintosHacenQueLate()
    {
        var f = Make();
        f.SetEmitter(0, new EmitterState(-3f, 0f, 3, 0));
        f.SetEmitter(1, new EmitterState(3f, 0f, 4, 0));
        float min = 1f, max = 0f;
        for (double t = 0.0; t < 3.0; t += 0.05)
        {
            float v = f.SampleAt(0.7f, 1.1f, t);
            if (v < min) min = v;
            if (v > max) max = v;
        }
        Assert.Greater(max - min, 0.9f);
    }

    // ===== Pruebas del día 2 =====

    // La versión rápida (Evaluate con caché) debe dar lo mismo que la exacta (SampleAt).
    [Test]
    public void EvaluateCoincideConSampleAt()
    {
        var f = Make();
        f.SetEmitter(0, new EmitterState(-4f, 1f, 2, 1));
        f.SetEmitter(1, new EmitterState(3f, -2f, 3, 0));
        f.SetEmitter(2, new EmitterState(0f, 3f, 1, 5, 0.5f));
        double t = 1.7;
        f.Evaluate(t);
        int i = 10, j = 5;
        float x = (i + 0.5f) / 32f * 16f - 8f;
        float y = (j + 0.5f) / 18f * 9f - 4.5f;
        Assert.AreEqual(f.SampleAt(x, y, t), f.Envelope[j * 32 + i], 0.0001f);
    }

    // Mide cuánto tarda Evaluate en la rejilla real de 128 x 72. Anota el resultado en el Excel (F01).
    [Test]
    public void EvaluateTardaPocoPorCuadro()
    {
        var f = new WaveField(128, 72, 16f, 9f, new FieldSettings());
        for (int i = 0; i < 6; i++)
            f.SetEmitter(i, new EmitterState(i - 3f, i * 0.5f, 1 + i % 4, i % 8));
        f.Evaluate(0.0); // la primera vez construye la caché
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int n = 0; n < 100; n++) f.Evaluate(n * 0.016);
        sw.Stop();
        double ms = sw.ElapsedMilliseconds / 100.0;
        UnityEngine.Debug.Log("Evaluate: " + ms + " ms por llamada");
        Assert.Less(ms, 5.0);
    }
}
