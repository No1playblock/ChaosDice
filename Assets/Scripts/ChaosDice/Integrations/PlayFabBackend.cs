using System;
using System.Collections;
using System.Text;
using PlayFab;
using PlayFab.AuthenticationModels;
using UnityEngine;
using UnityEngine.Networking;

namespace ChaosDice
{
    /// <summary>Score submission adapter only. Does not modify login, profiles or rank reads.</summary>
    public sealed class PlayFabBackend : ILeaderboardBackend, IScoreEntityTokenProvider, IScoreHttpTransport
    {
        private readonly MonoBehaviour host;
        private readonly LeaderboardSubmission submission;
        private string observedTicket;
        private object identity;
        public LeaderboardRunScore? LastScore => submission.LastScore;
        public ScoreSubmissionResult LastResult => submission.LastResult;

        public PlayFabBackend(MonoBehaviour host, string endpoint)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            submission = new LeaderboardSubmission(endpoint, this, this);
        }

        public object SessionIdentity
        {
            get
            {
                var ticket = PlayFabSettings.staticPlayer.ClientSessionTicket;
                if (!string.Equals(ticket, observedTicket, StringComparison.Ordinal))
                { observedTicket = ticket; identity = string.IsNullOrEmpty(ticket) ? null : new object(); }
                return identity;
            }
        }

        public void BeginRun(Action<ScoreSubmissionResult> completed) => submission.BeginRun(completed);
        public void SubmitScore(LeaderboardRunScore score, Action<ScoreSubmissionResult> completed) => submission.SubmitScore(score, completed);
        public void CancelRun() => submission.CancelRun();

        public void GetToken(Action<string, ScoreSubmissionStatus> completed)
        {
            if (!PlayFabClientAPI.IsClientLoggedIn()) { completed(null, ScoreSubmissionStatus.Unauthenticated); return; }
            if (Application.internetReachability == NetworkReachability.NotReachable)
            { completed(null, ScoreSubmissionStatus.Offline); return; }
            var session = SessionIdentity;
            bool done = false;
            Action<string, ScoreSubmissionStatus> finish = (token, status) =>
            {
                if (done) return;
                done = true;
                completed(ReferenceEquals(session, SessionIdentity) ? token : null,
                    ReferenceEquals(session, SessionIdentity) ? status : ScoreSubmissionStatus.Unauthenticated);
            };
            // SDK 2.242.260805 selects LoginSession for this context. Do not copy an
            // expired EntityToken into it: that would override LoginSession auth.
            var context = new PlayFabAuthenticationContext { ClientSessionTicket = observedTicket };
            host.StartCoroutine(TokenDeadline(() => done, () => finish(null, ScoreSubmissionStatus.Timeout)));
            try
            {
                PlayFabAuthenticationAPI.GetEntityToken(new GetEntityTokenRequest { AuthenticationContext = context }, result =>
                {
                    if (result?.Entity?.Type != "title_player_account" || string.IsNullOrEmpty(result.EntityToken)
                        || (result.TokenExpiration.HasValue && result.TokenExpiration.Value.ToUniversalTime() <= DateTime.UtcNow))
                    { finish(null, ScoreSubmissionStatus.Unauthenticated); return; }
                    finish(result.EntityToken, ScoreSubmissionStatus.Accepted);
                }, error => finish(null, error.HttpCode == 401 || error.HttpCode == 403
                    ? ScoreSubmissionStatus.Unauthenticated : error.HttpCode >= 500
                    ? ScoreSubmissionStatus.ServerError : error.HttpCode >= 400
                    ? ScoreSubmissionStatus.ClientError : ScoreSubmissionStatus.Offline));
            }
            catch { finish(null, ScoreSubmissionStatus.Unauthenticated); }
        }

        private static IEnumerator TokenDeadline(Func<bool> done, Action timeout)
        {
            var deadline = Time.realtimeSinceStartup + 15f;
            while (!done() && Time.realtimeSinceStartup < deadline) yield return null;
            if (!done()) timeout();
        }

        public void Post(string url, string entityToken, string json, Action<ScoreHttpReply> completed)
            => host.StartCoroutine(PostRequest(url, entityToken, json, completed));

        private static IEnumerator PostRequest(string url, string entityToken, string json, Action<ScoreHttpReply> completed)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
            { completed(new ScoreHttpReply(0, null, ScoreSubmissionStatus.Offline)); yield break; }
            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("X-EntityToken", entityToken);
                // Never forward credentials to a redirect destination.
                request.redirectLimit = 0;
                request.timeout = 15;
                var deadline = Time.realtimeSinceStartup + 15f;
                var operation = request.SendWebRequest();
                while (!operation.isDone && Time.realtimeSinceStartup < deadline) yield return null;
                if (!operation.isDone)
                { request.Abort(); completed(new ScoreHttpReply(0, null, ScoreSubmissionStatus.Timeout)); yield break; }
                if (request.result == UnityWebRequest.Result.ConnectionError)
                {
                    var timedOut = request.error != null && request.error.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0;
                    completed(new ScoreHttpReply(0, null, timedOut ? ScoreSubmissionStatus.Timeout : ScoreSubmissionStatus.Offline));
                    yield break;
                }
                completed(new ScoreHttpReply(request.responseCode, request.downloadHandler.text));
            }
        }
    }
}
