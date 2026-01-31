using UnityEngine;
using UnityEngine.EventSystems;

namespace TimeShooter
{
    public class BackpackSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public GameUI Ui;
        public int SlotIndex;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Ui != null)
                Ui.BeginDragFromBackpack(SlotIndex, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Ui?.UpdateDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Ui?.EndDrag(eventData);
        }

        public void OnDrop(PointerEventData eventData)
        {
            Ui?.DropOnBackpack(SlotIndex);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Ui?.ShowBackpackTooltip(SlotIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Ui?.HideTooltip();
        }
    }
}
