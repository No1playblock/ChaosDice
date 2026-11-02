using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.EditorTools
{
    public static class AudioImportSettingsApplier
    {
        private const string BgmFolder = "Assets/Audio/BGM";
        private const string SfxFolder = "Assets/Audio/SFX";

        [MenuItem("Chaos Dice/Audio/Apply Import Settings")]
        public static void ApplyImportSettings()
        {
            var bgmCount = ApplyFolder(
                BgmFolder,
                AudioClipLoadType.Streaming,
                AudioCompressionFormat.Vorbis,
                0.7f,
                false);
            var sfxCount = ApplyFolder(
                SfxFolder,
                AudioClipLoadType.DecompressOnLoad,
                AudioCompressionFormat.ADPCM,
                null,
                true);

            Debug.Log($"[AudioImportSettingsApplier] Updated {bgmCount} BGM and {sfxCount} SFX WAV importers.");
        }

        private static int ApplyFolder(
            string folder,
            AudioClipLoadType loadType,
            AudioCompressionFormat compressionFormat,
            float? quality,
            bool preloadAudioData)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return 0;
            }

            var updated = 0;
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!string.Equals(Path.GetExtension(path), ".wav", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    continue;
                }

                var sampleSettings = importer.defaultSampleSettings;
                sampleSettings.loadType = loadType;
                // Short continuous loops retain exact seams without ADPCM block padding.
                var fileName = Path.GetFileName(path);
                var continuousSfxLoop = fileName == "SFX_Field_Loop_v01.wav" ||
                                        fileName == "SFX_Base_Danger_Loop_v01.wav";
                sampleSettings.compressionFormat = continuousSfxLoop
                    ? AudioCompressionFormat.PCM : compressionFormat;
                if (quality.HasValue)
                {
                    sampleSettings.quality = quality.Value;
                }
                sampleSettings.preloadAudioData = preloadAudioData;
                importer.defaultSampleSettings = sampleSettings;
                importer.SaveAndReimport();
                updated++;
            }

            return updated;
        }
    }
}
