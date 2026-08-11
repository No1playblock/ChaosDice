using System;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CommanderDatabaseColumnRemovalTests
    {
        private const string CsvRelativePath = "StreamingAssets/Balance/commander_database.csv";

        [Test]
        public void R1_CommanderDatabaseCsv_LoadsAllSixRows()
        {
            var commanders = ParseCommanderCsv();

            Assert.That(commanders, Is.Not.Null);
            Assert.That(commanders.Length, Is.EqualTo(6));
        }

        [Test]
        public void R2_RemainingAbilityColumnsStayAligned()
        {
            var commanders = ParseCommanderCsv();

            Assert.That(commanders.Length, Is.EqualTo(6));
            foreach (var commander in commanders)
            {
                Assert.That(commander, Is.Not.Null);
                Assert.That(commander.PassiveName, Is.Not.Null.And.Not.Empty, commander.Id);
                Assert.That(commander.UltimateName, Is.Not.Null.And.Not.Empty, commander.Id);
                Assert.That(commander.UltimateDescription, Is.Not.Null.And.Not.Empty, commander.Id);
            }
        }

        private static CommanderProfile[] ParseCommanderCsv()
        {
            var path = Path.Combine(Application.dataPath, CsvRelativePath);
            var csv = File.ReadAllText(path, Encoding.UTF8);

            var parserType = typeof(CommanderProfile).Assembly.GetType(
                "ChaosDice.CommanderDatabaseCsv",
                throwOnError: true);
            var parse = parserType.GetMethod(
                "ParseOrDefault",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(parse, Is.Not.Null);

            return (CommanderProfile[])parse.Invoke(
                null,
                new object[] { csv, Array.Empty<CommanderProfile>() });
        }
    }
}
