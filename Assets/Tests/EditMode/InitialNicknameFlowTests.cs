using System;
using NUnit.Framework;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class InitialNicknameFlowTests
    {
        private sealed class Backend : IInitialNicknameBackend
        {
            public Action<InitialNicknameResult> ReadReply, SaveReply;
            public int Writes;
            public string Submitted;
            public void ReadInitialNickname(Action<InitialNicknameResult> done) => ReadReply = done;
            public void SetInitialNickname(string name, Action<InitialNicknameResult> done)
            { Writes++; Submitted = name; SaveReply = done; }
        }
        private Backend backend;
        private InitialNicknameFlow flow;
        private string cache;
        private int cacheWrites;
        [SetUp] public void SetUp()
        {
            backend = new Backend(); cache = "old cache"; cacheWrites = 0;
            flow = new InitialNicknameFlow(backend, name => { cache = name; cacheWrites++; });
        }
        private void Required() { flow.Begin(true); backend.ReadReply(new InitialNicknameResult()); }
        [TestCase("가나",true)] [TestCase("  냥냥이  ",true)] [TestCase("",false)]
        [TestCase("   ",false)] [TestCase("a",false)] [TestCase("abcdefghijkl",true)]
        [TestCase("abcdefghijklm",false)] [TestCase("냥냥\n",false)] [TestCase("냥\t냥",false)]
        public void ValidatesTrimmedLengthAndControls(string input, bool valid) => Assert.AreEqual(valid, InitialNicknameFlow.IsValid(input));
        [Test] public void GuestDoesNotReadServerOrWriteCache()
        { flow.Begin(false); Assert.IsFalse(flow.BlocksAccountEntry); Assert.IsNull(backend.ReadReply); Assert.AreEqual(0, cacheWrites); }
        [Test] public void CacheCannotSkipMissingMarker()
        { Required(); Assert.IsTrue(flow.BlocksAccountEntry); Assert.AreEqual(NicknameSetupState.Required,flow.State); Assert.AreEqual(0, cacheWrites); }
        [Test] public void LoginAfterGuestRequiresNicknameWhenServerMarkerIsMissing()
        {
            flow.Begin(false);
            Assert.IsFalse(flow.BlocksAccountEntry);
            Assert.IsNull(backend.ReadReply);

            flow.Begin(true);
            Assert.AreEqual(NicknameSetupState.Checking, flow.State);
            Assert.IsTrue(flow.BlocksAccountEntry);
            backend.ReadReply(new InitialNicknameResult());

            Assert.AreEqual(NicknameSetupState.Required, flow.State);
            Assert.IsTrue(flow.BlocksAccountEntry);
            Assert.AreEqual(0, cacheWrites);
        }
        [Test] public void CompleteServerReadSynchronizesCache()
        {
            flow.Begin(true); backend.ReadReply(new InitialNicknameResult { NicknameSetupComplete=true,Nickname="서버이름" });
            Assert.AreEqual("서버이름",cache); Assert.IsFalse(flow.BlocksAccountEntry);
        }
        [Test] public void ReadFailureRequiresRetryAndPreservesCache()
        {
            flow.Begin(true); backend.ReadReply(null); flow.Edit("냥냥");
            Assert.IsFalse(flow.CanSubmit); flow.Submit(); Assert.AreEqual(0,backend.Writes); Assert.AreEqual("old cache",cache);
            flow.Read(); backend.ReadReply(new InitialNicknameResult()); Assert.IsTrue(flow.CanSubmit);
        }
        [Test] public void SaveIsTrimmedAndDuplicateSubmissionBlocked()
        {
            Required(); flow.Edit("  냥냥  "); flow.Submit(); flow.Submit();
            Assert.AreEqual("냥냥",backend.Submitted); Assert.AreEqual(1,backend.Writes); Assert.AreEqual(0,cacheWrites);
            backend.SaveReply(new InitialNicknameResult { NicknameSetupComplete=true,Nickname="냥냥" });
            Assert.AreEqual("냥냥",cache); Assert.IsFalse(flow.BlocksAccountEntry);
        }
        [TestCase(NicknameFailure.Rejected,NicknameSetupState.Rejected)]
        [TestCase(NicknameFailure.Connection,NicknameSetupState.SaveFailed)]
        public void FailureRetainsInputAndAllowsRetry(NicknameFailure failure,NicknameSetupState state)
        {
            Required(); flow.Edit("입력이름"); flow.Submit(); backend.SaveReply(new InitialNicknameResult { Failure=failure });
            Assert.AreEqual(state,flow.State); Assert.AreEqual("입력이름",flow.Input); Assert.AreEqual(0,cacheWrites);
            Assert.IsTrue(flow.CanSubmit);
        }
        [Test] public void AlreadySetReturnsOtherDeviceNameInsteadOfSubmittedName()
        {
            Required(); flow.Edit("이름하나"); flow.Submit();
            backend.SaveReply(new InitialNicknameResult { NicknameSetupComplete=true,Nickname="다른기기" });
            Assert.AreEqual("다른기기",cache);
        }
        [Test] public void IncompleteWriteNeverMarksComplete()
        { Required(); flow.Edit("냥냥"); flow.Submit(); backend.SaveReply(new InitialNicknameResult { Nickname="냥냥" }); Assert.IsTrue(flow.BlocksAccountEntry); Assert.AreEqual(0,cacheWrites); }
        [Test] public void TimeoutIgnoresLateSuccessAndCanRetry()
        {
            Required(); flow.Edit("냥냥"); flow.Submit(); var late=backend.SaveReply; flow.Tick(15);
            late(new InitialNicknameResult { NicknameSetupComplete=true,Nickname="냥냥" });
            Assert.AreEqual(0,cacheWrites); Assert.AreEqual("냥냥",flow.Input); Assert.IsTrue(flow.CanSubmit);
        }
        [Test] public void NewSessionInvalidatesPriorReadEvenWhileChecking()
        {
            flow.Begin(true); var old=backend.ReadReply; flow.Begin(true);
            old(new InitialNicknameResult { NicknameSetupComplete=true,Nickname="옛계정" }); Assert.AreEqual(0,cacheWrites);
            backend.ReadReply(new InitialNicknameResult()); Assert.AreEqual(NicknameSetupState.Required,flow.State);
        }
        [Test] public void InvalidCompletedServerNameFailsClosed()
        { flow.Begin(true); backend.ReadReply(new InitialNicknameResult { NicknameSetupComplete=true,Nickname="" }); Assert.IsTrue(flow.BlocksAccountEntry); Assert.AreEqual(0,cacheWrites); }

        [Test] public void SavedUguiViewBindsInputSubmitRetryAndHidesOnlyOnServerSuccess()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
            try
            {
                var view = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<NicknameSetupView>(true)).Single();
                var serialized = new SerializedObject(view);
                var input = (TMP_InputField)serialized.FindProperty("input").objectReferenceValue;
                var submit = (Button)serialized.FindProperty("submit").objectReferenceValue;
                var overlay = (GameObject)serialized.FindProperty("overlay").objectReferenceValue;
                var content = (RectTransform)serialized.FindProperty("scrollingContent").objectReferenceValue;
                Assert.IsTrue(view.gameObject.activeInHierarchy, "NicknameSetup must stay active so its login listener can run.");
                Assert.IsFalse(overlay.activeSelf, "Only the overlay starts hidden; the view root must remain active.");
                Assert.AreEqual(new Vector2(.5f, .5f), content.anchorMin, "The card must be centered in the safe viewport.");
                Assert.AreEqual(new Vector2(.5f, .5f), content.pivot);
                Assert.AreEqual(Vector2.zero, content.anchoredPosition);
                Assert.AreEqual(TMP_InputField.LineType.SingleLine,input.lineType);
                Assert.AreEqual(12,input.characterLimit);
                Assert.IsTrue(overlay.GetComponentsInChildren<Image>(true).Single(i => i.name == "BG_Scrim").raycastTarget);
                foreach(var image in overlay.GetComponentsInChildren<Image>(true).Where(i=>i.name=="Card"||i.name=="Avatar"||i.name=="Input"||i.name=="Submit")) Assert.IsNotNull(image.sprite);
                typeof(NicknameSetupView).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                view.Bind(flow);
                flow.Begin(true);
                Assert.IsFalse(overlay.activeSelf, "Do not flash the nickname form while checking an existing account.");
                backend.ReadReply(new InitialNicknameResult());
                Assert.IsTrue(overlay.activeSelf); Assert.IsFalse(submit.interactable);
                input.text="냥냥"; Assert.IsTrue(submit.interactable);
                submit.onClick.Invoke(); Assert.AreEqual(1,backend.Writes); Assert.IsFalse(input.interactable);
                backend.SaveReply(new InitialNicknameResult { Failure=NicknameFailure.Rejected });
                Assert.AreEqual("냥냥",input.text); Assert.IsTrue(submit.interactable); Assert.IsTrue(overlay.activeSelf);
                submit.onClick.Invoke(); backend.SaveReply(new InitialNicknameResult { NicknameSetupComplete=true,Nickname="확정이름" });
                Assert.IsFalse(overlay.activeSelf); Assert.AreEqual("확정이름",cache);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
