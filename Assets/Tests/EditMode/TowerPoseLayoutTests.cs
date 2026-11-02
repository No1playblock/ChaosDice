using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChaosDice.Tests
{
    public sealed class TowerPoseLayoutTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(TowerFaction.Alley)]
        [TestCase(TowerFaction.Sniper)]
        [TestCase(TowerFaction.Witch)]
        public void AttackThenPrepRestoresAuthoredIdleLayoutAndClearsPendingHit(TowerFaction faction)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var owner = new GameObject("TowerPoseLayoutTestPool");
                SceneManager.MoveGameObjectToScene(owner, scene);
                var pool = owner.AddComponent<ObjectPoolManager>();
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Resources/Towers/FactionPrefabs/" + faction + "Tower.prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                var view = instance.GetComponent<FactionTowerPrefabView>();
                var pooled = view.BindRuntime();
                var preparationPosition = view.CatImage.rectTransform.anchoredPosition;
                var authoredScale = view.CatImage.transform.localScale;
                var basePosition = view.BaseImage.rectTransform.anchoredPosition;
                var baseSize = view.BaseImage.rectTransform.sizeDelta;

                SetState(pool, GameState.WaveCombat);
                pool.ConfigureTowerAnimator(instance, faction);
                var combatPosition = view.CatImage.rectTransform.anchoredPosition;
                view.CatAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                view.CatAnimator.Rebind();
                view.CatAnimator.Play("Attack", 0, 0.375f);
                view.CatAnimator.Update(0f);
                Assert.That(Vector2.Distance(view.CatImage.rectTransform.anchoredPosition, combatPosition),
                    Is.LessThan(0.001f), "Attack must keep the battle-ready layout.");

                view.AttackNotifyRelay.QueueHit(() => Assert.Fail("A cancelled attack must not fire."));
                SetState(pool, GameState.PrepPhase);
                ApplyPose(pool, pooled);

                Assert.That(Vector2.Distance(view.CatImage.rectTransform.anchoredPosition, preparationPosition),
                    Is.LessThan(0.001f), "Prep must restore the prefab's front-facing preparation layout.");
                Assert.That(view.CatImage.sprite, Is.SameAs(view.IdleSprite));
                Assert.That(view.CatAnimator.enabled, Is.False);
                Assert.That(view.AttackNotifyRelay.HasPendingHit, Is.False);

                SetState(pool, GameState.WaveCombat);
                ApplyPose(pool, pooled);
                view.CatAnimator.Play("Attack", 0, 0.375f);
                view.CatAnimator.Update(0f);
                view.CatAnimator.Update(0.8f);
                view.CatAnimator.Update(0f);
                Assert.That(view.CatAnimator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
                Assert.That(Vector2.Distance(view.CatImage.rectTransform.anchoredPosition, combatPosition),
                    Is.LessThan(0.001f), "Attack completion must keep the battle-ready layout.");
                Assert.That(view.CatImage.transform.localScale, Is.EqualTo(authoredScale));
                Assert.That(view.BaseImage.rectTransform.anchoredPosition, Is.EqualTo(basePosition));
                Assert.That(view.BaseImage.rectTransform.sizeDelta, Is.EqualTo(baseSize));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void SetState(ObjectPoolManager pool, GameState state)
        {
            typeof(ObjectPoolManager).GetField("towerGameState", PrivateInstance).SetValue(pool, state);
        }

        private static void ApplyPose(ObjectPoolManager pool, PooledView view)
        {
            typeof(ObjectPoolManager).GetMethod("ApplyTowerPose", PrivateInstance).Invoke(pool, new object[] { view });
        }
    }
}
