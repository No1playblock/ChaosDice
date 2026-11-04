using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed class LiveLeaderboardView : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private GameObject rowPrefab;
        [SerializeField] private GameObject myRankRow;
        [SerializeField] private TMP_Text status;
        [SerializeField, FormerlySerializedAs("accountAction")] private Button refreshButton;
        [SerializeField, FormerlySerializedAs("actionLabel")] private TMP_Text refreshLabel;
        [SerializeField] private Sprite defaultPortrait;
        [SerializeField] private Sprite[] rankBadges;
        [SerializeField] private float rowGap = 8;
        private readonly List<GameObject> pool = new List<GameObject>();
        private LiveLeaderboardFlow flow;
        private float lastRefresh = -100;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/ChaosDice/UI/Add Missing Leaderboard Status")]
        private static void AddMissingStatus()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode required.");
            var view=Resources.FindObjectsOfTypeAll<LiveLeaderboardView>().Single(v=>v.gameObject.scene.IsValid());
            if(view.status!=null)return;
            var existing=view.transform.Find("Status");
            var label=existing==null?null:existing.GetComponent<TMP_Text>();
            if(existing!=null&&label==null)throw new System.InvalidOperationException("Status must be a TMP label.");
            if(label==null)
            {
                label=Instantiate(view.refreshLabel,view.transform,false);
                UnityEditor.Undo.RegisterCreatedObjectUndo(label.gameObject,"Add leaderboard status");
                label.name="Status";label.gameObject.SetActive(true);label.text=string.Empty;
                label.raycastTarget=false;label.enableAutoSizing=false;
                label.alignment=TextAlignmentOptions.Left;
                label.textWrappingMode=TextWrappingModes.Normal;
                var rect=label.rectTransform;
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                rect.anchoredPosition=new Vector2(-55,602);rect.sizeDelta=new Vector2(750,88);
                rect.localScale=Vector3.one;
            }
            UnityEditor.Undo.RecordObject(view,"Bind leaderboard status");view.status=label;
            UnityEditor.EditorUtility.SetDirty(view);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            // Explicit create-only Undo tool; never called by lookup/lifecycle or auto-saved.
        }
#endif

        public void Bind(ILiveLeaderboardReader reader)
        {
            if (flow != null) return;
            flow = new LiveLeaderboardFlow(reader);
            flow.Changed += Render;
            refreshButton.onClick.AddListener(Refresh);
            scroll.onValueChanged.AddListener(OnScroll);
            if (isActiveAndEnabled) Open();
        }
        private void OnEnable() { AccountSessionEvents.Ready += AccountReady; if (flow != null) Open(); }
        private void OnDisable() => AccountSessionEvents.Ready -= AccountReady;
        private void OnDestroy()
        {
            if (flow != null) flow.Changed -= Render;
            if (refreshButton != null) refreshButton.onClick.RemoveListener(Refresh);
            if (scroll != null) scroll.onValueChanged.RemoveListener(OnScroll);
        }
        private void Update() => flow?.Tick(Time.unscaledDeltaTime);
        private void Open()
        {
            Render();
            if (AccountSessionEvents.IsRankEligible && Time.realtimeSinceStartup - lastRefresh >= 60) Refresh();
        }
        private void AccountReady() { if (flow != null) Refresh(); }
        private void Refresh()
        {
            if (flow == null || flow.Busy || !AccountSessionEvents.IsRankEligible) return;
            lastRefresh = Time.realtimeSinceStartup;
            flow.Refresh();
        }
        private void OnScroll(Vector2 value)
        {
            if (flow != null && AccountSessionEvents.IsRankEligible && value.y < .05f && flow.Error == null)
                flow.NextPage();
        }
        private void Render()
        {
            if (flow == null) return;
            bool ready = AccountSessionEvents.IsRankEligible;
            refreshButton.interactable = ready && !flow.Busy;
            refreshLabel.text = "새로고침";
            status.text = !ready ? "순위를 준비하는 중이에요."
                : flow.Busy ? "순위를 불러오는 중이에요."
                : flow.Error ?? (!flow.HasSnapshot ? "순위를 확인해 주세요." : flow.Rows.Count == 0 ? "아직 등록된 기록이 없어요."
                : AccountSessionEvents.Nickname + (flow.MyRank == null ? " · 아직 등록된 내 기록이 없어요." : " · 전체 순위"));
            for (int i = 0; i < flow.Rows.Count && ready; i++)
            {
                if (i >= pool.Count)
                {
                    var row = Instantiate(rowPrefab, content, false); row.name = "LiveRank" + i;
                    var rect = row.GetComponent<RectTransform>(); var source = rowPrefab.GetComponent<RectTransform>();
                    rect.anchoredPosition = source.anchoredPosition + Vector2.down * i * (source.sizeDelta.y + rowGap);
                    pool.Add(row);
                }
                pool[i].SetActive(true); Apply(pool[i], flow.Rows[i]);
            }
            for (int i = ready ? flow.Rows.Count : 0; i < pool.Count; i++) pool[i].SetActive(false);
            // The list extent follows server row count; authored row/viewport geometry is unchanged.
            var size = content.sizeDelta;
            size.y = Mathf.Max(scroll.viewport.rect.height, flow.Rows.Count * (rowPrefab.GetComponent<RectTransform>().sizeDelta.y + rowGap));
            content.sizeDelta = size;
            myRankRow.SetActive(ready && flow.HasSnapshot && flow.MyRank != null);
            if (myRankRow.activeSelf) Apply(myRankRow, flow.MyRank);
        }
        private static Transform Child(GameObject root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        private static void Text(GameObject root, string name, string value)
        {
            var label = Child(root, name)?.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = value;
        }
        private void Apply(GameObject row, LiveRankEntry entry)
        {
            Text(row, "Name", entry.EntityId == flow.MyRank?.EntityId ? AccountSessionEvents.Nickname : entry.Nickname);
            Text(row, "Rank", entry.Rank.ToString());
            if (Child(row, "WaveCount") != null) { Text(row, "WaveLabel", "웨이브"); Text(row, "WaveCount", entry.Waves.ToString()); }
            else Text(row, "Wave", "웨이브 " + entry.Waves);
            var badge = Child(row, "RankBadge"); var rank = Child(row, "Rank");
            bool hasBadge = entry.Rank <= 3 && rankBadges != null && rankBadges.Length >= entry.Rank && rankBadges[entry.Rank - 1] != null;
            if (badge != null) { badge.gameObject.SetActive(hasBadge); if (hasBadge) badge.GetComponent<Image>().sprite = rankBadges[entry.Rank - 1]; }
            if (rank != null) rank.gameObject.SetActive(!hasBadge);
            var portrait = Child(row, "PortraitImage")?.GetComponent<Image>();
            if (portrait != null && defaultPortrait != null) portrait.sprite = defaultPortrait;
            foreach (var button in row.GetComponentsInChildren<Button>(true)) button.gameObject.SetActive(false);
        }
    }
}
