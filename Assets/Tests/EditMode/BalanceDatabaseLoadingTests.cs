using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class BalanceDatabaseLoadingTests
    {
[UnityTest]
        public IEnumerator EditorPreloadGatesQueriesThenLoadsAllFourCsvFiles()
        {
            BalanceDatabaseBootstrap.ResetForTests();

            LogAssert.Expect(
                LogType.Error,
                new Regex("Balance database is unavailable: queried before preload completed.*NotStarted"));
            Assert.Throws<InvalidOperationException>(() => BalanceDatabaseBootstrap.EnsureLoaded());

            yield return BalanceDatabaseBootstrap.PreloadAsync();

            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);
            Assert.That(EnemyDatabaseCsv.LoadRequired().Length, Is.EqualTo(4));
            Assert.That(RuleDatabaseCsv.LoadOrDefault(RuleDraftSystem.CreateDefaultRules()).Length, Is.EqualTo(72));
            var towers = TowerDatabaseCsv.LoadRequired();
            Assert.That(towers.Length, Is.EqualTo(3));
            foreach (var tower in towers) Assert.That(tower.Range, Is.EqualTo(3f));

            var alley = towers[(int)TowerFaction.Alley];
            Assert.That(alley.Damage, Is.EqualTo(6f));
            Assert.That(alley.FireInterval, Is.EqualTo(1f));
            Assert.That(alley.CritChance, Is.EqualTo(0.10f));
            Assert.That(alley.CritMult, Is.EqualTo(10f));
            Assert.That(alley.BeamPathMult, Is.EqualTo(1f));

            var sniper = towers[(int)TowerFaction.Sniper];
            Assert.That(sniper.Damage, Is.EqualTo(11f));
            Assert.That(sniper.FireInterval, Is.EqualTo(2.5f));
            Assert.That(sniper.PierceFalloff, Is.EqualTo(1f));
            Assert.That(sniper.BeamPathMult, Is.EqualTo(1f));

            var witch = towers[(int)TowerFaction.Witch];
            Assert.That(witch.DotTickDamage, Is.EqualTo(3f));
            Assert.That(witch.DotDuration, Is.EqualTo(3f));
            Assert.That(witch.RedeployInterval, Is.EqualTo(2.5f));
            Assert.That(witch.BeamPathMult, Is.EqualTo(1f));
            Assert.That(CommanderDatabaseCsv.LoadOrDefault(ChaosDiceDefaults.CreateCommanders()).Length, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator MissingStreamingAssetFailsLoudlyWithFileAndUri()
        {
            const string missing = "Balance/__codex_missing_balance_probe__.csv";
            var result = default(StreamingAssetsTextResult);

            LogAssert.Expect(
                LogType.Error,
                new Regex("StreamingAssetsTextLoader.*__codex_missing_balance_probe__.*file:.*(404|not found)", RegexOptions.IgnoreCase));
            yield return StreamingAssetsTextLoader.LoadText(missing, value => result = value);

            Assert.That(result.Succeeded, Is.False);
            StringAssert.Contains("__codex_missing_balance_probe__.csv", result.Uri);
            Assert.That(result.Error, Is.Not.Empty);
        }
    }
}
