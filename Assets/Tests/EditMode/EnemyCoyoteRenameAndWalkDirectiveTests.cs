using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class EnemyCoyoteRenameAndWalkDirectiveTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void BossDisplayName_IsChaosCoyoteBoss()
        {
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/Core/EnemyDatabaseCsv.cs");
            StringAssert.Contains("return \"Chaos Coyote Boss\";", source);
            StringAssert.DoesNotContain("Chaos Fox Boss", source);
        }

        [Test]
        public void FinalEnemyWalkResources_UseSpeciesNativeFrameCounts()
        {
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/Core/WaveAndCombat.cs");
            StringAssert.Contains("private Sprite[] coyoteWalkSprites", source);
            StringAssert.Contains("return coyoteWalkSprites;", source);
            StringAssert.Contains("LoadEnemyWalkSprites(ref coyoteWalkSprites, \"coyote\", CoyoteWalkFrameCount)", source);
            StringAssert.Contains("private const int PigeonWalkFrameCount = 8;", source);
            StringAssert.Contains("private const int SquirrelWalkFrameCount = 6;", source);
            StringAssert.Contains("private const int RaccoonWalkFrameCount = 5;", source);
            StringAssert.Contains("private const int CoyoteWalkFrameCount = 8;", source);
            StringAssert.Contains("GetEnemyWalkFrameCount(definition.Archetype)", source);
            StringAssert.DoesNotContain("TODO(coyote-art)", source);
            StringAssert.DoesNotContain("foxWalkSprites", source);
            StringAssert.DoesNotContain("\"fox\"", source);

            AssertWalkFrames("pigeon", 8);
            AssertWalkFrames("squirrel", 6);
            AssertWalkFrames("raccoon", 5);
            AssertWalkFrames("coyote", 8);

            Assert.That(Directory.Exists("Assets/Resources/EnemyWalk/fox"), Is.False);
            Assert.That(Resources.Load<Sprite>("EnemyWalk/fox/enemy_fox_walk_f01"), Is.Null);
        }

        [Test]
        public void SampleScene_SerializesOnlyEmptyCoyoteWalkSlots()
        {
            var scene = File.ReadAllText("Assets/Scenes/SampleScene.unity");
            StringAssert.DoesNotContain("foxWalkSprites:", scene);
            Assert.That(Regex.Matches(scene, "coyoteWalkSprites:").Count, Is.EqualTo(1));
            Assert.That(
                Regex.IsMatch(scene, @"coyoteWalkSprites:\s*(?:\r?\n\s*- \{fileID: 0\}){8}"),
                Is.True);
        }
        private static void AssertWalkFrames(string species, int expectedCount)
        {
            for (var i = 1; i <= expectedCount; i++)
            {
                var path = $"EnemyWalk/{species}/enemy_{species}_walk_f{i:00}";
                Assert.That(Resources.Load<Sprite>(path), Is.Not.Null, path);
            }

            var firstUnexpectedPath = $"EnemyWalk/{species}/enemy_{species}_walk_f{expectedCount + 1:00}";
            Assert.That(Resources.Load<Sprite>(firstUnexpectedPath), Is.Null, firstUnexpectedPath);
        }
    }

}
