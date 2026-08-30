using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed partial class ProfileScreen
    {












        private static void ConfigureProfileText(TextMeshProUGUI text, float size)
        {
            if (text == null)
            {
                return;
            }

            text.enableAutoSizing = false;
            text.fontSize = size;
            text.fontSizeMin = size;
            text.fontSizeMax = size;
            text.fontStyle = FontStyles.Bold;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
        }
    }
}
