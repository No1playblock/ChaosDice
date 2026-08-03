using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class AudioSystemStartupPlayModeTests
    {
        private const string BgmVolumeKey = "ChaosDice.Save.BgmVolume";
        private const string BgmVolumeParameter = "BGMVolume";
        private const float SavedBgmVolume = 0.37f;
        private const float MinVolumeDb = -80f;
        private const float LogEpsilon = 0.0001f;

        [UnityTest]
        public IEnumerator StartupAppliesSavedBgmVolumeBeforeRequestingInitialTrack()
        {
            var settings = FindLoadedSettings();
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.Mixer, Is.Not.Null);

            var hadSavedVolume = PlayerPrefs.HasKey(BgmVolumeKey);
            var previousSavedVolume = PlayerPrefs.GetFloat(BgmVolumeKey, 0f);
            var hadMixerVolume = settings.Mixer.GetFloat(BgmVolumeParameter, out var previousMixerVolume);
            var audioObject = new GameObject("AudioSystemStartupPlayModeTest");
            audioObject.SetActive(false);

            try
            {
                SaveManager.SaveBgmVolume(SavedBgmVolume);
                settings.Mixer.SetFloat(BgmVolumeParameter, 0f);

                var audioSystem = audioObject.AddComponent<AudioSystem>();
                audioSystem.Configure(settings);
                audioObject.SetActive(true);
                yield return null;

                Assert.That(audioSystem.CurrentTrack, Is.Not.EqualTo(BgmTrack.None));
                Assert.That(settings.Mixer.GetFloat(BgmVolumeParameter, out var actualDb), Is.True);

                var effectiveLinear = SavedBgmVolume * Mathf.Clamp01(settings.BgmBaseGain);
                var expectedDb = effectiveLinear > LogEpsilon
                    ? Mathf.Max(Mathf.Log10(effectiveLinear) * 20f, MinVolumeDb)
                    : MinVolumeDb;
                Assert.That(actualDb, Is.EqualTo(expectedDb).Within(0.01f));
            }
            finally
            {
                Object.Destroy(audioObject);
                if (hadSavedVolume)
                {
                    PlayerPrefs.SetFloat(BgmVolumeKey, previousSavedVolume);
                }
                else
                {
                    PlayerPrefs.DeleteKey(BgmVolumeKey);
                }

                PlayerPrefs.Save();
                if (hadMixerVolume)
                {
                    settings.Mixer.SetFloat(BgmVolumeParameter, previousMixerVolume);
                }
                else
                {
                    settings.Mixer.ClearFloat(BgmVolumeParameter);
                }
            }
        }

[UnityTest]
        public IEnumerator ClipPlaybackRepairsMissingPitchedSourcePool()
        {
            var settings = FindLoadedSettings();
            Assert.That(settings, Is.Not.Null);

            var audioObject = new GameObject("AudioSystemPoolRecoveryPlayModeTest");
            audioObject.SetActive(false);
            var clip = AudioClip.Create("AudioSystemPoolRecoveryClip", 64, 1, 44100, false);

            try
            {
                var audioSystem = audioObject.AddComponent<AudioSystem>();
                audioSystem.Configure(settings);

                var audioType = typeof(AudioSystem);
                var poolField = audioType.GetField(
                    "pitchedSourcePool",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var playClip = audioType.GetMethod(
                    "PlayClip",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.That(poolField, Is.Not.Null);
                Assert.That(playClip, Is.Not.Null);
                Assert.That(poolField.GetValue(audioSystem), Is.Not.Null);

                poolField.SetValue(audioSystem, null);
                audioObject.SetActive(true);
                Assert.DoesNotThrow(() => playClip.Invoke(
                    audioSystem,
                    new object[] { clip, ThrottleGroup.UI, 1f, 1f, 128 }));

                Assert.That(poolField.GetValue(audioSystem), Is.Not.Null);
                yield return null;
            }
            finally
            {
                Object.Destroy(audioObject);
                Object.Destroy(clip);
            }
        }


        private static AudioSystemSettings FindLoadedSettings()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioSystemSettings>(
                "Assets/Audio/Settings/AudioSystemSettings.asset");
#else
            return null;
#endif
        }
    }
}
