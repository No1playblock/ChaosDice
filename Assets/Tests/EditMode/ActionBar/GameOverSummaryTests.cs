using System;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class GameOverSummaryTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void PlayRecordChange_RefreshesGameOverSummary()
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod("GetRefreshAreas", BindingFlags.Static | BindingFlags.NonPublic);
            var areas = method.Invoke(null, new object[] { GameSnapshotChange.PlayRecord });
            var gameOver = (Enum)Enum.Parse(areas.GetType(), "GameOver");
            Assert.That(((Enum)areas).HasFlag(gameOver), Is.True,
                "A settlement must invalidate the run summary even without a score change.");
        }

        [Test]
        public void GameOverEntry_RebindsSummaryAndDisplaysCurrentRunInsteadOfSamples()
        {
            var root = new GameObject("GameOverSummaryTest");
            root.SetActive(false);
            try
            {
                var score = root.AddComponent<ScoreSystem>();
                var record = root.AddComponent<PlayRecordSystem>();
                var manager = root.AddComponent<GameLoopManager>();
                var ui = root.AddComponent<ChaosDiceRuntimeUI>();
                Set(manager, "score", score);
                Set(manager, "playRecord", record);
                Set(ui, "manager", manager);
                var panel = Child(root, "GameOver");
                Set(ui, "gameOverPanel", panel);
                // An unrelated same-name row must never receive the run summary data.
                var decoy = Value(Child(panel, "Dice"), "20회");
                var summary = Child(Child(panel, "RunSummary"), "RunSummaryPanel");
                var kills = Value(Child(summary, "Kills"), "156");
                var gambles = Value(Child(summary, "Dice"), "28회");
                var time = Value(Child(summary, "Time"), "4:12");
                Set(score, "frozenElapsedSeconds", 65.9f);
                Set(score, "runActive", false);
                var log = (RunHandLog)Get(record, "runLog");
                log.TotalGambles = 1;

                Invoke(ui, "HandleStateChanged", GameState.GameOver);

                Assert.That(kills.text, Is.EqualTo("0"));
                Assert.That(gambles.text, Is.EqualTo("1회"));
                Assert.That(time.text, Is.EqualTo("1:05"));
                Assert.That(decoy.text, Is.EqualTo("20회"));
                Invoke(ui, "RefreshGameOver");
                Assert.That(time.text, Is.EqualTo("1:05"), "Final time stays frozen while results are open.");

                // The next run must display its own values, including zero gambles.
                log.TotalGambles = 0;
                Set(score, "frozenElapsedSeconds", 2f);
                Invoke(ui, "HandleStateChanged", GameState.GameOver);
                Assert.That(gambles.text, Is.EqualTo("0회"));
                Assert.That(time.text, Is.EqualTo("0:02"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject Child(GameObject parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static TextMeshProUGUI Value(GameObject row, string sample)
        {
            var label = Child(Child(row, "Value"), "Label").AddComponent<TextMeshProUGUI>();
            label.text = sample;
            return label;
        }

        private static object Get(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
        private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
        private static void Invoke(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    }
}
