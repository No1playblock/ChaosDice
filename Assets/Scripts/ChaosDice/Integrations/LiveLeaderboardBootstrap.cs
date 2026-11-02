using UnityEngine;

namespace ChaosDice
{
    public static class LiveLeaderboardBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            InitialNicknameBootstrap.EnsureInstalled();
            var view = Object.FindFirstObjectByType<LiveLeaderboardView>(FindObjectsInactive.Include);
            if (view == null) { Debug.LogError("[LiveLeaderboard] Authored view is missing."); return; }
            var auth = new GooglePlayGamesPlayFabAuthService();
            view.Bind(new PlayFabLiveLeaderboardReader());
            if (GooglePlayGamesPlayFabAuthService.IsSupportedPlatform(Application.platform))
                auth.SignInAutomatically(result =>
                    Debug.Log("[LiveLeaderboard] automatic authentication status=" + result.Status + " code=" + result.PlayFabErrorCode));
        }
    }
}
