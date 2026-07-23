using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class DiceRollAnimationPlayModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator AC11ThreeHeldDiceSpinAndLandExactlyTwiceInSequence()
        {
            var root = new GameObject("DiceRollAnimationPlayModeTest");
            root.SetActive(false);
            var ui = root.AddComponent<ChaosDiceRuntimeUI>();
            var held = GetPrivate<bool[]>(ui, "overlayHeldDice");
            var spins = GetPrivate<GameObject[]>(ui, "overlayDiceSpinObjects");
            var faces = GetPrivate<UnityEngine.UI.Image[]>(ui, "overlayDiceImages");
            for (var i = 0; i < spins.Length; i++)
            {
                var faceObject = new GameObject(
                    "DICE_FACE_" + i,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(UnityEngine.UI.Image));
                faceObject.transform.SetParent(root.transform, false);
                faces[i] = faceObject.GetComponent<UnityEngine.UI.Image>();
                faces[i].enabled = true;

                spins[i] = new GameObject("DICE_SPIN_" + i);
                spins[i].transform.SetParent(root.transform, false);
                spins[i].SetActive(false);
            }

            var probe = new DiceLandProbe();
            GameCueBus.OnGameCue += probe.Handle;
            try
            {
                held[0] = true;
                held[1] = true;
                held[2] = true;
                held[3] = false;
                held[4] = false;

                var rollingSlots = new int[held.Length];
                var rollingCount = (int)InvokeStatic(
                    typeof(ChaosDiceRuntimeUI), "CollectRollingDiceSlots", held, rollingSlots);
                Assert.That(rollingCount, Is.EqualTo(2));
                Assert.That(rollingSlots[0], Is.EqualTo(3));
                Assert.That(rollingSlots[1], Is.EqualTo(4));

                Invoke(ui, "SetRollingDiceSpinObjectsActive", rollingSlots, rollingCount, true);
                Assert.That(spins[0].activeSelf, Is.False);
                Assert.That(spins[1].activeSelf, Is.False);
                Assert.That(spins[2].activeSelf, Is.False);
                Assert.That(spins[3].activeSelf, Is.True);
                Assert.That(spins[4].activeSelf, Is.True);
                Assert.That(faces[0].gameObject.activeSelf, Is.True, "held face 0");
                Assert.That(faces[1].gameObject.activeSelf, Is.True, "held face 1");
                Assert.That(faces[2].gameObject.activeSelf, Is.True, "held face 2");
                Assert.That(faces[3].gameObject.activeSelf, Is.False, "rolling face 3");
                Assert.That(faces[4].gameObject.activeSelf, Is.False, "rolling face 4");

                probe.StartedAt = Time.unscaledTime;
                var routine = (IEnumerator)Invoke(ui, "RunDiceRollPresentation", rollingSlots, rollingCount);
                while (routine.MoveNext())
                {
                    yield return routine.Current;
                }

                Assert.That(probe.Variants, Is.EqualTo(new[] { 3, 4 }));
                Assert.That(probe.Times, Has.Count.EqualTo(2));
                var firstElapsed = probe.Times[0] - probe.StartedAt;
                var gap = probe.Times[1] - probe.Times[0];
                Assert.That(firstElapsed, Is.InRange(0.55f, 0.90f));
                Assert.That(gap, Is.GreaterThanOrEqualTo(0.02f));
                Assert.That(spins[3].activeSelf, Is.False);
                Assert.That(spins[4].activeSelf, Is.False);
                Assert.That(faces[3].gameObject.activeSelf, Is.True, "landed face 3");
                Assert.That(faces[4].gameObject.activeSelf, Is.True, "landed face 4");
                Debug.Log($"[DiceRollAnimation] AC11 landCount={probe.Variants.Count}, variants={probe.Variants[0]}/{probe.Variants[1]}, first={firstElapsed:F3}s, gap={gap:F3}s");

                for (var i = 0; i < spins.Length; i++) spins[i].SetActive(true);
                Invoke(ui, "CancelDiceRollPresentation");
                for (var i = 0; i < spins.Length; i++)
                {
                    Assert.That(spins[i].activeSelf, Is.False, "residual spin " + i);
                    Assert.That(faces[i].gameObject.activeSelf, Is.True, "restored face " + i);
                }
            }
            finally
            {
                GameCueBus.OnGameCue -= probe.Handle;
                Object.Destroy(root);
            }
        }

        private static T GetPrivate<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name, PrivateInstance).GetValue(target);
        }

        private static object Invoke(object target, string name, params object[] args)
        {
            return target.GetType().GetMethod(name, PrivateInstance).Invoke(target, args);
        }

        private static object InvokeStatic(System.Type type, string name, params object[] args)
        {
            return type.GetMethod(name, PrivateStatic).Invoke(null, args);
        }

        private sealed class DiceLandProbe
        {
            public readonly List<int> Variants = new List<int>();
            public readonly List<float> Times = new List<float>();
            public float StartedAt;

            public void Handle(in GameCueSignal signal)
            {
                if (signal.Kind != CueKind.DiceLand) return;
                Variants.Add(signal.Variant);
                Times.Add(Time.unscaledTime);
            }
        }
    }
}
