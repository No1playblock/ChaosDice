using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ChaosDice
{
    // A runtime child of each pooled enemy view. The status channel owns visibility.
    public sealed class EnemyStatusVisual : MonoBehaviour
    {
        private GameObject[] badges;
        private TextMeshProUGUI[] values;
        private int semanticMask;
        private RectTransform rowRoot, healthBar;
        private Canvas rowCanvas;
        private readonly Vector3[] barCorners = new Vector3[4];
        private const float IconSize = 60f, BarGap = 8f, CellPitch = 96f, ValueWidth = 84f;

        // The pool supplies the bar that actually belongs to this enemy, after positioning it.
        // Geometry is runtime-owned and follows both pooled enemy sizes without a guessed head Y.
        public void BindHealthBar(RectTransform bar)
        {
            healthBar = bar;
            RefreshRowLayout();
        }

        private void RefreshRowLayout()
        {
            if (rowRoot == null) return;
            var source = healthBar != null ? healthBar.GetComponentInParent<Canvas>() : transform.GetComponentInParent<Canvas>();
            while (source != null && !source.overrideSorting && !source.isRootCanvas)
                source = source.transform.parent != null ? source.transform.parent.GetComponentInParent<Canvas>() : null;
            if (source != null)
            {
                if (rowCanvas.sortingLayerID != source.sortingLayerID) rowCanvas.sortingLayerID = source.sortingLayerID;
                if (rowCanvas.sortingOrder != source.sortingOrder + 1) rowCanvas.sortingOrder = source.sortingOrder + 1;
            }
            // Explicit sorting survives both HP overlay SetAsLastSibling and pool reparenting.
            if (!rowCanvas.overrideSorting) rowCanvas.overrideSorting = true;
            var top = rowRoot.rect.yMax - BarGap;
            if (healthBar != null && healthBar.gameObject.activeInHierarchy)
            {
                healthBar.GetWorldCorners(barCorners);
                top = Mathf.Min(rowRoot.InverseTransformPoint(barCorners[0]).y,
                    rowRoot.InverseTransformPoint(barCorners[3]).y) - BarGap;
            }
            var y = top - IconSize * .5f - rowRoot.rect.yMax;
            // Keep the enlarged icon/value footprint beside the body, leaving the face
            // and central damage-number channel clear. Near a screen edge use the inner side.
            var side = rowRoot.rect.width * .5f + Mathf.Max(IconSize, ValueWidth) * .5f + BarGap;
            var rootCanvas = source != null ? source.rootCanvas : null;
            var camera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
            var leftFits = FitsStatusColumn(-side, camera);
            var rightFits = FitsStatusColumn(side, camera);
            var count = 0;
            for (var i = 0; i < badges.Length; i++) if (badges[i].activeSelf) count++;
            var shown = 0;
            for (var rank = 0; rank < DisplayPriority.Length; rank++)
            {
                var badge = badges[DisplayPriority[rank]];
                if (!badge.activeSelf) continue;
                float x;
                if (count > 1 && leftFits && rightFits)
                    x = shown == 0 ? -side : shown == 1 ? side
                        : FitsStatusColumn(side + CellPitch, camera) ? side + CellPitch : -side - CellPitch;
                else x = (rightFits ? 1f : -1f) * (side + shown * CellPitch);
                ((RectTransform)badge.transform).anchoredPosition = new Vector2(x, y);
                shown++;
            }
        }

        private bool FitsStatusColumn(float x, Camera camera)
        {
            var half = Mathf.Max(IconSize, ValueWidth) * .5f;
            var left = RectTransformUtility.WorldToScreenPoint(camera, rowRoot.TransformPoint(new Vector3(x - half, 0, 0))).x;
            var right = RectTransformUtility.WorldToScreenPoint(camera, rowRoot.TransformPoint(new Vector3(x + half, 0, 0))).x;
            return left >= Screen.safeArea.xMin + BarGap && right <= Screen.safeArea.xMax - BarGap;
        }
        public void SetActualRuleStates(float burnRemaining, bool vulnerable, bool marked)
        {
            semanticMask=(burnRemaining>0?32:0)|(vulnerable?64:0)|(marked?128:0);
            if(values!=null) {values[5].text=burnRemaining>0?burnRemaining.ToString("0.0")+"s":"";values[6].text="";values[7].text="";}
        }

        public static int VisibleMask(StatusKind kinds, bool cold, bool alsoStunned = false)
        {
            var mask = 0;
            if ((kinds & StatusKind.Slow) != 0) mask |= 1;
            if ((kinds & StatusKind.Stop) != 0) mask |= cold ? 2 : 4;
            if (alsoStunned && (kinds & StatusKind.Stop) != 0) mask |= 4;
            if ((kinds & StatusKind.Dot) != 0) mask |= 8;
            if ((kinds & StatusKind.Displace) != 0) mask |= 16;
            return mask;
        }

        private static readonly int[] DisplayPriority = { 1, 2, 7, 6, 5, 0, 3, 4 };

        public void Render(StatusKind kinds, bool cold, bool alsoStunned = false)
        {
            if (badges == null) CreateBadges();
            var mask = VisibleMask(kinds, cold, alsoStunned);
            mask |= semanticMask;
            if((semanticMask&32)!=0) mask &= ~8;
            mask &= ~16; // Displacement stays in the status model; its movement needs no badge or slot.
            var count = 0;
            for (var i = 0; i < 8; i++) if ((mask & (1 << i)) != 0) count++;
            count = Mathf.Min(count, 3);
            for (var i = 0; i < badges.Length; i++) badges[i].SetActive(false);
            var shown = 0;
            for (var rank = 0; rank < DisplayPriority.Length && shown < count; rank++)
            {
                var index = DisplayPriority[rank];
                if ((mask & (1 << index)) == 0) continue;
                var rect = (RectTransform)badges[index].transform;
                rect.anchoredPosition = new Vector2((shown++ - (count - 1) * 0.5f) * CellPitch, rect.anchoredPosition.y);
                rect.localRotation = Quaternion.identity;
                badges[index].SetActive(true);
            }
            rowRoot.gameObject.SetActive(count > 0);
            RefreshRowLayout();
        }
        public void RenderValues(EnemyStatusSystem status, int enemyId)
        {
            if (values == null || status == null) return;
            values[0].text = FormatStatus(status.GetCategoryMagnitude(enemyId, StatusKind.Slow, StatusCategory.Branch) * 100f, status.GetSlowReduction(enemyId) * 100f, "%");
            values[1].text = FormatStatus(status.GetCategoryRemaining(enemyId, StatusKind.Stop, StatusCategory.Branch, 34), status.GetStopRemaining(enemyId, 34), "s");
            values[2].text = FormatStatus(status.GetCategoryRemaining(enemyId, StatusKind.Stop, StatusCategory.Branch, 34, true), status.GetStopRemaining(enemyId, 34, true), "s");
            values[3].text = FormatStatus(status.GetCategoryRemaining(enemyId, StatusKind.Dot, StatusCategory.Branch), status.GetRemaining(enemyId, StatusKind.Dot), "s");
            values[4].text = string.Empty;
        }

        private static string FormatStatus(float baseline, float total, string suffix)
        {
            return new StatContribution(baseline, total).Format(suffix).Replace("246B3A", "41D9A6").Replace("A83226", "F27970");
        }

        public void RenderDotDuration(float remaining)
        {
            if (values != null && remaining > 0f) values[3].text = "합계 " + remaining.ToString("0.0") + "s";
        }

        private void CreateBadges()
        {
            badges = new GameObject[8];
            values = new TextMeshProUGUI[8];
            var root = new GameObject("EnemyStatusLayer", typeof(RectTransform), typeof(Canvas));
            root.layer = gameObject.layer;
            rowRoot = (RectTransform)root.transform;
            rowRoot.SetParent(transform, false);
            rowRoot.anchorMin = Vector2.zero; rowRoot.anchorMax = Vector2.one;
            rowRoot.offsetMin = rowRoot.offsetMax = Vector2.zero;
            rowCanvas = root.GetComponent<Canvas>();
            rowCanvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var names = new[] { "SlowRing", "FrozenDiamond", "StunOrbit", "DotSquare", "PushBar", "Burn", "Vulnerable", "Mark" };
            var artKeys=new[]{"status_slow","status_freeze","status_stun","status_dot_generic","status_push","status_burn","status_vulnerable","status_mark"};
            for (var i = 0; i < badges.Length; i++)
            {
                var go = new GameObject(names[i], typeof(RectTransform), typeof(CombatReadabilityGraphic));
                go.transform.SetParent(rowRoot, false);
                go.layer = gameObject.layer;
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f,1f);
                rect.sizeDelta = new Vector2(IconSize,IconSize);
                rect.localRotation = Quaternion.identity;
                var image = go.GetComponent<CombatReadabilityGraphic>();
                if(i<5)image.SetGlyph((CombatReadabilityGraphic.Glyph)((int)CombatReadabilityGraphic.Glyph.Slow + i));
                image.sprite=AugmentUnifiedArt.Load(artKeys[i]);image.preserveAspect=true;
                image.color = Color.white; image.raycastTarget = false;
                badges[i] = go;
                var label = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
                label.transform.SetParent(go.transform, false);
                var value = label.GetComponent<TextMeshProUGUI>();
                value.fontSize = 18f; value.color = Color.white; value.alignment = TextAlignmentOptions.Center;
                value.outlineWidth = 0.25f; value.raycastTarget = false;
                value.textWrappingMode = TextWrappingModes.NoWrap;
                value.rectTransform.anchoredPosition = new Vector2(0f, -(IconSize * .5f + 2f + 12f));
                value.rectTransform.sizeDelta = new Vector2(ValueWidth, 24f);
                values[i] = value;

            }
        }

        private void OnDisable()
        {
            if (badges == null) return;
            semanticMask=0;
            healthBar=null;
            foreach (var badge in badges) badge.SetActive(false);
            rowRoot.gameObject.SetActive(false);
        }
    }
}
