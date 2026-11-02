using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class SniperDirectionalPoseTests
    {
        private const string Root = "Assets/Resources/Towers/FactionPrefabs/";

        [TestCase(0f, SniperAimPose.Forward)]
        [TestCase(22.4f, SniperAimPose.Forward)]
        [TestCase(22.6f, SniperAimPose.UpperLeft)]
        [TestCase(45f, SniperAimPose.UpperLeft)]
        [TestCase(-22.4f, SniperAimPose.Forward)]
        [TestCase(-22.6f, SniperAimPose.UpperRight)]
        [TestCase(-45f, SniperAimPose.UpperRight)]
        public void Aim_SelectsPoseWithoutRotatingSprite(float fromUp, SniperAimPose expected)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "SniperTower.prefab");
                var view = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<FactionTowerPrefabView>();
                var cat = view.CatImage.transform;
                view.CatAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                view.CatAnimator.Rebind();
                view.CatAnimator.Update(0f);
                var originalRotation = cat.localRotation;
                var angle = fromUp * Mathf.Deg2Rad;
                var target = cat.parent.TransformPoint(cat.localPosition
                    + new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle), 0f) * 650f);

                Assert.That(view.AimSniperAt(target), Is.True);
                Assert.That(view.CurrentSniperPose, Is.EqualTo(expected));
                Assert.That(Quaternion.Angle(cat.localRotation, originalRotation), Is.LessThan(0.001f));
                Assert.That(view.TryGetSniperShotGeometry(out _, out _), Is.True);
                Assert.That(view.CatAnimator.runtimeAnimatorController, Is.SameAs(view.AnimatorController));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void SingleAttack_ContainsFramesAndFiringEvent()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "SniperAttack.anim");
            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.That(bindings.Length, Is.EqualTo(1));
            Assert.That(bindings[0].type, Is.EqualTo(typeof(UnityEngine.UI.Image)));
            Assert.That(AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]).Length, Is.EqualTo(8));
            Assert.That(clip.length, Is.EqualTo(2f / 3f).Within(0.0001f));
            var events = AnimationUtility.GetAnimationEvents(clip);
            Assert.That(events.Length, Is.EqualTo(1));
            Assert.That(events[0].functionName, Is.EqualTo("NotifyAttackHit"));
            Assert.That(events[0].time, Is.EqualTo(1f / 12f).Within(0.0001f));
        }

        [Test]
        public void IdleAnimation_UsesMagicianFrontSprite()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Towers/FactionPrefabs/sniper/magician-idle.png");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "SniperTower.prefab");
            var view = prefab.GetComponent<FactionTowerPrefabView>();
            Assert.That(view.IdleSprite, Is.SameAs(sprite));
            Assert.That(view.CatImage.sprite, Is.SameAs(sprite));

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "SniperIdle.anim");
            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.That(bindings.Length, Is.EqualTo(1));
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            Assert.That(keys.Length, Is.GreaterThan(0));
            for (var i = 0; i < keys.Length; i++)
                Assert.That(keys[i].value, Is.SameAs(sprite));
        }


        [Test]
        public void IndependentInstances_ResetWithoutChangingSharedController()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "SniperTower.prefab");
                var left = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<FactionTowerPrefabView>();
                var right = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<FactionTowerPrefabView>();
                left.CatImage.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
                var rest = left.CatImage.transform.localRotation;
                left.AimSniperAt(left.CatImage.transform.parent.TransformPoint(left.CatImage.transform.localPosition + new Vector3(-600f, 600f)));
                right.AimSniperAt(right.CatImage.transform.parent.TransformPoint(right.CatImage.transform.localPosition + new Vector3(600f, 600f)));
                Assert.That(left.CurrentSniperPose, Is.EqualTo(SniperAimPose.UpperLeft));
                Assert.That(right.CurrentSniperPose, Is.EqualTo(SniperAimPose.UpperRight));
                Assert.That(left.CatAnimator.runtimeAnimatorController, Is.SameAs(left.AnimatorController));
                Assert.That(right.CatAnimator.runtimeAnimatorController, Is.SameAs(right.AnimatorController));
                left.ResetSniperAim();
                Assert.That(Quaternion.Angle(left.CatImage.transform.localRotation, rest), Is.LessThan(0.001f));
                Assert.That(left.CatAnimator.runtimeAnimatorController, Is.SameAs(left.AnimatorController));
                Assert.That(right.CurrentSniperPose, Is.EqualTo(SniperAimPose.UpperRight));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}