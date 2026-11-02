using System;
using UnityEngine;

namespace ChaosDice
{
    /// <summary>Runtime composition for score writes, independent of all UI.</summary>
    public sealed class LeaderboardSubmissionBootstrap : MonoBehaviour
    {
        [Serializable] private sealed class EndpointConfig { public string endpoint; }
        private PlayFabBackend backend;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var loop = FindFirstObjectByType<GameLoopManager>();
            if (loop != null && loop.GetComponent<LeaderboardSubmissionBootstrap>() == null)
                loop.gameObject.AddComponent<LeaderboardSubmissionBootstrap>();
        }

        private void Awake()
        {
            var config = Resources.Load<TextAsset>("Backend/leaderboard_endpoint");
            string endpoint = null;
            try { if (config != null) endpoint = JsonUtility.FromJson<EndpointConfig>(config.text)?.endpoint; }
            catch { Debug.LogError("[Leaderboard] Invalid endpoint configuration."); }
            backend = new PlayFabBackend(this, endpoint);
        }

        private void OnEnable()
        {
            GameLoopManager.RankedRunStarted += Begin;
            GameLoopManager.RankedRunFinished += Submit;
            GameLoopManager.RankedRunAbandoned += Cancel;
        }
        private void OnDisable()
        {
            GameLoopManager.RankedRunStarted -= Begin;
            GameLoopManager.RankedRunFinished -= Submit;
            GameLoopManager.RankedRunAbandoned -= Cancel;
            backend?.CancelRun();
            StopAllCoroutines();
        }
        private void Begin() => backend.BeginRun(result => Report("beginRun", result));
        private void Submit(LeaderboardRunScore score) => backend.SubmitScore(score, result => Report("submitScore", result));
        private void Cancel() => backend.CancelRun();
        private static void Report(string operation, ScoreSubmissionResult result)
        {
            if (!result.Succeeded) Debug.LogWarning("[Leaderboard] " + operation + ": " + result.Status + " (HTTP " + result.HttpStatus + ")");
        }
    }
}
