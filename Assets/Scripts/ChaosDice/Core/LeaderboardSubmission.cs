using System;
using UnityEngine;

namespace ChaosDice
{
    /// <summary>One run's three columns; never merged with another run.</summary>
    public readonly struct LeaderboardRunScore
    {
        public readonly System.Numerics.BigInteger Waves, Kills;
        public readonly System.Numerics.BigInteger Damage;
        public LeaderboardRunScore(System.Numerics.BigInteger waves, System.Numerics.BigInteger kills, System.Numerics.BigInteger damage)
        { Waves = waves; Kills = kills; Damage = damage; }
    }

    public enum ScoreSubmissionStatus
    {
        Accepted, Rejected, NotConfigured, Unauthenticated, ClientError, ServerError,
        ValidationUnavailable, Timeout, Offline, ProtocolError, NoRun, Superseded, UnsupportedNumericFormat
    }

    /// <summary>No credentials or raw response bodies are exposed to UI/logging.</summary>
    public readonly struct ScoreSubmissionResult
    {
        public readonly ScoreSubmissionStatus Status;
        public readonly long HttpStatus;
        public bool Succeeded => Status == ScoreSubmissionStatus.Accepted;
        public ScoreSubmissionResult(ScoreSubmissionStatus status, long httpStatus = 0)
        { Status = status; HttpStatus = httpStatus; }
    }

    /// <summary>Score-write slice of ADR-0024. Rank reads remain a separate concern.</summary>
    public interface ILeaderboardBackend
    {
        void BeginRun(Action<ScoreSubmissionResult> completed);
        void SubmitScore(LeaderboardRunScore score, Action<ScoreSubmissionResult> completed);
        void CancelRun();
    }

    /// <summary>Opaque session identity changes on logout/login; token is memory only.</summary>
    public interface IScoreEntityTokenProvider
    {
        object SessionIdentity { get; }
        void GetToken(Action<string, ScoreSubmissionStatus> completed);
    }

    public readonly struct ScoreHttpReply
    {
        public readonly long Status;
        public readonly string Body;
        public readonly ScoreSubmissionStatus? Failure;
        public ScoreHttpReply(long status, string body, ScoreSubmissionStatus? failure = null)
        { Status = status; Body = body; Failure = failure; }
    }

    public interface IScoreHttpTransport
    {
        void Post(string url, string entityToken, string json, Action<ScoreHttpReply> completed);
    }

    /// <summary>Session-bound run anchor and fail-closed Worker response handling.</summary>
    public sealed class LeaderboardSubmission : ILeaderboardBackend
    {
        [Serializable] private sealed class BeginReply { public string runId; }
        [Serializable] private sealed class SubmitReply { public bool accepted; public string error; }
        [Serializable] private sealed class Payload
        { public string runId; public long waves, kills, damage; }
        private readonly IScoreEntityTokenProvider tokens;
        private readonly IScoreHttpTransport http;
        private readonly string endpoint;
        private int generation;
        private string runId;
        private object runSession;
        private bool beginning, submitting;
        private LeaderboardRunScore? pendingScore;
        private Action<ScoreSubmissionResult> pendingCallback;
        /// <summary>Failed results remain available until another run starts or is cancelled.</summary>
        public LeaderboardRunScore? LastScore { get; private set; }
        public ScoreSubmissionResult LastResult { get; private set; }

        public LeaderboardSubmission(string endpoint, IScoreEntityTokenProvider tokens, IScoreHttpTransport http)
        {
            this.endpoint = IsValidEndpoint(endpoint) ? endpoint.TrimEnd('/') : null;
            this.tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
            this.http = http ?? throw new ArgumentNullException(nameof(http));
        }

