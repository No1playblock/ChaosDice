using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ChaosDice
{
    internal static class EnemyDatabaseCsv
    {
        private const string RelativePath = "Balance/enemy_database.csv";
        private static StreamingAssetLoadState loadState;
        private static EnemyDefinition[] loadedEnemies;
        private static string loadFailure;

        public static string ProjectPath => "Assets/StreamingAssets/" + RelativePath;
        public static bool IsLoaded => loadState == StreamingAssetLoadState.Loaded;
        public static string LoadFailure => loadFailure;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadState()
        {
            loadState = StreamingAssetLoadState.NotStarted;
            loadedEnemies = null;
            loadFailure = null;
        }

#if UNITY_EDITOR
        internal static void ResetForTests()
        {
            ResetLoadState();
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
            var readResult = default(StreamingAssetsTextResult);
            yield return StreamingAssetsTextLoader.LoadText(RelativePath, result => readResult = result);
            if (!readResult.Succeeded)
            {
                FailLoad("read failed at " + readResult.Uri + " (" + readResult.Error + ")");
                yield break;
            }

            var parsed = ParseRequired(readResult.Text);
            if (parsed == null || parsed.Length == 0)
            {
                FailLoad("parsing failed; no valid CSV enemy database was produced");
                yield break;
            }

            loadedEnemies = parsed;
            loadState = StreamingAssetLoadState.Loaded;
        }

        public static EnemyDefinition[] LoadRequired()
        {
            if (loadState != StreamingAssetLoadState.Loaded || loadedEnemies == null)
            {
                var reason = loadState == StreamingAssetLoadState.Failed
                    ? loadFailure
                    : "database queried before asynchronous preload completed (state=" + loadState + ")";
                var message = "[EnemyDatabaseCsv] Cannot query '" + RelativePath + "': " + reason;
                Debug.LogError(message);
                throw new InvalidOperationException(message);
            }

            return loadedEnemies;
        }

        private static EnemyDefinition[] ParseRequired(string text)
        {
            try
            {
                var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length <= 1)
                {
                    Debug.LogError("[EnemyDatabaseCsv] '" + RelativePath + "' has no enemy rows.");
                    return Array.Empty<EnemyDefinition>();
                }

                var header = BuildHeader(lines[0]);
                var loaded = new List<EnemyDefinition>();
                for (var i = 1; i < lines.Length; i++)
                {
                    var line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    EnemyDefinition definition;
                    if (!TryReadRow(line.Split(','), header, i + 1, out definition))
                    {
                        continue;
                    }

                    RemoveArchetype(loaded, definition.Archetype);
                    loaded.Add(definition);
                }

                var archetypeCount = Enum.GetValues(typeof(EnemyArchetype)).Length;
                if (loaded.Count != archetypeCount)
                {
                    Debug.LogError("[EnemyDatabaseCsv] Expected " + archetypeCount + " unique archetypes but loaded " + loaded.Count + ".");
                    return Array.Empty<EnemyDefinition>();
                }

                loaded.Sort((a, b) => a.Archetype.CompareTo(b.Archetype));
                return loaded.ToArray();
            }
            catch (Exception exception)
            {
                Debug.LogError("[EnemyDatabaseCsv] Failed to parse '" + RelativePath + "': " + exception.Message);
                return Array.Empty<EnemyDefinition>();
            }
        }

        private static bool TryReadRow(string[] cells, Dictionary<string, int> header, int line, out EnemyDefinition definition)
        {
            definition = null;
            EnemyArchetype archetype;
            float baseHp;
            float moveSpeed;
            int baseBounty;
            int leakDamage;
            float spawnCost;

            if (!Enum.TryParse(GetCell(cells, header, "Archetype"), true, out archetype)
                || !TryFloat(cells, header, "BaseHp", out baseHp)
                || !TryFloat(cells, header, "MoveSpeed", out moveSpeed)
                || !TryInt(cells, header, "BaseBounty", out baseBounty)
                || !TryInt(cells, header, "LeakDamage", out leakDamage))
            {
                Debug.LogError("[EnemyDatabaseCsv] Line " + line + " contains an invalid or missing value.");
                return false;
            }

            var spawnCostText = GetCell(cells, header, "SpawnCost");
            spawnCost = 0f;
            if (!string.IsNullOrEmpty(spawnCostText)
                && !float.TryParse(spawnCostText, NumberStyles.Float, CultureInfo.InvariantCulture, out spawnCost))
            {
                Debug.LogError("[EnemyDatabaseCsv] Line " + line + " contains an invalid SpawnCost.");
                return false;
            }

            if (baseHp <= 0f || moveSpeed <= 0f || baseBounty < 0 || leakDamage < 1
                || (archetype != EnemyArchetype.Boss && spawnCost <= 0f)
                || (archetype == EnemyArchetype.Boss && spawnCost < 0f))
            {
                Debug.LogError("[EnemyDatabaseCsv] Line " + line + " contains an out-of-range enemy value.");
                return false;
            }

            definition = new EnemyDefinition
            {
                Archetype = archetype,
                DisplayName = GetDisplayName(archetype),
                Color = GetColor(archetype),
                MaxHp = baseHp,
                MoveSpeed = moveSpeed,
                GoldReward = baseBounty,
                LeakDamage = leakDamage,
                SpawnCost = spawnCost
            };
            return true;
        }

        private static Dictionary<string, int> BuildHeader(string line)
        {
            var cells = line.Split(',');
            var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < cells.Length; i++)
            {
                var key = cells[i].Trim();
                if (!string.IsNullOrEmpty(key))
                {
                    header[key] = i;
                }
            }

            return header;
        }

        private static string GetCell(string[] cells, Dictionary<string, int> header, string column)
        {
            int index;
            return header.TryGetValue(column, out index) && index >= 0 && index < cells.Length
                ? cells[index].Trim()
                : string.Empty;
        }

        private static bool TryFloat(string[] cells, Dictionary<string, int> header, string column, out float value)
        {
            return float.TryParse(GetCell(cells, header, column), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryInt(string[] cells, Dictionary<string, int> header, string column, out int value)
        {
            return int.TryParse(GetCell(cells, header, column), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static void RemoveArchetype(List<EnemyDefinition> enemies, EnemyArchetype archetype)
        {
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                if (enemies[i].Archetype == archetype)
                {
                    enemies.RemoveAt(i);
                }
            }
        }

        private static string GetDisplayName(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    return "Chaos Squirrel";
                case EnemyArchetype.Brute:
                    return "Chaos Raccoon";
                case EnemyArchetype.Boss:
                    return "Chaos Coyote Boss";
                default:
                    return "Chaos Pigeon";
            }
        }

        private static Color GetColor(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    return new Color(0.95f, 0.82f, 0.25f);
                case EnemyArchetype.Brute:
                    return new Color(0.55f, 0.34f, 0.20f);
                case EnemyArchetype.Boss:
                    return new Color(0.95f, 0.30f, 0.35f);
                default:
                    return new Color(0.50f, 0.85f, 0.55f);
            }
        }

        private static void FailLoad(string reason)
        {
            loadFailure = reason;
            loadState = StreamingAssetLoadState.Failed;
            loadedEnemies = null;
            Debug.LogError("[EnemyDatabaseCsv] Failed to load '" + RelativePath + "': " + reason);
        }
    }
}
