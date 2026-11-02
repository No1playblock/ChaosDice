using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class TitleLockupSpriteApply
{
    private const string CommanderTitlePath =
        "Assets/Art/UIAssets/CommanderUpgrade/Title_CommanderUpgrade_Lockup_v3.png";
    private const string AugmentTitlePath =
        "Assets/Art/UIAssets/RuleSelectOverlay/Final/Title_AugmentSelect_Lockup_v1.png";

    [MenuItem("Tools/ChaosDice/UI/Apply Title Lockup Sprites")]
    private static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            throw new InvalidOperationException("An open scene is required to apply title lockup sprites.");
        }

        var commanderSprite = LoadSingleSprite(CommanderTitlePath);
        var augmentSprite = LoadSingleSprite(AugmentTitlePath);
        var changed = AssignSprite(scene, "CommanderUpgrade", "CommanderUpgradeTitleArt", commanderSprite,
            "Replace commander upgrade title art");
        changed |= AssignSprite(scene, "RuleDraft", "RuleTitleImage", augmentSprite,
            "Replace augment selection title art");

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }

    private static Sprite LoadSingleSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            throw new InvalidOperationException("No texture importer found for " + path);
        }

        var changed = importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single
            || !importer.alphaIsTransparency
            || importer.mipmapEnabled;
        if (changed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            throw new InvalidOperationException("Could not load a Sprite from " + path);
        }

        return sprite;
    }

    private static bool AssignSprite(Scene scene, string ancestorName, string objectName,
        Sprite sprite, string undoName)
    {
        var target = FindSceneObject(scene, ancestorName, objectName);
        var image = target.GetComponent<Image>();
        if (image == null)
        {
            throw new InvalidOperationException(target.name + " has no UGUI Image component.");
        }

        if (image.sprite == sprite)
        {
            return false;
        }

        Undo.RecordObject(image, undoName);
        image.sprite = sprite;
        EditorUtility.SetDirty(image);
        return true;
    }

    private static GameObject FindSceneObject(Scene scene, string ancestorName, string objectName)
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

            var hasAncestor = false;
            for (var parent = candidate.transform.parent; parent != null; parent = parent.parent)
            {
                if (parent.name == ancestorName)
                {
                    hasAncestor = true;
                    break;
                }
            }

            if (!hasAncestor)
            {
                continue;
            }

            if (match != null)
            {
                throw new InvalidOperationException("Multiple matching title objects found: " + objectName);
            }

            match = candidate;
        }

        if (match == null)
        {
            throw new InvalidOperationException("Could not find " + ancestorName + "/" + objectName);
        }

        return match;
    }
}
