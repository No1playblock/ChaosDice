using ChaosDice.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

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


        private void AddSizedBottomNav(Transform parent, string selected, float bottom)
        {
            AddMainLobbyV4BottomNav(parent, selected, bottom);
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

    }
}
