using NUnit.Framework;
using Nodo.Core;

public class ProgressTests
{
    [Test]
    public void SinReiniciosYBajoLaMetaDaTresSellos()
    {
        int s = Seals.Compute(0, 1, 1, 50f, 30f);
        Assert.AreEqual(3, Seals.Count(s));
    }

    [Test]
    public void UnReinicioQuitaSinRuido()
    {
        int s = Seals.Compute(1, 1, 1, 10f, 30f);
        Assert.IsFalse(Seals.Has(s, 1));
        Assert.IsTrue(Seals.Has(s, 0));
    }

    [Test]
    public void SinMetaDeAjustesSeMidePorTiempo()
    {
        Assert.IsTrue(Seals.Has(Seals.Compute(0, 0, -1, 18f, 20f), 2));
        Assert.IsFalse(Seals.Has(Seals.Compute(0, 0, -1, 25f, 20f), 2));
    }

    [Test]
    public void ElContadorGuardaElTiempoAntesDelPrimerAjuste()
    {
        var t = new PlayTracker();
        t.StartAttempt();
        t.Tick(2.5f);
        t.Count();
        t.Tick(1f);
        t.Count();
        Assert.AreEqual(2, t.Adjustments);
        Assert.AreEqual(2.5f, t.TimeToFirst, 0.001f);
    }

    [Test]
    public void CadaNivelMarcaHabilidades()
    {
        foreach (LevelDef lv in Levels.All) Assert.AreNotEqual(Skill.None, lv.Skills);
    }
}
