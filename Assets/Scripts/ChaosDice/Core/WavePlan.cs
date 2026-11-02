using System;
using System.Collections;
using System.Collections.Generic;

namespace ChaosDice
{
    /// <summary>Compact immutable wave composition; never allocates one slot per spawn.</summary>
    public sealed class WavePlan : IEnumerable<EnemyDefinition>
    {
        private readonly EnemyDefinition[] types;
        private readonly System.Numerics.BigInteger[] counts;
        internal readonly EnemyDefinition Boss;
        internal int TypeCount => types.Length;
        internal EnemyDefinition TypeAt(int index) => types[index];
        internal System.Numerics.BigInteger CountAt(int index) => counts[index];
        public System.Numerics.BigInteger MobCount { get; }
        public System.Numerics.BigInteger Count { get; }
        public static readonly WavePlan Empty = new WavePlan(Array.Empty<EnemyDefinition>(), Array.Empty<System.Numerics.BigInteger>());

        public WavePlan(EnemyDefinition[] types, int[] counts, EnemyDefinition boss = null)
            : this(types, ConvertCounts(counts), boss) { }

        private static System.Numerics.BigInteger[] ConvertCounts(int[] counts)
        {
            if (counts == null) throw new ArgumentNullException(nameof(counts));
            var converted = new System.Numerics.BigInteger[counts.Length];
            for (int i = 0; i < counts.Length; i++) converted[i] = counts[i];
            return converted;
        }
        public WavePlan(EnemyDefinition[] types, System.Numerics.BigInteger[] counts, EnemyDefinition boss = null)
        {
            if (types == null || counts == null || types.Length != counts.Length)
                throw new ArgumentException("Wave archetypes and counts must match.");
            this.types = (EnemyDefinition[])types.Clone();
            this.counts = (System.Numerics.BigInteger[])counts.Clone();
            Boss = boss;
            System.Numerics.BigInteger total = 0;
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] < 0 || types[i] == null) throw new ArgumentException("Invalid wave composition.");
                total += counts[i];
            }
            MobCount = total;
            Count = total + (boss != null ? 1 : 0);
        }

        public WaveSpawnCursor CreateCursor() => new WaveSpawnCursor(this);
        public IEnumerator<EnemyDefinition> GetEnumerator()
        {
            var cursor = CreateCursor();
            while (cursor.TryNext(out var enemy)) yield return enemy;
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
