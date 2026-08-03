using UnityEngine;

namespace ChaosDice
{
    public sealed class DiceCueNotifyRelay : MonoBehaviour
    {
        [SerializeField, Range(0, 4)] private int diceIndex;

        // Called by an Animation Event at the authored landing frame.
        public void NotifyDiceLanded()
        {
            GameCueBus.Emit(CueKind.DiceLand, transform.position, variant: diceIndex);
        }
    }
}
