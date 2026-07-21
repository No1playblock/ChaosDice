using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private sealed class RuleFeedbackItem
        {
            public GameObject View;
            public RectTransform Rect;
            public Graphic Graphic;
            public Vector2 Start;
            public Vector2 End;
            public Vector2 StartSize;
            public Vector2 EndSize;
            public Color StartColor;
            public float Duration;
            public float Elapsed;
            public bool Move;
            public bool Resize;
        }

        private readonly List<RuleFeedbackItem> ruleFeedbackItems = new List<RuleFeedbackItem>();
        private readonly Queue<GameObject> ruleFeedbackImagePool = new Queue<GameObject>();
        private readonly Queue<GameObject> ruleFeedbackTextPool = new Queue<GameObject>();
        private GameObject ruleFeedbackLayer;
        private Transform ruleFeedbackPoolRoot;
        private GameObject augmentChip;
        private TextMeshProUGUI augmentChipText;
        private bool ruleFeedbackEventsBound;
        private float ruleFeedbackPollTimer;
        private float ruleBoardMarkerTimer;

        private void BindRuleFeedbackEvents()
        {
            UnbindRuleFeedbackEvents();
            if (manager == null || manager.Rules == null)
            {
                return;
            }

            RuleDraftSystem.DraftOpened += HandleRuleDraftOpened;
            RuleDraftSystem.RuleSelected += HandleRuleSelected;
            RuleDraftSystem.RuleActivationChanged += HandleRuleActivationChanged;
            RuleEffectDispatcher.OnRuleTel += HandleRuleTel;
            ruleFeedbackEventsBound = true;
            EnsureRuleFeedbackLayer();
            EnsureAugmentChip();
        }

        private void UnbindRuleFeedbackEvents()
        {
            if (ruleFeedbackEventsBound)
            {
                RuleDraftSystem.DraftOpened -= HandleRuleDraftOpened;
                RuleDraftSystem.RuleSelected -= HandleRuleSelected;
                RuleDraftSystem.RuleActivationChanged -= HandleRuleActivationChanged;
                RuleEffectDispatcher.OnRuleTel -= HandleRuleTel;
                ruleFeedbackEventsBound = false;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            UpdateRuleFeedbackItems(Time.deltaTime);
            UpdateRuleActivationFeedback(Time.deltaTime);
            UpdateRuleBoardMarkers(Time.deltaTime);
        }

        private void HandleRuleFeedbackStateChanged(GameState state)
        {
            if (state == GameState.GameOver || state == GameState.CommanderSelect)
            {
                ClearRuleFeedbackItems();
                if (manager != null && manager.ObjectPool != null)
                {
                    manager.ObjectPool.RefreshRuleBoardMarkers(null, null, null);
                }
            }
        }

        private void RefreshRuleFeedbackHud()
        {
            EnsureAugmentChip();
            if (augmentChipText != null)
            {
                var count = manager != null && manager.Rules != null ? manager.Rules.ActiveRules.Count : 0;
                augmentChipText.text = count.ToString();
            }
        }

        private void HandleRuleDraftOpened(RuleTier tier)
        {
            EnsureRuleFeedbackLayer();
            var color = RuleFeedbackTierColor(tier);
            var flash = CreateRuleFeedbackImage("RuleDraftBurst", ChaosVisuals.CircleSprite, new Color(color.r, color.g, color.b, 0.24f));
            AddRuleFeedback(flash, Vector2.zero, Vector2.zero, new Vector2(980f, 980f), new Vector2(1280f, 1280f), 0.42f, false, true);

            var title = CreateRuleFeedbackText("RuleDraftBurstLabel", "AUGMENT", new Color(1f, 0.94f, 0.70f, 0.95f), 54f);
            AddRuleFeedback(title, new Vector2(0f, 250f), new Vector2(0f, 284f), new Vector2(360f, 96f), new Vector2(420f, 104f), 0.54f, true, true);
        }

        private void HandleRuleSelected(RuleDefinition rule)
        {
            if (rule == null)
            {
                return;
            }

            EnsureRuleFeedbackLayer();
            EnsureAugmentChip();

            var start = GetRuleCardCenter(rule);
            var color = RuleFeedbackTierColor(rule.Tier);
            var glow = CreateRuleFeedbackImage("RuleSelectedGlow", ChaosVisuals.CircleSprite, new Color(color.r, color.g, color.b, 0.38f));
            AddRuleFeedback(glow, start, start, new Vector2(330f, 330f), new Vector2(470f, 470f), 0.50f, false, true);

            var destination = GetAugmentChipCenter();
            var sprite = RuleTierIconSprite(GetRuleTierName(rule.Tier));
            var icon = CreateRuleFeedbackImage("RuleClaimFlyIcon", sprite, Color.white);
            AddRuleFeedback(icon, start, destination, new Vector2(96f, 96f), new Vector2(46f, 46f), 0.40f, true, true);

            var label = CreateRuleFeedbackText("RuleClaimLabel", rule.RuleName, color, 30f);
            AddRuleFeedback(label, start + new Vector2(0f, -80f), start + new Vector2(0f, -42f), new Vector2(280f, 64f), new Vector2(320f, 64f), 0.50f, true, false);
            PulseAugmentChip();
        }

        private void HandleRuleActivationChanged(RuleDefinition rule, bool active)
        {
            if (rule == null)
            {
                return;
            }

            EnsureRuleFeedbackLayer();
            EnsureAugmentChip();
            var start = GetAugmentChipCenter() + new Vector2(0f, -18f);
            var end = start + new Vector2(0f, -92f);
            var color = active ? RuleFeedbackTierColor(rule.Tier) : new Color(0.62f, 0.62f, 0.66f, 0.92f);
            var toast = CreateRuleFeedbackText("RuleActivationToast", (active ? "ON " : "OFF ") + rule.RuleName, color, 28f);
            AddRuleFeedback(toast, start, end, new Vector2(320f, 74f), new Vector2(350f, 74f), 1.20f, true, false);
        }

        // PLACEHOLDER: T3 텔 확인용 — #22 VFX 착수 시 교체
        private void HandleRuleTel(RuleTelSignal signal)
        {
            if (signal.Kind == TelKind.None) return;
            EnsureRuleFeedbackLayer();
            var scale = 1f + 0.1f * signal.Magnitude;
            var color = RuleTelColor(signal.Kind);
            var label = CreateRuleFeedbackText("RuleTelPlaceholder", signal.Kind.ToString().ToUpperInvariant(), color, 34f);
            AddRuleFeedback(
                label,
                new Vector2(0f, 120f),
                new Vector2(0f, 158f),
                new Vector2(210f, 72f) * scale,
                new Vector2(232f, 78f) * scale,
                0.50f,
                true,
                true);
        }

        private static Color RuleTelColor(TelKind kind)
        {
            switch (kind)
            {
                case TelKind.Strike: return new Color(1f, 0.35f, 0.25f, 1f);
                case TelKind.Burst: return new Color(1f, 0.56f, 0.16f, 1f);
                case TelKind.Status: return new Color(0.72f, 0.35f, 1f, 1f);
                case TelKind.Chain: return new Color(0.35f, 0.82f, 1f, 1f);
                case TelKind.Gold: return new Color(1f, 0.86f, 0.20f, 1f);
                case TelKind.Payout: return new Color(0.45f, 1f, 0.55f, 1f);
                case TelKind.Spawn: return new Color(0.25f, 0.92f, 0.78f, 1f);
                case TelKind.Empower: return new Color(0.45f, 0.65f, 1f, 1f);
                case TelKind.Guard: return new Color(0.72f, 0.82f, 0.92f, 1f);
                default: return Color.white;
            }
        }

        private void EnsureRuleFeedbackLayer()
        {
            if (canvas == null)
            {
                return;
            }

            if (ruleFeedbackLayer == null)
            {
                ruleFeedbackLayer = FindChild(canvas.transform, "RuleFeedbackLayer");
            }

            if (ruleFeedbackLayer == null)
            {
                ruleFeedbackLayer = new GameObject("RuleFeedbackLayer", typeof(RectTransform));
                ruleFeedbackLayer.transform.SetParent(canvas.transform, false);
                Stretch(ruleFeedbackLayer.GetComponent<RectTransform>());
            }

            ruleFeedbackLayer.transform.SetAsLastSibling();
            EnsureRuleFeedbackPoolRoot();
        }

        private void EnsureRuleFeedbackPoolRoot()
        {
            if (ruleFeedbackPoolRoot != null)
            {
                return;
            }

            var poolObject = FindChild(canvas != null ? canvas.transform : null, "RuleFeedbackPool");
            if (poolObject == null)
            {
                poolObject = new GameObject("RuleFeedbackPool", typeof(RectTransform));
                if (canvas != null)
                {
                    poolObject.transform.SetParent(canvas.transform, false);
                }

                var rect = poolObject.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.zero;
                    rect.sizeDelta = Vector2.zero;
                }
            }

            ruleFeedbackPoolRoot = poolObject.transform;
            poolObject.SetActive(false);
        }

        private void EnsureAugmentChip()
        {
            if (runPanel == null)
            {
                return;
            }

            if (augmentChip == null)
            {
                augmentChip = FindChild(runPanel.transform, "AugmentChip");
            }

            if (augmentChip == null)
            {
                augmentChip = AddPixelPanel(runPanel.transform, "AugmentChip", 0f, 0f, 168f, 68f, new Color(0.05f, 0.045f, 0.07f, 0.92f), skin != null ? skin.InGameHudScorePanel : null);
                PlaceAnchored(augmentChip.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), -116f, -136f, 168f, 68f);
                AddPixelImage(augmentChip.transform, "AugmentChipIcon", skin != null ? skin.RuleTierIconGold : null, -48f, 0f, 44f, 44f, Color.white, true);
                augmentChipText = AddPixelText(augmentChip.transform, "AugmentChipCount", "0", 28f, 0f, 72f, 48f, 31f, new Color(1f, 0.93f, 0.58f, 1f), TextAlignmentOptions.Center);
                return;
            }

            augmentChipText = FindFirstLabel(FindChild(augmentChip.transform, "AugmentChipCount")) ?? FindFirstLabel(augmentChip);
        }

        private void PulseAugmentChip()
        {
            if (augmentChip == null)
            {
                return;
            }

            var center = GetAugmentChipCenter();
            var pulse = CreateRuleFeedbackImage("AugmentChipPulse", ChaosVisuals.CircleSprite, new Color(1f, 0.86f, 0.24f, 0.28f));
            AddRuleFeedback(pulse, center, center, new Vector2(100f, 100f), new Vector2(178f, 178f), 0.32f, false, true);
        }

        private GameObject CreateRuleFeedbackImage(string name, Sprite sprite, Color color)
        {
            EnsureRuleFeedbackLayer();
            var go = ruleFeedbackImagePool.Count > 0 ? ruleFeedbackImagePool.Dequeue() : new GameObject(name, typeof(RectTransform), typeof(Image));
            go.name = name;
            go.transform.SetParent(ruleFeedbackLayer.transform, false);
            go.transform.localScale = Vector3.one;
            go.SetActive(true);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return go;
        }

        private GameObject CreateRuleFeedbackText(string name, string value, Color color, float size)
        {
            EnsureRuleFeedbackLayer();
            var go = ruleFeedbackTextPool.Count > 0 ? ruleFeedbackTextPool.Dequeue() : new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Outline));
            go.name = name;
            go.transform.SetParent(ruleFeedbackLayer.transform, false);
            go.transform.localScale = Vector3.one;
            go.SetActive(true);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(16f, size * 0.62f);
            text.fontSizeMax = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.04f, 0.06f, 0.88f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = false;
            return go;
        }

        private void AddRuleFeedback(GameObject view, Vector2 start, Vector2 end, Vector2 startSize, Vector2 endSize, float duration, bool move, bool resize)
        {
            if (view == null)
            {
                return;
            }

            var rect = view.GetComponent<RectTransform>();
            var graphic = view.GetComponent<Graphic>();
            rect.anchoredPosition = start;
            rect.sizeDelta = startSize;
            ruleFeedbackItems.Add(new RuleFeedbackItem
            {
                View = view,
                Rect = rect,
                Graphic = graphic,
                Start = start,
                End = end,
                StartSize = startSize,
                EndSize = endSize,
                StartColor = graphic != null ? graphic.color : Color.white,
                Duration = Mathf.Max(0.01f, duration),
                Move = move,
                Resize = resize
            });
        }

        private void UpdateRuleFeedbackItems(float deltaTime)
        {
            for (var i = ruleFeedbackItems.Count - 1; i >= 0; i--)
            {
                var item = ruleFeedbackItems[i];
                if (item == null || item.View == null)
                {
                    ruleFeedbackItems.RemoveAt(i);
                    continue;
                }

                item.Elapsed += deltaTime;
                var t = Mathf.Clamp01(item.Elapsed / item.Duration);
                var eased = 1f - Mathf.Pow(1f - t, 2f);
                if (item.Move && item.Rect != null)
                {
                    item.Rect.anchoredPosition = Vector2.Lerp(item.Start, item.End, eased);
                }

                if (item.Resize && item.Rect != null)
                {
                    item.Rect.sizeDelta = Vector2.Lerp(item.StartSize, item.EndSize, eased);
                }

                if (item.Graphic != null)
                {
                    var color = item.StartColor;
                    color.a *= 1f - t;
                    item.Graphic.color = color;
                }

                if (t >= 1f)
                {
                    ruleFeedbackItems.RemoveAt(i);
                    ReleaseRuleFeedbackItem(item);
                }
            }
        }

        private void ClearRuleFeedbackItems()
        {
            for (var i = ruleFeedbackItems.Count - 1; i >= 0; i--)
            {
                if (ruleFeedbackItems[i] != null && ruleFeedbackItems[i].View != null)
                {
                    ReleaseRuleFeedbackItem(ruleFeedbackItems[i]);
                }
            }

            ruleFeedbackItems.Clear();
        }

        private void ReleaseRuleFeedbackItem(RuleFeedbackItem item)
        {
            if (item == null || item.View == null)
            {
                return;
            }

            EnsureRuleFeedbackPoolRoot();
            item.View.SetActive(false);
            item.View.transform.SetParent(ruleFeedbackPoolRoot != null ? ruleFeedbackPoolRoot : ruleFeedbackLayer != null ? ruleFeedbackLayer.transform : null, false);
            item.View.transform.localScale = Vector3.one;
            if (item.View.GetComponent<TextMeshProUGUI>() != null)
            {
                ruleFeedbackTextPool.Enqueue(item.View);
            }
            else
            {
                ruleFeedbackImagePool.Enqueue(item.View);
            }
        }

        private void UpdateRuleActivationFeedback(float deltaTime)
        {
            ruleFeedbackPollTimer -= deltaTime;
            if (ruleFeedbackPollTimer > 0f || manager == null || manager.Rules == null || manager.Economy == null || manager.BaseHp == null)
            {
                return;
            }

            ruleFeedbackPollTimer = 0.20f;
            manager.Rules.RefreshActivationFeedback(manager.Economy.Gold, manager.BaseHp.Hp, manager.BaseHp.MaxHp, false);
        }

        private void UpdateRuleBoardMarkers(float deltaTime)
        {
            ruleBoardMarkerTimer -= deltaTime;
            if (ruleBoardMarkerTimer > 0f || manager == null || manager.ObjectPool == null)
            {
                return;
            }

            ruleBoardMarkerTimer = 0.08f;
            manager.ObjectPool.RefreshRuleBoardMarkers(manager.Rules, manager.Board, manager.Wave);
        }

        private Vector2 GetRuleCardCenter(RuleDefinition rule)
        {
            if (rulePanel != null)
            {
                for (var i = 0; i < 3; i++)
                {
                    var card = FindRuleCard(i);
                    var title = FindFirstLabel(FindChild(card != null ? card.transform : null, "Title"));
                    if (title != null && title.text == rule.RuleName)
                    {
                        return GetCanvasLocalCenter(card.GetComponent<RectTransform>());
                    }
                }
            }

            return new Vector2(0f, -96f);
        }

        private Vector2 GetAugmentChipCenter()
        {
            EnsureAugmentChip();
            return augmentChip != null ? GetCanvasLocalCenter(augmentChip.GetComponent<RectTransform>()) : new Vector2(360f, 760f);
        }

        private Vector2 GetCanvasLocalCenter(RectTransform target)
        {
            if (target == null || canvas == null)
            {
                return Vector2.zero;
            }

            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var center = (corners[0] + corners[2]) * 0.5f;
            return ((RectTransform)canvas.transform).InverseTransformPoint(center);
        }

        private static Color RuleFeedbackTierColor(RuleTier tier)
        {
            switch (tier)
            {
                case RuleTier.Platinum:
                    return new Color(0.72f, 0.44f, 1f, 1f);
                case RuleTier.Gold:
                    return new Color(1f, 0.73f, 0.18f, 1f);
                default:
                    return new Color(0.72f, 0.78f, 0.84f, 1f);
            }
        }
    }
}
