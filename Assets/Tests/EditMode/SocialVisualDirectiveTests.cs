using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class SocialVisualDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void W1_VisibleSocialImagesAreOpaqueExceptScrims()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var roots = SocialRoots(runtime);
            var scrims = new HashSet<GameObject>
            {
                Find(runtime.transform, "SettingsResetConfirmation"),
                Find(runtime.transform, "LeaderboardBackdropDim"),
                Find(runtime.transform, "ProfileOverlay")
            };

            var translucent = roots
                .SelectMany(root => root.GetComponentsInChildren<Image>(true))
                .Where(image => image.enabled && !scrims.Contains(image.gameObject))
                .Where(image => !Mathf.Approximately(image.color.a, 1f))
                .Select(image => PathOf(image.transform))
                .ToArray();

            Assert.That(translucent, Is.Empty, string.Join(", ", translucent));
        }

        [Test]
        public void W2_SocialScreensContainNoCreamTextFallback()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var cream = (Color)GetMethod("CreamText", PrivateStatic).Invoke(null, null);
            var offenders = SocialRoots(runtime)
                .SelectMany(root => root.GetComponentsInChildren<TextMeshProUGUI>(true))
                .Where(text => text.color == cream)
                .Select(text => PathOf(text.transform))
                .ToArray();

            Assert.That(offenders, Is.Empty, string.Join(", ", offenders));
        }

        [Test]
        public void W3_LeaderboardBottomNavSelectionUsesHighlightNotCta()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var leaderboard = Find(runtime.transform, "Leaderboard");
            var selected = Find(leaderboard.transform, "SelectedTab").GetComponent<Image>();

            Assert.That(selected.color, Is.EqualTo(ChaosDiceUiPalette.HighlightSelect));
            Assert.That(selected.color, Is.Not.EqualTo(ChaosDiceUiPalette.BtnPrimaryCta));
        }

        [Test]
        public void W4_LeaderboardBottomNavLabelsUseBodyText()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var nav = Find(Find(runtime.transform, "Leaderboard").transform, "NavBottomBar");
            foreach (var name in new[] { "COMMANDERS", "LOBBY", "RANK" })
            {
                var tab = Find(nav.transform, name);
                var label = Find(tab.transform, "Text").GetComponentInChildren<TextMeshProUGUI>(true);
                Assert.That(label.color, Is.EqualTo(ChaosDiceUiPalette.TextBody), name);
            }
        }

        [Test]
        public void W5_RelationshipChipsAreNotRenderedAndTokensExist()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var leaderboard = Find(runtime.transform, "Leaderboard");
            var chipNames = new HashSet<string> { "ADD FRIEND", "REQUEST SENT", "FRIEND STATUS" };
            var topAdd = FindDirect(leaderboard.transform, "ADD FRIEND");
            var rendered = leaderboard.GetComponentsInChildren<Transform>(true)
                .Where(item => chipNames.Contains(item.name))
                .Where(item => item.gameObject != topAdd)
                .Where(item => item.gameObject.activeSelf)
                .Select(item => PathOf(item))
                .ToArray();

            Assert.That(rendered, Is.Empty, string.Join(", ", rendered));
            Assert.That(ChaosDiceUiPalette.RelPending, Is.Not.EqualTo(Color.magenta));
            Assert.That(ChaosDiceUiPalette.RelFriend, Is.Not.EqualTo(Color.magenta));
            Assert.That(ChaosDiceUiPalette.BgWallSlot, Is.Not.EqualTo(ChaosDiceUiPalette.BtnSecondary));
        }

        [Test]
        public void W6_SettingsOnlyResetButtonUsesDangerRedText()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var settings = Find(runtime.transform, "SettingsOverlay");
            var redTexts = settings.GetComponentsInChildren<TextMeshProUGUI>(true)
                .Where(text => text.color == ChaosDiceUiPalette.Red)
                .ToArray();
            var reset = Find(settings.transform, "SETTINGS_RESET");

            Assert.That(redTexts.Length, Is.EqualTo(1));
            Assert.That(redTexts[0].transform.IsChildOf(reset.transform), Is.True);
        }

        [Test]
        public void W7_ExistingProfileStatIconsUseOneBrownToken()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var profile = Find(runtime.transform, "ProfileOverlay");
            var rows = new[] { "BestWaveRow", "TotalPlayRow", "CumulativeKillsRow" }
                .Select(name => Find(profile.transform, name))
                .ToArray();

            Assert.That(rows.Length, Is.EqualTo(3),
                "현재 코드/씬에는 지시서의 야추 통산 행이 아직 없어 기존 로컬 통계 3행만 검증한다.");
            foreach (var row in rows)
            {
                Assert.That(Find(row.transform, "Icon").GetComponent<Image>().color,
                    Is.EqualTo(ChaosDiceUiPalette.PanelBrownDeep), row.name);
            }
        }

        [Test]
        public void W8_SettingsEmptyTracksUseWallSlot()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var settings = Find(runtime.transform, "SettingsOverlay");
            foreach (var sliderName in new[] { "SettingsBgmSlider", "SettingsSfxSlider" })
            {
                var slider = Find(settings.transform, sliderName);
                Assert.That(Find(slider.transform, "Background").GetComponent<Image>().color,
                    Is.EqualTo(ChaosDiceUiPalette.BgWallSlot), sliderName);
            }

            var source = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SettingsOverlay.cs");
            Assert.That(source, Does.Contain(
                "\"SETTINGS_MOTION_TOGGLE\", 350, y, 170, 76, ChaosDiceUiPalette.BgWallSlot"));
        }

        [Test]
        public void W9_DeadFriendRequestMockupSymbolIsGone()
        {
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.MockupScreens.cs");
            Assert.That(source, Does.Not.Contain("CreateFriendRequestMockup"));
        }

        [Test]
        public void W10_SettingsVersionComesFromApplicationVersion()
        {
            var settings = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SettingsOverlay.cs");
            var visuals = File.ReadAllText("Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SocialVisuals.cs");

            Assert.That(settings, Does.Contain("SettingsVersionLabel()"));
            Assert.That(settings, Does.Not.Contain("\"v1.0.0 (build 42)\""));
            Assert.That(visuals, Does.Contain("Application.version"));
        }

        [Test]
        public void W11_BakedSceneReceivesCoreSocialRetrofit()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var leaderboard = Find(runtime.transform, "Leaderboard");
            var selected = Find(leaderboard.transform, "SelectedTab").GetComponent<Image>();
            var title = Find(leaderboard.transform, "LeaderboardTitle").GetComponentInChildren<TextMeshProUGUI>(true);

            Assert.That(selected.color, Is.EqualTo(ChaosDiceUiPalette.HighlightSelect));
            Assert.That(title.color, Is.EqualTo(ChaosDiceUiPalette.TextBody));
            Assert.That(Find(runtime.transform, "ProfileCard").GetComponent<Image>().color,
                Is.EqualTo(ChaosDiceUiPalette.PanelCream));
        }

        [Test]
        public void W12_FriendScopeAndEntryButtonsAreDisabled()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var leaderboard = Find(runtime.transform, "Leaderboard");
            var targets = new[]
            {
                Find(leaderboard.transform, "FRIENDS"),
                FindDirect(leaderboard.transform, "ADD FRIEND"),
                FindDirect(leaderboard.transform, "REQUESTS")
            };

            foreach (var target in targets)
            {
                Assert.That(target.GetComponent<Button>().interactable, Is.False, target.name);
                Assert.That(target.GetComponent<Image>().color, Is.EqualTo(ChaosDiceUiPalette.BtnDisabled), target.name);
            }
        }

        [Test]
        public void W13_RequestBadgeIsHiddenWithoutFriendData()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var leaderboard = Find(runtime.transform, "Leaderboard");
            var requests = FindDirect(leaderboard.transform, "REQUESTS");

            Assert.That(Find(requests.transform, "Badge").activeSelf, Is.False);
            Assert.That(Find(requests.transform, "BadgeCount").activeSelf, Is.False);
        }

        [Test]
        public void W14_ProfileFriendControlsDisabledWhileStatsRemainVisible()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitSocialVisuals");
            var profile = Find(runtime.transform, "ProfileOverlay");
            var friendCode = Find(profile.transform, "FriendCodePanel");
            var edit = Find(profile.transform, "EDIT NAME");

            Assert.That(friendCode.activeSelf, Is.True, "자리 유지를 위해 블록은 표시한다.");
            Assert.That(friendCode.GetComponentsInChildren<Button>(true).All(button => !button.interactable), Is.True);
            Assert.That(edit.GetComponent<Button>().interactable, Is.False);
            foreach (var rowName in new[] { "BestWaveRow", "TotalPlayRow", "CumulativeKillsRow" })
            {
                Assert.That(Find(profile.transform, rowName).activeSelf, Is.True, rowName);
            }
        }

        [Test]
        public void W15_UserAuthoredLeaderboardHeaderAndNavIconsArePreserved()
        {
            var runtime = OpenRuntime();
            var leaderboard = Find(runtime.transform, "Leaderboard");
            var addFriend = FindDirect(leaderboard.transform, "ADD FRIEND");
            var nav = Find(leaderboard.transform, "NavBottomBar");
            var navIcons = new[] { "COMMANDERS", "LOBBY", "RANK" }
                .Select(name => Find(Find(nav.transform, name).transform, name + "Icon").GetComponent<Image>())
                .ToArray();
            var colorsBefore = navIcons.Select(icon => icon.color).ToArray();
            var myRank = Find(leaderboard.transform, "MyRankRow");
            var portrait = Find(myRank.transform, "PortraitImage").GetComponent<Image>();

            Invoke(runtime, "RetrofitSocialVisuals");

            Assert.That(addFriend.transform.Find("Icon"), Is.Null, "삭제한 친구추가 아이콘을 다시 만들면 안 된다.");
            for (var i = 0; i < navIcons.Length; i++)
            {
                Assert.That(navIcons[i].color, Is.EqualTo(colorsBefore[i]), navIcons[i].name);
            }

            Assert.That(portrait.sprite, Is.Not.Null, "? ?? ?? ???? ? ????? ???? ? ??.");
        }

        private static GameObject[] SocialRoots(ChaosDiceRuntimeUI runtime)
        {
            return new[]
            {
                Find(runtime.transform, "SettingsOverlay"),
                Find(runtime.transform, "Leaderboard"),
                Find(runtime.transform, "ProfileOverlay")
            };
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
            var method = GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(runtime, null);
        }

        private static MethodInfo GetMethod(string name, BindingFlags flags)
        {
            return typeof(ChaosDiceRuntimeUI).GetMethod(name, flags);
        }

        private static GameObject Find(Transform root, string name)
        {
            var result = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static GameObject FindDirect(Transform root, string name)
        {
            for (var i = 0; i < root.childCount; i++)
            {
                if (root.GetChild(i).name == name)
                {
                    return root.GetChild(i).gameObject;
                }
            }

            Assert.Fail("Direct child not found: " + name);
            return null;
        }

        private static string PathOf(Transform target)
        {
            var path = target.name;
            while (target.parent != null)
            {
                target = target.parent;
                path = target.name + "/" + path;
            }
            return path;
        }
    }
}
