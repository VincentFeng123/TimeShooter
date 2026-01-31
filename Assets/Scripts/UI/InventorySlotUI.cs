using UnityEngine;
using UnityEngine.EventSystems;

namespace TimeShooter
{
    public class InventorySlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public GameUI Ui;
        public int SlotIndex;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Ui != null)
                Ui.BeginDragFromHotbar(SlotIndex, eventData);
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
            Ui?.DropOnHotbar(SlotIndex);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Ui?.ShowHotbarTooltip(SlotIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Ui?.HideTooltip();
        }
    }
}
