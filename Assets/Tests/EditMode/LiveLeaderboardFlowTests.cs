using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class LiveLeaderboardFlowTests
    {
        private sealed class Reader : ILiveLeaderboardReader
        {
            public Action<IReadOnlyList<LiveRankEntry>, string> Page;
            public Action<LiveRankEntry, string> Mine;
            public int Offset, Calls;
            public void ReadPage(int offset, int count, Action<IReadOnlyList<LiveRankEntry>, string> cb)
            { Offset = offset; Calls++; Page = cb; }
            public void ReadMyRank(Action<LiveRankEntry, string> cb) { Mine = cb; }
        }
        private static LiveRankEntry Row(int rank = 1) => LiveRankEntry.Parse(rank, "player1234", "냥냥이", new[] { "28", "400", "9223372036854775807" });
        [Test] public void V2RankAndExactScoresArePreserved()
        { var r = Row(); Assert.AreEqual(1, r.Rank); Assert.AreEqual(new BigInteger(long.MaxValue), r.Damage); }
        [Test] public void InvalidScoresAreRejectedInsteadOfClipped()
        { Assert.Throws<FormatException>(() => LiveRankEntry.Parse(1, "id", "name", new[] { "3", "4", "NaN" })); }
        [Test] public void MissingDisplayNameUsesDocumentedAnonymousSuffix()
        { Assert.AreEqual("익명1234", LiveRankEntry.Parse(1, "player1234", null, new[] { "1", "2", "3" }).Nickname); }
        [Test] public void NoSampleRowsBeforeBothServerResponses()
        {
            var b = new Reader(); var f = new LiveLeaderboardFlow(b); f.Refresh(); b.Page(new[] { Row() }, null);
            Assert.IsFalse(f.HasSnapshot); Assert.IsEmpty(f.Rows); b.Mine(null, null);
            Assert.IsTrue(f.HasSnapshot); Assert.IsNull(f.MyRank); Assert.AreEqual(1, f.Rows.Count);
        }
        [Test] public void EmptyLeaderboardIgnoresMissingMyRank()
        {
            var b = new Reader(); var f = new LiveLeaderboardFlow(b);
            f.Refresh(); b.Page(new[] { Row() }, null); b.Mine(Row(), null);
            f.Refresh(); b.Page(Array.Empty<LiveRankEntry>(), null); b.Mine(null, "InvalidParams");
            Assert.IsTrue(f.HasSnapshot); Assert.IsEmpty(f.Rows); Assert.IsNull(f.MyRank); Assert.IsNull(f.Error);
        }
        [Test] public void NonemptyLeaderboardReportsMyRankFailure()
        {
            var b = new Reader(); var f = new LiveLeaderboardFlow(b);
            f.Refresh(); b.Page(new[] { Row() }, null); b.Mine(null, "my rank failed");
            Assert.AreEqual("my rank failed", f.Error); Assert.IsFalse(f.HasSnapshot);
        }
        [Test] public void FailureKeepsLastSuccessfulSnapshot()
        {
            var b = new Reader(); var f = new LiveLeaderboardFlow(b); f.Refresh(); b.Page(new[] { Row() }, null); b.Mine(Row(), null);
            f.Refresh(); b.Page(null, "network"); b.Mine(null, null);
            Assert.AreEqual("network", f.Error); Assert.AreEqual(1, f.Rows.Count); Assert.AreEqual(1, f.MyRank.Rank);
        }
        [Test] public void TimeoutIgnoresLateCallbacksAndAllowsRetry()
        {
            var b = new Reader(); var f = new LiveLeaderboardFlow(b); f.Refresh(); var old = b.Page;
            f.Tick(15); old(new[] { Row() }, null); b.Mine(Row(), null);
            Assert.IsFalse(f.HasSnapshot); Assert.IsFalse(f.Busy); Assert.IsNotNull(f.Error);
            f.Refresh(); Assert.IsTrue(f.Busy); Assert.AreEqual(2, b.Calls);
        }
        [Test] public void PaginationUsesReturnedCountAndPreventsConcurrentRequests()
        {
            var b = new Reader(); var f = new LiveLeaderboardFlow(b); f.Refresh();
            var rows = new List<LiveRankEntry>(); for (int i=1; i<=50; i++) rows.Add(Row(i));
            b.Page(rows, null); b.Mine(Row(), null); f.NextPage(); f.NextPage();
            Assert.AreEqual(50, b.Offset); Assert.AreEqual(2, b.Calls);
            b.Page(Array.Empty<LiveRankEntry>(), null); Assert.IsFalse(f.HasMore); Assert.AreEqual(50, f.Rows.Count);
        }
    }
}
