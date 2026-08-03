using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class EntityVisibilityPlayModeTests
    {
[UnityTest]
        public IEnumerator SpawnedTowerAndEnemyRenderAboveGameplayBackground()
        {
            BalanceDatabaseBootstrap.ResetForTests();
            SceneManager.LoadScene("SampleScene", LoadSceneMode.Single);
            yield return null;
            yield return WaitUntil(() => BalanceDatabaseBootstrap.IsLoaded, 10f);

            var runtime = Object.FindFirstObjectByType<ChaosDiceRuntimeUI>(FindObjectsInactive.Include);
            var manager = Object.FindFirstObjectByType<GameLoopManager>(FindObjectsInactive.Include);
            Assert.That(runtime, Is.Not.Null);
            Assert.That(manager, Is.Not.Null);

            Click(runtime.transform, UiCommand.StartRun);
            yield return WaitUntil(() => manager.State == GameState.RuleDraft, 10f);
            Assert.That(manager.State, Is.EqualTo(GameState.RuleDraft));

            Find(runtime.transform, "RuleCard_0").GetComponent<Button>().onClick.Invoke();
            yield return WaitUntil(() => manager.State == GameState.PrepPhase, 5f);
            Assert.That(manager.State, Is.EqualTo(GameState.PrepPhase));

            var entityLayer = Find(runtime.transform, "EntityLayer");
            var mainHud = Find(runtime.transform, "MainHUD");
            var gameplayBackground = Find(entityLayer.transform, "GameplayBackground");
            Assert.That(gameplayBackground.transform.GetSiblingIndex(), Is.Zero);
            AssertVisibleImage(gameplayBackground);

            var hudRootImage = mainHud.GetComponent<Image>();
            Assert.That(hudRootImage, Is.Not.Null);
            Assert.That(hudRootImage.color.a, Is.EqualTo(0f).Within(0.001f));
            Assert.That(hudRootImage.raycastTarget, Is.False);

            Click(runtime.transform, UiCommand.RollTower);
            yield return null;
            var tower = entityLayer.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name.StartsWith("Tower_"));
            Assert.That(tower, Is.Not.Null);
            AssertVisibleEntityImage(tower);

            Click(runtime.transform, UiCommand.StartWave);
            yield return WaitUntil(
                () => entityLayer.GetComponentsInChildren<Transform>(true)
                    .Any(item => item.name.StartsWith("Enemy_")),
                5f);
            var enemy = entityLayer.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name.StartsWith("Enemy_"));
            Assert.That(enemy, Is.Not.Null);
            AssertVisibleEntityImage(enemy);
        }

        private static void Click(Transform root, UiCommand command)
        {
            var tag = root.GetComponentsInChildren<UiCommandTag>(true)
                .FirstOrDefault(item => item.Command == command && item.gameObject.activeInHierarchy);
            Assert.That(tag, Is.Not.Null, $"Active command button missing: {command}");
            tag.GetComponent<Button>().onClick.Invoke();
        }

        private static void AssertVisibleImage(GameObject target)
        {
            var image = target.GetComponent<Image>();
            Assert.That(target.activeInHierarchy, Is.True, target.name);
            Assert.That(image, Is.Not.Null, target.name);
            Assert.That(image.enabled, Is.True, target.name);
            Assert.That(image.sprite, Is.Not.Null, target.name);
            Assert.That(image.color.a, Is.GreaterThan(0.99f), target.name);
        }

private static void AssertVisibleEntityImage(Transform entity)
        {
            var image = entity.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(candidate =>
                    candidate.gameObject.activeInHierarchy &&
                    candidate.enabled &&
                    candidate.sprite != null &&
                    candidate.color.a > 0.99f);
            Assert.That(image, Is.Not.Null, $"No visible image found under {entity.name}");
        }


        private static GameObject Find(Transform root, string name)
        {
            var result = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
            Assert.That(result, Is.Not.Null, $"Missing object: {name}");
            return result;
        }

        private static IEnumerator WaitUntil(System.Func<bool> predicate, float timeout)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }
    }
}
