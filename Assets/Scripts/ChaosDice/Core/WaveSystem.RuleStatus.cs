using UnityEngine;

namespace ChaosDice
{
    public sealed partial class WaveSystem
    {
        private float coldSnapRemaining, coldSnapSlow;
        private int coldSnapRuleId;
        private bool coldSnapFreeze;
        private SpikeFieldVisual spikeFieldVisual;

        public EnemyStatusSystem Status => status;
        public float ColdSnapRemaining => coldSnapRemaining;
        public Vector2 BaseCenter => new Vector2(0f, GetBaseBoundaryY());
        public float SpikeFieldTop => Mathf.Lerp(spawnY, GetBaseBoundaryY(), baseProximityStart);
        public bool IsInSpikeField(Vector2 position) => Mathf.Abs(position.x) <= laneHalfWidth
            && position.y > GetBaseBoundaryY() && position.y <= SpikeFieldTop;

        internal int BeginColdSnap(int ruleId, float duration, float slow, bool freeze)
        {
            if (status == null || !running || duration <= 0f) return 0;
            coldSnapRuleId = ruleId;
            coldSnapRemaining = duration;
            coldSnapSlow = slow;
            coldSnapFreeze = freeze;
            foreach (var enemy in enemies) ApplyColdSnap(enemy);
            return enemies.Count;
        }

        private void ApplyColdSnap(EnemyRuntime enemy)
        {
            if (coldSnapRemaining <= 0f || status == null) return;
            status.ApplyStatus(enemy.Id, StatusKind.Slow, coldSnapSlow, coldSnapRemaining, StatusCategory.Augment, coldSnapRuleId);
            if (coldSnapFreeze) status.ApplyStatus(enemy.Id, StatusKind.Stop, 0f, coldSnapRemaining, StatusCategory.Augment, coldSnapRuleId);
        }

        internal int PushAndStunAll(int ruleId, float distance, float pushDuration, float stunDuration)
        {
            if (status == null || !running) return 0;
            foreach (var enemy in enemies)
            {
                // Displace follows the existing status convention: a multiple of native movement speed.
                status.ApplyStatus(enemy.Id, StatusKind.Displace, distance,
                    pushDuration, StatusCategory.Augment, ruleId);
                status.ApplyStatus(enemy.Id, StatusKind.Stop, 0f, stunDuration, StatusCategory.Augment, ruleId);
            }
            return enemies.Count;
        }

        private void RefreshRuleStatusVisuals()
        {
            if (!Application.isPlaying) return;
            if (entityLayerRoot != null && rules != null && rules.HasRule(68))
            {
                if (spikeFieldVisual == null)
                {
                    var root = new GameObject("SpikeFieldRuntime", typeof(RectTransform), typeof(SpikeFieldVisual));
                    root.transform.SetParent(entityLayerRoot, false);
                    var background=entityLayerRoot.Find("GameplayBackground");
                    root.transform.SetSiblingIndex(background != null ? background.GetSiblingIndex()+1 : 0);
                    spikeFieldVisual = root.GetComponent<SpikeFieldVisual>();
                }
                spikeFieldVisual.Render(running, laneHalfWidth, GetBaseBoundaryY(), SpikeFieldTop, objectPool != null ? objectPool.CombatArt : null);
            }
            else if (spikeFieldVisual != null) spikeFieldVisual.gameObject.SetActive(false);
        }
    }
}
