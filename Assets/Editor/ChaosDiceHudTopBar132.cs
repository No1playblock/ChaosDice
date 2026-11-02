using System.Linq;
using ChaosDice.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.EditorTools
{
    internal static class ChaosDiceHudTopBar132
    {
        [MenuItem("Tools/ChaosDice/Apply HUD Top Bar 132 and Gap 24")]
        internal static void Apply()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Edit Mode에서 실행하세요."); return; }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var bar = Resources.FindObjectsOfTypeAll<RectTransform>().Single(t => t.gameObject.scene == scene
                && AnimationUtility.CalculateTransformPath(t, null) == "ChaosDiceUI/ChaosDiceCanvas/Root/MainHUD/TopResourceBar");
            Undo.RegisterFullObjectHierarchyUndo(bar.gameObject, "HUD top bar 132 / visible gap 24");
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(.5f, 1);
            bar.anchoredPosition = Vector2.zero; bar.sizeDelta = new Vector2(0, 132);
            var gold = Rect(bar, "GoldPanel", new Vector2(0, .5f), new Vector2(0, .5f), 28, 0, 224, 100);
            Rect(gold, "GoldIcon", new Vector2(0, .5f), new Vector2(0, .5f), 0, 0, 48, 48);
            var goldCard = Rect(gold, "GoldCard", new Vector2(0, .5f), new Vector2(0, .5f), 72, 0, 148, 88);
            var bell = Rect(bar, "BellPanel", new Vector2(0, .5f), new Vector2(0, .5f), 272, 0, 216, 100);
            // The bell is 445x512 with preserveAspect: use its rendered width, not a square holder edge.
            var bellWidth = 56f * 445f / 512f;
            Rect(bell, "BellIcon", new Vector2(0, .5f), new Vector2(0, .5f), 0, 0, bellWidth, 56);
            var bellCard = Rect(bell, "BellCard", new Vector2(0, .5f), new Vector2(0, .5f), bellWidth + 24, 0, 144, 88);
            Number(goldCard); Number(bellCard);
            var wave = Rect(bar, "WavePanel", new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 140, 100);
            var waveCard = Rect(wave, "WaveCard", new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 100, 100);
            var waveText = waveCard.GetComponentInChildren<TMP_Text>(true);
            waveText.enableWordWrapping = false; waveText.alignment = TextAlignmentOptions.Center;
            waveText.fontSize = waveText.fontSizeMax = 52; waveText.fontSizeMin = 24; waveText.enableAutoSizing = true;
            waveText.characterWidthAdjustment = 0;
            Rect(bar, "HUD_SPEED", new Vector2(1, .5f), new Vector2(.5f, .5f), -220, 0, 96, 88);
            Rect(bar, "PAUSE", new Vector2(1, .5f), new Vector2(.5f, .5f), -84, 0, 96, 88);
            var speed = bar.Find("HUD_SPEED/Text") as RectTransform;
            speed.sizeDelta = new Vector2(96, 88);
            if (bar.GetComponent<HudTopSafeArea>() == null) Undo.AddComponent<HudTopSafeArea>(bar.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("HUD top bar authored: 132 height, 24 ink gaps. Review and save explicitly.");
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height)
        {
            var t = (RectTransform)parent.Find(name);
            t.anchorMin = t.anchorMax = anchor; t.pivot = pivot;
            t.anchoredPosition = new Vector2(x, y); t.sizeDelta = new Vector2(width, height);
            return t;
        }
        private static void Number(RectTransform holder)
        {
            var text = holder.GetComponentInChildren<TMP_Text>(true);
            text.rectTransform.pivot = new Vector2(0, .5f);
            text.rectTransform.anchoredPosition = Vector2.zero;
            text.margin = Vector4.zero; text.alignment = TextAlignmentOptions.Left;
            text.fontSize = text.fontSizeMin = text.fontSizeMax = 38;
            text.enableAutoSizing = false; text.enableWordWrapping = false;
            text.characterWidthAdjustment = 0; text.overflowMode = TextOverflowModes.Overflow;
            if (text.GetComponent<HudValueInkAlignment>() == null) Undo.AddComponent<HudValueInkAlignment>(text.gameObject);
        }
    }
}
