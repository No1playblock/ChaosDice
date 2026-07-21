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
            Assert.That(TowerDatabaseCsv.LoadRequired().Length, Is.GreaterThan(0));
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
