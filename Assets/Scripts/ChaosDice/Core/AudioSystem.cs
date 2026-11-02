using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Pool;

namespace ChaosDice
{
    public enum BgmTrack
    {
        None = 0,
        Lobby,
        Prep,
        Combat,
        GameOver
    }

    [DisallowMultipleComponent]
    public sealed class AudioSystem : MonoBehaviour
    {
        private const string BgmVolumeParameter = "BGMVolume";
        private const string SfxVolumeParameter = "SFXVolume";
        private const float MinVolumeDb = -80f;
        private const float LogEpsilon = 0.0001f;
        private const float CrossfadeDuration = 1f;
        internal const float FieldLoopBase = 0.25f;
        internal const float FieldLoopStep = 0.35f;
        internal const float FieldLoopMax = 0.80f;
        internal const float FieldLoopFade = 0.30f;
        private const float BossLayerFadeDuration = 1f;
        private const float DuckAttack = 0.08f;
        private const float DuckRelease = 0.35f;
        private const int PitchPoolSize = 20; // ADR-0010 D2, 2026-07-20 재산정

        private static readonly int[] UnityPriorities = { 128, 0, 32, 64, 128, 200 };
        // 정산 큐는 세기를 싣지 않는다. 카탈로그 Volume이 유일한 음량 축이다.
        internal const float HandResolveMagnitude = 1f;

        [SerializeField] private AudioSystemSettings settings;

        private readonly float[] lastPlayTimes = new float[(int)ThrottleGroup.UI + 1];
        private readonly int[] suppressedCounts = new int[(int)ThrottleGroup.UI + 1];
        private readonly List<AudioSource> activePitchedSources = new List<AudioSource>(PitchPoolSize);
        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private AudioSource bossLayerSource;
        private AudioSource fieldLoopSource;
        private AudioSource dangerLoopSource;
        private AudioSource activeBgmSource;
        private ObjectPool<AudioSource> pitchedSourcePool;
        private Coroutine crossfadeRoutine;
        private Coroutine bossLayerRoutine;
        private BgmTrack currentTrack;
        private float fieldLoopTargetVolume;
        private float dangerLoopTargetVolume;
        private bool dangerActive;
        private const float RuleClaimDelay = 0.45f;

        public BgmTrack CurrentTrack => currentTrack;
        public bool IsBossLayerActive { get; private set; }
        public int ActivePitchedSourceCount => activePitchedSources.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<AudioSystem>() != null)
            {
                return;
            }

            var loadedSettings = Resources.Load<AudioSystemSettings>("Audio/AudioSystemSettings");
            if (loadedSettings == null)
            {
                return;
            }

