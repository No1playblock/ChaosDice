using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.IO;
using NUnit.Framework;
using UnityEngine;

[assembly: InternalsVisibleTo("ChaosDice.EditMode.UpgradeTests")]
[assembly: InternalsVisibleTo("ChaosDice.EditMode.Tests")]
[assembly: InternalsVisibleTo("ChaosDice.EditMode.ProfileTests")]

namespace ChaosDice.Tests
{
    // ActionBar tests compile in their own asmdef, so they need the shared source reader in this assembly too.
    internal static class TestSourceReader
    {
        private const string CoreDir = "Assets/Scripts/ChaosDice/Core/";
        private const string UiDir = "Scripts/ChaosDice/UI/";

        private static readonly Dictionary<string, string> UiFiles = new()
        {
            ["Root"] = "ChaosDiceRuntimeUI.cs",
            ["AvatarPicker"] = "ChaosDiceRuntimeUI.AvatarPicker.cs",
            ["CommanderUpgradeOverlayV2"] = "ChaosDiceRuntimeUI.CommanderUpgradeOverlayV2.cs",
            ["InGameProfileOverlay"] = "ChaosDiceRuntimeUI.InGameProfileOverlay.cs",
            ["MockupScreens"] = "ChaosDiceRuntimeUI.MockupScreens.cs",
            ["Leaderboard"] = "ChaosDiceRuntimeUI.Leaderboard.cs",
            ["Friend"] = "ChaosDiceRuntimeUI.Friend.cs",
            ["CommanderUpgrade"] = "ChaosDiceRuntimeUI.CommanderUpgrade.cs",
            ["ProfileMockup"] = "ChaosDiceRuntimeUI.ProfileMockup.cs",
            ["DiceGamble"] = "ChaosDiceRuntimeUI.DiceGamble.cs",
            ["EntityVisibility"] = "CombatHud.cs",
            ["IngameVisuals"] = "CombatHud.cs",
            ["LobbyNav"] = "ChaosDiceRuntimeUI.LobbyNav.cs",
            ["PauseOverlay"] = "ChaosDiceRuntimeUI.PauseOverlay.cs",
            ["RuleFeedback"] = "CombatRuleFeedback.cs",
            ["SizedScreens"] = "ChaosDiceRuntimeUI.SizedScreens.cs",
            ["SettingsScreen"] = "SettingsScreen.cs",
            ["ChuruScreen"] = "ChuruScreen.cs",
            ["TowerUpgradeOverlay"] = "ChaosDiceRuntimeUI.TowerUpgradeOverlay.cs",
            ["ScreenVfx"] = "CombatScreenVfx.cs",
            ["TowerSell"] = "ChaosDiceRuntimeUI.TowerSell.cs",
            ["TowerUpgradeAssets"] = "ChaosDiceRuntimeUI.TowerUpgradeAssets.cs",
            ["UiCommands"] = "ChaosDiceRuntimeUI.UiCommands.cs",
            ["Skin"] = "ChaosDiceUiSkin.cs",
        };

        internal static string Ui(string logicalName)
        {
            Assert.That(UiFiles.ContainsKey(logicalName), Is.True,
                $"TestSourceReader에 등록되지 않은 논리 이름: {logicalName}");
            var path = Path.Combine(Application.dataPath, UiDir + UiFiles[logicalName]);
            Assert.That(File.Exists(path), Is.True,
                $"소스 파일이 없다: {path} (파일이 옮겨졌다면 TestSourceReader.UiFiles를 갱신할 것)");
            return File.ReadAllText(path);
        }

        /// <summary>
        /// UI 계층 소스 전체를 이어붙여 돌려준다.
        /// "이 심볼은 UI 어디에도 없어야 한다"는 부정 단언 전용.
        /// 파일이 옮겨져도 단언이 무효화되지 않는다.
        /// ⚠️ 긍정 단언(Contains)에는 쓰지 말 것 — 어느 파일에든 있으면 통과해 버려 의미가 약해진다.
        /// </summary>
        internal static string AllUi() =>
            string.Join("\n", UiFiles.Keys
                .GroupBy(key => UiFiles[key])
                .Select(group => Ui(group.First())));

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
