using System;
using System.IO;
using System.Linq;
using ChaosDice.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.EditorTools
{
    public static class ProfileUltimateArtAuthoring
    {
        private const string Folder = "Assets/Art/UIAssets/InGameProfileOverlay/UltimateReady/";
        public static Transform Target() => Resources.FindObjectsOfTypeAll<Transform>().Single(t =>
            t.gameObject.scene.IsValid() && t.name == "UltimateBlock" && t.parent.name == "CommanderContent");

        [MenuItem("Tools/ChaosDice/Profile/Apply Ultimate Ready Art")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Apply in Edit Mode.");
            var root = Target();
            Undo.RegisterFullObjectHierarchyUndo(root.gameObject, "Apply profile ultimate art");
            var oldIcon = root.Find("Icon").GetComponent<Image>().sprite;
            foreach (var name in new[] { "ultimate_allin_jackpot_chip", "ultimate_charge_tray", "ultimate_charge_cell_charging", "ultimate_charge_cell_ready", "ultimate_ready_badge_bg" })
            {
                var path = Folder + name + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.spritePivot = new Vector2(.5f, .5f);
                importer.spriteBorder = name == "ultimate_ready_badge_bg" ? Vector4.one * 72 : Vector4.zero;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                foreach (var platform in new[] { "Android", "iPhone" })
                {
                    var settings = importer.GetPlatformTextureSettings(platform);
                    settings.overridden = true;
                    settings.maxTextureSize = 1024;
                    settings.format = TextureImporterFormat.ASTC_4x4;
                    importer.SetPlatformTextureSettings(settings);
                }
                importer.SaveAndReimport();
            }
            var icon = root.Find("Icon").GetComponent<Image>();
            icon.sprite = Sprite("ultimate_allin_jackpot_chip");
            icon.preserveAspect = true;
            var tray = root.Find("ProgressEmpty").GetComponent<Image>();
            tray.sprite = Sprite("ultimate_charge_tray");
            tray.type = Image.Type.Simple;
            tray.preserveAspect = true;
            tray.color = Color.white;
            var rect = tray.rectTransform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, rect.sizeDelta.x * 144f / 1024f);
            var cells = new Image[8];
            for (var i = 0; i < 8; i++)
            {
                cells[i] = root.Find("UltSegment_" + i).GetComponent<Image>();
            }
            ApplyCellSizing(root);
            var ready = root.Find("ReadyState").GetComponent<Image>();
            ready.sprite = Sprite("ultimate_ready_badge_bg");
            ready.color = Color.white;
            ready.type = Image.Type.Sliced;
            ready.pixelsPerUnitMultiplier = 3f;
            var textRoot = (RectTransform)ready.transform.Find("Text");
            textRoot.anchorMin = new Vector2(.13f, 0f);
            textRoot.anchorMax = new Vector2(.87f, 1f);
            textRoot.offsetMin = textRoot.offsetMax = Vector2.zero;
            textRoot.localScale = Vector3.one;
            var label = textRoot.GetComponentInChildren<TMP_Text>(true);
            label.color = new Color32(24, 24, 24, 255);
            label.fontSharedMaterial = label.font.material;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = false;
            label.fontSize = 25;
            label.characterWidthAdjustment = 0;
            label.rectTransform.localScale = Vector3.one;
            label.margin = Vector4.zero;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = "READY";
            var widget = root.GetComponent<ProfileUltimateWidget>();
            if (widget == null) widget = Undo.AddComponent<ProfileUltimateWidget>(root.gameObject);
            var so = new SerializedObject(widget);
            Set(so, "icon", icon);
            Set(so, "allInIcon", icon.sprite);
            if (so.FindProperty("otherUltimateIcon").objectReferenceValue == null) Set(so, "otherUltimateIcon", oldIcon);
            Set(so, "chargingCell", Sprite("ultimate_charge_cell_charging"));
            Set(so, "readyCell", Sprite("ultimate_charge_cell_ready"));
            Set(so, "ready", ready.gameObject);
            Set(so, "progress", root.Find("ProgressText").GetComponentInChildren<TMP_Text>(true));
            var array = so.FindProperty("cells"); array.arraySize = 8;
            for (var i = 0; i < 8; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = cells[i];
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(widget);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        }

        private static void Set(SerializedObject so, string name, UnityEngine.Object value) => so.FindProperty(name).objectReferenceValue = value;
        private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");

        [MenuItem("Tools/ChaosDice/Profile/Fit Ultimate Charge Cells")]
        public static void FitCells()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Apply in Edit Mode.");
            var root = Target();
            ApplyCellSizing(root);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        }

        private static void ApplyCellSizing(Transform root)
        {
            var tray = root.Find("ProgressEmpty").GetComponent<RectTransform>();
            // Interior bounds measured in the baked 1024x144 tray, inset from ink dividers.
            var left = new[] { 41f, 162f, 282f, 401f, 519f, 639f, 757f, 877f };
            var right = new[] { 147f, 267f, 385f, 505f, 623f, 742f, 862f, 983f };
            for (var i = 0; i < 8; i++)
            {
                var image = root.Find("UltSegment_" + i).GetComponent<Image>();
                Undo.RecordObject(image, "Fit ultimate charge cell");
                Undo.RecordObject(image.rectTransform, "Fit ultimate charge cell");
                image.sprite = Sprite("ultimate_charge_cell_charging");
                image.color = Color.white;
                image.type = Image.Type.Simple;
                // User-supplied rectangular fills must cover the compartment, not letterbox.
                image.preserveAspect = false;
                image.rectTransform.sizeDelta = new Vector2(
                    (right[i] - left[i]) / 1024f * tray.rect.width, 84f / 144f * tray.rect.height);
                image.rectTransform.anchoredPosition = tray.anchoredPosition + new Vector2(
                    ((left[i] + right[i]) * .5f / 1024f - tray.pivot.x) * tray.rect.width,
                    (tray.pivot.y - 72f / 144f) * tray.rect.height);
            }
        }

        // QA-only clone: never populates sample state in the saved scene.
        public static string Capture(string name, int charge, int width = 1000)
        {
            var canvasObject = new GameObject("Ultimate QA Canvas", typeof(Canvas), typeof(CanvasScaler));
            var cameraObject = new GameObject("Ultimate QA Camera", typeof(Camera));
            RenderTexture rt = null;
            Texture2D texture = null;
            try
            {
                var cam = cameraObject.GetComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 180;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(252, 240, 228, 255);
                cam.cullingMask = 1 << 30;
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 10;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1000, 360);
                scaler.matchWidthOrHeight = 0;
                var clone = UnityEngine.Object.Instantiate(Target().gameObject, canvasObject.transform);
                clone.SetActive(true);
                foreach (var t in canvasObject.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
                var r = clone.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
                r.anchoredPosition = Vector2.zero; r.localScale = Vector3.one;
                clone.transform.Find("Title").GetComponentInChildren<TMP_Text>(true).text = "궁극기 - 올인 잭팟";
                clone.transform.Find("Description").GetComponentInChildren<TMP_Text>(true).text = "다음 정산 1회, 돈을 딴 판이면 배당을 1.8배로 불립니다. 풀하우스 아래로 뜨면 배수가 붙지 않고 그냥 넘어갑니다. 강화로 배수를 키울 수 있습니다.";
                var widget = clone.GetComponent<ProfileUltimateWidget>();
                if (widget != null) widget.Render(new CommanderProfile { UltimateAbilityId = "daebak_ultimate_all_in_jackpot" }, charge, 8);
                else
                {
                    for (var i=0;i<8;i++) clone.transform.Find("UltSegment_"+i).gameObject.SetActive(i<charge);
                    clone.transform.Find("ReadyState").gameObject.SetActive(charge==8);
                    clone.transform.Find("ProgressText").gameObject.SetActive(charge!=8);
                }
                rt = new RenderTexture(width, Mathf.RoundToInt(width*.36f), 24);
                cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases(); cam.Render();
                var previous = RenderTexture.active; RenderTexture.active = rt;
                texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); texture.Apply(); RenderTexture.active = previous;
                Directory.CreateDirectory("Temp/UltimateProfileEvidence");
                var path = Path.GetFullPath("Temp/UltimateProfileEvidence/"+name+".png");
                File.WriteAllBytes(path, texture.EncodeToPNG()); return path;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasObject); UnityEngine.Object.DestroyImmediate(cameraObject);
                if (rt != null) UnityEngine.Object.DestroyImmediate(rt);
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
