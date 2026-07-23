using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChaosDice.Tests
{
    public sealed class DiceRollAnimationEditModeTests
    {
        private const string DiceAnimFolder = "Assets/Art/UIAssets/diceOverlay/DiceAnim";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        private Scene openedScene;

        [SetUp]
        public void LoadSampleScene()
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/SampleScene.unity");
            if (!scene.isLoaded)
            {
                openedScene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Additive);
            }
        }

        [TearDown]
        public void CloseSampleScene()
        {
            if (openedScene.IsValid() && openedScene.isLoaded)
            {
                EditorSceneManager.CloseScene(openedScene, true);
            }
        }

        [Test]
        public void V1V2GeneratedAssetsMatchTheAuthoredContract()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DiceAnimFolder + "/DiceSpin3DLoop.anim");
            Assert.That(clip, Is.Not.Null);
            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.That(bindings, Has.Length.EqualTo(1));
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            Assert.That(keys, Has.Length.EqualTo(12));
            Assert.That(clip.frameRate, Is.EqualTo(24f));
            Assert.That(clip.length, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(settings.loopTime, Is.True);
            Assert.That(bindings[0].path, Is.Empty);
            Assert.That(bindings[0].propertyName, Is.EqualTo("m_Sprite"));
            Assert.That(AnimationUtility.GetAnimationEvents(clip), Is.Empty);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(DiceAnimFolder + "/DiceSpin.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.layers, Has.Length.EqualTo(1));
            Assert.That(controller.parameters, Is.Empty);
            var stateMachine = controller.layers[0].stateMachine;
            Assert.That(stateMachine.states, Has.Length.EqualTo(1));
            Assert.That(stateMachine.defaultState.name, Is.EqualTo("Spin"));
            Assert.That(stateMachine.defaultState.motion, Is.SameAs(clip));
            Assert.That(stateMachine.defaultState.transitions, Is.Empty);
        }

        [Test]
        public void V3SkinAndSceneLayersUseAllPaddedFramesWithoutFaceAnimatorsOrRelay()
        {
            var skins = UnityEngine.Object.FindObjectsByType<ChaosDiceUiSkin>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(skins, Is.Not.Empty);
            var skin = skins[0];
            Assert.That(skin.DiceSpinFrames, Has.Length.EqualTo(12));
            for (var i = 0; i < skin.DiceSpinFrames.Length; i++)
            {
                Assert.That(skin.DiceSpinFrames[i], Is.Not.Null, "frame " + i);
                Assert.That(skin.DiceSpinFrames[i].name, Does.Contain((i + 1).ToString("00")), "frame " + i);
            }
            Assert.That(skin.DiceSpinController, Is.Not.Null);

            var ui = FindUi();
            var spins = GetPrivate<GameObject[]>(ui, "overlayDiceSpinObjects");
            Assert.That(spins, Has.Length.EqualTo(5));
            for (var slot = 0; slot < spins.Length; slot++)
            {
                var spin = spins[slot];
                Assert.That(spin, Is.Not.Null, "spin " + slot);
                Assert.That(spin.activeSelf, Is.False, "spin " + slot);
                Assert.That(spin.GetComponent<UnityEngine.UI.Image>().raycastTarget, Is.False, "spin " + slot);
                var spinRect = spin.GetComponent<RectTransform>();
                Assert.That(spinRect.sizeDelta.x, Is.EqualTo(181f));
                Assert.That(spinRect.sizeDelta.y, Is.EqualTo(183f));
                Assert.That(spin.GetComponent<Animator>().runtimeAnimatorController, Is.SameAs(skin.DiceSpinController));
                var parent = spin.transform.parent;
                var face = parent.Find("DICE_FACE_" + slot);
                var hold = parent.Find("DICE_HOLD_" + slot);
                Assert.That(face, Is.Not.Null);
                Assert.That(hold, Is.Not.Null);
                Assert.That(face.GetComponent<Animator>(), Is.Null, "DICE_FACE must not own an Animator");
                Assert.That(face.GetSiblingIndex(), Is.LessThan(spin.transform.GetSiblingIndex()));
                Assert.That(spin.transform.GetSiblingIndex(), Is.LessThan(hold.GetSiblingIndex()));
            }

            var relays = UnityEngine.Object.FindObjectsByType<DiceCueNotifyRelay>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(relays, Is.Empty);
        }

        [Test]
        public void V7EveryManualRollRequestEmitsDiceRollExactlyOnce()
        {
            var go = new GameObject("DiceRollCueTest");
            var gamble = go.AddComponent<YahtzeeGambleSystem>();
            var probe = new CueProbe();
            GameCueBus.OnGameCue += probe.Handle;
            try
            {
                gamble.BeginManualRoll();
                Assert.That(probe.DiceRollCount, Is.EqualTo(1));

                gamble.RerollManual(new[] { true, true, true, false, false });
                Assert.That(probe.DiceRollCount, Is.EqualTo(2));
            }
            finally
            {
                GameCueBus.OnGameCue -= probe.Handle;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void V8CancellationClearsEverySpinAndFaceRefreshRemainsUntouched()
        {
            var ui = FindUi();
            var spins = GetPrivate<GameObject[]>(ui, "overlayDiceSpinObjects");
            for (var i = 0; i < spins.Length; i++) spins[i].SetActive(true);
            Invoke(ui, "CancelDiceRollPresentation");
            Assert.That(spins.All(spin => !spin.activeSelf), Is.True);

            var source = File.ReadAllText(
                Path.Combine(Application.dataPath, "Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.cs"));
            Assert.That(CountOccurrences(source, "CancelDiceRollPresentation();"), Is.GreaterThanOrEqualTo(4));
            var start = source.IndexOf("private void RefreshOverlayDiceSprites", StringComparison.Ordinal);
            var end = source.IndexOf("private Sprite GetOverlayDiceSprite", start, StringComparison.Ordinal);
            var refresh = source.Substring(start, end - start);
            Assert.That(refresh, Does.Contain("overlayDiceImages[i].sprite = GetOverlayDiceSprite"));
            Assert.That(refresh, Does.Not.Contain("overlayDiceSpinObjects"));
            Assert.That(source, Does.Not.Contain("AnimationEvent"));
        }

        private static ChaosDiceRuntimeUI FindUi()
        {
            var instances = UnityEngine.Object.FindObjectsByType<ChaosDiceRuntimeUI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(instances, Is.Not.Empty);
            return instances[0];
        }

        private static T GetPrivate<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name, PrivateInstance).GetValue(target);
        }

        private static object Invoke(object target, string name, params object[] args)
        {
            return target.GetType().GetMethod(name, PrivateInstance).Invoke(target, args);
        }

        private static int CountOccurrences(string source, string value)
        {
            var count = 0;
            var index = 0;
            while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }

        private sealed class CueProbe
        {
            public int DiceRollCount { get; private set; }

            public void Handle(in GameCueSignal signal)
            {
                if (signal.Kind == CueKind.DiceRoll) DiceRollCount++;
            }
        }
    }
}
