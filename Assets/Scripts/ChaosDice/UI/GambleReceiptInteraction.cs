using UnityEngine;
using UnityEngine.EventSystems;
namespace ChaosDice
{
    public sealed class GambleReceiptInteraction:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IEndDragHandler,IScrollHandler
    {
        [SerializeField] private GambleReceiptFactors owner;
        public void OnPointerDown(PointerEventData e){if(owner!=null)owner.OnPointerDown(e);}
        public void OnPointerUp(PointerEventData e){if(owner!=null)owner.OnPointerUp(e);}
        public void OnBeginDrag(PointerEventData e){if(owner!=null)owner.OnBeginDrag(e);}
        public void OnEndDrag(PointerEventData e){if(owner!=null)owner.OnEndDrag(e);}
        public void OnScroll(PointerEventData e){if(owner!=null)owner.OnScroll(e);}
    }
}
