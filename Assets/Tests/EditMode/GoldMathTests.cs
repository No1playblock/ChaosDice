using System.Numerics;
using ChaosDice;
using NUnit.Framework;

public sealed class GoldMathTests
{
    [Test] public void CreditUsesUnboundedIntermediateAndCapsOnlyFinalBalance()
    {
        Assert.That(GoldMath.Credit(long.MaxValue - 2, 1), Is.EqualTo(long.MaxValue - 1));
        Assert.That(GoldMath.Credit(long.MaxValue - 2, BigInteger.One << 200), Is.EqualTo(long.MaxValue));
        Assert.That(GoldMath.Credit(20, -(BigInteger.One << 200)), Is.Zero);
    }

    [Test] public void DebitRejectsUnaffordableCostWithoutReducingItToTheCap()
    {
        Assert.That(GoldMath.TryDebit(long.MaxValue, (BigInteger)long.MaxValue + 1, out var unchanged), Is.False);
        Assert.That(unchanged, Is.EqualTo(long.MaxValue));
        Assert.That(GoldMath.TryDebit(long.MaxValue, long.MaxValue, out var remaining), Is.True);
        Assert.That(remaining, Is.Zero);
        Assert.That(GoldMath.TryDebit(7, 8, out unchanged), Is.False);
        Assert.That(unchanged, Is.EqualTo(7));
        Assert.That(GoldMath.TryDebit(7, -1, out unchanged), Is.False);
    }
}
