using UnityEngine;
using System;

namespace ChaosDice
{
    /// <summary>츄르(#30) 튜닝 노브. OQ1의 평균 판 길이 실측 후 재검산 대상이다.</summary>
    public static class ChuruConfig
    {
        public const int RunCost = 5;
        public const int Max = 30;
        public const int RegenIntervalSeconds = 120;
        public const int NewPlayerGrant = 30;
        public const int NewPlayerBonus = 30;
        public const int RecoveryBalance = 30;

        /// <summary>잠정 평균 판 길이(초). AC15 안전 하한 검산에만 사용한다.</summary>
        public const int AssumedRunLengthSeconds = 300;
    }

    /// <summary>절대 UTC 시각으로 오프라인 회복을 정산하는 츄르 지갑.</summary>
    public static class ChuruWallet
    {
        public static Func<long> UtcNowProvider { get; set; }

        public static int Balance => SaveManager.LoadChuru();

        public static long? NextRegenAt => SaveManager.LoadChuruNextRegenAt();

        public static int Settle()
        {
            var now = UtcNow();
            var lastSavedAt = SaveManager.LoadChuruLastSavedAt();
            var balance = SaveManager.LoadChuru();
            var nextRegenAt = SaveManager.LoadChuruNextRegenAt();

            if (lastSavedAt > 0L && now < lastSavedAt)
            {
                nextRegenAt = balance < ChuruConfig.Max
                    ? now + ChuruConfig.RegenIntervalSeconds
                    : (long?)null;
                SaveState(balance, nextRegenAt, now);
                return balance;
            }

            if (balance >= ChuruConfig.Max)
            {
                SaveState(balance, null, now);
                return balance;
            }

            if (!nextRegenAt.HasValue)
            {
                nextRegenAt = now + ChuruConfig.RegenIntervalSeconds;
                SaveState(balance, nextRegenAt, now);
                return balance;
            }

            if (now < nextRegenAt.Value)
            {
                SaveState(balance, nextRegenAt, now);
                return balance;
            }

            var gained = (now - nextRegenAt.Value) / ChuruConfig.RegenIntervalSeconds + 1L;
            var settledBalance = (int)Math.Min(ChuruConfig.Max, balance + gained);
            var settledNextRegenAt = settledBalance < ChuruConfig.Max
                ? nextRegenAt.Value + gained * ChuruConfig.RegenIntervalSeconds
                : (long?)null;
            SaveState(settledBalance, settledNextRegenAt, now);
            return settledBalance;
        }

        public static bool CanStartRun()
        {
            return Settle() >= ChuruConfig.RunCost;
        }

        public static bool TrySpendRunCost()
        {
            Settle();
            var balance = Balance;
            if (balance < ChuruConfig.RunCost)
            {
                return false;
            }

            var now = UtcNow();
            var nextRegenAt = NextRegenAt;
            var newBalance = balance - ChuruConfig.RunCost;
            if (newBalance < ChuruConfig.Max && !nextRegenAt.HasValue)
            {
                nextRegenAt = now + ChuruConfig.RegenIntervalSeconds;
            }

            SaveState(newBalance, nextRegenAt, now);
            return true;
        }

        public static void Grant(int amount)
        {
            Settle();
            var granted = Math.Max(0, amount);
            var newBalance = (int)Math.Min(int.MaxValue, (long)Balance + granted);
            var nextRegenAt = newBalance >= ChuruConfig.Max ? null : NextRegenAt;
            SaveState(newBalance, nextRegenAt, UtcNow());
        }

        public static int SecondsToNextChuru()
        {
            var nextRegenAt = NextRegenAt;
            if (!nextRegenAt.HasValue)
            {
                return -1;
            }

            return (int)Math.Min(int.MaxValue, Math.Max(0L, nextRegenAt.Value - UtcNow()));
        }

        private static long UtcNow()
        {
            return UtcNowProvider != null
                ? UtcNowProvider()
                : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private static void SaveState(int balance, long? nextRegenAt, long lastSavedAt)
        {
            SaveManager.SaveChuru(balance);
            SaveManager.SaveChuruNextRegenAt(nextRegenAt);
            SaveManager.SaveChuruLastSavedAt(lastSavedAt);
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            UtcNowProvider = null;
        }
    }
}
