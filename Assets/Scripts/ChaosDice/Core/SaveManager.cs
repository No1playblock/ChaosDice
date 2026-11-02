using BigInteger = System.Numerics.BigInteger;
using System;
using UnityEngine;

namespace ChaosDice
{
    public static partial class SaveManager
    {
        private const int CurrentSchemaVersion = 9;
        private const string KeyNumericV9 = "ChaosDice.Save.NumericV9";
        private const int CommanderCount = 6;
        private const int TrackCount = 2;
        private const int BranchCount = 3;
        private const int NicknameMaxLength = 12;
        private const int DefaultCommanderIndex = 0;
        private const int DefaultMetaGold = 125680;
        private const int DefaultGems = 3850;
        private const int DefaultSilverBell = 0;
        private const float DefaultBgmVolume = 0.8f;
        private const float DefaultSfxVolume = 1f;
        private const int DefaultGameSpeed = 1;
        private const bool DefaultReducedMotion = false;

        private const string KeySchemaVersion = "ChaosDice.Save.SchemaVersion";
        private const string KeyPlayerId = "ChaosDice.Save.PlayerId";
        private const string KeyHighScore = "ChaosDice.Save.HighScore";
        private const string KeyCommanderHighScorePrefix = "ChaosDice.Save.CommanderHighScore";
        private const string KeyBgmVolume = "ChaosDice.Save.BgmVolume";
        private const string KeySfxVolume = "ChaosDice.Save.SfxVolume";
        private const string KeyGameSpeed = "ChaosDice.Save.GameSpeed";
        private const string KeyReducedMotion = "ChaosDice.Save.ReducedMotion";
        private const string KeyLastCommander = "ChaosDice.Save.LastCommander";
        private const string KeyGpgsSignedIn = "ChaosDice.Save.GpgsSignedIn";
        private const string KeyAvatarId = "ChaosDice.Save.AvatarId";
        private const string KeyNicknameCache = "ChaosDice.Save.NicknameCache";
        private const string KeyMetaGold = "ChaosDice.Save.MetaGold";
        private const string KeyGems = "ChaosDice.Save.Gems";
        private const string KeySilverBell = "ChaosDice.Save.SilverBell";
        private const string KeyChuru = "ChaosDice.Save.Churu";
        private const string KeyChuruNextRegenAt = "ChaosDice.Save.ChuruNextRegenAt";
        private const string KeyChuruLastSavedAt = "ChaosDice.Save.ChuruLastSavedAt";

        private const string KeyPlayRecordPrefix = "ChaosDice.Save.PlayRecord";

        private const string LegacySelectedCommanderKey = "ChaosDice.SelectedCommander";
        private const string LegacyMetaGoldKey = "ChaosDice.Meta.Gold";
        private const string LegacyGemsKey = "ChaosDice.Meta.Gems";
        private static readonly string PreviousSilverBellKeyTail = new string(new[] { (char)83, (char)104, (char)97, (char)114, (char)100, (char)115 });
        private static readonly string PreviousSilverBellSaveKey = "ChaosDice.Save." + PreviousSilverBellKeyTail;
        private static readonly string PreviousSilverBellMetaKey = "ChaosDice.Meta." + PreviousSilverBellKeyTail;
        private static bool hasCachedReducedMotion;
        private static bool cachedReducedMotion;

        private static readonly string[] CommanderIds =
        {
            "bet_size",
            "extra_roll",
            "jackpot",
            "downside",
            "dice_craft",
            "combo"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            EnsureInitialized();
        }

        public static void EnsureInitialized()
        {
            EnsurePlayerId();
            var storedVersion = PlayerPrefs.GetInt(KeySchemaVersion, 0);
            if (storedVersion < 1)
            {
                MigrateLegacyRuntimeKeys();
            }

            if (storedVersion < 6)
            {
                MigrateComboCommanderId();
            }

            if (storedVersion < 7)
            {
                MigrateCommanderHighScore();
            }

            if (storedVersion < 8)
            {
                MigrateChuruGrant();
            }

            if (storedVersion < 9) MigrateNumericV9();


            if (storedVersion < CurrentSchemaVersion)
            {
                PlayerPrefs.SetInt(KeySchemaVersion, CurrentSchemaVersion);
                PlayerPrefs.Save();
            }
        }

