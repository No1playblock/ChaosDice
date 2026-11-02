using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using ChaosDice;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class DamageScoreCapTests
{
    [Test] public void AccumulationKeepsPerHitRoundingAndSaturatesOnlyFinalTotal()
    {
        var go = new GameObject("DamageScoreCapTest"); go.SetActive(false);
        try
        {
            var score = go.AddComponent<ScoreSystem>(); score.ResetRun();
            BigInteger max = DamageScorePolicy.DAMAGE_MAX;
            score.RegisterDamage((BigDyadic)(max - 2));
            score.RegisterDamage(-100);
            Assert.That(score.DamageDealt == max - 2, Is.True);
            score.RegisterDamage(.5f); // Per-hit ties-to-even remains zero.
            Assert.That(score.DamageDealt == max - 2, Is.True);
            score.RegisterDamage(1);
            Assert.That(score.DamageDealt == max - 1, Is.True);
            score.RegisterDamage(1);
            Assert.That(score.DamageDealt == max, Is.True);
            score.RegisterDamage((BigDyadic)(BigInteger.One << 200));
            Assert.That(score.DamageDealt == max, Is.True);
            score.ResetRun();
            score.RegisterDamage(1.5f); score.RegisterDamage(2.5f);
            Assert.That(score.DamageDealt == 4, Is.True, "Do not round only after summing hits.");
            score.ResetRun(); Assert.That(score.DamageDealt.IsZero, Is.True);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test] public void DamageScoreCapDoesNotLimitExactHitOrHpSubtraction()
    {
        var go = new GameObject("UncappedHitTest"); go.SetActive(false);
        try
        {
            var wave = go.AddComponent<WaveSystem>();
            var score = go.AddComponent<ScoreSystem>();
            BigInteger hp = BigInteger.One << 120, hit = BigInteger.One << 100;
            // Deliberately synthetic HP isolates the hit API from the generated HP cap.
            var enemy = new EnemyRuntime { Id = 712, Hp = (BigDyadic)hp, Definition = new EnemyDefinition { MaxHp = 1f } };
            var enemies = (List<EnemyRuntime>)typeof(WaveSystem).GetField("enemies", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(wave);
            enemies.Add(enemy);
            Assert.That(wave.DamageEnemy(enemy, (BigDyadic)hit), Is.True);
            score.RegisterDamage((BigDyadic)hit);
            Assert.That(enemy.Hp == (BigDyadic)(hp - hit), Is.True);
            Assert.That(enemies.Contains(enemy), Is.True);
            Assert.That(score.DamageDealt == DamageScorePolicy.DAMAGE_MAX, Is.True);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
