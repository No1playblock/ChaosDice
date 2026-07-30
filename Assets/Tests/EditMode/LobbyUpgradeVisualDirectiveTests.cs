using System.Linq;
using System.Reflection;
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
            foreach (var card in cards)
            {
                Assert.That(Label(Find(card.transform, "Name")).fontSize, Is.EqualTo(44f));
                Assert.That(Label(Find(card.transform, "FeatureTag")).fontSize, Is.EqualTo(28f));
                var progress = Label(Find(card.transform, "ProgressText"));
                Assert.That(progress.fontSize, Is.EqualTo(36f));
                Assert.That(progress.text, Does.EndWith("/" + MetaConstants.MAX_RANK * 6));
            }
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
