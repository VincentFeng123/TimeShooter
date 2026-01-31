using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace TimeShooter
{
    public class GameUI : MonoBehaviour
    {
        private GameManager manager;
        private Camera playerCamera;

        private float messageTimer;
        private string messageText;

        private int draggingWeaponSlot = -1;

        private Canvas hudCanvas;
        private RectTransform hudRoot;
        private Font uiFont;
        private Sprite uiSprite;

        private Text stageNameText;
        private Text stageStoryText;
        private Text timeText;
        private Text hpText;
        private Text shieldText;
        private Image hpBarFill;
        private Image shieldBarFill;
        // Cache baseline widths so non-filled images can still behave like bars.
        private readonly Dictionary<Image, float> barBaseWidths = new Dictionary<Image, float>();
        private Text weaponText;
        private Text ammoText;
        private Text reserveText;
        private Text grenadeText;
        private Text overrideText;
        private Text interactText;
        private Text messageUiText;
        private RectTransform crosshair;
        private RectTransform crosshairTop;
        private RectTransform crosshairBottom;
        private RectTransform crosshairLeft;
        private RectTransform crosshairRight;
        private float crosshairBaseGap = 8f;
        private float crosshairCurrentGap = 8f;
        private float crosshairSpreadScale = 1.6f;
        private float crosshairMinGap = 4f;
        private float crosshairMaxGap = 28f;
        private float crosshairGapLerpSpeed = 12f;
        private bool crosshairLinesCached;
        private TMP_Text[] inventorySlotTexts = new TMP_Text[5];
        private Image[] inventorySlotIcons = new Image[5];
        private Text[] inventorySlotNumberTexts = new Text[5];
        private RectTransform backpackPanel;
        private RectTransform backpackGridRoot;
        private Image[] backpackSlotIcons = new Image[GameConfig.BackpackSlotCount];
        private Text[] backpackSlotCounts = new Text[GameConfig.BackpackSlotCount];
        private RectTransform equipmentPanel;
        private Image[] equipmentSlotIcons = new Image[3];
        private Text[] equipmentSlotLabels = new Text[3];
        private Text[] equipmentSlotItemTexts = new Text[3];
        private Image dragIcon;
        private Text dragActionLabel;
        private RectTransform staminaPanel;
        private Image staminaFill;
        private RectTransform itemUsePanel;
        private Image itemUseFill;
        private HudReferences hudRefs;
        private string weaponFormat = "{item}";
        private string grenadeFormat = "GRENADES {count}";
        private string overrideFormat = "OVERRIDE {count}";
        private string interactFormat = "E  {prompt}";
        private string slot1Format = "{item}";
        private string slot2Format = "{item}";
        private string slot3Format = "GRENADE X{count}";
        private string slot4Format = "{item}";
        private string slot5Format = "BACKPACK";
        private string emptyWeaponLabel = "EMPTY";
        private bool uppercaseInventoryLabels = true;
        private Color inventoryBaseColor = new Color(0.78f, 0.8f, 0.84f, 1f);
        private Color inventoryActiveColor = new Color(0.98f, 0.88f, 0.38f, 1f);
        private Color dragDropColor = new Color(0.3f, 0.88f, 0.45f, 1f);
        private Color dragSwapColor = new Color(0.98f, 0.88f, 0.38f, 1f);
        private Color dragWorldColor = new Color(0.95f, 0.55f, 0.25f, 1f);
        [SerializeField]
        private Vector2 tooltipOffset = new Vector2(15f, -15f);

        // Tooltip
        private RectTransform tooltipPanel;
        private Text tooltipText;
        private TMP_Text tooltipTextTMP;

        private DragSourceType dragSource = DragSourceType.None;
        private int dragSourceIndex = -1;

        private enum DragSourceType
        {
            None,
            InventorySlot,
            Backpack,
            Equipment
        }

        private enum DragActionType
        {
            None,
            Drop,
            Swap,
            WorldDrop
        }

        private DragActionType dragActionType;

        public void Initialize(GameManager gameManager)
        {
            manager = gameManager;
            BindHudReferences();
            if (hudRefs == null)
            {
                Debug.LogError("HudReferences not found. Runtime HUD fallback is disabled.");
                return;
            }

            EnsureHudVisible(hudRefs);
            EnsureBackpackUi();
            EnsureDragIcon();
            EnsureDragActionLabel();
            EnsureStaminaBar();
            EnsureItemUseBar();
            EnsureTooltip();

            EnsureEventSystem();
            BindSlotHandlers();
        }

        public bool IsDragging => dragSource != DragSourceType.None;

        public void SetCamera(Camera cam)
        {
            playerCamera = cam;
        }

        public void ShowMessage(string text, float duration = 2.0f)
        {
            messageText = text;
            messageTimer = duration;
            if (messageUiText != null)
            {
                messageUiText.text = text;
                messageUiText.gameObject.SetActive(true);
            }
        }

        public void ShowBackpackTooltip(int slotIndex)
        {
            if (manager == null || manager.Inventory == null || !manager.BackpackOpen || IsDragging)
            {
                HideTooltip();
                return;
            }

            var slot = manager.Inventory.GetBackpackSlot(slotIndex);
            if (slot == null || slot.IsEmpty)
            {
                HideTooltip();
                return;
            }

            var def = ItemDatabase.Get(slot.ItemId);
            if (def == null)
            {
                HideTooltip();
                return;
            }

            string itemName = def.DisplayName;
            if (slot.Weapon != null)
            {
                itemName = slot.Weapon.Config.Name;
                if (slot.Weapon.Config.Id != WeaponId.Knife)
                {
                    itemName += " [" + slot.Weapon.CurrentAmmo + "/" + slot.Weapon.ReserveAmmo + "]";
                }
            }
            else if (slot.Count > 1)
            {
                itemName += " x" + slot.Count;
            }

            ShowTooltip(itemName);
        }

        public void ShowHotbarTooltip(int slotIndex)
        {
            // Tooltip is only meant for backpack slots.
            HideTooltip();
            return;

            /*
            if (manager == null || manager.Inventory == null || !manager.BackpackOpen || IsDragging)
            {
                HideTooltip();
                return;
            }

            var slot = manager.Inventory.GetHotbarSlot(slotIndex);
            if (slot == null || slot.IsEmpty)
            {
                HideTooltip();
                return;
            }

            var def = ItemDatabase.Get(slot.ItemId);
            if (def == null)
            {
                HideTooltip();
                return;
            }

            string itemName = def.DisplayName;
            if (slot.Weapon != null)
            {
                itemName = slot.Weapon.Config.Name;
                if (slot.Weapon.Config.Id != WeaponId.Knife)
                {
                    itemName += " [" + slot.Weapon.CurrentAmmo + "/" + slot.Weapon.ReserveAmmo + "]";
                }
            }
            else if (slot.Count > 1)
            {
                itemName += " x" + slot.Count;
            }

            ShowTooltip(itemName);
            */
        }

        public void ShowTooltip(string text)
        {
            EnsureTooltip();
            if (tooltipPanel == null)
            {
                return;
            }

            if (tooltipTextTMP != null)
            {
                tooltipTextTMP.text = text;
            }
            else if (tooltipText != null)
            {
                tooltipText.text = text;
            }
            else
            {
                return;
            }

            tooltipPanel.gameObject.SetActive(true);
            UpdateTooltipPosition();
        }

        public void HideTooltip()
        {
            if (tooltipPanel != null)
            {
                tooltipPanel.gameObject.SetActive(false);
            }
        }

        private void EnsureTooltip()
        {
            if (tooltipPanel != null || hudRoot == null)
            {
                return;
            }

            EnsureUiResources();

            tooltipPanel = CreatePanel("TooltipPanel", hudRoot, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 1f), new Vector2(200f, 30f), Vector2.zero,
                new Color(0.06f, 0.08f, 0.12f, 0.95f));
            tooltipPanel.gameObject.SetActive(false);

            tooltipText = CreateLabel("TooltipText", tooltipPanel, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), new Vector2(0f, 0f), 14,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, true);

            // Make sure tooltip renders on top
            var canvas = tooltipPanel.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            tooltipPanel.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }

        private void UpdateTooltipPosition()
        {
            if (tooltipPanel == null || hudRoot == null)
            {
                return;
            }

            Vector2 mousePos = Input.mousePosition;
            var canvas = hudCanvas != null ? hudCanvas : hudRoot.GetComponentInParent<Canvas>();

            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                tooltipPanel.position = mousePos + tooltipOffset;
                return;
            }

            var cam = canvas.worldCamera != null ? canvas.worldCamera : (playerCamera != null ? playerCamera : Camera.main);
            if (cam == null)
            {
                tooltipPanel.position = mousePos + tooltipOffset;
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot, mousePos, cam, out Vector2 localPoint))
            {
                tooltipPanel.localPosition = localPoint + tooltipOffset;
            }
            else
            {
                tooltipPanel.position = mousePos + tooltipOffset;
            }
        }

        private void Update()
        {
            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f && messageUiText != null)
                {
                    messageUiText.gameObject.SetActive(false);
                }
            }

            if (dragSource == DragSourceType.None)
            {
                if (dragIcon != null && dragIcon.gameObject.activeSelf)
                {
                    dragIcon.gameObject.SetActive(false);
                }

                if (dragActionLabel != null && dragActionLabel.gameObject.activeSelf)
                {
                    dragActionLabel.gameObject.SetActive(false);
                }
            }

            if (dragSource != DragSourceType.None && manager != null && !manager.BackpackOpen)
            {
                EndDrag(false);
            }

            if (tooltipPanel != null && tooltipPanel.gameObject.activeSelf)
            {
                UpdateTooltipPosition();
            }

            UpdateHud();
        }

        private void OnGUI()
        {
            if (manager == null)
            {
                return;
            }

            if (manager.InventoryOpen)
            {
                DrawInventory();
            }

            if (manager.StageManager != null && manager.StageManager.IsSelectingAdjustment)
            {
                DrawAdjustments();
            }
        }

        private void BuildHud()
        {
            if (hudCanvas != null)
            {
                return;
            }

            EnsureUiResources();

            var canvasGo = new GameObject("HUDCanvas");
            canvasGo.transform.SetParent(transform, false);
            hudCanvas = canvasGo.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 100;
            hudCanvas.pixelPerfect = true;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            hudRoot = canvasGo.GetComponent<RectTransform>();

            BuildTopBar();
            BuildLeftPanel();
            BuildRightPanel();
            BuildInventoryPanel();
            BuildInteractPrompt();
            BuildCrosshair();
            BuildMessage();
            BuildBackpackPanel();
            BuildDragIcon();
            BuildStaminaBar();
            BuildItemUseBar();
        }

        private void EnsureUiResources()
        {
            if (uiFont == null)
            {
                uiFont = Resources.Load<Font>("Fonts/DINCondensedBold");
                if (uiFont == null)
                {
                    uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
            }

            if (uiSprite == null)
            {
                uiSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                    new Vector2(0.5f, 0.5f));
            }
        }

        private void BuildTopBar()
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var topPanel = CreatePanel("TopPanel", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(440f, 78f), new Vector2(0f, -18f), panelColor);

            stageNameText = CreateLabel("StageName", topPanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(260f, 28f), new Vector2(18f, -8f), 24,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.UpperLeft, true);

            stageStoryText = CreateLabel("StageStory", topPanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(300f, 22f), new Vector2(18f, -36f), 16,
                new Color(0.75f, 0.78f, 0.82f, 1f), TextAnchor.UpperLeft, true);

            timeText = CreateLabel("Timer", topPanel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(110f, 40f), new Vector2(-18f, -20f), 32,
                new Color(0.98f, 0.88f, 0.38f, 1f), TextAnchor.MiddleRight, true);
        }

        private void BuildLeftPanel()
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var leftPanel = CreatePanel("LeftPanel", hudRoot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(340f, 160f), new Vector2(24f, 20f), panelColor);

            shieldText = CreateLabel("ShieldText", leftPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(200f, 24f), new Vector2(18f, 116f), 22,
                new Color(0.5f, 0.8f, 1f, 1f), TextAnchor.LowerLeft, true);

            CreateBar(leftPanel, new Vector2(18f, 100f), new Vector2(260f, 10f),
                new Color(0.12f, 0.2f, 0.28f, 0.9f), new Color(0.45f, 0.8f, 1f, 1f), out shieldBarFill);

            hpText = CreateLabel("HPText", leftPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(200f, 28f), new Vector2(18f, 68f), 30,
                new Color(0.96f, 0.92f, 0.56f, 1f), TextAnchor.LowerLeft, true);

            CreateBar(leftPanel, new Vector2(18f, 50f), new Vector2(260f, 14f),
                new Color(0.25f, 0.22f, 0.12f, 0.9f), new Color(0.96f, 0.92f, 0.56f, 1f), out hpBarFill);
        }

        private void BuildRightPanel()
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var rightPanel = CreatePanel("RightPanel", hudRoot, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(320f, 120f), new Vector2(-24f, 20f), panelColor);

            weaponText = CreateLabel("WeaponText", rightPanel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(200f, 24f), new Vector2(-18f, -10f), 20,
                new Color(0.85f, 0.86f, 0.9f, 1f), TextAnchor.UpperRight, true);

            ammoText = CreateLabel("AmmoText", rightPanel, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(120f, 52f), new Vector2(-18f, 40f), 48,
                new Color(0.98f, 0.88f, 0.38f, 1f), TextAnchor.LowerRight, true);

            reserveText = CreateLabel("ReserveText", rightPanel, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(120f, 24f), new Vector2(-18f, 18f), 22,
                new Color(0.85f, 0.86f, 0.9f, 1f), TextAnchor.LowerRight, true);

            grenadeText = CreateLabel("GrenadeText", rightPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(180f, 22f), new Vector2(18f, 18f), 18,
                new Color(0.75f, 0.78f, 0.82f, 1f), TextAnchor.LowerLeft, true);

            overrideText = CreateLabel("OverrideText", rightPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(180f, 22f), new Vector2(18f, 40f), 18,
                new Color(0.75f, 0.78f, 0.82f, 1f), TextAnchor.LowerLeft, true);
        }

        private void BuildInteractPrompt()
        {
            var promptPanel = CreatePanel("InteractPanel", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(320f, 36f), new Vector2(0f, 120f),
                new Color(0.05f, 0.07f, 0.1f, 0.6f));

            interactText = CreateLabel("InteractText", promptPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(300f, 24f), Vector2.zero, 20,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, true);
            promptPanel.gameObject.SetActive(false);
        }

        private void BuildCrosshair()
        {
            var crosshairGo = new GameObject("Crosshair");
            crosshairGo.transform.SetParent(hudRoot, false);
            crosshair = crosshairGo.AddComponent<RectTransform>();
            crosshair.anchorMin = new Vector2(0.5f, 0.5f);
            crosshair.anchorMax = new Vector2(0.5f, 0.5f);
            crosshair.pivot = new Vector2(0.5f, 0.5f);
            crosshair.sizeDelta = new Vector2(20f, 20f);

            CreateCrosshairDot(crosshair, new Vector2(2f, 2f));
            crosshairTop = CreateCrosshairLine("CrosshairLineTop", crosshair, new Vector2(0f, 8f), new Vector2(2f, 6f));
            crosshairBottom = CreateCrosshairLine("CrosshairLineBottom", crosshair, new Vector2(0f, -8f), new Vector2(2f, 6f));
            crosshairRight = CreateCrosshairLine("CrosshairLineRight", crosshair, new Vector2(8f, 0f), new Vector2(6f, 2f));
            crosshairLeft = CreateCrosshairLine("CrosshairLineLeft", crosshair, new Vector2(-8f, 0f), new Vector2(6f, 2f));
            CacheCrosshairLines();
        }

        private void BuildMessage()
        {
            var messagePanel = CreatePanel("MessagePanel", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(420f, 36f), new Vector2(0f, -100f),
                new Color(0.05f, 0.07f, 0.1f, 0.6f));

            messageUiText = CreateLabel("MessageText", messagePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(400f, 24f), Vector2.zero, 20,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, true);
            messagePanel.gameObject.SetActive(false);
        }

        private void BuildBackpackPanel()
        {
            if (backpackPanel != null)
            {
                if (equipmentPanel == null)
                {
                    EnsureUiResources();
                    BuildEquipmentPanel();
                }
                return;
            }

            EnsureUiResources();

            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.75f);
            backpackPanel = CreatePanel("BackpackPanel", hudRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(640f, 360f), Vector2.zero, panelColor);

            CreateLabel("BackpackTitle", backpackPanel, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(480f, 32f), new Vector2(0f, -18f), 24,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, true).text = "BACKPACK";

            var gridGo = new GameObject("BackpackGrid");
            gridGo.transform.SetParent(backpackPanel, false);
            backpackGridRoot = gridGo.AddComponent<RectTransform>();
            backpackGridRoot.anchorMin = new Vector2(0.5f, 0.5f);
            backpackGridRoot.anchorMax = new Vector2(0.5f, 0.5f);
            backpackGridRoot.pivot = new Vector2(0.5f, 0.5f);
            backpackGridRoot.sizeDelta = new Vector2(440f, 260f);
            backpackGridRoot.anchoredPosition = new Vector2(-80f, -10f);

            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(84f, 84f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            int slotCount = GameConfig.BackpackSlotCount;
            backpackSlotIcons = new Image[slotCount];
            backpackSlotCounts = new Text[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                var slotGo = new GameObject("BackpackSlot" + (i + 1));
                slotGo.transform.SetParent(backpackGridRoot, false);

                var slotImage = slotGo.AddComponent<Image>();
                slotImage.sprite = uiSprite;
                slotImage.color = new Color(0.08f, 0.1f, 0.14f, 0.65f);
                slotImage.raycastTarget = true;

                var slotUi = slotGo.AddComponent<BackpackSlotUI>();
                slotUi.Ui = this;
                slotUi.SlotIndex = i;

                backpackSlotIcons[i] = CreateCenteredIcon("SlotIcon" + (i + 1), slotGo.transform, new Vector2(46f, 46f));
                backpackSlotCounts[i] = CreateLabel("SlotCount" + (i + 1), slotGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(1f, 0f), new Vector2(60f, 20f), new Vector2(-6f, 6f), 16,
                    new Color(0.98f, 0.88f, 0.38f, 1f), TextAnchor.LowerRight, true);
                backpackSlotCounts[i].gameObject.SetActive(false);
            }

            BuildEquipmentPanel();

            backpackPanel.gameObject.SetActive(false);
        }

        private void BuildEquipmentPanel()
        {
            if (backpackPanel == null || equipmentPanel != null)
            {
                return;
            }

            equipmentPanel = CreatePanel("EquipmentPanel", backpackPanel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(140f, 260f), new Vector2(-20f, -10f),
                new Color(0.06f, 0.08f, 0.12f, 0.85f));

            CreateLabel("EquipmentTitle", equipmentPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(120f, 20f), new Vector2(0f, -8f), 16,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.UpperCenter, true).text = "EQUIPMENT";

            string[] slotNames = { "HELMET", "ARMOR", "LEGGINGS" };
            for (int i = 0; i < equipmentSlotIcons.Length; i++)
            {
                var slotGo = new GameObject("EquipmentSlot" + slotNames[i]);
                slotGo.transform.SetParent(equipmentPanel, false);

                var rect = slotGo.AddComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(88f, 88f);
                rect.anchoredPosition = new Vector2(0f, -36f - i * 88f);

                var slotImage = slotGo.AddComponent<Image>();
                slotImage.sprite = uiSprite;
                slotImage.color = new Color(0.08f, 0.1f, 0.14f, 0.65f);
                slotImage.raycastTarget = true;

                var slotUi = slotGo.AddComponent<EquipmentSlotUI>();
                slotUi.Ui = this;
                slotUi.SlotType = (EquipmentSlotType)i;

                equipmentSlotIcons[i] = CreateCenteredIcon("EquipIcon" + slotNames[i], slotGo.transform, new Vector2(46f, 46f));
                equipmentSlotLabels[i] = CreateLabel("EquipLabel" + slotNames[i], slotGo.transform, new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(100f, 16f), new Vector2(0f, -6f), 12,
                    new Color(0.85f, 0.88f, 0.92f, 1f), TextAnchor.UpperCenter, true);
                equipmentSlotLabels[i].text = slotNames[i];

                equipmentSlotItemTexts[i] = CreateLabel("EquipItem" + slotNames[i], slotGo.transform, new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(90f, 18f), new Vector2(0f, 4f), 12,
                    new Color(0.95f, 0.95f, 0.95f, 0.9f), TextAnchor.LowerCenter, true);
                equipmentSlotItemTexts[i].text = "EMPTY";
            }
        }

        private void BuildDragIcon()
        {
            if (dragIcon != null)
            {
                return;
            }

            EnsureUiResources();

            var iconGo = new GameObject("DragIcon");
            iconGo.transform.SetParent(hudRoot, false);
            var rect = iconGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(40f, 40f);

            dragIcon = iconGo.AddComponent<Image>();
            dragIcon.sprite = uiSprite;
            dragIcon.color = new Color(1f, 1f, 1f, 0.95f);
            dragIcon.raycastTarget = false;

            var group = iconGo.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Ensure drag icon renders on top of other UI
            var canvas = iconGo.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 200;
            iconGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            iconGo.SetActive(false);
            EnsureDragActionLabel();
        }

        private void BuildStaminaBar()
        {
            if (staminaPanel != null)
            {
                return;
            }

            EnsureUiResources();

            staminaPanel = CreatePanel("StaminaPanel", hudRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(260f, 18f), Vector2.zero,
                new Color(0.05f, 0.07f, 0.1f, 0.7f));

            CreateBar(staminaPanel, new Vector2(10f, 5f), new Vector2(240f, 8f),
                new Color(0.08f, 0.1f, 0.14f, 0.9f), new Color(0.3f, 0.88f, 0.45f, 1f), out staminaFill);

            staminaPanel.gameObject.SetActive(false);
        }

        private void BuildItemUseBar()
        {
            if (itemUsePanel != null)
            {
                return;
            }

            EnsureUiResources();

            itemUsePanel = CreatePanel("ItemUsePanel", hudRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(260f, 18f), new Vector2(0f, -120f),
                new Color(0.05f, 0.07f, 0.1f, 0.7f));

            CreateBar(itemUsePanel, new Vector2(10f, 5f), new Vector2(240f, 8f),
                new Color(0.08f, 0.1f, 0.14f, 0.9f), new Color(0.98f, 0.88f, 0.38f, 1f), out itemUseFill);

            itemUsePanel.gameObject.SetActive(false);
        }

        private void BindHudReferences()
        {
            var refs = Object.FindObjectsByType<HudReferences>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (refs == null || refs.Length == 0)
            {
                return;
            }

            HudReferences best = null;
            int bestScore = int.MinValue;
            foreach (var candidate in refs)
            {
                if (!IsHudReferencesUsable(candidate))
                {
                    continue;
                }

                int score = ScoreHudReferences(candidate);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (best == null)
            {
                return;
            }

            hudRefs = best;
            EnsureHudVisible(hudRefs);
            ConfigureHudBar(hudRefs.HpBarFill);
            ConfigureHudBar(hudRefs.ShieldBarFill);
            ApplyHudReferences(hudRefs);
        }

        private int ScoreHudReferences(HudReferences refs)
        {
            int score = 0;

            var canvas = refs.Canvas != null ? refs.Canvas : refs.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.isActiveAndEnabled && canvas.gameObject.activeInHierarchy)
            {
                score += 4;
            }
            if (canvas != null && canvas.gameObject.name == "HUDCanvas")
            {
                score += 100;
            }
            if (canvas != null && canvas.gameObject.name.Contains("HUD"))
            {
                score += 3;
            }
            if (refs.gameObject.name.Contains("HUD"))
            {
                score += 2;
            }

            if (refs.transform.IsChildOf(transform))
            {
                score += 2;
            }

            if (refs.gameObject.activeInHierarchy)
            {
                score += 1;
            }

            if (refs.Root != null && refs.Root.gameObject.activeInHierarchy)
            {
                score += 1;
            }

            return score;
        }

        private static bool IsHudReferencesUsable(HudReferences refs)
        {
            if (refs == null)
            {
                return false;
            }

            var rootCandidate = refs.Root != null ? refs.Root : refs.GetComponent<RectTransform>();
            if (rootCandidate == null)
            {
                return false;
            }

            var canvasCandidate = refs.Canvas != null ? refs.Canvas : refs.GetComponentInParent<Canvas>();
            if (canvasCandidate == null)
            {
                return false;
            }

            // Require at least one health/shield visual to be wired up.
            return refs.HpText != null || refs.ShieldText != null || refs.HpBarFill != null || refs.ShieldBarFill != null;
        }

        private void EnsureHudVisible(HudReferences refs)
        {
            if (refs == null)
            {
                return;
            }

            var canvas = refs.Canvas != null ? refs.Canvas : refs.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                if (!canvas.gameObject.activeSelf)
                {
                    canvas.gameObject.SetActive(true);
                }
                canvas.enabled = true;
            }

            var root = refs.Root != null ? refs.Root : refs.GetComponent<RectTransform>();
            if (root != null && !root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
            }

            if (root != null)
            {
                // Make sure UI can receive pointer events.
                var group = root.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    group.interactable = true;
                    group.blocksRaycasts = true;
                }
            }
        }

        private void ConfigureHudBar(Image barFill)
        {
            if (barFill == null)
            {
                return;
            }

            EnsureUiResources();

            if (barFill.sprite == null && uiSprite != null)
            {
                barFill.sprite = uiSprite;
            }

            barFill.enabled = true;

            // Some scene-prefab bars may be plain images; make fillAmount meaningful.
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillOrigin = 0;
            barFill.fillClockwise = true;
        }

        private void SetBarFill(Image barFill, float normalized)
        {
            if (barFill == null)
            {
                return;
            }

            normalized = Mathf.Clamp01(normalized);
            barFill.fillAmount = normalized;

            // If the image is not actually configured as a filled image in the scene,
            // fall back to resizing its width so the bar still updates visually.
            if (barFill.type == Image.Type.Filled)
            {
                return;
            }

            var rect = barFill.rectTransform;
            if (rect == null)
            {
                return;
            }

            if (!barBaseWidths.TryGetValue(barFill, out float baseWidth) || baseWidth <= 0f)
            {
                baseWidth = rect.rect.width;
                if (baseWidth <= 0f)
                {
                    baseWidth = rect.sizeDelta.x;
                }

                if (baseWidth <= 0f)
                {
                    return;
                }

                barBaseWidths[barFill] = baseWidth;
            }

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, baseWidth * normalized);
        }

        private void DisableOtherHudCanvases(HudReferences[] refs, HudReferences selected)
        {
            if (refs == null)
            {
                return;
            }

            var selectedCanvas = selected != null
                ? (selected.Canvas != null ? selected.Canvas : selected.GetComponentInParent<Canvas>())
                : null;

            foreach (var candidate in refs)
            {
                if (candidate == null || candidate == selected)
                {
                    continue;
                }

                var canvas = candidate.Canvas != null ? candidate.Canvas : candidate.GetComponentInParent<Canvas>();
                if (canvas != null && canvas != selectedCanvas)
                {
                    canvas.enabled = false;
                }
            }
        }

        private void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventGo.AddComponent<InputSystemUIInputModule>();
