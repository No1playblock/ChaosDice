using TMPro;
using UnityEngine;
using System.Collections.Generic;
using System.Globalization;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        private readonly ContributionWindow contributionWindow = new ContributionWindow();
        private const float DamageContributionFontSize = 48f;
        private const float DamageContributionDuration = 1.6f;
        private const float DamageContributionFadeOut = 0.25f;
        private const float DamageContributionRise = 12f;
        private static readonly Vector2 DamageContributionSize = new Vector2(240f, 142f);
        private readonly List<Rect> damagePopupObstacles = new List<Rect>();
        private readonly Vector3[] damagePopupCorners = new Vector3[4];
        private sealed class DamageContributionBatch
        {
            public ResultContribution Value;
            public CombatVfxItem Item;
        }
        private readonly Dictionary<long, DamageContributionBatch> frameDamageContributions = new Dictionary<long, DamageContributionBatch>();
        private int damageContributionFrame = -1;
        private void QueueContribution(ResultContribution value)
        {
            // The receipt owns manual settlement gold display. Reject before the delayed
            // window: the synchronous resolution scope has ended by the time it flushes.
            if (value.Resource == ResultResource.Gold && value.TargetId == 0
                && GameLoopManager.IsOpenGambleResolutionInProgress) return;
            if (value.Resource == ResultResource.Damage)
            {
                // First impact is visible synchronously; only same-frame hits share its popup.
                if (damageContributionFrame != Time.frameCount)
                {
                    frameDamageContributions.Clear();
                    damageContributionFrame = Time.frameCount;
                }
                var impactKey = ((long)value.TargetId << 32) | (uint)value.ImpactSequence;
                if (frameDamageContributions.TryGetValue(impactKey, out var batch)
                    && batch.Item.View != null && batch.Item.View.activeSelf && activeCombatVfx.Contains(batch.Item))
                {
                    batch.Value = ResultContribution.Sum(batch.Value, value);
                    batch.Item.Text.text = FormatDamageContribution(batch.Value);
                    return;
                }
                var previousCount = activeCombatVfx.Count;
                ShowContribution(value);
                if (activeCombatVfx.Count > previousCount)
                    frameDamageContributions[impactKey] = new DamageContributionBatch { Value = value, Item = activeCombatVfx[activeCombatVfx.Count - 1] };
                return;
            }
            contributionWindow.Add(value, Time.unscaledTime);
        }
        private void ShowContribution(ResultContribution value)
        {
            if (activeUiRoot == null) return;
            var view = GetCombatTextView("ResultContribution");
            if (view == null) return;
            var rect = view.GetComponent<RectTransform>();
            var text = view.GetComponent<TextMeshProUGUI>();
            if (rect == null || text == null) return;
            var resource = value.Resource == ResultResource.Gold ? " 골드" : value.Resource == ResultResource.Healing ? " 회복" : value.Resource == ResultResource.TowerCount ? " 기" : "";
            var isDamage = value.Resource == ResultResource.Damage;
            if (isDamage) view.name = "DamageContribution";
            text.text = isDamage ? FormatDamageContribution(value) : value.Format(value.Resource == ResultResource.Gold ? "FFD16D" : value.Resource == ResultResource.BaseDamage ? "F27970" : "FFF2B8", resource);
            text.color = Color.white;
            text.fontSize = isDamage ? DamageContributionFontSize : 32f;
            text.lineSpacing = isDamage ? -2f : 0f;
            text.richText = true;
            text.raycastTarget = false;
            var start = WorldToUiPosition(value.Position) + new Vector2(0f, 58f);
            if (value.Resource == ResultResource.Gold && value.TargetId == 0 && currencyHudAnchorsSet)
                start = currencyGoldHudAnchor + new Vector2(-100f, -65f);
            rect.sizeDelta = isDamage ? DamageContributionSize : new Vector2(360f, 66f);
            if (isDamage) start = PlaceDamageContribution(WorldToUiPosition(value.Position));
            rect.anchoredPosition = start;
            AddCombatVfx(view, rect, text, text, start, start + new Vector2(0f, isDamage ? DamageContributionRise : 45f), rect.sizeDelta, rect.sizeDelta, Color.white,
                isDamage ? DamageContributionDuration : 1.1f, true, false, true,
                fadeOutDuration: isDamage ? DamageContributionFadeOut : 0f);
        }

        private static string FormatDamageContribution(in ResultContribution value)
        {
            if (!value.SplitKnown) return value.Format();
            var baseline = (value.ExactBase ?? (BigDyadic)value.Base).RoundToEven();
            var delta = (value.ExactTotal ?? (BigDyadic)value.Total).RoundToEven() - baseline;
            if (baseline == 0 && delta != 0)
                return "<color=#" + (delta > 0 ? "4DA3FF" : "F27970") + ">" + (delta > 0 ? "+" : "") + delta.ToString(CultureInfo.InvariantCulture) + "</color>";
            var text = "<color=#FFF2B8>" + baseline.ToString(CultureInfo.InvariantCulture) + "</color>";
            if (delta != 0)
                text += "\n<size=100%><color=#" + (delta > 0 ? "4DA3FF" : "F27970") + ">" + (delta > 0 ? "+" : "") + delta.ToString(CultureInfo.InvariantCulture) + "</color></size>";
            return text;
        }

        private Vector2 PlaceDamageContribution(Vector2 desired)
        {
            var viewport = activeUiRoot.rect;
            if (viewport.width < DamageContributionSize.x || viewport.height < DamageContributionSize.y + DamageContributionRise) return desired;
            damagePopupObstacles.Clear();
            // Match the closest health-bar anchor to this actual impact position.
            // The full two-line box (including its rise) stays just below the bar.
            var nearestDistance = float.PositiveInfinity;
            var preferred = desired + new Vector2(0f, 18f);
            foreach (var widget in activeEnemyHealthBars.Values)
                if (widget.View != null && widget.View.activeSelf)
                {
                    var bounds = DamagePopupBounds(widget.RectTransform);
                    damagePopupObstacles.Add(bounds);
                    var offset = bounds.center - desired;
                    var distance = offset.sqrMagnitude;
                    if (Mathf.Abs(offset.x) <= 24f && offset.y >= 0f && offset.y <= 240f && distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        preferred = new Vector2(desired.x, bounds.yMin - 6f - DamageContributionSize.y * 0.5f - DamageContributionRise);
                    }
                }
            foreach (var item in activeCombatVfx)
                if (item.View != null && item.View.activeSelf && item.View.name == "DamageContribution")
                {
                    var bounds = DamagePopupBounds(item.RectTransform);
                    bounds.yMax += Mathf.Max(0f, item.End.y - item.RectTransform.anchoredPosition.y);
                    damagePopupObstacles.Add(bounds);
                }
            var half = DamageContributionSize * 0.5f;
            var min = viewport.min + half + Vector2.one * 12f;
            var max = viewport.max - half - Vector2.one * 12f - new Vector2(0f, DamageContributionRise);
            var fallback = new Vector2(Mathf.Clamp(preferred.x, min.x, max.x), Mathf.Clamp(preferred.y, min.y, max.y));
            var best = fallback;
            var bestOverlap = float.PositiveInfinity;
            // Layout only: deterministic positions consume no gameplay random values.
            for (var row = 0; row < 5; row++)
                for (var column = 0; column < 5; column++)
                {
                    var x = column == 0 ? 0 : ((column + 1) / 2) * (column % 2 == 1 ? 32f : -32f);
                    var y = row == 0 ? 0 : ((row + 1) / 2) * (row % 2 == 1 ? -16f : 16f);
                    var candidate = fallback + new Vector2(x, y);
                    if (candidate.x < min.x || candidate.x > max.x || candidate.y < min.y || candidate.y > max.y) continue;
                    var footprint = new Rect(candidate - half - Vector2.one * 6f, DamageContributionSize + new Vector2(12f, 12f + DamageContributionRise));
                    var overlap = 0f;
                    foreach (var obstacle in damagePopupObstacles)
                        if (footprint.Overlaps(obstacle))
                            overlap += (Mathf.Min(footprint.xMax, obstacle.xMax) - Mathf.Max(footprint.xMin, obstacle.xMin))
                                * (Mathf.Min(footprint.yMax, obstacle.yMax) - Mathf.Max(footprint.yMin, obstacle.yMin));
                    if (overlap <= 0f) return candidate;
                    if (overlap < bestOverlap) { bestOverlap = overlap; best = candidate; }
                }
            // Dense crowds may overlap; never send a number far away from its target.
            return best;
        }

        private Rect DamagePopupBounds(RectTransform rect)
        {
            rect.GetWorldCorners(damagePopupCorners);
            var min = (Vector2)activeUiRoot.InverseTransformPoint(damagePopupCorners[0]);
            var max = (Vector2)activeUiRoot.InverseTransformPoint(damagePopupCorners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
