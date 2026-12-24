using System.Collections.Generic;
using NUnit.Framework;
using Nodo.Core;

// Revisa con el solver que cada nivel cumpla su diseño: que se pueda ganar, que no se gane sin hacer lo que enseña,
// y que perdone un poco. Si cambias un número de Levels.cs y algo se rompe, estas pruebas lo dicen.
public class LevelTests
{
    static bool Adjustable(LevelDef lv) { return lv.AllowMove || lv.AllowTune || lv.AllowPhase; }

    [Test]
    public void HayDieciseisNivelesEnDosCapitulos()
    {
        Assert.AreEqual(16, Levels.Count);
        for (int i = 0; i < 16; i++) Assert.AreEqual(i < 8 ? 1 : 2, Levels.All[i].Chapter);
    }

    [Test]
    public void LosNivelesDeCaminarSePuedenGanar([Range(0, 15)] int i)
    {
        LevelDef lv = Levels.All[i];
        if (lv.WinBySilence) Assert.Ignore("se gana callando la sala");
        // 1.3: el ruido lastima 30 % más que en el juego, para asegurar que hay margen
        Assert.Greater(LevelSolver.SolvePlan(lv, 1.3f), 0f);
    }

    [Test]
    public void SinAjustarNoSePasa([Range(0, 15)] int i)
    {
        LevelDef lv = Levels.All[i];
        if (!Adjustable(lv) || lv.WinBySilence) Assert.Ignore("no se ajusta nada");
        Assert.Less(LevelSolver.SolveStart(lv, 40f, 0.8f), 0f);
    }

    [Test]
    public void LosNivelesDeReflejosPerdonanUnPoco([Values(8, 12, 13, 14)] int i)
    {
        LevelDef lv = Levels.All[i];
        var q = new SolveQuery { SX = lv.SpawnX, SY = lv.SpawnY, GX = lv.ExitX, GY = lv.ExitY, DamageScale = 1.3f, Slow = 1.25f, Horizon = 45f };
        Assert.IsTrue(LevelSolver.Run(lv, lv.StartTs(), lv.StartHs(), lv.StartPhs(), q).Ok, "caminando 25 % más lento ya no se puede");
    }

    [Test]
    public void SilEmpiezaEnSilencio([Range(0, 15)] int i)
    {
        LevelDef lv = Levels.All[i];
        Assert.Less(LevelSolver.SampleAt(lv, lv.StartTs(), lv.StartHs(), lv.StartPhs(), 0, lv.SpawnX, lv.SpawnY, 0.0), 0.45f);
    }

    [Test]
    public void LosMotoresSeCallanConLaSolucion([Values(7, 15)] int i)
    {
        LevelDef lv = Levels.All[i];
        PlanStep[] plan = lv.FullPlan();
        Assert.AreEqual(lv.Stages != null ? lv.Stages.Length : 1, plan.Length);
        var e = new EmitterState[WaveField.MaxEmitters];
        for (int s = 0; s < plan.Length; s++)
        {
            var f = new WaveField(96, 54, 16f, 9f, new FieldSettings());
            int n = lv.Emitters(e, plan[s].T, plan[s].H, plan[s].Ph, s, 0.7);
            for (int k = 0; k < n; k++) f.SetEmitter(k, e[k]);
            f.SetEmitterCount(n);
            f.Evaluate(0.7);
            Assert.GreaterOrEqual(f.SilentRatio(), 0.95f, "etapa " + (s + 1));
        }
    }

    [Test]
    public void LaMetaDeAjustesAlcanza([Range(0, 15)] int i)
    {
        LevelDef lv = Levels.All[i];
        if (lv.ParAdjustments < 0) Assert.Ignore("se mide por tiempo");
        PlanStep[] plan = lv.FullPlan();
        float[] t = lv.StartTs(); int[] h = lv.StartHs(), p = lv.StartPhs();
        int used = 0;
        foreach (PlanStep s in plan)
        {
            for (int k = 0; k < t.Length; k++)
            {
                if (System.Math.Abs(t[k] - s.T[k]) > 0.001f) used++;
                if (h[k] != s.H[k]) used++;
                used += Challenge.PhaseDistance(p[k], s.Ph[k]);
            }
            t = s.T; h = s.H; p = s.Ph;
        }
        Assert.LessOrEqual(used, lv.ParAdjustments);
    }

    [Test]
    public void NadaQuedaEncimaDeUnMuro([Range(0, 15)] int i)
    {
        LevelDef lv = Levels.All[i];
        var pts = new List<float[]> { new[] { lv.SpawnX, lv.SpawnY } };
        if (!lv.WinBySilence) pts.Add(new[] { lv.ExitX, lv.ExitY });
        foreach (SparkDef s in lv.Sparks) pts.Add(new[] { s.X, s.Y });
        foreach (EcoDef s in lv.Ecos) pts.Add(new[] { s.X, s.Y });
        foreach (float[] q in pts) foreach (WallDef w in lv.Walls) Assert.Greater(w.Distance(q[0], q[1]), 0.25f);
    }
}
