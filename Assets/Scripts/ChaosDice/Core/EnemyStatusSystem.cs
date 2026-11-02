using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    [Flags]
    public enum StatusKind
    {
        None = 0,
        Slow = 1 << 0,
        Stop = 1 << 1,
        Displace = 1 << 2,
        Dot = 1 << 3
    }

    public enum StatusCategory
    {
        Branch,
        Augment
    }

    [DisallowMultipleComponent]
    public sealed class EnemyStatusSystem : MonoBehaviour
    {
        /// <summary>
        /// GDD #31 — 장판 이탈 후 감속이 유지되는 시간. 밸런스 노브이므로
        /// RedeployInterval(2.5)보다 충분히 작게 유지해야 한다.
        /// </summary>
        public const float STATUS_LINGER = 0.25f;

        /// <summary>속도 배수가 이 값 미만이면 0으로 취급한다.</summary>
        public const float SPEED_EPSILON = 1e-4f;

        // 소비처: 갈래 부여 로직 구현 시.
        private readonly Dictionary<int, List<StatusRecord>> byEnemy =
            new Dictionary<int, List<StatusRecord>>();
        private readonly List<int> emptyEnemyIds = new List<int>();

        public static event Action<int, StatusKind, StatusCategory> OnStatusApplied;
        public static event Action<int, StatusKind> OnStatusExpired;

        public void ApplyStatus(
            int enemyId,
            StatusKind kind,
            float magnitude,
            float duration,
            StatusCategory category,
            int sourceId)
        {
            if (duration <= 0f || kind == StatusKind.None)
            {
                return;
            }

            if (kind == StatusKind.Slow)
            {
                magnitude = Mathf.Clamp(magnitude, 0f, 0.99f);
            }
            else if (kind == StatusKind.Stop)
            {
                magnitude = 0f;
            }

            if (!byEnemy.TryGetValue(enemyId, out var records))
            {
                records = new List<StatusRecord>(4);
                byEnemy.Add(enemyId, records);
            }

            var key = new StatusKey(enemyId, kind, category, sourceId);
            for (var i = 0; i < records.Count; i++)
            {
                if (!records[i].Key.Equals(key))
                {
                    continue;
                }

                var refreshed = records[i];
                refreshed.Entry.Magnitude = magnitude;
                refreshed.Entry.Remaining = duration;
                records[i] = refreshed;
                return;
            }

            records.Add(new StatusRecord(key, new StatusEntry(magnitude, duration)));
            OnStatusApplied?.Invoke(enemyId, kind, category);
        }

        public void PurgeEnemy(int enemyId)
        {
            byEnemy.Remove(enemyId);
        }

        public void PurgeAll()
        {
            byEnemy.Clear();
            emptyEnemyIds.Clear();
        }

        public float GetSpeedMultiplier(int enemyId)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records))
            {
                return 1f;
            }

            var branchSlow = 0f;
            var augmentSlow = 0f;
            for (var i = 0; i < records.Count; i++)
            {
                var record = records[i];
                if (record.Key.Kind == StatusKind.Stop)
                {
                    return 0f;
                }

                if (record.Key.Kind != StatusKind.Slow)
                {
                    continue;
                }

                // TODO(OQ1): #29 E23 타워 내 곱셈 분기.
                // design/gdd/적-상태이상-시스템.md F6 판정 후 결정.
                if (record.Key.Category == StatusCategory.Branch)
                {
                    branchSlow = Mathf.Max(branchSlow, record.Entry.Magnitude);
                }
                else
                {
                    augmentSlow = Mathf.Max(augmentSlow, record.Entry.Magnitude);
                }
            }

            var multiplier = (1f - branchSlow) * (1f - augmentSlow);
            return multiplier < SPEED_EPSILON ? 0f : multiplier;
        }

        public float GetDisplacement(int enemyId)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records))
            {
                return 0f;
            }

            var displacement = 0f;
            for (var i = 0; i < records.Count; i++)
            {
                if (records[i].Key.Kind == StatusKind.Displace)
                {
                    displacement += records[i].Entry.Magnitude;
                }
            }

            return displacement;
        }

        public float GetDotDamagePerSecond(int enemyId)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records))
            {
                return 0f;
            }

            var damagePerSecond = 0f;
            for (var i = 0; i < records.Count; i++)
            {
                if (records[i].Key.Kind == StatusKind.Dot)
                {
                    damagePerSecond = Mathf.Max(damagePerSecond, records[i].Entry.Magnitude);
                }
            }

            return damagePerSecond;
        }

        public bool HasSource(int enemyId, int sourceId)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records)) return false;
            foreach (var record in records) if (record.Key.SourceId == sourceId) return true;
            return false;
        }

        public bool HasStopSource(int enemyId, int sourceId, bool except = false)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records)) return false;
            foreach (var record in records)
                if (record.Key.Kind == StatusKind.Stop && (except ? record.Key.SourceId != sourceId : record.Key.SourceId == sourceId)) return true;
            return false;
        }

        public StatusKind GetActiveKinds(int enemyId)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records))
            {
                return StatusKind.None;
            }

            var activeKinds = StatusKind.None;
            for (var i = 0; i < records.Count; i++)
            {
                activeKinds |= records[i].Key.Kind;
            }

            return activeKinds;
        }

        public float GetRemaining(int enemyId, StatusKind kind)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records)) return 0f;
            var remaining = 0f;
            foreach (var record in records) if (record.Key.Kind == kind) remaining = Mathf.Max(remaining, record.Entry.Remaining);
            return remaining;
        }

        public float GetStopRemaining(int enemyId, int sourceId, bool except = false)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records)) return 0f;
            var remaining = 0f;
            foreach (var record in records)
                if (record.Key.Kind == StatusKind.Stop && (except ? record.Key.SourceId != sourceId : record.Key.SourceId == sourceId))
                    remaining = Mathf.Max(remaining, record.Entry.Remaining);
            return remaining;
        }

        public float GetCategoryMagnitude(int enemyId, StatusKind kind, StatusCategory category)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records)) return 0f;
            var magnitude = 0f;
            foreach (var record in records)
                if (record.Key.Kind == kind && record.Key.Category == category)
                    magnitude = kind == StatusKind.Displace || kind == StatusKind.Dot ? magnitude + record.Entry.Magnitude : Mathf.Max(magnitude, record.Entry.Magnitude);
            return magnitude;
        }

        public float GetCategoryRemaining(int enemyId, StatusKind kind, StatusCategory category, int sourceId = -1, bool except = false)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records)) return 0f;
            var remaining = 0f;
            foreach (var record in records)
                if (record.Key.Kind == kind && record.Key.Category == category && (sourceId < 0 || (except ? record.Key.SourceId != sourceId : record.Key.SourceId == sourceId)))
                    remaining = Mathf.Max(remaining, record.Entry.Remaining);
            return remaining;
        }

        public float GetSlowReduction(int enemyId)
        {
            if (!byEnemy.TryGetValue(enemyId, out var records)) return 0f;
            var branch = 0f; var augment = 0f;
            foreach (var record in records)
                if (record.Key.Kind == StatusKind.Slow)
                {
                    if (record.Key.Category == StatusCategory.Branch) branch = Mathf.Max(branch, record.Entry.Magnitude);
                    else augment = Mathf.Max(augment, record.Entry.Magnitude);
                }
            return 1f - (1f - branch) * (1f - augment);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || byEnemy.Count == 0)
            {
                return;
            }

            emptyEnemyIds.Clear();
            foreach (var pair in byEnemy)
            {
                var records = pair.Value;
                for (var i = records.Count - 1; i >= 0; i--)
                {
                    var record = records[i];
                    record.Entry.Remaining -= deltaTime;
                    if (record.Entry.Remaining > 0f)
                    {
                        records[i] = record;
                        continue;
                    }

                    var expiredKind = record.Key.Kind;
                    records.RemoveAt(i);
                    if (!ContainsKind(records, expiredKind))
                    {
                        OnStatusExpired?.Invoke(pair.Key, expiredKind);
                    }
                }

                if (records.Count == 0)
                {
                    emptyEnemyIds.Add(pair.Key);
                }
            }

            for (var i = 0; i < emptyEnemyIds.Count; i++)
            {
                byEnemy.Remove(emptyEnemyIds[i]);
            }
        }

        private static bool ContainsKind(List<StatusRecord> records, StatusKind kind)
        {
            for (var i = 0; i < records.Count; i++)
            {
                if (records[i].Key.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        private readonly struct StatusKey : IEquatable<StatusKey>
        {
            public StatusKey(int enemyId, StatusKind kind, StatusCategory category, int sourceId)
            {
                EnemyId = enemyId;
                Kind = kind;
                Category = category;
                SourceId = sourceId;
            }

            public int EnemyId { get; }
            public StatusKind Kind { get; }
            public StatusCategory Category { get; }
            public int SourceId { get; }

            public bool Equals(StatusKey other)
            {
                return EnemyId == other.EnemyId
                       && Kind == other.Kind
                       && Category == other.Category
                       && SourceId == other.SourceId;
            }

            public override bool Equals(object obj)
            {
                return obj is StatusKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    var hashCode = EnemyId;
                    hashCode = (hashCode * 397) ^ (int)Kind;
                    hashCode = (hashCode * 397) ^ (int)Category;
                    hashCode = (hashCode * 397) ^ SourceId;
                    return hashCode;
                }
            }
        }

        private sealed class StatusEntry
        {
            public StatusEntry(float magnitude, float remaining)
            {
                Magnitude = magnitude;
                Remaining = remaining;
            }

            public float Magnitude;
            public float Remaining;
        }

        private struct StatusRecord
        {
            public StatusRecord(StatusKey key, StatusEntry entry)
            {
                Key = key;
                Entry = entry;
            }

            public StatusKey Key;
            public StatusEntry Entry;
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnStatusApplied = null;
            OnStatusExpired = null;
        }
    }
}
