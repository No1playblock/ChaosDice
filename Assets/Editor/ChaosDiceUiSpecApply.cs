using System.Reflection;
using ChaosDice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.EditorTools
{
    internal static class ChaosDiceUiSpecApply
    {
        private const string MenuPath = "Tools/ChaosDice/UI \uC2A4\uD399 \uC801\uC6A9 (\uC52C)";
        private const string RuntimeEntryPoint = "ApplyUiSpecFromEditor";

        [MenuItem(MenuPath)]
        private static void ApplyFromMenu()
        {
            ApplyToScene(EditorSceneManager.GetActiveScene(), EditorApplication.isPlaying);
        }

        internal static bool ApplyToScene(Scene scene, bool isPlaying)
        {
            if (isPlaying)
            {
                Debug.LogWarning("UI \uC2A4\uD399 \uC801\uC6A9\uC740 Edit Mode\uC5D0\uC11C\uB9CC \uC2E4\uD589\uD560 \uC218 \uC788\uC2B5\uB2C8\uB2E4.");
                return false;
            }

            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogWarning("\uD604\uC7AC \uC5F4\uB9B0 \uC52C\uC744 \uCC3E\uC744 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4.");
                return false;
            }

            var runtime = FindRuntime(scene);
            if (runtime == null)
            {
                Debug.LogWarning("\uD604\uC7AC \uC52C\uC5D0\uC11C ChaosDiceRuntimeUI\uB97C \uCC3E\uC744 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4.");
                return false;
            }

            var canvas = runtime.GetComponentInChildren<Canvas>(true);
            if (canvas == null)
            {
                Debug.LogWarning("ChaosDiceCanvas\uAC00 \uC5C6\uC2B5\uB2C8\uB2E4. \uBA3C\uC800 Play\uD574\uC11C \uBE4C\uB4DC\uD558\uAC70\uB098 \uC52C \uAD6C\uC131\uC744 \uD655\uC778\uD558\uC138\uC694.");
                return false;
            }

            var entryPoint = typeof(ChaosDiceRuntimeUI).GetMethod(
                RuntimeEntryPoint,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (entryPoint == null)
            {
                Debug.LogError("UI \uC2A4\uD399 \uC801\uC6A9 \uC9C4\uC785\uC810\uC744 \uCC3E\uC744 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4.");
                return false;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply UI Spec");
            var undoGroup = Undo.GetCurrentGroup();
            Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, "Apply UI Spec");

            entryPoint.Invoke(runtime, null);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("UI \uC2A4\uD399 \uC801\uC6A9 \uC644\uB8CC \u2014 \uD655\uC778 \uD6C4 \uC52C\uC744 \uC800\uC7A5\uD558\uC138\uC694");
            return true;
        }

        private static ChaosDiceRuntimeUI FindRuntime(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var runtime = roots[i].GetComponentInChildren<ChaosDiceRuntimeUI>(true);
                if (runtime != null)
                {
                    return runtime;
                }
            }

            return null;
        }
    }
}
