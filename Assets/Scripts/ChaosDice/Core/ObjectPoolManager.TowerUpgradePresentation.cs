using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        private readonly Dictionary<int, Sprite> branchSprites = new Dictionary<int, Sprite>();
        private readonly ParticleSystem.Particle[] upgradeParticleBuffer = new ParticleSystem.Particle[64];
        private uint nextUpgradeParticleSeed;
        private TowerUpgradePresentation upgradeRangeOwner;
        internal bool UpgradePresentationOccluded { get; set; }

        internal Sprite ResolveBranchIcon(int id)
        {
            if (branchSprites.TryGetValue(id, out var sprite)) return sprite;
            var key = TowerBranchPresentation.IconKey(id);
            sprite = key != null ? Resources.Load<Sprite>("UI/AbilityIcons/" + key) : null;
            if (sprite == null) Debug.LogError("[TowerBranch] Missing existing branch icon, ID=" + id, this);
            branchSprites[id] = sprite;
            return sprite;
        }

        internal void BindTowerPresentation(TowerInstance tower)
        {
            if (tower?.View == null) return;
            var view = tower.View.GetComponent<PooledView>();
            if (view == null) return;
            var display = tower.View.GetComponent<TowerUpgradePresentation>()
                ?? tower.View.AddComponent<TowerUpgradePresentation>();
            display.Bind(tower, this, view);
        }

        private void HandleTowerUpgradedPresentation(TowerInstance tower)
        {
            var display = tower?.View != null ? tower.View.GetComponent<TowerUpgradePresentation>() : null;
            display?.Request(tower);
        }

        internal uint EmitTowerUpgradePresentation(TowerInstance tower)
        {
            if (tower?.View == null || activeUiRoot == null) return 0;
            if (!EnsureCombatParticleSystems() || upgradeBurstParticles == null) return 0;
            if (++nextUpgradeParticleSeed == 0) ++nextUpgradeParticleSeed;
            var emit = new ParticleSystem.EmitParams
            {
                position = UiToWorldPosition(WorldToUiPosition(SlotLayout.WorldOf(tower.Slot))),
                startColor = GetTowerVfxColor(tower.View), startSize = 0.95f,
                startLifetime = UPGRADE_VFX_DURATION, randomSeed = nextUpgradeParticleSeed
            };
            upgradeBurstParticles.Emit(emit, 1);
            return nextUpgradeParticleSeed;
        }

        internal void UpdateTowerUpgradeBurst(uint seed, TowerInstance tower, bool remove)
        {
            if (seed == 0 || upgradeBurstParticles == null) return;
            var count = upgradeBurstParticles.GetParticles(upgradeParticleBuffer);
            var kept = 0;
            var position = tower != null ? UiToWorldPosition(WorldToUiPosition(SlotLayout.WorldOf(tower.Slot))) : Vector2.zero;
            for (var i = 0; i < count; i++)
            {
                var particle = upgradeParticleBuffer[i];
                if (particle.randomSeed == seed)
                {
                    if (remove) continue;
                    particle.position = position;
                }
                upgradeParticleBuffer[kept++] = particle;
            }
            upgradeBurstParticles.SetParticles(upgradeParticleBuffer, kept);
        }

        internal void QueueTowerUpgradeRange(TowerInstance tower, float baseY, float before, float after, float halfWidth, float laneLength)
        {
            var display = tower?.View != null ? tower.View.GetComponent<TowerUpgradePresentation>() : null;
            if (display != null && display.IsCurrent(tower)) display.QueueRange(baseY, before, after, halfWidth, laneLength);
        }

        internal void BeginTowerUpgradeRange(TowerUpgradePresentation owner, float baseY, float before, float after, float halfWidth, float laneLength)
        {
            PlayTowerRangeTransition(baseY, before, after, halfWidth, laneLength);
            upgradeRangeOwner = owner;
        }

        internal void CancelTowerUpgradeRange(TowerUpgradePresentation owner)
        {
            if (upgradeRangeOwner != owner) return;
            upgradeRangeOwner = null;
            rangeTransitionActive = false;
            if (rangeIndicator != null) rangeIndicator.gameObject.SetActive(false);
        }

        private void CancelTowerUpgradePresentations()
        {
            for (var i = 0; i < activeTowerViews.Count; i++)
                if (activeTowerViews[i] != null)
                    activeTowerViews[i].GetComponent<TowerUpgradePresentation>()?.Cancel();
        }
    }
}
