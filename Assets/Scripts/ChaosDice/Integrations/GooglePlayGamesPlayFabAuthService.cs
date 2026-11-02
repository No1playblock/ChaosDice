using System;

using PlayFab;
using PlayFab.ClientModels;

using UnityEngine;

#if UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

namespace ChaosDice
{
    /// <summary>
    /// The result of the Google Play Games to PlayFab sign-in flow.
    /// </summary>
    public enum GooglePlayGamesPlayFabAuthStatus
    {
        Success,
        UnsupportedPlatform,
        SignInInProgress,
        MissingPlayFabTitleId,
        UserCanceled,
        GooglePlayGamesSignInFailed,
        ServerAuthCodeUnavailable,
        PlayFabLoginFailed,
        PlayFabLinkFailed,
        PlayFabAccountAlreadyLinked
    }

    /// <summary>
    /// Safe, UI-facing result data for the Google Play Games to PlayFab flow.
    /// Authentication codes and other credentials are intentionally not exposed.
    /// </summary>
    public sealed class GooglePlayGamesPlayFabAuthResult
    {
        public GooglePlayGamesPlayFabAuthStatus Status { get; }
        public PlayFabErrorCode PlayFabErrorCode { get; }
        public string PlayFabId { get; }
        public bool Succeeded => Status == GooglePlayGamesPlayFabAuthStatus.Success;
        public string UserMessage => GetUserMessage(Status);

        internal GooglePlayGamesPlayFabAuthResult(
            GooglePlayGamesPlayFabAuthStatus status,
            PlayFabErrorCode playFabErrorCode = PlayFabErrorCode.Success,
            string playFabId = null)
        {
            Status = status;
            PlayFabErrorCode = playFabErrorCode;
            PlayFabId = playFabId;
        }

        public static string GetUserMessage(GooglePlayGamesPlayFabAuthStatus status)
        {
            switch (status)
            {
                case GooglePlayGamesPlayFabAuthStatus.Success:
                    return "로그인되었습니다.";
                case GooglePlayGamesPlayFabAuthStatus.UnsupportedPlatform:
                    return "Google Play Games 로그인은 Android에서만 지원됩니다.";
                case GooglePlayGamesPlayFabAuthStatus.SignInInProgress:
                    return "Google Play Games 로그인이 이미 진행 중입니다.";
                case GooglePlayGamesPlayFabAuthStatus.MissingPlayFabTitleId:
                    return "PlayFab Title ID가 설정되지 않았습니다.";
                case GooglePlayGamesPlayFabAuthStatus.UserCanceled:
                    return "Google Play Games 로그인이 취소되었습니다.";
                case GooglePlayGamesPlayFabAuthStatus.GooglePlayGamesSignInFailed:
                    return "Google Play Games 로그인에 실패했습니다. 다시 시도해 주세요.";
                case GooglePlayGamesPlayFabAuthStatus.ServerAuthCodeUnavailable:
                    return "Google Play Games 인증 정보를 가져오지 못했습니다. 다시 시도해 주세요.";
                case GooglePlayGamesPlayFabAuthStatus.PlayFabLoginFailed:
                    return "PlayFab 로그인에 실패했습니다. 설정을 확인하고 다시 시도해 주세요.";
                case GooglePlayGamesPlayFabAuthStatus.PlayFabLinkFailed:
                    return "현재 PlayFab 계정에 Google Play Games를 연결하지 못했습니다.";
                case GooglePlayGamesPlayFabAuthStatus.PlayFabAccountAlreadyLinked:
                    return "이 Google Play Games 계정은 다른 PlayFab 계정에 연결되어 있습니다.";
                default:
                    return "로그인에 실패했습니다. 다시 시도해 주세요.";
            }
        }
    }

    /// <summary>
    /// Performs a Google Play Games v2 sign-in and exchanges the returned
    /// server authorization code with PlayFab. A currently logged-in PlayFab player
    /// is linked without force replacing another account; otherwise a PlayFab login
    /// is performed with account creation enabled.
    /// </summary>
    public sealed class GooglePlayGamesPlayFabAuthService
    {
        private Action<GooglePlayGamesPlayFabAuthResult> _completion;
        private bool _signInInProgress;
        private bool _linkExistingPlayFabAccount;

        public bool IsSignInInProgress => _signInInProgress;

        /// <summary>
        /// Returns true only for the Android player runtime supported by this flow.
        /// </summary>
        public static bool IsSupportedPlatform(RuntimePlatform platform)
        {
            return platform == RuntimePlatform.Android;
        }

        /// <summary>
        /// Starts an explicit, retryable sign-in flow. Calling this while another
        /// flow is active does not start a second provider request.
        /// </summary>
        public void SignIn(Action<GooglePlayGamesPlayFabAuthResult> completed)
        {
            StartSignIn(completed, true);
        }

        /// <summary>
        /// Checks the automatic Play Games session at startup without showing
        /// the explicit sign-in prompt. A failed attempt leaves manual retry available.
        /// </summary>
        public void SignInAutomatically(Action<GooglePlayGamesPlayFabAuthResult> completed)
        {
            StartSignIn(completed, false);
        }

        private void StartSignIn(Action<GooglePlayGamesPlayFabAuthResult> completed, bool manual)
        {
            if (completed == null)
            {
                throw new ArgumentNullException(nameof(completed));
            }

            if (_signInInProgress)
            {
                completed(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.SignInInProgress));
                return;
            }

