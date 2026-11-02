using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

// Authored layout is applied only by this explicit editor command, never lifecycle code.
public static class TowerStatusReadabilityEditor
{
    [MenuItem("Tools/ChaosDice/UI/Apply Tower Status Readability")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play Mode before applying tower overlay layout.");
            return;
        }
        var quote = Resources.FindObjectsOfTypeAll<RectTransform>().FirstOrDefault(x =>
            x.name == "Quoting" && x.gameObject.scene.IsValid() &&
            x.parent != null && x.parent.name == "TowerUpgradeSheet");
        if (quote == null) { Debug.LogError("TowerUpgradeSheet/Quoting missing."); return; }
        var axis = quote.GetComponentsInChildren<RectTransform>(true).First(x => x.name == "AxisSection");
        Undo.RegisterFullObjectHierarchyUndo(quote.gameObject, "Tower status readability");
        var font = axis.GetComponentsInChildren<TMP_Text>(true).First().font;
        // Extra vertical room for selected branches and a wider-than-original row step.
        Place(axis, 0f, 37.5f, 1080f, 520f);
        Place(quote.Find("BoardRailSection").GetComponent<RectTransform>(), 0f, -380f, 1080f, 303.52f);
        for (var i = 0; i < 4; i++)
        {
            var row = axis.GetComponentsInChildren<RectTransform>(true).First(x => x.name == "Axis_" + i);
            Place(row, -186f, 115f - i * 88f, 612f, 66f);
            Place(row.Find("AxisIcon_" + i).GetComponent<RectTransform>(), -278f, 0f, 52f, 52f);
            var label = row.Find("AxisLabel_" + i).GetComponent<RectTransform>();
            Place(label, -142f, 13f, 210f, 46f);
            Configure(label.GetComponentInChildren<TMP_Text>(true), 36f, TextAlignmentOptions.Left);
            var value = row.Find("AxisValue_" + i).GetComponent<RectTransform>();
            Place(value, 133f, 13f, 326f, 46f);
            Configure(value.GetComponentInChildren<TMP_Text>(true), 40f, TextAlignmentOptions.Right);
            Place(row.Find("AxisTrack_" + i).GetComponent<RectTransform>(), 24f, -24f, 540f, 10f);
        }
        var note = axis.GetComponentsInChildren<RectTransform>(true).First(x => x.name == "AxisNote");
        note.gameObject.SetActive(true);
        Place(note, -186f, -218f, 612f, 40f);
        Configure(note.GetComponentInChildren<TMP_Text>(true), 36f, TextAlignmentOptions.Left);
        quote.GetComponentsInChildren<Transform>(true).First(x => x.name == "PathChip").gameObject.SetActive(false);
        // Remove only the retired local payment widget; shared draft commands stay intact.
        var oldPay = quote.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "UPGRADE_PAY");
        if (oldPay != null) Undo.DestroyObjectImmediate(oldPay.gameObject);
        var action = quote.Find("ActionSection");
        var price = axis.Find("PriceBox") as RectTransform;
        if (price == null) price = action.Find("PriceBox") as RectTransform;
        if (price.parent != axis) Undo.SetTransformParent(price, axis, "Restore right upgrade cost column");
        Place(price, 324f, .054f, 352f, 379.118f);
        Place(price.Find("PriceTitle").GetComponent<RectTransform>(), 0f, 129f, 300f, 44f);
        Place(price.Find("PriceAfter").GetComponent<RectTransform>(), 0f, -148f, 280f, 40f);
        Place(price.Find("PriceValue").GetComponent<RectTransform>(), 0f, -39f, 267.891f, 92f);
        Place(price.Find("BranchChip").GetComponent<RectTransform>(), 0f, 62f, 260f, 68f);
        Place(price.Find("PriceDivider").GetComponent<RectTransform>(), 0f, -109f, 280f, 3f);
        price.Find("PriceDivider").gameObject.SetActive(true);
        var sell = quote.GetComponentsInChildren<Transform>(true).First(x => x.name == "SellButton");
        var sellText = sell.GetComponentInChildren<TMP_Text>(true);
        sellText.text = System.Text.RegularExpressions.Regex.Replace(sellText.text, "^(SELL|\uD314\uAE30)", "\uD310\uB9E4");
        var root = axis.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(x => x.name == "SelectedBranches");
        if (root == null) root = NewRect(axis, "SelectedBranches");
        Place(root, -186f, 203f, 612f, 102f);
        Text(root, "Heading", "\uC120\uD0DD \uAC08\uB798", font, -205f, 27f, 202f, 48f);
        var empty = root.Find("Empty");
        if (empty != null) empty.gameObject.SetActive(false);
        for (var i = 0; i < 2; i++)
        {
            var row = root.Find("Branch_" + i) as RectTransform;
            if (row == null) row = NewRect(root, "Branch_" + i);
            Place(row, -153f + i * 306f, -18f, 306f, 52f);
            var icon = row.Find("Icon") as RectTransform;
            if (icon == null)
            {
                icon = NewRect(row, "Icon");
                var image = Undo.AddComponent<UnityEngine.UI.Image>(icon.gameObject);
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            Place(icon, -126f, 0f, 52f, 52f);
            Text(row, "Name", "", font, 24f, 0f, 238f, 52f);
            row.gameObject.SetActive(false);
        }
        root.gameObject.SetActive(false);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(quote.gameObject.scene);
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Tower status readability");
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Text(Transform parent, string name, string content, TMP_FontAsset font,
        float x, float y, float w, float h)
    {
        var rect = parent.Find(name) as RectTransform;
        if (rect == null) rect = NewRect(parent, name);
        var text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        text.font = font;
        text.text = content;
        text.color = new Color32(56, 40, 27, 255);
        Configure(text, 44f, TextAlignmentOptions.Left);
        Place(rect, x, y, w, h);
    }

    private static void Configure(TMP_Text text, float size, TextAlignmentOptions alignment)
    {
        text.fontSize = size;
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Truncate;
        text.alignment = alignment;
        text.margin = Vector4.zero;
        text.raycastTarget = false;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
