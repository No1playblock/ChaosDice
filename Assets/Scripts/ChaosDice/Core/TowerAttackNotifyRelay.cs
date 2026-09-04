using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class TowerAttackNotifyRelay : MonoBehaviour
    {
        private const float FallbackHitDelay = 0.25f;
        private readonly Queue<Action> pendingHits = new Queue<Action>();
        private float fallbackDelayRemaining;

        public bool HasPendingHit => pendingHits.Count > 0;

        public void QueueHit(Action hitHandler)
                {
                    if (hitHandler == null)
                    {
                        return;
                    }

                    var wasEmpty = pendingHits.Count == 0;
                    pendingHits.Enqueue(hitHandler);
                    if (wasEmpty)
                    {
                        fallbackDelayRemaining = FallbackHitDelay;
                    }
                }

        // Called by an Animation Event on the tower's Attack clip.
        public void NotifyAttackHit()
                {
                    if (pendingHits.Count == 0)
                    {
                        return;
                    }

                    pendingHits.Dequeue()?.Invoke();
                    fallbackDelayRemaining = pendingHits.Count > 0 ? FallbackHitDelay : 0f;
                }

        public void ClearPendingHits()
                {
                    pendingHits.Clear();
                    fallbackDelayRemaining = 0f;
                }

        private void Update()
                {
                    if (pendingHits.Count == 0)
                    {
                        return;
                    }

                    fallbackDelayRemaining -= Time.deltaTime;
                    if (fallbackDelayRemaining <= 0f)
                    {
                        NotifyAttackHit();
                    }
                }


        private void OnDisable()
        {
            ClearPendingHits();
        }
    }
}
