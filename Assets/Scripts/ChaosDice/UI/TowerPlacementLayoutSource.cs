using UnityEngine;

namespace ChaosDice
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class TowerPlacementLayoutSource : MonoBehaviour
    {
        private const string ConfigurationError = "[TowerPlacementLayoutSource] Board, coordinate root, and exactly 6 slot anchors must be assigned.";
        [SerializeField] private BoardSystem board;
        [SerializeField] private RectTransform coordinateRoot;
        [SerializeField] private RectTransform[] slotAnchors;

        private readonly Vector2[] worldPositions = new Vector2[SlotLayout.Count];
        private bool configurationErrorLogged;

        private void Start()
        {
            SyncBoardLayout();
        }

        private void LateUpdate()
        {
            SyncBoardLayout();
        }

        public bool SyncBoardLayout()
        {
            if (!Application.isPlaying)
            {
                return false;
            }

            if (board == null || coordinateRoot == null || slotAnchors == null || slotAnchors.Length != SlotLayout.Count)
            {
                LogConfigurationErrorOnce();
                return false;
            }

            for (var i = 0; i < slotAnchors.Length; i++)
            {
                var anchor = slotAnchors[i];
                if (anchor == null)
                {
                    LogConfigurationErrorOnce();
                    return false;
                }

                var uiPosition = coordinateRoot.InverseTransformPoint(anchor.position);
                worldPositions[i] = ObjectPoolManager.UiToWorldPosition(uiPosition);
            }

            configurationErrorLogged = false;
            return board.ConfigureSlotWorldPositions(worldPositions);
        }

        private void LogConfigurationErrorOnce()
        {
            if (configurationErrorLogged)
            {
                return;
            }

            configurationErrorLogged = true;
            Debug.LogError(ConfigurationError, this);
        }
    }
}
