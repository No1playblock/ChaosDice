using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class LobbyInteractionRegressionTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator RuleFeedbackPoolDoesNotPersistPrewarmedVfxInEditMode()
        {
            BalanceDatabaseBootstrap.ResetForTests();
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var runtime = OpenRuntime();
            Invoke(runtime, "EnsureRuleFeedbackLayer");

            var pool = Find(runtime.transform, "RuleFeedbackPool");
            Assert.That(pool.transform.childCount, Is.Zero);

            Invoke(runtime, "EnsureRuleFeedbackLayer");
            Assert.That(pool.transform.childCount, Is.Zero,
                "Edit-mode feedback refresh serialized another VFX prewarm batch.");
        }

        [UnityTest]
        public IEnumerator BalanceReadyBindingRefreshesCommanderAndRoutesLobbyButtons()
        {
            BalanceDatabaseBootstrap.ResetForTests();
            yield return BalanceDatabaseBootstrap.PreloadAsync();
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var runtime = OpenRuntime();
            Invoke(runtime, "CacheGeneratedReferences");
            Invoke(runtime, "HandleBalanceLoaded");

            var lobby = Find(runtime.transform, "MainLobby");
            var fullBody = Find(lobby.transform, "CharacterFullBody").GetComponent<Image>();
            Assert.That(fullBody.sprite, Is.Not.Null, "Commander sprite was not refreshed after balance initialization.");

            var initialName = LabelText(Find(lobby.transform, "CharacterName"));
            Find(lobby.transform, ">").GetComponent<Button>().onClick.Invoke();
            Assert.That(LabelText(Find(lobby.transform, "CharacterName")), Is.Not.EqualTo(initialName));
            Assert.That(fullBody.sprite, Is.Not.Null);

            Find(lobby.transform, "COMMANDERS").GetComponent<Button>().onClick.Invoke();
            Assert.That(Find(runtime.transform, "CommanderUpgrade").activeSelf, Is.True);
            Assert.That(lobby.activeSelf, Is.False);

            var commanderScreen = Find(runtime.transform, "CommanderUpgrade");
            Find(commanderScreen.transform, "RANK").GetComponent<Button>().onClick.Invoke();
            Assert.That(Find(runtime.transform, "Leaderboard").activeSelf, Is.True);
            Assert.That(commanderScreen.activeSelf, Is.False);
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
            var result = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static string LabelText(GameObject root)
        {
            return root.GetComponentsInChildren<TMPro.TMP_Text>(true).First().text;
        }
    }
}
