using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ChaosDice
{
    /// <summary>
    /// 화면에 종속되지 않는 순수 UGUI 유틸리티. 도메인 지식(규칙·커맨더·타워 등)을 담지 않는다.
    /// 도메인을 아는 헬퍼는 각 화면 코드에 남긴다.
    /// ⚠️ Unity의 UI Toolkit(UXML/USS)과 무관하다 — ADR-0002에 따라 이 프로젝트는 UGUI만 쓴다.
    /// </summary>
    internal static class ChaosDiceUGUIHelpers
    {
        internal static GameObject FindChild(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                if (child.name == childName)
                {
                    return child.gameObject;
                }

                var nested = FindChild(child, childName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        internal static TextMeshProUGUI FindLabel(GameObject root, int index)
        {
            if (root == null)
            {
                return null;
            }

            var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            return index >= 0 && index < labels.Length ? labels[index] : null;
        }

        internal static TextMeshProUGUI FindFirstLabel(GameObject root)
        {
            return FindLabel(root, 0);
        }

        internal static bool IsChildOf(Transform candidate, Transform parent)
        {
            if (candidate == null || parent == null)
            {
                return false;
            }

            for (var current = candidate; current != null; current = current.parent)
            {
                if (current == parent)
                {
                    return true;
                }
            }

            return false;
        }

        internal static void SetVisible(GameObject target, bool visible)
        {
            if (target != null)
            {
                target.SetActive(visible);
            }
        }

        internal static void DestroyUiObject(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        internal static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        internal static void PlaceAnchored(RectTransform rect, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        internal static void PlaceNamed(Transform root, string name, float x, float y, float width, float height)
        {
            var target = FindChild(root, name);
            var rect = target != null ? target.GetComponent<RectTransform>() : null;
            if (rect != null) Place(rect, x, y, width, height);
        }

        internal static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        internal static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal static void ApplySprite(Image image, Sprite sprite, Color fallbackColor)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = sprite;
            image.color = sprite != null ? Color.white : fallbackColor;
            image.type = sprite != null && sprite.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            image.preserveAspect = false;
        }

        internal static UiCommandTag SetUiCommand(GameObject target, UiCommand command, int param = 0)
        {
            if (target == null)
            {
                return null;
            }

            var tag = target.GetComponent<UiCommandTag>();
            if (tag == null)
            {
                tag = target.AddComponent<UiCommandTag>();
            }

            tag.Command = command;
            tag.Param = param;
            return tag;
        }

        internal static void SetTextColor(Transform root, string name, Color color)
        {
            var target = FindChild(root, name);
            var label = FindFirstLabel(target);
            if (label != null)
            {
                label.color = color;
            }
        }

        internal static void SetChildLabelText(Transform root, string childName, string value)
        {
            var child = FindChild(root, childName);
            var label = FindFirstLabel(child);
            if (label != null)
            {
                label.text = value;
            }
        }

        internal static void SetChildImageSprite(Transform root, string childName, Sprite sprite)
        {
            var child = FindChild(root, childName);
            var image = child != null ? child.GetComponent<Image>() : null;
            if (image != null)
            {
                image.sprite = sprite;
                image.color = sprite != null ? Color.white : image.color;
            }
        }

        internal static GameObject AddPixelPanel(Transform parent, string name, float x, float y, float width, float height, Color color, Sprite sprite, UiCommand command = UiCommand.None, int param = 0)
        {
            var panel = CreatePanel(name, parent, color);
            ApplySprite(panel.GetComponent<Image>(), sprite, color);
            if (command != UiCommand.None)
            {
                SetUiCommand(panel, command, param);
            }
            Place(panel.GetComponent<RectTransform>(), x, y, width, height);
            return panel;
        }

        internal static TextMeshProUGUI AddPixelText(Transform parent, string name, string text, float x, float y, float width, float height, float size, Color color, TextAlignmentOptions alignment)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            Place(holder.GetComponent<RectTransform>(), x, y, width, height);
            var label = AddLabel(holder.transform, text, size, alignment);
            label.color = color;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(12f, size * 0.55f);
            label.fontSizeMax = size;
            Stretch(label.GetComponent<RectTransform>());
            return label;
        }

        internal static Image AddPixelImage(Transform parent, string name, Sprite sprite, float x, float y, float width, float height, Color color, bool preserveAspect)
        {
            var holder = new GameObject(name, typeof(RectTransform), typeof(Image));
            holder.transform.SetParent(parent, false);
            Place(holder.GetComponent<RectTransform>(), x, y, width, height);
            var image = holder.GetComponent<Image>();
            image.sprite = sprite;
            image.color = sprite != null ? color : new Color(color.r, color.g, color.b, Mathf.Min(color.a, 0.22f));
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            return image;
        }

        internal static TextMeshProUGUI AddLabel(Transform parent, string text, float size, TextAlignmentOptions alignment)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = new Color(0.94f, 0.96f, 0.98f);
            label.enableWordWrapping = true;
            label.raycastTarget = false;
            var layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = Mathf.Max(70, size * 2.6f);
            layoutElement.flexibleWidth = 1f;
            layoutElement.minWidth = 24f;
            Stretch(go.GetComponent<RectTransform>());
            return label;
        }

        internal static Image AddIcon(Transform parent, string name, Sprite sprite, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.12f);
            image.preserveAspect = true;
            var layout = go.AddComponent<LayoutElement>();
            layout.preferredWidth = size;
            layout.preferredHeight = size;
            layout.minWidth = size;
            return image;
        }

        internal static void AddBorder(GameObject target, Color color, float width)
        {
            var outline = target.GetComponent<Outline>() ?? target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(width, -width);
            outline.useGraphicAlpha = true;
        }

        internal static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        internal static Color InkText()
        {
            return new Color(0.094f, 0.094f, 0.094f);
        }

        internal static Color CreamText()
        {
            return new Color(1f, 0.93f, 0.72f);
        }

        internal static Color CreamButton()
        {
            return new Color(1f, 0.92f, 0.78f, 1f);
        }

        internal static Button MakePixelButton(Transform parent, string commandName, string display, float x, float y, float width, float height, Color color, float fontSize, Sprite sprite = null, UiCommand command = UiCommand.None, int param = 0)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, color, sprite);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, command, param);
            var label = AddPixelText(buttonObject.transform, "Text", display ?? GetButtonDisplayText(commandName), 0, 0, width - 24, height - 18, fontSize, color == CreamButton() ? InkText() : Color.white, TextAlignmentOptions.Center);
            label.raycastTarget = false;
            return button;
        }

        internal static string GetButtonDisplayText(string label)
        {
            switch (label)
            {
                case "START RUN":
                case "PLAY":
                    return "\uAC8C\uC784 \uC2DC\uC791";
                case "COMMANDERS":
                    return "\uCEE4\uB9E8\uB354 \uAC15\uD654";
                case "LEADERBOARD":
                case "RANK":
                    return "\uC21C\uC704";
                case "LOBBY":
                case "HOME":
                    return "\uBA54\uC778 \uB85C\uBE44";
                case "ROLL TOWER":
                    return "\uD0C0\uC6CC \uC0DD\uC131";
                case "MERGE":
                    return "\uD569\uC131";
                case "GAMBLE 40":
                    return "\uB3C4\uBC15";
                case "START WAVE":
                    return "\uC804\uD22C \uC2DC\uC791";
                case "ULTIMATE":
                    return "\uAD81\uADF9\uAE30";
                case "RETRY":
                    return "\uB2E4\uC2DC \uC2DC\uC791";
                default:
                    return label;
            }
        }

        /// <summary>
        /// 한국어 주격 조사를 앞 글자의 받침 유무로 선택한다. 받침 있으면 "이가", 없으면 "가".
        /// 한글이 아닌 문자로 끝나면 받침 없음으로 간주한다.
        /// </summary>
        internal static string SubjectParticle(string word)
        {
            if (string.IsNullOrEmpty(word))
            {
                return "가";
            }

            var last = word[word.Length - 1];
            if (last < 0xAC00 || last > 0xD7A3)
            {
                return "가";
            }

            return (last - 0xAC00) % 28 != 0 ? "이가" : "가";
        }

        internal static string SettingsVersionLabel()
        {
            var version = string.IsNullOrWhiteSpace(Application.version) ? "0.0.0" : Application.version;
#if UNITY_EDITOR
            var build = UnityEditor.PlayerSettings.Android.bundleVersionCode.ToString();
#else
            var build = string.IsNullOrWhiteSpace(Application.buildGUID)
                ? "0"
                : Application.buildGUID.Substring(0, Mathf.Min(8, Application.buildGUID.Length));
#endif
            return "v" + version + " (build " + build + ")";
        }

        internal static Color OrangeButton()
        {
            return new Color(0.96f, 0.62f, 0.08f, 1f);
        }

        internal static Color RankColor(YahtzeeRank rank)
        {
            switch (rank)
            {
                case YahtzeeRank.Yahtzee:
                    return ChaosDiceUiPalette.RankYahtzee;
                case YahtzeeRank.FourOfAKind:
                case YahtzeeRank.Straight:
                case YahtzeeRank.FullHouse:
                    return ChaosDiceUiPalette.RankMid;
                case YahtzeeRank.Triple:
                case YahtzeeRank.TwoPair:
                case YahtzeeRank.OnePair:
                    return ChaosDiceUiPalette.RankLow;
                default:
                    return ChaosDiceUiPalette.RankNone;
            }
        }

        internal static Color HandBarColor(HandRank rank)
        {
            switch (rank)
            {
                case HandRank.Yacht:
                    return ChaosDiceUiPalette.RankYahtzee;
                case HandRank.FourKind:
                case HandRank.Straight:
                case HandRank.FullHouse:
                    return ChaosDiceUiPalette.RankMid;
                case HandRank.Triple:
                case HandRank.TwoPair:
                case HandRank.OnePair:
                    return ChaosDiceUiPalette.RankLow;
                default:
                    return ChaosDiceUiPalette.RankNone;
            }
        }

        internal static void ConfigureOutline(Outline outline, Color color, float thickness)
        {
            if (outline == null)
            {
                return;
            }

            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
            outline.useGraphicAlpha = false;
        }

        internal static TextMeshProUGUI EnsureText(
            Transform parent,
            string name,
            string text,
            float x,
            float y,
            float width,
            float height,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            var existing = FindChild(parent, name);
            var label = FindFirstLabel(existing);
            if (label == null)
            {
                label = AddPixelText(parent, name, text, x, y, width, height, size, color, alignment);
            }
            else
            {
                label.text = text;
                label.color = color;
            }

            return label;
        }

        internal static void SetButtonTransitionNone(GameObject target)
        {
            var button = target != null ? target.GetComponent<Button>() : null;
            if (button != null)
            {
                button.transition = Selectable.Transition.None;
            }
        }

        internal static void SetInvisibleGraphic(GameObject target)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image == null)
            {
                return;
            }

            image.color = ChaosDiceUiPalette.Ink;
            image.canvasRenderer.SetAlpha(0f);
        }

        internal static void SetImageFallback(Transform root, string name, Color fallback)
        {
            SetImageFallback(FindChild(root, name), fallback);
        }

        internal static void SetImageFallback(GameObject target, Color fallback)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = image.sprite != null ? Color.white : fallback;
            }
        }

        internal static void SetImageColor(Transform root, string name, Color color)
        {
            SetImageColor(FindChild(root, name), color);
        }

        internal static void SetImageColor(GameObject target, Color color)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = color;
            }
        }

        internal static void SetFirstLabelColor(GameObject target, Color color)
        {
            var label = FindFirstLabel(target);
            if (label != null)
            {
                label.color = color;
            }
        }

        internal static void SetRectHeight(Transform root, string name, float height)
        {
            var target = FindChild(root, name);
            var rect = target != null ? target.GetComponent<RectTransform>() : null;
            if (rect != null)
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            }
        }

        internal static void ClearChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    Object.Destroy(child);
                }
                else
                {
                    Object.DestroyImmediate(child);
                }
            }
        }

        internal static void SetFirstLabelText(Canvas canvas, string objectName, string text)
        {
            if (canvas == null)
            {
                return;
            }

            var target = FindChild(canvas.transform, objectName);
            var label = FindFirstLabel(target);
            if (label != null)
            {
                label.text = text;
            }
        }

        internal static void SetInfoPillValue(Transform modal, string pillName, string value)
        {
            var pill = FindChild(modal, pillName);
            if (pill != null)
            {
                SetChildLabelText(pill.transform, "Value", value);
            }
        }

        internal static GameObject CreateDimOverlay(string name, Transform parent)
        {
            var overlay = CreatePanel(name, parent, new Color(0f, 0f, 0f, 0.68f));
            Stretch(overlay.GetComponent<RectTransform>());
            return overlay;
        }

        internal static GameObject CreateCreamCard(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var card = CreatePanel(name, parent, new Color(1f, 0.94f, 0.78f, 0.98f));
            Anchor(card.GetComponent<RectTransform>(), min, max);
            return card;
        }

        internal static TextMeshProUGUI AddInkLabel(
            Transform parent,
            string text,
            float size,
            TextAlignmentOptions alignment)
        {
            var label = AddLabel(parent, text, size, alignment);
            label.color = InkText();
            return label;
        }

        internal static TextMeshProUGUI AddAnchoredLabel(
            Transform parent,
            string name,
            string text,
            Vector2 min,
            Vector2 max,
            float size,
            TextAlignmentOptions alignment,
            Color color)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            Anchor(holder.GetComponent<RectTransform>(), min, max);
            var label = AddLabel(holder.transform, text, size, alignment);
            label.color = color;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(12, size * 0.58f);
            label.fontSizeMax = size;
            Stretch(label.GetComponent<RectTransform>());
            return label;
        }

        internal static Button MakeMockupButton(
            Transform parent,
            string commandName,
            string display,
            Vector2 min,
            Vector2 max,
            Color color,
            UiCommand command = UiCommand.None,
            int param = 0)
        {
            var go = CreatePanel(commandName, parent, color);
            Anchor(go.GetComponent<RectTransform>(), min, max);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            SetUiCommand(go, command, param);
            var label = AddLabel(go.transform, display, 28, TextAlignmentOptions.Center);
            label.color = color == GreenButton() || color == OrangeButton() ? Color.white : InkText();
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = 30;
            Stretch(label.GetComponent<RectTransform>(), 8, 8, 4, 4);
            return button;
        }

        internal static Color GreenButton()
        {
            return new Color(0.39f, 0.67f, 0.17f, 1f);
        }

        internal static void ConfigureLayerCanvas(GameObject layer, int sortingOrder, bool requiresRaycaster)
                {
                    if (layer == null)
                    {
                        return;
                    }

                    var layerCanvas = layer.GetComponent<Canvas>();
                    if (layerCanvas == null)
                    {
                        layerCanvas = layer.AddComponent<Canvas>();
                    }

                    layerCanvas.overrideSorting = true;
                    layerCanvas.sortingLayerName = "Default";
                    layerCanvas.sortingOrder = sortingOrder;

                    if (requiresRaycaster && layer.GetComponent<GraphicRaycaster>() == null)
                    {
                        layer.AddComponent<GraphicRaycaster>();
                    }
                }

        internal static string FormatSigned(int value)
        {
            return value >= 0 ? $"+{value:N0}" : value.ToString("N0");
        }

        internal static void EnsureEventSystem()
        {
            var existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                {
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }

                return;
            }

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        internal static GameObject CreateRow(Transform parent)
        {
            var row = CreatePanel("Row", parent, new Color(0f, 0f, 0f, 0f));
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            row.AddComponent<LayoutElement>().preferredHeight = 90;
            return row;
        }

        internal static TextMeshProUGUI AddStatCard(Transform parent, string name, string text)
        {
            var card = CreatePanel(name, parent, new Color(0.10f, 0.11f, 0.16f, 0.72f));
            var layoutElement = card.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = 78;
            layoutElement.flexibleWidth = 1f;
            var label = AddLabel(card.transform, text, 22, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = 24;
            Stretch(label.GetComponent<RectTransform>(), 8, 8, 6, 6);
            return label;
        }

        internal static void ApplySlicedSprite(Image image, Sprite sprite, Color fallbackColor)
        {
            ApplySprite(image, sprite, fallbackColor);
            if (image != null && sprite != null)
            {
                image.type = Image.Type.Sliced;
            }
        }

        internal static void ApplyAspectSprite(Image image, Sprite sprite, Color fallbackColor)
        {
            ApplySprite(image, sprite, fallbackColor);
            if (image != null)
            {
                image.preserveAspect = true;
            }
        }
    }
}
