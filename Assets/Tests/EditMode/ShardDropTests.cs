using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    /// <summary>
    /// 메타 진행(#19) 은방울 드롭·비용 곡선 계약 테스트.
    /// 권위 소스 = design/gdd/메타-진행-시스템.md (v6, 2026-07-23) F1·F2·F4.
    /// AC1~AC3 = BLOCKING 게이트.
    /// </summary>
    public sealed class ShardDropTests
    {
        private const string BellKey = "ChaosDice.Save.SilverBell";

        private GameObject host;
        private MetaProgressionManager meta;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(BellKey);
            host = new GameObject("MetaProgressionManagerTestHost");
            meta = host.AddComponent<MetaProgressionManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null)
            {
                Object.DestroyImmediate(host);
            }

            PlayerPrefs.DeleteKey(BellKey);
        }

        // ── AC1: 드롭 강제 시 정확히 1개 ────────────────────────────────────────
        [Test]
        public void OnEnemyKilled_WhenRollAlwaysHits_GrantsExactlyOneBell()
        {
            meta.SetRandomProviderForTest(() => 0f);

            meta.OnEnemyKilled(7);

            Assert.That(meta.SilverBell, Is.EqualTo(1),
                "드롭이 확정된 처치 1회는 정확히 1개를 줘야 한다 (#19 F1 v6).");
        }

        // ── AC2: 웨이브·사이클 무관 — v6 회귀 방지의 핵심 ───────────────────────
        [Test]
        public void OnEnemyKilled_GrantsSameAmountRegardlessOfWave()
        {
            meta.SetRandomProviderForTest(() => 0f);

            meta.OnEnemyKilled(5);
            var afterEarlyWave = meta.SilverBell;

            meta.OnEnemyKilled(25);
            var gainedOnLateWave = meta.SilverBell - afterEarlyWave;

            Assert.That(afterEarlyWave, Is.EqualTo(1), "wave 5 드롭은 1개여야 한다.");
            Assert.That(gainedOnLateWave, Is.EqualTo(1),
                "wave 25 드롭도 1개여야 한다 — 사이클별 드롭량 증가(1+C)는 v6에서 폐기됐다. "
                + "여기가 2개 이상이면 사이클 모델이 되살아난 회귀다 (#19 AC2).");
        }

        // ── AC3: 드롭 차단 시 100회 처치해도 0 ──────────────────────────────────
        [Test]
        public void OnEnemyKilled_WhenRollAlwaysMisses_GrantsNothing()
        {
            meta.SetRandomProviderForTest(() => 1f);

            for (var i = 0; i < 100; i++)
            {
                meta.OnEnemyKilled(i + 1);
            }

            Assert.That(meta.SilverBell, Is.EqualTo(0),
                "난수가 항상 드롭률 이상이면 100회 처치해도 0개여야 한다 (#19 AC3).");
        }

        // 경계: 난수가 드롭률과 정확히 같으면 미드롭(< 비교, >= 아님)
        [Test]
        public void OnEnemyKilled_AtExactDropRateBoundary_DoesNotDrop()
        {
            meta.SetRandomProviderForTest(() => MetaConstants.SHARD_DROP_RATE);

            meta.OnEnemyKilled(1);

            Assert.That(meta.SilverBell, Is.EqualTo(0),
                "판정은 rand() < RATE이므로 경계값 자체는 드롭되지 않는다.");
        }

        // ── F2: 랭크 비용 곡선 ──────────────────────────────────────────────────
        [Test]
        public void RankCost_MatchesGddCurve()
        {
            Assert.That(MetaConstants.RankCost(1), Is.EqualTo(100));
            Assert.That(MetaConstants.RankCost(2), Is.EqualTo(150));
            Assert.That(MetaConstants.RankCost(3), Is.EqualTo(225));
            Assert.That(MetaConstants.RankCost(4), Is.EqualTo(338));
            Assert.That(MetaConstants.RankCost(5), Is.EqualTo(506));
        }

        [Test]
        public void RankCost_OutsideValidRange_ReturnsZero()
        {
            Assert.That(MetaConstants.RankCost(0), Is.EqualTo(0));
            Assert.That(MetaConstants.RankCost(MetaConstants.MAX_RANK + 1), Is.EqualTo(0));
        }

        // ── F4: 풀투자 총액 ─────────────────────────────────────────────────────
        [Test]
        public void CumulativeCost_FullBranch_Is1319()
        {
            Assert.That(MetaConstants.CumulativeCost(MetaConstants.MAX_RANK), Is.EqualTo(1319),
                "갈래 1개 풀랭크 = 1,319방울 (#19 F4).");
        }

        [Test]
        public void CumulativeCost_PartialRank_SumsPrecedingRanks()
        {
            Assert.That(MetaConstants.CumulativeCost(2), Is.EqualTo(250), "R1+R2 = 100+150");
            Assert.That(MetaConstants.CumulativeCost(0), Is.EqualTo(0), "무투자는 0");
        }

        /// <summary>
        /// 비용 곡선이 랭크에 따라 **실질적으로** 우상향하는지 지킨다.
        /// 방울 수입은 도달 웨이브를 따라 자라므로(#4), 명목 비용이 오르는 것만으로는
        /// 부족하다 — 등차수열은 명목상 오르지만 실질 난이도가 역전됐다(#19 F2 노트).
        /// 성장률이 1.3 미만으로 내려가면 그 역전이 재발한다.
        /// </summary>
        [Test]
        public void RankCostGrowth_StaysAboveInversionThreshold()
        {
            Assert.That(MetaConstants.RANK_COST_GROWTH, Is.GreaterThanOrEqualTo(1.3f),
                "1.3 미만이면 수입 성장에 나뉘어 상위 랭크가 하위 랭크보다 쉬워진다 (#19 F2).");
        }

        /// <summary>세션 기대 방울이 GDD F5 기준값(300처치 × 0.25 = 75)과 일치하는지.</summary>
        [Test]
        public void ExpectedSessionShards_MatchesGddF5()
        {
            const int killsPerSession = 300;   // #4 확정 실측 (W15~16 사망 기준)
            var expected = killsPerSession * MetaConstants.SHARD_DROP_RATE;

            Assert.That(expected, Is.EqualTo(75f).Within(0.01f),
                "세션 기대 방울 75개 — 이 값이 바뀌면 #19 F5 페이싱 표를 함께 갱신해야 한다.");
        }
    }
}
