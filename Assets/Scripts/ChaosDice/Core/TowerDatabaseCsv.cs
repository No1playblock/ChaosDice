using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace ChaosDice
{
    internal static class TowerDatabaseCsv
    {
        private const string RelativePath = "Balance/tower_database.csv";

        public static string ProjectPath => "Assets/StreamingAssets/" + RelativePath;

        public static TowerDefinition[] LoadRequired()
        {
            var path = Path.Combine(Application.streamingAssetsPath, RelativePath);
            if (!File.Exists(path))
            {
                Debug.LogError("[TowerDatabaseCsv] Required tower balance CSV is missing: " + path);
                return Array.Empty<TowerDefinition>();
            }

            try
            {
                var rows = ParseCsv(File.ReadAllText(path, Encoding.UTF8));
                if (rows.Count <= 1)
                {
                    Debug.LogError("[TowerDatabaseCsv] CSV has no tower rows.");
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
                Debug.LogError("[TowerDatabaseCsv] Failed to load required tower CSV.\n" + exception.Message);
                return Array.Empty<TowerDefinition>();
            }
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
            float mergeGrowth;
            float pierceFalloff;
            int basePierceCount;
            int pierceCountPerLevel;

            if (!TryEnum(cells, header, "Faction", out faction)
                || !TryEnum(cells, header, "AttackType", out attackType)
                || !TryColor(cells, header, "ColorHex", out color)
                || !TryFloat(cells, header, "BaseDamage", out baseDamage)
                || !TryFloat(cells, header, "AttackInterval", out attackInterval)
                || !TryFloat(cells, header, "TowerRange", out towerRange)
                || !TryFloat(cells, header, "SplashRadius", out splashRadius)
                || !TryFloat(cells, header, "MergeGrowth", out mergeGrowth)
                || !TryInt(cells, header, "BasePierceCount", out basePierceCount)
                || !TryInt(cells, header, "PierceCountPerLevel", out pierceCountPerLevel)
                || !TryFloat(cells, header, "PierceFalloff", out pierceFalloff))
            {
                Debug.LogError("[TowerDatabaseCsv] Line " + line + " contains an invalid or missing value.");
                return false;
            }

            if (baseDamage < 0f || attackInterval <= 0f || towerRange <= 0f || splashRadius < 0f
                || mergeGrowth < 1f || basePierceCount < 1 || pierceCountPerLevel < 0
                || pierceFalloff <= 0f || pierceFalloff > 1f)
            {
                Debug.LogError("[TowerDatabaseCsv] Line " + line + " contains an out-of-range combat value.");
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
                MergeGrowth = mergeGrowth,
                BasePierceCount = basePierceCount,
                PierceCountPerLevel = pierceCountPerLevel,
                PierceFalloff = pierceFalloff
            };
            return true;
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
