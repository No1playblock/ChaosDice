using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChaosDice.Tests
{
    public sealed class ChuruSystemTests
    {
        private const string SchemaKey = "ChaosDice.Save.SchemaVersion";
        private const string ChuruKey = "ChaosDice.Save.Churu";
        private const string NextRegenKey = "ChaosDice.Save.ChuruNextRegenAt";
        private const string LastSavedKey = "ChaosDice.Save.ChuruLastSavedAt";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        private long now;

        [SetUp]
        public void SetUp()
        {
            DeleteChuruKeys();
            PlayerPrefs.SetInt(SchemaKey, 8);
            PlayerPrefs.Save();
            now = 1800000000L;
            ChuruWallet.UtcNowProvider = () => now;
        }

        [TearDown]
        public void TearDown()
        {
            ChuruWallet.UtcNowProvider = null;
            DeleteChuruKeys();
        }

        [Test]
        public void test_spend_run_cost_deducts_five()
        {
            SetWallet(30, null, now);

            Assert.That(ChuruWallet.TrySpendRunCost(), Is.True);
            Assert.That(ChuruWallet.Balance, Is.EqualTo(25));
        }

        [Test]
        public void test_spend_is_not_refunded()
        {
            SetWallet(30, null, now);

            ChuruWallet.TrySpendRunCost();

            Assert.That(ChuruWallet.Balance, Is.EqualTo(25));
            Assert.That(typeof(ChuruWallet).GetMethod("RefundRunCost"), Is.Null);
        }

        [Test]
        public void test_balance_below_run_cost_blocks_start()
        {
            SetWallet(4, now + ChuruConfig.RegenIntervalSeconds, now);

            Assert.That(ChuruWallet.CanStartRun(), Is.False);
            Assert.That(ChuruWallet.TrySpendRunCost(), Is.False);
            Assert.That(ChuruWallet.Balance, Is.EqualTo(4));
        }

        [Test]
        public void test_regen_grants_one_after_interval()
        {
            SetWallet(20, now + ChuruConfig.RegenIntervalSeconds, now);

            now += ChuruConfig.RegenIntervalSeconds;

            Assert.That(ChuruWallet.Settle(), Is.EqualTo(21));
        }

        [Test]
        public void test_offline_regen_offbyone()
        {
            SetWallet(12, now, now);
            now += 2700;
            Assert.That(ChuruWallet.Settle(), Is.EqualTo(30));

            now += 10000;
            SetWallet(7, now, now);
            now += 2700;
            Assert.That(ChuruWallet.Settle(), Is.EqualTo(30),
                "t_next 도달분 +1이 빠지면 29가 되어야 하므로 이 단언이 회귀를 잡는다.");
        }

        [Test]
        public void test_regen_stops_at_max()
        {
            SetWallet(30, now + ChuruConfig.RegenIntervalSeconds, now);

            now += 3600;

            Assert.That(ChuruWallet.Settle(), Is.EqualTo(30));
            Assert.That(ChuruWallet.NextRegenAt, Is.Null);
        }

        [Test]
        public void test_grant_exceeds_max()
        {
            SetWallet(30, null, now);

            ChuruWallet.Grant(30);

            Assert.That(ChuruWallet.Balance, Is.EqualTo(60));
            Assert.That(ChuruWallet.NextRegenAt, Is.Null);
        }

        [Test]
        public void test_timer_restarts_after_spend_at_max()
        {
            SetWallet(30, null, now);

            ChuruWallet.TrySpendRunCost();

            Assert.That(ChuruWallet.NextRegenAt, Is.EqualTo(now + ChuruConfig.RegenIntervalSeconds));
        }

        [Test]
        public void test_ingame_hud_has_no_churu_label()
        {
            var runtime = OpenRuntime();
            var hud = Find(runtime.transform, "MainHUD");

            Assert.That(FindOptional(hud.transform, "LobbyChuruAmount"), Is.Null);
            Assert.That(FindOptional(hud.transform, "ChuruResourceSlot"), Is.Null);
        }

        [Test]
        public void test_new_player_grant_totals_twenty_five()
        {
            DeleteChuruKeys();

            SaveManager.EnsureInitialized();
            var first = SaveManager.LoadChuru();
            SaveManager.EnsureInitialized();

            Assert.That(first, Is.EqualTo(ChuruConfig.NewPlayerGrant + ChuruConfig.NewPlayerBonus));
            Assert.That(SaveManager.LoadChuru(), Is.EqualTo(25), "마이그레이션 재실행이 중복 지급하면 안 된다.");
        }

        [Test]
        public void test_clock_rollback_grants_nothing()
        {
            SetWallet(20, now + 60, now);
            now -= 86400;

            Assert.That(ChuruWallet.Settle(), Is.EqualTo(20));
            Assert.That(ChuruWallet.Balance, Is.EqualTo(20));
            Assert.That(ChuruWallet.NextRegenAt, Is.EqualTo(now + ChuruConfig.RegenIntervalSeconds));
        }

        [Test]
        public void test_corrupted_save_recovers_to_thirty()
        {
            PlayerPrefs.SetString(ChuruKey, "broken");
            PlayerPrefs.Save();

            Assert.That(SaveManager.LoadChuru(), Is.EqualTo(ChuruConfig.RecoveryBalance));
        }

        [Test]
        public void test_partial_balance_display_and_button()
        {
            var format = typeof(ChaosDiceRuntimeUI).Assembly
                .GetType("ChaosDice.ChuruScreen")
                ?.GetMethod("FormatChuruBalance", PrivateStatic);
            Assert.That(format, Is.Not.Null);

            SetWallet(3, now + ChuruConfig.RegenIntervalSeconds, now);
            Assert.That(format.Invoke(null, new object[] { ChuruWallet.Balance }), Is.EqualTo("3/30"));
            Assert.That(ChuruWallet.CanStartRun(), Is.False);

            SetWallet(8, now + ChuruConfig.RegenIntervalSeconds, now);
            Assert.That(format.Invoke(null, new object[] { ChuruWallet.Balance }), Is.EqualTo("8/30"));
            Assert.That(ChuruWallet.CanStartRun(), Is.True);
        }

        [Test]
        public void test_regen_interval_above_safe_floor()
        {
            Assert.That(
                ChuruConfig.RegenIntervalSeconds,
                Is.GreaterThan(ChuruConfig.AssumedRunLengthSeconds / (double)ChuruConfig.RunCost));
        }

        [Test]
        public void test_retry_path_spends_churu()
        {
            SetWallet(30, null, now);
            var host = new GameObject("ChuruRetryPathTest");
            host.SetActive(false);
            try
            {
                var runtime = host.AddComponent<ChaosDiceRuntimeUI>();
                Invoke(runtime, "RestartFromUi");
                Assert.That(ChuruWallet.Balance, Is.EqualTo(25));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void test_churu_chip_exists_after_retrofit()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "EnsureMainLobbyVisualV2");
            Invoke(runtime, "EnsureCommanderRosterVisualV2");

            var chips = runtime.GetComponentsInChildren<Transform>(true)
                .Where(item => item.name == "ChuruResourceSlot")
                .Select(item => item.GetComponent<RectTransform>())
                .ToArray();
            // 2026-08-31: 츄르 칩은 씬 소유다. 로비(TopNavBar)와 커맨더 강화 화면에 하나씩 있고
            // 이름이 Chew/Churu 로 갈려 있던 것을 ChuruResourceSlot 으로 통일했다.
            // (240,92)/(-120,0) 은 삭제된 ConfigureLobbyChuruChip 이 강제하던 값이다.
            // 두 칩은 부모가 달라 같은 anchoredPosition 을 가질 수 없으므로 위치 단언은 폐기한다.
            Assert.That(chips.Length, Is.EqualTo(2));
            foreach (var chip in chips)
            {
                var where = chip.parent != null ? chip.parent.name : chip.name;
                Assert.That(chip.sizeDelta.x, Is.EqualTo(240f).Within(0.01f), where);
                Assert.That(chip.sizeDelta.y, Is.EqualTo(77.733f).Within(0.01f), where);
                Assert.That(FindOptional(chip.transform, "ChuruIcon"), Is.Not.Null, where);
                Assert.That(FindOptional(chip.transform, "LobbyChuruAmount"), Is.Not.Null, where);
                Assert.That(FindOptional(chip.transform, "LobbyChuruTimer"), Is.Not.Null, where);
            }
        }

        [Test]
        
public void test_churu_chip_does_not_overlap()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "EnsureMainLobbyVisualV2");
            var lobby = Find(runtime.transform, "MainLobby");
            var profileName = Find(lobby.transform, "ProfileName").GetComponent<RectTransform>();
            var profilePortrait = Find(lobby.transform, "ProfilePortraitBorder").GetComponent<RectTransform>();
            var churuIcon = Find(lobby.transform, "ChuruIcon").GetComponent<RectTransform>();
            var churuAmount = Find(lobby.transform, "LobbyChuruAmount").GetComponent<RectTransform>();
            var churuTimer = Find(lobby.transform, "LobbyChuruTimer").GetComponent<RectTransform>();
            var bell = Find(lobby.transform, "SilverBellResourceSlot").GetComponent<RectTransform>();

            Assert.That(WorldRight(profileName), Is.LessThanOrEqualTo(WorldLeft(churuAmount)));
            Assert.That(WorldRight(profilePortrait), Is.LessThanOrEqualTo(WorldLeft(churuIcon)));
            var churuVisibleRight = Mathf.Max(
                WorldRight(churuIcon),
                Mathf.Max(WorldRight(churuAmount), WorldRight(churuTimer)));
            Assert.That(churuVisibleRight, Is.LessThanOrEqualTo(WorldLeft(bell)));
        }

        private static void SetWallet(int balance, long? nextRegenAt, long lastSavedAt)
        {
            SaveManager.SaveChuru(balance);
            SaveManager.SaveChuruNextRegenAt(nextRegenAt);
            SaveManager.SaveChuruLastSavedAt(lastSavedAt);
        }

        private static void DeleteChuruKeys()
        {
            PlayerPrefs.DeleteKey(ChuruKey);
            PlayerPrefs.DeleteKey(NextRegenKey);
            PlayerPrefs.DeleteKey(LastSavedKey);
            PlayerPrefs.DeleteKey(SchemaKey);
        }

        private static ChaosDiceRuntimeUI OpenRuntime()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ChaosDiceRuntimeUI>(true))
                .Single();
        }

        private static void Invoke(ChaosDiceRuntimeUI runtime, string methodName)
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(runtime, null);
        }

        private static GameObject Find(Transform root, string name)
        {
            var result = FindOptional(root, name);
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static GameObject FindOptional(Transform root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
        }

        private static float WorldLeft(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners.Min(corner => corner.x);
        }

        private static float WorldRight(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners.Max(corner => corner.x);
        }
    }
}
