using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ChaosDice
{
    public enum ResultResource { Damage, Gold, Healing, BaseDamage, TowerCount }

    // Observation only: never changes a combat/economy result or rolls a probability.
    public readonly struct ResultContribution
    {
        public readonly ResultResource Resource;
        public readonly int TargetId;
        public readonly Vector2 Position;
        public readonly float Base;
        public readonly float Total;
        public readonly bool SplitKnown;
        public readonly int ImpactSequence;
        public readonly BigDyadic? ExactBase;
        public readonly BigDyadic? ExactTotal;
        public float Augment => Total - Base;
        public ResultContribution(ResultResource resource, int targetId, Vector2 position, float baseline, float total, bool splitKnown = true)
        { Resource = resource; TargetId = targetId; Position = position; Base = baseline; Total = total; SplitKnown = splitKnown; ExactBase = ExactTotal = null; ImpactSequence=0; }
        public ResultContribution(ResultResource resource, int targetId, Vector2 position, System.Numerics.BigInteger baseline, System.Numerics.BigInteger total, bool splitKnown = true)
            : this(resource, targetId, position, (BigDyadic)baseline, (BigDyadic)total, splitKnown) { }
        public ResultContribution(ResultResource resource, int targetId, Vector2 position, BigDyadic baseline, BigDyadic total, bool splitKnown = true, int impactSequence = 0)
        { Resource = resource; TargetId = targetId; Position = position; Base = baseline.ToSingle(); Total = total.ToSingle(); SplitKnown = splitKnown; ExactBase = baseline; ExactTotal = total; ImpactSequence=impactSequence; }
        public ResultContribution(ResultResource resource, int targetId, Vector2 position, long baseline, long total, bool splitKnown = true)
            : this(resource, targetId, position, (System.Numerics.BigInteger)baseline, (System.Numerics.BigInteger)total, splitKnown) { }

        public string Format(string baseColor = "FFF2B8", string suffix = "")
        {
            // Round the total first so the two displayed integers sum to the displayed result.
            var total = (ExactTotal ?? (BigDyadic)Total).RoundToEven();
            if (!SplitKnown) return "<color=#" + baseColor + ">" + total.ToString(CultureInfo.InvariantCulture) + "</color>" + suffix;
            var baseline = (ExactBase ?? (BigDyadic)Base).RoundToEven();
            var delta = total - baseline;
            var prefix = Resource == ResultResource.Damage ? "" : baseline >= 0 ? "+" : "";
            var text = "<color=#" + baseColor + ">" + prefix + baseline.ToString(CultureInfo.InvariantCulture) + "</color>";
            if (delta != 0) text += "  <color=#" + (delta > 0 ? "41D9A6" : "F27970") + ">" + (delta > 0 ? "+" : "") + delta.ToString(CultureInfo.InvariantCulture) + "</color>";
            return text + suffix;
        }
        public static ResultContribution Sum(in ResultContribution a, in ResultContribution b)
            => new ResultContribution(b.Resource, b.TargetId, b.Position,
                (a.ExactBase ?? (BigDyadic)a.Base) + (b.ExactBase ?? (BigDyadic)b.Base),
                (a.ExactTotal ?? (BigDyadic)a.Total) + (b.ExactTotal ?? (BigDyadic)b.Total), a.SplitKnown && b.SplitKnown, b.ImpactSequence);
    }

    public static class ResultFeedback
    {
        public static event Action<ResultContribution> Applied;
        public static void Publish(in ResultContribution result) => Applied?.Invoke(result);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Applied = null; }
    }

    public sealed class ContributionWindow
    {
        private struct Pending { public ResultContribution Value; public float Until; }
        private readonly Dictionary<long, Pending> pending = new Dictionary<long, Pending>();
        private readonly List<long> due = new List<long>();
        public const float Duration = 0.18f;
        public const float DamageDuration = 0f;
        public int Count => pending.Count;
        public void Add(in ResultContribution value, float now)
        {
            var key = ((long)value.Resource << 32) | (uint)value.TargetId;
            if (pending.TryGetValue(key, out var old))
                pending[key] = new Pending { Until = old.Until, Value = ResultContribution.Sum(old.Value, value) };
            else pending[key] = new Pending { Until = now + (value.Resource == ResultResource.Damage ? DamageDuration : Duration), Value = value };
        }
        public void Flush(float now, Action<ResultContribution> show)
        {
            due.Clear();
            foreach (var pair in pending) if (now >= pair.Value.Until) due.Add(pair.Key);
            foreach (var key in due) { var value = pending[key].Value; pending.Remove(key); show(value); }
        }
        public void Clear() => pending.Clear();
    }
}