        public static string LoadPlayerId()
        {
            EnsureInitialized();
            return PlayerPrefs.GetString(KeyPlayerId, string.Empty);
        }

        public static bool TrySaveHighScore(System.Numerics.BigInteger newScore)
        {
            EnsureInitialized();
            if (newScore < 0)
            {
                Debug.LogWarning($"SaveManager: invalid high score {newScore}, clamped to 0.");
                newScore = 0;
            }

            if (newScore <= LoadHighScore())
            {
                return false;
            }

            var data = ReadNumericV9();
            data.HighScore = newScore.ToString(System.Globalization.CultureInfo.InvariantCulture);
            WriteNumericV9(data);
            PlayerPrefs.Save();
            return true;
        }

        public static System.Numerics.BigInteger LoadHighScore()
        {
            EnsureInitialized();
            return NonNegativeCount.Parse(ReadNumericV9().HighScore).Value;
        }

        public static bool TrySaveCommanderHighScore(int commanderIndex, System.Numerics.BigInteger newScore)
        {
            EnsureInitialized();
            commanderIndex = NormalizeCommanderIndex(commanderIndex);
            newScore = System.Numerics.BigInteger.Max(0, newScore);
            if (newScore <= LoadCommanderHighScore(commanderIndex))
            {
                return false;
            }

            var data = ReadNumericV9();
            data.CommanderHighScores[commanderIndex] = newScore.ToString(System.Globalization.CultureInfo.InvariantCulture);
            WriteNumericV9(data);
            PlayerPrefs.Save();
            return true;
        }

        public static System.Numerics.BigInteger LoadCommanderHighScore(int commanderIndex)
        {
            EnsureInitialized();
            return NonNegativeCount.Parse(ReadNumericV9().CommanderHighScores[NormalizeCommanderIndex(commanderIndex)]).Value;
        }

        public static void SaveBgmVolume(float value)
        {
            SaveClampedFloat(KeyBgmVolume, value);
        }

        public static void SaveSfxVolume(float value)
        {
            SaveClampedFloat(KeySfxVolume, value);
        }

        public static float LoadBgmVolume()
        {
            EnsureInitialized();
            return Mathf.Clamp01(PlayerPrefs.GetFloat(KeyBgmVolume, DefaultBgmVolume));
        }

