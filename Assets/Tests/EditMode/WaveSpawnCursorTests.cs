using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ChaosDice;
using NUnit.Framework;
using UnityEngine;

public sealed class WaveSpawnCursorTests
{
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    public static IEnumerable<int> CompatibilityWaves => Enumerable.Range(1, 71);

    [TestCaseSource(nameof(CompatibilityWaves))]
    public void FullSequenceMatchesFormerArrayBuilder(int wave)
    {
        var actual = ChaosDiceDefaults.CreateWave(wave);
        float budget = (float)typeof(ChaosDiceDefaults).GetMethod("CalculateWaveBudget", StaticPrivate).Invoke(null, new object[] { new System.Numerics.BigInteger(wave) });
        var share = typeof(ChaosDiceDefaults).GetMethod("GetBudgetShare", StaticPrivate);
        var types = new List<EnemyArchetype>(); var counts = new List<int>();
        var costs = new[] { 1f, .6f, 4f };
        for (int i = 0; i < 3; i++)
        {
            var archetype = (EnemyArchetype)i;
            float fraction = (float)share.Invoke(null, new object[] { actual.Kind, archetype, new System.Numerics.BigInteger(wave) });
            if (fraction <= 0) continue;
            types.Add(archetype); counts.Add(Mathf.Max(1, Mathf.RoundToInt(budget * fraction / costs[i])));
        }
        int total = counts.Sum(); var placed = new int[counts.Count];
        var expected = new List<EnemyArchetype>(total + 1);
        if (actual.Kind == WaveKind.Boss) expected.Add(EnemyArchetype.Boss);
        for (int position = 0; position < total; position++)
        {
            int selected = -1; float selectedDeficit = float.NegativeInfinity;
            for (int i = 0; i < counts.Count; i++)
            {
                if (placed[i] >= counts[i]) continue;
                float deficit = (position + 1f) * counts[i] / total - placed[i];
                if (deficit > selectedDeficit) { selected = i; selectedDeficit = deficit; }
            }
            expected.Add(types[selected]); placed[selected]++;
        }
        Assert.That(actual.SpawnPlan.Count, Is.EqualTo(new System.Numerics.BigInteger(expected.Count)));
        CollectionAssert.AreEqual(expected, actual.SpawnPlan.Select(x => x.Archetype));
    }

    [Test] public void IndependentCursorsAndExhaustionPreserveComposition()
    {
        var a = new EnemyDefinition { Archetype = EnemyArchetype.Grunt };
        var b = new EnemyDefinition { Archetype = EnemyArchetype.Runner };
        var plan = new WavePlan(new[] { a, b }, new[] { 2, 2 });
        var first = plan.CreateCursor(); var second = plan.CreateCursor();
        first.TryNext(out var initial); second.TryNext(out var repeated);
        Assert.That(initial, Is.SameAs(a), "Ties keep the earlier archetype.");
        Assert.That(repeated, Is.SameAs(initial));
        first.Complete(); Assert.That(first.TryNext(out _), Is.False);
        Assert.That(second.TryNext(out _), Is.True);
        Assert.That(WavePlan.Empty.CreateCursor().TryNext(out _), Is.False);
    }

    [Test] public void Wave130DoesNotAllocatePerSpawnQueue()
    {
        ChaosDiceDefaults.CreateWave(130); // Warm resource imports.
        long before = GC.GetAllocatedBytesForCurrentThread();
        var plan = ChaosDiceDefaults.CreateWave(130).SpawnPlan;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(plan.Count, Is.EqualTo(new System.Numerics.BigInteger(17873729)));
        Assert.That(allocated, Is.LessThan(1024 * 1024), "Must not allocate a 17-million-reference queue.");
        var cursor = plan.CreateCursor();
        Assert.That(cursor.TryNext(out var enemy), Is.True);
        Assert.That(enemy.Archetype, Is.EqualTo(EnemyArchetype.Boss));
    }

    [TestCase(1, false)]
    [TestCase(10, true)]
    public void RuntimeTimerKeepsFirstSpawnLeadAndNoCatchUp(int index, bool boss)
    {
        var state = UnityEngine.Random.state;
        var go = new GameObject("WaveCursorTimingTest"); go.SetActive(false);
        try
        {
            var wave = go.AddComponent<WaveSystem>();
            var step = typeof(WaveSystem).GetMethod("AdvanceWave", BindingFlags.Instance | BindingFlags.NonPublic);
            wave.BeginWave(index); Assert.That(wave.Spawned, Is.EqualTo(new System.Numerics.BigInteger(1)));
            step.Invoke(wave, new object[] { 0f });
            Assert.That(wave.Spawned, Is.EqualTo(new System.Numerics.BigInteger(boss ? 1 : 2)));
            if (boss) { step.Invoke(wave, new object[] { 2f }); Assert.That(wave.Spawned, Is.EqualTo(new System.Numerics.BigInteger(2))); }
            step.Invoke(wave, new object[] { 10f });
            Assert.That(wave.Spawned, Is.EqualTo(new System.Numerics.BigInteger(3)), "A large frame still spawns at most once.");
            step.Invoke(wave, new object[] { 0f });
            Assert.That(wave.Spawned, Is.EqualTo(new System.Numerics.BigInteger(3)), "Timer overshoot is not carried into the next spawn.");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Random.state = state; }
    }
}
