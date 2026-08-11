using System.Reflection;
using ChaosDice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChaosDice.EditorTools
{
    internal static class TowerUpgradeUiSpecApply
    {
        private const string MenuPath = "Tools/ChaosDice/Tower Upgrade UI 적용 (씬)";

        [MenuItem(MenuPath)]
        private static void ApplyFromMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlaying)
            {
                Debug.LogWarning("Tower Upgrade UI 적용은 로드된 씬의 Edit Mode에서만 실행할 수 있습니다.");
                return;
            }

            var runtime = FindRuntime(scene);
            if (runtime == null)
            {
                Debug.LogWarning("현재 씬에서 ChaosDiceRuntimeUI를 찾을 수 없습니다.");
                return;
            }

            var method = typeof(ChaosDiceRuntimeUI).GetMethod(
                "RetrofitTowerUpgradeOverlayForEditor",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
            {
                Debug.LogError("TowerUpgradeOverlay 리트로핏 진입점을 찾을 수 없습니다.");
                return;
            }

            var canvas = runtime.GetComponentInChildren<Canvas>(true);
            if (canvas == null)
            {
                Debug.LogError("ChaosDiceCanvas를 찾을 수 없습니다.");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, "Apply Tower Upgrade UI");
            method.Invoke(runtime, null);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("TowerUpgradeOverlay 리트로핏 적용 완료");
        }

        [MenuItem("Tools/ChaosDice/Tower Upgrade 지시서 검증")]
        private static void ValidateDirective()
        {
            var tests = new ChaosDice.Tests.TowerUpgradeUxDirectiveTests();
            tests.T1_ZeroUpgradeAxesUseDefinitionValues();
            tests.T2_FactionAxisLabelsAreDistinct();
            tests.T3_StackedCriticalMatchesF8Average(0.10f, 10f, 1.90f, 0.05f);
            tests.T3_StackedCriticalMatchesF8Average(1.11f, 10f, 19.60f, 0.50f);
            tests.T4_PierceCountGrowsWithoutSingleTargetRehits();
            tests.T5_WitchDurationIncreasesConcurrentFieldsWithoutCap();
            var hierarchyTest = tests.GetType().GetMethod("T6_T7_T9_T10_RetrofitBuildsCurrentQuotingHierarchy")
                                ?? tests.GetType().GetMethod("T6_T7_T9_T10_RetrofitBuildsGuardedSixCellHierarchy");
            if (hierarchyTest == null)
            {
                throw new System.MissingMethodException("Tower upgrade hierarchy directive test was not found.");
            }

            hierarchyTest.Invoke(tests, null);
            tests.T6b_RevisedPriceCurveKeepsOverflowGuard();
            tests.T8_CardCopyUsesOnlyFixedPercentVocabulary();
            Debug.Log("Tower Upgrade 지시서 T1~T10 검증 통과");
        }

        [MenuItem("Tools/ChaosDice/Tower Upgrade Branch Presenting 검증")]
        private static void ValidateBranchPresentingDirective()
        {
            var tests = new ChaosDice.Tests.TowerUpgradeUxDirectiveTests();
            tests.B_T1_BranchAndPresentingRootsUse1232Height();
            tests.B_T2_BranchCardsRemainWholeCardButtons();
            tests.B_T3_SelectBarsAreRemovedAndBranchCardsUseUpgradeCardCommand();
            tests.B_T4_PresentingCardsRemainWholeCardButtons();
            tests.B_T5_TradeoffSlashAndLossMinusAreRemoved();
            tests.B_T6_EachPresentingCardHasDivider();
            tests.B_T7_EachPresentingCardHasPurePairAndLossIllustrations();
            tests.B_T8_GainValueRowUsesFourStableCells();
            tests.B_T9_DescriptionAndGainValueUseSameTypographyTier();
            tests.B_T10_StateTierBadgesHaveNoChipBackground();
            tests.B_T11_SecondRetrofitDoesNotRewriteBranchCardTransform();
            tests.B_T12_RankCountsGainPicksOnlyAndUsesUnambiguousCopy();
            Debug.Log("Tower Upgrade B-T1~B-T12 검증 통과");
        }



        private static ChaosDiceRuntimeUI FindRuntime(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var runtime = roots[i].GetComponentInChildren<ChaosDiceRuntimeUI>(true);
                if (runtime != null) return runtime;
            }
            return null;
        }
    }
}