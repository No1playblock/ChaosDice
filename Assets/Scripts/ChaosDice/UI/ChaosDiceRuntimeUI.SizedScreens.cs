using ChaosDice.UI;

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private const string InGameHudActionBarMarkerName = "_ActionBar5SlotRadial_v1";
        private const string InGameHudZoneAMarkerName = "_HudZoneA5Elements_v1";

        internal readonly struct HudActionSlot
        {
            public HudActionSlot(string name, float x, float width, float height)
            {
                Name = name;
                X = x;
                Width = width;
                Height = height;
            }

            public readonly string Name;
            public readonly float X;
            public readonly float Width;
            public readonly float Height;
        }

        internal static readonly HudActionSlot[] InGameHudActionSlots =
        {
            new HudActionSlot("PortraitImage", -440f, 140f, 140f),
            new HudActionSlot("ROLL TOWER", -240f, 180f, 144f),
            new HudActionSlot("START WAVE", 0f, 200f, 150f),
            new HudActionSlot("GAMBLE 40", 210f, 120f, 120f),
            new HudActionSlot("ULTIMATE", 430f, 160f, 160f),
        };

        private GameObject CreateMainLobbySizedPanel(Transform parent)
        {
            var panel = CreatePanel("MainLobby", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(panel.GetComponent<RectTransform>());

            // TODO(asset): TopResourceBar keeps its authored outline/grain; tint is the palette bridge until repaint is final.
            var lobbyTop = AddPixelPanel(panel.transform, "TopResourceBar", 0, 0, 1008, 152, ChaosDiceUiPalette.PanelCream, skin != null ? skin.TopResourceBar : null);
            lobbyTop.GetComponent<Image>().color = ChaosDiceUiPalette.PanelCream;
            PlaceAnchored(lobbyTop.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0, -28, 1008, 152);
            var goldSlot = AddPixelPanel(lobbyTop.transform, "SilverBellResourceSlot", 0, 0, 452, 86, ChaosDiceUiPalette.PanelCream, null);
            PlaceAnchored(goldSlot.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), -260, 0, 452, 86);
            AddPixelImage(goldSlot.transform, "SilverBellIcon", skin != null ? skin.IconPermanentBell : null, -154, 0, 70, 72, Color.white, true);
            lobbySilverBellText = AddPixelText(goldSlot.transform, "LobbySilverBellAmount", "125,680", 26, 0, 205, 62, 34, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            EnsureLobbyChuruChip(panel.transform);
            AddMainLobbyV4Profile(panel.transform);

            var selector = AddPixelPanel(panel.transform, "CharacterSelector", 0, 0, 1080, 1260, new Color(0f, 0f, 0f, 0f), null);
            PlaceAnchored(selector.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0, 40, 1080, 1260);
            var info = AddPixelPanel(selector.transform, "CharacterInfo", 0, 495, 700, 260, new Color(0f, 0f, 0f, 0f), null);
            commanderName = AddPixelText(info.transform, "CharacterName", "\uB300\uBC15", 0, 80, 460, 100, 64, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            var styleBadge = AddPixelPanel(info.transform, "CharacterStyleBadge", 0, -5, 300, 77, ChaosDiceUiPalette.BtnPrimaryCta, skin != null ? skin.MainLobbyV4StyleBadge : null);
            styleBadge.GetComponent<Image>().color = ChaosDiceUiPalette.BtnPrimaryCta;
            commanderStyleText = AddPixelText(info.transform, "CharacterStyle", "\uD55C\uBC29 \uBCA0\uD305", 0, -5, 276, 66, 30, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            commanderBestRecordText = AddPixelText(info.transform, "CharacterBestRecord", "\uCD5C\uACE0 \uAE30\uB85D: \uC6E8\uC774\uBE0C 48", 0, -85, 520, 58, 30, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            commanderDetails = commanderStyleText;

            var imageStage = AddPixelPanel(selector.transform, "CharacterImageStage", 0, -105, 820, 910, new Color(0f, 0f, 0f, 0f), null);
            commanderFullBodyImage = AddPixelImage(imageStage.transform, "CharacterFullBody", skin != null ? skin.IconCommanderUpgrade : null, 0, -30, 640, 900, Color.white, true);
            commanderFullBodyFallbackText = AddPixelText(imageStage.transform, "CharacterImageFallback", "\uB300\uBC15", 0, -290, 420, 70, 32, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            var controls = AddPixelPanel(selector.transform, "CharacterControls", 0, 40, 980, 720, new Color(0f, 0f, 0f, 0f), null);
            MakePixelButton(controls.transform, "<", string.Empty, -340, 250, 120, 131, Color.white, 1, skin != null ? skin.MainLobbyV4PreviousButton : null, UiCommand.CommanderStep, -1);
            MakePixelButton(controls.transform, ">", string.Empty, 340, 250, 120, 131, Color.white, 1, skin != null ? skin.MainLobbyV4NextButton : null, UiCommand.CommanderStep, 1);

            var startArea = AddPixelPanel(panel.transform, "StartArea", 0, 0, 900, 290, new Color(0f, 0f, 0f, 0f), null);
            PlaceAnchored(startArea.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0, 258, 900, 263);
            MakePixelButton(startArea.transform, "START RUN", "\uAC8C\uC784 \uC2DC\uC791", 0, 0, 900, 263, Color.white, 64, skin != null ? skin.MainLobbyV4GameStartButton : null, UiCommand.StartRun);
            AddMainLobbyV4BottomNav(panel.transform, LobbyScreenMain, 0);
            return panel;
        }

        private GameObject CreateMainHudSizedPanel(Transform parent)
        {
            var panel = CreatePanel("MainHUD", parent, new Color(0f, 0f, 0f, 0f));
            Stretch(panel.GetComponent<RectTransform>());

            var hudTop = AddPixelPanel(panel.transform, "TopResourceBar", 0, 0, 1080, 96, new Color(0.04f, 0.045f, 0.055f, 0.96f), skin != null ? skin.InGameHudTopStatusPanel : null);
            PlaceAnchored(hudTop.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0, 0, 1080, 96);
            BuildInGameHudZoneA(hudTop.transform);
            topText = AddPixelText(hudTop.transform, "HudTopText", "\uC900\uBE44  |  \uBCF4\uB4DC 0/25", 0, -34, 640, 24, 14, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);

            var field = AddPixelPanel(panel.transform, "PlayField", 0, 74, 1080, 1180, new Color(0f, 0f, 0f, 0f), null);
            boardText = AddPixelText(field.transform, "BoardStatus", string.Empty, 0, 360, 24, 24, 12, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            towerText = AddPixelText(field.transform, "TowerCard", string.Empty, 0, 330, 24, 24, 12, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            enemyText = AddPixelText(field.transform, "EnemyCard", string.Empty, 0, 300, 24, 24, 12, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            emptyBoardText = AddPixelText(field.transform, "EmptyBoardPrompt", string.Empty, 0, 270, 24, 24, 12, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            boardFullText = AddPixelText(field.transform, "BoardFullBanner", string.Empty, 0, 240, 24, 24, 12, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            AddBoardUpgradeUi(panel.transform, field.transform);

            var baseGauge = AddPixelPanel(field.transform, "BaseHpGauge", 0, -454, 390, 64, new Color(0.08f, 0.07f, 0.06f, 0.96f), skin != null ? skin.InGameHudUltimatePanel : null);
            AddPixelImage(baseGauge.transform, "BaseHpIcon", skin != null ? skin.InGameHudGoldIcon : null, -162, 0, 44, 44, Color.white, true);
            AddPixelImage(baseGauge.transform, "BaseHpEmpty", skin != null ? skin.InGameHudUltimateProgressEmpty : null, 28, 0, 284, 38, Color.white, false);
            baseHpFill = AddPixelImage(baseGauge.transform, "BaseHpFill", skin != null ? skin.InGameHudUltimateProgressFull : null, 28, 0, 284, 38, new Color(0.56f, 0.95f, 0.35f, 1f), false);
            baseHpFill.type = Image.Type.Filled;
            baseHpFill.fillMethod = Image.FillMethod.Horizontal;
            baseHpFill.fillOrigin = 0;
            baseHpFill.fillAmount = 1f;
            baseText = AddPixelText(baseGauge.transform, "BaseCard", "25/25", 28, 0, 260, 44, 28, Color.white, TextAlignmentOptions.Center);

            var status = AddPixelPanel(panel.transform, "GambleResult", 0, -514, 12, 12, new Color(0f, 0f, 0f, 0f), null);
            gambleText = AddPixelText(status.transform, "GambleText", string.Empty, 0, 0, 12, 12, 12, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            payoutTableText = AddPixelText(status.transform, "PayoutTable", string.Empty, 0, -14, 12, 12, 12, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            var diceRow = CreatePanel("DiceRow", status.transform, new Color(0f, 0f, 0f, 0f));
            Place(diceRow.GetComponent<RectTransform>(), 0, 0, 12, 12);
            for (var i = 0; i < gambleDiceImages.Length; i++)
            {
                gambleDiceImages[i] = CreateDiceImage(diceRow.transform);
                gambleDiceImages[i].color = new Color(1f, 1f, 1f, 0f);
            }

            var actionBar = AddPixelPanel(panel.transform, "Buttons", 0, 0, 1080, 211, new Color(0.045f, 0.05f, 0.06f, 0.96f), skin != null ? skin.InGameHudTopStatusPanel : null);
            PlaceAnchored(actionBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), 0, 108, 1080, 211);
            BuildInGameHudActionBar(actionBar.transform);
            return panel;
        }

        private void EnsureInGameHudActionBar()
        {
            var actionBar = FindChild(runPanel != null ? runPanel.transform : null, "Buttons");
            if (actionBar == null)
            {
                return;
            }

            var rect = actionBar.GetComponent<RectTransform>();
            if (rect != null)
            {
                PlaceAnchored(rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), 0, 108, 1080, 211);
            }

            var image = actionBar.GetComponent<Image>();
            if (image != null)
            {
                ApplySprite(image, skin != null ? skin.InGameHudTopStatusPanel : null, new Color(0.045f, 0.05f, 0.06f, 0.96f));
            }

            SyncInGameHudUltimateRingSprites(actionBar.transform);

            if (actionBar.transform.Find(InGameHudActionBarMarkerName) != null || Application.isPlaying)
            {
                return;
            }

            for (var i = actionBar.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(actionBar.transform.GetChild(i).gameObject);
            }

            BuildInGameHudActionBar(actionBar.transform);
        }

        private void EnsureInGameHudZoneA()
        {
            var strip = FindChild(runPanel != null ? runPanel.transform : null, "TopResourceBar");
            if (strip == null)
            {
                return;
            }

            var rect = strip.GetComponent<RectTransform>();
            if (rect != null)
            {
                PlaceAnchored(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0, 0, 1080, 96);
            }

            var image = strip.GetComponent<Image>();
            if (image != null)
            {
                ApplySprite(image, skin != null ? skin.InGameHudTopStatusPanel : null, new Color(0.04f, 0.045f, 0.055f, 0.96f));
            }

            if (strip.transform.Find(InGameHudZoneAMarkerName) != null || Application.isPlaying)
            {
                return;
            }

            var preservedTopText = FindChild(strip.transform, "HudTopText");
            if (preservedTopText != null)
            {
                preservedTopText.transform.SetParent(strip.transform.parent, false);
            }

            for (var i = strip.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(strip.transform.GetChild(i).gameObject);
            }

            BuildInGameHudZoneA(strip.transform);

            if (preservedTopText != null)
            {
                preservedTopText.transform.SetParent(strip.transform, false);
                Place(preservedTopText.GetComponent<RectTransform>(), 0, -34, 640, 24);
                topText = FindFirstLabel(preservedTopText);
            }
            else
            {
                topText = AddPixelText(strip.transform, "HudTopText", "\uC900\uBE44  |  \uBCF4\uB4DC 0/25", 0, -34, 640, 24, 14,
                    new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }

        private void BuildInGameHudZoneA(Transform strip)
        {
            var goldPanel = AddPixelPanel(strip, "GoldPanel", -396, 0, 240, 64,
                new Color(0.02f, 0.025f, 0.03f, 0.92f), skin != null ? skin.InGameHudScorePanel : null);
            AddPixelImage(goldPanel.transform, "GoldIcon", skin != null ? skin.InGameHudGoldIcon : null,
                -84, 0, 50, 50, Color.white, true);
            goldText = AddPixelText(goldPanel.transform, "GoldCard", "100", 32, 0, 168, 52, 27,
                InkText(), TextAlignmentOptions.Center);

            var wavePanel = AddPixelPanel(strip, "WavePanel", 0, 0, 180, 64,
                new Color(0f, 0f, 0f, 0f), null);
            waveText = AddPixelText(wavePanel.transform, "WaveCard", "W3", -22, 0, 120, 60, 52,
                InkText(), TextAlignmentOptions.Center);
            nextWaveBadge = AddPixelPanel(wavePanel.transform, "NextWaveBadge", 62, 0, 44, 44,
                new Color(0.68f, 0.19f, 0.12f, 0.94f), skin != null ? skin.InGameHudScorePanel : null);
            nextWaveText = AddPixelText(nextWaveBadge.transform, "NextWaveChip", "\u25B2", 0, 0, 40, 40, 26,
                InkText(), TextAlignmentOptions.Center);

            var bellPanel = AddPixelPanel(strip, "BellPanel", 300, 0, 110, 64,
                new Color(0.02f, 0.025f, 0.03f, 0.92f), skin != null ? skin.InGameHudScorePanel : null);
            AddPixelImage(bellPanel.transform, "BellIcon", skin != null ? skin.InGameHudSilverBellIcon : null,
                -30, 0, 42, 42, Color.white, true);
            bellText = AddPixelText(bellPanel.transform, "BellCard", "0", 26, 0, 56, 52, 27,
                InkText(), TextAlignmentOptions.Center);

            MakePixelButton(strip, "HUD_SPEED", "1x", 404, 0, 64, 64,
                new Color(0.16f, 0.15f, 0.23f, 1f), 26, skin != null ? skin.InGameHudPauseButton : null,
                UiCommand.HudSpeedToggle);
            MakePixelButton(strip, "PAUSE", string.Empty, 488, 0, 72, 72,
                new Color(0.16f, 0.15f, 0.23f, 1f), 1, skin != null ? skin.InGameHudPauseButton : null,
                UiCommand.Pause);

            ConfigureCurrencyCounterText(goldText);
            ConfigureCurrencyCounterText(bellText);

            var marker = new GameObject(InGameHudZoneAMarkerName);
            marker.transform.SetParent(strip, false);
            marker.SetActive(false);
        }

        private void SyncInGameHudUltimateRingSprites(Transform actionBar)
        {
            var ringSprite = skin != null ? skin.InGameHudCommanderPortraitRing : null;
            if (ringSprite == null)
            {
                return;
            }

            var background = FindChild(actionBar, "UltimateRingBackground");
            var fill = FindChild(actionBar, "UltimateRingFill");
            var glow = FindChild(actionBar, "UltimateReadyGlow");
            if (background != null)
            {
                background.GetComponent<Image>().sprite = ringSprite;
            }

            if (fill != null)
            {
                fill.GetComponent<Image>().sprite = ringSprite;
            }

            if (glow != null)
            {
                glow.GetComponent<Image>().sprite = ringSprite;
            }
        }

        private void BuildInGameHudActionBar(Transform actionBar)
        {
            var portraitSlot = InGameHudActionSlots[0];
            var drawSlot = InGameHudActionSlots[1];
            var startSlot = InGameHudActionSlots[2];
            var gambleSlot = InGameHudActionSlots[3];
            var ultimateSlot = InGameHudActionSlots[4];
            commanderPortraitImage = AddPixelImage(actionBar, "PortraitImage",
                skin != null ? skin.GetCommanderPortraitSprite(0) : null, portraitSlot.X, 0, portraitSlot.Width, portraitSlot.Height, Color.white, true);
            var portraitBorder = AddPixelImage(commanderPortraitImage.transform, "PortraitBorder",
                skin != null ? skin.InGameHudCommanderPortraitRing : null, 0, 0, 154, 154, Color.white, true);
            var profileButton = portraitBorder.gameObject.AddComponent<Button>();
            profileButton.targetGraphic = portraitBorder;
            SetUiCommand(portraitBorder.gameObject, UiCommand.OpenInGameProfile);

            var drawButton = AddHudActionButton(actionBar, drawSlot.Name, drawSlot.X, 0, drawSlot.Width, drawSlot.Height,
                new Color(0.95f, 0.62f, 0.08f, 1f), skin != null ? skin.InGameHudDrawButton : null, UiCommand.RollTower);
            AddPixelImage(drawButton.transform, "DrawIcon", skin != null ? skin.InGameHudDrawIcon : null, 0, 32, 76, 68, Color.white, true);
            AddPixelText(drawButton.transform, "DrawLabel", "\uD0C0\uC6CC \uC0DD\uC131", 0, -13, 140, 38, 27, Color.white, TextAlignmentOptions.Center);
            AddPixelPanel(drawButton.transform, "DrawCostPanel", 0, -51, 108, 34, new Color(0.36f, 0.20f, 0.05f, 0.72f), skin != null ? skin.InGameHudDrawCostPanel : null);
            AddPixelImage(drawButton.transform, "DrawCostIcon", skin != null ? skin.InGameHudGoldIcon : null, -29, -51, 23, 23, Color.white, true);
            AddPixelText(drawButton.transform, "DrawCostText", string.Empty, 15, -51, 62, 28, 21, CreamText(), TextAlignmentOptions.Center);

            var gambleButton = AddHudActionButton(actionBar, gambleSlot.Name, gambleSlot.X, 0, gambleSlot.Width, gambleSlot.Height,
                new Color(0.42f, 0.16f, 0.70f, 1f), skin != null ? skin.InGameHudGambleButton : null, UiCommand.OpenGamble);
            AddPixelImage(gambleButton.transform, "GambleIcon", skin != null ? skin.InGameHudGambleIcon : null, 0, 20, 62, 50, Color.white, true);
            AddPixelText(gambleButton.transform, "GambleLabel", "\uB3C4\uBC15", 0, -34, 108, 32, 22, Color.white, TextAlignmentOptions.Center);

            var startButton = AddHudActionButton(actionBar, startSlot.Name, startSlot.X, 0, startSlot.Width, startSlot.Height,
                new Color(0.96f, 0.62f, 0.08f, 1f), skin != null ? skin.InGameHudBattleStartButton : null, UiCommand.StartWave);
            AddPixelImage(startButton.transform, "BattleStartIcon", skin != null ? skin.InGameHudBattleStartIcon : null, 0, 32, 76, 72, Color.white, true);
            AddPixelText(startButton.transform, "BattleStartLabel", "\uC804\uD22C \uC2DC\uC791", 0, -36, 170, 52, 30, CreamText(), TextAlignmentOptions.Center);

            var ultimateButton = AddHudActionButton(actionBar, ultimateSlot.Name, ultimateSlot.X, 0, ultimateSlot.Width, ultimateSlot.Height,
                new Color(1f, 1f, 1f, 0.001f), skin != null ? skin.InGameHudUltimatePanel : null, UiCommand.Ultimate);

            ultimateRingBackground = AddPixelImage(ultimateButton.transform, "UltimateRingBackground",
                skin != null ? skin.InGameHudCommanderPortraitRing : null, 0, 0, 160, 160, ChaosDiceUiPalette.BgWallSlot, false);
            ultimateRingBackground.color = ChaosDiceUiPalette.BgWallSlot;
            ultimateIconImage = AddPixelImage(ultimateButton.transform, "UltimateIcon",
                AbilityIconSprite("abil_ultimate"), 0, 0, 83, 83, Color.white, true);
            ultimateRingFill = AddPixelImage(ultimateButton.transform, "UltimateRingFill",
                skin != null ? skin.InGameHudCommanderPortraitRing : null, 0, 0, 160, 160, ChaosDiceUiPalette.UltGaugeFill, false);
            ultimateRingFill.color = ChaosDiceUiPalette.UltGaugeFill;
            ultimateRingFill.type = Image.Type.Filled;
            ultimateRingFill.fillMethod = Image.FillMethod.Radial360;
            ultimateRingFill.fillOrigin = 2;
            ultimateRingFill.fillClockwise = true;
            ultimateRingFill.fillAmount = 0f;
            AddPixelPanel(ultimateButton.transform, "UltimateChargeBadge", 0, -57, 92, 32,
                ChaosDiceUiPalette.PanelCream, skin != null ? skin.InGameHudPortraitUltimateBackPanel : null);
            phaseText = AddPixelText(ultimateButton.transform, "UltimateChargeText",
                "0/" + CommanderAbilitySystem.UltimateChargeMax, 0, -57, 84, 28, 20, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);

            actionHintText = AddPixelText(actionBar, "ActionHint", string.Empty, 0, -96, 24, 24, 12,
                new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);

            var marker = new GameObject(InGameHudActionBarMarkerName);
            marker.transform.SetParent(actionBar, false);
            marker.SetActive(false);
        }

        private GameObject AddHudActionButton(Transform parent, string commandName, float x, float y, float width, float height, Color color, Sprite sprite, UiCommand command = UiCommand.None, int param = 0)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, color, sprite);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, command, param);
            return buttonObject;
        }

        private GameObject CreateDiceOverlayPanel(Transform parent)
        {
            var panel = CreatePanel("DiceOverlay", parent, new Color(0f, 0f, 0f, 0.66f));
            Stretch(panel.GetComponent<RectTransform>());

            var sheet = AddPixelPanel(panel.transform, "DiceOverlaySheet", 0, 35, 920, 1510, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceOverlayBase : null);

            var header = AddPixelPanel(sheet.transform, "Header", 0, 630, 820, 150, new Color(0f, 0f, 0f, 0f), null);
            AddPixelText(header.transform, "DiceOverlayTitle", "\uC57C\uCD94 \uD0C0\uC784!", 0, 20, 560, 90, 58, InkText(), TextAlignmentOptions.Center);
            AddPixelText(header.transform, "TitleSparkLeft", string.Empty, -270, 23, 60, 60, 36, Color.white, TextAlignmentOptions.Center);
            AddPixelText(header.transform, "TitleSparkRight", string.Empty, 270, 23, 60, 60, 36, Color.white, TextAlignmentOptions.Center);
            MakePixelButton(header.transform, "DICE_CLOSE", string.Empty, 358, 20, 96, 96, ChaosDiceUiPalette.Ink, 1, skin != null ? skin.ButtonClose : null, UiCommand.DiceClose);

            var bettingSection = AddPixelPanel(sheet.transform, "BettingSection", 0, 360, 800, 390, new Color(0f, 0f, 0f, 0f), null);
            AddPixelPanel(bettingSection.transform, "BettingTitlePanel", 0, 154, 760, 121, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceBettingTitlePanel : null);
            AddPixelText(bettingSection.transform, "BettingTitle", "1. \uBCA0\uD305\uC561 \uC120\uD0DD", 0, 156, 600, 70, 36, InkText(), TextAlignmentOptions.Center);
            diceOverlayGoldText = AddPixelText(bettingSection.transform, "DiceOverlayGold", "\uBCF4\uC720 \uACE8\uB4DC: 100", 25, 95, 420, 46, 28, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(bettingSection.transform, "GoldIcon", skin != null ? skin.IconCurrencyChip : null, -148, 95, 42, 43, Color.white, true);
            MakePixelButton(bettingSection.transform, "DICE_PRESET_0", "\uCD5C\uC18C", -250, 24, 180, 72, ChaosDiceUiPalette.PanelSunken, 30, skin != null ? skin.ButtonMin : null, UiCommand.StakePreset, 0);
            MakePixelButton(bettingSection.transform, "DICE_PRESET_1", "1/2", 0, 24, 180, 72, ChaosDiceUiPalette.PanelSunken, 32, skin != null ? skin.ButtonMin : null, UiCommand.StakePreset, 1);
            MakePixelButton(bettingSection.transform, "DICE_PRESET_2", "\uC62C\uC778", 250, 24, 190, 61, ChaosDiceUiPalette.PanelSunken, 30, skin != null ? skin.ButtonMin : null, UiCommand.StakePreset, 2);
            MakePixelButton(bettingSection.transform, "DICE_STAKE_MINUS", string.Empty, -350, -82, 70, 74, CreamButton(), 1, skin != null ? skin.ButtonStakeMinus : null, UiCommand.StakeAdjust, -10);
            MakePixelButton(bettingSection.transform, "DICE_STAKE_PLUS", string.Empty, 350, -82, 70, 74, CreamButton(), 1, skin != null ? skin.ButtonStakePlus : null, UiCommand.StakeAdjust, 10);
            CreateDiceStakeSlider(bettingSection.transform);
            var stakeAmountPanel = AddPixelPanel(bettingSection.transform, "DiceStakeAmountPanel", 0, -172, 290, 78, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.DiceExpectedPayoutPanel : null);
            AddPixelText(stakeAmountPanel.transform, "DiceStakeLabel", "\uBCA0\uD305", -82, 0, 72, 52, 29, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(stakeAmountPanel.transform, "StakeGoldIcon", skin != null ? skin.IconCurrencyChip : null, -22, 0, 44, 46, Color.white, true);
            diceOverlayStakeText = AddPixelText(stakeAmountPanel.transform, "DiceStakeAmount", "10", 58, 0, 112, 56, 34, InkText(), TextAlignmentOptions.Center);
            diceStakeInput = EnsureDiceStakeInput(diceOverlayStakeText.transform.parent.gameObject);

            AddPixelPanel(sheet.transform, "SectionDivider", 0, 105, 760, 4, ChaosDiceUiPalette.Ink, null);

            var rollSection = AddPixelPanel(sheet.transform, "DiceRollSection", 0, -45, 800, 310, new Color(0f, 0f, 0f, 0f), null);
            AddPixelPanel(rollSection.transform, "RollTitlePanel", 0, 130, 760, 74, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceBettingTitlePanel : null);
            AddPixelText(rollSection.transform, "DiceRollTitle", "2. \uC8FC\uC0AC\uC704 \uAD74\uB9AC\uAE30 (\uBB34\uB8CC 2\uD68C)", 0, 130, 720, 62, 34, InkText(), TextAlignmentOptions.Center);
            var diceRow = AddPixelPanel(rollSection.transform, "DiceOverlayDiceRow", 0, 32, 760, 132, new Color(0f, 0f, 0f, 0f), null);
            for (var i = 0; i < 5; i++)
            {
                var x = -304 + i * 152;
                var dieButton = AddPixelPanel(diceRow.transform, $"DICE_{i}", x, 0, 128, 128, ChaosDiceUiPalette.DiceFace, null);
                dieButton.AddComponent<Button>().targetGraphic = dieButton.GetComponent<Image>();
                SetUiCommand(dieButton, UiCommand.DiceHold, i);
                var die = AddPixelImage(dieButton.transform, "Face", skin != null && skin.DiceWhite != null && skin.DiceWhite.Length > 0 ? skin.DiceWhite[0] : null, 0, 0, 122, 128, Color.white, true);
                die.name = $"DICE_FACE_{i}";
                var spinSprite = skin != null && skin.DiceSpinFrames != null && skin.DiceSpinFrames.Length > 0
                    ? skin.DiceSpinFrames[0]
                    : null;
                var spin = AddPixelImage(dieButton.transform, $"DICE_SPIN_{i}", spinSprite, 0, 0, DICE_SPIN_WIDTH, DICE_SPIN_HEIGHT, Color.white, true);
                var spinAnimator = spin.gameObject.AddComponent<Animator>();
                spinAnimator.runtimeAnimatorController = skin != null ? skin.DiceSpinController : null;
                spin.gameObject.SetActive(false);
                var border = AddPixelImage(dieButton.transform, $"DICE_HOLD_{i}", skin != null ? skin.DiceBorder : null, 0, 0, 128, 128, ChaosDiceUiPalette.HighlightSelect, true);
                border.color = ChaosDiceUiPalette.HighlightSelect;
                border.enabled = false;
            }

            diceOverlayHintText = AddPixelText(rollSection.transform, "DiceHoldHint", "\uACE0\uC815\uD560 \uC8FC\uC0AC\uC704\uB97C \uD074\uB9AD\uD558\uC138\uC694", 0, -72, 620, 44, 25, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            var multiplierSection = AddPixelPanel(sheet.transform, "MultiplierSection", 0, -355, 760, 442, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceMultiplierTableOuter : null);
            var rankSummary = AddPixelPanel(multiplierSection.transform, "RankSummary", -230, 0, 260, 330, new Color(0f, 0f, 0f, 0f), null);
            diceOverlayRankText = AddPixelText(rankSummary.transform, "DiceRankLabel", "\uC6D0 \uD398\uC5B4", 0, 52, 240, 96, 52, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(rankSummary.transform, "MultiplierGuideLabel", "\uBC30\uC728 \uC77C\uB78C", 0, -52, 230, 50, 26, InkText(), TextAlignmentOptions.Center);
            for (var i = 0; i < OverlayPayoutRankOrder.Length; i++)
            {
                var y = 169 - i * 47;
                var rank = OverlayPayoutRankOrder[i];
                var textColor = rank == YahtzeeRank.None ? ChaosDiceUiPalette.Red : ChaosDiceUiPalette.TextBody;
                var row = AddPixelPanel(multiplierSection.transform, $"DICE_PAYOUT_ROW_{i}", 190, y, 430, 44, ChaosDiceUiPalette.PanelCream, skin != null ? skin.DiceMultiplierTableRow : null);
                row.GetComponent<Image>().enabled = false;
                var outline = row.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 1f, 0.139f, 1f);
                outline.effectDistance = new Vector2(5f, 5f);
                outline.useGraphicAlpha = false;
                outline.enabled = true;
                AddPixelText(row.transform, "Name", GetRankDisplayName(rank), -118, 0, 170, 38, 22, textColor, TextAlignmentOptions.Left);
                AddPixelText(row.transform, "Value", $"×{YahtzeeGambleSystem.GetMultiplier(rank):0.##}", 88, 0, 220, 38, 22, textColor, TextAlignmentOptions.Right);
            }

            var expectedSection = AddPixelPanel(sheet.transform, "ExpectedPayoutSection", 0, -615, 760, 78, ChaosDiceUiPalette.PanelSunken, skin != null ? skin.DiceExpectedPayoutPanel : null);
            AddPixelText(expectedSection.transform, "DicePayoutLabel", "\uC608\uC0C1 \uC815\uC0B0:", -278, 0, 180, 58, 27, InkText(), TextAlignmentOptions.Left);
            diceOverlayPayoutFormulaText = AddPixelText(expectedSection.transform, "DicePayoutFormula", "\uBCA0\uD305 10 =", 5, 0, 340, 58, 27, InkText(), TextAlignmentOptions.Right);
            diceOverlayPayoutText = AddPixelText(expectedSection.transform, "DicePayoutResult", "10", 274, 0, 210, 58, 29, InkText(), TextAlignmentOptions.Left);

            var actions = AddPixelPanel(sheet.transform, "ActionButtons", 0, -720, 760, 132, new Color(0f, 0f, 0f, 0f), null);
            var rollButton = MakePixelButton(actions.transform, "DICE_ROLL", "\uAD74\uB9AC\uAE30 (2)", -205, 0, 340, 132, ChaosDiceUiPalette.BtnBuild, 36, skin != null ? skin.ButtonRoll : null, UiCommand.DiceRoll);
            ConfigureDiceActionButtonPressFeedback(rollButton);
            AddPixelImage(rollButton.transform, "RollIcon", skin != null ? skin.DiceRollIcon : null, -110, 0, 75, 84, Color.white, true);
            var rollText = FindChild(rollButton.transform, "Text");
            if (rollText != null)
            {
                Place(rollText.GetComponent<RectTransform>(), 48, 0, 224, 98);
            }

            var confirmButton = MakePixelButton(actions.transform, "DICE_CONFIRM", "\uD655\uC815", 205, 0, 340, 132, ChaosDiceUiPalette.BtnPositive, 38, skin != null ? skin.ButtonConfirm : null, UiCommand.DiceConfirm);
            ConfigureDiceActionButtonPressFeedback(confirmButton);
            AddPixelImage(confirmButton.transform, "ConfirmIcon", skin != null ? skin.DiceConfirmIcon : null, -95, 0, 82, 84, Color.white, true);
            var confirmText = FindChild(confirmButton.transform, "Text");
            if (confirmText != null)
            {
                Place(confirmText.GetComponent<RectTransform>(), 48, 0, 220, 98);
            }

            panel.SetActive(false);
            return panel;
        }

        private Slider CreateDiceStakeSlider(Transform parent)
        {
            var sliderObject = new GameObject("DiceStakeSlider", typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(parent, false);
            Place(sliderObject.GetComponent<RectTransform>(), 0, -82, 575, 76);
            var slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 10;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.value = 10;

            var background = AddPixelImage(sliderObject.transform, "Background", skin != null && skin.DiceSliderEmpty != null ? skin.DiceSliderEmpty : skin != null ? skin.ProgressEmpty : null, 0, 0, 575, 34, Color.white, false);
            background.color = background.sprite != null ? Color.white : ChaosDiceUiPalette.BgWallSlot;
            var fill = AddPixelImage(sliderObject.transform, "DiceStakeSliderFill", skin != null && skin.DiceSliderFull != null ? skin.DiceSliderFull : skin != null ? skin.ProgressFull : null, 0, 0, 575, 34, Color.white, false);
            fill.color = fill.sprite != null ? Color.white : ChaosDiceUiPalette.HighlightSelect;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            var handle = AddPixelImage(sliderObject.transform, "Handle", skin != null ? skin.IconCurrencyChip : null, 0, 0, 72, 72, Color.white, true);
            handle.color = handle.sprite != null ? Color.white : ChaosDiceUiPalette.PanelCream;
            slider.targetGraphic = handle;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            background.raycastTarget = true;
            return slider;
        }

        private GameObject CreateRuleSizedPanel(Transform parent)
        {
            var panel = CreatePanel("RuleDraft", parent, new Color(0f, 0f, 0f, 0.72f));
            Stretch(panel.GetComponent<RectTransform>());
            AddPixelImage(panel.transform, "RuleTitleImage", skin != null ? skin.RuleTitleAugmentSelect : null, 0, 365, 560, 118, Color.white, true);
            ruleText = AddPixelText(panel.transform, "RuleSubtitle", "\uC774\uBC88 \uBE4C\uB4DC\uB97C \uC815\uD560 \uC99D\uAC15\uC744 \uD558\uB098 \uC120\uD0DD\uD558\uC138\uC694", 0, 282, 720, 58, 31, CreamText(), TextAlignmentOptions.Center);
            AddPixelImage(panel.transform, "RulePawLeft", skin != null ? skin.LeaderboardPawTitleIcon : null, -268.6f, 282, 42, 42, Color.white, true);
            AddPixelImage(panel.transform, "RulePawRight", skin != null ? skin.LeaderboardPawTitleIcon : null, 268.6f, 282, 42, 42, Color.white, true);

            AddRuleCard(panel.transform, 0, "\uD751\uBB18 \uC7A5\uD310 \uAC15\uD654", "Gold", "\uD751\uBB18\uC758 \uC7A5\uD310 \uD06C\uAE30\uAC00\n20% \uC99D\uAC00\uD558\uACE0,\n\uC9C0\uC18D \uC2DC\uAC04\uC774 1\uCD08 \uC99D\uAC00\uD569\uB2C8\uB2E4.", -350, -95);
            AddRuleCard(panel.transform, 1, "\uB9AC\uB864 \uBCF4\uC874", "Silver", "\uB9AC\uB864 \uC2DC \uBCF4\uC720 \uC8FC\uC0AC\uC704 \uC911\n1\uAC1C\uB97C \uC720\uC9C0\uD569\uB2C8\uB2E4.", 0, -95);
            AddRuleCard(panel.transform, 2, "\uC7AD\uD31F \uD655\uB960 UP", "Platinum", "\uC57C\uCD94 \uB3C4\uBC15\uC5D0\uC11C\n\uC7AD\uD31F\uC774 \uB098\uC62C \uD655\uB960\uC774\n15% \uC99D\uAC00\uD569\uB2C8\uB2E4.", 350, -95);
            return panel;
        }

        private GameObject CreateGameOverSizedPanel(Transform parent)
        {
            var panel = CreatePanel("GameOver", parent, new Color(0.07f, 0.06f, 0.10f, 0.96f));
            ApplySprite(panel.GetComponent<Image>(), skin != null ? skin.GameOverBackground : null, new Color(0.07f, 0.06f, 0.10f, 0.96f));
            Stretch(panel.GetComponent<RectTransform>());

            AddPixelImage(panel.transform, "TitlePawLeft", skin != null ? skin.GameOverTitlePawIcon : null, -310, 724, 76, 76, Color.white, true);
            AddPixelText(panel.transform, "GameOverTitle", "\uAC8C\uC784 \uC624\uBC84", 0, 724, 650, 150, 92, CreamText(), TextAlignmentOptions.Center);
            AddPixelImage(panel.transform, "TitlePawRight", skin != null ? skin.GameOverTitlePawIcon : null, 310, 724, 76, 76, Color.white, true);

            AddPixelPanel(panel.transform, "NewRecordRibbon", 0, 555, 500, 156, Color.white, skin != null ? skin.GameOverNewRecordRibbon : null);
            AddPixelImage(panel.transform, "NewRecordPaw", skin != null ? skin.IconCurrencyChip : null, -160, 562, 88, 88, Color.white, true);
            AddPixelText(panel.transform, "NewRecordText", "\uC2E0\uAE30\uB85D!", 68, 558, 300, 82, 44, InkText(), TextAlignmentOptions.Center);

            var waveCard = AddPixelPanel(panel.transform, "WavePanel", 0, 75, 850, 830, new Color(1f, 0.93f, 0.78f, 0.98f), skin != null ? skin.GameOverWavePanel : null);
            gameOverText = AddPixelText(waveCard.transform, "WaveResult", "WAVE", -116, 210, 360, 190, 86, InkText(), TextAlignmentOptions.Right);
            gameOverWaveCountText = AddPixelText(waveCard.transform, "WaveCount", "24", 148, 210, 240, 190, 118, InkText(), TextAlignmentOptions.Left);
            gameOverWaveCountText.fontStyle = FontStyles.Bold;
            AddPixelImage(waveCard.transform, "SurvivedFlourishLeft", skin != null ? skin.GameOverSurvivedFlourishLeft : null, -164, 65, 68, 38, new Color(0.68f, 0.51f, 0.30f, 0.90f), true);
            AddPixelText(waveCard.transform, "Survived", "\uBC84\uD2F4 \uC6E8\uC774\uBE0C", 0, 65, 360, 58, 35, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(waveCard.transform, "SurvivedFlourishRight", skin != null ? skin.GameOverSurvivedFlourishRight : null, 164, 65, 68, 38, new Color(0.68f, 0.51f, 0.30f, 0.90f), true);

            var bestWave = AddPixelPanel(waveCard.transform, "BestWavePanel", 0, -45, 520, 96, new Color(1f, 0.90f, 0.72f, 0.96f), skin != null ? skin.GameOverBestWavePanel : null);
            AddPixelImage(bestWave.transform, "CrownIcon", skin != null ? skin.GameOverCrownIcon : null, -150, 0, 52, 42, Color.white, true);
            AddPixelText(bestWave.transform, "BestWaveLabel", "\uCD5C\uACE0 \uC6E8\uC774\uBE0C", -15, 0, 280, 70, 32, InkText(), TextAlignmentOptions.Center);
            AddPixelText(bestWave.transform, "BestWaveCount", "22", 190, 0, 96, 70, 40, InkText(), TextAlignmentOptions.Center);

            AddPixelPanel(waveCard.transform, "SummaryLineLeft", -260, -175, 210, 5, new Color(0.70f, 0.53f, 0.31f, 0.72f), null);
            AddPixelImage(waveCard.transform, "SummaryPawLeft", skin != null ? skin.GameOverTitlePawIcon : null, -95, -175, 34, 34, new Color(0.73f, 0.58f, 0.38f, 0.90f), true);
            AddPixelText(waveCard.transform, "SummaryTitle", "\uB7F0 \uC694\uC57D", 0, -175, 230, 62, 39, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(waveCard.transform, "SummaryPawRight", skin != null ? skin.GameOverTitlePawIcon : null, 95, -175, 34, 34, new Color(0.73f, 0.58f, 0.38f, 0.90f), true);
            AddPixelPanel(waveCard.transform, "SummaryLineRight", 260, -175, 210, 5, new Color(0.70f, 0.53f, 0.31f, 0.72f), null);

            var summary = AddPixelPanel(waveCard.transform, "RunSummaryPanel", 0, -310, 760, 176, new Color(1f, 0.91f, 0.72f, 0.92f), skin != null ? skin.GameOverSummaryPanel : null);
            AddGameOverSummaryStat(summary.transform, "Kills", skin != null ? skin.GameOverDefeatIcon : null, "\uCC98\uCE58", "156", -250);
            AddGameOverSummaryStat(summary.transform, "Dice", skin != null ? skin.GameOverDiceIcon : null, "\uC57C\uCD94", "28\uD68C", 0);
            AddGameOverSummaryStat(summary.transform, "Time", skin != null ? skin.GameOverStopwatchIcon : null, string.Empty, "4:12", 250);

            AddGameOverButton(panel.transform, "LEADERBOARD", "\uB9AC\uB354\uBCF4\uB4DC", skin != null ? skin.GameOverSecondaryButton : null, skin != null ? skin.GameOverLeaderboardIcon : null, -235, -610, 420, 130, 34, InkText(), -135, UiCommand.ShowLeaderboard);
            AddGameOverButton(panel.transform, "SHARE", "\uACF5\uC720\uD558\uAE30", skin != null ? skin.GameOverSecondaryButton : null, skin != null ? skin.GameOverShareIcon : null, 235, -610, 420, 130, 34, InkText(), -135, UiCommand.CloseOverlay);
            AddGameOverButton(panel.transform, "HOME", "\uBA54\uC778\uC73C\uB85C", skin != null ? skin.GameOverMainButton : null, skin != null ? skin.GameOverHomeIcon : null, 0, -760, 880, 130, 38, InkText(), -150, UiCommand.ReturnToLobby);
            AddGameOverButton(panel.transform, "RETRY", "\uB2E4\uC2DC \uC2DC\uC791", skin != null ? skin.GameOverRestartButton : null, skin != null ? skin.GameOverRestartIcon : null, 0, -910, 880, 150, 54, InkText(), -185, UiCommand.Retry);
            return panel;
        }

        private void AddGameOverSummaryStat(Transform parent, string name, Sprite icon, string label, string value, float x)
        {
            var group = AddPixelPanel(parent, name, x, 0, 220, 130, new Color(0f, 0f, 0f, 0f), null);
            AddPixelImage(group.transform, "Icon", icon, -72, 0, 66, 66, new Color(0.43f, 0.30f, 0.18f, 1f), true);
            if (!string.IsNullOrEmpty(label))
            {
                AddPixelText(group.transform, "Label", label, 28, 28, 120, 48, 28, InkText(), TextAlignmentOptions.Left);
                AddPixelText(group.transform, "Value", value, 28, -28, 120, 58, 36, InkText(), TextAlignmentOptions.Left);
                return;
            }

            AddPixelText(group.transform, "Value", value, 42, 0, 140, 80, 40, InkText(), TextAlignmentOptions.Left);
        }

        private Button AddGameOverButton(Transform parent, string commandName, string display, Sprite buttonSprite, Sprite iconSprite, float x, float y, float width, float height, float fontSize, Color textColor, float iconX, UiCommand command)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, Color.white, buttonSprite);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, command);
            AddPixelImage(buttonObject.transform, "Icon", iconSprite, iconX, 0, 66, 66, textColor, true);
            var label = AddPixelText(buttonObject.transform, "Text", display, iconX < -160 ? 45 : 42, 0, width - 180, height - 24, fontSize, textColor, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(22f, fontSize * 0.62f);
            label.fontSizeMax = fontSize;
            return button;
        }

        private void AddRuleCard(Transform parent, int index, string title, string tier, string description, float x, float y)
        {
            var card = AddPixelPanel(parent, GetRuleCardName(index), x, y, 330, 592, Color.white, RuleCardSprite(tier));
            card.AddComponent<Button>();
            SetUiCommand(card, UiCommand.RuleChoice, index);
            AddPixelImage(card.transform, "TierBadge", RuleTierIconSprite(tier), 0, 282, 85.76f, 85.76f, Color.white, true);
            AddPixelText(card.transform, "Title", title, -4, 11, 286, 82, 37, RuleTitleColor(tier), TextAlignmentOptions.Center);
            // The legacy name is scene-baked; runtime refresh fills this with the augment family icon.
            AddPixelImage(card.transform, "TierIcon", null, 0, 152, 157.19f, 157.19f, Color.white, true);
            AddPixelText(card.transform, "Description", description, 0, -118, 278, 176, 25, RuleDescriptionColor(tier), TextAlignmentOptions.Center);
            AddRuleBranchContainer(card.transform, tier);
            MakeRuleRefreshButton(parent, GetRuleRefreshButtonName(index), tier, RuleRefreshX(tier, x), -455);
        }

        private void AddRuleBranchContainer(Transform card, string tier)
        {
            var branch = new GameObject("Branch", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            branch.transform.SetParent(card, false);
            var branchRect = branch.GetComponent<RectTransform>();
            branchRect.anchorMin = new Vector2(0.5f, 0.5f);
            branchRect.anchorMax = new Vector2(0.5f, 0.5f);
            branchRect.pivot = new Vector2(0.5f, 0.5f);
            branchRect.anchoredPosition = new Vector2(1.49f, -32.40f);
            branchRect.sizeDelta = new Vector2(296.99f, 35.21f);

            var layout = branch.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            AddRuleBranchPanel(branch.transform, "BranchPanel", tier, GetDefaultRuleBranchName(tier));
        }

        private void AddRuleBranchPanel(Transform branchRoot, string panelName, string tier, string branchName)
        {
            var branchPanel = AddPixelPanel(branchRoot, panelName, 0, 0, 100f, 35.21f, RuleBranchPanelColor(tier), null);
            var branchText = AddPixelText(branchPanel.transform, "BranchText", branchName, 0, 0, 100f, 35.21f, 18f, Color.white, TextAlignmentOptions.Center);
            branchText.raycastTarget = false;
        }

        private void MakeRuleRefreshButton(Transform parent, string commandName, string tier, float x, float y)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, 185.09f, 95.63f, Color.white, RuleRefreshSprite(tier));
            AddPixelImage(buttonObject.transform, "Icon", skin != null ? skin.RuleRefreshIcon : null, 0f, 0f, 56f, 56f, Color.white, true);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, UiCommand.RuleRefresh, commandName == "RuleRefresh_1" ? 1 : commandName == "RuleRefresh_2" ? 2 : 0);
            SetRuleRefreshButtonState(buttonObject, true);
        }

        private static float RuleRefreshX(string tier, float cardX)
        {
            return tier == "Gold" ? cardX + 16f : cardX;
        }

        private Sprite RuleCardSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleCardPlatinum : tier == "Silver" ? skin.RuleCardSilver : skin.RuleCardGold;
        }

        private Sprite RuleRefreshSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleRefreshPlatinum : tier == "Silver" ? skin.RuleRefreshSilver : skin.RuleRefreshGold;
        }

        private Sprite RuleBadgeSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleBadgePlatinum : tier == "Silver" ? skin.RuleBadgeSilver : skin.RuleBadgeGold;
        }

        private Sprite RuleTierIconSprite(string tier)
        {
            if (skin == null)
            {
                return null;
            }

            return tier == "Platinum" ? skin.RuleTierIconPlatinum : tier == "Silver" ? skin.RuleTierIconSilver : skin.RuleTierIconGold;
        }

        // Augment family icons shared by RuleData.IconId (claw/aim/pierce/dot/splash/mark/
        // growth/die/hand/coin/jackpot/risk/bastion).
        // Canonical design: design/gdd/규칙-데이터베이스.md §증강 아이콘 체계
        private readonly Dictionary<string, Sprite> augmentFamilySprites = new Dictionary<string, Sprite>();

        private Sprite AugmentFamilySprite(string iconId)
        {
            if (string.IsNullOrWhiteSpace(iconId))
            {
                return null;
            }

            if (augmentFamilySprites.TryGetValue(iconId, out var cached))
            {
                return cached;
            }

            var sprite = Resources.Load<Sprite>("UI/AugmentIcons/aug_fam_" + iconId);
            if (sprite == null)
            {
                Debug.LogError("[AugmentIcon] sprite not found for IconId=" + iconId
                    + " (expected Assets/Resources/UI/AugmentIcons/aug_fam_" + iconId + ".png)");
            }

            augmentFamilySprites[iconId] = sprite;
            return sprite;
        }

        // 어빌리티·갈래 아이콘 23종.
        // 정본: design/gdd/개체-강화-시스템.md §갈래 18종 · 커맨더-어빌리티-데이터.md §R8
        private readonly Dictionary<string, Sprite> abilityIconSprites = new Dictionary<string, Sprite>();

        private Sprite AbilityIconSprite(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            if (abilityIconSprites.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var sprite = Resources.Load<Sprite>("UI/AbilityIcons/" + key);
            if (sprite == null)
            {
                Debug.LogError("[AbilityIcon] sprite not found: " + key
                    + " (expected Assets/Resources/UI/AbilityIcons/" + key + ".png)");
            }

            abilityIconSprites[key] = sprite;
            return sprite;
        }

        // GetBranchOfferIds()의 실제 배치: 0=A, 1=C, 2=D, 3=B, 4=E, 5=F.
        private static readonly string[] BranchFactionSlugs = { "alley", "sniper", "witch" };
        private static readonly string[] BranchOffsetLetters = { "a", "c", "d", "b", "e", "f" };

        private static string TowerBranchIconKey(int branchId)
        {
            if (branchId < 0)
            {
                return null;
            }

            var faction = branchId / 6;
            var offset = branchId % 6;
            if (faction >= BranchFactionSlugs.Length)
            {
                return null;
            }

            return "twr_branch_" + BranchFactionSlugs[faction] + "_" + BranchOffsetLetters[offset];
        }

        private static Color RuleTint(string tier)
        {
            return tier == "Platinum" ? new Color(0.98f, 0.86f, 1f, 1f) : tier == "Silver" ? new Color(0.96f, 0.92f, 0.84f, 1f) : new Color(1f, 0.88f, 0.50f, 1f);
        }

        private static Color RuleRefreshTint(string tier)
        {
            return tier == "Platinum" ? new Color(0.50f, 0.22f, 0.78f, 1f) : tier == "Silver" ? new Color(0.38f, 0.39f, 0.40f, 1f) : new Color(0.76f, 0.49f, 0.08f, 1f);
        }

        private static Color RuleRefreshDisabledColor()
        {
            return new Color(0.562f, 0.562f, 0.562f, 1f);
        }

        private static Color RuleBranchPanelColor(string tier)
        {
            if (tier == "Platinum")
            {
                return new Color(0.43f, 0.24f, 0.68f, 0.92f);
            }

            if (tier == "Silver")
            {
                return new Color(0.33f, 0.33f, 0.34f, 0.92f);
            }

            return new Color(0.72f, 0.43f, 0.08f, 0.92f);
        }

        private static string GetDefaultRuleBranchName(string tierName)
        {
            return "갈래";
        }

        private static Color RulePillColor(string tier)
        {
            return tier == "Gold" ? new Color(1f, 1f, 1f, 0.94f) : Color.white;
        }

        private static Color RuleTitleColor(string tier)
        {
            return tier == "Platinum" ? new Color(0.16f, 0.12f, 0.48f, 1f) : InkText();
        }

        private static Color RuleDescriptionColor(string tier)
        {
            return tier == "Platinum" ? new Color(0.10f, 0.09f, 0.20f, 1f) : InkText();
        }

        private void AddSizedBottomNav(Transform parent, string selected, float bottom)
        {
            AddMainLobbyV4BottomNav(parent, selected, bottom);
        }

        private void AddNavTab(Transform parent, string commandName, string display, Sprite icon, float x, UiCommand command)
        {
            var tab = AddPixelPanel(parent, commandName, x, 0, 360, 170, new Color(0f, 0f, 0f, 0f), null);
            var button = tab.AddComponent<Button>();
            button.targetGraphic = tab.GetComponent<Image>();
            SetUiCommand(tab, command);
            var iconY = commandName == "LOBBY" ? 68f : 50f;
            var textY = commandName == "COMMANDERS" ? -28f : commandName == "LOBBY" ? -29f : -38f;
            AddPixelImage(tab.transform, commandName + "Icon", icon, 0, iconY, 120, 120, Color.white, true);
            var text = AddPixelText(tab.transform, "Text", display, 0, textY, 260, 56, 32, CreamText(), TextAlignmentOptions.Center);
            text.enableAutoSizing = false;
            text.fontSize = 32;
            text.fontSizeMin = 16.5f;
            text.fontSizeMax = 30;
        }

        private GameObject AddPixelPanel(Transform parent, string name, float x, float y, float width, float height, Color color, Sprite sprite, UiCommand command = UiCommand.None, int param = 0)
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

        private TextMeshProUGUI AddPixelText(Transform parent, string name, string text, float x, float y, float width, float height, float size, Color color, TextAlignmentOptions alignment)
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

        private Image AddPixelImage(Transform parent, string name, Sprite sprite, float x, float y, float width, float height, Color color, bool preserveAspect)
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

        private static void ConfigureDiceActionButtonPressFeedback(Button button)
        {
            if (button == null)
            {
                return;
            }

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
        }

        private Button MakePixelButton(Transform parent, string commandName, string display, float x, float y, float width, float height, Color color, float fontSize, Sprite sprite = null, UiCommand command = UiCommand.None, int param = 0)
        {
            var buttonObject = AddPixelPanel(parent, commandName, x, y, width, height, color, sprite);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            SetUiCommand(buttonObject, command, param);
            var label = AddPixelText(buttonObject.transform, "Text", display ?? GetButtonDisplayText(commandName), 0, 0, width - 24, height - 18, fontSize, color == CreamButton() ? InkText() : Color.white, TextAlignmentOptions.Center);
            label.raycastTarget = false;
            return button;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceAnchored(RectTransform rect, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
