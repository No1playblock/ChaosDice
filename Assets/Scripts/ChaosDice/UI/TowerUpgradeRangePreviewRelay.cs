using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ChaosDice
{
    internal sealed class TowerUpgradeRangePreviewRelay : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        private Action<int, bool> stateChanged;
        private int optionIndex;
        private bool pointerInside;
        private bool selected;

        internal void Configure(int index, Action<int, bool> callback)
        {
            optionIndex = index;
            stateChanged = callback;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            stateChanged?.Invoke(optionIndex, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            if (!selected)
            {
                stateChanged?.Invoke(optionIndex, false);
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            stateChanged?.Invoke(optionIndex, true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            if (!pointerInside)
            {
                stateChanged?.Invoke(optionIndex, false);
            }
        }

        private void OnDisable()
        {
            if (pointerInside || selected)
            {
                stateChanged?.Invoke(optionIndex, false);
            }

            pointerInside = false;
            selected = false;
        }
    }
}
