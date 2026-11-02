using UnityEngine;

namespace ChaosDice.UI
{
    public static class ChaosDiceUiPalette
    {
        // color-palette.md §1-0 Core
        public static readonly Color Ink = Hex("#181818");
        public static readonly Color CreamBase = Hex("#F0E4D8");
        public static readonly Color CreamLight = Hex("#FCF0E4");

        // color-palette.md §1-2 Panel
        public static readonly Color PanelCream = Hex("#FCF0E4");
        public static readonly Color PanelSunken = Hex("#F0E4D8");

        // color-palette.md §1-3 Button
        public static readonly Color BtnPrimaryCta = Hex("#F09C00");
        public static readonly Color BtnBuild = Hex("#486C9C");
        public static readonly Color BtnGamble = Hex("#5A2880");
        public static readonly Color BtnPositive = Hex("#5BA85A");
        public static readonly Color BtnSecondary = Hex("#909090");
        public static readonly Color BtnDisabled = Hex("#C2B8A8");

        // color-palette.md §1-9 Text
        public static readonly Color TextBody = Hex("#181818");
        public static readonly Color TextSecondary = Hex("#554A39");
        public static readonly Color UpgradeGainText = Hex("#246B3A");
        public static readonly Color UpgradeLossText = Hex("#A83226");
        public static readonly Color TextOnDark = Hex("#FCF0E4");
        public static readonly Color TextDisabled = Hex("#8E8579");

        // color-palette.md §1-1, §1-7, §1-8 and component support
        public static readonly Color BgWallSlot = Hex("#CFC6B8");
        public static readonly Color Red = Hex("#D82000");
        public static readonly Color RankNone = Hex("#909090");
        public static readonly Color RankLow = Hex("#C2B8A8");
        public static readonly Color RankMid = Hex("#F09C00");
        public static readonly Color RankYahtzee = Hex("#FCC00C");
        public static readonly Color DiceFace = Hex("#F0E4D8");
        public static readonly Color UltGaugeFill = Hex("#5BA85A");
        public static readonly Color UltReady = Hex("#FCC00C");
        public static readonly Color RaritySilver = Hex("#B6B5AE");

        // color-palette.md §1-10 UI Component
        public static readonly Color NotifyBadge = Hex("#EF7A26");
        public static readonly Color PanelBrownDeep = Hex("#503B26");
        public static readonly Color PanelYellowSoft = Hex("#FCDA75");
        public static readonly Color HighlightSelect = Hex("#FCC00C");
        public static readonly Color BgYard = Hex("#D8CFC2");
        public static readonly Color Brown = Hex("#9C6024");
        public static readonly Color FrameWood = Hex("#B58A60");
        public static readonly Color MedalGold = Hex("#FAC93D");
        public static readonly Color MedalSilver = Hex("#C5C7C6");
        public static readonly Color MedalBronze = Hex("#DE9152");
        public static readonly Color RelFriend = Hex("#DCDDBF");
        public static readonly Color RelPending = Hex("#D9DFE2");
        public static readonly Color Scrim = new Color(0.094f, 0.094f, 0.094f, 0.55f);

        private static Color Hex(string value)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(value, out color) ? color : Color.magenta;
        }
    }
}
