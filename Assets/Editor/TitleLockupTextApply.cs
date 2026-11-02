using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class TitleLockupTextApply
{
    private const string FontPath = "Assets/Fonts/BMJUA_ttf SDF.asset";
    private const string MaterialPath = "Assets/Fonts/BMJUA_ttf Atlas Material_UIOutline.mat";

    [MenuItem("Tools/ChaosDice/UI/Replace Title Lockups With TMP Text")]
    private static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            throw new InvalidOperationException("An open scene is required to create title text.");
        }

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (font == null || material == null)
        {
            throw new InvalidOperationException("The BMJUA TMP font or its UI outline material could not be loaded.");
        }

        var commander = FindTarget(scene, "CommanderUpgrade", "CommanderUpgradeTitleArt");
        var augment = FindTarget(scene, "RuleDraft", "RuleTitleImage");
        EnsureNoTextChild(commander.transform, "CommanderUpgradeTitleText");
        EnsureNoTextChild(augment.transform, "AugmentSelectTitleText");

        var commanderImage = commander.GetComponent<Image>();
        var augmentImage = augment.GetComponent<Image>();
        if (commanderImage == null || augmentImage == null)
        {
            throw new InvalidOperationException("Both title targets must keep their existing UGUI Image components.");
        }

        Undo.IncrementCurrentGroup();
        var undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Replace title lockups with UGUI text");
        try
        {
            CreateTitleText(commander.transform, "CommanderUpgradeTitleText", "커맨더 강화", font, material,
                120f, 72f);
            CreateTitleText(augment.transform, "AugmentSelectTitleText", "증강 선택", font, material,
                96f, 60f);

            Undo.RecordObject(commanderImage, "Hide commander title artwork");
            commanderImage.enabled = false;
            EditorUtility.SetDirty(commanderImage);

            Undo.RecordObject(augmentImage, "Hide augment title artwork");
            augmentImage.enabled = false;
            EditorUtility.SetDirty(augmentImage);

            EditorSceneManager.MarkSceneDirty(scene);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
        finally
        {
            Undo.CollapseUndoOperations(undoGroup);
        }
    }

    private static void CreateTitleText(Transform parent, string objectName, string value,
        TMP_FontAsset font, Material material, float fontSize, float minimumFontSize)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(textObject, "Create " + objectName);
        Undo.SetTransformParent(textObject.transform, parent, "Parent " + objectName);

        var rect = (RectTransform)textObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);

        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = font;
        text.fontSharedMaterial = material;
        text.fontSize = fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = minimumFontSize;
        text.fontSizeMax = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = new Color32(34, 27, 23, 255);
        text.raycastTarget = false;
        text.SetAllDirty();
        EditorUtility.SetDirty(text);
    }

    private static void EnsureNoTextChild(Transform parent, string childName)
    {
        var existing = parent.Find(childName);
        if (existing != null)
        {
            throw new InvalidOperationException("A title text object already exists: " + existing.name);
        }
    }

    private static GameObject FindTarget(Scene scene, string ancestorName, string objectName)
    {
        GameObject match = null;
        var objects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (var i = 0; i < objects.Length; i++)
        {
            var candidate = objects[i];
            if (candidate == null || candidate.scene != scene || candidate.name != objectName)
            {
                continue;
            }

            for (var parent = candidate.transform.parent; parent != null; parent = parent.parent)
            {
                if (parent.name != ancestorName)
                {
                    continue;
                }

                if (match != null)
                {
                    throw new InvalidOperationException("Multiple matching title objects found: " + objectName);
                }

                match = candidate;
                break;
            }
        }

        if (match == null)
        {
            throw new InvalidOperationException("Could not find " + ancestorName + "/" + objectName);
        }

        return match;
    }
}
