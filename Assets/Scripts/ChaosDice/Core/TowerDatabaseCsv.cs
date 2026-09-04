using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ChaosDice
{
    internal static class TowerDatabaseCsv
    {
        private const string RelativePath = "Balance/tower_database.csv";
        private static StreamingAssetLoadState loadState;
        private static TowerDefinition[] loadedTowers;
        private static string loadFailure;

        public static string ProjectPath => "Assets/StreamingAssets/" + RelativePath;
        public static bool IsLoaded => loadState == StreamingAssetLoadState.Loaded;
        public static string LoadFailure => loadFailure;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadState()
        {
            loadState = StreamingAssetLoadState.NotStarted;
            loadedTowers = null;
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
                FailLoad("parsing failed; no valid CSV tower database was produced");
                yield break;
            }

            loadedTowers = parsed;
            loadState = StreamingAssetLoadState.Loaded;
        }

        public static TowerDefinition[] LoadRequired()
        {
            if (loadState != StreamingAssetLoadState.Loaded || loadedTowers == null)
            {
                var reason = loadState == StreamingAssetLoadState.Failed
                    ? loadFailure
                    : "database queried before asynchronous preload completed (state=" + loadState + ")";
                var message = "[TowerDatabaseCsv] Cannot query '" + RelativePath + "': " + reason;
                Debug.LogError(message);
                throw new InvalidOperationException(message);
            }

            return loadedTowers;
        }

        private static TowerDefinition[] ParseRequired(string text)
        {
            try
            {
                var rows = ParseCsv(text);
                if (rows.Count <= 1)
                {
                    Debug.LogError("[TowerDatabaseCsv] '" + RelativePath + "' has no tower rows.");
                    return Array.Empty<TowerDefinition>();
                }

                var header = BuildHeader(rows[0]);
                var loaded = new List<TowerDefinition>();
                float? sharedRange = null;
                for (var i = 1; i < rows.Count; i++)
                {
                    var cells = rows[i];
                    if (cells.Count == 0 || cells[0].TrimStart().StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    TowerDefinition definition;
                    if (!TryReadRow(cells, header, i + 1, out definition))
                    {
                        continue;
                    }

                    if (sharedRange.HasValue && !Mathf.Approximately(sharedRange.Value, definition.Range))
                    {
                        Debug.LogError("[TowerDatabaseCsv] Line " + (i + 1) + " violates global TOWER_RANGE. All factions must use the same TowerRange.");
                        return Array.Empty<TowerDefinition>();
                    }

                    sharedRange = definition.Range;
                    RemoveFaction(loaded, definition.Faction);
                    loaded.Add(definition);
                }

                var factionCount = Enum.GetValues(typeof(TowerFaction)).Length;
                if (loaded.Count != factionCount)
                {
                    Debug.LogError("[TowerDatabaseCsv] Expected " + factionCount + " unique factions but loaded " + loaded.Count + ".");
                    return Array.Empty<TowerDefinition>();
                }

                loaded.Sort((a, b) => a.Faction.CompareTo(b.Faction));
                return loaded.ToArray();
            }
            catch (Exception exception)
            {
                Debug.LogError("[TowerDatabaseCsv] Failed to parse '" + RelativePath + "': " + exception.Message);
                return Array.Empty<TowerDefinition>();
            }
        }

        private static void FailLoad(string reason)
        {
            loadFailure = reason;
            loadState = StreamingAssetLoadState.Failed;
            loadedTowers = null;
            Debug.LogError("[TowerDatabaseCsv] Failed to load '" + RelativePath + "': " + reason);
        }

        private static bool TryReadRow(
            List<string> cells,
            Dictionary<string, int> header,
            int line,
            out TowerDefinition definition)
        {
            definition = null;
            TowerFaction faction;
            TowerAttackType attackType;
            Color color;
            float baseDamage;
            float attackInterval;
            float towerRange;
            float splashRadius;
            float pierceFalloff;
            float critChance;
            float critMult;
            float beamPathMult;
            float dotTickDamage;
            float dotDuration;
            float redeployInterval;
            float dotTickInterval;
            int basePierceCount;
            TowerUniqueAxis uniqueAxis;

            if (!TryEnum(cells, header, "UniqueAxis", out uniqueAxis))
            {
                uniqueAxis = TowerUniqueAxis.Duration;
            }

            if (!TryEnum(cells, header, "Faction", out faction)
                || !TryEnum(cells, header, "AttackType", out attackType)
                || !TryColor(cells, header, "ColorHex", out color)
                || !TryFloat(cells, header, "BaseDamage", out baseDamage)
                || !TryFloat(cells, header, "AttackInterval", out attackInterval)
                || !TryFloat(cells, header, "TowerRange", out towerRange)
                || !TryFloat(cells, header, "SplashRadius", out splashRadius)
                || !TryInt(cells, header, "BasePierceCount", out basePierceCount)
                || !TryFloat(cells, header, "PierceFalloff", out pierceFalloff)
                || !TryFloat(cells, header, "CritChance", out critChance)
                || !TryFloat(cells, header, "CritMult", out critMult)
                || !TryFloat(cells, header, "BeamPathMult", out beamPathMult)
                || !TryFloat(cells, header, "DotTickDamage", out dotTickDamage)
                || !TryFloat(cells, header, "DotDuration", out dotDuration)
                || !TryFloat(cells, header, "RedeployInterval", out redeployInterval)
                || !TryFloat(cells, header, "DotTickInterval", out dotTickInterval))
            {
                Debug.LogError("[TowerDatabaseCsv] Line " + line + " contains an invalid or missing value.");
                return false;
            }

            if (baseDamage < 0f || attackInterval < 0f || towerRange <= 0f || splashRadius < 0f
                || basePierceCount < 1
                || pierceFalloff <= 0f || pierceFalloff > 1f
                || critChance < 0f || critMult < 0f || beamPathMult <= 0f
                || dotTickDamage < 0f || dotDuration < 0f || redeployInterval < 0f || dotTickInterval < 0f)
            {
                Debug.LogError("[TowerDatabaseCsv] Line " + line + " contains an out-of-range combat value.");
                return false;
            }

            if (attackType == TowerAttackType.AreaDoT)
            {
                if (splashRadius <= 0f || dotTickDamage <= 0f || dotDuration <= 0f
                    || redeployInterval <= 0f || dotTickInterval <= 0f)
                {
                    Debug.LogError("[TowerDatabaseCsv] Line " + line + " contains an invalid AreaDoT contract.");
                    return false;
                }
            }
            else if (baseDamage <= 0f || attackInterval <= 0f)
            {
                Debug.LogError("[TowerDatabaseCsv] Line " + line + " requires positive BaseDamage and AttackInterval.");
                return false;
            }

            definition = new TowerDefinition
            {
                Faction = faction,
                DisplayName = GetCell(cells, header, "DisplayName"),
                Color = color,
                Damage = baseDamage,
                Range = towerRange,
                FireInterval = attackInterval,
                SplashRadius = splashRadius,
                AttackType = attackType,
                BasePierceCount = basePierceCount,
                PierceFalloff = pierceFalloff,
                CritChance = critChance,
                CritMult = critMult,
                BeamPathMult = beamPathMult,
                UniqueAxis = uniqueAxis,
                UniqueAxisName = GetCell(cells, header, "UniqueAxisName"),
                UniqueAxisNote = GetCell(cells, header, "UniqueAxisNote"),
                UniqueAxisUnit = GetCell(cells, header, "UniqueAxisUnit"),
                DotTickDamage = dotTickDamage,
                DotDuration = dotDuration,
                RedeployInterval = redeployInterval,
                DotTickInterval = dotTickInterval,
                PrefabId = ReadOptionalString(cells, header, "PrefabId", faction + "Tower"),
                FireFlashVfxId = ReadOptionalString(cells, header, "FireFlashVfxId", "muzzle"),
                ProjectileVfxId = ReadOptionalString(cells, header, "ProjectileVfxId", DefaultProjectileVfxId(faction)),
                ImpactVfxId = ReadOptionalString(cells, header, "ImpactVfxId", DefaultImpactVfxId(faction))
            };
            return true;
        }

        private static string ReadOptionalString(
            List<string> cells,
            Dictionary<string, int> header,
            string column,
            string fallback)
        {
            var value = GetCell(cells, header, column);
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static string DefaultProjectileVfxId(TowerFaction faction)
        {
            if (faction == TowerFaction.Alley)
            {
                return "pebble";
            }

            return faction == TowerFaction.Sniper ? "bullet" : string.Empty;
        }

        private static string DefaultImpactVfxId(TowerFaction faction)
        {
            if (faction == TowerFaction.Sniper)
            {
                return "bullet";
            }

            return faction == TowerFaction.Witch ? "splash" : string.Empty;
        }

        private static void RemoveFaction(List<TowerDefinition> towers, TowerFaction faction)
        {
            for (var i = towers.Count - 1; i >= 0; i--)
            {
                if (towers[i].Faction == faction)
                {
                    towers.RemoveAt(i);
                }
            }
        }

        private static bool TryEnum<T>(List<string> cells, Dictionary<string, int> header, string column, out T value) where T : struct
        {
            return Enum.TryParse(GetCell(cells, header, column), true, out value);
        }

        private static bool TryFloat(List<string> cells, Dictionary<string, int> header, string column, out float value)
        {
            return float.TryParse(GetCell(cells, header, column), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryInt(List<string> cells, Dictionary<string, int> header, string column, out int value)
        {
            return int.TryParse(GetCell(cells, header, column), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryColor(List<string> cells, Dictionary<string, int> header, string column, out Color color)
        {
            var value = GetCell(cells, header, column);
            if (!value.StartsWith("#", StringComparison.Ordinal))
            {
                value = "#" + value;
            }

            return ColorUtility.TryParseHtmlString(value, out color);
        }

        private static string GetCell(List<string> cells, Dictionary<string, int> header, string column)
        {
            int index;
            return header.TryGetValue(column, out index) && index >= 0 && index < cells.Count
                ? cells[index].Trim()
                : string.Empty;
        }

        private static Dictionary<string, int> BuildHeader(List<string> cells)
        {
            var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < cells.Count; i++)
            {
                var key = cells[i].Trim();
                if (!string.IsNullOrEmpty(key))
                {
                    header[key] = i;
                }
            }

            return header;
        }

        private static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            var quoted = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        cell.Append(c);
                    }

                    continue;
                }

                if (c == '"')
                {
                    quoted = true;
                }
                else if (c == ',')
                {
                    row.Add(cell.ToString());
                    cell.Length = 0;
                }
                else if (c == '\n')
                {
                    row.Add(cell.ToString());
                    if (HasContent(row))
                    {
                        rows.Add(row);
                    }

                    row = new List<string>();
                    cell.Length = 0;
                }
                else if (c != '\r')
                {
                    cell.Append(c);
                }
            }

            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                if (HasContent(row))
                {
                    rows.Add(row);
                }
            }

            return rows;
        }

        private static bool HasContent(List<string> row)
        {
            for (var i = 0; i < row.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(row[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
