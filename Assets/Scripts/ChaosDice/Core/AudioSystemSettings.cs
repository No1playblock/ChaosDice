using UnityEngine;
using UnityEngine.Audio;

namespace ChaosDice
{
    [CreateAssetMenu(menuName = "Chaos Dice/Audio/System Settings", fileName = "AudioSystemSettings")]
    public sealed class AudioSystemSettings : ScriptableObject
    {
        public AudioMixer Mixer;
        public AudioMixerGroup BgmOutput;
        public AudioMixerGroup SfxOutput;
        public AudioMixerSnapshot SnapshotNormal;
        public AudioMixerSnapshot SnapshotDucked;
        public AudioCueCatalog CueCatalog;
        public SfxThrottleTable ThrottleTable;
        [Range(0f, 1f)] public float BgmBaseGain = 0.5f;
        public AudioClip BgmLobby;
        public AudioClip BgmPrep;
        public AudioClip BgmCombat;
        public AudioClip BgmGameOver;
        public AudioClip BgmBossLayer;
        public AudioClip YahtzeeFanfare;
        public AudioClip FieldLoop;
        public AudioClip DangerEnter;
        public AudioClip DangerLoop;
        public AudioClip RuleTel;
    }
}
