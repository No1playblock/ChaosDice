using NUnit.Framework;

namespace ChaosDice.Tests
{
    // ActionBar tests compile in their own asmdef, so they need the shared source reader in this assembly too.
    internal static class TestSourceReader
    {
        private const string CoreDir = "Assets/Scripts/ChaosDice/Core/";

        internal static string CombatSources() =>
            Read("WaveSystem.cs") + "\n" + Read("TowerCombat.cs");

        internal static string CommanderRuleSources() =>
            Read("CommanderAbilitySystem.cs") + "\n" + Read("RuleTypes.cs") + "\n" + Read("RuleDraftSystem.cs");

        internal static string EconomySources() =>
            Read("EconomySystem.cs") + "\n" + Read("BaseHPSystem.cs") + "\n"
            + Read("ScoreSystem.cs") + "\n" + Read("MetaProgressionManager.cs");

        private static string Read(string file)
        {
            var path = System.IO.Path.Combine(CoreDir, file);
            Assert.That(System.IO.File.Exists(path), Is.True, $"소스 파일 없음: {path}");
            return System.IO.File.ReadAllText(path);
        }
    }
}
