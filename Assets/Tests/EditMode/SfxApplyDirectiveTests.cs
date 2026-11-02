using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class SfxApplyDirectiveTests
    {
        private const string CatalogPath = "Assets/Audio/Settings/AudioCueCatalog.asset";
        private const int RowCountAtDirectiveTime = 65;

        // §6 트립와이어 — Create Settings Assets 메뉴가 카탈로그를 자르면 여기서 걸린다.
        [Test]
        public void Catalog_IsNeverTruncatedByTheGenerator()
        {
            var serialized = new SerializedObject(LoadCatalog());
            Assert.That(
                serialized.FindProperty("entries").arraySize,
                Is.GreaterThanOrEqualTo(RowCountAtDirectiveTime));
        }

        [Test]
        public void UltimateActivate_EachCommanderHasItsOwnDistinctClip()
        {
            var catalog = LoadCatalog();
            var seen = new AudioClip[6];
            for (var commanderId = 0; commanderId <= 5; commanderId++)
            {
                Assert.That(catalog.TryGet(CueKind.UltimateActivate, commanderId, out var entry), Is.True);
                Assert.That(entry.Variant, Is.EqualTo(commanderId));
                Assert.That(entry.Clip, Is.Not.Null, $"commander {commanderId}");
                Assert.That(seen, Has.No.Member(entry.Clip), $"commander {commanderId} reuses another clip");
                seen[commanderId] = entry.Clip;
            }
        }

        [TestCase(CueKind.TowerFire, 1)]
        [TestCase(CueKind.EnemyKill, 2)]
        [TestCase(CueKind.LeakDamage, -1)]
        [TestCase(CueKind.DiceHold, 0)]
        [TestCase(CueKind.DiceHold, 1)]
        public void AppliedRows_HaveClips(CueKind kind, int variant)
        {
            Assert.That(LoadCatalog().TryGet(kind, variant, out var entry), Is.True);
            Assert.That(entry.Clip, Is.Not.Null);
        }

        // §3 — 누수음이 가청 대역에 들어오고, 피해가 클수록 커지는 순서가 보존되는가.
        [Test]
        public void LeakVolume_IsAudibleAndOrderedByDamage()
        {
            var grunt = AudioSystem.GetLeakVolume(1f / 100f);
            var brute = AudioSystem.GetLeakVolume(2f / 100f);
            var boss = AudioSystem.GetLeakVolume(5f / 100f);

            Assert.That(grunt, Is.GreaterThanOrEqualTo(0.75f));
            Assert.That(brute, Is.GreaterThan(grunt));
            Assert.That(boss, Is.GreaterThan(brute));
            Assert.That(boss, Is.EqualTo(1f).Within(0.0001f));
        }

        // §4 — magnitude 0f 회귀 방지.
        [Test]
        public void HandResolve_UsesNonZeroMagnitude()
        {
            Assert.That(AudioSystem.HandResolveMagnitude, Is.GreaterThan(0f));
        }

        private static AudioCueCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }

        [Test]
        public void OctoberDelivery_AllFortyFilesAreConnectedAndImported()
        {
            var catalog = LoadCatalog();
            var used = new System.Collections.Generic.HashSet<AudioClip>();
            CheckClip(catalog, CueKind.PierceHit, -1, "SFX_Pierce_Hit_v01", used);
            CheckClip(catalog, CueKind.WaveStart, -1, "SFX_Wave_Start_v01", used);
            CheckClip(catalog, CueKind.WaveClear, -1, "SFX_Wave_Clear_v01", used);
            CheckClip(catalog, CueKind.BossSpawn, -1, "SFX_Boss_Spawn_v01", used);
            CheckClip(catalog, CueKind.BaseDestroyed, -1, "SFX_Base_Destroyed_v01", used);
            CheckClip(catalog, CueKind.TowerUpgrade, -1, "SFX_Tower_Upgrade_v01", used);
            CheckClip(catalog, CueKind.BranchPick, -1, "SFX_Tower_Upgrade_v01", used);
            CheckClip(catalog, CueKind.UltimateReady, -1, "SFX_Ult_Ready_v01", used);
            CheckClip(catalog, CueKind.DraftOpen, -1, "SFX_Draft_Appear_v01", used);
            CheckClip(catalog, CueKind.BetTick, -1, "SFX_Bet_Tick_v01", used);
            CheckClip(catalog, CueKind.BetConfirm, -1, "SFX_Bet_Confirm_v01", used);
            CheckClip(catalog, CueKind.GambleLocked, -1, "SFX_Gamble_Locked_v01", used);
            CheckClip(catalog, CueKind.PayoutTick, -1, "SFX_Payout_Countup_v01", used);
            CheckClip(catalog, CueKind.TowerCrit, -1, "SFX_Tower_Crit_v01", used);
            CheckClip(catalog, CueKind.SpikeWarn, -1, "SFX_Spike_Warn_v01", used);
            CheckClip(catalog, CueKind.GoldBurst, -1, "SFX_Gold_Burst_v01", used);
            CheckClip(catalog, CueKind.RuleClaim, -1, "SFX_Rule_Claim_v01", used);
            CheckClip(catalog, CueKind.RuleTrigger, -1, "SFX_Rule_Trigger_v01", used);
            CheckClip(catalog, CueKind.BellGain, -1, "SFX_Bell_Gain_v01", used);
            CheckClip(catalog, CueKind.UiTap, 1, "SFX_UI_Open_v01", used);
            CheckClip(catalog, CueKind.UiTap, 2, "SFX_UI_Close_v01", used);
            CheckClip(catalog, CueKind.UiTap, 3, "SFX_UI_Tab_v01", used);
            CheckClip(catalog, CueKind.UiTap, 4, "SFX_UI_Toggle_v01", used);
            CheckClip(catalog, CueKind.UiReject, 0, "SFX_UI_Reject_v01", used);
            CheckClip(catalog, CueKind.UiReject, 1, "SFX_UI_Reject_v01", used);
            CheckClip(catalog, CueKind.DiceReroll, 0, "SFX_Dice_Reroll_v01", used);
            CheckClip(catalog, CueKind.DiceReroll, 1, "SFX_Dice_LastRoll_v01", used);
            CheckClip(catalog, CueKind.HandResolve, 0, "SFX_Hand_Bust_v01", used);
            CheckClip(catalog, CueKind.HandResolve, 1, "SFX_Hand_Tier1_v01", used);
            CheckClip(catalog, CueKind.HandResolve, 2, "SFX_Hand_Tier1_v01", used);
            CheckClip(catalog, CueKind.HandResolve, 3, "SFX_Hand_Tier2_v01", used);
            CheckClip(catalog, CueKind.HandResolve, 4, "SFX_Hand_Tier3_v01", used);
            CheckClip(catalog, CueKind.HandResolve, 5, "SFX_Hand_FourKind_v01", used);
            CheckClip(catalog, CueKind.HandResolve, 6, "SFX_Hand_Straight_v01", used);
            CheckClip(catalog, CueKind.RuleSelect, 0, "SFX_Rule_Select_Silver_v01", used);
            CheckClip(catalog, CueKind.RuleSelect, 1, "SFX_Rule_Select_Gold_v01", used);
            CheckClip(catalog, CueKind.RuleSelect, 2, "SFX_Rule_Select_Platinum_v01", used);
            CheckClip(catalog, CueKind.RuleTel, 0, "SFX_Rule_Tel_Strike_v01", used);
            CheckClip(catalog, CueKind.RuleTel, 1, "SFX_Rule_Tel_Reward_v01", used);
            CheckClip(catalog, CueKind.RuleTel, 2, "SFX_Rule_Tel_Support_v01", used);
            var settings = AssetDatabase.LoadAssetAtPath<AudioSystemSettings>("Assets/Audio/Settings/AudioSystemSettings.asset");
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.FieldLoop.name, Is.EqualTo("SFX_Field_Loop_v01"));
            Assert.That(settings.DangerEnter.name, Is.EqualTo("SFX_Base_Danger_Enter_v01"));
            Assert.That(settings.DangerLoop.name, Is.EqualTo("SFX_Base_Danger_Loop_v01"));
            used.Add(settings.FieldLoop);
            used.Add(settings.DangerEnter);
            used.Add(settings.DangerLoop);
            Assert.That(used.Count, Is.EqualTo(40));
            foreach (var clip in used)
            {
                Assert.That(clip.channels, Is.EqualTo(1), clip.name);
                Assert.That(clip.frequency, Is.EqualTo(48000), clip.name);
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
                Assert.That(importer.defaultSampleSettings.preloadAudioData, Is.True);
                var isLoop = clip == settings.FieldLoop || clip == settings.DangerLoop;
                Assert.That(importer.defaultSampleSettings.compressionFormat,
                    Is.EqualTo(isLoop ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM));
            }
            Assert.That(catalog.TryGet(CueKind.HandResolve, 7, out _), Is.False);
            Assert.That(settings.YahtzeeFanfare, Is.Not.Null);
        }

        [TestCase(TelKind.Strike, 0)]
        [TestCase(TelKind.Burst, 0)]
        [TestCase(TelKind.Status, 0)]
        [TestCase(TelKind.Gold, 1)]
        [TestCase(TelKind.Payout, 1)]
        [TestCase(TelKind.Spawn, 1)]
        [TestCase(TelKind.Chain, 2)]
        [TestCase(TelKind.Empower, 2)]
        [TestCase(TelKind.Guard, 2)]
        [TestCase(TelKind.None, -1)]
        public void RuleTel_AllKindsResolveToTheirAudibleGroup(TelKind kind, int expected)
        {
            Assert.That(AudioSystem.GetRuleTelVariant(kind), Is.EqualTo(expected));
        }

        [TestCase(UiCommand.DiceHold, 0)]
        [TestCase(UiCommand.UpgradeBranchSelect, 0)]
        [TestCase(UiCommand.HudSpeedToggle, 1)]
        [TestCase(UiCommand.SettingsMotionToggle, 1)]
        public void UiToggle_DedicatedActionsDoNotEmitCommonTap(UiCommand command, int expected)
        {
            var count = 0;
            GameCueHandler handler = (in GameCueSignal signal) =>
            {
                if (signal.Kind == CueKind.UiTap) count++;
            };
            GameCueBus.OnGameCue += handler;
            try
            {
                typeof(ChaosDiceRuntimeUI).GetMethod("EmitUiTap",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(null, new object[] { command });
                Assert.That(count, Is.EqualTo(expected));
            }
            finally { GameCueBus.OnGameCue -= handler; }
        }

        private static void CheckClip(AudioCueCatalog catalog, CueKind kind, int variant,
            string name, System.Collections.Generic.HashSet<AudioClip> used)
        {
            Assert.That(catalog.TryGet(kind, variant, out var entry), Is.True);
            Assert.That(entry.Clip, Is.Not.Null, $"{kind}:{variant}");
            Assert.That(entry.Clip.name, Is.EqualTo(name));
            used.Add(entry.Clip);
        }

        [Test]
        public void TowerDraft_EmitsOnceOnSuccessAndNeverOnRestoreOrRejectedRedraw()
        {
            const string key = "ChaosDice.Run.PendingTowerUpgrade";
            var hadPending = PlayerPrefs.HasKey(key);
            var pending = PlayerPrefs.GetString(key);
            var randomState = Random.state;
            var owner = new GameObject("DraftSfxEventFixture");
            owner.SetActive(false);
            var count = 0;
            GameCueHandler handler = (in GameCueSignal signal) =>
            {
                if (signal.Kind == CueKind.DraftOpen) count++;
            };
            GameCueBus.OnGameCue += handler;
            try
            {
                PlayerPrefs.DeleteKey(key);
                var economy = owner.AddComponent<EconomySystem>();
                economy.ResetRun();
                var board = owner.AddComponent<BoardSystem>();
                board.Configure(new[] { new TowerDefinition { Faction = TowerFaction.Alley } }, null, null, economy);
                board.ResetRun();
                var upgrades = owner.AddComponent<TowerUpgradeSystem>();
                upgrades.Configure(board, economy, null);
                Assert.That(upgrades.BeginDraft(1), Is.True);
                Assert.That(count, Is.EqualTo(1));
                Assert.That(upgrades.BeginDraft(1), Is.False);
                var restored = owner.AddComponent<TowerUpgradeSystem>();
                restored.Configure(board, economy, null);
                Assert.That(restored.Phase, Is.EqualTo(UpgradePhase.DraftPresenting));
                Assert.That(count, Is.EqualTo(1));
            }
            finally
            {
                GameCueBus.OnGameCue -= handler;
                Object.DestroyImmediate(owner);
                Random.state = randomState;
                if (hadPending) PlayerPrefs.SetString(key, pending);
                else PlayerPrefs.DeleteKey(key);
            }
        }

        [Test]
        public void SettingsGenerator_DoesNotRestoreOldMergeSound()
        {
            var clone = Object.Instantiate(LoadCatalog());
            try
            {
                var type = System.Type.GetType("ChaosDice.EditorTools.AudioAssetGenerator, ChaosDice.Editor");
                if (type == null)
                {
                    foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
                    {
                        type = assembly.GetType("ChaosDice.EditorTools.AudioAssetGenerator");
                        if (type != null) break;
                    }
                }
                Assert.That(type, Is.Not.Null);
                type.GetMethod("PopulateCueCatalog", System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { clone });
                foreach (var kind in new[] { CueKind.TowerUpgrade, CueKind.BranchPick })
                {
                    Assert.That(clone.TryGet(kind, 0, out var entry), Is.True);
                    Assert.That(entry.Clip.name, Is.EqualTo("SFX_Tower_Upgrade_v01"));
                }
                Assert.That(clone.TryGet(CueKind.UiTap, 1, out var open), Is.True);
                Assert.That(open.Clip.name, Is.EqualTo("SFX_UI_Open_v01"));
            }
            finally { Object.DestroyImmediate(clone); }
        }
    }
}
