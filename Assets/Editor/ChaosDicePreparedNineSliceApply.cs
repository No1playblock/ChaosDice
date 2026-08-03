using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.EditorTools
{
    /// <summary>
    /// Applies the pre-rendered, target-resolution UI sprites from the 9-sliced folders.
    /// These PNGs already contain the resized nine-slice result, so the UGUI Image must
    /// render them as Simple rather than applying a second nine-slice operation.
    /// </summary>
    internal static class ChaosDicePreparedNineSliceApply
    {
        private const string MenuPath = "Tools/ChaosDice/준비된 9-Sliced 에셋 적용";

        private sealed class Binding
        {
            internal readonly string TargetPath;
            internal readonly string AssetPath;

            internal Binding(string targetPath, string assetPath)
            {
                TargetPath = targetPath;
                AssetPath = assetPath;
            }
        }

        private static readonly Binding[] Bindings =
        {
            // MainLobby
            Bind("Root/MainLobby/NavBottomBar", Main("bottom_nav_main_selected_1040x250.png")),
            Bind("Root/MainLobby/TopResourceBar/SilverBellResourceSlot", Main("currency_chip_9slice_311x103.png")),
            Bind("Root/MainLobby/CharacterSelector/CharacterInfo", Main("commander_info_panel_9slice_537x263.png")),
            Bind("Root/MainLobby/StartArea/START RUN", Main("button_start_9slice_835x226.png")),
            Bind("Root/MainLobby/LobbyProfile/Image", Main("currency_chip_9slice_335x100.png")),
            Bind("Root/MainLobby/CharacterSelector/CharacterInfo/CharacterStyleBadge", Main("commander_style_badge_9slice_191x50.png")),

            // Leaderboard
            Bind("Root/Leaderboard/ADD FRIEND", Leaderboard("header_button_9slice_205x77.png")),
            Bind("Root/Leaderboard/REQUESTS", Leaderboard("header_button_9slice_205x77.png")),
            Bind("Root/Leaderboard/MyRankRow", Leaderboard("row_self_sticky_9slice_899x190.png")),
            Bind("Root/Leaderboard/NavBottomBar", Main("bottom_nav_ranking_selected_1040x250.png")),
            Bind("Root/Leaderboard/LeaderboardList/Viewport/Content/RankRowTemplate", Leaderboard("row_rank_1_9slice_876x180.png")),
            Bind("Root/Leaderboard/LeaderboardList/Viewport/Content/Rank1", Leaderboard("row_rank_1_9slice_876x153.png")),
            Bind("Root/Leaderboard/LeaderboardList/Viewport/Content/Rank2", Leaderboard("row_rank_1_9slice_876x153.png")),
            Bind("Root/Leaderboard/LeaderboardList/Viewport/Content/Rank3", Leaderboard("row_rank_1_9slice_876x153.png")),
            Bind("Root/Leaderboard/LeaderboardList/Viewport/Content/Rank4", Leaderboard("row_rank_1_9slice_876x153.png")),
            Bind("Root/Leaderboard/LeaderboardList/Viewport/Content/Rank5", Leaderboard("row_rank_1_9slice_876x153.png")),

            // InGameProfileOverlay / RunInfo
            Bind("Root/InGameProfileOverlay/RunInfoSheet", RunInfo("panel_sheet_9slice_1080x1510.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/RUN INFO COMMANDER", RunInfo("tab_normal_9slice_292x105.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/RUN INFO HANDS", RunInfo("tab_normal_9slice_292x105.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot0", RunInfo("info_card_9slice_850x215.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot1", RunInfo("info_card_9slice_850x215.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot2", RunInfo("info_card_9slice_850x215.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot3", RunInfo("info_card_9slice_850x215.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/CommanderContent/CommanderStyle", RunInfo("tab_normal_9slice_267x64.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/CommanderContent/PassiveBlock", RunInfo("info_card_9slice_850x218.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/CommanderContent/UltimateBlock", RunInfo("info_card_9slice_850x302.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/LifetimeSummary", RunInfo("info_card_9slice_900x1090.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/CommanderContent/UltimateBlock/ChargeHint", RunInfo("info_card_9slice_320x46.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/CommanderContent/UltimateBlock/ProgressEmpty", RunInfo("progress_track_9slice_504x71.png")),

            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot0/RarityChip", RunInfo("info_card_9slice_112x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot1/RarityChip", RunInfo("info_card_9slice_112x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot2/RarityChip", RunInfo("info_card_9slice_112x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot3/RarityChip", RunInfo("info_card_9slice_112x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot0/BranchChip", RunInfo("info_card_9slice_132x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot1/BranchChip", RunInfo("info_card_9slice_132x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot2/BranchChip", RunInfo("info_card_9slice_132x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot3/BranchChip", RunInfo("info_card_9slice_132x44.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot0/NextWaveChip", RunInfo("info_card_9slice_190x48.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot1/NextWaveChip", RunInfo("info_card_9slice_190x48.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot2/NextWaveChip", RunInfo("info_card_9slice_190x48.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/AugmentContent/AugmentSlot3/NextWaveChip", RunInfo("info_card_9slice_190x48.png")),

            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow0/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow1/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow2/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow3/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow4/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow5/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow6/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/HandRow7/BarFill", HandHistory("chart_bar_fill_tintable_9slice_96x32.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/LifetimeSummary/LifetimeCardYacht", RunInfo("info_card_9slice_276x150.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/LifetimeSummary/LifetimeCardHighest", RunInfo("info_card_9slice_276x150.png")),
            Bind("Root/InGameProfileOverlay/RunInfoSheet/HandRecordContent/LifetimeSummary/LifetimeCardTotal", RunInfo("info_card_9slice_276x150.png")),

            // SettingsOverlay
            Bind("Root/SettingsOverlay/Header", Settings("header_bar_9slice_1080x150.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/AudioCard", Settings("panel_section_9slice_960x312.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/GameplayCard", Settings("panel_section_9slice_960x342.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/AccountCard", Settings("panel_section_9slice_960x510.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/DataResetPanel", Settings("panel_section_9slice_960x230.png")),
            Bind("Root/SettingsOverlay/SettingsResetConfirmation/Panel/SETTINGS_RESET_CANCEL", Settings("button_neutral_9slice_300x82.png")),
            Bind("Root/SettingsOverlay/SettingsResetConfirmation/Panel/SETTINGS_RESET_CONFIRM", Settings("button_danger_9slice_300x82.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/AccountCard/SETTINGS_LOGOUT", Settings("button_neutral_9slice_886x77.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/DataResetPanel/SETTINGS_RESET", Settings("button_danger_9slice_900x72.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/AudioCard/BGMPanel/SettingsBgmSlider/Background", Settings("slider_track_empty_9slice_480x42.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/AudioCard/SFXPanel/SettingsSfxSlider/Background", Settings("slider_track_empty_9slice_480x42.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/GameplayCard/BattleSpeedPanel/SpeedTabsLayout/SpeedTabsBackground", Settings("segment_speed_1x_selected_9slice_531x62.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/AudioCard/BGMPanel/SettingsBgmSlider/Fill Area/Fill", Settings("slider_track_fill_9slice_384x42.png")),
            Bind("Root/SettingsOverlay/SettingsBodyScroll/Content/AudioCard/SFXPanel/SettingsSfxSlider/Fill Area/Fill", Settings("slider_track_fill_9slice_480x42.png")),
        };

        private static readonly string[] ImportedFolders =
        {
            "Assets/Art/UIAssets/Main/9-sliced",
            "Assets/Art/UIAssets/LeaderBoards/9-sliced",
            "Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/9-sliced",
            "Assets/Art/UIAssets/InGameProfileOverlay/HandHistory/9-sliced",
            "Assets/Art/UIAssets/SettingsOverlay/9-sliced",
        };

        [MenuItem(MenuPath)]
        private static void ApplyFromMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("준비된 9-Sliced 에셋은 Edit Mode에서만 적용할 수 있습니다.");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureImportedTextures();

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("적용할 활성 씬이 없습니다.");
                return;
            }

            var canvas = FindCanvas(scene);
            if (canvas == null)
            {
                Debug.LogError("활성 씬에서 ChaosDiceCanvas를 찾지 못했습니다.");
                return;
            }

            var missingTargets = new List<string>();
            var missingSprites = new List<string>();
            var applied = 0;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply prepared 9-sliced sprites");
            var undoGroup = Undo.GetCurrentGroup();

            foreach (var binding in Bindings)
            {
                var target = canvas.transform.Find(binding.TargetPath);
                if (target == null)
                {
                    missingTargets.Add(binding.TargetPath);
                    continue;
                }

                var image = target.GetComponent<Image>();
                if (image == null)
                {
                    missingTargets.Add(binding.TargetPath + " (Image 없음)");
                    continue;
                }

                var sprite = LoadSprite(binding.AssetPath);
                if (sprite == null)
                {
                    missingSprites.Add(binding.AssetPath);
                    continue;
                }

                Undo.RecordObject(image, "Apply prepared 9-sliced sprite");
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                EditorUtility.SetDirty(image);
                applied++;
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);

            if (missingTargets.Count > 0 || missingSprites.Count > 0)
            {
                Debug.LogError(
                    $"준비된 9-Sliced 에셋 적용 불완전 — 적용 {applied}/{Bindings.Length}, " +
                    $"대상 누락 {missingTargets.Count}, Sprite 누락 {missingSprites.Count}\n" +
                    FormatMissing("대상", missingTargets) +
                    FormatMissing("Sprite", missingSprites));
                return;
            }

            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("9-Sliced 에셋은 적용했지만 활성 씬 저장에 실패했습니다.");
                return;
            }

            Debug.Log(
                $"준비된 9-Sliced 에셋 적용 완료 — Image {applied}개, PNG {Bindings.Select(binding => binding.AssetPath).Distinct().Count()}개, " +
                $"씬 저장: {scene.path}");
        }

        private static void ConfigureImportedTextures()
        {
            var assetPaths = Bindings
                .Select(binding => binding.AssetPath)
                .Concat(ImportedFolders.SelectMany(folder =>
                    AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                        .Select(AssetDatabase.GUIDToAssetPath)))
                .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .ToArray();

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var assetPath in assetPaths)
                {
                    if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
                    {
                        continue;
                    }

                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize = 2048;
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        private static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath) ??
                   AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
        }

        private static Canvas FindCanvas(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var canvases = root.GetComponentsInChildren<Canvas>(true);
                var canvas = canvases.FirstOrDefault(candidate => candidate.name == "ChaosDiceCanvas");
                if (canvas != null)
                {
                    return canvas;
                }
            }

            return null;
        }

        private static string FormatMissing(string label, IReadOnlyCollection<string> values)
        {
            return values.Count == 0 ? string.Empty : $"{label}: {string.Join(", ", values)}\n";
        }

        private static Binding Bind(string targetPath, string assetPath) => new Binding(targetPath, assetPath);

        private static string Main(string fileName) =>
            $"Assets/Art/UIAssets/Main/9-sliced/{fileName}";

        private static string Leaderboard(string fileName) =>
            $"Assets/Art/UIAssets/LeaderBoards/9-sliced/{fileName}";

        private static string RunInfo(string fileName) =>
            $"Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/9-sliced/{fileName}";

        private static string HandHistory(string fileName) =>
            $"Assets/Art/UIAssets/InGameProfileOverlay/HandHistory/9-sliced/{fileName}";

        private static string Settings(string fileName) =>
            $"Assets/Art/UIAssets/SettingsOverlay/9-sliced/{fileName}";
    }
}
