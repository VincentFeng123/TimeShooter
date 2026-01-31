using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TimeShooter
{
    public class HudReferences : MonoBehaviour
    {
        public Canvas Canvas;
        public RectTransform Root;

        public Text StageNameText;
        public Text StageStoryText;
        public Text TimeText;

        public Text HpText;
        public Text ShieldText;
        public Image HpBarFill;
        public Image ShieldBarFill;

        public Text WeaponText;
        public Text AmmoText;
        public Text ReserveText;
        public Text GrenadeText;
        public Text OverrideText;

        public Text InteractText;
        public Text MessageText;

        public RectTransform Crosshair;

        [Header("Inventory Slots")]
        public TMP_Text[] InventorySlotTexts;
        public Image[] InventorySlotIcons;
        public Text[] InventorySlotNumberTexts;

        [Header("Backpack UI")]
        public RectTransform BackpackPanel;
        public RectTransform BackpackGridRoot;
        public Image[] BackpackSlotIcons;
        public Text[] BackpackSlotCounts;
        public Image DragIcon;

        [Header("Equipment UI")]
        public RectTransform EquipmentPanel;
        public Image[] EquipmentSlotIcons;
        public Text[] EquipmentSlotLabels;
        public Text[] EquipmentSlotItemTexts;

        [Header("Stamina UI")]
        public RectTransform StaminaPanel;
        public Image StaminaFill;

        [Header("Item Use UI")]
        public RectTransform ItemUsePanel;
        public Image ItemUseFill;

        [Header("Tooltip UI")]
        public RectTransform TooltipPanel;
        public Text TooltipText;
        public TMP_Text TooltipTextTMP;
        public Vector2 TooltipOffset = new Vector2(15f, -15f);

        [Header("Text Formats")]
        public string WeaponFormat = "{item}";
        public string GrenadeFormat = "GRENADES {count}";
        public string OverrideFormat = "OVERRIDE {count}";
        public string InteractFormat = "E  {prompt}";

        [Header("Inventory Text")]
        public string Slot1Format = "{item}";
        public string Slot2Format = "{item}";
        public string Slot3Format = "GRENADE X{count}";
        public string Slot4Format = "{item}";
        public string Slot5Format = "BACKPACK";
        public string EmptyWeaponLabel = "EMPTY";
        public bool UppercaseInventoryLabels = true;

        [Header("Inventory Colors")]
        public Color InventoryBaseColor = new Color(0.78f, 0.8f, 0.84f, 1f);
        public Color InventoryActiveColor = new Color(0.98f, 0.88f, 0.38f, 1f);
    }
}
