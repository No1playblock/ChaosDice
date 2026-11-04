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
        private RectTransform rowRoot, healthBar, body;
        private Canvas rowCanvas;
        private readonly Vector3[] barCorners = new Vector3[4];
        private const float IconSize = 60f, BarGap = 8f, CellPitch = 96f, ValueWidth = 84f;
        private static readonly System.Collections.Generic.List<EnemyStatusVisual> ActiveRows
            = new System.Collections.Generic.List<EnemyStatusVisual>(64);
        private Rect groupScreenBounds;
        private Vector2 neighborOffset;

        private void OnEnable()
        {
            var pooled = GetComponent<PooledView>();
            body = pooled != null && pooled.UiVisualRectTransform != null
                ? pooled.UiVisualRectTransform : transform as RectTransform;
            if (!ActiveRows.Contains(this)) ActiveRows.Add(this);
        }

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
            var bottom = rowRoot.rect.yMax + BarGap;
            if (healthBar != null && healthBar.gameObject.activeInHierarchy)
            {
                healthBar.GetWorldCorners(barCorners);
                bottom = Mathf.Max(rowRoot.InverseTransformPoint(barCorners[1]).y,
                    rowRoot.InverseTransformPoint(barCorners[2]).y) + BarGap;
            }
            // One compact owner-centred row above HP: 60px icons cannot fit in the
            // small gap below HP without covering the face. Values remain under their icons.
            var y = bottom + 26f + IconSize * .5f - rowRoot.rect.yMax;
            var rootCanvas = source != null ? source.rootCanvas : null;
            var camera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
            var count = 0;
            for (var i = 0; i < badges.Length; i++) if (badges[i].activeSelf) count++;
            if (count == 0) { groupScreenBounds = default; neighborOffset = Vector2.zero; return; }
            var half = ((count - 1) * CellPitch + ValueWidth) * .5f;
            var origin = RectTransformUtility.WorldToScreenPoint(camera, rowRoot.TransformPoint(Vector3.zero));
            var unit = RectTransformUtility.WorldToScreenPoint(camera, rowRoot.TransformPoint(Vector3.one)) - origin;
            var x = 0f;
            var bounds = GroupBounds(x, y, half, camera);
            var shift = Mathf.Max(0, Screen.safeArea.xMin + BarGap - bounds.xMin)
                - Mathf.Max(0, bounds.xMax - Screen.safeArea.xMax + BarGap);
            if (Mathf.Abs(unit.x) > .001f) x += shift / unit.x;
            bounds = GroupBounds(x, y, half, camera);
            // Stable instance ordering gives adjacent enemies separate rows without scene
            // searches or allocations. HP/body geometry and status priority are untouched.
            if (Mathf.Abs(unit.y) > .001f)
                for (var pass = 0; pass < ActiveRows.Count; pass++)
                {
                    var moved = false;
                    for (var i = 0; i < ActiveRows.Count; i++)
                    {
                        var other = ActiveRows[i];
                        if (other == null || other == this || other.GetInstanceID() >= GetInstanceID()
                            || other.groupScreenBounds.width <= 0 || !bounds.Overlaps(other.groupScreenBounds)) continue;
                        y += (other.groupScreenBounds.yMax + BarGap - bounds.yMin) / unit.y;
                        bounds = GroupBounds(x, y, half, camera); moved = true;
                    }
                    if (!moved) break;
                }
            // Start from the owner-relative baseline every refresh. Neighbor avoidance
            // cannot accumulate displacement, and never moves the enemy or its HP bar.
            if (Mathf.Abs(unit.x) > .001f && Mathf.Abs(unit.y) > .001f)
            {
                var offset = FindNeighborOffset(bounds, unit, camera);
                x += offset.x / unit.x; y += offset.y / unit.y;
                bounds = GroupBounds(x, y, half, camera);
            }
            groupScreenBounds = bounds;
            var shown = 0;
            for (var rank = 0; rank < DisplayPriority.Length; rank++)
            {
                var badge = badges[DisplayPriority[rank]];
                if (!badge.activeSelf) continue;
                ((RectTransform)badge.transform).anchoredPosition = new Vector2(x + (shown - (count - 1) * .5f) * CellPitch, y);
                shown++;
            }
        }

        private Vector2 FindNeighborOffset(Rect baseline, Vector2 unit, Camera camera)
        {
            var gap = BarGap * Mathf.Abs(unit.y);
            // Keep the last valid side until the baseline has a little more clearance.
            // This prevents edge jitter while an adjacent enemy walks past the row.
            var previous = neighborOffset;
            if (previous != Vector2.zero && !NeighborsClear(baseline, camera, gap * 2f, false)
                && CandidateClear(baseline, previous, unit, camera, gap)) return previous;
            neighborOffset = Vector2.zero;
            if (CandidateClear(baseline, Vector2.zero, unit, camera, gap)) return neighborOffset;

            var bestDistance = float.PositiveInfinity;
            var best = Vector2.zero;
            // Three candidates per blocker, in stable registry order. All candidates
            // are checked against every neighbor, with a two-cell travel limit.
            for (var i = 0; i < ActiveRows.Count; i++)
            {
                var other = ActiveRows[i];
                if (other == null || other == this) continue;
                for (var part = 0; part < 3; part++)
                {
                    Rect obstacle;
                    if (!ObstacleBounds(other, part, camera, out obstacle)
                        || !OverlapsWithGap(baseline, obstacle, gap)) continue;
                    for (var side = 0; side < 3; side++)
                    {
                        var offset = side == 0 ? new Vector2(obstacle.xMin - gap - baseline.xMax, 0)
                            : side == 1 ? new Vector2(obstacle.xMax + gap - baseline.xMin, 0)
                            : new Vector2(0, obstacle.yMax + gap - baseline.yMin);
                        var distance = offset.sqrMagnitude;
                        if (distance >= bestDistance || !CandidateClear(baseline, offset, unit, camera, gap)) continue;
                        bestDistance = distance; best = offset;
                    }
                }
            }
            // Extreme crowding can exhaust the bounded candidates; retain the existing
            // owner-relative layout rather than drift indefinitely away from its owner.
            neighborOffset = best;
            return best;
        }

        private bool CandidateClear(Rect baseline, Vector2 offset, Vector2 unit, Camera camera, float gap)
        {
            if (Mathf.Abs(offset.x / unit.x) > CellPitch * 2f || offset.y < 0
                || offset.y / Mathf.Abs(unit.y) > CellPitch * 2f) return false;
            baseline.position += offset;
            return baseline.xMin >= Screen.safeArea.xMin + BarGap - .01f
                && baseline.xMax <= Screen.safeArea.xMax - BarGap + .01f
                && NeighborsClear(baseline, camera, gap, true);
        }

        private bool NeighborsClear(Rect bounds, Camera camera, float gap, bool includeRows)
        {
            for (var i = 0; i < ActiveRows.Count; i++)
            {
                var other = ActiveRows[i];
                if (other == null || other == this) continue;
                for (var part = 0; part < (includeRows ? 3 : 2); part++)
                {
                    Rect obstacle;
                    if (ObstacleBounds(other, part, camera, out obstacle)
                        && OverlapsWithGap(bounds, obstacle, gap)) return false;
                }
            }
            return true;
        }

        private bool ObstacleBounds(EnemyStatusVisual other, int part, Camera camera, out Rect bounds)
        {
            bounds = default;
            if (part == 2)
            {
                bounds = other.groupScreenBounds;
                return other.GetInstanceID() < GetInstanceID() && bounds.width > 0;
            }
            var rect = part == 0 ? other.body : other.healthBar;
            if (rect == null || !rect.gameObject.activeInHierarchy) return false;
            rect.GetWorldCorners(barCorners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, barCorners[0]);
            var max = min;
            for (var i = 1; i < 4; i++)
            {
                var p = RectTransformUtility.WorldToScreenPoint(camera, barCorners[i]);
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return bounds.width > 0 && bounds.height > 0;
        }

        private static bool OverlapsWithGap(Rect a, Rect b, float gap)
        {
            return a.xMin < b.xMax + gap - .01f && a.xMax > b.xMin - gap + .01f
                && a.yMin < b.yMax + gap - .01f && a.yMax > b.yMin - gap + .01f;
        }

        private Rect GroupBounds(float x, float y, float half, Camera camera)
        {
            var a = RectTransformUtility.WorldToScreenPoint(camera, rowRoot.TransformPoint(new Vector3(x - half, rowRoot.rect.yMax + y - 56f, 0)));
            var b = RectTransformUtility.WorldToScreenPoint(camera, rowRoot.TransformPoint(new Vector3(x + half, rowRoot.rect.yMax + y + 30f, 0)));
            return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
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
            ActiveRows.Remove(this); groupScreenBounds = default; neighborOffset = Vector2.zero; body = null;
            if (badges == null) return;
            semanticMask=0;
            healthBar=null;
            foreach (var badge in badges) badge.SetActive(false);
            rowRoot.gameObject.SetActive(false);
        }
    }
}
