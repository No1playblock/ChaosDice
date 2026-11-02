using System.Linq;
using ChaosDice;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class NicknameSetupEditor
{
    [MenuItem("Tools/ChaosDice/UI/Create Missing Nickname Setup")]
    public static void Create()
    {
        if (EditorApplication.isPlaying) return;
        var canvas = Resources.FindObjectsOfTypeAll<Canvas>().FirstOrDefault(c => c.name == "ChaosDiceCanvas" && c.gameObject.scene.IsValid());
        if (canvas == null) { Debug.LogError("[NicknameSetup] Existing ChaosDiceCanvas required."); return; }
        if (canvas.transform.Find("NicknameSetup") != null) return; // Create only; never re-author a user's panel.
        var font = canvas.GetComponentsInChildren<TMP_Text>(true).Select(t => t.font).FirstOrDefault(f => f != null);
        var skin = Object.FindFirstObjectByType<ChaosDiceUiSkin>();
        var root = Rect(canvas.transform, "NicknameSetup", 0, 0, 1080, 1920);
        Stretch(root);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create nickname setup");
        var view = root.gameObject.AddComponent<NicknameSetupView>();
        var overlay = Rect(root, "Overlay", 0, 0, 1080, 1920); Stretch(overlay);
        var scrim = Image(overlay, "BG_Scrim", 0, 0, 1080, 1920, null); Stretch(scrim.rectTransform);
        scrim.color = new Color(0.08f, 0.07f, 0.06f, 0.55f); scrim.raycastTarget = true;
        var viewport = Rect(overlay, "SafeViewport", 0, 0, 1080, 1920); Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "ScrollingContent", 0, 0, 900, 840);
        var scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = content;
        scroll.horizontal = scroll.vertical = false; scroll.movementType = ScrollRect.MovementType.Clamped;
        var card = Image(content, "Card", 0, 0, 900, 840, Load("Assets/Art/UIAssets/friendaddSheet/panel_bottom_sheet_9slice.png"));
        card.raycastTarget = true;
        var avatar = Image(card.transform, "Avatar", 0, 300, 180, 180, Load(AvatarCatalog.Get(AvatarCatalog.DefaultAvatarId).AssetPath));
        avatar.preserveAspect = true;
        Text(card.transform, "Title", NicknameSetupText.Get("title"), 0, 145, 760, 80, 64, font);
        Text(card.transform, "Description", NicknameSetupText.Get("description"), 0, 65, 760, 50, 36, font);
        var fieldBg = Image(card.transform, "Input", 0, -45, 760, 150, Load("Assets/Art/UIAssets/friendaddSheet/panel_friend_code_input_9slice.png"));
        fieldBg.raycastTarget = true;
        var field = fieldBg.gameObject.AddComponent<TMP_InputField>();
        var textArea = Rect(fieldBg.transform, "TextArea", 0, 0, 696, 140); textArea.gameObject.AddComponent<RectMask2D>();
        var value = Text(textArea, "Value", "", 0, 0, 696, 140, 56, font); value.alignment = TextAlignmentOptions.MidlineLeft;
        var placeholder = Text(textArea, "Placeholder", NicknameSetupText.Get("input_placeholder"), 0, 0, 696, 140, 56, font);
        placeholder.alignment = TextAlignmentOptions.MidlineLeft; placeholder.color = new Color(.45f,.4f,.35f);
        field.textViewport = textArea; field.textComponent = value; field.placeholder = placeholder;
        field.targetGraphic = fieldBg; field.lineType = TMP_InputField.LineType.SingleLine;
        field.characterLimit = 12; field.richText = false; field.onFocusSelectAll = false;
        var hint = Text(card.transform, "Hint", NicknameSetupText.Get("short"), -45, -140, 670, 44, 28, font);
        var count = Text(card.transform, "Counter", "0/12", 340, -140, 80, 44, 22, font);
        Text(card.transform, "Policy", NicknameSetupText.Get("policy"), 0, -205, 760, 42, 28, font);
        var buttonBg = Image(card.transform, "Submit", 0, -315, 680, 150,
            skin != null ? skin.ButtonGameStart : Load("Assets/Art/UIAssets/friendaddSheet/button_send_request_9slice.png"));
        buttonBg.raycastTarget = true;
        var button = buttonBg.gameObject.AddComponent<Button>(); button.targetGraphic = buttonBg; button.interactable = false;
        var label = Text(buttonBg.transform, "Label", NicknameSetupText.Get("submit"), 0, 0, 640, 110, 44, font);
        var progress = Text(card.transform, "Progress", NicknameSetupText.Get("checking"), 0, -260, 620, 35, 28, font);
        progress.gameObject.SetActive(false);
        var so = new SerializedObject(view);
        Set(so,"overlay",overlay.gameObject); Set(so,"input",field); Set(so,"counter",count); Set(so,"hint",hint);
        Set(so,"buttonLabel",label); Set(so,"progress",progress); Set(so,"submit",button); Set(so,"safeViewport",viewport);
        Set(so,"scrollingContent",content); Set(so,"scroll",scroll); so.ApplyModifiedPropertiesWithoutUndo();
        overlay.gameObject.SetActive(false);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }
    private static void Set(SerializedObject so, string key, Object value) => so.FindProperty(key).objectReferenceValue = value;
    private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static RectTransform Rect(Transform parent, string name, float x,float y,float w,float h)
    {
        var go = new GameObject(name,typeof(RectTransform)); var r=go.GetComponent<RectTransform>();
        r.SetParent(parent,false); r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(w,h); return r;
    }
    private static void Stretch(RectTransform r) { r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero; }
    private static Image Image(Transform p,string n,float x,float y,float w,float h,Sprite sprite)
    {
        var image=Rect(p,n,x,y,w,h).gameObject.AddComponent<Image>(); image.sprite=sprite;
        image.type=UnityEngine.UI.Image.Type.Sliced; image.raycastTarget=false; return image;
    }
    private static TextMeshProUGUI Text(Transform p,string n,string text,float x,float y,float w,float h,float size,TMP_FontAsset font)
    {
        var label=Rect(p,n,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>(); label.font=font;
        label.text=text; label.fontSize=size; label.color=new Color(.1f,.09f,.08f); label.alignment=TextAlignmentOptions.Center;
        label.textWrappingMode=TextWrappingModes.NoWrap; label.raycastTarget=false; return label;
    }
}
