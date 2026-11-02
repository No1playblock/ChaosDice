#if UNITY_EDITOR
using System;
using System.Linq;
using ChaosDice;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class GambleIncomeRowsAuthoring
{
    [MenuItem("Tools/ChaosDice/Gamble/Author Income Row Template")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Apply in Edit Mode.");
        var view = Resources.FindObjectsOfTypeAll<GambleSettlementView>().Single(v => v.gameObject.scene.IsValid());
        var owner = view.ReceiptFactors;
        var scroll = view.Art.Find("FactorScroll").GetComponent<ScrollRect>();
        var viewport = scroll.viewport;
        if (viewport.Find("IncomeContent") != null) return;
        Undo.RegisterFullObjectHierarchyUndo(scroll.gameObject, "Author gamble income rows");
        Undo.RecordObject(owner, "Wire income row references");
        var content = Rect("IncomeContent", viewport);
        var explanation = viewport.Find("AppliedFactors");
        Undo.SetTransformParent(explanation, content, "Preserve existing factor explanation");
        var row = Rect("IncomeRowTemplate", content);
        var label = UnityEngine.Object.Instantiate(view.Amount, row, false);
        Undo.RegisterCreatedObjectUndo(label.gameObject, "Author income label");label.name = "Label";
        var amount = UnityEngine.Object.Instantiate(view.Amount, row, false);
        Undo.RegisterCreatedObjectUndo(amount.gameObject, "Author income amount");amount.name = "Amount";
        // Measure the existing total's numeric-column start. Keep the scene's font/material/style.
        var width = viewport.rect.width;
        var split = view.Amount.GetPreferredValues("정산액    0").x - view.Amount.GetPreferredValues("0").x;
        Configure(label, 0, split - 8, 0);
        Configure(amount, split, width - split, 0);
        var source = view.Art.Cast<Transform>().First(t => t.name.StartsWith("ReceiptDivider"));
        var divider = UnityEngine.Object.Instantiate((RectTransform)source, row, false);
        Undo.RegisterCreatedObjectUndo(divider.gameObject, "Author income divider");divider.name = "Divider";
        var originalDividerOffset = ((RectTransform)source).anchoredPosition.y - view.Amount.rectTransform.anchoredPosition.y;
        divider.anchorMin = new Vector2(.5f, 1);divider.anchorMax = new Vector2(.5f, 1);
        divider.sizeDelta = new Vector2(((RectTransform)source).rect.width, ((RectTransform)source).rect.height);
        divider.anchoredPosition = new Vector2(0, -view.Amount.rectTransform.rect.height * .5f + originalDividerOffset);
        var component = Undo.AddComponent<GambleIncomeRow>(row.gameObject);
        var so = new SerializedObject(component);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("amount").objectReferenceValue = amount;
        so.FindProperty("divider").objectReferenceValue = divider;
        so.FindProperty("minimumHeight").floatValue = view.Amount.rectTransform.rect.height;
        so.FindProperty("rowSpacing").floatValue = Mathf.Abs(view.Amount.rectTransform.anchoredPosition.y - view.Net.rectTransform.anchoredPosition.y) - view.Amount.rectTransform.rect.height;
        so.FindProperty("dividerOffset").floatValue = view.Amount.rectTransform.rect.height * .5f + originalDividerOffset;
        so.ApplyModifiedProperties();
        AlignListToTotals(view, scroll);
        row.gameObject.SetActive(false);
        var refs = new SerializedObject(owner);
        refs.FindProperty("rowContent").objectReferenceValue = content;
        refs.FindProperty("rowTemplate").objectReferenceValue = component;
        refs.ApplyModifiedProperties();scroll.content = content;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
    }
    [MenuItem("Tools/ChaosDice/Gamble/Align Income Rows With Totals")]
    public static void Align()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Apply in Edit Mode.");
        var view = Resources.FindObjectsOfTypeAll<GambleSettlementView>().Single(v => v.gameObject.scene.IsValid());
        var scroll = view.Art.Find("FactorScroll").GetComponent<ScrollRect>();
        var template = scroll.content.Find("IncomeRowTemplate");
        var width = scroll.viewport.rect.width;
        var split = view.Amount.GetPreferredValues("정산액    0").x - view.Amount.GetPreferredValues("0").x;
        foreach (var name in new[] { "Label", "Amount" })
        {
            var t = template.Find(name).GetComponent<TMP_Text>();
            Undo.RecordObject(t.rectTransform, "Align income numeric column with total");
            var left = name == "Label";
            t.rectTransform.sizeDelta = new Vector2(left ? split - 8 : width - split, t.rectTransform.sizeDelta.y);
            t.rectTransform.anchoredPosition = new Vector2(left ? 0 : split, t.rectTransform.anchoredPosition.y);
        }
        AlignListToTotals(view, scroll);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
    }
    private static void AlignListToTotals(GambleSettlementView view, ScrollRect scroll)
    {
        var r = (RectTransform)scroll.transform;
        Undo.RecordObject(r, "Align income first row with existing total row");
        r.anchoredPosition = new Vector2(r.anchoredPosition.x,
            -(view.Art.rect.height * .5f - view.Amount.rectTransform.anchoredPosition.y - view.Amount.rectTransform.rect.height * .5f));
    }
    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go, "Author income row layout");
        var r = (RectTransform)go.transform;r.SetParent(parent, false);
        r.anchorMin = new Vector2(0, 1);r.anchorMax = Vector2.one;r.pivot = new Vector2(.5f, 1);
        r.sizeDelta = Vector2.zero;return r;
    }
    private static void Configure(TMP_Text text, float x, float width, float y)
    {
        text.text = "";text.enableAutoSizing = false;text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;text.raycastTarget = false;
        var r = text.rectTransform;r.anchorMin = r.anchorMax = new Vector2(0, 1);r.pivot = new Vector2(0, .5f);
        r.sizeDelta = new Vector2(width, r.rect.height);r.anchoredPosition = new Vector2(x, y);
    }
}
#endif
