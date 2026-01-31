using UnityEngine;
using UnityEngine.EventSystems;

namespace TimeShooter
{
    public class EquipmentSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public GameUI Ui;
        public EquipmentSlotType SlotType;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Ui == null || !Ui.BeginDragFromEquipment(SlotType, eventData))
            {
                eventData.pointerDrag = null;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            Ui?.UpdateDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Ui?.EndDrag(true, eventData);
        }

        public void OnDrop(PointerEventData eventData)
        {
            Ui?.DropOnEquipment(SlotType);
        }
    }
}
