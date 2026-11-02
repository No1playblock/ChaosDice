using UnityEngine;

namespace ChaosDice
{
    public enum CueKind
    {
        None = 0,
        TowerFire,
        PierceHit,
        FieldDeploy,
        EnemyKill,
        WaveStart,
        WaveClear,
        BossSpawn,
        LeakDamage,
        BaseDestroyed,
        GachaRoll,
        TowerSpawn,
        TowerUpgrade,
        BranchPick,
        DiceRoll,
        DiceHold,
        DiceLand,
        UltimateReady,
        UltimateActivate,
        DraftOpen,
        RuleSelect,
        UiTap,              // 21
        TowerCrit,          // 22
        HandResolve,        // 23
        BetTick,            // 24
        BetConfirm,         // 25
        DiceReroll,         // 26
        GambleLocked,       // 27
        PayoutTick,         // 28
        SpikeWarn,          // 29
        DangerState,        // 30
        FieldLoopState,     // 31
        GoldBurst,          // 32
        RuleClaim,          // 33
        RuleTrigger,        // 34
        RuleTel,            // 35
        UiReject,           // 36
        BellGain            // 37
    }

    public readonly struct GameCueSignal
    {
        public CueKind Kind { get; }
        public Vector2 WorldPos { get; }
        public float Magnitude { get; }
        public int Variant { get; }
        public System.Numerics.BigInteger WaveNumber { get; }

        public GameCueSignal(CueKind kind, Vector2 worldPos, float magnitude, int variant)
        {
            Kind = kind;
            WorldPos = worldPos;
            Magnitude = magnitude;
            Variant = variant;
            WaveNumber = variant;
        }
        public GameCueSignal(CueKind kind, Vector2 worldPos, System.Numerics.BigInteger waveNumber)
        { Kind = kind; WorldPos = worldPos; Magnitude = 1f; WaveNumber = waveNumber;
          Variant = waveNumber >= int.MinValue && waveNumber <= int.MaxValue ? (int)waveNumber : 0; }
    }

    public delegate void GameCueHandler(in GameCueSignal signal);

    public static class GameCueBus
    {
        public static event GameCueHandler OnGameCue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnGameCue = null;
        }

        public static void Emit(CueKind kind, Vector2 worldPos, float magnitude = 1f, int variant = 0)
        {
            if (kind == CueKind.None)
            {
                return;
            }

            var signal = new GameCueSignal(kind, worldPos, magnitude, variant);
            OnGameCue?.Invoke(in signal);
        }
        public static void EmitWave(CueKind kind, Vector2 worldPos, System.Numerics.BigInteger waveNumber)
        {
            var signal = new GameCueSignal(kind, worldPos, waveNumber);
            OnGameCue?.Invoke(in signal);
        }
    }
}
