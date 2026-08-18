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
        public void FirstStageRename_KeepsOnlyTheTwoIntentionalFoxReferences()
        {
            var source = File.ReadAllText("Assets/Scripts/ChaosDice/Core/WaveAndCombat.cs");
            StringAssert.Contains("private Sprite[] coyoteWalkSprites", source);
            StringAssert.Contains("return coyoteWalkSprites;", source);
            StringAssert.Contains("TODO(coyote-art)", source);
            StringAssert.Contains("LoadEnemyWalkSprites(ref coyoteWalkSprites, \"fox\")", source);
            StringAssert.DoesNotContain("foxWalkSprites", source);
            Assert.That(Regex.Matches(source, "fox").Count, Is.EqualTo(2));

            for (var i = 1; i <= 8; i++)
            {
                var path = "EnemyWalk/fox/enemy_fox_walk_f" + i.ToString("00");
                Assert.That(Resources.Load<Sprite>(path), Is.Not.Null, path);
            }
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
    }
}
