using NUnit.Framework;
using Nodo.Core;

public class ChallengeTests
{
    static WaveField Grid() { return new WaveField(160, 90, 16f, 9f, new FieldSettings()); }

    [Test]
    public void LaMismaSemillaDaElMismoReto()
    {
        Challenge a = ChallengeGenerator.Generate(20261119, ChallengeDifficulty.Medio);
        Challenge b = ChallengeGenerator.Generate(20261119, ChallengeDifficulty.Medio);
        Assert.AreEqual(a.TargetNotch[0], b.TargetNotch[0]);
        Assert.AreEqual(a.TargetNotch[1], b.TargetNotch[1]);
        Assert.AreEqual(a.TargetH[1], b.TargetH[1]);
        Assert.AreEqual(a.Speakers[0].AX, b.Speakers[0].AX);
    }

    [Test]
    public void LlegarAlObjetivoDaCien([Values(0, 1, 2)] int d)
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            Challenge c = ChallengeGenerator.Generate(seed, (ChallengeDifficulty)d);
            WaveField a = Grid(), b = Grid();
            for (int i = 0; i < 2; i++) { a.SetEmitter(i, c.Target(i)); b.SetEmitter(i, c.Target(i)); }
            Assert.Greater(ChallengeGenerator.MatchAt(a, b, 1.3, a.Settings), 0.999f);
        }
    }

    [Test]
    public void QuedarseAUnaMuescaNoGana()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            Challenge c = ChallengeGenerator.Generate(seed, ChallengeDifficulty.Facil);
            WaveField a = Grid(), b = Grid();
            b.SetEmitter(0, c.Target(0));
            b.SetEmitter(1, c.Target(1));
            int n = c.TargetNotch[0] < 11 ? c.TargetNotch[0] + 1 : c.TargetNotch[0] - 1;
            a.SetEmitter(0, c.Speakers[0].State(Challenge.NotchT(n), c.TargetH[0], c.TargetPh[0]));
            a.SetEmitter(1, c.Target(1));
            Assert.Less(ChallengeGenerator.MatchAt(a, b, 0.0, a.Settings), ChallengeGenerator.MatchToWin);
        }
    }

    [Test]
    public void ElInicioNoSeParece()
    {
        Challenge c = ChallengeGenerator.Generate(7, ChallengeDifficulty.Dificil);
        WaveField a = Grid(), b = Grid();
        for (int i = 0; i < 2; i++) { a.SetEmitter(i, c.Start(i)); b.SetEmitter(i, c.Target(i)); }
        Assert.Less(ChallengeGenerator.MatchAt(a, b, 0.0, a.Settings), ChallengeGenerator.MatchToWin);
    }

    [Test]
    public void PrngEsDeterministico()
    {
        var a = new Prng(42);
        var b = new Prng(42);
        for (int i = 0; i < 100; i++) Assert.AreEqual(a.Next(), b.Next());
    }
}
