using System;
using System.Numerics;
using ChaosDice;
using NUnit.Framework;
using UnityEngine;

public sealed class ExactHpNumericTests
{
    [TestCase(96)] [TestCase(100)] [TestCase(130)] [TestCase(10000)]
    public void ApprovedHpCapIsAppliedBeforeIntConversion(int wave)
        => Assert.That(ChaosDiceDefaults.ScaleHp(500, wave), Is.EqualTo(int.MaxValue));

    [Test] public void GeneratedBossRetainsExactCapDespiteLegacyFloatProjection()
    {
        var cursor = ChaosDiceDefaults.CreateWave(100).SpawnPlan.CreateCursor();
        cursor.TryNext(out var boss);
        Assert.That(boss.Archetype, Is.EqualTo(EnemyArchetype.Boss));
        Assert.That(boss.ExactMaxHp == (BigDyadic)int.MaxValue, Is.True);
        var hp = boss.ExactMaxHp;
        hp -= .25f;
        Assert.That(hp < boss.ExactMaxHp, Is.True, "Damage below the float ULP must still be retained.");
        Assert.That(hp + .25f == boss.ExactMaxHp, Is.True);
    }

    [Test] public void BinaryFractionDamageIsNotLostOrPrematurelyRounded()
    {
        BigDyadic cap = int.MaxValue;
        var hp = cap;
        for (int i = 0; i < 1000; i++) hp -= .01f;
        Assert.That(cap - hp == (BigDyadic).01f * 1000, Is.True);
        Assert.That(hp.RatioToSingle(cap), Is.InRange(0f, 1f));
        Assert.That((BigDyadic)3 - 5 == (BigDyadic)(-2), Is.True, "Existing overkill semantics remain signed.");
    }

    [TestCase(.5f, 0)] [TestCase(1.5f, 2)] [TestCase(2.5f, 2)] [TestCase(-1.5f, -2)]
    public void DamageRoundingKeepsMidpointToEven(float value, int expected)
        => Assert.That(((BigDyadic)value).RoundToEven() == expected, Is.True);

    [Test] public void ScoreDamageSaturatesAtApprovedDamageMaxWhileWavesAndKillsRemainUnbounded()
    {
        var go = new GameObject("ExactScoreDamageTest"); go.SetActive(false);
        try
        {
            var score = go.AddComponent<ScoreSystem>();
            score.ResetRun();
            BigInteger amount = BigInteger.One << 80;
            score.RegisterDamage((BigDyadic)amount);
            score.RegisterDamage((BigDyadic)3);
            Assert.That(score.DamageDealt == DamageScorePolicy.DAMAGE_MAX, Is.True);
            score.RegisterWaveClear(amount);
            score.RegisterWaveClear(1);
            Assert.That(score.WavesSurvived == amount, Is.True);
            typeof(ScoreSystem).GetField("kills", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(score, new NonNegativeCount(amount));
            score.RegisterKill();
            Assert.That(score.Kills == amount + 1, Is.True);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test] public void CounterParsingDoesNotDependOnMachineIntegerWidth()
    {
        string value = "184467440737095516160000";
        Assert.That(NonNegativeCount.Parse(value).Increment().ToString(), Is.EqualTo("184467440737095516160001"));
        Assert.Throws<FormatException>(() => NonNegativeCount.Parse("01"));
        Assert.Throws<FormatException>(() => NonNegativeCount.Parse("-1"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NonNegativeCount(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => { BigDyadic invalid = float.PositiveInfinity; });
    }
    [Test] public void RatioProjectionDoesNotCreateInfinityOverInfinity()
    {
        BigDyadic large = BigInteger.One << 4096;
        Assert.That(large.RatioToSingle(large), Is.EqualTo(1f));
        Assert.That(large.RatioToSingle(large * 2), Is.EqualTo(.5f));
    }
    [Test] public void RuleHpThresholdUsesExactFractionRatherThanRoundedDisplayRatio()
    {
        BigDyadic max = int.MaxValue;
        var current = max * .5f + .25f;
        Assert.That(current.RatioToSingle(max), Is.EqualTo(.5f), "The float display ratio cannot resolve this boundary.");
        var args = new RuleTriggerArgs(enemyHpRatio: new ExactHpRatio(current, max));
        Assert.That(args.EnemyHpRatio <= (ExactHpRatio).5f, Is.False);
        Assert.That(args.WithHandTier(3).EnemyHpRatio <= (ExactHpRatio).5f, Is.False);
    }
    [Test] public void SpawnCursorHandlesCountsBeyondLongWithoutFloatProgress()
    {
        BigInteger count = BigInteger.One << 80;
        var a = new EnemyDefinition { Archetype = EnemyArchetype.Grunt };
        var b = new EnemyDefinition { Archetype = EnemyArchetype.Runner };
        var plan = new WavePlan(new[] { a, b }, new[] { count, count });
        Assert.That(plan.Count == count * 2, Is.True);
        var cursor = plan.CreateCursor();
        cursor.TryNext(out var first); cursor.TryNext(out var second);
        Assert.That(first, Is.SameAs(a)); Assert.That(second, Is.SameAs(b));
        var progress = new ExactHpRatio((BigDyadic)(count + 1), (BigDyadic)(count * 2));
        Assert.That(progress > (ExactHpRatio).5f, Is.True);
        cursor.Complete(); Assert.That(cursor.Position == count * 2, Is.True);
    }
    [Test] public void RuntimeHpRetainsTinyDamageAndKillsOnce()
    {
        var host = new GameObject("ExactHpRuntimeTest"); host.SetActive(false);
        try
        {
            var wave = host.AddComponent<WaveSystem>();
            var enemy = new EnemyRuntime { Id = 711, Hp = int.MaxValue, Definition = new EnemyDefinition { MaxHp = 1f } };
            var enemies = (System.Collections.Generic.List<EnemyRuntime>)typeof(WaveSystem)
                .GetField("enemies", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(wave);
            enemies.Add(enemy);
            Assert.That(wave.DamageEnemy(enemy, .25f), Is.True);
            Assert.That(enemy.Hp + .25f == (BigDyadic)int.MaxValue, Is.True);
            Assert.That(wave.DamageEnemy(enemy, int.MaxValue), Is.True);
            Assert.That(enemies, Is.Empty);
            Assert.That(wave.DamageEnemy(enemy, 1), Is.False);
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
    }
}
