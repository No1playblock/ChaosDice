#if UNITY_EDITOR
using System;
using System.Linq;
using ChaosDice;
using UnityEditor;
using UnityEngine;

public static class GambleReceiptClarityAuthoring
{
    [MenuItem("Tools/ChaosDice/Gamble/Apply Simplified Receipt Layout")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Apply in Edit Mode.");
        var view=Resources.FindObjectsOfTypeAll<GambleSettlementView>().Single(v=>v.gameObject.scene.IsValid());
        Undo.RegisterFullObjectHierarchyUndo(view.gameObject,"Simplify gamble receipt");
        // Keep references and authored typography; remove only the retired rows' space.
        view.Amount.gameObject.SetActive(false);
        var heading=view.Art.Find("FactorScroll/Viewport/IncomeContent/BonusHeading");
        if(heading!=null)heading.gameObject.SetActive(false);
        view.Card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,150);
        view.Art.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,view.Card.rect.height);
        view.Net.rectTransform.anchoredPosition=new Vector2(view.Net.rectTransform.anchoredPosition.x,-9);
        var divider=view.Art.Find("ReceiptDivider54") as RectTransform;
        if(divider!=null)divider.anchoredPosition=new Vector2(divider.anchoredPosition.x,37);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        // Explicit Undo command only; never invoked by runtime or automatically saved.
    }
}
#endif
