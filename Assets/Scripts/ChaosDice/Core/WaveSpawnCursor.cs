using System;

namespace ChaosDice
{
    /// <summary>Resumes the original interleave one spawn at a time, including float ties.</summary>
    public sealed class WaveSpawnCursor
    {
        private readonly WavePlan plan;
        private readonly System.Numerics.BigInteger[] placed;
        private System.Numerics.BigInteger mobPosition;
        private bool bossReturned;
        public System.Numerics.BigInteger Position { get; private set; }
        public bool IsComplete => Position == plan.Count;

        internal WaveSpawnCursor(WavePlan plan)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
            placed = new System.Numerics.BigInteger[plan.TypeCount];
        }

        public bool TryNext(out EnemyDefinition enemy)
        {
            enemy = null;
            if (IsComplete) return false;
            if (!bossReturned && plan.Boss != null)
            {
                bossReturned = true; Position++; enemy = plan.Boss; return true;
            }
            int selected = -1;
            float selectedDeficit = float.NegativeInfinity;
            System.Numerics.BigInteger wideDeficit = 0;
            bool legacy = plan.MobCount <= int.MaxValue;
            for (int i = 0; i < placed.Length; i++)
            {
                if (placed[i] >= plan.CountAt(i)) continue;
                // Keep operand types/order and strict > identical to the former queue builder.
                if (legacy)
                {
                    float deficit = ((int)mobPosition + 1f) * (int)plan.CountAt(i) / (int)plan.MobCount - (int)placed[i];
                    if (deficit > selectedDeficit) { selected = i; selectedDeficit = deficit; }
                }
                else
                {
                    var deficit = (mobPosition + 1) * plan.CountAt(i) - placed[i] * plan.MobCount;
                    if (selected < 0 || deficit > wideDeficit) { selected = i; wideDeficit = deficit; }
                }
            }
            if (selected < 0) throw new InvalidOperationException("Wave composition did not provide the next spawn.");
            enemy = plan.TypeAt(selected); placed[selected]++; mobPosition++; Position++; return true;
        }

        public void Complete() { Position = plan.Count; mobPosition = plan.MobCount; bossReturned = true; }
    }
}
