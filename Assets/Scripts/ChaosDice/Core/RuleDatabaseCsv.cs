using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace ChaosDice
{
    internal struct RuleDefinitionCsvRow
    {
        public int RuleId;
        public string RuleName;
        public RuleTier Tier;
        public RuleDomain Domain;
        public SynergyTag SynergyTag;
        public RuleTrigger Trigger;
        public RuleCondition Condition;
        public float ConditionParam;
        public RuleEffect Effect;
        public float EffectValue;
        public float EffectParam;
        public RuleValueKind ValueKind;
        public int MaxStacks;
        public string BehaviorKey;
        public string Description;
        public bool HasBoardMarker;
        public RuleVisualMarker VisualMarker;

        public RuleDefinition ToRuleDefinition()
        {
            return new RuleDefinition
            {
                RuleId = RuleId,
                RuleName = RuleName,
                Tier = Tier,
                Domain = Domain,
                SynergyTag = SynergyTag,
                Trigger = Trigger,
                Condition = Condition,
                ConditionParam = ConditionParam,
                Effect = Effect,
                EffectValue = EffectValue,
                EffectParam = EffectParam,
                ValueKind = ValueKind,
                MaxStacks = MaxStacks,
                BehaviorKey = BehaviorKey,
                Description = Description,
                HasBoardMarker = HasBoardMarker,
                VisualMarker = VisualMarker
            };
        }
    }

    internal static class RuleDatabaseCsv
    {
        private const string RelativePath = "Balance/rule_database.csv";

        public static string ProjectPath => "Assets/StreamingAssets/" + RelativePath;

        public static RuleDefinition[] LoadOrDefault(RuleDefinition[] defaultRules)
        {
            var path = Path.Combine(Application.streamingAssetsPath, RelativePath);
            if (!File.Exists(path))
            {
                return defaultRules;
            }

            try
            {
                var text = File.ReadAllText(path, Encoding.UTF8);
                var rows = ParseCsv(text);
                if (rows.Count <= 1)
                {
                    Debug.LogWarning("[RuleDatabaseCsv] CSV has no rule rows. Using built-in default rules.");
                    return defaultRules;
                }

                var header = BuildHeader(rows[0]);
                var loaded = new List<RuleDefinition>();
                var defaultsById = BuildDefaultsById(defaultRules);

                for (var i = 1; i < rows.Count; i++)
                {
                    if (rows[i].Count == 0 || rows[i][0].TrimStart().StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    RuleDefinitionCsvRow row;
                    if (!TryReadRow(rows[i], header, defaultsById, i + 1, out row))
                    {
                        continue;
                    }

                    RemoveExistingRule(loaded, row.RuleId);
                    loaded.Add(row.ToRuleDefinition());
                }

                if (loaded.Count == 0)
                {
                    Debug.LogWarning("[RuleDatabaseCsv] No valid CSV rules were loaded. Using built-in default rules.");
                    return defaultRules;
                }

                return loaded.ToArray();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[RuleDatabaseCsv] Failed to load rule CSV. Using built-in default rules.\n" + exception.Message);
                return defaultRules;
            }
        }

        private static Dictionary<int, RuleDefinition> BuildDefaultsById(RuleDefinition[] defaultRules)
        {
            var defaultsById = new Dictionary<int, RuleDefinition>();
            if (defaultRules == null)
            {
                return defaultsById;
            }

            for (var i = 0; i < defaultRules.Length; i++)
            {
                var rule = defaultRules[i];
                if (rule != null)
                {
                    defaultsById[rule.RuleId] = rule;
                }
            }

            return defaultsById;
        }

        private static void RemoveExistingRule(List<RuleDefinition> rules, int ruleId)
        {
            for (var i = rules.Count - 1; i >= 0; i--)
            {
                if (rules[i] != null && rules[i].RuleId == ruleId)
                {
                    rules.RemoveAt(i);
                }
            }
        }

        private static bool TryReadRow(
            List<string> cells,
            Dictionary<string, int> header,
            Dictionary<int, RuleDefinition> defaultsById,
            int line,
            out RuleDefinitionCsvRow row)
        {
            row = default(RuleDefinitionCsvRow);
            var ruleIdText = GetCell(cells, header, "RuleId");
            int ruleId;
            if (!int.TryParse(ruleIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out ruleId))
            {
                Debug.LogWarning("[RuleDatabaseCsv] Line " + line + " has invalid RuleId. Skipped.");
                return false;
            }

            RuleDefinition fallback;
            defaultsById.TryGetValue(ruleId, out fallback);

            row.RuleId = ruleId;
            row.RuleName = TextValue(cells, header, "RuleName", fallback != null ? fallback.RuleName : "Rule " + ruleId);
            row.Tier = EnumValue(cells, header, "Tier", fallback != null ? fallback.Tier : RuleTier.Silver, line);
            row.Domain = EnumValue(cells, header, "Domain", fallback != null ? fallback.Domain : RuleDomain.Tower, line);
            row.SynergyTag = EnumValue(cells, header, "SynergyTag", fallback != null ? fallback.SynergyTag : SynergyTag.Alley, line);
            row.Trigger = EnumValue(cells, header, "Trigger", fallback != null ? fallback.Trigger : RuleTrigger.Always, line);
            row.Condition = EnumValue(cells, header, "Condition", fallback != null ? fallback.Condition : RuleCondition.None, line);
            row.ConditionParam = FloatValue(cells, header, "ConditionParam", fallback != null ? fallback.ConditionParam : 0f, line);
            row.Effect = EnumValue(cells, header, "Effect", fallback != null ? fallback.Effect : RuleEffect.Scripted, line);
            row.EffectValue = FloatValue(cells, header, "EffectValue", fallback != null ? fallback.EffectValue : 0f, line);
            row.EffectParam = FloatValue(cells, header, "EffectParam", fallback != null ? fallback.EffectParam : 0f, line);
            row.ValueKind = EnumValue(cells, header, "ValueKind", fallback != null ? fallback.ValueKind : RuleValueKind.Flat, line);
            row.MaxStacks = IntValue(cells, header, "MaxStacks", fallback != null ? fallback.MaxStacks : 0, line);
            row.BehaviorKey = TextValue(cells, header, "BehaviorKey", fallback != null ? fallback.BehaviorKey : string.Empty);
            row.Description = TextValue(cells, header, "Description", fallback != null ? fallback.Description : string.Empty);
            var inferredMarker = RuleDraftSystem.InferVisualMarker(row.RuleId, row.Effect, row.Condition, row.BehaviorKey);
            row.VisualMarker = EnumValue(cells, header, "VisualMarker", fallback != null ? fallback.VisualMarker : inferredMarker, line);
            row.HasBoardMarker = BoolValue(cells, header, "HasBoardMarker", fallback != null ? fallback.HasBoardMarker : RuleDraftSystem.IsBoardMarkerVisual(row.VisualMarker), line);
            return true;
        }

        private static string TextValue(List<string> cells, Dictionary<string, int> header, string column, string fallback)
        {
            if (!header.ContainsKey(column))
            {
                return fallback;
            }

            var value = GetCell(cells, header, column);
            return NormalizeLineBreaks(value);
        }

        private static int IntValue(List<string> cells, Dictionary<string, int> header, string column, int fallback, int line)
        {
            if (!header.ContainsKey(column))
            {
                return fallback;
            }

            var text = GetCell(cells, header, column);
            if (string.IsNullOrWhiteSpace(text))
            {
                return fallback;
            }

            int value;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }

            Debug.LogWarning("[RuleDatabaseCsv] Line " + line + " has invalid " + column + ". Using default value.");
            return fallback;
        }

        private static float FloatValue(List<string> cells, Dictionary<string, int> header, string column, float fallback, int line)
        {
            if (!header.ContainsKey(column))
            {
                return fallback;
            }

            var text = GetCell(cells, header, column);
            if (string.IsNullOrWhiteSpace(text))
            {
                return fallback;
            }

            float value;
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }

            Debug.LogWarning("[RuleDatabaseCsv] Line " + line + " has invalid " + column + ". Using default value.");
            return fallback;
        }

        private static T EnumValue<T>(List<string> cells, Dictionary<string, int> header, string column, T fallback, int line) where T : struct
        {
            if (!header.ContainsKey(column))
            {
                return fallback;
            }

            var text = GetCell(cells, header, column);
            if (string.IsNullOrWhiteSpace(text))
            {
                return fallback;
            }

            T value;
            if (Enum.TryParse(text.Trim(), true, out value))
            {
                return value;
            }

            Debug.LogWarning("[RuleDatabaseCsv] Line " + line + " has invalid " + column + ". Using default value.");
            return fallback;
        }

        private static bool BoolValue(List<string> cells, Dictionary<string, int> header, string column, bool fallback, int line)
        {
            if (!header.ContainsKey(column))
            {
                return fallback;
            }

            var text = GetCell(cells, header, column);
            if (string.IsNullOrWhiteSpace(text))
            {
                return fallback;
            }

            bool value;
            if (bool.TryParse(text, out value))
            {
                return value;
            }

            int numeric;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out numeric))
            {
                return numeric != 0;
            }

            Debug.LogWarning("[RuleDatabaseCsv] Line " + line + " has invalid " + column + ". Using default value.");
            return fallback;
        }

        private static string GetCell(List<string> cells, Dictionary<string, int> header, string column)
        {
            int index;
            if (!header.TryGetValue(column, out index) || index < 0 || index >= cells.Count)
            {
                return string.Empty;
            }

            return cells[index].Trim();
        }

        private static string NormalizeLineBreaks(string value)
        {
            return (value ?? string.Empty).Replace("\\n", "\n").Replace("\\r", "\r");
        }

        private static Dictionary<string, int> BuildHeader(List<string> headerCells)
        {
            var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headerCells.Count; i++)
            {
                var key = headerCells[i].Trim();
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
                    AddRow(rows, row);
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
                AddRow(rows, row);
            }

            return rows;
        }

        private static void AddRow(List<List<string>> rows, List<string> row)
        {
            for (var i = 0; i < row.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(row[i]))
                {
                    rows.Add(row);
                    return;
                }
            }
        }
    }
}
