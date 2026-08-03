using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class LeaderboardRankRowTemplateTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void RankRowsCloneCurrentRankOneWithoutRecreatingCanvas()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var runtime = UnityEngine.Object.FindFirstObjectByType<ChaosDiceRuntimeUI>(FindObjectsInactive.Include);
            Assert.That(runtime, Is.Not.Null);
            var canvas = runtime.transform.Find("ChaosDiceCanvas");
            var sourceContent = runtime.transform.Find("ChaosDiceCanvas/Root/Leaderboard/LeaderboardList/Viewport/Content");
            Assert.That(canvas, Is.Not.Null);
            Assert.That(sourceContent, Is.Not.Null);

            var temporaryRoot = new GameObject("LeaderboardRankRowTemplateTestRoot");
            var synchronizedField = typeof(ChaosDiceRuntimeUI).GetField(
                "leaderboardRowsSynchronizedToTemplate",
                PrivateInstance);
            var synchronizeMethod = typeof(ChaosDiceRuntimeUI).GetMethod(
                "SynchronizeLeaderboardRowsFromTemplate",
                PrivateInstance);
            Assert.That(synchronizedField, Is.Not.Null);
            Assert.That(synchronizeMethod, Is.Not.Null);
            var previousSynchronized = (bool)synchronizedField.GetValue(runtime);

            try
            {
                var content = UnityEngine.Object.Instantiate(sourceContent.gameObject, temporaryRoot.transform, false).transform;
                var originalRankOne = content.Find("Rank1");
                Assert.That(originalRankOne, Is.Not.Null);
                var originalRankOneId = originalRankOne.GetInstanceID();
                synchronizedField.SetValue(runtime, false);
                synchronizeMethod.Invoke(runtime, new object[] { content });

                var template = content.Find("RankRowTemplate");
                Assert.That(template, Is.Not.Null);
                Assert.That(template.gameObject.activeSelf, Is.False);
                var rankOne = content.Find("Rank1");
                Assert.That(rankOne, Is.Not.Null);
                Assert.That(rankOne.GetInstanceID(), Is.EqualTo(originalRankOneId), "Rank1 must remain user-authored");
                var rankOneRect = rankOne.GetComponent<RectTransform>();
                var rankOneImage = rankOne.GetComponent<Image>();
                Assert.That(rankOneRect, Is.Not.Null);
                Assert.That(rankOneImage, Is.Not.Null);
                const float expectedGap = 8f;
                var expectedStep = rankOneRect.sizeDelta.y + expectedGap;

                for (var rank = 2; rank <= 5; rank++)
                {
                    var row = content.Find("Rank" + rank);
                    Assert.That(row, Is.Not.Null, "Rank" + rank);
                    Assert.That(row.gameObject.activeSelf, Is.True, "Rank" + rank);
                    var rowRect = row.GetComponent<RectTransform>();
                    var rowImage = row.GetComponent<Image>();
                    Assert.That(rowRect.sizeDelta, Is.EqualTo(rankOneRect.sizeDelta), "Rank" + rank + " size");
                    Assert.That(rowRect.anchorMin, Is.EqualTo(rankOneRect.anchorMin), "Rank" + rank + " anchorMin");
                    Assert.That(rowRect.anchorMax, Is.EqualTo(rankOneRect.anchorMax), "Rank" + rank + " anchorMax");
                    Assert.That(rowRect.pivot, Is.EqualTo(rankOneRect.pivot), "Rank" + rank + " pivot");
                    Assert.That(rowRect.anchoredPosition.y, Is.EqualTo(rankOneRect.anchoredPosition.y - expectedStep * (rank - 1)), "Rank" + rank + " spacing");
                    Assert.That(rowImage.sprite, Is.SameAs(rankOneImage.sprite), "Rank" + rank + " background");
                    AssertSourceChildGeometry(rankOne, row, rank);
                }

                Assert.That(runtime.transform.Find("ChaosDiceCanvas"), Is.SameAs(canvas));
            }
            finally
            {
                synchronizedField.SetValue(runtime, previousSynchronized);
                UnityEngine.Object.DestroyImmediate(temporaryRoot);
            }
        }

        private static void AssertSourceChildGeometry(Transform sourceRoot, Transform row, int rank)
        {
            foreach (var source in sourceRoot.GetComponentsInChildren<RectTransform>(true))
            {
                if (source == sourceRoot)
                {
                    continue;
                }

                var path = AnimationUtility.CalculateTransformPath(source, sourceRoot);
                var target = row.Find(path) as RectTransform;
                Assert.That(target, Is.Not.Null, "Rank" + rank + " missing " + path);
                Assert.That(target.sizeDelta, Is.EqualTo(source.sizeDelta), "Rank" + rank + " size " + path);
                Assert.That(target.anchoredPosition, Is.EqualTo(source.anchoredPosition), "Rank" + rank + " position " + path);
                Assert.That(target.anchorMin, Is.EqualTo(source.anchorMin), "Rank" + rank + " anchorMin " + path);
                Assert.That(target.anchorMax, Is.EqualTo(source.anchorMax), "Rank" + rank + " anchorMax " + path);
                Assert.That(target.pivot, Is.EqualTo(source.pivot), "Rank" + rank + " pivot " + path);
            }
        }
    }
}
