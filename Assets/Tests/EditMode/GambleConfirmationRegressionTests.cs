using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class GambleConfirmationRegressionTests
    {
        [Test]
        public void ShowGamble_WhenLegacyResultLabelIsAbsent_DoesNotInterruptConfirmation()
        {
            var gameObject = new GameObject("GambleConfirmationRegressionUI");
            try
            {
                var ui = gameObject.AddComponent<ChaosDiceRuntimeUI>();
                var result = new GambleResult
                {
                    Dice = new[] { 1, 2, 3, 4, 5 },
                    Pattern = "Large Straight",
                    Multiplier = 2f,
                    Stake = 10,
                    Payout = 20,
                };

                var showGamble = typeof(ChaosDiceRuntimeUI).GetMethod(
                    "ShowGamble",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                Assert.That(showGamble, Is.Not.Null);
                Assert.DoesNotThrow(() => showGamble.Invoke(ui, new object[] { result }));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
