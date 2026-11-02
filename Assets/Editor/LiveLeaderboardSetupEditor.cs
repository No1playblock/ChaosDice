using System.Linq;
using ChaosDice;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class LiveLeaderboardSetupEditor
{
    [MenuItem("Tools/ChaosDice/UI/Connect Live Leaderboard")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) return;
        var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.name == "ChaosDiceCanvas" && c.gameObject.scene.IsValid());
        var root = canvas.transform.Find("Root/Leaderboard");
        if (root == null) throw new System.InvalidOperationException("Authored Leaderboard required");
        var content = root.Find("LeaderboardList/Viewport/Content");
        var scroll = root.Find("LeaderboardList").GetComponent<ScrollRect>();
        var font = root.GetComponentsInChildren<TMP_Text>(true).First(t => t.font != null).font;
        var view = root.GetComponent<LiveLeaderboardView>();
        if (view == null) view = Undo.AddComponent<LiveLeaderboardView>(root.gameObject);
        var status = root.Find("LiveAccountStatus");
        if (status == null) status = Label(root, "LiveAccountStatus", 0, -730, 880, 70, 28, font).transform;
        var button = root.Find("LiveAccountAction");
        if (button == null)
        {
            var go = new GameObject("LiveAccountAction", typeof(RectTransform), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(go, "Add leaderboard login");
            button = go.transform; button.SetParent(root, false);
            var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(760, 90); rect.anchoredPosition = new Vector2(0, -820);
            go.GetComponent<Image>().color = new Color32(240, 156, 0, 255);
            Label(button, "Label", 0, 0, 740, 80, 34, font).text = "Google Play Games 로그인";
        }
        var so = new SerializedObject(view);
        Set(so, "content", content); Set(so, "scroll", scroll);
        Set(so, "rowPrefab", Resources.Load<GameObject>("UI/Rows/LeaderboardRankRow"));
        Set(so, "myRankRow", root.Find("MyRankRow").gameObject);
        Set(so, "status", status.GetComponent<TMP_Text>()); Set(so, "accountAction", button.GetComponent<Button>());
        Set(so, "actionLabel", button.GetComponentInChildren<TMP_Text>());
        Set(so, "defaultPortrait", AssetDatabase.LoadAssetAtPath<Sprite>(AvatarCatalog.Get(AvatarCatalog.DefaultAvatarId).AssetPath));
        var skin = Object.FindFirstObjectByType<ChaosDiceUiSkin>();
        var badges = so.FindProperty("rankBadges"); badges.arraySize = 3;
        var sprites = new[] { skin.LeaderboardRank1Icon, skin.LeaderboardRank2Icon, skin.LeaderboardRank3Icon };
        for (int i=0; i<3; i++) badges.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        so.ApplyModifiedProperties();
        foreach (Transform child in content) { Undo.RecordObject(child.gameObject, "Hide sample row"); child.gameObject.SetActive(false); }
        Undo.RecordObject(root.Find("MyRankRow").gameObject, "Hide sample own rank"); root.Find("MyRankRow").gameObject.SetActive(false);
        status.GetComponent<TMP_Text>().text = "로그인하면 순위에 참여할 수 있어요.";
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        // Explicit editor command only. Scene saving is deliberately separate.
    }
    private static void Set(SerializedObject so, string name, Object value) => so.FindProperty(name).objectReferenceValue = value;
    private static TMP_Text Label(Transform parent, string name, float x, float y, float w, float h, float size, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(go, "Add leaderboard account text"); go.transform.SetParent(parent, false);
        var r=go.GetComponent<RectTransform>(); r.sizeDelta=new Vector2(w,h); r.anchoredPosition=new Vector2(x,y);
        var t=go.GetComponent<TMP_Text>(); t.font=font; t.fontSize=size; t.color=new Color32(24,24,24,255); t.alignment=TextAlignmentOptions.Center; t.raycastTarget=false;
        return t;
    }
}
