using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.EditorTools
{
    /// <summary>
    /// Applies target-resolution, pre-rendered nine-slice PNGs only to
    /// CommanderUpgrade/CommanderDetailUpgradeOverlay.
    /// </summary>
    internal static class ChaosDiceCommanderDetailPreparedNineSliceApply
    {
        private const string MenuPath = "Tools/ChaosDice/Commander Detail 준비된 9-Sliced 에셋 적용";
        private const string OverlayPath = "Root/CommanderUpgrade/CommanderDetailUpgradeOverlay";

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
            Bind("DetailUpgradeModal", Upgrade("panel_commander_card_9slice_1000x1750.png")),
            Bind("DetailUpgradeModal/MasteryInfo", Detail("panel_mastery_pill_9slice_326x87.png")),
            Bind("DetailUpgradeModal/TrackTabs/PASSIVE TAB", Detail("tab_passive_selected_9slice_427x158.png")),
            Bind("DetailUpgradeModal/TrackTabs/PASSIVE TAB/UpgradeBadge", Detail("badge_upgrade_alert_9slice_123x52.png")),
            Bind("DetailUpgradeModal/TrackTabs/ULTIMATE TAB", Detail("tab_passive_selected_9slice_427x158.png")),
            Bind("DetailUpgradeModal/TrackTabs/ULTIMATE TAB/UpgradeBadge", Detail("badge_upgrade_alert_9slice_123x52.png")),
            Bind("DetailUpgradeModal/TrackInfo/ChargeBadge", Detail("panel_mastery_pill_9slice_560x56.png")),
            Bind("DetailUpgradeModal/BranchCardA", Detail("panel_upgrade_row_9slice_880x200.png")),
            Bind("DetailUpgradeModal/BranchCardA/UPGRADE", Detail("button_upgrade_v2_9slice_207x140.png")),
            Bind("DetailUpgradeModal/BranchCardB", Detail("panel_upgrade_row_9slice_880x200.png")),
            Bind("DetailUpgradeModal/BranchCardB/UPGRADE", Detail("button_upgrade_v2_9slice_207x140.png")),
            Bind("DetailUpgradeModal/BranchCardC", Detail("panel_upgrade_row_9slice_880x200.png")),
            Bind("DetailUpgradeModal/BranchCardC/UPGRADE", Detail("button_upgrade_v2_9slice_207x140.png")),
            Bind("DetailUpgradeModal/TRACK RESET", Detail("button_reset_9slice_650x100.png")),
            Bind("DetailUpgradeModal/TrackResetConfirmation/Panel", Detail("panel_screen_9slice_760x410.png")),
            Bind("DetailUpgradeModal/TrackResetConfirmation/Panel/CANCEL", Detail("button_reset_9slice_280x82.png")),
            Bind("DetailUpgradeModal/TrackResetConfirmation/Panel/CONFIRM", Detail("button_upgrade_v2_9slice_280x82.png")),
        };

        [MenuItem(MenuPath)]
        private static void ApplyFromMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Commander Detail 9-Sliced 에셋은 Edit Mode에서만 적용할 수 있습니다.");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureImportedTextures();

            var scene = EditorSceneManager.GetActiveScene();
            var canvas = FindCanvas(scene);
            var overlay = canvas != null ? canvas.transform.Find(OverlayPath) : null;
            if (overlay == null)
            {
                Debug.LogError($"대상 UGUI 루트를 찾지 못했습니다: {OverlayPath}");
                return;
            }

            var missingTargets = new List<string>();
            var missingSprites = new List<string>();
            var sizeMismatches = new List<string>();
            var applied = 0;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply Commander Detail prepared 9-sliced sprites");
            var undoGroup = Undo.GetCurrentGroup();
            Undo.RegisterFullObjectHierarchyUndo(overlay.gameObject, "Apply Commander Detail prepared 9-sliced sprites");

            foreach (var binding in Bindings)
            {
                var target = overlay.Find(binding.TargetPath);
                var image = target != null ? target.GetComponent<Image>() : null;
                if (image == null)
                {
                    missingTargets.Add(binding.TargetPath);
                    continue;
                }

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(binding.AssetPath) ??
                             AssetDatabase.LoadAllAssetsAtPath(binding.AssetPath).OfType<Sprite>().FirstOrDefault();
                if (sprite == null)
                {
                    missingSprites.Add(binding.AssetPath);
                    continue;
                }

                if (target is RectTransform rect)
                {
                    var rectSize = rect.rect.size;
                    var spriteSize = sprite.rect.size;
                    if (Mathf.Abs(rectSize.x - spriteSize.x) > 1f || Mathf.Abs(rectSize.y - spriteSize.y) > 1f)
                    {
                        sizeMismatches.Add($"{binding.TargetPath}: Rect {rectSize:F2}, Sprite {spriteSize:F2}");
                    }
                }

                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                EditorUtility.SetDirty(image);
                applied++;
            }

            Undo.CollapseUndoOperations(undoGroup);

            if (missingTargets.Count > 0 || missingSprites.Count > 0 || sizeMismatches.Count > 0)
            {
                Debug.LogError(
                    $"Commander Detail 9-Sliced 적용 불완전 — 적용 {applied}/{Bindings.Length}, " +
                    $"대상 누락 {missingTargets.Count}, Sprite 누락 {missingSprites.Count}, 크기 불일치 {sizeMismatches.Count}\n" +
                    Format("대상", missingTargets) + Format("Sprite", missingSprites) + Format("크기", sizeMismatches));
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("Commander Detail 9-Sliced 에셋은 적용했지만 활성 씬 저장에 실패했습니다.");
                return;
            }

            Debug.Log(
                $"Commander Detail 준비된 9-Sliced 적용 완료 — Image {applied}개, " +
                $"PNG {Bindings.Select(binding => binding.AssetPath).Distinct().Count()}개, 대상 루트 {OverlayPath}, 씬 저장 {scene.path}");
        }

        private static void ConfigureImportedTextures()
        {
            foreach (var assetPath in Bindings.Select(binding => binding.AssetPath).Distinct())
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

                if (AssetDatabase.WriteImportSettingsIfDirty(assetPath))
                {
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                }
            }
        }

        private static Canvas FindCanvas(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return null;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                var canvas = root.GetComponentsInChildren<Canvas>(true)
                    .FirstOrDefault(candidate => candidate.name == "ChaosDiceCanvas");
                if (canvas != null)
                {
                    return canvas;
                }
            }

            return null;
        }

        private static string Format(string label, IReadOnlyCollection<string> values) =>
            values.Count == 0 ? string.Empty : $"{label}: {string.Join(", ", values)}\n";

        private static Binding Bind(string targetPath, string assetPath) => new Binding(targetPath, assetPath);

        private static string Upgrade(string fileName) =>
            $"Assets/Art/UIAssets/CommanderUpgrade/9-sliced/{fileName}";

        private static string Detail(string fileName) =>
            $"Assets/Art/UIAssets/CommanderOverlayV2/9-sliced/{fileName}";
    }
}
