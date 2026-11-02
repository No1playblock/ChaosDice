using ChaosDice;
using ChaosDice.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.EditorTools
{
    internal static class ChaosDiceDiceOverlayMockupApply
    {
        private const string MenuPath = "Tools/ChaosDice/Apply DiceOverlay Mockup";
        private const string AssetRoot = "Assets/Art/UIAssets/diceOverlay/";
        private static TMP_FontAsset font;

        [MenuItem(MenuPath)]
        private static void Apply()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("DiceOverlay 목업 적용은 Edit Mode에서만 실행할 수 있습니다.");
                return;
            }

            var overlay = Find("ChaosDiceUI/ChaosDiceCanvas/Root/DiceOverlay");
            if (overlay == null)
            {
                Debug.LogError("DiceOverlay 루트를 찾지 못했습니다.");
                return;
            }

            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/BMJUA_ttf SDF.asset");
            Undo.RegisterFullObjectHierarchyUndo(overlay, "Apply DiceOverlay mockup");
            for (var i = overlay.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(overlay.transform.GetChild(i).gameObject);
            }

            var rootImage = overlay.GetComponent<UnityEngine.UI.Image>();
            rootImage.sprite = null;
            rootImage.type = UnityEngine.UI.Image.Type.Simple;
            rootImage.color = new Color(0f, 0f, 0f, 0.66f);
            rootImage.raycastTarget = true;
            Stretch(overlay.GetComponent<RectTransform>());

            var sheet = Panel(overlay.transform, "DiceOverlaySheet", 0f, -20f, 960f, 1610f, Sprite("panel_overlay_base_9slice.png"), Color.white);
            Header(sheet.transform);
            var content = Panel(sheet.transform, "MainContentPanel", 0f, 82f, 860f, 1130f,
                Sprite("panel_section_9slice.png"), Color.white);
            Betting(content.transform);
            DiceRoll(content.transform);
            Multiplier(content.transform);
            SectionOutlines(content.transform);
            Settlement(sheet.transform);
            Actions(sheet.transform);

            overlay.SetActive(true);
            EditorUtility.SetDirty(overlay);
            EditorSceneManager.MarkSceneDirty(overlay.scene);
            Debug.Log("DiceOverlay 목업 UGUI 적용 완료 — DiceOverlay 서브트리만 변경했습니다.");
        }

        private static void Header(Transform parent)
        {
            var header = EmptyPanel(parent, "Header", 0f, 710f, 860f, 130f);
            Icon(header.transform, "TitleSparkLeft", -310f, 8f, 48f, 54f, "icon_sparkle.png");
            Icon(header.transform, "TitleDieLeft", -245f, 8f, 62f, 68f, "icon_roll_die.png");
            Label(header.transform, "DiceOverlayTitle", "야추 타임!", 0f, 8f, 520f, 90f, 62f, Ink(), TextAlignmentOptions.Center);
            Icon(header.transform, "TitleDieRight", 250f, 8f, 58f, 64f, "icon_roll_die.png");
            Icon(header.transform, "TitleSparkRight", 310f, 8f, 44f, 50f, "icon_sparkle.png");
            Button(header.transform, "DICE_CLOSE", string.Empty, 390f, 8f, 82f, 82f, "icon_close.png", UiCommand.DiceClose);
        }

        private static void Betting(Transform parent)
        {
            var section = EmptyPanel(parent, "BettingSection", 0f, 363f, 830f, 405f);
            Label(section.transform, "BettingTitle", "1. 베팅액 선택", -250f, 158f, 360f, 58f, 38f, Ink(), TextAlignmentOptions.Left);
            Icon(section.transform, "GoldIcon", -278f, 105f, 46f, 48f, "Assets/Art/UIAssets/Shared/paw_coin_honey_gold.png");
            Label(section.transform, "DiceOverlayGold", "보유 골드  1,240", -20f, 105f, 470f, 52f, 31f, Ink(), TextAlignmentOptions.Left);

            Button(section.transform, "DICE_PRESET_0", "최소", -278f, 37f, 250f, 76f, "button_minimum_selected_9slice.png", UiCommand.StakePreset, 0, 34f, Ink());
            Button(section.transform, "DICE_PRESET_1", "1/2", 0f, 37f, 250f, 76f, "button_preset_normal_9slice.png", UiCommand.StakePreset, 1, 34f, Ink());
            Button(section.transform, "DICE_PRESET_2", "올인", 278f, 37f, 250f, 76f, "button_preset_selected_9slice.png", UiCommand.StakePreset, 2, 34f, Ink());
            Button(section.transform, "DICE_STAKE_MINUS", string.Empty, -376f, -61f, 72f, 72f, "button_stepper_minus.png", UiCommand.StakeAdjust, -10);
            Button(section.transform, "DICE_STAKE_PLUS", string.Empty, 376f, -61f, 72f, 72f, "button_stepper_plus.png", UiCommand.StakeAdjust, 10);
            StakeSlider(section.transform);

            var chip = Panel(section.transform, "DiceStakeAmountPanel", 0f, -145f, 370f, 76f, Sprite("panel_input_chip_9slice.png"), Color.white);
            Label(chip.transform, "DiceStakeLabel", "베팅", -92f, 0f, 90f, 52f, 30f, Ink(), TextAlignmentOptions.Center);
            Icon(chip.transform, "StakeGoldIcon", -26f, 0f, 42f, 44f, "Assets/Art/UIAssets/Shared/paw_coin_honey_gold.png");
            var stakeText = Label(chip.transform, "DiceStakeAmount", "320", 62f, 0f, 120f, 54f, 40f, Ink(), TextAlignmentOptions.Center);
            var stakeInput = stakeText.transform.parent.gameObject.AddComponent<TMP_InputField>();
            stakeInput.textComponent = stakeText;
            stakeInput.textViewport = stakeText.transform.parent.GetComponent<RectTransform>();
            stakeInput.targetGraphic = stakeText;
            stakeInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            stakeInput.characterValidation = TMP_InputField.CharacterValidation.Integer;
            stakeInput.lineType = TMP_InputField.LineType.SingleLine;
            stakeInput.onFocusSelectAll = true;
            Icon(chip.transform, "StakeEditIcon", 143f, 0f, 38f, 40f, "icon_betting_edit.png");
        }

        private static void StakeSlider(Transform parent)
        {
            var go = new GameObject("DiceStakeSlider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), 0f, -61f, 650f, 74f);
            var slider = go.GetComponent<Slider>();
            slider.minValue = 10f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.value = 10f;
            var background = Image(go.transform, "Background", 0f, 0f, 620f, 34f, Sprite("slider_track_9slice.png"), false);
            var fill = Image(go.transform, "DiceStakeSliderFill", 0f, 0f, 620f, 34f, Sprite("slider_track_full_9slice.png"), false);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            var handle = Image(go.transform, "Handle", 0f, 0f, 68f, 68f, Sprite("slider_knob.png"), true);
            background.raycastTarget = true;
            handle.raycastTarget = true;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
        }

        private static void DiceRoll(Transform parent)
        {
            var section = EmptyPanel(parent, "DiceRollSection", 0f, 0f, 830f, 320f);
            Label(section.transform, "DiceRollTitle", "2. 주사위 굴리기 · 무료 2회", -145f, 126f, 540f, 54f, 36f, Ink(), TextAlignmentOptions.Left);
            var row = EmptyPanel(section.transform, "DiceOverlayDiceRow", 0f, 25f, 810f, 142f);
            for (var i = 0; i < 5; i++)
            {
                var die = EmptyPanel(row.transform, "DICE_" + i, -320f + i * 160f, 0f, 138f, 138f);
                var button = die.AddComponent<UnityEngine.UI.Button>();
                Tag(die, UiCommand.DiceHold, i);
                var face = Image(die.transform, "DICE_FACE_" + i, 0f, 0f, 128f, 128f, Sprite("dice_face_" + (i + 1) + ".png"), true);
                face.raycastTarget = true;
                button.targetGraphic = face;
                var spin = Image(die.transform, "DICE_SPIN_" + i, 0f, 0f, 128f, 128f, Sprite("dice_face_1.png"), true);
                spin.gameObject.SetActive(false);
                var held = Image(die.transform, "DICE_HOLD_" + i, 0f, 0f, 142f, 142f, Sprite("dice_held_frame.png"), true);
                held.enabled = false;
                var heldLabel = Panel(die.transform, "DICE_HOLD_LABEL_" + i, 0f, -54f, 88f, 38f, Sprite("button_minimum_selected_9slice.png"), Color.white);
                Label(heldLabel.transform, "Text", "고정", 0f, 0f, 72f, 30f, 21f, Ink(), TextAlignmentOptions.Center);
                heldLabel.SetActive(false);
            }
            Label(section.transform, "DiceHoldHint", "고정할 주사위를 선택하세요", 0f, -80f, 640f, 44f, 27f, new Color(0.25f, 0.25f, 0.22f), TextAlignmentOptions.Center);
        }

        private static void Multiplier(Transform parent)
        {
            var section = EmptyPanel(parent, "MultiplierSection", 0f, -367f, 830f, 390f);
            var rank = Panel(section.transform, "RankSummary", -240f, 0f, 350f, 350f, Sprite("badge_current_hand_9slice.png"), Color.white);
            Label(rank.transform, "DiceRankLabel", "굴리기 전", 0f, 0f, 310f, 178f, 56f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            var names = new[] { "야추", "스트레이트", "포카인드", "풀하우스", "트리플", "투페어", "원페어", "꽝" };
            for (var i = 0; i < names.Length; i++)
            {
                var row = Panel(section.transform, "DICE_PAYOUT_ROW_" + i, 210f, 151f - i * 43f, 430f, 41f,
                    Sprite("panel_multiplier_table_row.png"), Color.white);
                row.GetComponent<UnityEngine.UI.Image>().enabled = i == 2;
                var outline = row.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = new Color(0f, 1f, 0.139f, 1f);
                outline.effectDistance = new Vector2(5f, 5f);
                outline.useGraphicAlpha = false;
                outline.enabled = i == 2;
                var textColor = i == 7 ? new Color(0.7f, 0.12f, 0.08f) : new Color(0.24f, 0.11f, 0.39f);
                Label(row.transform, "Name", names[i], -130f, 0f, 120f, 38f, 22f, textColor, TextAlignmentOptions.Left);
                Label(row.transform, "Value", string.Empty, 2f, 0f, 136f, 38f, 22f, textColor, TextAlignmentOptions.Right);
                Label(row.transform, "Equals", "=", 83f, 0f, 20f, 38f, 22f, textColor, TextAlignmentOptions.Center);
                Label(row.transform, "Amount", string.Empty, 143f, 0f, 86f, 38f, 22f, textColor, TextAlignmentOptions.Right);
            }
        }

        private static void Settlement(Transform parent)
        {
            var section = Panel(parent, "ExpectedPayoutSection", 0f, -575f, 860f, 150f, Sprite("panel_settlement_9slice.png"), Color.white);
            Label(section.transform, "DicePayoutLabel", "예상 정산", -310f, 35f, 190f, 54f, 34f, Ink(), TextAlignmentOptions.Left);
            Label(section.transform, "DicePayoutFormula", "320 x 0.15", -5f, 35f, 380f, 54f, 34f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
            Label(section.transform, "DicePayoutEquals", "=", 200f, 35f, 24f, 54f, 34f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            Label(section.transform, "DicePayoutResult", "48", 312.5f, 35f, 185f, 54f, 34f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
            Panel(section.transform, "SettlementDivider", 0f, 0f, 790f, 3f, null, Ink());
            Label(section.transform, "NetLabel", "순손익", -310f, -38f, 190f, 54f, 34f, Ink(), TextAlignmentOptions.Left);
            Label(section.transform, "DiceNetResult", "−272", 105f, -38f, 600f, 54f, 34f, new Color(0.75f, 0.08f, 0.05f), TextAlignmentOptions.Right);
            foreach (var text in section.GetComponentsInChildren<TMP_Text>(true))
            {
                text.enableAutoSizing = false;
                text.fontStyle = FontStyles.Normal;
                if (text.transform.parent.name != "DiceNetResult") text.color = ChaosDiceUiPalette.TextBody;
            }
        }

        private static void Actions(Transform parent)
        {
            var actions = EmptyPanel(parent, "ActionButtons", 0f, -710f, 860f, 126f);
            var roll = Button(actions.transform, "DICE_ROLL", "굴리기 (2)", -217f, 0f, 414f, 120f, "button_roll_9slice.png", UiCommand.DiceRoll, 0, 43f, Color.white);
            Icon(roll.transform, "RollIcon", -142f, 0f, 72f, 78f, "icon_roll_die.png");
            Place(roll.transform.Find("Text").GetComponent<RectTransform>(), 55f, 0f, 270f, 90f);
            var confirm = Button(actions.transform, "DICE_CONFIRM", "확정", 217f, 0f, 414f, 120f, "button_confirm_9slice.png", UiCommand.DiceConfirm, 0, 45f, Color.white);
            Icon(confirm.transform, "ConfirmIcon", -122f, 0f, 68f, 72f, "icon_confirm.png");
            Place(confirm.transform.Find("Text").GetComponent<RectTransform>(), 55f, 0f, 250f, 90f);
        }

        private static GameObject Button(Transform parent, string name, string text, float x, float y, float w, float h, string sprite, UiCommand command, int param = 0, float size = 30f, Color? textColor = null)
        {
            var go = Panel(parent, name, x, y, w, h, Sprite(sprite), Color.white);
            var button = go.AddComponent<UnityEngine.UI.Button>();
            var targetImage = go.GetComponent<UnityEngine.UI.Image>();
            targetImage.raycastTarget = true;
            button.targetGraphic = targetImage;
            button.transition = Selectable.Transition.ColorTint;
            Tag(go, command, param);
            if (!string.IsNullOrEmpty(text)) Label(go.transform, "Text", text, 0f, 0f, w - 24f, h - 16f, size, textColor ?? Color.white, TextAlignmentOptions.Center);
            return go;
        }

        private static void Tag(GameObject go, UiCommand command, int param)
        {
            var tag = go.AddComponent<UiCommandTag>();
            tag.Command = command;
            tag.Param = param;
        }

private static GameObject EmptyPanel(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), x, y, w, h);
            return go;
        }

        private static GameObject Panel(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), x, y, w, h);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.preserveAspect = false;
            image.color = sprite != null ? Color.white : color;
            image.raycastTarget = false;
            return go;
        }

        private static UnityEngine.UI.Image Image(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, bool preserve)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), x, y, w, h);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = preserve;
            image.raycastTarget = false;
            return image;
        }

        private static void Icon(Transform parent, string name, float x, float y, float w, float h, string sprite)
        {
            Image(parent, name, x, y, w, h, Sprite(sprite), true);
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text, float x, float y, float w, float h, float size, Color color, TextAlignmentOptions alignment)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            Place(holder.GetComponent<RectTransform>(), x, y, w, h);
            var labelGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(holder.transform, false);
            Stretch(labelGo.GetComponent<RectTransform>());
            var label = labelGo.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(14f, size * 0.64f);
            label.fontSizeMax = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            return label;
        }

        private static Sprite Sprite(string file)
        {
            var path = file.StartsWith("Assets/") ? file : AssetRoot + file;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            var objects = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var item in objects) if (item is Sprite nested) return nested;
            Debug.LogWarning("DiceOverlay sprite missing: " + path);
            return null;
        }

        private static GameObject Find(string path)
        {
            var parts = path.Split('/');
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != parts[0]) continue;
                var current = root.transform;
                for (var i = 1; i < parts.Length && current != null; i++) current = current.Find(parts[i]);
                return current != null ? current.gameObject : null;
            }
            return null;
        }

        private static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            rect.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static Color Ink() => new Color(0.075f, 0.07f, 0.055f, 1f);


private static void SectionOutlines(Transform parent)
        {
            OutlineDivider(parent, "SectionOutline_BettingDice", 160f);
            OutlineDivider(parent, "SectionOutline_DicePayout", -166f);
        }

        private static void OutlineDivider(Transform parent, string name, float y)
        {
            var divider = Panel(parent, name, 0f, y, 820f, 3f, null, Ink());
            var outline = divider.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(1f, 0.91f, 0.72f, 0.9f);
            outline.effectDistance = new Vector2(0f, 2f);
            outline.useGraphicAlpha = false;
        }
}
}
