using System.Collections.Generic;
using ChaosDice;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

internal static class FactionTowerPrefabBuilder
{
    private const string SourceRoot = "Assets/Art/Towers/FactionPrefabs";
    private const string GeneratedRoot = "Assets/Resources/Towers/FactionPrefabs";
    private const float AttackFrameRate = 12f;

    private sealed class TowerSpec
    {
        public string Key;
        public string BasePath;
        public string FrameFolder;
        public TowerFaction Faction;
    }

    [MenuItem("Tools/ChaosDice/Towers/Create Missing Faction Tower Prefabs")]
    public static void Rebuild()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EnsureFolder("Assets/Resources/Towers");
        EnsureFolder(GeneratedRoot);

        var specs = new[]
        {
            new TowerSpec
            {
                Key = "Alley",
                BasePath = SourceRoot + "/base_alley_cat_style_lv01.png",
                FrameFolder = SourceRoot + "/alley",
                Faction = TowerFaction.Alley
            },
            new TowerSpec
            {
                Key = "Sniper",
                BasePath = SourceRoot + "/base_card_magician_lv01.png",
                FrameFolder = SourceRoot + "/sniper",
                Faction = TowerFaction.Sniper
            },
            new TowerSpec
            {
                Key = "Witch",
                BasePath = SourceRoot + "/base_witch_cat_style_lv01.png",
                FrameFolder = SourceRoot + "/witch",
                Faction = TowerFaction.Witch
            }
        };

        for (var i = 0; i < specs.Length; i++)
        {
            if (specs[i].Faction == TowerFaction.Sniper)
            {
                Debug.LogWarning("[FactionTowerPrefabBuilder] Sniper uses authored magician art; its existing prefab, clips, and anchors are preserved.");
                continue;
            }

            if (HasGeneratedAsset(specs[i].Key))
            {
                Debug.LogWarning("[FactionTowerPrefabBuilder] Skipped existing " + specs[i].Key + " assets to preserve authored prefab values.");
                continue;
            }

            Build(specs[i]);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[FactionTowerPrefabBuilder] Created missing faction prefabs only; Sniper uses its authored magician assets.");
    }

    private static bool HasGeneratedAsset(string key)
    {
        return AssetDatabase.LoadMainAssetAtPath(GeneratedRoot + "/" + key + "Idle.anim") != null
            || AssetDatabase.LoadMainAssetAtPath(GeneratedRoot + "/" + key + "Attack.anim") != null
            || AssetDatabase.LoadMainAssetAtPath(GeneratedRoot + "/" + key + "Tower.controller") != null
            || AssetDatabase.LoadMainAssetAtPath(GeneratedRoot + "/" + key + "Tower.prefab") != null;
    }

    private static void Build(TowerSpec spec)
    {
        ConfigureSprite(spec.BasePath);
        var framePaths = new List<string>(8);
        for (var i = 1; i <= 8; i++)
        {
            var path = spec.FrameFolder + "/" + i + ".png";
            ConfigureSprite(path);
            framePaths.Add(path);
        }

        var baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.BasePath);
        var frames = new Sprite[framePaths.Count];
        for (var i = 0; i < framePaths.Count; i++)
        {
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(framePaths[i]);
        }

        if (baseSprite == null)
        {
            throw new MissingReferenceException("Missing tower base sprite: " + spec.BasePath);
        }

        for (var i = 0; i < frames.Length; i++)
        {
            if (frames[i] == null)
            {
                throw new MissingReferenceException("Missing tower attack frame: " + framePaths[i]);
            }
        }

        var idleClipPath = GeneratedRoot + "/" + spec.Key + "Idle.anim";
        var attackClipPath = GeneratedRoot + "/" + spec.Key + "Attack.anim";
        var controllerPath = GeneratedRoot + "/" + spec.Key + "Tower.controller";
        var prefabPath = GeneratedRoot + "/" + spec.Key + "Tower.prefab";

