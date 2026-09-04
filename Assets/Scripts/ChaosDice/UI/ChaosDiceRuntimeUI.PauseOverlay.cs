using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private GameObject pauseOverlayPanel;


        private void OpenPauseOverlay()
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestPause();
            }

            SetVisible(pauseOverlayPanel, true);
        }

        private void ResumeFromPauseOverlay()
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestResume();
            }

            SetVisible(pauseOverlayPanel, false);
        }


    }
}
