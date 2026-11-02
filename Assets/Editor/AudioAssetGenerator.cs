using UnityEditor;
using UnityEngine;

namespace ChaosDice.EditorTools
{
    public static class AudioAssetGenerator
    {
        private const string SettingsFolder = "Assets/Audio/Settings";
        private const string ThrottlePath = SettingsFolder + "/SfxThrottleTable.asset";
        private const string CatalogPath = SettingsFolder + "/AudioCueCatalog.asset";
        private const string SystemSettingsPath = SettingsFolder + "/AudioSystemSettings.asset";

        private static readonly ThrottleDefinition[] ThrottleDefinitions =
        {
            new ThrottleDefinition(ThrottleGroup.TowerFire_Gil, 0.08f),
            new ThrottleDefinition(ThrottleGroup.TowerFire_Sniper, 0.12f),
            new ThrottleDefinition(ThrottleGroup.TowerFire_Heukmyo, 0.15f),
            new ThrottleDefinition(ThrottleGroup.SniperPierce, 0.04f),
            new ThrottleDefinition(ThrottleGroup.EnemyDeath, 0.06f),
            new ThrottleDefinition(ThrottleGroup.GoldBurst, 0.10f),
            new ThrottleDefinition(ThrottleGroup.RuleTel, 0.12f),
            new ThrottleDefinition(ThrottleGroup.UI, 0.03f)
        };

