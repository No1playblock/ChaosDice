using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChaosDice.EditorTools
{
    internal static class SceneMissingScriptRepair
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string DismissSurfaceName = "TowerRangeDismissSurface";
        private const int ExpectedLiveMissingCount = 1;

        private readonly struct RepairEntry
        {
            internal RepairEntry(long localId, string className, string reason)
            {
                LocalId = localId;
                ClassName = className;
                Reason = reason;
            }

            internal long LocalId { get; }
            internal string ClassName { get; }
            internal string Reason { get; }
        }

        private static readonly RepairEntry[] ReassignEntries =
        {
            new RepairEntry(1995923523, "BaseHPSystem", "GameLoopManager.baseHp가 참조하는 직렬화 값 보존"),
            new RepairEntry(1995923522, "ScoreSystem", "GameLoopManager.score가 참조"),
            new RepairEntry(1995923521, "TowerCombat", "GameLoopManager.combat 및 다른 시스템이 참조"),
            new RepairEntry(1995923520, "RuleDraftSystem", "GameLoopManager.rules 및 다른 시스템이 참조"),
            new RepairEntry(1995923519, "MetaProgressionManager", "GameLoopManager.meta가 참조"),
            new RepairEntry(1772089909, "RangeDismissSurface",
                "기존 오브젝트가 있으면 런타임이 프리팹을 만들지 않으며 AddComponent 경로도 없으므로 하나를 복구"),
        };

        private static readonly RepairEntry[] UnloadedOrphanEntries =
        {
            new RepairEntry(1995923510, "BaseHPSystem", "미참조 Assembly-CSharp 고아"),
            new RepairEntry(1995923509, "ScoreSystem", "미참조 Assembly-CSharp 고아"),
            new RepairEntry(1995923516, "ScoreSystem", "미참조 Assembly-CSharp 고아"),
            new RepairEntry(1995923506, "TowerCombat", "미참조 Assembly-CSharp 고아"),
            new RepairEntry(1995923503, "RuleDraftSystem", "미참조 Assembly-CSharp 고아"),
            new RepairEntry(1995923515, "RuleDraftSystem", "미참조 Assembly-CSharp 고아"),
            new RepairEntry(1995923502, "MetaProgressionManager", "미참조 Assembly-CSharp 고아"),
        };

        [MenuItem("Tools/ChaosDice/Repair/Fix Missing Scripts (Dry Run)")]
        private static void DryRun()
        {
            if (!TryGetActiveScene(out var scene)) return;

            var missingByObject = FindMissingCounts(scene);
            var totalMissing = SumMissing(missingByObject);
            Debug.Log($"[SceneMissingScriptRepair][DRY RUN] scene={scene.path}, liveMissing={totalMissing}");
            foreach (var pair in missingByObject)
            {
                Debug.Log($"[SceneMissingScriptRepair][DRY RUN] MISSING x{pair.Value}: {GetHierarchyPath(pair.Key.transform)}");
            }

            var valid = totalMissing == ExpectedLiveMissingCount;
            foreach (var entry in ReassignEntries)
            {
                if (!TryInspectReassign(scene, entry, out var identifier, out var scriptPath, out var error))
                {
                    valid = false;
                    Debug.LogError($"[SceneMissingScriptRepair][DRY RUN] VALIDATION FAILED localId={entry.LocalId}: {error}");
                    continue;
                }

                Debug.Log($"[SceneMissingScriptRepair][DRY RUN] REASSIGN localId={entry.LocalId} "
                    + $"identifier={identifier} -> {scriptPath}; reason={entry.Reason}");
            }

            foreach (var entry in UnloadedOrphanEntries)
            {
                if (TryResolveNativeObject(scene, entry.LocalId, out _))
                {
                    valid = false;
                    Debug.LogError($"[SceneMissingScriptRepair][DRY RUN] 고아가 예상과 달리 로드됨: localId={entry.LocalId}");
                    continue;
                }

                Debug.Log($"[SceneMissingScriptRepair][DRY RUN] DELETE-ON-SAVE unloaded localId={entry.LocalId} "
                    + $"identifier=*::{entry.ClassName}; reason={entry.Reason}");
            }

            var dismissSurface = FindSingleGameObject(scene, DismissSurfaceName);
            var dismissMissing = dismissSurface == null
                ? -1
                : GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(dismissSurface);
            if (dismissMissing != 1)
            {
                valid = false;
                Debug.LogError($"[SceneMissingScriptRepair][DRY RUN] {DismissSurfaceName}의 미싱이 1개여야 함: actual={dismissMissing}");
            }
            else
            {
                Debug.Log("[SceneMissingScriptRepair][DRY RUN] DELETE live missing localId=1772089910 "
                    + "identifier=Assembly-CSharp::ChaosDice.RangeDismissSurface; reason=복구할 동일 컴포넌트의 중복 고아");
            }

            if (totalMissing != ExpectedLiveMissingCount)
            {
                Debug.LogError($"[SceneMissingScriptRepair][DRY RUN] 예상 live 미싱 {ExpectedLiveMissingCount}개, 실제 {totalMissing}개. Apply 금지.");
            }

            Debug.Log($"[SceneMissingScriptRepair][DRY RUN] SUMMARY valid={valid}, reassign=6, delete=8 "
                + "(live=1, unloaded-on-save=7), save=manual");
        }

        [MenuItem("Tools/ChaosDice/Repair/Fix Missing Scripts (Apply)")]
        private static void Apply()
        {
            if (!TryGetActiveScene(out var scene)) return;

            var missingCount = SumMissing(FindMissingCounts(scene));
            var dismissSurface = FindSingleGameObject(scene, DismissSurfaceName);
            var dismissMissing = dismissSurface == null
                ? -1
                : GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(dismissSurface);
            if (missingCount < 0 || missingCount > ExpectedLiveMissingCount
                || dismissSurface == null || dismissMissing != missingCount)
            {
                Debug.LogError($"[SceneMissingScriptRepair][APPLY] Dry Run 전제와 다름. "
                    + $"liveMissing={missingCount}, dismissMissing={dismissMissing}. 중단.");
                return;
            }

            var targets = new Dictionary<long, UnityEngine.Object>();
            var scripts = new Dictionary<long, MonoScript>();
            foreach (var entry in ReassignEntries)
            {
                if (!TryResolveSerializedObject(scene, entry, out var target, out var serializedObject, out var error))
                {
                    Debug.LogError($"[SceneMissingScriptRepair][APPLY] 검증 실패 localId={entry.LocalId}: {error}. 변경 없음.");
                    return;
                }

                serializedObject.Dispose();
                var script = FindMonoScript(entry.ClassName);
                if (script == null)
                {
                    Debug.LogError($"[SceneMissingScriptRepair][APPLY] MonoScript를 정확히 하나 찾지 못함: {entry.ClassName}. 변경 없음.");
                    return;
                }

                targets.Add(entry.LocalId, target);
                scripts.Add(entry.LocalId, script);
            }

            foreach (var entry in UnloadedOrphanEntries)
            {
                if (TryResolveNativeObject(scene, entry.LocalId, out _))
                {
                    Debug.LogError($"[SceneMissingScriptRepair][APPLY] 고아 localId={entry.LocalId}가 로드돼 있음. 변경 없음.");
                    return;
                }
            }

            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Fix Missing Scripts");
            foreach (var entry in ReassignEntries)
            {
                var target = targets[entry.LocalId];
                var script = scripts[entry.LocalId];
                using var serializedObject = new SerializedObject(target);
                var scriptProperty = serializedObject.FindProperty("m_Script");
                if (scriptProperty.objectReferenceValue == script)
                {
                    Debug.Log($"[SceneMissingScriptRepair][APPLY] ALREADY REASSIGNED localId={entry.LocalId} -> {entry.ClassName}");
                    continue;
                }

                Undo.RecordObject(target, $"Restore {entry.ClassName}");
                scriptProperty.objectReferenceValue = script;
                serializedObject.ApplyModifiedProperties();
                Debug.Log($"[SceneMissingScriptRepair][APPLY] REASSIGNED localId={entry.LocalId} -> {entry.ClassName}");
            }

            if (!RestoreReferences(scene))
            {
                Debug.LogError("[SceneMissingScriptRepair][APPLY] 참조 복구 실패. Undo로 되돌리고 조사할 것.");
                return;
            }

            var systems = FindSingleGameObject(scene, "ChaosDiceSystems");
            var danglingBefore = CountNullComponentReferences(systems);
            if (danglingBefore != 0 && danglingBefore != UnloadedOrphanEntries.Length)
            {
                Debug.LogError($"[SceneMissingScriptRepair][APPLY] 예상 밖 dangling component refs={danglingBefore}. 중단.");
                return;
            }

            var removedDangling = RemoveNullComponentReferences(systems);

            var removed = 0;
            if (dismissMissing == 1)
            {
                Undo.RegisterCompleteObjectUndo(dismissSurface, "Remove duplicate missing RangeDismissSurface");
                removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(dismissSurface);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);

            var remaining = SumMissing(FindMissingCounts(scene));
            if (removed != dismissMissing || removedDangling != danglingBefore
                || CountNullComponentReferences(systems) != 0 || remaining != 0
                || !HasAllGameLoopReferences(scene))
            {
                Debug.LogError($"[SceneMissingScriptRepair][APPLY] 검증 실패: removed={removed}, "
                    + $"removedDangling={removedDangling}, remaining={remaining}, "
                    + $"glmComplete={HasAllGameLoopReferences(scene)}. Undo로 되돌릴 것.");
                return;
            }

            Debug.Log("[SceneMissingScriptRepair][APPLY] 완료: reassign=6, delete=8 예정 "
                + "(live=1, unloaded-on-save=7), missing=0, GameLoopManager refs=13/13. "
                + "씬은 자동 저장하지 않았습니다.");
        }



        private static int CountNullComponentReferences(GameObject gameObject)
        {
            if (gameObject == null) return -1;

            using var serializedObject = new SerializedObject(gameObject);
            var components = serializedObject.FindProperty("m_Component");
            if (components == null || !components.isArray) return -1;

            var count = 0;
            for (var index = 0; index < components.arraySize; index++)
            {
                var component = components.GetArrayElementAtIndex(index).FindPropertyRelative("component");
                if (component != null && component.objectReferenceValue == null) count++;
            }

            return count;
        }

        private static int RemoveNullComponentReferences(GameObject gameObject)
        {
            var count = CountNullComponentReferences(gameObject);
            if (count <= 0) return 0;

            Undo.RegisterCompleteObjectUndo(gameObject, "Remove dangling component references");
            using (var serializedObject = new SerializedObject(gameObject))
            {
                var components = serializedObject.FindProperty("m_Component");
                for (var index = components.arraySize - 1; index >= 0; index--)
                {
                    var component = components.GetArrayElementAtIndex(index).FindPropertyRelative("component");
                    if (component == null || component.objectReferenceValue != null) continue;
                    component.objectReferenceEntityIdValue = default;
                }

                serializedObject.ApplyModifiedProperties();
            }

            var remaining = CountNullComponentReferences(gameObject);
            if (remaining != 0)
            {
                Debug.LogError($"[SceneMissingScriptRepair] dangling 정리 후 {remaining}개가 남음");
                return -1;
            }

            return count;
        }

        private static bool RestoreReferences(Scene scene)
        {
            var systems = FindSingleGameObject(scene, "ChaosDiceSystems");
            if (systems == null)
            {
                Debug.LogError("[SceneMissingScriptRepair] ChaosDiceSystems를 정확히 하나 찾지 못함.");
                return false;
            }

            var gameLoop = systems.GetComponent<GameLoopManager>();
            var economy = systems.GetComponent<EconomySystem>();
            var baseHp = systems.GetComponent<BaseHPSystem>();
            var score = systems.GetComponent<ScoreSystem>();
            var board = systems.GetComponent<BoardSystem>();
            var upgrades = systems.GetComponent<TowerUpgradeSystem>();
            var wave = systems.GetComponent<WaveSystem>();
            var combat = systems.GetComponent<TowerCombat>();
            var rules = systems.GetComponent<RuleDraftSystem>();
            var meta = systems.GetComponent<MetaProgressionManager>();

            return SetReference(gameLoop, "baseHp", baseHp)
                && SetReference(gameLoop, "score", score)
                && SetReference(gameLoop, "combat", combat)
                && SetReference(gameLoop, "rules", rules)
                && SetReference(gameLoop, "meta", meta)
                && SetReference(economy, "rules", rules)
                && SetReference(board, "rules", rules)
                && SetReference(wave, "rules", rules)
                && SetReference(upgrades, "rules", rules)
                && SetReference(combat, "score", score)
                && SetReference(combat, "rules", rules);
        }

        private static bool SetReference(
            UnityEngine.Object owner,
            string propertyName,
            UnityEngine.Object value)
        {
            if (owner == null || value == null)
            {
                Debug.LogError($"[SceneMissingScriptRepair] 참조 대상 없음: owner={owner}, property={propertyName}, value={value}");
                return false;
            }

            using var serializedObject = new SerializedObject(owner);
            var property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"[SceneMissingScriptRepair] 직렬화 프로퍼티 없음: {owner.GetType().Name}.{propertyName}");
                return false;
            }

            if (property.objectReferenceValue == value) return true;

            Undo.RecordObject(owner, $"Restore {owner.GetType().Name}.{propertyName}");
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedProperties();
            return true;
        }

        private static bool HasAllGameLoopReferences(Scene scene)
        {
            var systems = FindSingleGameObject(scene, "ChaosDiceSystems");
            var gameLoop = systems == null ? null : systems.GetComponent<GameLoopManager>();
            if (gameLoop == null) return false;

            var propertyNames = new[]
            {
                "economy", "baseHp", "score", "board", "upgrades", "wave", "combat",
                "gamble", "commanderAbility", "rules", "meta", "objectPool", "playRecord",
            };

            using var serializedObject = new SerializedObject(gameLoop);
            foreach (var propertyName in propertyNames)
            {
                var property = serializedObject.FindProperty(propertyName);
                if (property == null || property.objectReferenceValue == null) return false;
            }

            return true;
        }

        private static bool TryInspectReassign(
            Scene scene,
            RepairEntry entry,
            out string identifier,
            out string scriptPath,
            out string error)
        {
            identifier = string.Empty;
            scriptPath = string.Empty;
            if (!TryResolveSerializedObject(scene, entry, out _, out var serializedObject, out error)) return false;

            using (serializedObject)
            {
                identifier = serializedObject.FindProperty("m_EditorClassIdentifier").stringValue;
            }

            var script = FindMonoScript(entry.ClassName);
            if (script == null)
            {
                error = $"MonoScript를 정확히 하나 찾지 못함: ChaosDice.{entry.ClassName}";
                return false;
            }

            scriptPath = AssetDatabase.GetAssetPath(script);
            return true;
        }

        private static bool TryResolveSerializedObject(
            Scene scene,
            RepairEntry entry,
            out UnityEngine.Object target,
            out SerializedObject serializedObject,
            out string error)
        {
            serializedObject = null;
            error = string.Empty;
            if (!TryResolveNativeObject(scene, entry.LocalId, out target))
            {
                error = "씬 로컬 ID로 네이티브 오브젝트를 찾지 못함";
                return false;
            }

            try
            {
                serializedObject = new SerializedObject(target);
            }
            catch (Exception exception)
            {
                error = $"SerializedObject 생성 실패: {exception.Message}";
                return false;
            }

            var identifier = serializedObject.FindProperty("m_EditorClassIdentifier")?.stringValue;
            if (serializedObject.FindProperty("m_Script") == null || identifier == null)
            {
                serializedObject.Dispose();
                serializedObject = null;
                error = "m_EditorClassIdentifier 또는 m_Script 프로퍼티 없음";
                return false;
            }

            if (!identifier.EndsWith($"ChaosDice.{entry.ClassName}", StringComparison.Ordinal))
            {
                serializedObject.Dispose();
                serializedObject = null;
                error = $"클래스 불일치: expected={entry.ClassName}, actual={identifier}";
                return false;
            }

            return true;
        }

        private static bool TryResolveNativeObject(Scene scene, long localId, out UnityEngine.Object target)
        {
            target = null;
            var sceneGuid = AssetDatabase.AssetPathToGUID(scene.path);
            var text = $"GlobalObjectId_V1-2-{sceneGuid}-{localId}-0";
            if (!GlobalObjectId.TryParse(text, out var id)) return false;
            target = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);
            return !ReferenceEquals(target, null);
        }

        private static MonoScript FindMonoScript(string className)
        {
            MonoScript result = null;
            foreach (var guid in AssetDatabase.FindAssets("t:MonoScript"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script == null || script.GetClass()?.FullName != $"ChaosDice.{className}") continue;
                if (result != null) return null;
                result = script;
            }

            return result;
        }

        private static Dictionary<GameObject, int> FindMissingCounts(Scene scene)
        {
            var result = new Dictionary<GameObject, int>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    var count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                    if (count > 0) result.Add(transform.gameObject, count);
                }
            }

            return result;
        }

        private static GameObject FindSingleGameObject(Scene scene, string name)
        {
            GameObject result = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (transform.name != name) continue;
                    if (result != null) return null;
                    result = transform.gameObject;
                }
            }

            return result;
        }

        private static int SumMissing(Dictionary<GameObject, int> missingByObject)
        {
            var total = 0;
            foreach (var pair in missingByObject) total += pair.Value;
            return total;
        }

        private static bool TryGetActiveScene(out Scene scene)
        {
            scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                Debug.LogError($"[SceneMissingScriptRepair] {ScenePath}가 열린 활성 씬이어야 합니다. actual={scene.path}");
                return false;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[SceneMissingScriptRepair] Play Mode에서는 실행할 수 없습니다.");
                return false;
            }

            return true;
        }

        private static string GetHierarchyPath(Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = $"{transform.name}/{path}";
            }

            return path;
        }
    }
}
