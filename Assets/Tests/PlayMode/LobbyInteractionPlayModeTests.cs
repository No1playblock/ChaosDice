using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class LobbyInteractionPlayModeTests
    {
        [UnityTest]
        public IEnumerator SampleSceneBootsInteractiveLobbyAndStartButtonEntersRun()
        {
            BalanceDatabaseBootstrap.ResetForTests();
            SceneManager.LoadScene("SampleScene", LoadSceneMode.Single);
            yield return null;

            var runtime = Object.FindFirstObjectByType<ChaosDiceRuntimeUI>(FindObjectsInactive.Include);
            Assert.That(runtime, Is.Not.Null);

            yield return WaitUntil(() => BalanceDatabaseBootstrap.IsLoaded, 10f);
            Assert.That(BalanceDatabaseBootstrap.IsLoaded, Is.True, BalanceDatabaseBootstrap.LoadFailure);

            var lobby = Find(runtime.transform, "MainLobby");
            var body = Find(lobby.transform, "CharacterFullBody").GetComponent<Image>();
            yield return WaitUntil(() => body.sprite != null, 5f);
            Assert.That(body.sprite, Is.Not.Null, "The selected commander image was not populated.");

            var originalName = LabelText(Find(lobby.transform, "CharacterName"));
            Find(lobby.transform, ">").GetComponent<Button>().onClick.Invoke();
            Assert.That(LabelText(Find(lobby.transform, "CharacterName")), Is.Not.EqualTo(originalName));

            Find(lobby.transform, "COMMANDERS").GetComponent<Button>().onClick.Invoke();
            var commanderUpgrade = Find(runtime.transform, "CommanderUpgrade");
            Assert.That(commanderUpgrade.activeSelf, Is.True);
            Assert.That(lobby.activeSelf, Is.False);

            Find(commanderUpgrade.transform, "RANK").GetComponent<Button>().onClick.Invoke();
            var leaderboard = Find(runtime.transform, "Leaderboard");
            Assert.That(leaderboard.activeSelf, Is.True);
            Assert.That(commanderUpgrade.activeSelf, Is.False);

            Find(leaderboard.transform, "LOBBY").GetComponent<Button>().onClick.Invoke();
            Assert.That(lobby.activeSelf, Is.True);

            Find(lobby.transform, "START RUN").GetComponent<Button>().onClick.Invoke();
            var systems = Object.FindFirstObjectByType<GameLoopManager>(FindObjectsInactive.Include);
            Assert.That(systems, Is.Not.Null);
            Assert.That(systems.gameObject.activeSelf, Is.True, "START RUN did not activate the game systems.");

            yield return WaitUntil(() => systems.State != GameState.CommanderSelect, 10f);
            Assert.That(systems.State, Is.Not.EqualTo(GameState.CommanderSelect));
            Assert.That(Find(runtime.transform, "MainHUD").activeSelf, Is.True);
        }

        private static IEnumerator WaitUntil(System.Func<bool> predicate, float timeout)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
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
            var label = root.GetComponentsInChildren<Component>(true)
                .First(component => component.GetType().Namespace == "TMPro"
                    && component.GetType().GetProperty("text") != null);
            var textProperty = label.GetType().GetProperty("text");
            Assert.That(textProperty, Is.Not.Null);
            return (string)textProperty.GetValue(label);
        }
    }
}
