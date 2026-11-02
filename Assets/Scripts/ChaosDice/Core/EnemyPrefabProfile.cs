using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    /// <summary>
    /// Gameplay values authored on one enemy prefab.
    /// Visual-only values remain in EnemyViewProfile; this component is the
    /// runtime source for the enemy definition used by wave generation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyPrefabProfile : MonoBehaviour
    {
        [SerializeField] private EnemyArchetype archetype;
        [SerializeField] private string displayName;
        [SerializeField] private Color color = Color.white;
        [SerializeField, Min(0.0001f)] private float maxHp = 1f;
        [SerializeField, Min(0.0001f)] private float moveSpeed = 1f;
        [SerializeField, Min(0)] private int goldReward;
        [SerializeField, Min(1)] private int leakDamage = 1;
        [SerializeField, Min(0f)] private float spawnCost;

        public EnemyArchetype Archetype => archetype;
        public string DisplayName => displayName;
        public Color Color => color;
        public float MaxHp => maxHp;
        public float MoveSpeed => moveSpeed;
        public int GoldReward => goldReward;
        public int LeakDamage => leakDamage;
        public float SpawnCost => spawnCost;

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                error = "displayName is empty";
                return false;
            }

            if (maxHp <= 0f || moveSpeed <= 0f || goldReward < 0 || leakDamage < 1)
            {
                error = "HP, move speed, bounty, and leak damage must be in range";
                return false;
            }

            if (archetype != EnemyArchetype.Boss && spawnCost <= 0f)
            {
                error = "non-boss enemies must have a positive spawn cost";
                return false;
            }

            if (archetype == EnemyArchetype.Boss && spawnCost < 0f)
            {
                error = "boss spawn cost cannot be negative";
                return false;
            }

            error = null;
            return true;
        }

        public EnemyDefinition CreateDefinition()
        {
            string error;
            if (!IsValid(out error))
            {
                throw new InvalidOperationException(
                    "Enemy prefab profile '" + name + "' is invalid: " + error);
            }

            return new EnemyDefinition
            {
                Archetype = archetype,
                DisplayName = displayName,
                Color = color,
                MaxHp = maxHp,
                MoveSpeed = moveSpeed,
                GoldReward = goldReward,
                LeakDamage = leakDamage,
                SpawnCost = spawnCost
            };
        }
    }

    /// <summary>
    /// Resolves the four authored enemy prefabs into the definitions consumed
    /// by wave generation. Keeping the mapping here prevents a generic view
    /// from silently receiving another archetype's balance values.
    /// </summary>
    internal static class EnemyPrefabCatalog
    {
        private const string GruntPath = "Combat/EnemyView_Pigeon";
        private const string RunnerPath = "Combat/EnemyView_Squirrel";
        private const string BrutePath = "Combat/EnemyView_Raccoon";
        private const string BossPath = "Combat/EnemyView_Coyote";

        public static EnemyDefinition[] LoadRequired()
        {
            var definitions = new List<EnemyDefinition>(4);
            Load(definitions, EnemyArchetype.Grunt, GruntPath);
            Load(definitions, EnemyArchetype.Runner, RunnerPath);
            Load(definitions, EnemyArchetype.Brute, BrutePath);
            Load(definitions, EnemyArchetype.Boss, BossPath);
            definitions.Sort((left, right) => left.Archetype.CompareTo(right.Archetype));
            return definitions.ToArray();
        }

        public static string GetResourcePath(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Runner:
                    return RunnerPath;
                case EnemyArchetype.Brute:
                    return BrutePath;
                case EnemyArchetype.Boss:
                    return BossPath;
                default:
                    return GruntPath;
            }
        }

        public static EnemyViewProfile LoadViewProfile(EnemyArchetype archetype)
        {
            var prefab = Resources.Load<GameObject>(GetResourcePath(archetype));
            return prefab != null ? prefab.GetComponent<EnemyViewProfile>() : null;
        }

        public static int GetWalkFrameCount(EnemyArchetype archetype)
        {
            var profile = LoadViewProfile(archetype);
            return profile != null ? Mathf.Max(1, profile.WalkFrameCount) : 0;
        }

        public static float GetVisualHeight(EnemyArchetype archetype)
        {
            var profile = LoadViewProfile(archetype);
            return profile != null ? profile.VisualHeight : 0f;
        }

        private static void Load(List<EnemyDefinition> definitions, EnemyArchetype expected, string resourcePath)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "Missing enemy gameplay prefab at Resources/" + resourcePath + ".prefab");
            }

            var profile = prefab.GetComponent<EnemyPrefabProfile>();
            if (profile == null)
            {
                throw new InvalidOperationException(
                    "Enemy prefab at Resources/" + resourcePath + ".prefab is missing EnemyPrefabProfile.");
            }

            if (profile.Archetype != expected)
            {
                throw new InvalidOperationException(
                    "Enemy prefab at Resources/" + resourcePath + ".prefab declares "
                    + profile.Archetype + ", expected " + expected + ".");
            }

            definitions.Add(profile.CreateDefinition());
        }
    }
}
