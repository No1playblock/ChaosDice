using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ChaosDice
{
    internal struct CommanderProfileCsvRow
    {
        public int CommanderId;
        public string Id;
        public string DisplayName;
        public CommanderArchetype Archetype;
        public string GamblingStyleLabel;
        public string PassiveSummary;
        public string UltimateSummary;
        public string PassiveAbilityId;
        public string UltimateAbilityId;
        public string PassiveName;
        public string PassiveDescription;
        public string UltimateName;
        public string UltimateDescription;
        public string UltimateChargeDescription;
        public CommanderBranchDisplay[] PassiveBranches;
        public CommanderBranchDisplay[] UltimateBranches;
        public string FullBodySpritePath;
        public string PortraitSpritePath;

        public CommanderProfile ToCommanderProfile()
        {
            return new CommanderProfile
            {
                CommanderId = CommanderId,
                Id = Id,
                DisplayName = DisplayName,
                Archetype = Archetype,
                GamblingStyleLabel = GamblingStyleLabel,
                PassiveSummary = PassiveSummary,
                UltimateSummary = UltimateSummary,
                PassiveAbilityId = PassiveAbilityId,
                UltimateAbilityId = UltimateAbilityId,
                PassiveName = PassiveName,
                PassiveDescription = PassiveDescription,
                UltimateName = UltimateName,
                UltimateDescription = UltimateDescription,
                UltimateChargeDescription = UltimateChargeDescription,
                PassiveBranches = PassiveBranches,
                UltimateBranches = UltimateBranches,
                FullBodySpritePath = FullBodySpritePath,
                PortraitSpritePath = PortraitSpritePath
            };
        }
    }

    internal static class CommanderDatabaseCsv
    {
        private const string RelativePath = "Balance/commander_database.csv";
        private const string FullBodyPrefix = "Assets/Art/Commanders/FullBody/";
        private const string PortraitPrefix = "Assets/Art/Commanders/Portrait/";
        private static StreamingAssetLoadState loadState;
        private static CommanderProfile[] loadedCommanders;
        private static string loadFailure;

        public static string ProjectPath => "Assets/StreamingAssets/" + RelativePath;
        public static bool IsLoaded => loadState == StreamingAssetLoadState.Loaded;
        public static string LoadFailure => loadFailure;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadState()
        {
            loadState = StreamingAssetLoadState.NotStarted;
            loadedCommanders = null;
            loadFailure = null;
        }

#if UNITY_EDITOR
        internal static void ResetForTests()
        {
            ResetLoadState();
        }
#endif

        public static IEnumerator PreloadAsync(CommanderProfile[] defaultCommanders)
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

            var parsed = ParseOrDefault(readResult.Text, defaultCommanders);
            if (parsed == null || parsed.Length == 0 || ReferenceEquals(parsed, defaultCommanders))
            {
                FailLoad("parsing failed; no valid CSV commander database was produced");
                yield break;
            }

            loadedCommanders = parsed;
            loadState = StreamingAssetLoadState.Loaded;
        }

        public static CommanderProfile[] LoadOrDefault(CommanderProfile[] defaultCommanders)
        {
            if (loadState != StreamingAssetLoadState.Loaded || loadedCommanders == null)
            {
                var reason = loadState == StreamingAssetLoadState.Failed
                    ? loadFailure
                    : "database queried before asynchronous preload completed (state=" + loadState + ")";
                var message = "[CommanderDatabaseCsv] Cannot query '" + RelativePath + "': " + reason;
                Debug.LogError(message);
                throw new InvalidOperationException(message);
            }

            return loadedCommanders;
        }

        private static CommanderProfile[] ParseOrDefault(string text, CommanderProfile[] defaultCommanders)
        {
            try
            {
                var rows = ParseCsv(text);
                if (rows.Count <= 1)
                {
                    Debug.LogError("[CommanderDatabaseCsv] '" + RelativePath + "' has no commander rows.");
                    return defaultCommanders;
                }

                var header = BuildHeader(rows[0]);
                var defaultsById = BuildDefaultsById(defaultCommanders);
                var loaded = new List<CommanderProfile>();

                for (var i = 1; i < rows.Count; i++)
                {
                    if (rows[i].Count == 0 || rows[i][0].TrimStart().StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    CommanderProfileCsvRow row;
                    if (!TryReadRow(rows[i], header, defaultsById, i + 1, out row))
                    {
                        continue;
                    }

                    RemoveExistingCommander(loaded, row.CommanderId);
                    loaded.Add(row.ToCommanderProfile());
                }

                if (loaded.Count == 0)
                {
                    Debug.LogError("[CommanderDatabaseCsv] '" + RelativePath + "' produced no valid commander rows.");
                    return defaultCommanders;
                }

                loaded.Sort((a, b) => a.CommanderId.CompareTo(b.CommanderId));
                return loaded.ToArray();
            }
            catch (Exception exception)
            {
                Debug.LogError("[CommanderDatabaseCsv] Failed to parse '" + RelativePath + "': " + exception.Message);
                return defaultCommanders;
            }
        }

        private static void FailLoad(string reason)
        {
            loadFailure = reason;
            loadState = StreamingAssetLoadState.Failed;
            loadedCommanders = null;
            Debug.LogError("[CommanderDatabaseCsv] Failed to load '" + RelativePath + "': " + reason);
        }

        private static Dictionary<int, CommanderProfile> BuildDefaultsById(CommanderProfile[] defaultCommanders)
        {
            var defaultsById = new Dictionary<int, CommanderProfile>();
            if (defaultCommanders == null)
            {
                return defaultsById;
            }

            for (var i = 0; i < defaultCommanders.Length; i++)
            {
                var commander = defaultCommanders[i];
                if (commander != null)
                {
                    defaultsById[commander.CommanderId] = commander;
                }
            }

            return defaultsById;
        }

        private static void RemoveExistingCommander(List<CommanderProfile> commanders, int commanderId)
        {
            for (var i = commanders.Count - 1; i >= 0; i--)
            {
                if (commanders[i] != null && commanders[i].CommanderId == commanderId)
                {
                    commanders.RemoveAt(i);
                }
            }
        }

        private static bool TryReadRow(
            List<string> cells,
            Dictionary<string, int> header,
            Dictionary<int, CommanderProfile> defaultsById,
            int line,
            out CommanderProfileCsvRow row)
        {
            row = default(CommanderProfileCsvRow);
            var commanderIdText = GetCell(cells, header, "CommanderId");
            int commanderId;
            if (!int.TryParse(commanderIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out commanderId) || commanderId < 0)
            {
                Debug.LogError("[CommanderDatabaseCsv] '" + RelativePath + "' line " + line + " has invalid CommanderId. Skipped.");
                return false;
            }

            CommanderProfile fallback;
            defaultsById.TryGetValue(commanderId, out fallback);

            row.CommanderId = commanderId;
            row.Id = TextValue(cells, header, "Id", fallback != null ? fallback.Id : "commander_" + commanderId);
            row.DisplayName = TextValue(cells, header, "DisplayName", fallback != null ? fallback.DisplayName : "Commander " + commanderId);
            row.Archetype = EnumValue(cells, header, "Archetype", fallback != null ? fallback.Archetype : CommanderArchetype.BetSize, line);
            row.GamblingStyleLabel = TextValue(cells, header, "GamblingStyleLabel", fallback != null ? fallback.GamblingStyleLabel : string.Empty);
            row.PassiveSummary = TextValue(cells, header, "PassiveSummary", fallback != null ? fallback.PassiveSummary : string.Empty);
            row.UltimateSummary = TextValue(cells, header, "UltimateSummary", fallback != null ? fallback.UltimateSummary : string.Empty);
            row.PassiveAbilityId = TextValue(cells, header, "PassiveAbilityId", fallback != null ? fallback.PassiveAbilityId : string.Empty);
            row.UltimateAbilityId = TextValue(cells, header, "UltimateAbilityId", fallback != null ? fallback.UltimateAbilityId : string.Empty);
            row.PassiveName = TextValue(cells, header, "PassiveName", fallback != null ? fallback.PassiveName : string.Empty);
            row.PassiveDescription = TextValue(cells, header, "PassiveDescription", fallback != null ? fallback.PassiveDescription : row.PassiveSummary);
            row.UltimateName = TextValue(cells, header, "UltimateName", fallback != null ? fallback.UltimateName : string.Empty);
            row.UltimateDescription = TextValue(cells, header, "UltimateDescription", fallback != null ? fallback.UltimateDescription : row.UltimateSummary);
            row.UltimateChargeDescription = TextValue(cells, header, "UltimateChargeDescription", fallback != null ? fallback.UltimateChargeDescription : string.Empty);
            row.PassiveBranches = ReadBranches(cells, header, "PassiveBranch", fallback != null ? fallback.PassiveBranches : null, line);
            row.UltimateBranches = ReadBranches(cells, header, "UltimateBranch", fallback != null ? fallback.UltimateBranches : null, line);
            if (string.IsNullOrWhiteSpace(row.PassiveName)
                || string.IsNullOrWhiteSpace(row.PassiveDescription)
                || string.IsNullOrWhiteSpace(row.UltimateName)
                || string.IsNullOrWhiteSpace(row.UltimateDescription)
                || string.IsNullOrWhiteSpace(row.UltimateChargeDescription)
                || !HasCompleteBranches(row.PassiveBranches)
                || !HasCompleteBranches(row.UltimateBranches))
            {
                Debug.LogError("[CommanderDatabaseCsv] '" + RelativePath + "' line " + line + " has incomplete ability or branch display data. Skipped.");
                return false;
            }

            row.FullBodySpritePath = AssetPath(TextValue(cells, header, "FullBodySpritePath", fallback != null ? fallback.FullBodySpritePath : string.Empty), FullBodyPrefix);
            row.PortraitSpritePath = AssetPath(TextValue(cells, header, "PortraitSpritePath", fallback != null ? fallback.PortraitSpritePath : string.Empty), PortraitPrefix);
            return true;
        }

        private static bool HasCompleteBranches(CommanderBranchDisplay[] branches)
        {
            if (branches == null || branches.Length != 3)
            {
                return false;
            }

            for (var i = 0; i < branches.Length; i++)
            {
                var branch = branches[i];
                if (branch == null
                    || string.IsNullOrWhiteSpace(branch.Name)
                    || string.IsNullOrWhiteSpace(branch.Description)
                    || string.IsNullOrWhiteSpace(branch.Icon)
                    || branch.Values == null
                    || branch.Values.Length != 3)
                {
                    return false;
                }

                for (var valueIndex = 0; valueIndex < branch.Values.Length; valueIndex++)
                {
                    if (string.IsNullOrWhiteSpace(branch.Values[valueIndex]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static CommanderBranchDisplay[] ReadBranches(
            List<string> cells,
            Dictionary<string, int> header,
            string columnPrefix,
            CommanderBranchDisplay[] fallback,
            int line)
        {
            var branches = new CommanderBranchDisplay[3];
            for (var i = 0; i < branches.Length; i++)
            {
                var fallbackBranch = fallback != null && i < fallback.Length ? fallback[i] : null;
                branches[i] = ReadBranch(cells, header, columnPrefix + (char)('A' + i), fallbackBranch, line);
            }

            return branches;
        }

        private static CommanderBranchDisplay ReadBranch(
            List<string> cells,
            Dictionary<string, int> header,
            string column,
            CommanderBranchDisplay fallback,
            int line)
        {
            if (!header.ContainsKey(column))
            {
                return fallback;
            }

            var serialized = GetCell(cells, header, column);
            if (string.IsNullOrWhiteSpace(serialized))
            {
                return fallback;
            }

            // Branch columns use: Name|Description|Icon|Rank1|Rank2|Rank3.
            var parts = serialized.Split(new[] { '|' }, StringSplitOptions.None);
            if (parts.Length < 6)
            {
                Debug.LogError("[CommanderDatabaseCsv] '" + RelativePath + "' line " + line + " has invalid " + column + ". Expected Name|Description|Icon|Rank1|Rank2|Rank3.");
                return fallback;
            }

            return new CommanderBranchDisplay(
                NormalizeLineBreaks(parts[0].Trim()),
                NormalizeLineBreaks(parts[1].Trim()),
                parts[2].Trim(),
                new[] { parts[3].Trim(), parts[4].Trim(), parts[5].Trim() });
        }

        private static string TextValue(List<string> cells, Dictionary<string, int> header, string column, string fallback)
        {
            if (!header.ContainsKey(column))
            {
                return fallback;
            }

            var value = GetCell(cells, header, column);
            return string.IsNullOrEmpty(value) ? fallback : NormalizeLineBreaks(value);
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

            Debug.LogError("[CommanderDatabaseCsv] '" + RelativePath + "' line " + line + " has invalid " + column + ". Using default value.");
            return fallback;
        }

        private static string AssetPath(string value, string prefix)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            value = value.Trim().Replace("\\", "/");
            return value.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ? value : prefix + value;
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