#else
            eventGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private void EnsureBackpackUi()
        {
            if ((backpackPanel != null && equipmentPanel != null) || hudRoot == null)
            {
                return;
            }

            BuildBackpackPanel();
            if (hudRefs != null)
            {
                hudRefs.BackpackPanel = backpackPanel;
                hudRefs.BackpackGridRoot = backpackGridRoot;
                hudRefs.BackpackSlotIcons = backpackSlotIcons;
                hudRefs.BackpackSlotCounts = backpackSlotCounts;
                hudRefs.EquipmentPanel = equipmentPanel;
                hudRefs.EquipmentSlotIcons = equipmentSlotIcons;
                hudRefs.EquipmentSlotLabels = equipmentSlotLabels;
                hudRefs.EquipmentSlotItemTexts = equipmentSlotItemTexts;
            }
        }

        private void EnsureItemUseBar()
        {
            if (itemUsePanel != null || hudRoot == null)
            {
                return;
            }

            BuildItemUseBar();
            if (hudRefs != null)
            {
                hudRefs.ItemUsePanel = itemUsePanel;
                hudRefs.ItemUseFill = itemUseFill;
            }
        }

        private void EnsureDragIcon()
        {
            if (dragIcon != null || hudRoot == null)
            {
                return;
            }

            BuildDragIcon();
            if (hudRefs != null)
            {
                hudRefs.DragIcon = dragIcon;
            }
        }

        private void EnsureDragActionLabel()
        {
            if (dragActionLabel != null || dragIcon == null)
            {
                return;
            }

            EnsureUiResources();

            var existing = dragIcon.transform.Find("DragActionLabel");
            if (existing != null)
            {
                dragActionLabel = existing.GetComponent<Text>();
                if (dragActionLabel != null)
                {
                    return;
                }
            }

            dragActionLabel = CreateLabel("DragActionLabel", dragIcon.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(120f, 28f), new Vector2(40f, -10f), 18,
                dragDropColor, TextAnchor.UpperLeft, true);
            dragActionLabel.text = "";
            dragActionLabel.gameObject.SetActive(false);
        }

        private void EnsureStaminaBar()
        {
            if (staminaPanel != null || hudRoot == null)
            {
                return;
            }

            BuildStaminaBar();
            if (hudRefs != null)
            {
                hudRefs.StaminaPanel = staminaPanel;
                hudRefs.StaminaFill = staminaFill;
            }
        }

        private void BindSlotHandlers()
        {
            if (hudRoot == null)
            {
                return;
            }

            var inventorySlots = hudRoot.GetComponentsInChildren<InventorySlotUI>(true);
            foreach (var slot in inventorySlots)
            {
                slot.Ui = this;
            }

            var backpackSlots = hudRoot.GetComponentsInChildren<BackpackSlotUI>(true);
            foreach (var slot in backpackSlots)
            {
                slot.Ui = this;
            }

            var equipmentSlots = hudRoot.GetComponentsInChildren<EquipmentSlotUI>(true);
            foreach (var slot in equipmentSlots)
            {
                slot.Ui = this;
            }

            if ((inventorySlots == null || inventorySlots.Length == 0) && inventorySlotTexts != null && inventorySlotTexts.Length > 0)
            {
                EnsureUiResources();
                for (int i = 0; i < inventorySlotTexts.Length; i++)
                {
                    var slotText = inventorySlotTexts[i];
                    if (slotText == null)
                    {
                        continue;
                    }

                    var slotRoot = slotText.transform.parent != null ? slotText.transform.parent.gameObject : slotText.gameObject;
                    var slotUi = slotRoot.GetComponent<InventorySlotUI>();
                    if (slotUi == null)
                    {
                        slotUi = slotRoot.AddComponent<InventorySlotUI>();
                    }
                    slotUi.Ui = this;
                    slotUi.SlotIndex = i;

                    // Ensure slot has an Image component for raycasting
                    var slotImage = slotRoot.GetComponent<Image>();
                    if (slotImage == null)
                    {
                        slotImage = slotRoot.AddComponent<Image>();
                        slotImage.color = new Color(0f, 0f, 0f, 0f); // Transparent
                    }
                    slotImage.raycastTarget = true;

                    if (inventorySlotIcons != null && i < inventorySlotIcons.Length && inventorySlotIcons[i] == null)
                    {
                        inventorySlotIcons[i] = CreateSlotIcon("SlotIcon" + (i + 1), slotText.transform, new Vector2(0f, 0.5f),
                            new Vector2(1f, 0.5f), new Vector2(24f, 24f), new Vector2(-8f, 0f));
                    }
                }
            }
        }

        private void CreateRuntimeReferences()
        {
            if (hudCanvas == null)
            {
                return;
            }

            hudRefs = hudCanvas.GetComponent<HudReferences>();
            if (hudRefs == null)
            {
                hudRefs = hudCanvas.gameObject.AddComponent<HudReferences>();
            }

            hudRefs.Canvas = hudCanvas;
            hudRefs.Root = hudRoot;
            hudRefs.StageNameText = stageNameText;
            hudRefs.StageStoryText = stageStoryText;
            hudRefs.TimeText = timeText;
            hudRefs.HpText = hpText;
            hudRefs.ShieldText = shieldText;
            hudRefs.HpBarFill = hpBarFill;
            hudRefs.ShieldBarFill = shieldBarFill;
            hudRefs.WeaponText = weaponText;
            hudRefs.AmmoText = ammoText;
            hudRefs.ReserveText = reserveText;
            hudRefs.GrenadeText = grenadeText;
            hudRefs.OverrideText = overrideText;
            hudRefs.InteractText = interactText;
            hudRefs.MessageText = messageUiText;
            hudRefs.Crosshair = crosshair;
            hudRefs.InventorySlotTexts = inventorySlotTexts;
            hudRefs.InventorySlotIcons = inventorySlotIcons;
            hudRefs.InventorySlotNumberTexts = inventorySlotNumberTexts;
            hudRefs.BackpackPanel = backpackPanel;
            hudRefs.BackpackGridRoot = backpackGridRoot;
            hudRefs.BackpackSlotIcons = backpackSlotIcons;
            hudRefs.BackpackSlotCounts = backpackSlotCounts;
            hudRefs.EquipmentPanel = equipmentPanel;
            hudRefs.EquipmentSlotIcons = equipmentSlotIcons;
            hudRefs.EquipmentSlotLabels = equipmentSlotLabels;
            hudRefs.EquipmentSlotItemTexts = equipmentSlotItemTexts;
            hudRefs.DragIcon = dragIcon;
            hudRefs.StaminaPanel = staminaPanel;
            hudRefs.StaminaFill = staminaFill;
            hudRefs.ItemUsePanel = itemUsePanel;
            hudRefs.ItemUseFill = itemUseFill;
            hudRefs.TooltipPanel = tooltipPanel;
            hudRefs.TooltipText = tooltipText;
            hudRefs.TooltipTextTMP = tooltipTextTMP;
            hudRefs.TooltipOffset = tooltipOffset;
            hudRefs.WeaponFormat = weaponFormat;
            hudRefs.GrenadeFormat = grenadeFormat;
            hudRefs.OverrideFormat = overrideFormat;
            hudRefs.InteractFormat = interactFormat;
            hudRefs.Slot1Format = slot1Format;
            hudRefs.Slot2Format = slot2Format;
            hudRefs.Slot3Format = slot3Format;
            hudRefs.Slot4Format = slot4Format;
            hudRefs.Slot5Format = slot5Format;
            hudRefs.EmptyWeaponLabel = emptyWeaponLabel;
            hudRefs.UppercaseInventoryLabels = uppercaseInventoryLabels;
            hudRefs.InventoryBaseColor = inventoryBaseColor;
            hudRefs.InventoryActiveColor = inventoryActiveColor;
        }

        private void ApplyHudReferences(HudReferences refs)
        {
            hudCanvas = refs.Canvas != null ? refs.Canvas : refs.GetComponent<Canvas>();
            hudRoot = refs.Root != null ? refs.Root : refs.GetComponent<RectTransform>();

            stageNameText = refs.StageNameText;
            stageStoryText = refs.StageStoryText;
            timeText = refs.TimeText;
            hpText = refs.HpText;
            shieldText = refs.ShieldText;
            hpBarFill = refs.HpBarFill;
            shieldBarFill = refs.ShieldBarFill;
            ConfigureHudBar(hpBarFill);
            ConfigureHudBar(shieldBarFill);
            weaponText = refs.WeaponText;
            ammoText = refs.AmmoText;
            reserveText = refs.ReserveText;
            grenadeText = refs.GrenadeText;
            overrideText = refs.OverrideText;
            interactText = refs.InteractText;
            messageUiText = refs.MessageText;
            crosshair = refs.Crosshair;
            CacheCrosshairLines();
            if (refs.InventorySlotTexts != null && refs.InventorySlotTexts.Length == 5)
            {
                inventorySlotTexts = refs.InventorySlotTexts;
            }
            if (refs.InventorySlotIcons != null && refs.InventorySlotIcons.Length == 5)
            {
                inventorySlotIcons = refs.InventorySlotIcons;
            }
            if (refs.InventorySlotNumberTexts != null && refs.InventorySlotNumberTexts.Length == 5)
            {
                inventorySlotNumberTexts = refs.InventorySlotNumberTexts;
            }

            backpackPanel = refs.BackpackPanel;
            backpackGridRoot = refs.BackpackGridRoot;
            if (refs.BackpackSlotIcons != null && refs.BackpackSlotIcons.Length > 0)
            {
                backpackSlotIcons = refs.BackpackSlotIcons;
            }
            if (refs.BackpackSlotCounts != null && refs.BackpackSlotCounts.Length > 0)
            {
                backpackSlotCounts = refs.BackpackSlotCounts;
            }
            equipmentPanel = refs.EquipmentPanel;
            if (refs.EquipmentSlotIcons != null && refs.EquipmentSlotIcons.Length > 0)
            {
                equipmentSlotIcons = refs.EquipmentSlotIcons;
            }
            if (refs.EquipmentSlotLabels != null && refs.EquipmentSlotLabels.Length > 0)
            {
                equipmentSlotLabels = refs.EquipmentSlotLabels;
            }
            if (refs.EquipmentSlotItemTexts != null && refs.EquipmentSlotItemTexts.Length > 0)
            {
                equipmentSlotItemTexts = refs.EquipmentSlotItemTexts;
            }
            dragIcon = refs.DragIcon;
            if (dragIcon != null)
            {
                dragIcon.gameObject.SetActive(false);
            }
            staminaPanel = refs.StaminaPanel;
            staminaFill = refs.StaminaFill;
            itemUsePanel = refs.ItemUsePanel;
            itemUseFill = refs.ItemUseFill;
            tooltipPanel = refs.TooltipPanel;
            tooltipText = refs.TooltipText;
            tooltipTextTMP = refs.TooltipTextTMP;
            tooltipOffset = refs.TooltipOffset;

            EnsureDragActionLabel();
            if (dragActionLabel != null)
            {
                dragActionLabel.gameObject.SetActive(false);
            }

            weaponFormat = refs.WeaponFormat;
            grenadeFormat = refs.GrenadeFormat;
            overrideFormat = refs.OverrideFormat;
            interactFormat = refs.InteractFormat;
            slot1Format = refs.Slot1Format;
            slot2Format = refs.Slot2Format;
            slot3Format = refs.Slot3Format;
            slot4Format = refs.Slot4Format;
            slot5Format = refs.Slot5Format;
            emptyWeaponLabel = refs.EmptyWeaponLabel;
            uppercaseInventoryLabels = refs.UppercaseInventoryLabels;
            inventoryBaseColor = refs.InventoryBaseColor;
            inventoryActiveColor = refs.InventoryActiveColor;
        }

        private void UpdateHud()
        {
            if (manager == null || hudRoot == null)
            {
                return;
            }

            var stats = manager.PlayerStats;
            var stage = manager.StageManager;
            var inventory = manager.Inventory;
            var combat = manager.Combat;
            var interaction = manager.Interaction;

            if (stage != null)
            {
                if (stageNameText != null)
                {
                    stageNameText.text = stage.CurrentStageName ?? "";
                }
                if (stageStoryText != null)
                {
                    stageStoryText.text = stage.CurrentStory ?? "";
                }
                if (timeText != null)
                {
                    timeText.text = stage.RemainingTime.ToString("00.0");
                }
            }
            else
            {
                if (stageNameText != null)
                {
                    stageNameText.text = "Time Shooter";
                }
                if (stageStoryText != null)
                {
                    stageStoryText.text = "";
                }
                if (timeText != null)
                {
                    timeText.text = "--";
                }
            }

            if (stats != null)
            {
                if (hpText != null)
                {
                    hpText.text = Mathf.CeilToInt(stats.CurrentHealth).ToString();
                }
                if (shieldText != null)
                {
                    shieldText.text = Mathf.CeilToInt(stats.CurrentShield).ToString();
                }

                float hpNormalized = Mathf.Clamp01(stats.CurrentHealth / Mathf.Max(1f, stats.MaxHealth));
                float shieldNormalized = Mathf.Clamp01(stats.CurrentShield / Mathf.Max(1f, stats.ShieldMax));
                SetBarFill(hpBarFill, hpNormalized);
                SetBarFill(shieldBarFill, shieldNormalized);
            }

            if (inventory != null && combat != null)
            {
                if (combat.IsEmptySlotSelected)
                {
                    if (weaponText != null)
                    {
                        weaponText.text = "";
                    }
                    if (ammoText != null)
                    {
                        ammoText.text = "";
                    }
                    if (reserveText != null)
                    {
                        reserveText.text = "";
                    }
                }
                else if (combat.IsGrenadeMode)
                {
                    if (weaponText != null)
                    {
                        int slotNumber = combat.ActiveQuickSlot >= 0 ? combat.ActiveQuickSlot + 1 : 0;
                        weaponText.text = FormatText(weaponFormat, "GRENADE", 0, slotNumber, null);
                    }
                    if (ammoText != null)
                    {
                        ammoText.text = inventory.GrenadeCount.ToString();
                    }
                    if (reserveText != null)
                    {
                        reserveText.text = "";
                    }
                }
                else if (combat.IsItemMode)
                {
                    var itemConfig = GameConfig.GetItemConfig(combat.ActiveItemId);
                    int itemCount = inventory.GetItemCount(combat.ActiveItemId);
                    if (weaponText != null)
                    {
                        if (itemCount > 0)
                        {
                            string itemName = itemConfig.Name.ToUpperInvariant();
                            int slotNumber = combat.ActiveQuickSlot >= 0 ? combat.ActiveQuickSlot + 1 : 0;
                            weaponText.text = FormatText(weaponFormat, itemName, 0, slotNumber, null);
                        }
                        else
                        {
                            weaponText.text = "";
                        }
                    }
                    if (ammoText != null)
                    {
                        ammoText.text = itemCount > 0 ? itemCount.ToString() : "";
                    }
                    if (reserveText != null)
                    {
                        reserveText.text = "";
                    }
                }
                else
                {
                    var weapon = inventory.GetWeaponSlot(combat.ActiveWeaponSlot);
                    if (weaponText != null)
                    {
                        string weaponName = weapon != null ? weapon.Config.Name.ToUpperInvariant() : "";
                        int weaponSlotNumber = combat.ActiveQuickSlot >= 0 ? combat.ActiveQuickSlot + 1 : combat.ActiveWeaponSlot + 1;
                        weaponText.text = FormatText(weaponFormat, weaponName, 0, weaponSlotNumber, null);
                    }
                    if (ammoText != null)
                    {
                        ammoText.text = weapon != null ? weapon.CurrentAmmo.ToString() : "0";
                    }
                    if (reserveText != null)
                    {
                        reserveText.text = weapon != null ? "/ " + weapon.ReserveAmmo.ToString() : "";
                    }
                }
            }

            if (inventory != null)
            {
                if (grenadeText != null)
                {
                    grenadeText.text = FormatText(grenadeFormat, string.Empty, inventory.GrenadeCount, 0, null);
                }
                if (overrideText != null)
                {
                    overrideText.text = FormatText(overrideFormat, string.Empty, inventory.OverrideCharges, 0, null);
                }
            }

            UpdateInventorySlots(inventory, combat);
            UpdateBackpackSlots(inventory);
            UpdateEquipmentSlots(inventory);

            bool hasInteract = interaction != null && interaction.Current != null;
            if (interactText != null)
            {
                interactText.transform.parent.gameObject.SetActive(hasInteract);
                if (hasInteract)
                {
                    interactText.text = FormatText(interactFormat, string.Empty, 0, 0, interaction.Current.Prompt);
                }
            }

            if (crosshair != null)
            {
                crosshair.gameObject.SetActive(!manager.InventoryOpen && !manager.BackpackOpen &&
                    !(manager.StageManager != null && manager.StageManager.IsSelectingAdjustment));
                UpdateCrosshairSpread(combat);
            }

            if (messageUiText != null && messageTimer > 0f)
            {
                messageUiText.text = messageText;
                messageUiText.transform.parent.gameObject.SetActive(true);
            }

            if (backpackPanel != null)
            {
                backpackPanel.gameObject.SetActive(manager.BackpackOpen);
            }

            if (!manager.BackpackOpen)
            {
                HideTooltip();
            }

            // Temporarily hide equipment panel
            if (equipmentPanel != null)
            {
                equipmentPanel.gameObject.SetActive(false);
            }

            if (staminaPanel != null)
            {
                bool showStamina = manager.PlayerController != null && manager.PlayerController.IsSprinting;
                staminaPanel.gameObject.SetActive(showStamina);
                if (showStamina && staminaFill != null)
                {
                    staminaFill.fillAmount = Mathf.Clamp01(manager.PlayerController.SprintRemaining / GameConfig.SprintDuration);
                }
            }

            if (itemUsePanel != null)
            {
                bool showUse = combat != null && combat.IsUsingItem;
                itemUsePanel.gameObject.SetActive(showUse);
                if (showUse && itemUseFill != null)
                {
                    itemUseFill.fillAmount = combat.ItemUseProgress;
                }
            }
        }

        private RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 size, Vector2 position, Color color)
        {
            var panelGo = new GameObject(name);
            panelGo.transform.SetParent(parent, false);
            var rect = panelGo.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var image = panelGo.AddComponent<Image>();
            image.sprite = uiSprite;
            image.color = color;
            image.raycastTarget = false;

            return rect;
        }

        private Text CreateLabel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 size, Vector2 position, int fontSize, Color color, TextAnchor alignment, bool outline)
        {
            var labelGo = new GameObject(name);
            labelGo.transform.SetParent(parent, false);
            var rect = labelGo.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var text = labelGo.AddComponent<Text>();
            text.font = uiFont;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            if (outline)
            {
                var outlineComp = labelGo.AddComponent<Outline>();
                outlineComp.effectColor = new Color(0f, 0f, 0f, 0.7f);
                outlineComp.effectDistance = new Vector2(1f, -1f);
            }

            return text;
        }

        private TMP_Text CreateTMPLabel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 size, Vector2 position, int fontSize, Color color, TextAlignmentOptions alignment, bool outline)
        {
            var labelGo = new GameObject(name);
            labelGo.transform.SetParent(parent, false);
            var rect = labelGo.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var text = labelGo.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;

            if (outline)
            {
                text.outlineWidth = 0.15f;
                text.outlineColor = new Color32(0, 0, 0, 180);
            }

            return text;
        }

        private void CreateBar(Transform parent, Vector2 position, Vector2 size, Color bgColor, Color fillColor, out Image fill)
        {
            var bgGo = new GameObject("BarBg");
            bgGo.transform.SetParent(parent, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(0f, 0f);
            bgRect.pivot = new Vector2(0f, 0f);
            bgRect.sizeDelta = size;
            bgRect.anchoredPosition = position;

            var bgImage = bgGo.AddComponent<Image>();
            bgImage.sprite = uiSprite;
            bgImage.color = bgColor;
            bgImage.raycastTarget = false;

            var fillGo = new GameObject("BarFill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillRect = fillGo.AddComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.sizeDelta = Vector2.zero;
            fillRect.anchoredPosition = Vector2.zero;

            fill = fillGo.AddComponent<Image>();
            fill.sprite = uiSprite;
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
        }

        private void CreateSlotBackground(Transform parent, Vector2 position, Vector2 size)
        {
            var bgGo = new GameObject("SlotBackground");
            bgGo.transform.SetParent(parent, false);
            var rect = bgGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var image = bgGo.AddComponent<Image>();
            image.sprite = uiSprite;
            image.color = new Color(0.08f, 0.1f, 0.14f, 0.65f);
            image.raycastTarget = false;
        }

        private RectTransform CreateSlotRoot(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var slotGo = new GameObject(name);
            slotGo.transform.SetParent(parent, false);
            var rect = slotGo.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var image = slotGo.AddComponent<Image>();
            image.sprite = uiSprite;
            image.color = new Color(0.08f, 0.1f, 0.14f, 0.65f);
            image.raycastTarget = true;

            return rect;
        }

        private Image CreateSlotIcon(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
        {
            var iconGo = new GameObject(name);
            iconGo.transform.SetParent(parent, false);
            var rect = iconGo.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var image = iconGo.AddComponent<Image>();
            image.sprite = uiSprite;
            image.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            image.raycastTarget = false;
            return image;
        }

        private Image CreateCenteredIcon(string name, Transform parent, Vector2 size)
        {
            var iconGo = new GameObject(name);
            iconGo.transform.SetParent(parent, false);
            var rect = iconGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            var image = iconGo.AddComponent<Image>();
            image.sprite = uiSprite;
            image.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            image.raycastTarget = false;
            return image;
        }

        private void BuildInventoryPanel()
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var inventoryPanel = CreatePanel("InventoryPanel", hudRoot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(360f, 1040f), new Vector2(-24f, 0f), panelColor);

            float[] slotRawY = { 100f, -130f, -360f, -590f, -820f };
            float slotMaxY = 100f;

            for (int i = 0; i < inventorySlotTexts.Length; i++)
            {
                float rawY = slotRawY[Mathf.Clamp(i, 0, slotRawY.Length - 1)];
                float yOffset = -(rawY - slotMaxY);
                Vector2 slotPosition = new Vector2(200f, -yOffset);
                var slotRoot = CreateSlotRoot("InventorySlot" + (i + 1), inventoryPanel, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    slotPosition, new Vector2(140f, 120f));
                var slotUi = slotRoot.gameObject.AddComponent<InventorySlotUI>();
                slotUi.Ui = this;
                slotUi.SlotIndex = i;

                inventorySlotNumberTexts[i] = CreateLabel("SlotNumber" + (i + 1), slotRoot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(1f, 1f), new Vector2(32f, 24f), Vector2.zero, 22,
                    new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.UpperRight, true);
                inventorySlotNumberTexts[i].text = (i + 1).ToString();

                inventorySlotIcons[i] = CreateSlotIcon("SlotIcon" + (i + 1), slotRoot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(48f, 48f), new Vector2(12f, -36f));

                inventorySlotTexts[i] = CreateTMPLabel("SlotName" + (i + 1), slotRoot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(1f, 1f), new Vector2(140f, 24f), new Vector2(12f, -92f), 18,
                    new Color(0.78f, 0.8f, 0.84f, 1f), TextAlignmentOptions.TopRight, true);
            }
        }

        private void UpdateInventorySlots(PlayerInventory inventory, PlayerCombat combat)
        {
            if (inventorySlotTexts == null || inventorySlotTexts.Length < 5)
            {
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                string label = "";
                bool showIcon = false;

                if (inventory != null)
                {
                    var slot = inventory.GetQuickSlot(i);
                    if (slot.Type == QuickSlotType.Weapon)
                    {
                        var weapon = inventory.GetWeaponSlot(slot.WeaponSlot);
                        if (weapon != null)
                        {
                            string format = GetSlotFormat(i);
                            if (!format.Contains("{item}"))
                            {
                                format = "{item}";
                            }
                            label = FormatInventoryText(format, weapon.Config.Name, 0, i + 1);
                            showIcon = true;
                        }
                    }
                    else if (slot.Type == QuickSlotType.Grenade)
                    {
                        int grenadeCount = inventory.GrenadeCount;
                        if (grenadeCount > 0)
                        {
                            string format = GetSlotFormat(i);
                            if (!format.Contains("{count}"))
                            {
                                format = format + " x{count}";
                            }
                            label = FormatInventoryText(format, "GRENADE", grenadeCount, i + 1);
                            showIcon = true;
                        }
                    }
                    else if (slot.Type == QuickSlotType.Item)
                    {
                        var config = GameConfig.GetItemConfig(slot.ItemId);
                        int count = inventory.GetItemCount(slot.ItemId);
                        if (count <= 0)
                        {
                            SetInventorySlotDisplay(i, string.Empty, false);
                            continue;
                        }
                        string format = GetSlotFormat(i);
                        if (!format.Contains("{item}"))
                        {
                            format = "{item} x{count}";
                        }
                        else if (!format.Contains("{count}"))
                        {
                            format = format + " x{count}";
                        }
                        label = FormatInventoryText(format, config.Name, count, i + 1);
                        showIcon = true;
                    }
                }

                SetInventorySlotDisplay(i, label, showIcon);
            }

            SetInventorySlotDisplay(4, FormatInventoryText(slot5Format, string.Empty, 0, 5), true);

            int activeIndex = combat != null ? combat.ActiveQuickSlot : -1;

            for (int i = 0; i < inventorySlotTexts.Length; i++)
            {
                if (inventorySlotTexts[i] == null)
                {
                    continue;
                }

                bool active = i == activeIndex;
                inventorySlotTexts[i].color = active ? inventoryActiveColor : inventoryBaseColor;
            }
        }

        private string GetSlotFormat(int slotIndex)
        {
            switch (slotIndex)
            {
                case 0:
                    return slot1Format;
                case 1:
                    return slot2Format;
                case 2:
                    return slot3Format;
                case 3:
                    return slot4Format;
                case 4:
                    return slot5Format;
                default:
                    return "{item}";
            }
        }

        private void UpdateBackpackSlots(PlayerInventory inventory)
        {
            if (inventory == null || backpackSlotIcons == null || backpackSlotIcons.Length == 0)
            {
                return;
            }

            int slotCount = Mathf.Min(backpackSlotIcons.Length, PlayerInventory.BackpackSlotCount);
            for (int i = 0; i < slotCount; i++)
            {
                var slot = inventory.GetBackpackSlot(i);
                var icon = backpackSlotIcons[i];
                var countText = backpackSlotCounts != null && i < backpackSlotCounts.Length ? backpackSlotCounts[i] : null;

                if (slot == null || slot.IsEmpty)
                {
                    if (icon != null)
                    {
                        icon.enabled = false;
                    }
                    if (countText != null)
                    {
                        countText.gameObject.SetActive(false);
                    }
                    continue;
                }

                if (icon != null)
                {
                    var def = ItemDatabase.Get(slot.ItemId);
                    icon.sprite = def?.Icon != null ? def.Icon : uiSprite;
                    icon.enabled = true;
                }

                if (countText != null)
                {
                    // Show count for stackable items (not weapons)
                    if (slot.Weapon == null && slot.Count > 1)
                    {
                        countText.text = "x" + slot.Count;
                        countText.gameObject.SetActive(true);
                    }
                    else
                    {
                        countText.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void UpdateEquipmentSlots(PlayerInventory inventory)
        {
            if (inventory == null || equipmentSlotIcons == null || equipmentSlotIcons.Length == 0)
            {
                return;
            }

            for (int i = 0; i < equipmentSlotIcons.Length; i++)
            {
                var slot = inventory.GetEquipmentSlot((EquipmentSlotType)i);
                var icon = equipmentSlotIcons[i];
                var itemText = equipmentSlotItemTexts != null && i < equipmentSlotItemTexts.Length
                    ? equipmentSlotItemTexts[i]
                    : null;

                if (slot.HasItem)
                {
                    if (icon != null)
                    {
                        icon.sprite = slot.Icon != null ? slot.Icon : uiSprite;
                        icon.enabled = true;
                    }

                    if (itemText != null)
                    {
                        itemText.text = GameConfig.GetItemConfig(slot.ItemId).Name.ToUpperInvariant();
                        itemText.gameObject.SetActive(true);
                    }
                }
                else
                {
                    if (icon != null)
                    {
                        icon.enabled = false;
                    }

                    if (itemText != null)
                    {
                        itemText.text = "EMPTY";
                        itemText.gameObject.SetActive(true);
                    }
                }
            }
        }

        private RectTransform CreateCrosshairLine(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var lineGo = new GameObject(name);
            lineGo.transform.SetParent(parent, false);
            var rect = lineGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var image = lineGo.AddComponent<Image>();
            image.sprite = uiSprite;
            image.color = new Color(0.95f, 0.95f, 0.95f, 0.9f);
            image.raycastTarget = false;
            return rect;
        }

        private void CreateCrosshairDot(Transform parent, Vector2 size)
        {
            var dotGo = new GameObject("CrosshairDot");
            dotGo.transform.SetParent(parent, false);
            var rect = dotGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            var image = dotGo.AddComponent<Image>();
            image.sprite = uiSprite;
            image.color = new Color(0.95f, 0.95f, 0.95f, 0.9f);
            image.raycastTarget = false;
        }

        private void CacheCrosshairLines()
        {
            crosshairLinesCached = false;
            crosshairTop = null;
            crosshairBottom = null;
            crosshairLeft = null;
            crosshairRight = null;

            if (crosshair == null)
            {
                return;
            }

            var rects = crosshair.GetComponentsInChildren<RectTransform>(true);
            foreach (var rect in rects)
            {
                if (rect == crosshair)
                {
                    continue;
                }

                if (!rect.name.Contains("CrosshairLine"))
                {
                    continue;
                }

                if (Mathf.Abs(rect.anchoredPosition.x) >= Mathf.Abs(rect.anchoredPosition.y))
                {
                    if (rect.anchoredPosition.x >= 0f)
                    {
                        crosshairRight = rect;
                    }
                    else
                    {
                        crosshairLeft = rect;
                    }
                }
                else
                {
                    if (rect.anchoredPosition.y >= 0f)
                    {
                        crosshairTop = rect;
                    }
                    else
                    {
                        crosshairBottom = rect;
                    }
                }
            }

            if (crosshairLeft != null)
            {
                crosshairBaseGap = Mathf.Abs(crosshairLeft.anchoredPosition.x);
            }
            else if (crosshairTop != null)
            {
                crosshairBaseGap = Mathf.Abs(crosshairTop.anchoredPosition.y);
            }

            if (crosshairBaseGap <= 0f)
            {
                crosshairBaseGap = 8f;
            }

            crosshairCurrentGap = crosshairBaseGap;
            crosshairLinesCached = crosshairTop != null || crosshairBottom != null || crosshairLeft != null || crosshairRight != null;
        }

        private void EnsureCrosshairLines()
        {
            if (crosshairLinesCached || crosshair == null)
            {
                return;
            }

            CacheCrosshairLines();
        }

        private void UpdateCrosshairSpread(PlayerCombat combat)
        {
            EnsureCrosshairLines();
            if (!crosshairLinesCached)
            {
                return;
            }

            float targetGap = crosshairBaseGap;
            if (combat != null && !combat.IsGrenadeMode && !combat.IsItemMode && !combat.IsEmptySlotSelected)
            {
                float spread = combat.CurrentSpread;
                targetGap = Mathf.Clamp(crosshairBaseGap + spread * crosshairSpreadScale, crosshairMinGap, crosshairMaxGap);
            }

            crosshairCurrentGap = Mathf.Lerp(crosshairCurrentGap, targetGap, Time.deltaTime * crosshairGapLerpSpeed);

            if (crosshairTop != null)
            {
                crosshairTop.anchoredPosition = new Vector2(0f, crosshairCurrentGap);
            }
            if (crosshairBottom != null)
            {
                crosshairBottom.anchoredPosition = new Vector2(0f, -crosshairCurrentGap);
            }
            if (crosshairRight != null)
            {
                crosshairRight.anchoredPosition = new Vector2(crosshairCurrentGap, 0f);
            }
            if (crosshairLeft != null)
            {
                crosshairLeft.anchoredPosition = new Vector2(-crosshairCurrentGap, 0f);
            }
        }

        private void DrawInventory()
        {
            float width = 420f;
            float height = 240f;
            float x = Screen.width / 2f - width / 2f;
            float y = Screen.height / 2f - height / 2f;

            GUI.Box(new Rect(x, y, width, height), "Inventory");

            float slotY = y + 30f;
            DrawWeaponSlot(x + 20f, slotY, 0);
            DrawWeaponSlot(x + 140f, slotY, 1);
            DrawWeaponSlot(x + 260f, slotY, 2);

            float itemY = y + 110f;
            DrawItemCount(x + 20f, itemY, "Bandage", manager.Inventory.BandageCount, ItemId.Bandage);
            DrawItemCount(x + 20f, itemY + 24f, "Small Medkit", manager.Inventory.SmallMedkitCount, ItemId.SmallMedkit);
            DrawItemCount(x + 20f, itemY + 48f, "Large Medkit", manager.Inventory.LargeMedkitCount, ItemId.LargeMedkit);
            DrawItemCount(x + 220f, itemY, "Adrenaline", manager.Inventory.AdrenalineCount, ItemId.AdrenalineShot);
            DrawItemCount(x + 220f, itemY + 24f, "Nano Injector", manager.Inventory.NanoInjectorCount, ItemId.NanoInjector);
            GUI.Label(new Rect(x + 220f, itemY + 48f, 200f, 22f), "Grenades: " + manager.Inventory.GrenadeCount);
            GUI.Label(new Rect(x + 220f, itemY + 72f, 200f, 22f), "Overrides: " + manager.Inventory.OverrideCharges);

            float armorY = y + 190f;
            DrawItemCount(x + 20f, armorY, "Light Armor", manager.Inventory.LightArmorCount, ItemId.LightArmor);
            DrawItemCount(x + 160f, armorY, "Medium Armor", manager.Inventory.MediumArmorCount, ItemId.MediumArmor);
            DrawItemCount(x + 20f, armorY + 24f, "Heavy Armor", manager.Inventory.HeavyArmorCount, ItemId.HeavyArmor);
        }

        private void DrawWeaponSlot(float x, float y, int slot)
        {
            var weapon = manager.Inventory.GetWeaponSlot(slot);
            string label = weapon != null ? weapon.Config.Name : "Empty";
            Rect rect = new Rect(x, y, 100f, 60f);

            if (GUI.Button(rect, (slot + 1) + ": " + label))
            {
                if (draggingWeaponSlot == -1)
                {
                    draggingWeaponSlot = slot;
                }
                else
                {
                    SwapWeapons(draggingWeaponSlot, slot);
                    draggingWeaponSlot = -1;
                }
            }

            if (draggingWeaponSlot == slot)
            {
                GUI.Label(new Rect(x, y + 62f, 120f, 20f), "Dragging...");
            }
        }

        private void SwapWeapons(int from, int to)
        {
            if (from == to || manager == null || manager.Inventory == null)
            {
                return;
            }

            if (from < 0 || to < 0 || from >= PlayerInventory.QuickSlotCount || to >= PlayerInventory.QuickSlotCount)
            {
                return;
            }

            if (manager.Inventory.SwapSlots(true, from, true, to))
            {
                manager.Combat?.RefreshActiveQuickSlot();
            }
        }

        private void DrawItemCount(float x, float y, string label, int count, ItemId itemId)
        {
            Rect rect = new Rect(x, y, 180f, 22f);
            string text = label + ": " + count;
            if (GUI.Button(rect, text) && count > 0)
            {
                UseItem(itemId);
            }
        }

        private void UseItem(ItemId itemId)
        {
            var inventory = manager.Inventory;
            if (inventory == null)
            {
                return;
            }

            inventory.TryUseItem(itemId, manager.PlayerStats);
        }

        private void DrawAdjustments()
        {
            var stage = manager.StageManager;
            var adjustments = stage.CurrentAdjustments;
            if (adjustments == null || adjustments.Length == 0)
            {
                return;
            }

            float width = 420f;
            float height = 180f;
            float x = Screen.width / 2f - width / 2f;
            float y = Screen.height / 2f - height / 2f;
            GUI.Box(new Rect(x, y, width, height), "System Adjustment");

            for (int i = 0; i < adjustments.Length; i++)
            {
                var option = adjustments[i];
                Rect buttonRect = new Rect(x + 20f, y + 30f + i * 40f, width - 40f, 30f);
                if (GUI.Button(buttonRect, option.Name + " - " + option.Description))
                {
                    stage.ChooseAdjustment(option.Id);
                }
            }
        }

        public bool BeginDragFromInventory(int slotIndex, PointerEventData eventData)
        {
            return BeginDragFromHotbar(slotIndex, eventData);
        }

        public bool BeginDragFromHotbar(int slotIndex, PointerEventData eventData)
        {
            if (manager == null || manager.Inventory == null || !manager.BackpackOpen)
            {
                return false;
            }

            if (slotIndex < 0 || slotIndex >= PlayerInventory.QuickSlotCount)
            {
                return false;
            }

            var slot = manager.Inventory.GetHotbarSlot(slotIndex);
            if (slot == null || slot.IsEmpty)
            {
                return false;
            }

            dragSource = DragSourceType.InventorySlot;
            dragSourceIndex = slotIndex;
            dragActionType = DragActionType.None;
            ShowDragIcon(GetInventorySlotSprite(slotIndex), eventData);
            HideDragSourceVisual();
            UpdateDragActionLabel(eventData);
            return true;
        }

        public bool BeginDragFromBackpack(int slotIndex, PointerEventData eventData)
        {
            if (manager == null || manager.Inventory == null || !manager.BackpackOpen)
            {
                return false;
            }

            var slot = manager.Inventory.GetBackpackSlot(slotIndex);
            if (slot == null || slot.IsEmpty)
            {
                return false;
            }

            dragSource = DragSourceType.Backpack;
            dragSourceIndex = slotIndex;
            dragActionType = DragActionType.None;
            Sprite iconSprite = GetBackpackSlotSprite(slotIndex);
            ShowDragIcon(iconSprite, eventData);
            HideDragSourceVisual();
            UpdateDragActionLabel(eventData);
            return true;
        }

        public bool BeginDragFromEquipment(EquipmentSlotType slotType, PointerEventData eventData)
        {
            if (manager == null || manager.Inventory == null || !manager.BackpackOpen)
            {
                return false;
            }

            var slot = manager.Inventory.GetEquipmentSlot(slotType);
            if (!slot.HasItem)
            {
                return false;
            }

            dragSource = DragSourceType.Equipment;
            dragSourceIndex = (int)slotType;
            dragActionType = DragActionType.None;
            Sprite iconSprite = slot.Icon != null ? slot.Icon : uiSprite;
            ShowDragIcon(iconSprite, eventData);
            HideDragSourceVisual();
            UpdateDragActionLabel(eventData);
            return true;
        }

        public void UpdateDrag(PointerEventData eventData)
        {
            if (dragSource == DragSourceType.None || dragIcon == null)
            {
                return;
            }

            SetDragIconPosition(eventData.position, eventData.pressEventCamera);
            UpdateDragActionLabel(eventData);
        }

        public void EndDrag(PointerEventData eventData)
        {
            EndDrag(true, eventData);
        }

        public void EndDrag(bool allowWorldDrop, PointerEventData eventData = null)
        {
            if (dragSource == DragSourceType.None)
            {
                return;
            }

            if (eventData != null)
            {
                UpdateDragActionLabel(eventData);

                // Try to find overlapping slot and perform drop/swap if icon overlaps a slot
                if (dragActionType == DragActionType.Drop || dragActionType == DragActionType.Swap)
                {
                    if (TryGetHoveredSlot(eventData, out InventorySlotUI inventorySlot, out BackpackSlotUI backpackSlot,
                        out EquipmentSlotUI equipmentSlot))
                    {
                        if (inventorySlot != null)
                        {
                            DropOnInventory(inventorySlot.SlotIndex);
                            return;
                        }
                        if (backpackSlot != null)
                        {
                            DropOnBackpack(backpackSlot.SlotIndex);
                            return;
                        }
                        if (equipmentSlot != null)
                        {
                            DropOnEquipment(equipmentSlot.SlotType);
                            return;
                        }
                    }
                }
            }

            if (allowWorldDrop && dragSource == DragSourceType.Backpack)
            {
                if (dragActionType == DragActionType.WorldDrop)
                {
                    DropBackpackSlotToWorld(dragSourceIndex);
                }
            }
            else if (allowWorldDrop && dragSource == DragSourceType.InventorySlot)
            {
                if (dragActionType == DragActionType.WorldDrop)
                {
                    DropQuickSlotToWorld(dragSourceIndex);
                }
            }
            else if (allowWorldDrop && dragSource == DragSourceType.Equipment)
            {
                if (dragActionType == DragActionType.WorldDrop)
                {
                    DropEquipmentSlotToWorld((EquipmentSlotType)dragSourceIndex);
                }
            }

            dragSource = DragSourceType.None;
            dragSourceIndex = -1;
            dragActionType = DragActionType.None;
            if (dragIcon != null)
            {
                dragIcon.gameObject.SetActive(false);
            }
            if (dragActionLabel != null)
            {
                dragActionLabel.gameObject.SetActive(false);
            }

            if (manager != null && manager.Inventory != null)
            {
                UpdateBackpackSlots(manager.Inventory);
                UpdateInventorySlots(manager.Inventory, manager.Combat);
                UpdateEquipmentSlots(manager.Inventory);
            }
        }

        private void DropBackpackSlotToWorld(int slotIndex)
        {
            if (manager == null || manager.Inventory == null)
            {
                return;
            }

            // Use new unified slot system
            manager.Inventory.DropFromBackpack(slotIndex, int.MaxValue);
        }

        private void DropQuickSlotToWorld(int slotIndex)
        {
            if (manager == null || manager.Inventory == null)
            {
                return;
            }

            // Use new unified slot system
            manager.Inventory.DropFromHotbar(slotIndex, int.MaxValue);

            if (manager.Combat != null)
            {
                if (manager.Combat.ActiveQuickSlot == slotIndex)
                {
                    manager.Combat.EquipQuickSlot(slotIndex);
                }
                else
                {
                    manager.Combat.RefreshActiveQuickSlot();
                }
            }
        }

        private void DropEquipmentSlotToWorld(EquipmentSlotType slotType)
        {
            if (manager == null || manager.Inventory == null)
            {
                return;
            }

            var inventory = manager.Inventory;
            var slot = inventory.GetEquipmentSlot(slotType);
            if (!slot.HasItem)
            {
                return;
            }

            Vector3 dropPos = GetDropPosition();
            ItemPickup.SpawnItemPickup(slot.ItemId, dropPos, 1);
            inventory.ClearEquipmentSlot(slotType);
            inventory.ApplyEquippedArmor(manager.PlayerStats);
        }

        private Vector3 GetDropPosition()
        {
            if (playerCamera != null)
            {
                return playerCamera.transform.position + playerCamera.transform.forward * 1.2f;
            }

            if (manager != null && manager.PlayerController != null)
            {
                return manager.PlayerController.transform.position + manager.PlayerController.transform.forward * 1.2f;
            }

            return Vector3.zero;
        }

        public void DropOnBackpack(int slotIndex)
        {
            if (dragSource == DragSourceType.None || manager == null || manager.Inventory == null)
            {
                EndDrag(false);
                return;
            }

            var inventory = manager.Inventory;
            bool moved = false;

            if (dragSource == DragSourceType.InventorySlot)
            {
                // Hotbar -> Backpack: swap/move
                moved = inventory.SwapSlots(true, dragSourceIndex, false, slotIndex);

                if (moved && manager.Combat != null)
                {
                    if (manager.Combat.ActiveQuickSlot == dragSourceIndex)
                    {
                        manager.Combat.EquipQuickSlot(dragSourceIndex);
                    }
                    else
                    {
                        manager.Combat.RefreshActiveQuickSlot();
                    }
                }
            }
            else if (dragSource == DragSourceType.Backpack)
            {
                if (dragSourceIndex != slotIndex)
                {
                    // Backpack -> Backpack: swap/move
                    moved = inventory.SwapSlots(false, dragSourceIndex, false, slotIndex);
                }
            }
            else if (dragSource == DragSourceType.Equipment)
            {
                var equipSlot = inventory.GetEquipmentSlot((EquipmentSlotType)dragSourceIndex);
                var targetSlot = inventory.GetBackpackSlot(slotIndex);
                if (equipSlot.HasItem && targetSlot != null && targetSlot.IsEmpty)
                {
                    string itemId = ItemDatabase.GetIdFromLegacy(equipSlot.ItemId);
                    if (itemId != null)
                    {
                        targetSlot.ItemId = itemId;
                        targetSlot.Count = 1;
                        inventory.ClearEquipmentSlot((EquipmentSlotType)dragSourceIndex);
                        inventory.ApplyEquippedArmor(manager.PlayerStats);
                        moved = true;
                    }
                }
            }

            if (moved)
            {
                UpdateBackpackSlots(inventory);
                UpdateInventorySlots(inventory, manager.Combat);
                UpdateEquipmentSlots(inventory);
            }

            EndDrag(false);
        }

        public void DropOnEquipment(EquipmentSlotType slotType)
        {
            if (dragSource == DragSourceType.None || manager == null || manager.Inventory == null)
            {
                EndDrag(false);
                return;
            }

            var inventory = manager.Inventory;
            bool moved = false;

            if (dragSource == DragSourceType.Backpack)
            {
                var backpackSlot = inventory.GetBackpackSlot(dragSourceIndex);
                if (backpackSlot != null && !backpackSlot.IsEmpty && backpackSlot.Weapon == null)
                {
                    // Check if it's an equipment item using legacy ID lookup
                    var legacyId = ItemDatabase.GetLegacyIdFromString(backpackSlot.ItemId);
                    if (legacyId.HasValue && IsEquipmentItem(legacyId.Value))
                    {
                        Sprite icon = GetBackpackSlotSprite(dragSourceIndex);
                        moved = inventory.TryEquipArmorToSlot(legacyId.Value, slotType, icon);
                    }
                }
            }
            else if (dragSource == DragSourceType.InventorySlot)
            {
                var quickSlot = inventory.GetQuickSlot(dragSourceIndex);
                if (quickSlot.Type == QuickSlotType.Item && IsEquipmentItem(quickSlot.ItemId))
                {
                    Sprite icon = GetInventorySlotSprite(dragSourceIndex);
                    moved = inventory.TryEquipArmorToSlot(quickSlot.ItemId, slotType, icon);
                }
            }
            else if (dragSource == DragSourceType.Equipment)
            {
                var fromType = (EquipmentSlotType)dragSourceIndex;
                if (fromType != slotType)
                {
                    var fromSlot = inventory.GetEquipmentSlot(fromType);
                    var targetSlot = inventory.GetEquipmentSlot(slotType);
                    inventory.SetEquipmentSlot(slotType, fromSlot);
                    inventory.SetEquipmentSlot(fromType, targetSlot);
                    moved = true;
                }
            }

            if (moved)
            {
                UpdateBackpackSlots(inventory);
                UpdateInventorySlots(inventory, manager.Combat);
                UpdateEquipmentSlots(inventory);
                inventory.ApplyEquippedArmor(manager.PlayerStats);
            }

            EndDrag(false);
        }

        public void DropOnHotbar(int slotIndex)
        {
            DropOnInventory(slotIndex);
        }

        public void DropOnInventory(int slotIndex)
        {
            if (dragSource == DragSourceType.None || manager == null || manager.Inventory == null)
            {
                EndDrag(false);
                return;
            }

            if (slotIndex < 0 || slotIndex >= PlayerInventory.QuickSlotCount)
            {
                EndDrag(false);
                return;
            }

            var inventory = manager.Inventory;
            bool moved = false;

            if (dragSource == DragSourceType.InventorySlot)
            {
                if (dragSourceIndex == slotIndex)
                {
                    EndDrag(false);
                    return;
                }

                // Hotbar -> Hotbar: swap/move
                moved = inventory.SwapSlots(true, dragSourceIndex, true, slotIndex);

                if (moved && manager.Combat != null)
                {
                    int active = manager.Combat.ActiveQuickSlot;
                    if (active == dragSourceIndex)
                    {
                        manager.Combat.EquipQuickSlot(dragSourceIndex);
                    }
                    else if (active == slotIndex)
                    {
                        manager.Combat.EquipQuickSlot(slotIndex);
                    }
                    else
                    {
                        manager.Combat.RefreshActiveQuickSlot();
                    }
                }
            }
            else if (dragSource == DragSourceType.Backpack)
            {
                // Backpack -> Hotbar: swap/move
                moved = inventory.SwapSlots(false, dragSourceIndex, true, slotIndex);

                if (moved && manager.Combat != null)
                {
                    manager.Combat.EquipQuickSlot(slotIndex);
                }
            }

            if (moved)
            {
                UpdateBackpackSlots(inventory);
                UpdateInventorySlots(inventory, manager.Combat);
            }

            EndDrag(false);
        }

        private bool TrySwapQuickSlotWithBackpack(int quickSlotIndex, int backpackIndex)
        {
            if (manager == null || manager.Inventory == null)
            {
                return false;
            }

            // Use SwapSlots for swap operation
            return manager.Inventory.SwapSlots(true, quickSlotIndex, false, backpackIndex);
        }

        private bool IsQuickSlotItemAllowed(ItemId itemId)
        {
            switch (itemId)
            {
                case ItemId.Bandage:
                case ItemId.SmallMedkit:
                case ItemId.LargeMedkit:
                case ItemId.AdrenalineShot:
                case ItemId.NanoInjector:
                case ItemId.LightArmor:
                case ItemId.MediumArmor:
                case ItemId.HeavyArmor:
                    return true;
                default:
                    return false;
            }
        }

        private bool IsEquipmentItem(ItemId itemId)
        {
            switch (itemId)
            {
                case ItemId.LightArmor:
                case ItemId.MediumArmor:
                case ItemId.HeavyArmor:
                    return true;
                default:
                    return false;
            }
        }

        private bool IsQuickSlotValid(QuickSlot slot, PlayerInventory inventory)
        {
            if (inventory == null)
            {
                return false;
            }

            switch (slot.Type)
            {
                case QuickSlotType.Weapon:
                    return inventory.GetWeaponSlot(slot.WeaponSlot) != null;
                case QuickSlotType.Grenade:
                    return inventory.GrenadeCount > 0;
                case QuickSlotType.Item:
                    return IsQuickSlotItemAllowed(slot.ItemId) && inventory.GetItemCount(slot.ItemId) > 0;
                default:
                    return false;
            }
        }

        private Sprite GetInventorySlotSprite(int slotIndex)
        {
            if (inventorySlotIcons != null && slotIndex >= 0 && slotIndex < inventorySlotIcons.Length &&
                inventorySlotIcons[slotIndex] != null)
            {
                return inventorySlotIcons[slotIndex].sprite;
            }

            return null;
        }

        private Sprite GetBackpackSlotSprite(int slotIndex)
        {
            if (backpackSlotIcons != null && slotIndex >= 0 && slotIndex < backpackSlotIcons.Length &&
                backpackSlotIcons[slotIndex] != null)
            {
                return backpackSlotIcons[slotIndex].sprite;
            }

            return null;
        }

        private void AssignInventorySlotSprite(int slotIndex, Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            if (inventorySlotIcons != null && slotIndex >= 0 && slotIndex < inventorySlotIcons.Length &&
                inventorySlotIcons[slotIndex] != null)
            {
                inventorySlotIcons[slotIndex].sprite = sprite;
            }
        }

        private void SwapInventorySlotSprites(int slotIndexA, int slotIndexB)
        {
            if (inventorySlotIcons == null)
            {
                return;
            }

            if (slotIndexA < 0 || slotIndexA >= inventorySlotIcons.Length ||
                slotIndexB < 0 || slotIndexB >= inventorySlotIcons.Length)
            {
                return;
            }

            var iconA = inventorySlotIcons[slotIndexA];
            var iconB = inventorySlotIcons[slotIndexB];
            if (iconA == null || iconB == null)
            {
                return;
            }

            Sprite temp = iconA.sprite;
            iconA.sprite = iconB.sprite;
            iconB.sprite = temp;
        }

        private bool TryGetWeaponSlotIndex(int uiSlotIndex, out int weaponSlotIndex)
        {
            if (uiSlotIndex == 0)
            {
                weaponSlotIndex = 0;
                return true;
            }

            if (uiSlotIndex == 1)
            {
                weaponSlotIndex = 1;
                return true;
            }

            if (uiSlotIndex == 3)
            {
                weaponSlotIndex = 2;
                return true;
            }

            weaponSlotIndex = -1;
            return false;
        }

        private void ShowDragIcon(Sprite sprite, PointerEventData eventData)
        {
            if (dragIcon == null)
            {
                EnsureDragIcon();
                if (dragIcon == null)
                {
                    return;
                }
            }

            if (sprite != null)
            {
                dragIcon.sprite = sprite;
                dragIcon.color = new Color(1f, 1f, 1f, 0.95f);
            }
            else
            {
                // Use fallback with visible color
                dragIcon.sprite = uiSprite;
                dragIcon.color = GetDragFallbackColor();
            }
            dragIcon.gameObject.SetActive(true);
            var eventCamera = eventData != null ? eventData.pressEventCamera : null;
            var screenPos = eventData != null ? eventData.position : Vector2.zero;
            SetDragIconPosition(screenPos, eventCamera);
        }

        private void SetDragIconPosition(Vector2 screenPosition, Camera eventCamera)
        {
            if (dragIcon == null)
            {
                return;
            }

            var canvas = hudCanvas != null ? hudCanvas : (hudRoot != null ? hudRoot.GetComponentInParent<Canvas>() : null);
            if (canvas == null)
            {
                dragIcon.rectTransform.position = screenPosition;
                return;
            }

            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                dragIcon.rectTransform.position = screenPosition;
                return;
            }

            var cam = eventCamera != null ? eventCamera : canvas.worldCamera;
            if (cam == null)
            {
                cam = playerCamera != null ? playerCamera : Camera.main;
            }

            if (cam == null)
            {
                dragIcon.rectTransform.position = screenPosition;
                return;
            }

            if (hudRoot != null &&
                RectTransformUtility.ScreenPointToWorldPointInRectangle(hudRoot, screenPosition, cam, out Vector3 worldPos))
            {
                dragIcon.rectTransform.position = worldPos;
            }
            else
            {
                dragIcon.rectTransform.position = screenPosition;
            }
        }

        private Color GetDragFallbackColor()
        {
            if (manager == null || manager.Inventory == null)
            {
                return new Color(0.5f, 0.5f, 0.5f, 0.9f);
            }

            if (dragSource == DragSourceType.Backpack)
            {
                var slot = manager.Inventory.GetBackpackSlot(dragSourceIndex);
                if (slot != null && !slot.IsEmpty)
                {
                    return GetItemFallbackColorFromString(slot.ItemId);
                }
            }
            else if (dragSource == DragSourceType.InventorySlot)
            {
                var slot = manager.Inventory.GetHotbarSlot(dragSourceIndex);
                if (slot != null && !slot.IsEmpty)
                {
                    return GetItemFallbackColorFromString(slot.ItemId);
                }
            }

            return new Color(0.5f, 0.5f, 0.5f, 0.9f);
        }

        private Color GetItemFallbackColor(ItemId itemId)
        {
            switch (itemId)
            {
                case ItemId.Bandage: return new Color(0.95f, 0.95f, 0.95f, 0.9f);
                case ItemId.SmallMedkit: return new Color(0.2f, 0.8f, 0.4f, 0.9f);
                case ItemId.LargeMedkit: return new Color(0.85f, 0.2f, 0.2f, 0.9f);
                case ItemId.AdrenalineShot: return new Color(0.95f, 0.6f, 0.1f, 0.9f);
                case ItemId.NanoInjector: return new Color(0.5f, 0.9f, 1f, 0.9f);
                case ItemId.LightArmor: return new Color(0.35f, 0.55f, 0.7f, 0.9f);
                case ItemId.MediumArmor: return new Color(0.3f, 0.4f, 0.6f, 0.9f);
                case ItemId.HeavyArmor: return new Color(0.2f, 0.28f, 0.45f, 0.9f);
                case ItemId.Grenade: return new Color(0.3f, 0.35f, 0.35f, 0.9f);
                case ItemId.OverrideModule: return new Color(0.6f, 0.3f, 0.8f, 0.9f);
                default: return new Color(0.5f, 0.5f, 0.5f, 0.9f);
            }
        }

        private Color GetItemFallbackColorFromString(string itemId)
        {
            switch (itemId)
            {
                case "bandage": return new Color(0.95f, 0.95f, 0.95f, 0.9f);
                case "small_medkit": return new Color(0.2f, 0.8f, 0.4f, 0.9f);
                case "large_medkit": return new Color(0.85f, 0.2f, 0.2f, 0.9f);
                case "adrenaline": return new Color(0.95f, 0.6f, 0.1f, 0.9f);
                case "nano_injector": return new Color(0.5f, 0.9f, 1f, 0.9f);
                case "light_armor": return new Color(0.35f, 0.55f, 0.7f, 0.9f);
                case "medium_armor": return new Color(0.3f, 0.4f, 0.6f, 0.9f);
                case "heavy_armor": return new Color(0.2f, 0.28f, 0.45f, 0.9f);
                case "grenade": return new Color(0.3f, 0.35f, 0.35f, 0.9f);
                case "override_module": return new Color(0.6f, 0.3f, 0.8f, 0.9f);
                case "rifle": return new Color(0.5f, 0.5f, 0.55f, 0.9f);
                case "smg": return new Color(0.45f, 0.45f, 0.5f, 0.9f);
                case "shotgun": return new Color(0.55f, 0.4f, 0.3f, 0.9f);
                case "pistol": return new Color(0.4f, 0.4f, 0.45f, 0.9f);
                case "marksman": return new Color(0.35f, 0.35f, 0.4f, 0.9f);
                case "emp_launcher": return new Color(0.3f, 0.5f, 0.7f, 0.9f);
                case "knife": return new Color(0.6f, 0.6f, 0.6f, 0.9f);
                default: return new Color(0.5f, 0.5f, 0.5f, 0.9f);
            }
        }

        private void UpdateDragActionLabel(PointerEventData eventData)
        {
            if (dragActionLabel == null || dragSource == DragSourceType.None || eventData == null || manager == null)
            {
                return;
            }

            var action = GetDragAction(eventData);
            dragActionType = action;
            if (action == DragActionType.None)
            {
                dragActionLabel.gameObject.SetActive(false);
                return;
            }

            switch (action)
            {
                case DragActionType.Drop:
                    dragActionLabel.text = "DROP";
                    dragActionLabel.color = dragDropColor;
                    break;
                case DragActionType.Swap:
                    dragActionLabel.text = "SWAP";
                    dragActionLabel.color = dragSwapColor;
                    break;
                case DragActionType.WorldDrop:
                    dragActionLabel.text = "DROP WORLD";
                    dragActionLabel.color = dragWorldColor;
                    break;
            }
            dragActionLabel.gameObject.SetActive(true);
        }

        private DragActionType GetDragAction(PointerEventData eventData)
        {
            if (manager == null || manager.Inventory == null)
            {
                return DragActionType.None;
            }

            var inventory = manager.Inventory;

            if (!TryGetHoveredSlot(eventData, out InventorySlotUI inventorySlot, out BackpackSlotUI backpackSlot,
                out EquipmentSlotUI equipmentSlot))
            {
                return CanWorldDropFromDragSource(inventory) ? DragActionType.WorldDrop : DragActionType.None;
            }

            // Slot 5 is the backpack entry and should not accept items.
            if (inventorySlot != null && inventorySlot.SlotIndex >= PlayerInventory.QuickSlotCount)
            {
                return DragActionType.None;
            }

            if (dragSource == DragSourceType.InventorySlot)
            {
                if (dragSourceIndex < 0 || dragSourceIndex >= PlayerInventory.QuickSlotCount)
                {
                    return DragActionType.None;
                }

                var quickSlot = inventory.GetQuickSlot(dragSourceIndex);
                if (!IsQuickSlotValid(quickSlot, inventory))
                {
                    return DragActionType.None;
                }

                if (inventorySlot != null)
                {
                    return inventorySlot.SlotIndex == dragSourceIndex ? DragActionType.None : DragActionType.Swap;
                }

                if (backpackSlot != null)
                {
                    var targetSlot = inventory.GetBackpackSlot(backpackSlot.SlotIndex);
                    if (CanDropInventoryToBackpack(quickSlot, targetSlot))
                    {
                        return DragActionType.Drop;
                    }

                    return CanSwapQuickSlotWithBackpack(quickSlot, targetSlot, inventory)
                        ? DragActionType.Swap
                        : DragActionType.None;
                }

                if (equipmentSlot != null && quickSlot.Type == QuickSlotType.Item && IsEquipmentItem(quickSlot.ItemId))
                {
                    var targetEquip = inventory.GetEquipmentSlot(equipmentSlot.SlotType);
                    return targetEquip.HasItem ? DragActionType.Swap : DragActionType.Drop;
                }
            }
            else if (dragSource == DragSourceType.Backpack)
            {
                var draggedBackpackSlot = inventory.GetBackpackSlot(dragSourceIndex);
                if (draggedBackpackSlot.IsEmpty)
                {
                    return DragActionType.None;
                }

                if (backpackSlot != null)
                {
                    return backpackSlot.SlotIndex == dragSourceIndex ? DragActionType.None : DragActionType.Swap;
                }

                if (inventorySlot != null)
                {
                    var targetQuickSlot = inventory.GetQuickSlot(inventorySlot.SlotIndex);
                    if (targetQuickSlot.Type != QuickSlotType.None && !IsQuickSlotValid(targetQuickSlot, inventory))
                    {
                        targetQuickSlot = new QuickSlot { Type = QuickSlotType.None, WeaponSlot = -1 };
                    }

                    if (targetQuickSlot.Type == QuickSlotType.None)
                    {
                        return CanDropBackpackToInventory(draggedBackpackSlot, inventory)
                            ? DragActionType.Drop
                            : DragActionType.None;
                    }

                    return CanSwapQuickSlotWithBackpack(targetQuickSlot, draggedBackpackSlot, inventory)
                        ? DragActionType.Swap
                        : DragActionType.None;
                }

                if (equipmentSlot != null && draggedBackpackSlot.Weapon == null)
                {
                    var legacyId = ItemDatabase.GetLegacyIdFromString(draggedBackpackSlot.ItemId);
                    if (legacyId.HasValue && IsEquipmentItem(legacyId.Value))
                    {
                        var targetEquip = inventory.GetEquipmentSlot(equipmentSlot.SlotType);
                        return targetEquip.HasItem ? DragActionType.Swap : DragActionType.Drop;
                    }
                }
            }
            else if (dragSource == DragSourceType.Equipment)
            {
                var draggedEquipSlot = inventory.GetEquipmentSlot((EquipmentSlotType)dragSourceIndex);
                if (!draggedEquipSlot.HasItem)
                {
                    return DragActionType.None;
                }

                if (equipmentSlot != null)
                {
                    return equipmentSlot.SlotType == (EquipmentSlotType)dragSourceIndex
                        ? DragActionType.None
                        : DragActionType.Swap;
                }

                if (backpackSlot != null)
                {
                    var targetSlot = inventory.GetBackpackSlot(backpackSlot.SlotIndex);
                    var draggedItemStringId = ItemDatabase.GetIdFromLegacy(draggedEquipSlot.ItemId);
                    if (targetSlot != null && !targetSlot.IsEmpty &&
                        (targetSlot.Weapon != null || targetSlot.ItemId != draggedItemStringId))
                    {
                        return DragActionType.None;
                    }

                    return inventory.CanAddItem(draggedEquipSlot.ItemId) ? DragActionType.Drop : DragActionType.None;
                }
            }

            return DragActionType.None;
        }

        private bool TryGetHoveredSlot(PointerEventData eventData, out InventorySlotUI inventorySlot,
            out BackpackSlotUI backpackSlot, out EquipmentSlotUI equipmentSlot)
        {
            inventorySlot = null;
            backpackSlot = null;
            equipmentSlot = null;

            if (EventSystem.current == null)
            {
                return false;
            }

            // First try standard raycast at cursor position
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            for (int i = 0; i < results.Count; i++)
            {
                var go = results[i].gameObject;
                if (go == null)
                {
                    continue;
                }

                inventorySlot = go.GetComponentInParent<InventorySlotUI>();
                if (inventorySlot != null)
                {
                    return true;
                }

                backpackSlot = go.GetComponentInParent<BackpackSlotUI>();
                if (backpackSlot != null)
                {
                    return true;
                }

                equipmentSlot = go.GetComponentInParent<EquipmentSlotUI>();
                if (equipmentSlot != null)
                {
                    return true;
                }
            }

            // If no hit at cursor, check if drag icon overlaps any slot
            if (dragIcon != null && dragIcon.gameObject.activeSelf)
            {
                Rect dragRect = GetScreenRect(dragIcon.rectTransform);

                // Check hotbar slots
                if (hudRoot != null)
                {
                    var hotbarSlots = hudRoot.GetComponentsInChildren<InventorySlotUI>(true);
                    foreach (var slot in hotbarSlots)
                    {
                        if (slot == null || slot.gameObject == null)
                        {
                            continue;
                        }

                        var slotRect = slot.GetComponent<RectTransform>();
                        if (slotRect != null && RectsOverlap(dragRect, GetScreenRect(slotRect)))
                        {
                            inventorySlot = slot;
                            return true;
                        }
                    }

                    // Check backpack slots
                    var bpSlots = hudRoot.GetComponentsInChildren<BackpackSlotUI>(true);
                    foreach (var slot in bpSlots)
                    {
                        if (slot == null || slot.gameObject == null || !slot.gameObject.activeInHierarchy)
                        {
                            continue;
                        }

                        var slotRect = slot.GetComponent<RectTransform>();
                        if (slotRect != null && RectsOverlap(dragRect, GetScreenRect(slotRect)))
                        {
                            backpackSlot = slot;
                            return true;
                        }
                    }

                    // Check equipment slots
                    var equipSlots = hudRoot.GetComponentsInChildren<EquipmentSlotUI>(true);
                    foreach (var slot in equipSlots)
                    {
                        if (slot == null || slot.gameObject == null || !slot.gameObject.activeInHierarchy)
                        {
                            continue;
                        }

                        var slotRect = slot.GetComponent<RectTransform>();
                        if (slotRect != null && RectsOverlap(dragRect, GetScreenRect(slotRect)))
                        {
                            equipmentSlot = slot;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private Rect GetScreenRect(RectTransform rectTransform)
        {
            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);

            // Convert to screen space
            Camera cam = hudCanvas != null ? hudCanvas.worldCamera : null;
            if (cam != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    corners[i] = cam.WorldToScreenPoint(corners[i]);
                }
            }

            float minX = Mathf.Min(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
            float maxX = Mathf.Max(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
            float minY = Mathf.Min(corners[0].y, corners[1].y, corners[2].y, corners[3].y);
            float maxY = Mathf.Max(corners[0].y, corners[1].y, corners[2].y, corners[3].y);

            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        private bool RectsOverlap(Rect a, Rect b)
        {
            // Add a small margin for easier dropping
            float margin = 5f;
            Rect expandedB = new Rect(b.x - margin, b.y - margin, b.width + margin * 2, b.height + margin * 2);
            return a.Overlaps(expandedB);
        }

        private bool CanWorldDropFromDragSource(PlayerInventory inventory)
        {
            if (inventory == null)
            {
                return false;
            }

            if (dragSource == DragSourceType.Backpack)
            {
                var slot = inventory.GetBackpackSlot(dragSourceIndex);
                return !slot.IsEmpty;
            }

            if (dragSource == DragSourceType.InventorySlot)
            {
                var quickSlot = inventory.GetQuickSlot(dragSourceIndex);
                return IsQuickSlotValid(quickSlot, inventory);
            }

            if (dragSource == DragSourceType.Equipment)
            {
                var slot = inventory.GetEquipmentSlot((EquipmentSlotType)dragSourceIndex);
                return slot.HasItem;
            }

            return false;
        }

        private bool CanDropInventoryToBackpack(QuickSlot quickSlot, PlayerInventory.Slot targetSlot)
        {
            if (targetSlot == null || !targetSlot.IsEmpty)
            {
                if (targetSlot != null && targetSlot.Weapon == null)
                {
                    // Check if same item for stacking
                    if (quickSlot.Type == QuickSlotType.Grenade && targetSlot.ItemId == "grenade")
                    {
                        return true;
                    }

                    string quickSlotItemId = ItemDatabase.GetIdFromLegacy(quickSlot.ItemId);
                    if (quickSlot.Type == QuickSlotType.Item && targetSlot.ItemId == quickSlotItemId)
                    {
                        return true;
                    }
                }

                return false;
            }

            return true;
        }

        private bool CanDropBackpackToInventory(PlayerInventory.Slot slot, PlayerInventory inventory)
        {
            if (slot == null || slot.IsEmpty || inventory == null)
            {
                return false;
            }

            // Weapons can be placed in hotbar if there's room
            if (slot.Weapon != null)
            {
                return CanPlaceWeaponInQuickSlot(inventory);
            }

            // Any non-weapon item can be placed in hotbar
            return true;
        }

        private bool CanPlaceWeaponInQuickSlot(PlayerInventory inventory)
        {
            if (inventory == null)
            {
                return false;
            }

            if (inventory.FindEmptyWeaponSlotIndex() >= 0)
            {
                return true;
            }

            return FindWeaponSlotReplacementIndex(inventory) >= 0;
        }

        private int FindWeaponSlotReplacementIndex(PlayerInventory inventory)
        {
            if (inventory == null)
            {
                return -1;
            }

            for (int i = 0; i < inventory.WeaponSlotCount; i++)
            {
                if (inventory.GetWeaponSlot(i) == null)
                {
                    continue;
                }

                if (inventory.FindQuickSlotIndexForWeapon(i) < 0)
                {
                    return i;
                }
            }

            int active = manager != null && manager.Combat != null ? manager.Combat.ActiveWeaponSlot : -1;
            if (active >= 0 && inventory.GetWeaponSlot(active) != null)
            {
                return active;
            }

            return -1;
        }

        private bool CanSwapQuickSlotWithBackpack(QuickSlot quickSlot, PlayerInventory.Slot backpackSlot, PlayerInventory inventory)
        {
            if (quickSlot.Type == QuickSlotType.None || backpackSlot == null || backpackSlot.IsEmpty || inventory == null)
            {
                return false;
            }

            // Check if the quick slot has valid content
            if (quickSlot.Type == QuickSlotType.Weapon && inventory.GetWeaponSlot(quickSlot.WeaponSlot) == null)
            {
                return false;
            }

            if (quickSlot.Type == QuickSlotType.Grenade && inventory.GrenadeCount <= 0)
            {
                return false;
            }

            if (quickSlot.Type == QuickSlotType.Item && inventory.GetItemCount(quickSlot.ItemId) <= 0)
            {
                return false;
            }

            // For weapons, check if we have a slot to place it
            if (backpackSlot.Weapon != null)
            {
                int targetWeaponSlot = quickSlot.Type == QuickSlotType.Weapon
                    ? quickSlot.WeaponSlot
                    : inventory.FindEmptyWeaponSlotIndex();
                if (targetWeaponSlot < 0)
                {
                    return false;
                }
            }

            // Allow all other swaps - grenades and items can always be swapped
            return true;
        }

        private void HideDragSourceVisual()
        {
            if (dragSource == DragSourceType.InventorySlot)
            {
                if (inventorySlotIcons != null && dragSourceIndex >= 0 && dragSourceIndex < inventorySlotIcons.Length &&
                    inventorySlotIcons[dragSourceIndex] != null)
                {
                    inventorySlotIcons[dragSourceIndex].enabled = false;
                }

                if (inventorySlotTexts != null && dragSourceIndex >= 0 && dragSourceIndex < inventorySlotTexts.Length &&
                    inventorySlotTexts[dragSourceIndex] != null)
                {
                    inventorySlotTexts[dragSourceIndex].enabled = false;
                }
            }
            else if (dragSource == DragSourceType.Backpack)
            {
                if (backpackSlotIcons != null && dragSourceIndex >= 0 && dragSourceIndex < backpackSlotIcons.Length &&
                    backpackSlotIcons[dragSourceIndex] != null)
                {
                    backpackSlotIcons[dragSourceIndex].enabled = false;
                }

                if (backpackSlotCounts != null && dragSourceIndex >= 0 && dragSourceIndex < backpackSlotCounts.Length &&
                    backpackSlotCounts[dragSourceIndex] != null)
                {
                    backpackSlotCounts[dragSourceIndex].gameObject.SetActive(false);
                }
            }
            else if (dragSource == DragSourceType.Equipment)
            {
                if (equipmentSlotIcons != null && dragSourceIndex >= 0 && dragSourceIndex < equipmentSlotIcons.Length &&
                    equipmentSlotIcons[dragSourceIndex] != null)
                {
                    equipmentSlotIcons[dragSourceIndex].enabled = false;
                }

                if (equipmentSlotItemTexts != null && dragSourceIndex >= 0 && dragSourceIndex < equipmentSlotItemTexts.Length &&
                    equipmentSlotItemTexts[dragSourceIndex] != null)
                {
                    equipmentSlotItemTexts[dragSourceIndex].gameObject.SetActive(false);
                }
            }
        }

        private string FormatText(string format, string item, int count, int slot, string prompt)
        {
            if (string.IsNullOrEmpty(format))
            {
                return "";
            }

            string result = format;
            result = result.Replace("{item}", item ?? "");
            result = result.Replace("{count}", count.ToString());
            result = result.Replace("{slot}", slot.ToString());
            result = result.Replace("{prompt}", prompt ?? "");
            return result;
        }

        private string FormatInventoryText(string format, string item, int count, int slot)
        {
            string result = FormatText(format, item, count, slot, null);
            return uppercaseInventoryLabels ? result.ToUpperInvariant() : result;
        }

        private void SetInventorySlotDisplay(int index, string label, bool showIcon)
        {
            if (inventorySlotTexts != null && index >= 0 && index < inventorySlotTexts.Length && inventorySlotTexts[index] != null)
            {
                inventorySlotTexts[index].gameObject.SetActive(true);
                inventorySlotTexts[index].text = label;
                inventorySlotTexts[index].enabled = !string.IsNullOrEmpty(label);
            }

            if (inventorySlotIcons != null && index >= 0 && index < inventorySlotIcons.Length && inventorySlotIcons[index] != null)
            {
                inventorySlotIcons[index].enabled = showIcon;
            }
        }
    }
}