        var idleClip = CreateOrUpdateClip(idleClipPath, new[] { frames[0] }, true, false);
        var attackClip = CreateOrUpdateClip(attackClipPath, frames, false, true);
        var controller = CreateController(controllerPath, idleClip, attackClip);
        CreatePrefab(prefabPath, spec.Key + "Tower", spec.Faction, baseSprite, frames[0], controller);
    }

    private static void ConfigureSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            throw new MissingReferenceException("Missing texture importer: " + path);
        }

        var changed = importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single
            || importer.mipmapEnabled
            || !importer.alphaIsTransparency
            || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.filterMode != FilterMode.Bilinear
            || !Mathf.Approximately(importer.spritePixelsPerUnit, 100f);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        importer.spritePixelsPerUnit = 100f;
        importer.wrapMode = TextureWrapMode.Clamp;

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }

    private static AnimationClip CreateOrUpdateClip(string path, IReadOnlyList<Sprite> frames, bool loop, bool addHitEvent)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        else
        {
            clip.ClearCurves();
        }

        clip.name = System.IO.Path.GetFileNameWithoutExtension(path);
        clip.frameRate = AttackFrameRate;
        var keys = new ObjectReferenceKeyframe[frames.Count];
        for (var i = 0; i < frames.Count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / AttackFrameRate,
                value = frames[i]
            };
        }

        var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(Image), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetAnimationEvents(clip, System.Array.Empty<AnimationEvent>());
        if (addHitEvent)
        {
            clip.AddEvent(new AnimationEvent
            {
                time = 3f / AttackFrameRate,
                functionName = "NotifyAttackHit"
            });
        }
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateController(string path, AnimationClip idleClip, AnimationClip attackClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
        {
            throw new System.InvalidOperationException("Refusing to replace an existing animator controller: " + path);
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        var stateMachine = controller.layers[0].stateMachine;
        var idle = stateMachine.AddState("Idle");
        idle.motion = idleClip;
        stateMachine.defaultState = idle;
        var attack = stateMachine.AddState("Attack");
        attack.motion = attackClip;

        var enterAttack = idle.AddTransition(attack);
        enterAttack.hasExitTime = false;
        enterAttack.duration = 0f;
        enterAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        var returnIdle = attack.AddTransition(idle);
        returnIdle.hasExitTime = true;
        returnIdle.exitTime = 1f;
        returnIdle.duration = 0f;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static Vector2 GetMuzzleAnchorNormalized(TowerFaction faction)
    {
        switch (faction)
        {
            case TowerFaction.Alley: return new Vector2(0.5021f, 0.7108f);
            case TowerFaction.Sniper: return new Vector2(0.5208f, 0.9875f);
            case TowerFaction.Witch: return new Vector2(0.4913f, 0.6258f);
            default: return new Vector2(0.5f, 0.5f);
        }
    }

    private static void CreatePrefab(
        string path,
        string name,
        TowerFaction faction,
        Sprite baseSprite,
        Sprite idleSprite,
        RuntimeAnimatorController controller)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(FactionTowerPrefabView));
        try
        {
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(160f, 160f);

            var rootImage = root.GetComponent<Image>();
            rootImage.color = Color.clear;
            rootImage.raycastTarget = true;
            rootImage.preserveAspect = false;

            var baseObject = new GameObject("Base", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            baseObject.transform.SetParent(root.transform, false);
            var baseRect = baseObject.GetComponent<RectTransform>();
            baseRect.anchorMin = baseRect.anchorMax = baseRect.pivot = new Vector2(0.5f, 0.5f);
            baseRect.anchoredPosition = new Vector2(0f, -38f);
            baseRect.sizeDelta = new Vector2(156f, 78f);
            var baseImage = baseObject.GetComponent<Image>();
            baseImage.sprite = baseSprite;
            baseImage.color = Color.white;
            baseImage.preserveAspect = true;
            baseImage.raycastTarget = false;

            var catObject = new GameObject("Cat", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Animator), typeof(TowerAttackNotifyRelay));
            catObject.transform.SetParent(root.transform, false);
            var catRect = catObject.GetComponent<RectTransform>();
            catRect.anchorMin = catRect.anchorMax = catRect.pivot = new Vector2(0.5f, 0.5f);
            catRect.anchoredPosition = new Vector2(0f, 24f);
            catRect.sizeDelta = new Vector2(84f, 144f);
            var catImage = catObject.GetComponent<Image>();
            catImage.sprite = idleSprite;
            catImage.color = Color.white;
            catImage.preserveAspect = true;
            catImage.raycastTarget = false;
            var animator = catObject.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var relay = catObject.GetComponent<TowerAttackNotifyRelay>();

            var muzzleObject = new GameObject("MuzzleAnchor", typeof(RectTransform));
            muzzleObject.transform.SetParent(catObject.transform, false);
            var muzzleRect = muzzleObject.GetComponent<RectTransform>();
            muzzleRect.pivot = new Vector2(0.5f, 0.5f);
            muzzleRect.anchorMin = muzzleRect.anchorMax = GetMuzzleAnchorNormalized(faction);
            muzzleRect.anchoredPosition = Vector2.zero;
            muzzleRect.sizeDelta = Vector2.zero;

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(root.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = string.Empty;
            label.gameObject.SetActive(false);

            var prefabView = root.GetComponent<FactionTowerPrefabView>();
            prefabView.Faction = faction;
            prefabView.BaseImage = baseImage;
            prefabView.CatImage = catImage;
            prefabView.CatAnimator = animator;
            prefabView.AttackNotifyRelay = relay;
            prefabView.MuzzleAnchor = muzzleRect;
            prefabView.TierLabel = label;
            prefabView.IdleSprite = idleSprite;
            prefabView.AnimatorController = controller;

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        var name = System.IO.Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent))
        {
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