        private static readonly CueDefinition[] CueDefinitions =
        {
            new CueDefinition(CueKind.TowerFire, 0, "SFX_Fire_Gil_v02.wav", ThrottleGroup.TowerFire_Gil, 5, 0.55f, 0.92f, 1.08f),
            new CueDefinition(CueKind.TowerFire, 1, "SFX_Fire_Sniper_v02.wav", ThrottleGroup.TowerFire_Sniper, 5, 0.55f, 0.92f, 1.08f),
            new CueDefinition(CueKind.TowerFire, 2, null, ThrottleGroup.TowerFire_Heukmyo, 5, 0.55f, 0.95f, 1.05f),
            new CueDefinition(CueKind.PierceHit, -1, null, ThrottleGroup.SniperPierce, 5, 0.50f, 1.00f, 1.00f),
            new CueDefinition(CueKind.FieldDeploy, -1, "SFX_Field_Deploy_v01.wav", ThrottleGroup.TowerFire_Heukmyo, 5, 0.70f, 0.95f, 1.05f),
            new CueDefinition(CueKind.EnemyKill, 0, "SFX_Death_Light_v01.wav", ThrottleGroup.EnemyDeath, 5, 0.60f, 0.92f, 1.08f),
            new CueDefinition(CueKind.EnemyKill, 1, "SFX_Death_Heavy_v04.wav", ThrottleGroup.EnemyDeath, 2, 0.85f, 0.94f, 1.06f),
            new CueDefinition(CueKind.WaveStart, -1, null, ThrottleGroup.None, 3, 0.80f, 1.00f, 1.00f),
            new CueDefinition(CueKind.WaveClear, -1, null, ThrottleGroup.None, 3, 0.80f, 1.00f, 1.00f),
            new CueDefinition(CueKind.BossSpawn, -1, null, ThrottleGroup.None, 2, 0.90f, 1.00f, 1.00f),
            new CueDefinition(CueKind.LeakDamage, -1, "SFX_Base_Leak_v01.wav", ThrottleGroup.None, 2, 0.80f, 1.00f, 1.00f),
            new CueDefinition(CueKind.BaseDestroyed, -1, null, ThrottleGroup.None, 1, 1.00f, 1.00f, 1.00f),
            new CueDefinition(CueKind.GachaRoll, -1, null, ThrottleGroup.None, 3, 0.80f, 1.00f, 1.00f),
            new CueDefinition(CueKind.TowerSpawn, 0, "SFX_Tower_Spawn_v01.wav", ThrottleGroup.None, 3, 0.80f, 0.95f, 0.95f),
            new CueDefinition(CueKind.TowerSpawn, 1, "SFX_Tower_Spawn_v01.wav", ThrottleGroup.None, 3, 0.80f, 1.05f, 1.05f),
            new CueDefinition(CueKind.TowerSpawn, 2, "SFX_Tower_Spawn_v01.wav", ThrottleGroup.None, 3, 0.80f, 0.90f, 0.90f),
            new CueDefinition(CueKind.TowerUpgrade, -1, "SFX_Tower_Upgrade_v01.wav", ThrottleGroup.None, 3, 0.85f, 0.97f, 1.03f),
            new CueDefinition(CueKind.BranchPick, -1, "SFX_Tower_Upgrade_v01.wav", ThrottleGroup.None, 3, 0.90f, 1.02f, 1.08f),
            new CueDefinition(CueKind.DiceRoll, -1, "SFX_Dice_Roll_v01.wav", ThrottleGroup.None, 2, 0.90f, 0.95f, 1.05f),
            new CueDefinition(CueKind.DiceHold, -1, "SFX_Dice_Hold.wav", ThrottleGroup.UI, 4, 0.60f, 1.00f, 1.00f),
            new CueDefinition(CueKind.DiceLand, -1, "SFX_Dice_Land_v03.wav", ThrottleGroup.None, 2, 0.75f, 0.94f, 1.06f),
            new CueDefinition(CueKind.UltimateReady, -1, null, ThrottleGroup.None, 1, 1.00f, 1.00f, 1.00f),
            new CueDefinition(CueKind.UltimateActivate, -1, null, ThrottleGroup.None, 1, 1.00f, 1.00f, 1.00f),
            new CueDefinition(CueKind.DraftOpen, -1, null, ThrottleGroup.None, 3, 0.80f, 1.00f, 1.00f),
            new CueDefinition(CueKind.RuleSelect, -1, null, ThrottleGroup.None, 3, 0.80f, 1.00f, 1.00f),
            new CueDefinition(CueKind.UiTap, -1, "SFX_UI_Tap_v01.wav", ThrottleGroup.UI, 4, 0.50f, 1.00f, 1.00f),

            // 주사위 해제 — 잠금과 같은 클립을 피치로 갈라 짝으로 들리게 한다.
            new CueDefinition(CueKind.DiceHold, 1, "SFX_Dice_Hold.wav", ThrottleGroup.UI, 4, 0.60f, 0.94f, 0.94f),

            // 보스 처치 임시 배선. 전용 음원 녹음 시 파일명만 교체한다.
            // 잡몹 처치와 스로틀을 공유하지 않도록 None을 유지한다.
            new CueDefinition(CueKind.EnemyKill, 2, "SFX_Death_Heavy_v04.wav", ThrottleGroup.None, 1, 0.95f, 0.85f, 0.85f),

            // 궁극 6종 — Variant = CommanderId.
            new CueDefinition(CueKind.UltimateActivate, 0, "SFX_Ult_Daebak_v01.wav", ThrottleGroup.None, 1, 0.95f, 1.00f, 1.00f),
            new CueDefinition(CueKind.UltimateActivate, 1, "SFX_Ult_Ottugi_v01.wav", ThrottleGroup.None, 1, 0.95f, 1.00f, 1.00f),
            new CueDefinition(CueKind.UltimateActivate, 2, "SFX_Ult_Lucky_v01.wav", ThrottleGroup.None, 1, 0.95f, 1.00f, 1.00f),
            new CueDefinition(CueKind.UltimateActivate, 3, "SFX_Ult_Nojang_v01.wav", ThrottleGroup.None, 1, 0.95f, 1.00f, 1.00f),
            new CueDefinition(CueKind.UltimateActivate, 4, "SFX_Ult_Janggo_v01.wav", ThrottleGroup.None, 1, 0.95f, 1.00f, 1.00f),
            new CueDefinition(CueKind.UltimateActivate, 5, "SFX_Ult_Beongae_v01.wav", ThrottleGroup.None, 1, 0.95f, 1.00f, 1.00f)
        };

        [MenuItem("Chaos Dice/Audio/Create Settings Assets")]
        public static void CreateSettingsAssets()
        {
            EnsureFolder(SettingsFolder);

            var throttleTable = LoadOrCreate<SfxThrottleTable>(ThrottlePath);
            PopulateThrottleTable(throttleTable);

            var cueCatalog = LoadOrCreate<AudioCueCatalog>(CatalogPath);
            PopulateCueCatalog(cueCatalog);

            var systemSettings = LoadOrCreate<AudioSystemSettings>(SystemSettingsPath);
            systemSettings.CueCatalog = cueCatalog;
            systemSettings.BgmBaseGain = 0.5f;
            systemSettings.ThrottleTable = throttleTable;
            systemSettings.BgmLobby = LoadClip("Assets/Audio/BGM/BGM_Lobby.wav");
            systemSettings.BgmPrep = LoadClip("Assets/Audio/BGM/BGM_Prep.wav");
            systemSettings.BgmCombat = LoadClip("Assets/Audio/BGM/BGM_Combat.wav");
            systemSettings.BgmGameOver = LoadClip("Assets/Audio/BGM/BGM_GameOver.wav");
            systemSettings.BgmBossLayer = LoadClip("Assets/Audio/BGM/BGM_Boss_Layer.wav");
            systemSettings.YahtzeeFanfare = LoadClip("Assets/Audio/SFX/SFX_Yahtzee_Fanfare_v07.wav");
            EditorUtility.SetDirty(systemSettings);

            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioAssetGenerator] Updated settings assets with {CueDefinitions.Length} cue rows and {ThrottleDefinitions.Length} throttle rows.");
        }