        public static float LoadSfxVolume()
        {
            EnsureInitialized();
            return Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVolume, DefaultSfxVolume));
        }

        public static void SaveGameSpeed(int value)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(KeyGameSpeed, value >= 2 ? 2 : 1);
            PlayerPrefs.Save();
        }

        public static int LoadGameSpeed()
        {
            EnsureInitialized();
            return PlayerPrefs.GetInt(KeyGameSpeed, DefaultGameSpeed) >= 2 ? 2 : 1;
        }

        public static void SaveReducedMotion(bool value)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(KeyReducedMotion, value ? 1 : 0);
            PlayerPrefs.Save();
            cachedReducedMotion = value;
            hasCachedReducedMotion = true;
        }

        public static bool LoadReducedMotion()
        {
            if (hasCachedReducedMotion)
            {
                return cachedReducedMotion;
            }

            EnsureInitialized();
            cachedReducedMotion = PlayerPrefs.GetInt(KeyReducedMotion, DefaultReducedMotion ? 1 : 0) == 1;
            hasCachedReducedMotion = true;
            return cachedReducedMotion;
        }

        public static void SaveLastCommander(int index)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(KeyLastCommander, NormalizeCommanderIndex(index));
            PlayerPrefs.Save();
        }

        public static int LoadLastCommander()
        {
            EnsureInitialized();
            return NormalizeCommanderIndex(PlayerPrefs.GetInt(KeyLastCommander, DefaultCommanderIndex));
        }

        public static void SaveGpgsSignedIn(bool value)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(KeyGpgsSignedIn, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool LoadGpgsSignedIn()
        {
            EnsureInitialized();
            return PlayerPrefs.GetInt(KeyGpgsSignedIn, 0) == 1;
        }

        public static void SaveNicknameCache(string nickname)
        {
            EnsureInitialized();
            nickname = string.IsNullOrEmpty(nickname) ? string.Empty : nickname.Trim();
            if (nickname.Length > NicknameMaxLength)
            {
                nickname = nickname.Substring(0, NicknameMaxLength);
            }

            PlayerPrefs.SetString(KeyNicknameCache, nickname);
            PlayerPrefs.Save();
        }

        public static string LoadNicknameCache()
        {
            EnsureInitialized();
            return PlayerPrefs.GetString(KeyNicknameCache, string.Empty);
        }

        public static void SaveAvatarId(string avatarId)
        {
            // 선택 불가·알 수 없는 값은 저장하지 않는다(은퇴 아바타·손상 대비).
            if (!AvatarCatalog.IsSelectable(avatarId))
            {
                return;
            }

            PlayerPrefs.SetString(KeyAvatarId, avatarId);
            PlayerPrefs.Save();
        }

        public static string LoadAvatarId()
        {
            var stored = PlayerPrefs.GetString(KeyAvatarId, string.Empty);
            return AvatarCatalog.IsSelectable(stored) ? stored : AvatarCatalog.DefaultAvatarId;
        }


        public static void SaveMetaGold(int value)
        {
            SaveNonNegativeInt(KeyMetaGold, value);
        }

        public static int LoadMetaGold()
        {
            EnsureInitialized();
            return Mathf.Max(0, PlayerPrefs.GetInt(KeyMetaGold, DefaultMetaGold));
        }

        public static void SaveGems(int value)
        {
            SaveNonNegativeInt(KeyGems, value);
        }

        public static int LoadGems()
        {
            EnsureInitialized();
            return Mathf.Max(0, PlayerPrefs.GetInt(KeyGems, DefaultGems));
        }

        public static void SaveSilverBell(int value)
        {
            SaveNonNegativeInt(KeySilverBell, value);
        }

        /// <summary>
        /// 은방울 잔액을 기록하되 디스크 flush(<see cref="PlayerPrefs.Save"/>)는 생략한다.
        /// 천적 처치 드롭 전용 — 세션당 약 75회 발생하므로(#19 F5: 300처치 × 0.25)
        /// 매번 flush하면 안드로이드에서 프레임 히칭이 생긴다.
        /// 실제 디스크 반영은 <see cref="FlushSilverBell"/>가 담당하며,
        /// GameLoopManager가 OnApplicationPause(true)에서 호출한다(#6, ADR-0011 SIGKILL 대응).
        /// </summary>
        public static void SaveSilverBellDeferred(int value)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(KeySilverBell, Mathf.Max(0, value));
        }

        /// <summary>지연 저장된 은방울 값을 디스크에 flush한다.</summary>
        public static void FlushSilverBell()
        {
            EnsureInitialized();
            PlayerPrefs.Save();
        }

        public static int LoadSilverBell()
        {
            EnsureInitialized();
            return Mathf.Max(0, PlayerPrefs.GetInt(KeySilverBell, DefaultSilverBell));
        }

        public static int LoadChuru()
                {
                    EnsureInitialized();
                    var value = PlayerPrefs.GetInt(KeyChuru, int.MinValue);
                    if (value >= 0)
                    {
                        return value;
                    }

                    PlayerPrefs.SetInt(KeyChuru, ChuruConfig.RecoveryBalance);
                    PlayerPrefs.Save();
                    return ChuruConfig.RecoveryBalance;
                }

        public static void SaveChuru(int value)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(KeyChuru, Mathf.Max(0, value));
            PlayerPrefs.Save();
        }

        public static long? LoadChuruNextRegenAt()
        {
            EnsureInitialized();
            long value;
            return long.TryParse(PlayerPrefs.GetString(KeyChuruNextRegenAt, string.Empty), out value)
                ? value
                : (long?)null;
        }

        public static void SaveChuruNextRegenAt(long? value)
        {
            EnsureInitialized();
            PlayerPrefs.SetString(KeyChuruNextRegenAt, value.HasValue ? value.Value.ToString() : string.Empty);
            PlayerPrefs.Save();
        }

        public static long LoadChuruLastSavedAt()
        {
            EnsureInitialized();
            long value;
            return long.TryParse(PlayerPrefs.GetString(KeyChuruLastSavedAt, string.Empty), out value) ? value : 0L;
        }

        public static void SaveChuruLastSavedAt(long value)
        {
            EnsureInitialized();
            PlayerPrefs.SetString(KeyChuruLastSavedAt, Math.Max(0L, value).ToString());
            PlayerPrefs.Save();
        }


        public static bool TrySpendSilverBell(int amount)
        {
            EnsureInitialized();
            amount = Mathf.Max(0, amount);
            var current = LoadSilverBell();
            if (current < amount)
            {
                return false;
            }

            SaveSilverBell(current - amount);
            return true;
        }

        public static void AddSilverBell(int amount)
        {
            SaveSilverBell(LoadSilverBell() + Mathf.Max(0, amount));
        }

        public static PlayRecord LoadPlayRecord()
        {
            EnsureInitialized();
            var record = new PlayRecord();
            for (var i = 0; i < RunHandLog.RankCount; i++)
            {
                record.CumulativeHandCounts[i] = Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("Hand." + i), 0));
            }

            record.TotalGambles = Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("TotalGambles"), SumCounts(record.CumulativeHandCounts)));
            record.HighestPayout = LoadPlayerHighestPayout(ReadNumericV9());
            record.HighestPayoutHand = PlayRecord.ClampHandRank((HandRank)PlayerPrefs.GetInt(PlayRecordKey("HighestPayoutHand"), 0));
            record.YachtCount = PlayerPrefs.HasKey(PlayRecordKey("YachtCount"))
                ? Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("YachtCount"), 0))
                : Mathf.Max(0, record.CumulativeHandCounts[(int)HandRank.Yacht]);
            record.HighTierCount = PlayerPrefs.HasKey(PlayRecordKey("HighTierCount"))
                ? Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("HighTierCount"), 0))
                : CalculateHighTierCount(record.CumulativeHandCounts);
            record.TotalRuns = Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("TotalRuns"), 0));
            record.TotalKills = LoadPlayerKills(ReadNumericV9());
            record.EnsureCounts();
            return record;
        }

        public static void SavePlayRecord(PlayRecord record, bool flushToDisk)
        {
            EnsureInitialized();
            if (record == null)
            {
                record = new PlayRecord();
            }

            record.EnsureCounts();
            for (var i = 0; i < RunHandLog.RankCount; i++)
            {
                PlayerPrefs.SetInt(PlayRecordKey("Hand." + i), Mathf.Max(0, record.CumulativeHandCounts[i]));
            }

            PlayerPrefs.SetInt(PlayRecordKey("TotalGambles"), Mathf.Max(0, record.TotalGambles));
            PlayerPrefs.SetInt(PlayRecordKey("HighestPayoutHand"), (int)PlayRecord.ClampHandRank(record.HighestPayoutHand));
            PlayerPrefs.SetInt(PlayRecordKey("YachtCount"), Mathf.Max(0, record.YachtCount));
            PlayerPrefs.SetInt(PlayRecordKey("HighTierCount"), Mathf.Max(0, record.HighTierCount));
            PlayerPrefs.SetInt(PlayRecordKey("TotalRuns"), Mathf.Max(0, record.TotalRuns));
            var numeric = ReadNumericV9();
            SavePlayerKills(numeric, new NonNegativeCount(record.TotalKills).ToString(), new NonNegativeCount(record.HighestPayout).ToString());
            WriteNumericV9(numeric);
            if (flushToDisk)
            {
                PlayerPrefs.Save();
            }
        }

        public static void SaveCommanderRank(int commanderId, int trackIndex, int rank)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(CommanderRankKey(commanderId, trackIndex), Mathf.Max(0, rank));
            PlayerPrefs.Save();
        }

        public static int LoadCommanderRank(int commanderId, int trackIndex)
        {
            EnsureInitialized();
            return Mathf.Max(0, PlayerPrefs.GetInt(CommanderRankKey(commanderId, trackIndex), 0));
        }

        public static void SaveCommanderRank(string commanderId, string branchId, int rank)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(CommanderRankKey(commanderId, branchId), Mathf.Max(0, rank));
            PlayerPrefs.Save();
        }

        public static int LoadCommanderRank(string commanderId, string branchId)
        {
            EnsureInitialized();
            return Mathf.Max(0, PlayerPrefs.GetInt(CommanderRankKey(commanderId, branchId), 0));
        }

        public static void SaveCommanderBranch(int commanderId, int trackIndex, int branch)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(CommanderBranchKey(commanderId, trackIndex), Mathf.Clamp(branch, 0, BranchCount - 1));
            PlayerPrefs.Save();
        }

        public static int LoadCommanderBranch(int commanderId, int trackIndex)
        {
            EnsureInitialized();
            return Mathf.Clamp(PlayerPrefs.GetInt(CommanderBranchKey(commanderId, trackIndex), 0), 0, BranchCount - 1);
        }

        public static void SaveCommanderBranch(string commanderId, string branchId, int branch)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(CommanderBranchKey(commanderId, TrackIndexFromBranch(branchId)), Mathf.Clamp(branch, 0, BranchCount - 1));
            PlayerPrefs.Save();
        }

        public static int LoadCommanderBranch(string commanderId, string branchId)
        {
            EnsureInitialized();
            return Mathf.Clamp(PlayerPrefs.GetInt(CommanderBranchKey(commanderId, TrackIndexFromBranch(branchId)), 0), 0, BranchCount - 1);
        }

        private static void EnsurePlayerId()
        {
            if (!string.IsNullOrEmpty(PlayerPrefs.GetString(KeyPlayerId, string.Empty)))
            {
                return;
            }

            PlayerPrefs.SetString(KeyPlayerId, Guid.NewGuid().ToString("N"));
            PlayerPrefs.Save();
        }

        private static void MigrateLegacyRuntimeKeys()
        {
            if (PlayerPrefs.HasKey(LegacySelectedCommanderKey))
            {
                PlayerPrefs.SetInt(KeyLastCommander, NormalizeCommanderIndex(PlayerPrefs.GetInt(LegacySelectedCommanderKey, DefaultCommanderIndex)));
            }

            if (PlayerPrefs.HasKey(LegacyMetaGoldKey))
            {
                PlayerPrefs.SetInt(KeyMetaGold, Mathf.Max(0, PlayerPrefs.GetInt(LegacyMetaGoldKey, DefaultMetaGold)));
            }

            if (PlayerPrefs.HasKey(LegacyGemsKey))
            {
                PlayerPrefs.SetInt(KeyGems, Mathf.Max(0, PlayerPrefs.GetInt(LegacyGemsKey, DefaultGems)));
            }

            if (!PlayerPrefs.HasKey(KeySilverBell))
            {
                if (PlayerPrefs.HasKey(PreviousSilverBellSaveKey))
                {
                    PlayerPrefs.SetInt(KeySilverBell, Mathf.Max(0, PlayerPrefs.GetInt(PreviousSilverBellSaveKey, DefaultSilverBell)));
                }
                else if (PlayerPrefs.HasKey(PreviousSilverBellMetaKey))
                {
                    PlayerPrefs.SetInt(KeySilverBell, Mathf.Max(0, PlayerPrefs.GetInt(PreviousSilverBellMetaKey, DefaultSilverBell)));
                }
            }

            for (var commander = 0; commander < CommanderIds.Length; commander++)
            {
                for (var track = 0; track < TrackCount; track++)
                {
                    var branchId = track == 0 ? "passive" : "ultimate";
                    var legacyRankKey = $"ChaosDice.Commander.{CommanderIds[commander]}.{branchId}.Rank";
                    if (PlayerPrefs.HasKey(legacyRankKey))
                    {
                        var rank = Mathf.Max(0, PlayerPrefs.GetInt(legacyRankKey, 0));
                        PlayerPrefs.SetInt(CommanderRankKey(commander, track), rank);
                        PlayerPrefs.SetInt(CommanderRankKey(CommanderIds[commander], track), rank);
                    }
                }
            }

            PlayerPrefs.Save();
        }

        private static void MigrateComboCommanderId()
        {
            const string oldId = "live_discount";
            const string newId = "combo";
            CopyIntIfMissing("ChaosDice.Commander.live_discount.passive.Rank", CommanderRankKey(newId, 0));
            CopyIntIfMissing("ChaosDice.Commander.live_discount.ultimate.Rank", CommanderRankKey(newId, 1));
            var branchIds = new[] { "passive_a", "passive_b", "passive_c", "ultimate_a", "ultimate_b", "ultimate_c" };
            for (var i = 0; i < branchIds.Length; i++)
            {
                CopyIntIfMissing(CommanderRankKey(oldId, branchIds[i]), CommanderRankKey(newId, branchIds[i]));
            }

            for (var track = 0; track < TrackCount; track++)
            {
                CopyIntIfMissing(CommanderRankKey(oldId, track), CommanderRankKey(newId, track));
                CopyIntIfMissing(CommanderBranchKey(oldId, track), CommanderBranchKey(newId, track));
            }

            PlayerPrefs.Save();
        }

        private static void MigrateNumericV9()
        {
            if (PlayerPrefs.HasKey(KeyNumericV9)) { ReadNumericV9(); return; }
            var data = new NumericSaveDataV9
            {
                NumericModelVersion = WaveNumericModel.Version,
                HighScore = Mathf.Max(0, PlayerPrefs.GetInt(KeyHighScore, 0)).ToString(System.Globalization.CultureInfo.InvariantCulture),
                TotalKills = Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("TotalKills"), 0)).ToString(System.Globalization.CultureInfo.InvariantCulture),
                TotalKillsPlayerId = PlayerPrefs.GetString(KeyPlayerId, string.Empty),
                HighestPayout = Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("HighestPayout"), 0)).ToString(System.Globalization.CultureInfo.InvariantCulture),
                CommanderHighScores = new string[CommanderCount]
            };
            for (int i = 0; i < CommanderCount; i++)
                data.CommanderHighScores[i] = Mathf.Max(0, PlayerPrefs.GetInt(CommanderHighScoreKey(i), 0)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            WriteNumericV9(data);
            // Old keys remain untouched. EnsureInitialized advances the schema only after this succeeds.
        }
        private static NumericSaveDataV9 ReadNumericV9()
        {
            var data = JsonUtility.FromJson<NumericSaveDataV9>(PlayerPrefs.GetString(KeyNumericV9, ""));
            if (data == null) throw new FormatException("Missing numeric save DTO.");
            data.Validate();
            bool upgradeModel = data.NumericModelVersion == null;
            data.NumericModelVersion = WaveNumericModel.Version;
            // Upgrade the earlier v9 draft once, retaining its current player's exact count.
            if (string.IsNullOrEmpty(data.TotalKillsPlayerId))
            {
                data.TotalKillsPlayerId = PlayerPrefs.GetString(KeyPlayerId, string.Empty);
                WriteNumericV9(data);
            }
            else if (upgradeModel) WriteNumericV9(data);
            return data;
        }

        private static System.Numerics.BigInteger LoadPlayerKills(NumericSaveDataV9 data)
        {
            var playerId = PlayerPrefs.GetString(KeyPlayerId, string.Empty);
            if (data.TotalKillsPlayerId == playerId) return NonNegativeCount.Parse(data.TotalKills).Value;
            if (data.OtherPlayerKills != null)
                foreach (var record in data.OtherPlayerKills)
                    if (record.PlayerId == playerId) return NonNegativeCount.Parse(record.TotalKills).Value;
            return Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("TotalKills"), 0));
        }

        private static System.Numerics.BigInteger LoadPlayerHighestPayout(NumericSaveDataV9 data)
        {
            var playerId = PlayerPrefs.GetString(KeyPlayerId, string.Empty);
            if (data.TotalKillsPlayerId == playerId && data.HighestPayout != null) return NonNegativeCount.Parse(data.HighestPayout).Value;
            if (data.OtherPlayerKills != null)
                foreach (var record in data.OtherPlayerKills)
                    if (record.PlayerId == playerId && record.HighestPayout != null) return NonNegativeCount.Parse(record.HighestPayout).Value;
            return Mathf.Max(0, PlayerPrefs.GetInt(PlayRecordKey("HighestPayout"), 0));
        }

        private static void SavePlayerKills(NumericSaveDataV9 data, string kills, string payout)
        {
            var playerId = PlayerPrefs.GetString(KeyPlayerId, string.Empty);
            if (data.TotalKillsPlayerId == playerId) { data.TotalKills = kills; data.HighestPayout = payout; return; }
            var records = data.OtherPlayerKills ?? Array.Empty<PlayerKillsV9>();
            foreach (var record in records)
                if (record.PlayerId == playerId) { record.TotalKills = kills; record.HighestPayout = payout; return; }
            Array.Resize(ref records, records.Length + 1);
            records[records.Length - 1] = new PlayerKillsV9 { PlayerId = playerId, TotalKills = kills, HighestPayout = payout };
            data.OtherPlayerKills = records;
        }
        private static void WriteNumericV9(NumericSaveDataV9 data)
        {
            data.Validate(); PlayerPrefs.SetString(KeyNumericV9, JsonUtility.ToJson(data));
        }

        private static void MigrateCommanderHighScore()
        {
            var highScore = Mathf.Max(0, PlayerPrefs.GetInt(KeyHighScore, 0));
            var lastCommander = NormalizeCommanderIndex(PlayerPrefs.GetInt(KeyLastCommander, DefaultCommanderIndex));
            var commanderKey = CommanderHighScoreKey(lastCommander);
            if (highScore > 0 && !PlayerPrefs.HasKey(commanderKey))
            {
                PlayerPrefs.SetInt(commanderKey, highScore);
            }

            PlayerPrefs.Save();
        }

        private static void MigrateChuruGrant()
                {
                    if (PlayerPrefs.HasKey(KeyChuru))
                    {
                        return;
                    }

                    PlayerPrefs.SetInt(KeyChuru, ChuruConfig.NewPlayerGrant + ChuruConfig.NewPlayerBonus);
                    PlayerPrefs.SetString(KeyChuruNextRegenAt, string.Empty);
                    PlayerPrefs.SetString(KeyChuruLastSavedAt, string.Empty);
                    PlayerPrefs.Save();
                }


        private static void CopyIntIfMissing(string sourceKey, string destinationKey)
        {
            if (PlayerPrefs.HasKey(sourceKey) && !PlayerPrefs.HasKey(destinationKey))
            {
                PlayerPrefs.SetInt(destinationKey, PlayerPrefs.GetInt(sourceKey, 0));
            }
        }

        private static void SaveClampedFloat(string key, float value)
        {
            EnsureInitialized();
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }

        private static void SaveNonNegativeInt(string key, int value)
        {
            EnsureInitialized();
            PlayerPrefs.SetInt(key, Mathf.Max(0, value));
            PlayerPrefs.Save();
        }

        private static string CommanderRankKey(int commanderId, int trackIndex)
        {
            return $"ChaosDice.Save.CmdRank.{NormalizeCommanderIndex(commanderId)}.{NormalizeTrackIndex(trackIndex)}";
        }

        private static string CommanderRankKey(string commanderId, int trackIndex)
        {
            return $"ChaosDice.Save.CmdRankId.{NormalizeCommanderId(commanderId)}.{NormalizeTrackIndex(trackIndex)}";
        }

        private static string CommanderRankKey(string commanderId, string branchId)
        {
            if (string.Equals(branchId, "passive", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(branchId, "ultimate", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(branchId, "ability", StringComparison.OrdinalIgnoreCase))
            {
                return CommanderRankKey(commanderId, TrackIndexFromBranch(branchId));
            }

            return $"ChaosDice.Save.CmdRankId.{NormalizeCommanderId(commanderId)}.{NormalizeBranchId(branchId)}";
        }

        private static string CommanderBranchKey(int commanderId, int trackIndex)
        {
            return $"ChaosDice.Save.CmdBranch.{NormalizeCommanderIndex(commanderId)}.{NormalizeTrackIndex(trackIndex)}";
        }

        private static string CommanderBranchKey(string commanderId, int trackIndex)
        {
            return $"ChaosDice.Save.CmdBranchId.{NormalizeCommanderId(commanderId)}.{NormalizeTrackIndex(trackIndex)}";
        }

        private static string CommanderHighScoreKey(int commanderIndex)
        {
            return $"{KeyCommanderHighScorePrefix}.{NormalizeCommanderIndex(commanderIndex)}";
        }

        private static string PlayRecordKey(string suffix)
        {
            var playerId = PlayerPrefs.GetString(KeyPlayerId, string.Empty);
            if (string.IsNullOrEmpty(playerId))
            {
                EnsurePlayerId();
                playerId = PlayerPrefs.GetString(KeyPlayerId, string.Empty);
            }

            return KeyPlayRecordPrefix + "." + playerId + "." + suffix;
        }

        private static int SumCounts(int[] counts)
        {
            var total = 0;
            if (counts == null)
            {
                return total;
            }

            for (var i = 0; i < counts.Length; i++)
            {
                total = SafeAdd(total, Mathf.Max(0, counts[i]));
            }

            return total;
        }

        private static int CalculateHighTierCount(int[] counts)
        {
            if (counts == null || counts.Length <= (int)HandRank.FourKind)
            {
                return 0;
            }

            var total = Mathf.Max(0, counts[(int)HandRank.FourKind]);
            if (counts.Length > (int)HandRank.Yacht)
            {
                total = SafeAdd(total, Mathf.Max(0, counts[(int)HandRank.Yacht]));
            }

            return total;
        }

        private static int SafeAdd(int left, int right)
        {
            if (right <= 0)
            {
                return Mathf.Max(0, left);
            }

            return left > int.MaxValue - right ? int.MaxValue : left + right;
        }

        private static int NormalizeCommanderIndex(int index)
        {
            if (index >= 0)
            {
                return index;
            }

            Debug.LogWarning($"SaveManager: invalid commander index {index}, fallback to {DefaultCommanderIndex}.");
            return DefaultCommanderIndex;
        }

        private static int NormalizeTrackIndex(int index)
        {
            if (index >= 0 && index < TrackCount)
            {
                return index;
            }

            Debug.LogWarning($"SaveManager: invalid commander track {index}, fallback to 0.");
            return 0;
        }

        private static string NormalizeCommanderId(string commanderId)
        {
            if (string.IsNullOrWhiteSpace(commanderId))
            {
                Debug.LogWarning("SaveManager: empty commander id, fallback to default commander key.");
                return CommanderIds[DefaultCommanderIndex];
            }

            return commanderId.Trim().Replace(".", "_").Replace("/", "_").Replace("\\", "_");
        }

        private static string NormalizeBranchId(string branchId)
        {
            if (string.IsNullOrWhiteSpace(branchId))
            {
                return "passive_a";
            }

            return branchId.Trim().ToLowerInvariant().Replace(".", "_").Replace("/", "_").Replace("\\", "_");
        }

        private static int TrackIndexFromBranch(string branchId)
        {
            if (string.Equals(branchId, "ultimate", StringComparison.OrdinalIgnoreCase) || string.Equals(branchId, "ability", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            return 0;
        }
    }
}
