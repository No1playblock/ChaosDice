using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerCombatPoseTests
    {
        private const string Root = "Assets/Resources/Towers/FactionPrefabs/";

        [TestCase(TowerFaction.Alley)]
        [TestCase(TowerFaction.Sniper)]
        [TestCase(TowerFaction.Witch)]
        public void CombatIdleAttackAndRecoveryKeepTheSamePosition(TowerFaction faction)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + faction + "Tower.prefab");
                var view = ((GameObject)PrefabUtility.InstantiatePrefab(asset, scene)).GetComponent<FactionTowerPrefabView>();
                var animator = view.CatAnimator;
                var rect = view.CatImage.rectTransform;
                var preparationPosition = rect.anchoredPosition;
                var authoredScale = rect.localScale;
                var attack = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + faction + "Attack.anim");
                var attackPosition = new Vector2(
                    AnimationUtility.GetEditorCurve(attack, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_AnchoredPosition.x")).Evaluate(0f),
                    AnimationUtility.GetEditorCurve(attack, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_AnchoredPosition.y")).Evaluate(0f));
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Play("Idle", 0, 0f);
                animator.Update(0f);
                Assert.That(Vector2.Distance(rect.anchoredPosition, preparationPosition), Is.GreaterThan(0.01f),
                    "The battle-ready pose must move out of the preparation layout.");
                Assert.That(Vector2.Distance(rect.anchoredPosition, attackPosition), Is.LessThan(0.001f));
                animator.SetTrigger("Attack");
                animator.Update(0f);
                for (var i = 0; i < 90; i++)
                {
                    animator.Update(0.01f);
                    Assert.That(Vector2.Distance(rect.anchoredPosition, attackPosition), Is.LessThan(0.001f),
                        "No movement is allowed during battle-ready, attack, or attack recovery.");
                }
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
                Assert.That(rect.localScale, Is.EqualTo(authoredScale));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void SniperAttackStartsWithoutDelayingTheAuthoredNotifyTime()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "SniperTower.prefab");
                var view = ((GameObject)PrefabUtility.InstantiatePrefab(asset, scene)).GetComponent<FactionTowerPrefabView>();
                var attack = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "SniperAttack.anim");
                var notify = AnimationUtility.GetAnimationEvents(attack).Single(e => e.functionName == "NotifyAttackHit");
                view.CatAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                view.CatAnimator.Rebind();
                view.CatAnimator.Play("Idle", 0, 0f);
                view.CatAnimator.Update(0f);
                view.CatAnimator.SetTrigger("Attack");
                view.CatAnimator.Update(0f);
                view.CatAnimator.Update(notify.time);
                var state = view.CatAnimator.GetCurrentAnimatorStateInfo(0);
                Assert.That(state.IsName("Attack"), Is.True);
                Assert.That(view.CatAnimator.IsInTransition(0), Is.False);
                Assert.That(state.normalizedTime * attack.length, Is.EqualTo(notify.time).Within(0.001f));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