        /// <summary>HTTPS in players; plaintext is allowed only for loopback in development.</summary>
        public static bool IsValidEndpoint(string value)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || !string.IsNullOrEmpty(uri.UserInfo)
                || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)) return false;
            return uri.Scheme == "https" || (Debug.isDebugBuild && uri.Scheme == "http" && uri.IsLoopback);
        }

        public void CancelRun()
        {
            generation++; runId = null; runSession = null; beginning = submitting = false;
            var callback = pendingCallback; pendingCallback = null; pendingScore = null;
            callback?.Invoke(new ScoreSubmissionResult(ScoreSubmissionStatus.Superseded));
        }

        public void BeginRun(Action<ScoreSubmissionResult> completed)
        {
            CancelRun(); LastScore = null;
            var version = generation;
            runSession = tokens.SessionIdentity;
            beginning = true;
            Send("/api/beginRun", "{}", version, reply =>
            {
                beginning = false;
                var result = Classify(reply);
                if (result.Succeeded)
                {
                    try { runId = JsonUtility.FromJson<BeginReply>(reply.Body)?.runId; }
                    catch { runId = null; }
                    if (runId == null || !System.Text.RegularExpressions.Regex.IsMatch(runId, "\\A[0-9a-f]{32}\\z"))
                    { runId = null; result = new ScoreSubmissionResult(ScoreSubmissionStatus.ProtocolError, reply.Status); }
                }
                LastResult = result;
                completed?.Invoke(result);
                if (version != generation) return;
                if (pendingScore.HasValue)
                {
                    var score = pendingScore.Value; var callback = pendingCallback;
                    pendingScore = null; pendingCallback = null;
                    if (result.Succeeded) SubmitScore(score, callback);
                    else { LastScore = score; callback?.Invoke(result); }
                }
            });
        }

        public void SubmitScore(LeaderboardRunScore score, Action<ScoreSubmissionResult> completed)
        {
            LastScore = score;
            // The existing Worker accepts only exact JS integers, not arbitrary decimal strings.
            // ScoreSystem applies DAMAGE_MAX to accumulation, not here at the transport boundary.
            // Preserve that original score and anchor; never shrink it to the wire limit.
            var limit = new System.Numerics.BigInteger(9007199254740991L);
            if (score.Damage.Sign < 0 || score.Damage > limit || score.Waves.Sign < 0 || score.Waves > limit || score.Kills.Sign < 0 || score.Kills > limit)
            {
                LastResult = new ScoreSubmissionResult(ScoreSubmissionStatus.UnsupportedNumericFormat);
                completed?.Invoke(LastResult); return;
            }
            if (beginning && !pendingScore.HasValue)
            { pendingScore = score; pendingCallback = completed; return; }
            if (submitting || beginning || runId == null || !ReferenceEquals(runSession, tokens.SessionIdentity))
            { LastResult = new ScoreSubmissionResult(ScoreSubmissionStatus.NoRun); completed?.Invoke(LastResult); return; }
            var version = generation;
            submitting = true;
            var payload = JsonUtility.ToJson(new Payload { runId = runId, waves = (long)score.Waves, kills = (long)score.Kills, damage = (long)score.Damage });
            Send("/api/submitScore", payload, version, reply =>
            {
                submitting = false;
                var result = Classify(reply);
                if (result.Succeeded)
                {
                    try
                    {
                        var data = JsonUtility.FromJson<SubmitReply>(reply.Body);
                        var hasAcceptance = System.Text.RegularExpressions.Regex.IsMatch(reply.Body ?? "",
                            "\"accepted\"\\s*:\\s*(true|false)(?=\\s*[,}])");
                        result = new ScoreSubmissionResult(!hasAcceptance || data == null
                            ? ScoreSubmissionStatus.ProtocolError : data.accepted
                            ? ScoreSubmissionStatus.Accepted : ScoreSubmissionStatus.Rejected, reply.Status);
                    }
                    catch { result = new ScoreSubmissionResult(ScoreSubmissionStatus.ProtocolError, reply.Status); }
                }
                // Only acceptance proves consumption. 503 and transport failures retain the anchor.
                if (result.Succeeded) runId = null;
                LastResult = result; completed?.Invoke(result);
            });
        }

        private void Send(string route, string body, int version, Action<ScoreHttpReply> completed)
        {
            if (endpoint == null) { completed(new ScoreHttpReply(0, null, ScoreSubmissionStatus.NotConfigured)); return; }
            if (runSession == null) { completed(new ScoreHttpReply(0, null, ScoreSubmissionStatus.Unauthenticated)); return; }
            var session = runSession;
            tokens.GetToken((token, status) =>
            {
                if (version != generation) return;
                if (!ReferenceEquals(session, tokens.SessionIdentity))
                { completed(new ScoreHttpReply(0, null, ScoreSubmissionStatus.Unauthenticated)); return; }
                if (status != ScoreSubmissionStatus.Accepted || string.IsNullOrEmpty(token))
                { completed(new ScoreHttpReply(0, null, status == ScoreSubmissionStatus.Accepted ? ScoreSubmissionStatus.Unauthenticated : status)); return; }
                http.Post(endpoint + route, token, body, reply =>
                {
                    if (version != generation) return;
                    completed(ReferenceEquals(session, tokens.SessionIdentity) ? reply
                        : new ScoreHttpReply(0, null, ScoreSubmissionStatus.Unauthenticated));
                });
            });
        }

        /// <summary>Transport and HTTP failures are distinct from a valid rejection.</summary>
        public static ScoreSubmissionResult Classify(ScoreHttpReply reply)
        {
            if (reply.Failure.HasValue) return new ScoreSubmissionResult(reply.Failure.Value, reply.Status);
            if (reply.Status == 401) return new ScoreSubmissionResult(ScoreSubmissionStatus.Unauthenticated, reply.Status);
            if (reply.Status >= 400 && reply.Status < 500) return new ScoreSubmissionResult(ScoreSubmissionStatus.ClientError, reply.Status);
            if (reply.Status == 503)
            {
                try { if (JsonUtility.FromJson<SubmitReply>(reply.Body)?.error == "validation_unavailable")
                    return new ScoreSubmissionResult(ScoreSubmissionStatus.ValidationUnavailable, reply.Status); }
                catch { /* Generic server error below. */ }
            }
            if (reply.Status >= 500) return new ScoreSubmissionResult(ScoreSubmissionStatus.ServerError, reply.Status);
            return new ScoreSubmissionResult(reply.Status == 200 ? ScoreSubmissionStatus.Accepted : ScoreSubmissionStatus.ProtocolError, reply.Status);
        }
    }
}
