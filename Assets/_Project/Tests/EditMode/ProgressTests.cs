using NUnit.Framework;
using Nodo.Core;

public class ProgressTests
{
    [Test]
    public void SinReiniciosYBajoLaMetaDaTresSellos() { Assert.AreEqual(3, Seals.Count(Seals.Compute(0, 1, 1, 50f, 30f))); }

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
    public void ElJefeConservaLosAjustesDeCadaEtapa()
    {
        var t = new PlayTracker();
        t.StartAttempt(4, 30f);
        t.Count();
        Assert.AreEqual(5, t.Adjustments);
        Assert.AreEqual(30f, t.AttemptTime, 0.001f);
    }

    [Test]
    public void CadaNivelMarcaHabilidadesYLasSeisSeUsan()
    {
        Skill all = Skill.None;
        foreach (LevelDef lv in Levels.All) { Assert.AreNotEqual(Skill.None, lv.Skills); all |= lv.Skills; }
        for (int i = 0; i < Skills.Count; i++) Assert.IsTrue(Skills.Has(all, i), Skills.Names[i]);
    }

    [Test]
    public void ElTallerTieneUnaPiezaGratisPorCategoria()
    {
        Assert.AreEqual(Catalog.Categories, Catalog.Items.Length);
        foreach (Item[] c in Catalog.Items) Assert.AreEqual(0, c[0].Price);
    }

    [Test]
    public void LaHistoriaPagaMasDeLaMitadDelTaller()
    {
        Assert.Greater(Rewards.StoryTotal(Levels.Count) * 2, Catalog.TotalPrice());
        Assert.LessOrEqual(Rewards.Tide(500), 20);
    }
}
