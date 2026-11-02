using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace ChaosDice
{
    public sealed class LiveRankEntry
    {
        public int Rank;
        public string EntityId, Nickname;
        public BigInteger Waves, Kills, Damage;

        // v2 Rank and StartingPosition are already one-based. Never narrow scores to int/float.
        public static LiveRankEntry Parse(int rank, string entityId, string nickname, IList<string> scores)
        {
            if (rank < 1 || string.IsNullOrEmpty(entityId) || scores == null || scores.Count != 3)
                throw new FormatException("Invalid leaderboard entry");
            var values = new BigInteger[3];
            for (int i = 0; i < 3; i++)
                if (!BigInteger.TryParse(scores[i], NumberStyles.None, CultureInfo.InvariantCulture, out values[i]) || values[i] < 0)
                    throw new FormatException("Invalid leaderboard score");
            return new LiveRankEntry { Rank = rank, EntityId = entityId,
                Nickname = string.IsNullOrWhiteSpace(nickname) ? "익명" + entityId.Substring(Math.Max(0, entityId.Length - 4)) : nickname,
                Waves = values[0], Kills = values[1], Damage = values[2] };
        }
    }

    public interface ILiveLeaderboardReader
    {
        void ReadPage(int offset, int count, Action<IReadOnlyList<LiveRankEntry>, string> completed);
        void ReadMyRank(Action<LiveRankEntry, string> completed);
    }

    // A failed/late response cannot replace a previously successful snapshot.
    public sealed class LiveLeaderboardFlow
    {
        public const int PageSize = 50;
        private readonly ILiveLeaderboardReader reader;
        private readonly List<LiveRankEntry> rows = new List<LiveRankEntry>();
        private int generation, pending;
        private float elapsed;
        public event Action Changed;
        public IReadOnlyList<LiveRankEntry> Rows => rows;
        public LiveRankEntry MyRank { get; private set; }
        public bool Busy { get; private set; }
        public bool HasSnapshot { get; private set; }
        public bool HasMore { get; private set; }
        public string Error { get; private set; }
        public LiveLeaderboardFlow(ILiveLeaderboardReader reader) { this.reader = reader ?? throw new ArgumentNullException(nameof(reader)); }

        public void Refresh() => Load(false);
        public void NextPage() { if (HasMore) Load(true); }
        private void Load(bool append)
        {
            if (Busy) return;
            var version = ++generation;
            Busy = true; Error = null; elapsed = 0; pending = append ? 1 : 2;
            IReadOnlyList<LiveRankEntry> page = null;
            LiveRankEntry mine = MyRank;
            string pageFailure = null, myRankFailure = null;
            Action finish = () =>
            {
                if (version != generation || --pending != 0) return;
                Busy = false;
                string failure = pageFailure ?? (page != null && page.Count == 0 ? null : myRankFailure);
                if (failure == null)
                {
                    if (!append) rows.Clear();
                    foreach (var row in page) rows.Add(row);
                    MyRank = page.Count == 0 ? null : mine; HasSnapshot = true; HasMore = page.Count == PageSize;
                }
                Error = failure;
                Changed?.Invoke();
            };
            Changed?.Invoke();
            try
            {
                reader.ReadPage(append ? rows.Count : 0, PageSize, (result, error) =>
                {
                    if (version != generation) return;
                    page = result; pageFailure = error ?? (result == null ? "순위 응답을 확인하지 못했어요." : null); finish();
                });
                if (!append) reader.ReadMyRank((result, error) =>
                {
                    if (version != generation) return;
                    mine = result; myRankFailure = error; finish();
                });
            }
            catch { if (version == generation) { generation++; Busy = false; Error = "순위를 불러오지 못했어요. 다시 시도해 주세요."; Changed?.Invoke(); } }
        }
        public void Tick(float seconds)
        {
            if (!Busy || (elapsed += seconds) < 15) return;
            generation++; Busy = false; Error = "응답 시간이 초과됐어요. 다시 시도해 주세요."; Changed?.Invoke();
        }
    }
}
