using System;
using System.Collections.Generic;
using System.Linq;
using PlayFab;
using PlayFab.AuthenticationModels;
using PlayFab.ProgressionModels;

namespace ChaosDice
{
    // Read-only v2 APIs. Score writes remain on the existing Cloudflare adapter.
    public sealed class PlayFabLiveLeaderboardReader : ILiveLeaderboardReader
    {
        public const string LeaderboardName = "BestRun";
        private static readonly string[] Columns = { "WavesSurvived", "TotalKills", "TotalDamage" };

        private static void WithContext(Action<PlayFabAuthenticationContext> ready, Action<string> failed)
        {
            if (!AccountSessionEvents.IsRankEligible || !PlayFabClientAPI.IsClientLoggedIn())
            { failed("계정 연결을 확인해 주세요."); return; }
            var ticket = PlayFabSettings.staticPlayer.ClientSessionTicket;
            var session = new PlayFabAuthenticationContext { ClientSessionTicket = ticket };
            PlayFabAuthenticationAPI.GetEntityToken(new GetEntityTokenRequest { AuthenticationContext = session }, result =>
            {
                if (ticket != PlayFabSettings.staticPlayer.ClientSessionTicket || result?.Entity?.Type != "title_player_account"
                    || string.IsNullOrEmpty(result.EntityToken))
                { failed("인증 세션을 확인하지 못했어요. 다시 로그인해 주세요."); return; }
                ready(new PlayFabAuthenticationContext { EntityToken = result.EntityToken,
                    EntityId = result.Entity.Id, EntityType = result.Entity.Type });
            }, error => failed(Error(error)));
        }

        public void ReadPage(int offset, int count, Action<IReadOnlyList<LiveRankEntry>, string> completed)
        {
            WithContext(context => PlayFabProgressionAPI.GetLeaderboard(new GetEntityLeaderboardRequest
            { AuthenticationContext = context, LeaderboardName = LeaderboardName, StartingPosition = checked((uint)offset + 1), PageSize = (uint)count },
                response => Accept(response, rows => completed(rows, null), error => completed(null, error)),
                error => completed(null, Error(error))), error => completed(null, error));
        }

        public void ReadMyRank(Action<LiveRankEntry, string> completed)
        {
            // Query the exact account so an account without a score has no rank.
            WithContext(context => PlayFabProgressionAPI.GetLeaderboardForEntities(new GetLeaderboardForEntitiesRequest
            {
                AuthenticationContext = context, LeaderboardName = LeaderboardName,
                EntityIds = new List<string> { context.EntityId }
            }, response => Accept(response, rows => completed(rows.FirstOrDefault(r => r.EntityId == context.EntityId), null),
                error => completed(null, error)), error => completed(null, Error(error))), error => completed(null, error));
        }

        private static void Accept(GetEntityLeaderboardResponse response, Action<IReadOnlyList<LiveRankEntry>> done, Action<string> failed)
        {
            try
            {
                if (response?.Columns == null || response.Columns.Count != 3
                    || response.Columns.Where((c, i) => c.Name != Columns[i] || c.SortDirection != LeaderboardSortDirection.Descending).Any())
                { failed("순위 설정을 확인해 주세요. BestRun의 3개 컬럼이 일치하지 않아요."); return; }
                if (response.Rankings == null) { failed("순위 응답이 올바르지 않아요."); return; }
                var rows = response.Rankings.Select(e => LiveRankEntry.Parse(e.Rank, e.Entity?.Id, e.DisplayName, e.Scores)).ToArray();
                // Counts and status only; never log player identities, tickets or tokens.
                UnityEngine.Debug.Log("[LiveLeaderboard] v2 response rows=" + rows.Length + " version=" + response.Version);
                done(rows);
            }
            catch (FormatException) { failed("순위 점수 형식을 확인하지 못했어요."); }
        }

        private static string Error(PlayFabError error)
        {
            UnityEngine.Debug.LogWarning("[LiveLeaderboard] API error code=" + (error == null ? "Unknown" : error.Error.ToString()));
            if (error?.Error == PlayFabErrorCode.LeaderboardNotFound) return "BestRun 순위표가 없어요. 설정을 확인해 주세요.";
            if (error?.HttpCode == 401 || error?.HttpCode == 403) return "순위 조회 권한 또는 로그인 세션을 확인해 주세요.";
            return "순위를 불러오지 못했어요. 네트워크를 확인하고 다시 시도해 주세요.";
        }
    }
}
