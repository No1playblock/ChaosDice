using ChaosDice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ApplyUiMotion25ButtonPrototype
{
    private const string Root = "ChaosDiceUI/ChaosDiceCanvas/Root/";

    [MenuItem("Tools/ChaosDice/UI Motion/Apply Upgrade Result Prototype")]
    private static void ApplyUpgradeResult()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity")
        {
            Debug.LogError("Open SampleScene before applying upgrade result feedback.");
            return;
        }

        var rows = new GameObject[3];
        for (var i = 0; i < rows.Length; i++)
        {
            rows[i] = FindSceneObject(scene,
                Root + "CommanderUpgrade/CommanderDetailUpgradeOverlay/DetailUpgradeModal/BranchCard"
                + (char)('A' + i));
            if (rows[i] != null && rows[i].GetComponent<Image>() != null) continue;
            Debug.LogError("Upgrade row missing at index " + i);
            return;
        }

        Undo.IncrementCurrentGroup();
        var group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Apply upgrade result prototype");
        foreach (var row in rows)
        {
            if (row.GetComponent<BranchUpgradeResultFeedback>() != null) continue;
            var outline = Undo.AddComponent<Outline>(row);
            outline.effectColor = new Color(1f, 0.72f, 0.18f, 0f);
            outline.effectDistance = new Vector2(2f, -2f);
            var feedback = Undo.AddComponent<BranchUpgradeResultFeedback>(row);
            var serialized = new SerializedObject(feedback);
            serialized.FindProperty("outline").objectReferenceValue = outline;
            serialized.ApplyModifiedProperties();
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    [MenuItem("Tools/ChaosDice/UI Motion/Apply Card Touch Prototype")]
    private static void ApplyCardTouch()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity")
        {
            Debug.LogError("Open SampleScene before applying card touch feedback.");
            return;
        }

        var cardType = typeof(ButtonDepthFeedback).Assembly.GetType("ChaosDice.CardTouchFeedback");
        if (cardType == null)
        {
            Debug.LogError("CardTouchFeedback type is missing.");
            return;
        }

        var cards = new GameObject[6];
        var art = new RectTransform[6];
        for (var i = 0; i < 3; i++)
        {
            cards[i] = FindSceneObject(scene, Root + "RuleDraft/RuleCard_" + i);
            cards[i + 3] = FindSceneObject(scene,
                Root + "MainHUD/TowerUpgradeOverlay/TowerUpgradeSheet/Presenting/ChoiceCard_" + i);
            art[i] = cards[i] != null ? cards[i].transform.Find("TierIcon") as RectTransform : null;
            art[i + 3] = cards[i + 3] != null
                ? cards[i + 3].transform.Find("IllustrationsGroup") as RectTransform : null;
        }

        for (var i = 0; i < cards.Length; i++)
        {
            if (cards[i] != null && art[i] != null && cards[i].GetComponent<Button>() != null) continue;
            Debug.LogError("Card touch target is missing at index " + i);
            return;
        }

        Undo.IncrementCurrentGroup();
        var group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Apply card touch prototype");
        for (var i = 0; i < cards.Length; i++)
        {
            if (cards[i].GetComponent(cardType) != null) continue;
            var feedback = Undo.AddComponent(cards[i], cardType);
            var serialized = new SerializedObject(feedback);
            serialized.FindProperty("illustration").objectReferenceValue = art[i];
            serialized.FindProperty("pressedScale").floatValue = 0.98f;
            serialized.FindProperty("responseSpeed").floatValue = 28f;
            serialized.ApplyModifiedProperties();
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    [MenuItem("Tools/ChaosDice/UI Motion/Apply Choice Art Reveal Prototype")]
    private static void ApplyChoiceArt()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity")
        {
            Debug.LogError("Open SampleScene before applying the choice art prototype.");
            return;
        }

        var rulePanel = FindSceneObject(scene, Root + "RuleDraft");
        var towerPanel = FindSceneObject(scene,
            Root + "MainHUD/TowerUpgradeOverlay/TowerUpgradeSheet/Presenting");
        if (rulePanel == null || towerPanel == null)
        {
            Debug.LogError("Choice art target panel is missing.");
            return;
        }

        var ruleArt = new RectTransform[3];
        var towerArt = new RectTransform[3];
        for (var i = 0; i < 3; i++)
        {
            var ruleCard = rulePanel.transform.Find("RuleCard_" + i);
            var towerCard = towerPanel.transform.Find("ChoiceCard_" + i);
            ruleArt[i] = ruleCard != null ? ruleCard.Find("TierIcon") as RectTransform : null;
            towerArt[i] = towerCard != null ? towerCard.Find("IllustrationsGroup") as RectTransform : null;
            if (ruleArt[i] != null && towerArt[i] != null) continue;
            Debug.LogError("Choice art target missing at index " + i);
            return;
        }

        Undo.IncrementCurrentGroup();
        var group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Apply choice art reveal prototype");
        ApplyReveal(rulePanel, ruleArt, false, false);
        ApplyReveal(towerPanel, towerArt, true, true);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void ApplyReveal(GameObject panel, RectTransform[] art, bool masked, bool towerDraftOnly)
    {
        var existing = panel.GetComponent<ChoiceArtRevealFeedback>();
        if (existing != null)
        {
            if (masked) EnsureArrivalOutline(panel, new SerializedObject(existing));
            return;
        }
        var groups = new CanvasGroup[art.Length];
        for (var i = 0; i < art.Length; i++)
        {
            groups[i] = art[i].GetComponent<CanvasGroup>();
            if (groups[i] == null) groups[i] = Undo.AddComponent<CanvasGroup>(art[i].gameObject);
            if (masked && art[i].GetComponent<RectMask2D>() == null)
                Undo.AddComponent<RectMask2D>(art[i].gameObject);
        }

        var feedback = Undo.AddComponent<ChoiceArtRevealFeedback>(panel);
        var serialized = new SerializedObject(feedback);
        if (masked) EnsureArrivalOutline(panel, serialized);
        var artProperty = serialized.FindProperty("art");
        var fadeProperty = serialized.FindProperty("fades");
        artProperty.arraySize = art.Length;
        fadeProperty.arraySize = groups.Length;
        for (var i = 0; i < art.Length; i++)
        {
            artProperty.GetArrayElementAtIndex(i).objectReferenceValue = art[i];
            fadeProperty.GetArrayElementAtIndex(i).objectReferenceValue = groups[i];
        }
        serialized.FindProperty("maskedReveal").boolValue = masked;
        serialized.FindProperty("paidTowerDraftOnly").boolValue = towerDraftOnly;
        serialized.ApplyModifiedProperties();
    }

    private static void EnsureArrivalOutline(GameObject panel, SerializedObject serialized)
    {
        var outline = panel.GetComponent<Outline>();
        if (outline == null)
        {
            outline = Undo.AddComponent<Outline>(panel);
            outline.effectColor = new Color(1f, 0.78f, 0.16f, 0f);
            outline.effectDistance = new Vector2(2f, -2f);
        }
        serialized.FindProperty("arrivalOutline").objectReferenceValue = outline;
        serialized.ApplyModifiedProperties();
    }

    [MenuItem("Tools/ChaosDice/UI Motion/Apply Button Depth Prototype")]
    private static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity")
        {
            Debug.LogError("Open SampleScene before applying the button depth prototype.");
            return;
        }

        var paths = new[]
        {
            Root + "MainLobby/StartArea/START RUN",
            Root + "MainHUD/Buttons/ROLL TOWER",
            Root + "CommanderUpgrade/CommanderDetailUpgradeOverlay/DetailUpgradeModal/BranchCardA/UPGRADE",
            Root + "CommanderUpgrade/CommanderDetailUpgradeOverlay/DetailUpgradeModal/BranchCardB/UPGRADE",
            Root + "CommanderUpgrade/CommanderDetailUpgradeOverlay/DetailUpgradeModal/BranchCardC/UPGRADE"
        };

        var targets = new GameObject[paths.Length];
        for (var i = 0; i < paths.Length; i++)
        {
            targets[i] = FindSceneObject(scene, paths[i]);
            if (targets[i] != null && targets[i].GetComponent<Image>() != null
                && targets[i].GetComponent<Button>() != null) continue;
            Debug.LogError("Button depth target is missing: " + paths[i]);
            return;
        }

        Undo.IncrementCurrentGroup();
        var group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Apply button depth prototype");
        foreach (var target in targets) ApplyToButton(target);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static GameObject FindSceneObject(Scene scene, string path)
    {
        var segments = path.Split('/');
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != segments[0]) continue;
            var current = root.transform;
            for (var i = 1; i < segments.Length && current != null; i++)
                current = current.Find(segments[i]);
            return current != null ? current.gameObject : null;
        }
        return null;
    }

    private static void ApplyToButton(GameObject target)
    {
        if (target.GetComponent<ButtonDepthFeedback>() != null)
        {
            var existingVisual = target.transform.Find("PressVisual");
            var existingImage = existingVisual != null ? existingVisual.GetComponent<Image>() : null;
            var existingButton = target.GetComponent<Button>();
            if (existingButton != null && existingImage != null && existingButton.targetGraphic != existingImage)
            {
                Undo.RecordObject(existingButton, "Preserve button disabled tint");
                existingButton.targetGraphic = existingImage;
            }
            return;
        }

        var source = target.GetComponent<Image>();
        var visualObject = new GameObject("PressVisual", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        Undo.RegisterCreatedObjectUndo(visualObject, "Add button visual");
        var visual = (RectTransform)visualObject.transform;
        Undo.SetTransformParent(visual, target.transform, "Parent button visual");
        visual.anchorMin = Vector2.zero;
        visual.anchorMax = Vector2.one;
        visual.pivot = new Vector2(0.5f, 0.5f);
        visual.offsetMin = Vector2.zero;
        visual.offsetMax = Vector2.zero;
        visual.localScale = Vector3.one;

        var image = visualObject.GetComponent<Image>();
        EditorUtility.CopySerialized(source, image);
        image.raycastTarget = false;
        var shadow = Undo.AddComponent<Shadow>(visualObject);
        shadow.effectColor = new Color(0f, 0f, 0f, 0.20f);
        shadow.effectDistance = new Vector2(0f, -4f);

        var children = new Transform[target.transform.childCount - 1];
        for (var i = 0; i < children.Length; i++) children[i] = target.transform.GetChild(i);
        foreach (var child in children) Undo.SetTransformParent(child, visual, "Move button art under visual");

        Undo.RecordObject(source, "Keep button hit area invisible");
        source.color = new Color(source.color.r, source.color.g, source.color.b, 0f);
        source.raycastTarget = true;
        var button = target.GetComponent<Button>();
        Undo.RecordObject(button, "Route button tint to visible art");
        button.targetGraphic = image;

        var feedback = Undo.AddComponent<ButtonDepthFeedback>(target);
        var serialized = new SerializedObject(feedback);
        serialized.FindProperty("visual").objectReferenceValue = visual;
        serialized.FindProperty("body").objectReferenceValue = image;
        serialized.FindProperty("shadow").objectReferenceValue = shadow;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(feedback);
    }
}
