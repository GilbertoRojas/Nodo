using NUnit.Framework;
using Nodo.Core;

// Revisa con el solver que cada nivel cumpla su diseño:
// los niveles 1 a 3 se ganan caminando, y del 4 al 7 la configuración inicial no deja pasar
// pero la solución conocida sí. El nivel 8 queda en silencio con la solución.
public class LevelTests
{
    [Test]
    public void HayOchoNiveles()
    {
        Assert.AreEqual(8, Levels.Count);
    }

    [Test]
    public void LosNivelesUnoADosYTresSeGananCaminando([Values(0, 1, 2)] int i)
    {
        Assert.Greater(LevelSolver.SolveStart(Levels.All[i], 40f, 1.3f), 0f);
    }

    [Test]
    public void SinAjustarNoSePasa([Values(3, 4, 5, 6)] int i)
    {
        Assert.Less(LevelSolver.SolveStart(Levels.All[i], 40f, 0.7f), 0f);
    }

    [Test]
    public void ConLaSolucionSiSePasa([Values(3, 4, 5, 6)] int i)
    {
        LevelDef lv = Levels.All[i];
        Assert.Greater(LevelSolver.Solve(lv, lv.SolutionStates(), 40f, 1.3f), 0f);
    }

    [Test]
    public void SilEmpiezaEnSilencio([Values(0, 1, 2, 3, 4, 5, 6, 7)] int i)
    {
        LevelDef lv = Levels.All[i];
        var f = new WaveField(2, 2, 16f, 9f, new FieldSettings());
        lv.ApplyStart(f);
        Assert.Less(f.SampleAt(lv.SpawnX, lv.SpawnY, 0.0), f.Settings.EdgeMax);
    }

    [Test]
    public void ElMotorSeCallaConLaSolucion()
    {
        LevelDef lv = Levels.All[7];
        var f = new WaveField(80, 45, 16f, 9f, new FieldSettings());
        f.SetEmitter(0, lv.MotorState);
        EmitterState[] sol = lv.SolutionStates();
        for (int i = 0; i < sol.Length; i++) f.SetEmitter(i + 1, sol[i]);
        f.Evaluate(0.0);
        Assert.GreaterOrEqual(f.SilentRatio(), 0.95f);
    }
}
