using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    public sealed class ButtonDepthFeedbackTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private GameObject owner;
        private Button button;
        private ButtonDepthFeedback feedback;
        private RectTransform visual;
        private Image body;
        private Shadow shadow;
        private Vector3 restScale;
        private Vector2 restPosition;
        private Color restColor;
        private Vector2 restShadow;
        private bool motionFlag;
        private bool motionValue;
        private FieldInfo MotionFlag => typeof(SaveManager).GetField("hasCachedReducedMotion", Static);
        private FieldInfo MotionValue => typeof(SaveManager).GetField("cachedReducedMotion", Static);

        [SetUp]
        public void SetUp()
        {
            motionFlag = (bool)MotionFlag.GetValue(null);
            motionValue = (bool)MotionValue.GetValue(null);
            SetMotion(false);
            owner = new GameObject("UnboundButtonFeedbackFixture", typeof(RectTransform), typeof(Image), typeof(Button));
            owner.SetActive(false);
            ((RectTransform)owner.transform).sizeDelta = new Vector2(200f, 100f);
            button = owner.GetComponent<Button>();
            var art = new GameObject("FixtureArt", typeof(RectTransform), typeof(Image), typeof(Shadow));
            art.transform.SetParent(owner.transform, false);
            visual = (RectTransform)art.transform;
            visual.localScale = new Vector3(1.13f, 0.91f, 1f);
            visual.anchoredPosition = new Vector2(7f, -5f);
            body = art.GetComponent<Image>();
            body.color = new Color(0.4f, 0.6f, 0.2f, 0.8f);
            shadow = art.GetComponent<Shadow>();
            shadow.effectDistance = new Vector2(2f, -7f);
            feedback = owner.AddComponent<ButtonDepthFeedback>();
            Set("visual", visual);
            Set("body", body);
            Set("shadow", shadow);
            // EditMode drives only this unbound component; no scene buttons or purchase listeners.
            Invoke("Awake");
            Invoke("OnEnable");
            restScale = visual.localScale;
            restPosition = visual.anchoredPosition;
            restColor = body.color;
            restShadow = shadow.effectDistance;
        }

        [TearDown]
        public void TearDown()
        {
            try { if (owner != null) Object.DestroyImmediate(owner); }
            finally
            {
                MotionFlag.SetValue(null, motionFlag);
                MotionValue.SetValue(null, motionValue);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DisablingPendingOrCompletedHoldRestoresAuthoredState(bool completed)
        {
            feedback.OnPointerDown(Pointer());
            if (completed)
            {
                FinishMotion();
                Assert.That(Get<float>("duration"), Is.Zero);
                Assert.That(visual.localScale, Is.Not.EqualTo(restScale));
            }
            else
            {
                // Drive the isolated animation clock to its middle, independent of Editor frame cadence.
                Set("elapsed", 0.04f - Time.unscaledDeltaTime);
                Invoke("Update");
                Assert.That(Get<float>("duration"), Is.GreaterThan(0f));
                Assert.That(visual.localScale, Is.Not.EqualTo(restScale));
            }
            button.interactable = false;
            Invoke("Update");
            AssertRest();
            Assert.That(Get<bool>("armed"), Is.False);
            button.interactable = true;
            Invoke("Update");
            AssertRest();
        }

        [Test]
        public void IdleDisabledButtonDoesNotReauthorValuesWithoutFeedbackState()
        {
            button.interactable = false;
            visual.localScale *= 1.07f;
            visual.anchoredPosition += Vector2.right;
            body.color = Color.cyan;
            shadow.effectDistance += Vector2.up;
            var scale = visual.localScale;
            var position = visual.anchoredPosition;
            var color = body.color;
            var distance = shadow.effectDistance;
            Invoke("Update");
            Invoke("Update");
            Assert.That(visual.localScale, Is.EqualTo(scale));
            Assert.That(visual.anchoredPosition, Is.EqualTo(position));
            Assert.That(body.color, Is.EqualTo(color));
            Assert.That(shadow.effectDistance, Is.EqualTo(distance));
        }

        [Test]
        public void PointerExitRestoresCapturedAuthoredState()
        {
            feedback.OnPointerDown(Pointer());
            FinishMotion();
            feedback.OnPointerExit(Pointer());
            FinishMotion();
            AssertRest();
        }

        [TestCase("OnDisable")]
        [TestCase("OnApplicationFocus")]
        public void ExistingLifecycleCancellationRestoresCapturedState(string callback)
        {
            feedback.OnPointerDown(Pointer());
            FinishMotion();
            if (callback == "OnApplicationFocus") Invoke(callback, false);
            else Invoke(callback);
            AssertRest();
            Assert.That(Get<bool>("armed"), Is.False);
        }

        [Test]
        public void ReducedMotionHoldResetsOnDisableAndStillReturnsOnExit()
        {
            SetMotion(true);
            feedback.OnPointerDown(Pointer());
            Invoke("Update");
            Assert.That(Get<float>("duration"), Is.Zero);
            button.interactable = false;
            Invoke("Update");
            AssertRest();
            button.interactable = true;
            feedback.OnPointerDown(Pointer());
            Invoke("Update");
            feedback.OnPointerExit(Pointer());
            Invoke("Update");
            AssertRest();
        }

        [Test]
        public void ClickBounceStillReturnsInUnboundFixture()
        {
            feedback.OnPointerDown(Pointer());
            FinishMotion();
            feedback.OnPointerUp(Pointer());
            Assert.That(Get<bool>("releasedInside"), Is.True);
            // Only the fixture has a click: there are no gameplay bindings on this Button.
            feedback.OnPointerClick(Pointer());
            FinishMotion();
            Assert.That(visual.localScale, Is.Not.EqualTo(restScale));
            FinishMotion();
            AssertRest();
        }

        private static PointerEventData Pointer() => new PointerEventData(null)
        {
            button = PointerEventData.InputButton.Left,
            position = Vector2.zero
        };

        private void SetMotion(bool value)
        {
            MotionFlag.SetValue(null, true);
            MotionValue.SetValue(null, value);
        }

        private void FinishMotion()
        {
            Set("elapsed", 1f);
            Invoke("Update");
        }

        private void AssertRest()
        {
            Assert.That(visual.localScale, Is.EqualTo(restScale));
            Assert.That(visual.anchoredPosition, Is.EqualTo(restPosition));
            Assert.That(body.color, Is.EqualTo(restColor));
            Assert.That(shadow.effectDistance, Is.EqualTo(restShadow));
        }

        private void Set(string name, object value) => typeof(ButtonDepthFeedback).GetField(name, Instance).SetValue(feedback, value);
        private T Get<T>(string name) => (T)typeof(ButtonDepthFeedback).GetField(name, Instance).GetValue(feedback);
        private void Invoke(string name, params object[] arguments) => typeof(ButtonDepthFeedback).GetMethod(name, Instance).Invoke(feedback, arguments);
    }
}
