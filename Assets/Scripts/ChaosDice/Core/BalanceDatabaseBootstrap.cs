using System;
using System.Collections;
using UnityEngine;

namespace ChaosDice
{
    internal static class BalanceDatabaseBootstrap
    {
        private static StreamingAssetLoadState loadState;
        private static string loadFailure;

        public static bool IsLoaded => loadState == StreamingAssetLoadState.Loaded;
        public static string LoadFailure => loadFailure;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadState()
        {
            loadState = StreamingAssetLoadState.NotStarted;
            loadFailure = null;
        }

#if UNITY_EDITOR
        internal static void ResetForTests()
        {
            ResetLoadState();
            EnemyDatabaseCsv.ResetForTests();
            RuleDatabaseCsv.ResetForTests();
            TowerDatabaseCsv.ResetForTests();
            CommanderDatabaseCsv.ResetForTests();
        }
#endif

        public static IEnumerator PreloadAsync()
        {
            if (loadState == StreamingAssetLoadState.Loading)
            {
                while (loadState == StreamingAssetLoadState.Loading)
                {
                    yield return null;
                }

                yield break;
            }

            if (loadState == StreamingAssetLoadState.Loaded || loadState == StreamingAssetLoadState.Failed)
            {
                yield break;
            }

            loadState = StreamingAssetLoadState.Loading;
            var defaultRules = RuleDraftSystem.CreateDefaultRules();
            var defaultCommanders = ChaosDiceDefaults.CreateCommanders();

            yield return EnemyDatabaseCsv.PreloadAsync();
            yield return RuleDatabaseCsv.PreloadAsync(defaultRules);
            yield return TowerDatabaseCsv.PreloadAsync();
            yield return CommanderDatabaseCsv.PreloadAsync(defaultCommanders);

            if (!EnemyDatabaseCsv.IsLoaded || !RuleDatabaseCsv.IsLoaded || !TowerDatabaseCsv.IsLoaded || !CommanderDatabaseCsv.IsLoaded)
            {
                loadFailure = "enemy=" + Describe(EnemyDatabaseCsv.IsLoaded, EnemyDatabaseCsv.LoadFailure)
                              + ", rule=" + Describe(RuleDatabaseCsv.IsLoaded, RuleDatabaseCsv.LoadFailure)
                              + ", tower=" + Describe(TowerDatabaseCsv.IsLoaded, TowerDatabaseCsv.LoadFailure)
                              + ", commander=" + Describe(CommanderDatabaseCsv.IsLoaded, CommanderDatabaseCsv.LoadFailure);
                loadState = StreamingAssetLoadState.Failed;
                Debug.LogError("[BalanceDatabaseBootstrap] Balance CSV preload failed: " + loadFailure);
                yield break;
            }

            loadState = StreamingAssetLoadState.Loaded;
            Debug.Log("[BalanceDatabaseBootstrap] Loaded enemy_database.csv, rule_database.csv, tower_database.csv, and commander_database.csv.");
        }

        public static void EnsureLoaded()
        {
            if (loadState == StreamingAssetLoadState.Loaded)
            {
                return;
            }

            var reason = loadState == StreamingAssetLoadState.Failed
                ? loadFailure
                : "queried before preload completed (state=" + loadState + ")";
            var message = "[BalanceDatabaseBootstrap] Balance database is unavailable: " + reason;
            Debug.LogError(message);
            throw new InvalidOperationException(message);
        }

        private static string Describe(bool loaded, string failure)
        {
            return loaded ? "loaded" : string.IsNullOrEmpty(failure) ? "not loaded" : failure;
        }
    }
}
