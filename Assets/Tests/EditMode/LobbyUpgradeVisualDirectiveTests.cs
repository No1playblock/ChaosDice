using System.Linq;
using System.Reflection;
using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChaosDice.Tests
{
    public sealed class LobbyUpgradeVisualDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void V1_MainLobbyUsesTargetedVisualRetrofit()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "EnsureMainLobbyVisualV2");
            var lobby = Find(runtime.transform, "MainLobby");

            Assert.That(FindOptional(lobby.transform, "CharacterGlow"), Is.Null);
            Assert.That(FindOptional(lobby.transform, "CurrencyPlus"), Is.Null);
            Assert.That(FindOptional(lobby.transform, "_LobbyVisualV2"), Is.Not.Null);
            Assert.That(FindOptional(lobby.transform, "ProfileNotificationBadge"), Is.Not.Null);
            Assert.That(FindOptional(lobby.transform, "ActivePointer"), Is.Not.Null);
        }

        [Test]
        public void V2_RosterUsesDynamicMasteryCapsAndRequestedTypeScale()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "EnsureCommanderRosterVisualV2");
            var roster = Find(runtime.transform, "CommanderUpgrade");
            var cards = roster.GetComponentsInChildren<UiCommandTag>(true)
                .Where(tag => tag.Command == UiCommand.CommanderCard)
                .Select(tag => tag.gameObject)
                .ToArray();

            Assert.That(cards.Length, Is.EqualTo(6));
            var template = cards.Single(card => card.name == "CommanderCard_bet_size");
            var templateChildren = template.transform.Cast<Transform>().Select(child => child.name).ToArray();
            var templateNameSize = Label(Find(template.transform, "Name")).fontSize;
            var templateFeatureSize = Label(Find(template.transform, "FeatureTag")).fontSize;
            var templateProgressSize = Label(Find(template.transform, "ProgressText")).fontSize;
            foreach (var card in cards)
            {
                Assert.That(card.transform.Cast<Transform>().Select(child => child.name), Is.EqualTo(templateChildren));
                foreach (var childName in templateChildren)
                {
                    var expected = Find(template.transform, childName).GetComponent<RectTransform>();
                    var actual = Find(card.transform, childName).GetComponent<RectTransform>();
                    Assert.That(actual.anchoredPosition, Is.EqualTo(expected.anchoredPosition));
                    Assert.That(actual.sizeDelta, Is.EqualTo(expected.sizeDelta));
                }

                Assert.That(Label(Find(card.transform, "Name")).fontSize, Is.EqualTo(templateNameSize));
                Assert.That(Label(Find(card.transform, "FeatureTag")).fontSize, Is.EqualTo(templateFeatureSize));
                var progress = Label(Find(card.transform, "ProgressText"));
                Assert.That(progress.fontSize, Is.EqualTo(templateProgressSize));
                Assert.That(progress.text, Does.EndWith("/" + MetaConstants.MAX_RANK * 6));
            }

            var beforeRefreshIds = cards.Select(card => card.GetInstanceID()).ToArray();
            var refresh = typeof(ChaosDiceRuntimeUI).GetMethod("EnsureCommanderUpgradeRoster", PrivateInstance);
            Assert.That(refresh, Is.Not.Null);
            refresh.Invoke(runtime, new object[] { true });
            var afterRefreshIds = roster.GetComponentsInChildren<UiCommandTag>(true)
                .Where(tag => tag.Command == UiCommand.CommanderCard)
                .Select(tag => tag.gameObject.GetInstanceID())
                .ToArray();
            Assert.That(afterRefreshIds, Is.EqualTo(beforeRefreshIds),
                "Refreshing mastery data must preserve the user-authored card GameObjects.");
        }

        [Test]
        public void V3_DetailUsesDynamicTrackCapsAndRankPips()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "EnsureCommanderDetailVisualV2");
            var overlay = Find(runtime.transform, "CommanderDetailUpgradeOverlay");

            Assert.That(Label(Find(Find(overlay.transform, "MasteryInfo").transform, "Value")).text,
                Does.EndWith("/" + MetaConstants.MAX_RANK * 6));
            Assert.That(Label(Find(overlay.transform, "PassiveTabProgress")).text,
                Does.EndWith("/" + MetaConstants.MAX_RANK * 3));
            Assert.That(Label(Find(overlay.transform, "UltimateTabProgress")).text,
                Does.EndWith("/" + MetaConstants.MAX_RANK * 3));

            foreach (var suffix in new[] { "A", "B", "C" })
            {
                var branch = Find(overlay.transform, "BranchCard" + suffix);
                Assert.That(Label(Find(branch.transform, "LetterBadge")).color, Is.EqualTo(ChaosDiceUiPalette.TextBody));
                Assert.That(Find(branch.transform, "Pips").transform.childCount,
                    Is.EqualTo(MetaConstants.MAX_RANK));
                Assert.That(Label(Find(branch.transform, "NextValue")).text, Does.Not.Contain("->"));
            }
        }

        [Test]
        public void V4_RetrofitIsIdempotentAndPreservesCanvasAndScreenState()
        {
            var runtime = OpenRuntime();
            var canvas = Find(runtime.transform, "ChaosDiceCanvas");
            var lobby = Find(runtime.transform, "MainLobby");
            var roster = Find(runtime.transform, "CommanderUpgrade");
            var detail = Find(runtime.transform, "CommanderDetailUpgradeOverlay");
            var canvasId = canvas.GetInstanceID();
            var activeState = new[] { lobby.activeSelf, roster.activeSelf, detail.activeSelf };

            InvokeAll(runtime);
            var afterFirst = runtime.GetComponentsInChildren<Transform>(true).Length;
            InvokeAll(runtime);
            var afterSecond = runtime.GetComponentsInChildren<Transform>(true).Length;

            Assert.That(canvas.GetInstanceID(), Is.EqualTo(canvasId));
            Assert.That(afterSecond, Is.EqualTo(afterFirst));
            Assert.That(new[] { lobby.activeSelf, roster.activeSelf, detail.activeSelf }, Is.EqualTo(activeState));
        }

        private static void InvokeAll(ChaosDiceRuntimeUI runtime)
        {
            Invoke(runtime, "EnsureMainLobbyVisualV2");
            Invoke(runtime, "EnsureCommanderRosterVisualV2");
            Invoke(runtime, "EnsureCommanderDetailVisualV2");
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

        private static TextMeshProUGUI Label(GameObject root)
        {
            return root.GetComponentsInChildren<TextMeshProUGUI>(true).First();
        }
    }
}
