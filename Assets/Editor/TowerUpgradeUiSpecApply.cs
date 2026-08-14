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
            var tests = CreateDirectiveTests();
            InvokeTest(tests, "T1_ZeroUpgradeAxesUseDefinitionValues");
            InvokeTest(tests, "T2_FactionAxisLabelsAreDistinct");
            InvokeTest(tests, "T3_StackedCriticalMatchesF8Average", 0.10f, 10f, 1.90f, 0.05f);
            InvokeTest(tests, "T3_StackedCriticalMatchesF8Average", 1.11f, 10f, 19.60f, 0.50f);
            InvokeTest(tests, "T4_PierceCountGrowsWithoutSingleTargetRehits");
            InvokeTest(tests, "T5_WitchDurationIncreasesConcurrentFieldsWithoutCap");
            var hierarchyTest = tests.GetType().GetMethod("T6_T7_T9_T10_RetrofitBuildsCurrentQuotingHierarchy")
                                ?? tests.GetType().GetMethod("T6_T7_T9_T10_RetrofitBuildsGuardedSixCellHierarchy");
            if (hierarchyTest == null)
            {
                throw new System.MissingMethodException("Tower upgrade hierarchy directive test was not found.");
            }

            hierarchyTest.Invoke(tests, null);
            InvokeTest(tests, "T6b_RevisedPriceCurveKeepsOverflowGuard");
            InvokeTest(tests, "T8_CardCopyUsesOnlyFixedPercentVocabulary");
            Debug.Log("Tower Upgrade 지시서 T1~T10 검증 통과");
        }

[MenuItem("Tools/ChaosDice/Tower Upgrade Branch Presenting 검증")]
        private static void ValidateBranchPresentingDirective()
        {
            var tests = CreateDirectiveTests();
            InvokeTest(tests, "B_T1_BranchAndPresentingRootsUse1232Height");
            InvokeTest(tests, "B_T2_BranchCardsRemainWholeCardButtons");
            InvokeTest(tests, "B_T3_SelectBarsAreRemovedAndBranchCardsUseUpgradeCardCommand");
            InvokeTest(tests, "B_T4_PresentingCardsRemainWholeCardButtons");
            InvokeTest(tests, "B_T5_TradeoffSlashAndLossMinusAreRemoved");
            InvokeTest(tests, "B_T6_EachPresentingCardHasDivider");
            InvokeTest(tests, "B_T7_EachPresentingCardHasPurePairAndLossIllustrations");
            InvokeTest(tests, "B_T8_GainValueRowUsesFourStableCells");
            InvokeTest(tests, "B_T9_DescriptionAndGainValueUseSameTypographyTier");
            InvokeTest(tests, "B_T10_StateTierBadgesHaveNoChipBackground");
            InvokeTest(tests, "B_T11_SecondRetrofitDoesNotRewriteBranchCardTransform");
            InvokeTest(tests, "B_T12_RankCountsGainPicksOnlyAndUsesUnambiguousCopy");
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
    

private static void InvokeTest(object tests, string methodName, params object[] arguments)
        {
            var method = tests.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
            if (method == null)
            {
                throw new System.MissingMethodException(tests.GetType().FullName, methodName);
            }

            method.Invoke(tests, arguments);
        }


private static object CreateDirectiveTests()
        {
            var type = System.Type.GetType(
                "ChaosDice.Tests.TowerUpgradeUxDirectiveTests, ChaosDice.EditMode.UpgradeTests");
            if (type == null)
            {
                throw new System.TypeLoadException("Tower upgrade directive test assembly was not found.");
            }

            return System.Activator.CreateInstance(type);
        }
}
}