            if (!IsSupportedPlatform(Application.platform))
            {
                completed(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.UnsupportedPlatform));
                return;
            }

            if (string.IsNullOrWhiteSpace(PlayFabSettings.TitleId))
            {
                completed(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.MissingPlayFabTitleId));
                return;
            }

            _signInInProgress = true;
            _completion = completed;
            _linkExistingPlayFabAccount = PlayFabClientAPI.IsClientLoggedIn();

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (manual)
                    PlayGamesPlatform.Instance.ManuallyAuthenticate(OnGooglePlayGamesAuthenticated);
                else
                    PlayGamesPlatform.Instance.Authenticate(OnGooglePlayGamesAuthenticated);
            }
            catch (Exception)
            {
                Complete(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.GooglePlayGamesSignInFailed));
            }
#else
            // The platform guard above makes this unreachable outside an Android
            // player, but keeping the fallback makes the unsupported behavior explicit.
            Complete(new GooglePlayGamesPlayFabAuthResult(
                GooglePlayGamesPlayFabAuthStatus.UnsupportedPlatform));
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnGooglePlayGamesAuthenticated(SignInStatus status)
        {
            if (status == SignInStatus.Canceled)
            {
                Complete(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.UserCanceled));
                return;
            }

            if (status != SignInStatus.Success)
            {
                Complete(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.GooglePlayGamesSignInFailed));
                return;
            }

            try
            {
                // PlayFab needs the one-time server authorization code. A refresh
                // token is not needed for this client login/link operation.
                PlayGamesPlatform.Instance.RequestServerSideAccess(
                    false,
                    OnServerAuthCodeReceived);
            }
            catch (Exception)
            {
                Complete(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.ServerAuthCodeUnavailable));
            }
        }

        private void OnServerAuthCodeReceived(string serverAuthCode)
        {
            if (string.IsNullOrWhiteSpace(serverAuthCode))
            {
                Complete(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.ServerAuthCodeUnavailable));
                return;
            }

            try
            {
                if (_linkExistingPlayFabAccount)
                {
                    PlayFabClientAPI.LinkGooglePlayGamesServicesAccount(
                        new LinkGooglePlayGamesServicesAccountRequest
                        {
                            ServerAuthCode = serverAuthCode,
                            // Never transfer ownership of a credential implicitly.
                            ForceLink = false
                        },
                        OnPlayFabLinkSucceeded,
                        error => OnPlayFabError(
                            error,
                            GooglePlayGamesPlayFabAuthStatus.PlayFabLinkFailed));
                }
                else
                {
                    PlayFabClientAPI.LoginWithGooglePlayGamesServices(
                        new LoginWithGooglePlayGamesServicesRequest
                        {
                            ServerAuthCode = serverAuthCode,
                            CreateAccount = true
                        },
                        OnPlayFabLoginSucceeded,
                        error => OnPlayFabError(
                            error,
                            GooglePlayGamesPlayFabAuthStatus.PlayFabLoginFailed));
                }
            }
            catch (Exception)
            {
                Complete(new GooglePlayGamesPlayFabAuthResult(
                    _linkExistingPlayFabAccount
                        ? GooglePlayGamesPlayFabAuthStatus.PlayFabLinkFailed
                        : GooglePlayGamesPlayFabAuthStatus.PlayFabLoginFailed));
            }
        }

        private void OnPlayFabLoginSucceeded(LoginResult result)
        {
            SaveManager.SaveGpgsSignedIn(true);
            Complete(new GooglePlayGamesPlayFabAuthResult(
                GooglePlayGamesPlayFabAuthStatus.Success,
                PlayFabErrorCode.Success,
                result == null ? null : result.PlayFabId));
        }

        private void OnPlayFabLinkSucceeded(LinkGooglePlayGamesServicesAccountResult result)
        {
            SaveManager.SaveGpgsSignedIn(true);
            Complete(new GooglePlayGamesPlayFabAuthResult(
                GooglePlayGamesPlayFabAuthStatus.Success));
        }

        private void OnPlayFabError(
            PlayFabError error,
            GooglePlayGamesPlayFabAuthStatus fallbackStatus)
        {
            if (error != null)
            {
                // Log PlayFab's response fields for diagnosis. Do not log the
                // one-time server auth code or the request payload.
                Debug.LogWarning("[LiveLeaderboard] PlayFab authentication error: " +
                    error.GenerateErrorReport());
            }

            if (error != null &&
                (error.Error == PlayFabErrorCode.AccountAlreadyLinked ||
                 error.Error == PlayFabErrorCode.LinkedAccountAlreadyClaimed))
            {
                Complete(new GooglePlayGamesPlayFabAuthResult(
                    GooglePlayGamesPlayFabAuthStatus.PlayFabAccountAlreadyLinked,
                    error.Error));
                return;
            }

            Complete(new GooglePlayGamesPlayFabAuthResult(
                fallbackStatus,
                error == null ? PlayFabErrorCode.Unknown : error.Error));
        }
#endif

        private void Complete(GooglePlayGamesPlayFabAuthResult result)
        {
            if (!_signInInProgress)
            {
                return;
            }

            Action<GooglePlayGamesPlayFabAuthResult> callback = _completion;
            _completion = null;
            _signInInProgress = false;
            _linkExistingPlayFabAccount = false;

            if (result.Succeeded) AccountSessionEvents.NotifyAuthenticated();
            callback?.Invoke(result);
        }
    }
}
