using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class PlayRecordSystem : MonoBehaviour
    {
        private readonly RunHandLog runLog = new RunHandLog();
        private PlayRecord playRecord;
        private bool runActive;
        private bool dirty;

        public static event Action Changed;

        public IReadOnlyList<int> GetRunHandCounts()
        {
            runLog.EnsureCounts();
            return RunHandLog.CopyCounts(runLog.Counts);
        }

        public int GetRunTotalGambles()
        {
            return runLog.TotalGambles;
        }

        public RunHandLog GetRunHandLog()
        {
            return runLog.Clone();
        }

        public PlayRecord GetPlayRecord()
        {
            EnsureLoaded();
            return playRecord.Clone();
        }

        private void Awake()
        {
            EnsureLoaded();
        }

        private void OnEnable()
        {
            EnsureLoaded();
            YahtzeeGambleSystem.OnGambleResolved += HandleGambleResolved;
        }

        private void OnDisable()
        {
            YahtzeeGambleSystem.OnGambleResolved -= HandleGambleResolved;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                Flush();
            }
        }

        private void OnApplicationQuit()
        {
            Flush();
        }

        public void BeginRun()
        {
            EnsureLoaded();
            runLog.Reset();
            runActive = true;
            playRecord.TotalRuns = SafeIncrement(playRecord.TotalRuns);
            dirty = true;
            SaveManager.SavePlayRecord(playRecord, false);
            Changed?.Invoke();
        }

        public void EndRun(System.Numerics.BigInteger runKills)
        {
            if (!runActive)
            {
                return;
            }


            runActive = false;
            EnsureLoaded();
            playRecord.TotalKills += System.Numerics.BigInteger.Max(0, runKills);
            dirty = true;
            Flush();
            Changed?.Invoke();
        }

        public void Flush()
        {
            EnsureLoaded();
            if (!dirty)
            {
                return;
            }

            SaveManager.SavePlayRecord(playRecord, true);
            dirty = false;
        }

        private void HandleGambleResolved(YahtzeeRank rank, BigInteger stake, BigInteger payout, bool isLive)
        {
            if (!runActive)
            {
                return;
            }

            EnsureLoaded();
            var hand = ToHandRank(rank);
            var handIndex = Mathf.Clamp((int)hand, 0, RunHandLog.RankCount - 1);
            runLog.EnsureCounts();
            playRecord.EnsureCounts();

            runLog.Counts[handIndex] = SafeIncrement(runLog.Counts[handIndex]);
            runLog.TotalGambles = SafeIncrement(runLog.TotalGambles);
            if (payout > runLog.RunBestPayout)
            {
                runLog.RunBestPayout = BigInteger.Max(0, payout);
                runLog.RunBestHand = hand;
            }

            playRecord.CumulativeHandCounts[handIndex] = SafeIncrement(playRecord.CumulativeHandCounts[handIndex]);
            playRecord.TotalGambles = SafeIncrement(playRecord.TotalGambles);
            if (payout > playRecord.HighestPayout)
            {
                playRecord.HighestPayout = BigInteger.Max(0, payout);
                playRecord.HighestPayoutHand = hand;
            }

            if (hand == HandRank.Yacht)
            {
                playRecord.YachtCount = SafeIncrement(playRecord.YachtCount);
            }

            if (hand >= HandRank.FourKind)
            {
                playRecord.HighTierCount = SafeIncrement(playRecord.HighTierCount);
            }

            dirty = true;
            SaveManager.SavePlayRecord(playRecord, false);
            Changed?.Invoke();
        }

        private void EnsureLoaded()
        {
            if (playRecord != null)
            {
                return;
            }

            playRecord = SaveManager.LoadPlayRecord();
            playRecord.EnsureCounts();
            runLog.EnsureCounts();
        }

        private static HandRank ToHandRank(YahtzeeRank rank)
        {
            switch (rank)
            {
                case YahtzeeRank.OnePair:
                    return HandRank.OnePair;
                case YahtzeeRank.TwoPair:
                    return HandRank.TwoPair;
                case YahtzeeRank.Triple:
                    return HandRank.Triple;
                case YahtzeeRank.FullHouse:
                    return HandRank.FullHouse;
                case YahtzeeRank.Straight:
                    return HandRank.Straight;
                case YahtzeeRank.FourOfAKind:
                    return HandRank.FourKind;
                case YahtzeeRank.Yahtzee:
                    return HandRank.Yacht;
                default:
                    return HandRank.None;
            }
        }

        private static int SafeIncrement(int value)
        {
            return value >= int.MaxValue ? int.MaxValue : Mathf.Max(0, value) + 1;
        }

        private static int SafeAdd(int a, int b)
        {
            var left = Mathf.Max(0, a);
            var right = Mathf.Max(0, b);
            var sum = (long)left + right;
            return sum >= int.MaxValue ? int.MaxValue : (int)sum;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }
}
