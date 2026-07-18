using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public sealed class TowerAttackNotifyRelay : MonoBehaviour
    {
        private readonly Queue<Action> pendingHits = new Queue<Action>();

        public bool HasPendingHit => pendingHits.Count > 0;

        public void QueueHit(Action hitHandler)
        {
            if (hitHandler != null)
            {
                pendingHits.Enqueue(hitHandler);
            }
        }

        // Called by an Animation Event on the tower's Attack clip.
        public void NotifyAttackHit()
        {
            if (pendingHits.Count > 0)
            {
                pendingHits.Dequeue()?.Invoke();
            }
        }

        public void ClearPendingHits()
        {
            pendingHits.Clear();
        }

        private void OnDisable()
        {
            ClearPendingHits();
        }
    }
}
