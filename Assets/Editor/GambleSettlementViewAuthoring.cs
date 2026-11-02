using System.Linq;
using ChaosDice;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class GambleSettlementViewAuthoring
{
    [MenuItem("Tools/ChaosDice/Gamble/Create Authored Receipt If Missing")]
    public static void CreateIfMissing()
    {
        if (EditorApplication.isPlaying) return;
        var host = Object.FindFirstObjectByType<ChaosDiceRuntimeUI>();
        if (host == null) throw new System.InvalidOperationException("ChaosDiceRuntimeUI is missing.");
        var existing = host.GetComponentsInChildren<GambleSettlementView>(true).FirstOrDefault();
        if (existing != null) { Selection.activeGameObject = existing.gameObject; return; }
        var canvas = host.GetComponentsInChildren<Canvas>(true).First(c => c.name == "ChaosDiceCanvas");
        var skin = host.GetComponent<ChaosDiceUiSkin>();
        var hud = host.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(i => i.name == "GoldIcon" && i.transform.parent.name == "GoldPanel");
        var hudGold = hud.transform.parent.Find("GoldCard").GetComponentInChildren<TMP_Text>(true);
        var layer = Rect(canvas.transform, "GambleSettlementLayer", Vector2.zero);
        Undo.RegisterCreatedObjectUndo(layer.gameObject, "Create authored settlement receipt");
        Stretch(layer);
        var sort = layer.gameObject.AddComponent<Canvas>();
        sort.overrideSorting = true; sort.sortingOrder = 54; sort.sortingLayerID = canvas.sortingLayerID;
        layer.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var view = layer.gameObject.AddComponent<GambleSettlementView>();
        SetReference(view, "card", Rect(layer, "SettlementResultCard", new Vector2(360, 360f * 1226 / 1143)));
        view.Card.anchorMin = view.Card.anchorMax = new Vector2(1, .4f);
        view.Card.anchoredPosition = new Vector2(-204, 0);
        SetReference(view, "group", view.Card.gameObject.AddComponent<CanvasGroup>());
        SetReference(view, "art", Rect(view.Card, "Art", Vector2.zero)); Stretch(view.Art);
        var paper = view.Art.gameObject.AddComponent<UnityEngine.UI.Image>();
        paper.sprite = skin.GambleSettlementReceipt; paper.type = UnityEngine.UI.Image.Type.Simple;
        paper.preserveAspect = true; paper.raycastTarget = false;
        SetReference(view, "amount", Text(view.Art, "Amount", new Vector2(0, 94), hudGold, "정산액"));
        SetReference(view, "net", Text(view.Art, "Net", new Vector2(0, 14), hudGold, "순손익"));
        foreach (var y in new[] { 54f, -26f })
        {
            var line = MakeImage(view.Art, "ReceiptDivider" + y, new Vector2(-68, 2));
            line.color = new Color32(45, 37, 28, 255);
            line.rectTransform.anchorMin = new Vector2(0, .5f); line.rectTransform.anchorMax = new Vector2(1, .5f);
            line.rectTransform.anchoredPosition = new Vector2(0, y);
        }
        SetReference(view, "pile", Rect(view.Art, "SettlementCoinPile", new Vector2(160, 84)));
        view.Pile.anchorMin = view.Pile.anchorMax = new Vector2(.5f, 0);
        view.Pile.anchoredPosition = new Vector2(-65, 28);
        SetReference(view, "sourceCoin", MakeImage(view.Pile, "SettlementSourceCoin", new Vector2(40, 40)));
        view.SourceCoin.sprite = hud.sprite; view.SourceCoin.color = Color.clear;
        for (var i = 0; i < 12; i++)
        {
            var row = i < 5 ? 0 : i < 9 ? 1 : 2;
            var column = i < 5 ? i : i < 9 ? i - 5 : i - 9;
            view.PileCoins[i] = MakeImage(view.Pile, "PileCoin" + i, new Vector2(36, 36));
            view.PileCoins[i].sprite = hud.sprite;
            view.PileCoins[i].rectTransform.anchoredPosition = new Vector2((column - (4 - row) * .5f) * 27, row * 22 - 20);
            view.FlyingCoins[i] = MakeImage(layer, "SettlementFlyingCoin" + i, new Vector2(36, 36));
            view.FlyingCoins[i].sprite = hud.sprite; view.FlyingCoins[i].enabled = false;
        }
        var close = MakeImage(view.Card, "Close", new Vector2(64, 56));
        close.color = Color.clear; close.canvasRenderer.cullTransparentMesh = false; close.raycastTarget = true;
        close.rectTransform.anchorMin = close.rectTransform.anchorMax = Vector2.one;
        close.rectTransform.anchoredPosition = new Vector2(-32, -28);
        var icon = MakeImage(close.transform, "Icon", new Vector2(28, 28));
        icon.sprite = skin.InGameProfileCloseButton != null ? skin.InGameProfileCloseButton : skin.ProfileCloseButton;
        SetReference(view, "close", close.gameObject.AddComponent<UnityEngine.UI.Button>());
        view.Close.targetGraphic = close; view.Close.transition = UnityEngine.UI.Selectable.Transition.None;
        SetReference(view, "hudIcon", hud.rectTransform); SetReference(view, "hudGold", hudGold);
        Undo.RecordObject(host, "Bind authored receipt");
        var so = new SerializedObject(host); so.FindProperty("gambleSettlementView").objectReferenceValue = view; so.ApplyModifiedProperties();
        view.Card.gameObject.SetActive(false);
        ExpandCoinPool(view);
        Selection.activeGameObject = view.Card.gameObject;
        // The caller explicitly saves the scene after reviewing; this tool never saves it.
    }

    [MenuItem("Tools/ChaosDice/Gamble/Expand Authored Coin Pool")]
    public static void ExpandAuthoredCoinPool()
    {
        if(EditorApplication.isPlaying) return;
        var view=Resources.FindObjectsOfTypeAll<GambleSettlementView>().FirstOrDefault(v=>v.gameObject.scene.IsValid());
        if(view==null) throw new System.InvalidOperationException("Authored GambleSettlementView is missing.");
        ExpandCoinPool(view);
        Selection.activeGameObject=view.gameObject;
        // Deliberate editor tool only. It registers Undo and never saves the scene.
    }

    private static void ExpandCoinPool(GambleSettlementView view)
    {
        if(view.Pile==null || view.PileCoins==null || view.PileCoins.Length==0 || view.PileCoins[0]==null
            || view.FlyingCoins==null || view.FlyingCoins.Length==0 || view.FlyingCoins[0]==null)
            throw new System.InvalidOperationException("Author the receipt coin templates before expanding its pool.");
        Undo.RecordObject(view,"Expand authored settlement coin references");
        var pileTemplate=view.PileCoins[0];var flyingTemplate=view.FlyingCoins[0];
        var oldPile=view.PileCoins.Length;var oldFlying=view.FlyingCoins.Length;
        var so=new SerializedObject(view);var piles=so.FindProperty("pileCoins");var flights=so.FindProperty("flyingCoins");
        piles.arraySize=flights.arraySize=GambleSettlementView.CoinPoolLimit;
        for(var i=0;i<GambleSettlementView.CoinPoolLimit;i++)
        {
            if(i>=oldPile || piles.GetArrayElementAtIndex(i).objectReferenceValue==null)
            {
                var existing=view.Pile.Find("PileCoin"+i);
                var coin=existing!=null ? existing.GetComponent<UnityEngine.UI.Image>() : CloneCoin(pileTemplate,view.Pile,"PileCoin"+i);
                if(existing==null)
                {
                    var angle=i*2.399963f;var radius=18+((i*17)%37);
                    coin.rectTransform.anchoredPosition=new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*25+5);
                }
                piles.GetArrayElementAtIndex(i).objectReferenceValue=coin;
            }
            if(i>=oldFlying || flights.GetArrayElementAtIndex(i).objectReferenceValue==null)
            {
                var existing=view.transform.Find("SettlementFlyingCoin"+i);
                var coin=existing!=null ? existing.GetComponent<UnityEngine.UI.Image>() : CloneCoin(flyingTemplate,view.transform,"SettlementFlyingCoin"+i);
                if(existing==null)coin.enabled=false;
                flights.GetArrayElementAtIndex(i).objectReferenceValue=coin;
            }
        }
        so.ApplyModifiedProperties();
    }

    private static UnityEngine.UI.Image CloneCoin(UnityEngine.UI.Image template,Transform parent,string name)
    {
        var clone=Object.Instantiate(template.gameObject,parent,false);clone.name=name;
        Undo.RegisterCreatedObjectUndo(clone,"Expand authored settlement coins");
        return clone.GetComponent<UnityEngine.UI.Image>();
    }

    private static void SetReference(GambleSettlementView view, string name, Object value)
    {
        var serialized = new SerializedObject(view);
        serialized.FindProperty(name).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 size)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.sizeDelta = size;
        return r;
    }
    private static void Stretch(RectTransform r)
    { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    private static UnityEngine.UI.Image MakeImage(Transform parent, string name, Vector2 size)
    {
        var image = Rect(parent, name, size).gameObject.AddComponent<UnityEngine.UI.Image>();
        image.preserveAspect = true; image.raycastTarget = false; return image;
    }
    private static TMP_Text Text(Transform parent, string name, Vector2 position, TMP_Text fontSource, string label)
    {
        var r = Rect(parent, name, new Vector2(304, 64)); r.anchoredPosition = position;
        var t = r.gameObject.AddComponent<TextMeshProUGUI>(); t.font = fontSource.font; t.fontSharedMaterial = fontSource.fontSharedMaterial;
        t.fontSize = 40; t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 40;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.alignment = TextAlignmentOptions.MidlineLeft;
        t.color = new Color32(45, 37, 28, 255); t.raycastTarget = false; t.text = label; return t;
    }
}
