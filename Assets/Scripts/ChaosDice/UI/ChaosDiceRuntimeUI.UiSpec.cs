using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        /// <summary>
        /// Applies the authored UI specification on explicit editor request.
        /// Runtime cache paths must never call this entry point.
        /// </summary>
        internal void ApplyUiSpecFromEditor()
        {
            canvas = canvas != null ? canvas : GetComponentInChildren<UnityEngine.Canvas>(true);
            if (canvas == null)
            {
                return;
            }

            ResolveDependencies();
            runPanel = FindChild(canvas.transform, "MainHUD") ?? FindChild(canvas.transform, "InGameHUD");
            diceOverlayPanel = FindChild(canvas.transform, "DiceOverlay");
            inGameProfileOverlayPanel = FindChild(canvas.transform, "InGameProfileOverlay");
            settingsOverlayPanel = FindChild(canvas.transform, "SettingsOverlay");
            leaderboardPanel = FindChild(canvas.transform, "Leaderboard");
            profileOverlayPanel = FindChild(canvas.transform, "ProfileOverlay");

            InitializeCombatHud();
            combatHud.RetrofitIngameVisuals();
            RetrofitSocialVisuals();
            ApplyRunInfoLayoutV2();
            ApplyInGameProfileTypography();
            EnsureMainLobbyVisualV2();
            EnsureCommanderRosterVisualV2();
            EnsureCommanderDetailVisualV2();
            RetrofitTowerUpgradeOverlayForEditor();
            churuScreen?.InvalidateChuruUiReferenceCache();
        }
    }
}
