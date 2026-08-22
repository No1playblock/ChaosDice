using System.Reflection;
using TMPro;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class FactionTowerPrefabTests
    {
        private const string Root = "Assets/Resources/Towers/FactionPrefabs/";

[TestCase("Alley", TowerFaction.Alley)]
        [TestCase("Sniper", TowerFaction.Sniper)]
        [TestCase("Witch", TowerFaction.Witch)]
        public void FactionPrefab_HasFixedBaseAndAnimatedCat(string key, TowerFaction faction)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + key + "Tower.prefab");
            Assert.That(prefab, Is.Not.Null);

            var baseTransform = prefab.transform.Find("Base");
            var catTransform = prefab.transform.Find("Cat");
            var levelPanel = prefab.transform.Find("LevelPanel");
            var levelLabel = levelPanel != null ? levelPanel.Find("Label")?.GetComponent<TextMeshProUGUI>() : null;
            Assert.That(baseTransform, Is.Not.Null);
            Assert.That(catTransform, Is.Not.Null);
            Assert.That(levelPanel, Is.Not.Null);
            Assert.That(levelLabel, Is.Not.Null);
            Assert.That(baseTransform.GetComponent<Image>()?.sprite, Is.Not.Null);
            Assert.That(catTransform.GetComponent<Image>()?.sprite, Is.Not.Null);

            var prefabView = prefab.GetComponent<FactionTowerPrefabView>();
            Assert.That(prefabView, Is.Not.Null);
            Assert.That(prefabView.Faction, Is.EqualTo(faction));
            Assert.That(prefabView.BaseImage, Is.SameAs(baseTransform.GetComponent<Image>()));
            Assert.That(prefabView.CatImage, Is.SameAs(catTransform.GetComponent<Image>()));
            Assert.That(prefabView.CatAnimator, Is.SameAs(catTransform.GetComponent<Animator>()));
            Assert.That(prefabView.AttackNotifyRelay, Is.SameAs(catTransform.GetComponent<TowerAttackNotifyRelay>()));
            Assert.That(prefabView.TierLabel, Is.SameAs(levelLabel));
            Assert.That(prefabView.IdleSprite, Is.Not.Null);
            Assert.That(prefabView.AnimatorController, Is.Not.Null);
        }

[TestCase("Alley")]
        [TestCase("Sniper")]
        [TestCase("Witch")]
        public void AttackClip_HasEightFrames(string key)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + key + "Attack.anim");
            Assert.That(clip, Is.Not.Null);

            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.That(bindings.Length, Is.EqualTo(1));
            Assert.That(bindings[0].type, Is.EqualTo(typeof(Image)));
            Assert.That(bindings[0].propertyName, Is.EqualTo("m_Sprite"));
            Assert.That(AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]).Length, Is.EqualTo(8));
        }

        [TestCase("Alley")]
        [TestCase("Sniper")]
        [TestCase("Witch")]
        public void AnimatorController_UsesAttackTriggerAndIdleAttackStates(string key)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + key + "Tower.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.parameters, Has.Exactly(1).Matches<AnimatorControllerParameter>(
                parameter => parameter.name == "Attack" && parameter.type == AnimatorControllerParameterType.Trigger));

            var states = controller.layers[0].stateMachine.states;
            Assert.That(states, Has.Exactly(1).Matches<ChildAnimatorState>(state => state.state.name == "Idle"));
            Assert.That(states, Has.Exactly(1).Matches<ChildAnimatorState>(state => state.state.name == "Attack"));
        }

        [TestCase(TowerFaction.Alley)]
        [TestCase(TowerFaction.Sniper)]
        [TestCase(TowerFaction.Witch)]
        public void TowerView_IsInstantiatedFromFactionPrefab(TowerFaction faction)
        {
            var owner = new GameObject("FactionTowerPrefabTest");
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var view = pool.GetTowerView(owner.transform, "TestTower", faction);
                Assert.That(view, Is.Not.Null);
                Assert.That(view.GetComponent<PooledView>()?.TowerFaction, Is.EqualTo(faction));
                Assert.That(view.transform.Find("Base"), Is.Not.Null);
                Assert.That(view.transform.Find("Cat"), Is.Not.Null);
                Assert.That(view.GetComponent<FactionTowerPrefabView>(), Is.Not.Null);

                pool.ConfigureTowerAnimator(view, faction);
                var pooled = view.GetComponent<PooledView>();
                Assert.That(pooled.Animator.enabled, Is.True);
                Assert.That(pooled.Animator.runtimeAnimatorController, Is.SameAs(pooled.TowerAnimatorController));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(TowerFaction.Alley)]
        [TestCase(TowerFaction.Sniper)]
        [TestCase(TowerFaction.Witch)]
        public void TowerPose_UsesIdleSpriteOnlyDuringPrepPhase(TowerFaction faction)
        {
            var owner = new GameObject("FactionTowerPoseStateTest");
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var view = pool.GetTowerView(owner.transform, "TowerPoseStateTest", faction);
                pool.ConfigureTowerAnimator(view, faction);
                var pooled = view.GetComponent<PooledView>();
                var handleStateChanged = typeof(ObjectPoolManager).GetMethod(
                    "HandleGameStateChanged",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                Assert.That(handleStateChanged, Is.Not.Null);

                handleStateChanged.Invoke(pool, new object[] { GameState.PrepPhase });
                Assert.That(pooled.Animator.enabled, Is.False);
                Assert.That(pooled.UiVisualImage.sprite, Is.SameAs(pooled.TowerIdleSprite));

                handleStateChanged.Invoke(pool, new object[] { GameState.WaveCombat });
                Assert.That(pooled.Animator.enabled, Is.True);
                Assert.That(pooled.UiVisualImage.sprite, Is.Not.SameAs(pooled.TowerIdleSprite));

                handleStateChanged.Invoke(pool, new object[] { GameState.RuleDraft });
                Assert.That(pooled.Animator.enabled, Is.True);
                Assert.That(pooled.UiVisualImage.sprite, Is.Not.SameAs(pooled.TowerIdleSprite));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }


        [Test]
        public void AttackAnimation_EntersAttackStateAndFallbackResolvesQueuedHit()
        {
            var owner = new GameObject("FactionTowerAttackEventTest");
            try
            {
                var pool = owner.AddComponent<ObjectPoolManager>();
                var view = pool.GetTowerView(owner.transform, "AlleyTowerAttackTest", TowerFaction.Alley);
                pool.ConfigureTowerAnimator(view, TowerFaction.Alley);
                var hitCount = 0;
                pool.PlayTowerAttack(TowerFaction.Alley, Vector2.zero, Vector2.up, 0f, view, () => hitCount++);

                var pooled = view.GetComponent<PooledView>();
                var attackStateObserved = false;
                for (var i = 0; i < 6 && !attackStateObserved; i++)
                {
                    pooled.Animator.Update(1f / 60f);
                    attackStateObserved = pooled.Animator.GetCurrentAnimatorStateInfo(0).IsName("Attack")
                        || pooled.Animator.GetNextAnimatorStateInfo(0).IsName("Attack");
                }
                Assert.That(attackStateObserved, Is.True);

                typeof(TowerAttackNotifyRelay)
                    .GetField("fallbackDelayRemaining", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(pooled.AttackNotifyRelay, 0f);
                typeof(TowerAttackNotifyRelay)
                    .GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(pooled.AttackNotifyRelay, null);
                Assert.That(hitCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
