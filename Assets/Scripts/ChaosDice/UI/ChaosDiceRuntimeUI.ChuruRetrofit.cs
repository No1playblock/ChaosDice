using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChaosDice.UI;
using static ChaosDice.ChaosDiceUiKit;


namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private GameObject FindLobbyTopBar(Transform screenRoot)
        {
            return FindChild(screenRoot, "TopResourceBar") ?? FindChild(screenRoot, "TopNavBar");
        }

        private bool EnsureLobbyChuruChip(Transform screenRoot)
        {
            // Lobby resource slots are authored in the scene. Never create or restyle them here.
            _ = screenRoot;
            return false;
        }

        private void ConfigureLobbyChuruChip(GameObject slot)
        {
            if (slot == null)
            {
                return;
            }

            Place(slot.GetComponent<RectTransform>(), -120f, 0f, 240f, 92f);
            var background = slot.GetComponent<Image>();
            if (background != null)
            {
                background.sprite = null;
                background.color = Color.clear;
                background.raycastTarget = false;
            }

            var iconObject = FindChild(slot.transform, "ChuruIcon");
            if (iconObject != null)
            {
                Place(iconObject.GetComponent<RectTransform>(), -78f, 14f, 48f, 48f);
                var icon = iconObject.GetComponent<Image>();
                if (icon != null)
                {
                    icon.sprite = skin != null ? skin.IconChuru : null;
                    icon.color = Color.white;
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    iconObject.SetActive(icon.sprite != null);
                }
            }

            ConfigureLobbyChuruText(
                FindChild(slot.transform, "LobbyChuruAmount"),
                26f,
                14f,
                150f,
                44f,
                30f,
                ChaosDiceUiPalette.TextBody);
            ConfigureLobbyChuruText(
                FindChild(slot.transform, "LobbyChuruTimer"),
                0f,
                -28f,
                200f,
                30f,
                22f,
                ChaosDiceUiPalette.TextSecondary);
        }

        private static void ConfigureLobbyChuruText(
            GameObject holder,
            float x,
            float y,
            float width,
            float height,
            float fontSize,
            Color color)
        {
            if (holder == null)
            {
                return;
            }

            Place(holder.GetComponent<RectTransform>(), x, y, width, height);
            var label = FindFirstLabel(holder);
            if (label != null)
            {
                label.fontSize = fontSize;
                label.fontSizeMax = fontSize;
                label.color = color;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
            }

            var holderGraphic = holder.GetComponent<Graphic>();
            if (holderGraphic != null)
            {
                holderGraphic.raycastTarget = false;
            }
        }

        private bool EnsureLobbyProfileChipSize(Transform screenRoot)
        {
            // Lobby profile geometry is authored in the scene. Never resize or reparent it here.
            _ = screenRoot;
            return false;
        }

        private static bool SetProfileElementGeometry(
            Transform profile,
            string objectName,
            float x,
            float y,
            float width,
            float height)
        {
            var target = FindChild(profile, objectName);
            var rect = target != null ? target.GetComponent<RectTransform>() : null;
            if (rect == null)
            {
                return false;
            }

            var position = new Vector2(x, y);
            var size = new Vector2(width, height);
            if (rect.anchoredPosition == position && rect.sizeDelta == size)
            {
                return false;
            }

            Place(rect, x, y, width, height);
            return true;
        }
    }
}
