using PlayFab;
using UnityEngine;

namespace ChaosDice
{
    // Composition stays outside ChaosDice.UI: the UI assembly has no PlayFab reference.
    public sealed class InitialNicknameBootstrap : MonoBehaviour
    {
        private InitialNicknameFlow flow;
        private NicknameSetupView view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() => EnsureInstalled();

        internal static void EnsureInstalled()
        {
            var view = Object.FindFirstObjectByType<NicknameSetupView>(FindObjectsInactive.Include);
            if (view == null) { Debug.LogError("[NicknameSetup] Missing authored NicknameSetupView; account entry unavailable."); return; }
            if (view.GetComponent<InitialNicknameBootstrap>() == null)
                view.gameObject.AddComponent<InitialNicknameBootstrap>();
        }

        private void Awake()
        {
            view = GetComponent<NicknameSetupView>();
            flow = new InitialNicknameFlow(new PlayFabInitialNicknameBackend(), SaveManager.SaveNicknameCache);
            flow.Changed += HandleNicknameChanged;
            view.Bind(flow);
            // A persisted login preference is not evidence of an authenticated session.
            flow.Begin(PlayFabClientAPI.IsClientLoggedIn());
        }
        private void OnEnable() => AccountSessionEvents.Authenticated += HandleAuthenticated;
        private void OnDisable() => AccountSessionEvents.Authenticated -= HandleAuthenticated;
        private void HandleAuthenticated() => flow.Begin(true);
        private void HandleNicknameChanged()
        {
            if (flow.State == NicknameSetupState.Complete)
                AccountSessionEvents.NotifyNicknameReady(SaveManager.LoadNicknameCache());
        }
    }
}
