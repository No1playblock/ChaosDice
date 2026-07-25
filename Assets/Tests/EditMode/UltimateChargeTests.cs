using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class UltimateChargeTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void U1_OnGambleResolvedSevenTimesIsNotReadyAndEightTimesIsReady()
        {
            var go = new GameObject("UltimateChargeTests_U1");
            try
            {
                var ability = CreateAbility(go);
                ResolveGambles(ability, CommanderAbilitySystem.UltimateChargeMax - 1);

                Assert.That(ability.UltimateChargeValue, Is.EqualTo(7f));
                Assert.That(ability.IsUltimateReady, Is.False);

                ResolveGambles(ability, 1);

                Assert.That(ability.UltimateChargeValue, Is.EqualTo(CommanderAbilitySystem.UltimateChargeMax));
                Assert.That(ability.IsUltimateReady, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void U2_ChargeClampsAtUltimateChargeMax()
        {
            var go = new GameObject("UltimateChargeTests_U2");
            try
            {
                var ability = CreateAbility(go);
                ResolveGambles(ability, 12);

                Assert.That(ability.UltimateChargeValue, Is.EqualTo(CommanderAbilitySystem.UltimateChargeMax));
                Assert.That(ability.UltimateChargeValue, Is.LessThanOrEqualTo(CommanderAbilitySystem.UltimateChargeMax));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void U3_ActivationWithoutRefundBranchClearsCharge()
        {
            var go = new GameObject("UltimateChargeTests_U3");
            try
            {
                var ability = CreateAbility(go);
                ResolveGambles(ability, CommanderAbilitySystem.UltimateChargeMax);
                Assert.That(ability.IsUltimateReady, Is.True);

                Assert.That(ability.ActivateUltimate(null, null), Is.True);

                Assert.That(ability.UltimateChargeValue, Is.Zero);
                Assert.That(ability.IsUltimateReady, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void U4_AllCsvChargeDescriptionsMatchUltimateChargeMax()
        {
            var csvPath = Path.Combine(
                Application.dataPath,
                "StreamingAssets",
                "Balance",
                "commander_database.csv");
            var csvText = File.ReadAllText(csvPath, Encoding.UTF8);
            var defaults = ChaosDiceDefaults.CreateCommanders();
            var parse = typeof(CommanderDatabaseCsv).GetMethod("ParseOrDefault", PrivateStatic);
            Assert.That(parse, Is.Not.Null);

            var commanders = (CommanderProfile[])parse.Invoke(null, new object[] { csvText, defaults });
            Assert.That(commanders, Has.Length.EqualTo(6));

            var chargePattern = new Regex(@"도박을\s*(\d+)번\s*정산", RegexOptions.CultureInvariant);
            for (var i = 0; i < commanders.Length; i++)
            {
                var match = chargePattern.Match(commanders[i].UltimateChargeDescription ?? string.Empty);
                Assert.That(match.Success, Is.True, commanders[i].Id + " charge description");
                Assert.That(
                    int.Parse(match.Groups[1].Value),
                    Is.EqualTo(CommanderAbilitySystem.UltimateChargeMax),
                    commanders[i].Id + " charge description");
            }
        }

        private static CommanderAbilitySystem CreateAbility(GameObject go)
        {
            var ability = go.AddComponent<CommanderAbilitySystem>();
            ability.Configure(ChaosDiceDefaults.CreateCommanders()[0]);
            return ability;
        }

        private static void ResolveGambles(CommanderAbilitySystem ability, int count)
        {
            var handleGambleResolved = typeof(CommanderAbilitySystem).GetMethod("HandleGambleResolved", PrivateInstance);
            Assert.That(handleGambleResolved, Is.Not.Null);
            for (var i = 0; i < count; i++)
            {
                handleGambleResolved.Invoke(
                    ability,
                    new object[] { YahtzeeRank.OnePair, 10, 1, false });
            }
        }
    }
}