        private static void PopulateThrottleTable(SfxThrottleTable table)
        {
            var serializedObject = new SerializedObject(table);
            var entries = serializedObject.FindProperty("entries");
            entries.arraySize = ThrottleDefinitions.Length;
            for (var i = 0; i < ThrottleDefinitions.Length; i++)
            {
                var definition = ThrottleDefinitions[i];
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Group").enumValueIndex = (int)definition.Group;
                entry.FindPropertyRelative("Cooldown").floatValue = definition.Cooldown;
            }

            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(table);
        }

        private static void PopulateCueCatalog(AudioCueCatalog catalog)
        {
            var serializedObject = new SerializedObject(catalog);
            var entries = serializedObject.FindProperty("entries");

            for (var i = 0; i < CueDefinitions.Length; i++)
            {
                var definition = CueDefinitions[i];
                var index = FindRow(entries, definition.Kind, definition.Variant);
                if (index < 0)
                {
                    index = entries.arraySize;
                    entries.InsertArrayElementAtIndex(index);
                }

                WriteRow(entries.GetArrayElementAtIndex(index), definition);
            }

            // CueDefinitions에 없는 수동 배선 행을 보존하기 위해 arraySize를 줄이지 않는다.
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static int FindRow(SerializedProperty entries, CueKind kind, int variant)
        {
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("Kind").enumValueIndex == (int)kind
                    && entry.FindPropertyRelative("Variant").intValue == variant)
                {
                    return i;
                }
            }

            return -1;
        }

        private static void WriteRow(SerializedProperty entry, CueDefinition definition)
        {
            entry.FindPropertyRelative("Kind").enumValueIndex = (int)definition.Kind;
            entry.FindPropertyRelative("Variant").intValue = definition.Variant;
            entry.FindPropertyRelative("ThrottleGroup").enumValueIndex = (int)definition.ThrottleGroup;
            entry.FindPropertyRelative("Priority").intValue = definition.Priority;
            entry.FindPropertyRelative("Volume").floatValue = definition.Volume;
            entry.FindPropertyRelative("PitchMin").floatValue = definition.PitchMin;
            entry.FindPropertyRelative("PitchMax").floatValue = definition.PitchMax;

            // 파일명이 없는 정의는 손으로 배선한 Clip을 보존한다.
            if (string.IsNullOrEmpty(definition.ClipFileName))
            {
                return;
            }

            var clip = LoadSfxClip(definition.ClipFileName);
            if (clip == null)
            {
                Debug.LogError(
                    $"[AudioAssetGenerator] Clip not found: {definition.ClipFileName} " +
                    $"({definition.Kind}/{definition.Variant}). Row left unchanged.");
                return;
            }

            entry.FindPropertyRelative("Clip").objectReferenceValue = clip;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static AudioClip LoadSfxClip(string fileName)
        {
            return string.IsNullOrEmpty(fileName) ? null : LoadClip("Assets/Audio/SFX/" + fileName);
        }

        private static AudioClip LoadClip(string path)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private readonly struct ThrottleDefinition
        {
            public readonly ThrottleGroup Group;
            public readonly float Cooldown;

            public ThrottleDefinition(ThrottleGroup group, float cooldown)
            {
                Group = group;
                Cooldown = cooldown;
            }
        }

        private readonly struct CueDefinition
        {
            public readonly CueKind Kind;
            public readonly int Variant;
            public readonly string ClipFileName;
            public readonly ThrottleGroup ThrottleGroup;
            public readonly int Priority;
            public readonly float Volume;
            public readonly float PitchMin;
            public readonly float PitchMax;

            public CueDefinition(
                CueKind kind,
                int variant,
                string clipFileName,
                ThrottleGroup throttleGroup,
                int priority,
                float volume,
                float pitchMin,
                float pitchMax)
            {
                Kind = kind;
                Variant = variant;
                ClipFileName = clipFileName;
                ThrottleGroup = throttleGroup;
                Priority = priority;
                Volume = volume;
                PitchMin = pitchMin;
                PitchMax = pitchMax;
            }
        }
    }
}
