using System;
using ChaosDice;
using NUnit.Framework;

public sealed class LeaderboardSubmissionTests
{
    private sealed class Tokens : IScoreEntityTokenProvider
    {
        public object SessionIdentity { get; set; } = new object();
        public void GetToken(Action<string, ScoreSubmissionStatus> completed)
            => completed("entity-test-only", ScoreSubmissionStatus.Accepted);
    }
    private sealed class Http : IScoreHttpTransport
    {
        public string Url, Body, Token;
        public int Calls;
        public Action<ScoreHttpReply> Reply;
        public void Post(string url, string token, string json, Action<ScoreHttpReply> completed)
        { Url = url; Body = json; Token = token; Reply = completed; Calls++; }
    }
    private Tokens tokens;
    private Http http;
    private LeaderboardSubmission backend;
    private const string Anchor = "0123456789abcdef0123456789abcdef";
    [SetUp] public void Setup()
    {
        tokens = new Tokens(); http = new Http();
        backend = new LeaderboardSubmission("https://example.invalid", tokens, http);
    }
    private void Begin()
    {
        backend.BeginRun(_ => { });
        Assert.That(http.Body, Is.EqualTo("{}"));
        http.Reply(new ScoreHttpReply(200, "{\"runId\":\"" + Anchor + "\"}"));
    }
    [Test] public void MissingEndpointFailsWithoutNetworkOrFakeRun()
    {
        var empty = new LeaderboardSubmission("", tokens, http);
        empty.BeginRun(result => Assert.That(result.Status, Is.EqualTo(ScoreSubmissionStatus.NotConfigured)));
        Assert.That(http.Calls, Is.Zero);
    }
    [Test] public void PayloadContainsOnlyRunAndScoreAndAcceptanceConsumesAnchor()
    {
        Begin();
        backend.SubmitScore(new LeaderboardRunScore(8, 56, 12345), _ => { });
        Assert.That(http.Url, Does.EndWith("/api/submitScore"));
        Assert.That(http.Token, Is.EqualTo("entity-test-only"));
        Assert.That(http.Body, Is.EqualTo("{\"runId\":\"" + Anchor + "\",\"waves\":8,\"kills\":56,\"damage\":12345}"));
        http.Reply(new ScoreHttpReply(200, "{\"accepted\":true}"));
        Assert.That(backend.LastResult.Succeeded, Is.True);
        backend.SubmitScore(new LeaderboardRunScore(8, 56, 12345), result =>
            Assert.That(result.Status, Is.EqualTo(ScoreSubmissionStatus.NoRun)));
        Assert.That(http.Calls, Is.EqualTo(2));
    }
    [Test] public void ValidationUnavailablePreservesScoreAndAnchorForExplicitRetry()
    {
        Begin();
        backend.SubmitScore(new LeaderboardRunScore(61, 100, 200), _ => { });
        http.Reply(new ScoreHttpReply(503, "{\"error\":\"validation_unavailable\"}"));
        Assert.That(backend.LastResult.Status, Is.EqualTo(ScoreSubmissionStatus.ValidationUnavailable));
        Assert.That(backend.LastScore.Value.Waves, Is.EqualTo(new System.Numerics.BigInteger(61)));
        backend.SubmitScore(backend.LastScore.Value, _ => { });
        Assert.That(http.Calls, Is.EqualTo(3));
        Assert.That(http.Body, Does.Contain(Anchor));
    }
    [Test] public void GameOverWhileBeginPendingWaitsForAnchor()
    {
        backend.BeginRun(_ => { });
        backend.SubmitScore(new LeaderboardRunScore(1, 2, 3), _ => { });
        Assert.That(http.Calls, Is.EqualTo(1));
        http.Reply(new ScoreHttpReply(200, "{\"runId\":\"" + Anchor + "\"}"));
        Assert.That(http.Calls, Is.EqualTo(2));
        Assert.That(http.Url, Does.EndWith("/api/submitScore"));
    }
    [Test] public void OldBeginCannotAttachToNewRun()
    {
        backend.BeginRun(_ => Assert.Fail("Stale begin callback"));
        var stale = http.Reply;
        backend.BeginRun(_ => { });
        stale(new ScoreHttpReply(200, "{\"runId\":\"" + Anchor + "\"}"));
        backend.SubmitScore(new LeaderboardRunScore(1, 2, 3), _ => { });
        Assert.That(http.Calls, Is.EqualTo(2));
    }
    [Test] public void AccountChangedDuringRequestCannotReportSuccess()
    {
        Begin(); backend.SubmitScore(new LeaderboardRunScore(1, 2, 3), _ => { });
        tokens.SessionIdentity = new object();
        http.Reply(new ScoreHttpReply(200, "{\"accepted\":true}"));
        Assert.That(backend.LastResult.Status, Is.EqualTo(ScoreSubmissionStatus.Unauthenticated));
    }
    [TestCase("{\"accepted\":false}", ScoreSubmissionStatus.Rejected)]
    [TestCase("not-json", ScoreSubmissionStatus.ProtocolError)]
    [TestCase("{}", ScoreSubmissionStatus.ProtocolError)]
    [TestCase("{\"accepted\":\"true\"}", ScoreSubmissionStatus.ProtocolError)]
    public void NonAcceptanceNeverReportsRecordedScore(string body, ScoreSubmissionStatus expected)
    {
        Begin(); backend.SubmitScore(new LeaderboardRunScore(1, 2, 3), _ => { });
        http.Reply(new ScoreHttpReply(200, body));
        Assert.That(backend.LastResult.Status, Is.EqualTo(expected));
        Assert.That(backend.LastResult.Succeeded, Is.False);
    }
    [TestCase(401, ScoreSubmissionStatus.Unauthenticated)]
    [TestCase(403, ScoreSubmissionStatus.ClientError)]
    [TestCase(429, ScoreSubmissionStatus.ClientError)]
    [TestCase(500, ScoreSubmissionStatus.ServerError)]
    [TestCase(503, ScoreSubmissionStatus.ServerError)]
    [TestCase(302, ScoreSubmissionStatus.ProtocolError)]
    public void HttpFailuresRemainDistinct(int status, ScoreSubmissionStatus expected)
        => Assert.That(LeaderboardSubmission.Classify(new ScoreHttpReply(status, "{}")).Status, Is.EqualTo(expected));
    [TestCase(ScoreSubmissionStatus.Timeout)]
    [TestCase(ScoreSubmissionStatus.Offline)]
    public void TransportFailureRemainsDistinct(ScoreSubmissionStatus status)
        => Assert.That(LeaderboardSubmission.Classify(new ScoreHttpReply(0, null, status)).Status, Is.EqualTo(status));
    [Test] public void BeginFailureFinishesPendingGameOverWithoutSubmitting()
    {
        backend.BeginRun(_ => { });
        backend.SubmitScore(new LeaderboardRunScore(2, 3, 4), result =>
            Assert.That(result.Status, Is.EqualTo(ScoreSubmissionStatus.ServerError)));
        http.Reply(new ScoreHttpReply(500, "{}"));
        Assert.That(backend.LastScore.Value.Waves, Is.EqualTo(new System.Numerics.BigInteger(2)));
        Assert.That(http.Calls, Is.EqualTo(1));
    }
    [Test] public void AccountChangedBeforeSubmitDoesNotSendRequest()
    {
        Begin(); tokens.SessionIdentity = new object();
        backend.SubmitScore(new LeaderboardRunScore(1, 2, 3), result => Assert.That(result.Succeeded, Is.False));
        Assert.That(http.Calls, Is.EqualTo(1));
    }
    [Test] public void InvalidAnchorDoesNotPermitSubmission()
    {
        backend.BeginRun(_ => { });
        http.Reply(new ScoreHttpReply(200, "{\"runId\":\"bad\"}"));
        Assert.That(backend.LastResult.Status, Is.EqualTo(ScoreSubmissionStatus.ProtocolError));
        backend.SubmitScore(new LeaderboardRunScore(1, 2, 3), _ => { });
        Assert.That(http.Calls, Is.EqualTo(1));
    }
    [Test] public void DamageBeyondWorkerIntegerFormatIsPreservedAndNeverSent()
    {
        Begin();
        var damage = System.Numerics.BigInteger.One << 80;
        backend.SubmitScore(new LeaderboardRunScore(1, 2, damage), _ => { });
        Assert.That(backend.LastResult.Status, Is.EqualTo(ScoreSubmissionStatus.UnsupportedNumericFormat));
        Assert.That(backend.LastScore.Value.Damage == damage, Is.True);
        Assert.That(http.Calls, Is.EqualTo(1));
        backend.SubmitScore(new LeaderboardRunScore(1, 2, 3), _ => { });
        Assert.That(http.Calls, Is.EqualTo(2), "Rejected numeric format must not consume the anchor.");
    }
    [Test] public void LargestSafeWorkerDamageIsSerializedWithoutRounding()
    {
        Begin(); backend.SubmitScore(new LeaderboardRunScore(1, 2, 9007199254740991L), _ => { });
        Assert.That(http.Body, Does.Contain("\"damage\":9007199254740991"));
    }
    [Test] public void CappedRuntimeDamageStillExceedingWorkerFormatIsPreservedAndDeferred()
    {
        Begin();
        var go = new UnityEngine.GameObject("CappedDamageSubmissionTest"); go.SetActive(false);
        try
        {
            var score = go.AddComponent<ScoreSystem>();
            score.RegisterDamage((BigDyadic)(System.Numerics.BigInteger.One << 200));
            backend.SubmitScore(new LeaderboardRunScore(1, 2, score.DamageDealt), _ => { });
            Assert.That(backend.LastScore.Value.Damage == DamageScorePolicy.DAMAGE_MAX, Is.True);
            Assert.That(backend.LastResult.Status, Is.EqualTo(ScoreSubmissionStatus.UnsupportedNumericFormat));
            Assert.That(http.Calls, Is.EqualTo(1), "No clipped score or decimal string may be sent.");
            backend.SubmitScore(backend.LastScore.Value, _ => { });
            Assert.That(http.Calls, Is.EqualTo(1));
            Assert.That(backend.LastScore.Value.Damage == DamageScorePolicy.DAMAGE_MAX, Is.True);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}