            var audioObject = new GameObject("AudioSystem");
            audioObject.SetActive(false);
            DontDestroyOnLoad(audioObject);
            var audioSystem = audioObject.AddComponent<AudioSystem>();
            audioSystem.Configure(loadedSettings);
            audioObject.SetActive(true);
        }

        private void Awake()
        {
            Initialize();
        }

        private void Start()
        {
            ApplySavedMixerVolumes();
            var manager = FindFirstObjectByType<GameLoopManager>();
            HandleStateChanged(manager != null ? manager.State : GameState.CommanderSelect);
        }

        public void Configure(AudioSystemSettings value)
        {
            settings = value;
            Initialize();
        }

        private void Initialize()
                {
                    if (bgmSourceA != null &&
                        bgmSourceB != null &&
                        bossLayerSource != null &&
                        fieldLoopSource != null &&
                        dangerLoopSource != null &&
                        pitchedSourcePool != null)
                    {
                        return;
                    }

                    for (var i = 0; i < lastPlayTimes.Length; i++)
                    {
                        lastPlayTimes[i] = float.NegativeInfinity;
                    }

                    if (bgmSourceA == null)
                    {
                        bgmSourceA = CreateSource("BGM_A", true, settings != null ? settings.BgmOutput : null, 0);
                    }

                    if (bgmSourceB == null)
                    {
                        bgmSourceB = CreateSource("BGM_B", true, settings != null ? settings.BgmOutput : null, 0);
                    }

                    if (bossLayerSource == null)
                    {
                        bossLayerSource = CreateSource("BGM_BossLayer", true, settings != null ? settings.BgmOutput : null, 0);
                    }
                    if (fieldLoopSource == null)
                    {
                        fieldLoopSource = CreateSource("SFX_FieldLoop", true, settings != null ? settings.SfxOutput : null, 128);
                    }

                    if (dangerLoopSource == null)
                    {
                        dangerLoopSource = CreateSource("SFX_DangerLoop", true, settings != null ? settings.SfxOutput : null, 0);
                    }

                    if (pitchedSourcePool == null)
                    {
                        pitchedSourcePool = new ObjectPool<AudioSource>(
                            CreatePitchedSource,
                            source => source.gameObject.SetActive(true),
                            ReleasePitchedSource,
                            source => Destroy(source.gameObject),
                            false,
                            PitchPoolSize,
                            PitchPoolSize);
                    }
                }

        private void ApplySavedMixerVolumes()
        {
            // AudioMixer.SetFloat can behave unexpectedly before Start because the
            // mixer may not be initialized yet. Apply saved values immediately
            // before the initial track is requested instead of during Awake.
            SetBgmVolume(SaveManager.LoadBgmVolume());
            SetSfxVolume(SaveManager.LoadSfxVolume());
        }

        private void OnEnable()
        {
            GameCueBus.OnGameCue += HandleGameCue;
            RuleEffectDispatcher.OnRuleTel += HandleRuleTel;
            GameLoopManager.OnStateChanged += HandleStateChanged;
            YahtzeeGambleSystem.OnGambleResolved += HandleGambleResolved;
        }

        private void OnDisable()
        {
            GameCueBus.OnGameCue -= HandleGameCue;
            RuleEffectDispatcher.OnRuleTel -= HandleRuleTel;
            GameLoopManager.OnStateChanged -= HandleStateChanged;
            YahtzeeGambleSystem.OnGambleResolved -= HandleGambleResolved;
            StopAllCoroutines();
            crossfadeRoutine = null;
            bossLayerRoutine = null;
            StopAllSources();
        }

        private void OnDestroy()
        {
            pitchedSourcePool?.Clear();
        }

        private void Update()
        {
            UpdateFieldLoopVolume(Time.unscaledDeltaTime);
            UpdateDangerLoopVolume(Time.unscaledDeltaTime);
            for (var i = activePitchedSources.Count - 1; i >= 0; i--)
            {
                var source = activePitchedSources[i];
                if (source == null || !source.isPlaying)
                {
                    activePitchedSources.RemoveAt(i);
                    if (source != null)
                    {
                        pitchedSourcePool.Release(source);
                    }
                }
            }
        }

        public void SetBgmVolume(float linear)
        {
            var baseGain = settings != null ? settings.BgmBaseGain : 1f;
            SetMixerVolume(BgmVolumeParameter, linear * Mathf.Clamp01(baseGain));
        }

        public void SetSfxVolume(float linear)
        {
            SetMixerVolume(SfxVolumeParameter, linear);
        }

        public bool PassThrottle(ThrottleGroup group, float now)
        {
            if (group == ThrottleGroup.None)
            {
                return true;
            }

            var index = (int)group;
            if (index <= 0 || index >= lastPlayTimes.Length)
            {
                return true;
            }

            var cooldown = settings != null && settings.ThrottleTable != null
                ? settings.ThrottleTable.GetCooldown(group)
                : 0f;
            if (now - lastPlayTimes[index] < cooldown)
            {
                suppressedCounts[index]++;
                return false;
            }

            lastPlayTimes[index] = now;
            return true;
        }

        public int GetSuppressedCount(ThrottleGroup group)
        {
            var index = (int)group;
            return index >= 0 && index < suppressedCounts.Length ? suppressedCounts[index] : 0;
        }

        public void RequestTrack(BgmTrack track, bool immediate = false)
        {
            Initialize();
            if (track == BgmTrack.None || track == currentTrack)
            {
                return;
            }

            currentTrack = track;
            var clip = GetTrackClip(track);
            if (clip == null)
            {
                Debug.Log($"[AudioSystem] BGM transition -> {track} (silent: clip unassigned)");
                return;
            }

            if (crossfadeRoutine != null)
            {
                StopCoroutine(crossfadeRoutine);
                crossfadeRoutine = null;
            }

            var from = SelectLouderBgmSource();
            var to = from == bgmSourceA ? bgmSourceB : bgmSourceA;
            if (immediate || from == null || !from.isPlaying)
            {
                if (from != null) from.Stop();
                to.clip = clip;
                to.volume = 1f;
                to.Play();
                activeBgmSource = to;
                return;
            }

            to.clip = clip;
            to.volume = 0f;
            to.Play();
            crossfadeRoutine = StartCoroutine(CrossfadeMusic(from, to));
        }

        private void HandleGameCue(in GameCueSignal signal)
        {
            // Branch selection also emits TowerUpgrade; it has one audible result.
            if (signal.Kind == CueKind.BranchPick) return;
            if (signal.Kind == CueKind.RuleClaim)
            {
                StartCoroutine(PlayRuleClaimAfterSelection());
                return;
            }
            if (signal.Kind == CueKind.DangerState)
            {
                HandleDangerState(signal.Variant);
                return;
            }

            if (signal.Kind == CueKind.FieldLoopState)
            {
                HandleFieldLoopState(signal.Variant);
                return;
            }

            if (signal.Kind == CueKind.BossSpawn)
            {
                SetBossLayer(true);
            }
            else if (signal.Kind == CueKind.WaveClear)
            {
                SetBossLayer(false);
            }

            AudioCueEntry entry;
            if (settings == null || settings.CueCatalog == null || !settings.CueCatalog.TryGet(signal.Kind, signal.Variant, out entry))
            {
                return;
            }

            var magnitude = signal.Kind switch
            {
                CueKind.RuleTel => GetRuleTelVolume(signal.Magnitude),
                CueKind.LeakDamage => GetLeakVolume(signal.Magnitude),
                _ => signal.Magnitude
            };
            PlayEntry(in entry, magnitude);
        }

        private void HandleRuleTel(RuleTelSignal signal)
        {
            var variant = GetRuleTelVariant(signal.Kind);
            if (variant < 0)
            {
                return;
            }

            GameCueBus.Emit(
                CueKind.RuleTel,
                Vector2.zero,
                magnitude: signal.Magnitude,
                variant: variant);
        }

        internal static int GetRuleTelVariant(TelKind kind)
        {
            switch (kind)
            {
                case TelKind.Strike:
                case TelKind.Burst:
                case TelKind.Status: return 0;
                case TelKind.Gold:
                case TelKind.Payout:
                case TelKind.Spawn: return 1;
                case TelKind.Chain:
                case TelKind.Empower:
                case TelKind.Guard: return 2;
                default: return -1;
            }
        }

        private IEnumerator PlayRuleClaimAfterSelection()
        {
            // Tier selection lasts up to 0.42s; claim plays at profile absorption.
            yield return new WaitForSecondsRealtime(RuleClaimDelay);
            if (settings != null && settings.CueCatalog != null &&
                settings.CueCatalog.TryGet(CueKind.RuleClaim, 0, out var entry))
            {
                PlayEntry(in entry, 1f);
            }
        }

        internal static float GetRuleTelVolume(float magnitude)
        {
            return Mathf.Clamp01(0.35f + 0.12f * magnitude);
        }

        /// <summary>
        /// LeakDamage는 magnitude로 "잃은 베이스 HP 비율"(Grunt 0.01 ~ Boss 0.05)을 보낸다.
        /// 그대로 볼륨에 곱하면 들리지 않으므로 가청 대역으로 사상한다.
        /// 피해가 클수록 크게 들리는 순서는 보존한다.
        /// </summary>
        internal static float GetLeakVolume(float hpFraction)
        {
            return Mathf.Clamp01(0.75f + 5f * Mathf.Clamp(hpFraction, 0f, 0.05f));
        }


        private void HandleGambleResolved(YahtzeeRank rank, System.Numerics.BigInteger stake, System.Numerics.BigInteger payout, bool isLive)
        {
            if (GameLoopManager.IsOpenGambleResolutionInProgress) return;
            if (rank != YahtzeeRank.Yahtzee)
            {
                GameCueBus.Emit(CueKind.HandResolve, Vector2.zero, magnitude: HandResolveMagnitude, variant: (int)rank);
                return;
            }

            if (settings == null || settings.YahtzeeFanfare == null)
            {
                return;
            }

            settings.SnapshotDucked?.TransitionTo(DuckAttack);
            PlayClip(settings.YahtzeeFanfare, ThrottleGroup.None, 1f, 1f, 0);
            StartCoroutine(RestoreDuckAfter(settings.YahtzeeFanfare.length));
        }

        private void HandleStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.CommanderSelect:
                    RequestTrack(BgmTrack.Lobby);
                    break;
                case GameState.PrepPhase:
                    RequestTrack(BgmTrack.Prep);
                    break;
                case GameState.WaveCombat:
                    RequestTrack(BgmTrack.Combat);
                    break;
                case GameState.GameOver:
                    HandleDangerState(0);
                    HandleFieldLoopState(0);
                    SetBossLayer(false, true);
                    RequestTrack(BgmTrack.GameOver);
                    break;
                case GameState.RuleDraft:
                    break;
            }
        }

        private void PlayEntry(in AudioCueEntry entry, float magnitude)
        {
            if (entry.Clip == null)
            {
                return;
            }

            var pitchMin = entry.PitchMin > 0f ? entry.PitchMin : 1f;
            var pitchMax = entry.PitchMax > 0f ? entry.PitchMax : pitchMin;
            var pitch = Mathf.Approximately(pitchMin, pitchMax) ? pitchMin : Random.Range(Mathf.Min(pitchMin, pitchMax), Mathf.Max(pitchMin, pitchMax));
            var volume = Mathf.Clamp01((entry.Volume > 0f ? entry.Volume : 1f) * Mathf.Max(0f, magnitude));
            PlayClip(entry.Clip, entry.ThrottleGroup, volume, pitch, PriorityToUnity(entry.Priority));
        }

        private void PlayClip(AudioClip clip, ThrottleGroup group, float volume, float pitch, int priority)
        {
            if (clip == null || (settings != null && settings.IsSfxClipMuted(clip)))
            {
                return;
            }

            Initialize();
            if (pitchedSourcePool == null || !PassThrottle(group, Time.unscaledTime))
            {
                return;
            }

            var source = pitchedSourcePool.Get();
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.priority = priority;
            source.Play();
            activePitchedSources.Add(source);
        }

        private IEnumerator CrossfadeMusic(AudioSource from, AudioSource to)
        {
            var elapsed = 0f;
            var fromStart = from.volume;
            var toStart = to.volume;
            while (elapsed < CrossfadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / CrossfadeDuration);
                from.volume = Mathf.Lerp(fromStart, 0f, t);
                to.volume = Mathf.Lerp(toStart, 1f, t);
                yield return null;
            }

            from.Stop();
            from.clip = null;
            from.volume = 0f;
            to.volume = 1f;
            activeBgmSource = to;
            crossfadeRoutine = null;
        }

        private void SetBossLayer(bool active, bool immediate = false)
        {
            Initialize();
            IsBossLayerActive = active;
            if (bossLayerRoutine != null)
            {
                StopCoroutine(bossLayerRoutine);
                bossLayerRoutine = null;
            }

            if (!active && immediate)
            {
                bossLayerSource.Stop();
                bossLayerSource.volume = 0f;
                return;
            }

            if (active && settings != null && settings.BgmBossLayer != null && !bossLayerSource.isPlaying)
            {
                bossLayerSource.clip = settings.BgmBossLayer;
                bossLayerSource.volume = 0f;
                bossLayerSource.Play();
            }

            if (bossLayerSource.isPlaying)
            {
                bossLayerRoutine = StartCoroutine(FadeBossLayer(active ? 1f : 0f));
            }
            else
            {
                Debug.Log($"[AudioSystem] Boss layer {(active ? "on" : "off")} (silent: clip unassigned)");
            }
        }

        private IEnumerator FadeBossLayer(float target)
        {
            var start = bossLayerSource.volume;
            var elapsed = 0f;
            while (elapsed < BossLayerFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                bossLayerSource.volume = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / BossLayerFadeDuration));
                yield return null;
            }

            bossLayerSource.volume = target;
            if (target <= 0f)
            {
                bossLayerSource.Stop();
            }
            bossLayerRoutine = null;
        }

        private IEnumerator RestoreDuckAfter(float seconds)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            settings.SnapshotNormal?.TransitionTo(DuckRelease);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                if (crossfadeRoutine != null) StopCoroutine(crossfadeRoutine);
                if (bossLayerRoutine != null) StopCoroutine(bossLayerRoutine);
                crossfadeRoutine = null;
                bossLayerRoutine = null;
                PauseAllSources();
                return;
            }

            if (activeBgmSource != null && activeBgmSource.clip != null)
            {
                activeBgmSource.volume = 1f;
                activeBgmSource.UnPause();
            }
        }

        private void SetMixerVolume(string parameter, float linear)
        {
            if (settings == null || settings.Mixer == null)
            {
                return;
            }

            var clamped = Mathf.Clamp01(linear);
            var db = clamped > LogEpsilon ? Mathf.Log10(clamped) * 20f : MinVolumeDb;
            settings.Mixer.SetFloat(parameter, Mathf.Max(db, MinVolumeDb));
        }

        private AudioClip GetTrackClip(BgmTrack track)
        {
            if (settings == null) return null;
            switch (track)
            {
                case BgmTrack.Lobby: return settings.BgmLobby;
                case BgmTrack.Prep: return settings.BgmPrep;
                case BgmTrack.Combat: return settings.BgmCombat;
                case BgmTrack.GameOver: return settings.BgmGameOver;
                default: return null;
            }
        }

        private AudioSource SelectLouderBgmSource()
        {
            if (bgmSourceA.isPlaying && bgmSourceB.isPlaying)
            {
                return bgmSourceA.volume >= bgmSourceB.volume ? bgmSourceA : bgmSourceB;
            }
            if (bgmSourceA.isPlaying) return bgmSourceA;
            if (bgmSourceB.isPlaying) return bgmSourceB;
            return activeBgmSource;
        }

        private AudioSource CreateSource(string sourceName, bool loop, AudioMixerGroup output, int priority)
        {
            var sourceObject = new GameObject(sourceName);
            sourceObject.transform.SetParent(transform, false);
            var source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = output;
            source.priority = priority;
            return source;
        }

        private AudioSource CreatePitchedSource()
        {
            return CreateSource("SFX_Pitched", false, settings != null ? settings.SfxOutput : null, 128);
        }

        private static void ReleasePitchedSource(AudioSource source)
        {
            source.Stop();
            source.clip = null;
            source.volume = 1f;
            source.pitch = 1f;
            source.priority = 128;
            source.gameObject.SetActive(false);
        }

        private static int PriorityToUnity(int priority)
        {
            var index = Mathf.Clamp(priority, 1, 5);
            return UnityPriorities[index];
        }

        private void PauseAllSources()
        {
            bgmSourceA?.Pause();
            bgmSourceB?.Pause();
            bossLayerSource?.Pause();
            fieldLoopSource?.Pause();
            dangerLoopSource?.Pause();
            for (var i = 0; i < activePitchedSources.Count; i++) activePitchedSources[i]?.Pause();
        }

        private void StopAllSources()
        {
            dangerActive = false;
            dangerLoopTargetVolume = 0f;
            fieldLoopTargetVolume = 0f;
            bgmSourceA?.Stop();
            bgmSourceB?.Stop();
            bossLayerSource?.Stop();
            fieldLoopSource?.Stop();
            dangerLoopSource?.Stop();
            for (var i = activePitchedSources.Count - 1; i >= 0; i--)
            {
                var source = activePitchedSources[i];
                if (source != null) pitchedSourcePool?.Release(source);
            }
            activePitchedSources.Clear();
        }

        private void HandleDangerState(int variant)
        {
            Initialize();
            if (variant > 0)
            {
                if (dangerActive) return;
                if (settings == null)
                {
                    return;
                }

                dangerActive = true;
                PlayClip(settings.DangerEnter, ThrottleGroup.None, 1f, 1f, 0);
                if (settings.DangerLoop == null || settings.IsSfxClipMuted(settings.DangerLoop))
                {
                    return;
                }

                if (dangerLoopSource.clip != settings.DangerLoop)
                {
                    dangerLoopSource.clip = settings.DangerLoop;
                }
                dangerLoopTargetVolume = 1f;
                if (!dangerLoopSource.isPlaying)
                {
                    dangerLoopSource.volume = 0f;
                    dangerLoopSource.Play();
                }
                return;
            }

            dangerActive = false;
            dangerLoopTargetVolume = 0f;
        }

        private void UpdateDangerLoopVolume(float deltaTime)
        {
            if (dangerLoopSource == null || !dangerLoopSource.isPlaying) return;
            dangerLoopSource.volume = Mathf.MoveTowards(dangerLoopSource.volume,
                dangerLoopTargetVolume, Mathf.Max(0f, deltaTime) / FieldLoopFade);
            if (dangerLoopTargetVolume <= 0f && dangerLoopSource.volume <= 0f)
                dangerLoopSource.Stop();
        }

        private void HandleFieldLoopState(int activeFieldCount)
        {
            Initialize();
            fieldLoopTargetVolume = GetFieldLoopVolume(activeFieldCount);
            if (fieldLoopTargetVolume <= 0f || settings == null || settings.FieldLoop == null || settings.IsSfxClipMuted(settings.FieldLoop))
            {
                return;
            }

            if (fieldLoopSource.clip != settings.FieldLoop)
            {
                fieldLoopSource.clip = settings.FieldLoop;
            }
            if (!fieldLoopSource.isPlaying)
            {
                fieldLoopSource.volume = 0f;
                fieldLoopSource.Play();
            }
        }

        private void UpdateFieldLoopVolume(float deltaTime)
        {
            if (fieldLoopSource == null || !fieldLoopSource.isPlaying)
            {
                return;
            }

            fieldLoopSource.volume = Mathf.MoveTowards(
                fieldLoopSource.volume,
                fieldLoopTargetVolume,
                Mathf.Max(0f, deltaTime) / FieldLoopFade);
            if (fieldLoopTargetVolume <= 0f && fieldLoopSource.volume <= 0f)
            {
                fieldLoopSource.Stop();
            }
        }

        internal static float GetFieldLoopVolume(int activeFieldCount)
        {
            if (activeFieldCount <= 0)
            {
                return 0f;
            }

            var volume = FieldLoopBase *
                         (1f + Mathf.Log(activeFieldCount + 1f, 2f) * FieldLoopStep);
            return Mathf.Min(volume, FieldLoopMax);
        }
}
}
