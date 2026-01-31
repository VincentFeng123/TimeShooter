using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TimeShooter
{
    public static class HudCanvasBuilder
    {
        [MenuItem("Tools/Time Shooter/Create HUD Canvas")]
        public static void CreateHudCanvas()
        {
            var existing = Object.FindAnyObjectByType<HudReferences>();
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var canvasGo = new GameObject("HUDCanvas");
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create HUD Canvas");

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.pixelPerfect = true;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var hudRefs = canvasGo.AddComponent<HudReferences>();
            hudRefs.Canvas = canvas;
            hudRefs.Root = canvasGo.GetComponent<RectTransform>();
            hudRefs.WeaponFormat = "{item}";
            hudRefs.GrenadeFormat = "GRENADES {count}";
            hudRefs.OverrideFormat = "OVERRIDE {count}";
            hudRefs.InteractFormat = "E  {prompt}";
            hudRefs.Slot1Format = "{item}";
            hudRefs.Slot2Format = "{item}";
            hudRefs.Slot3Format = "GRENADE X{count}";
            hudRefs.Slot4Format = "{item}";
            hudRefs.Slot5Format = "BACKPACK";
            hudRefs.EmptyWeaponLabel = "EMPTY";
            hudRefs.UppercaseInventoryLabels = true;
            hudRefs.InventoryBaseColor = new Color(0.78f, 0.8f, 0.84f, 1f);
            hudRefs.InventoryActiveColor = new Color(0.98f, 0.88f, 0.38f, 1f);

            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/DINCondensedBold.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));

            BuildTopBar(hudRefs, sprite, font);
            BuildLeftPanel(hudRefs, sprite, font);
            BuildRightPanel(hudRefs, sprite, font);
            BuildInventoryPanel(hudRefs, sprite, font);
            BuildInteractPrompt(hudRefs, sprite, font);
            BuildCrosshair(hudRefs, sprite);
            BuildMessage(hudRefs, sprite, font);
            BuildBackpackPanel(hudRefs, sprite, font);
            BuildDragIcon(hudRefs, sprite);
            BuildStaminaBar(hudRefs, sprite);

            SavePrefab(canvasGo);
            Selection.activeGameObject = canvasGo;
        }

        private static void SavePrefab(GameObject canvasGo)
        {
            const string prefabDir = "Assets/Prefabs";
            const string prefabPath = "Assets/Prefabs/HUDCanvas.prefab";

            if (!AssetDatabase.IsValidFolder(prefabDir))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            PrefabUtility.SaveAsPrefabAssetAndConnect(canvasGo, prefabPath, InteractionMode.UserAction);
        }

        private static void BuildTopBar(HudReferences refs, Sprite sprite, Font font)
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var topPanel = CreatePanel("TopPanel", refs.Root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(440f, 78f), new Vector2(0f, -18f), panelColor, sprite);

            refs.StageNameText = CreateLabel("StageName", topPanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(260f, 28f), new Vector2(18f, -8f), 24,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.UpperLeft, font);

            refs.StageStoryText = CreateLabel("StageStory", topPanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(300f, 22f), new Vector2(18f, -36f), 16,
                new Color(0.75f, 0.78f, 0.82f, 1f), TextAnchor.UpperLeft, font);

            refs.TimeText = CreateLabel("Timer", topPanel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(110f, 40f), new Vector2(-18f, -20f), 32,
                new Color(0.98f, 0.88f, 0.38f, 1f), TextAnchor.MiddleRight, font);
        }

        private static void BuildLeftPanel(HudReferences refs, Sprite sprite, Font font)
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var leftPanel = CreatePanel("LeftPanel", refs.Root, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(340f, 160f), new Vector2(24f, 20f), panelColor, sprite);

            refs.ShieldText = CreateLabel("ShieldText", leftPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(200f, 24f), new Vector2(18f, 116f), 22,
                new Color(0.5f, 0.8f, 1f, 1f), TextAnchor.LowerLeft, font);

            CreateBar(leftPanel, sprite, new Vector2(18f, 100f), new Vector2(260f, 10f),
                new Color(0.12f, 0.2f, 0.28f, 0.9f), new Color(0.45f, 0.8f, 1f, 1f), out refs.ShieldBarFill);

            refs.HpText = CreateLabel("HPText", leftPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(200f, 28f), new Vector2(18f, 68f), 30,
                new Color(0.96f, 0.92f, 0.56f, 1f), TextAnchor.LowerLeft, font);

            CreateBar(leftPanel, sprite, new Vector2(18f, 50f), new Vector2(260f, 14f),
                new Color(0.25f, 0.22f, 0.12f, 0.9f), new Color(0.96f, 0.92f, 0.56f, 1f), out refs.HpBarFill);
        }

        private static void BuildRightPanel(HudReferences refs, Sprite sprite, Font font)
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var rightPanel = CreatePanel("RightPanel", refs.Root, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(320f, 120f), new Vector2(-24f, 20f), panelColor, sprite);

            refs.WeaponText = CreateLabel("WeaponText", rightPanel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(200f, 24f), new Vector2(-18f, -10f), 20,
                new Color(0.85f, 0.86f, 0.9f, 1f), TextAnchor.UpperRight, font);

            refs.AmmoText = CreateLabel("AmmoText", rightPanel, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(120f, 52f), new Vector2(-18f, 40f), 48,
                new Color(0.98f, 0.88f, 0.38f, 1f), TextAnchor.LowerRight, font);

            refs.ReserveText = CreateLabel("ReserveText", rightPanel, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(120f, 24f), new Vector2(-18f, 18f), 22,
                new Color(0.85f, 0.86f, 0.9f, 1f), TextAnchor.LowerRight, font);

            refs.GrenadeText = CreateLabel("GrenadeText", rightPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(180f, 22f), new Vector2(18f, 18f), 18,
                new Color(0.75f, 0.78f, 0.82f, 1f), TextAnchor.LowerLeft, font);

            refs.OverrideText = CreateLabel("OverrideText", rightPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(180f, 22f), new Vector2(18f, 40f), 18,
                new Color(0.75f, 0.78f, 0.82f, 1f), TextAnchor.LowerLeft, font);
        }

        private static void BuildInteractPrompt(HudReferences refs, Sprite sprite, Font font)
        {
            var promptPanel = CreatePanel("InteractPanel", refs.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(320f, 36f), new Vector2(0f, 120f),
                new Color(0.05f, 0.07f, 0.1f, 0.6f), sprite);

            refs.InteractText = CreateLabel("InteractText", promptPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(300f, 24f), Vector2.zero, 20,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, font);
            promptPanel.gameObject.SetActive(false);
        }

        private static void BuildCrosshair(HudReferences refs, Sprite sprite)
        {
            var crosshairGo = new GameObject("Crosshair");
            crosshairGo.transform.SetParent(refs.Root, false);
            refs.Crosshair = crosshairGo.AddComponent<RectTransform>();
            refs.Crosshair.anchorMin = new Vector2(0.5f, 0.5f);
            refs.Crosshair.anchorMax = new Vector2(0.5f, 0.5f);
            refs.Crosshair.pivot = new Vector2(0.5f, 0.5f);
            refs.Crosshair.sizeDelta = new Vector2(20f, 20f);

            CreateCrosshairDot(refs.Crosshair, sprite, new Vector2(2f, 2f));
            CreateCrosshairLine(refs.Crosshair, sprite, new Vector2(0f, 8f), new Vector2(2f, 6f));
            CreateCrosshairLine(refs.Crosshair, sprite, new Vector2(0f, -8f), new Vector2(2f, 6f));
            CreateCrosshairLine(refs.Crosshair, sprite, new Vector2(8f, 0f), new Vector2(6f, 2f));
            CreateCrosshairLine(refs.Crosshair, sprite, new Vector2(-8f, 0f), new Vector2(6f, 2f));
        }

        private static void BuildMessage(HudReferences refs, Sprite sprite, Font font)
        {
            var messagePanel = CreatePanel("MessagePanel", refs.Root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(420f, 36f), new Vector2(0f, -100f),
                new Color(0.05f, 0.07f, 0.1f, 0.6f), sprite);

            refs.MessageText = CreateLabel("MessageText", messagePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(400f, 24f), Vector2.zero, 20,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, font);
            messagePanel.gameObject.SetActive(false);
        }

        private static void BuildInventoryPanel(HudReferences refs, Sprite sprite, Font font)
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.6f);
            var inventoryPanel = CreatePanel("InventoryPanel", refs.Root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(360f, 1040f), new Vector2(-24f, 0f), panelColor, sprite);

            refs.InventorySlotTexts = new TMP_Text[5];
            refs.InventorySlotIcons = new Image[5];
            refs.InventorySlotNumberTexts = new Text[5];

            float[] slotRawY = { 100f, -130f, -360f, -590f, -820f };
            float slotMaxY = 100f;
            for (int i = 0; i < refs.InventorySlotTexts.Length; i++)
            {
                float rawY = slotRawY[Mathf.Clamp(i, 0, slotRawY.Length - 1)];
                float yOffset = -(rawY - slotMaxY);
                Vector2 slotPosition = new Vector2(200f, -yOffset);
                var slotRoot = CreateSlotRoot("InventorySlot" + (i + 1), inventoryPanel, sprite, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    slotPosition, new Vector2(140f, 120f));
                var slotUi = slotRoot.gameObject.AddComponent<InventorySlotUI>();
                slotUi.SlotIndex = i;

                refs.InventorySlotNumberTexts[i] = CreateLabel("SlotNumber" + (i + 1), slotRoot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(1f, 1f), new Vector2(32f, 24f), Vector2.zero, 22,
                    new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.UpperRight, font);
                refs.InventorySlotNumberTexts[i].text = (i + 1).ToString();

                refs.InventorySlotIcons[i] = CreateSlotIcon("SlotIcon" + (i + 1), slotRoot, sprite, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(48f, 48f), new Vector2(12f, -36f));

                refs.InventorySlotTexts[i] = CreateTMPLabel("SlotName" + (i + 1), slotRoot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(1f, 1f), new Vector2(140f, 24f), new Vector2(12f, -92f), 18,
                    new Color(0.78f, 0.8f, 0.84f, 1f), TextAlignmentOptions.TopRight);
            }
        }

        private static void BuildBackpackPanel(HudReferences refs, Sprite sprite, Font font)
        {
            Color panelColor = new Color(0.05f, 0.07f, 0.1f, 0.75f);
            refs.BackpackPanel = CreatePanel("BackpackPanel", refs.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(520f, 360f), Vector2.zero, panelColor, sprite);

            var title = CreateLabel("BackpackTitle", refs.BackpackPanel, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(480f, 32f), new Vector2(0f, -18f), 24,
                new Color(0.95f, 0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, font);
            title.text = "BACKPACK";

            var gridGo = new GameObject("BackpackGrid");
            gridGo.transform.SetParent(refs.BackpackPanel, false);
            refs.BackpackGridRoot = gridGo.AddComponent<RectTransform>();
            refs.BackpackGridRoot.anchorMin = new Vector2(0.5f, 0.5f);
            refs.BackpackGridRoot.anchorMax = new Vector2(0.5f, 0.5f);
            refs.BackpackGridRoot.pivot = new Vector2(0.5f, 0.5f);
            refs.BackpackGridRoot.sizeDelta = new Vector2(440f, 260f);
            refs.BackpackGridRoot.anchoredPosition = new Vector2(0f, -10f);

            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(84f, 84f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            int slotCount = GameConfig.BackpackSlotCount;
            refs.BackpackSlotIcons = new Image[slotCount];
            refs.BackpackSlotCounts = new Text[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                var slotGo = new GameObject("BackpackSlot" + (i + 1));
                slotGo.transform.SetParent(refs.BackpackGridRoot, false);

                var slotImage = slotGo.AddComponent<Image>();
                slotImage.sprite = sprite;
                slotImage.color = new Color(0.08f, 0.1f, 0.14f, 0.65f);
                slotImage.raycastTarget = true;

                var slotUi = slotGo.AddComponent<BackpackSlotUI>();
                slotUi.SlotIndex = i;

                refs.BackpackSlotIcons[i] = CreateCenteredIcon("SlotIcon" + (i + 1), slotGo.transform, sprite, new Vector2(46f, 46f));
                refs.BackpackSlotCounts[i] = CreateLabel("SlotCount" + (i + 1), slotGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(1f, 0f), new Vector2(60f, 20f), new Vector2(-6f, 6f), 16,
                    new Color(0.98f, 0.88f, 0.38f, 1f), TextAnchor.LowerRight, font);
                refs.BackpackSlotCounts[i].gameObject.SetActive(false);
            }

            refs.BackpackPanel.gameObject.SetActive(false);
        }

        private static void BuildDragIcon(HudReferences refs, Sprite sprite)
        {
            var iconGo = new GameObject("DragIcon");
            iconGo.transform.SetParent(refs.Root, false);
            var rect = iconGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(40f, 40f);

            refs.DragIcon = iconGo.AddComponent<Image>();
            refs.DragIcon.sprite = sprite;
            refs.DragIcon.color = new Color(1f, 1f, 1f, 0.95f);
            refs.DragIcon.raycastTarget = false;

            var group = iconGo.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            iconGo.SetActive(false);
        }

        private static void BuildStaminaBar(HudReferences refs, Sprite sprite)
        {
            refs.StaminaPanel = CreatePanel("StaminaPanel", refs.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(260f, 18f), Vector2.zero,
                new Color(0.05f, 0.07f, 0.1f, 0.7f), sprite);

            CreateBar(refs.StaminaPanel, sprite, new Vector2(10f, 5f), new Vector2(240f, 8f),
                new Color(0.08f, 0.1f, 0.14f, 0.9f), new Color(0.3f, 0.88f, 0.45f, 1f), out refs.StaminaFill);

            refs.StaminaPanel.gameObject.SetActive(false);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 size, Vector2 position, Color color, Sprite sprite)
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
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;

            return rect;
        }

        private static Text CreateLabel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 size, Vector2 position, int fontSize, Color color, TextAnchor alignment, Font font)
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
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            var outline = labelGo.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(1f, -1f);

            return text;
        }

        private static TMP_Text CreateTMPLabel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 size, Vector2 position, int fontSize, Color color, TextAlignmentOptions alignment)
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
            text.outlineWidth = 0.15f;
            text.outlineColor = new Color32(0, 0, 0, 180);

            return text;
        }

        private static void CreateBar(Transform parent, Sprite sprite, Vector2 position, Vector2 size, Color bgColor, Color fillColor, out Image fill)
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
            bgImage.sprite = sprite;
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
            fill.sprite = sprite;
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
        }

        private static void CreateSlotBackground(Transform parent, Sprite sprite, Vector2 position, Vector2 size)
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
            image.sprite = sprite;
            image.color = new Color(0.08f, 0.1f, 0.14f, 0.65f);
            image.raycastTarget = false;
        }

        private static RectTransform CreateSlotRoot(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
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
            image.sprite = sprite;
            image.color = new Color(0.08f, 0.1f, 0.14f, 0.65f);
            image.raycastTarget = true;

            return rect;
        }

        private static Image CreateSlotIcon(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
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
            image.sprite = sprite;
            image.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            image.raycastTarget = false;
            return image;
        }

        private static Image CreateCenteredIcon(string name, Transform parent, Sprite sprite, Vector2 size)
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
            image.sprite = sprite;
            image.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            image.raycastTarget = false;
            return image;
        }

        private static void CreateCrosshairLine(Transform parent, Sprite sprite, Vector2 position, Vector2 size)
        {
            var lineGo = new GameObject("CrosshairLine");
            lineGo.transform.SetParent(parent, false);
            var rect = lineGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var image = lineGo.AddComponent<Image>();
            image.sprite = sprite;
            image.color = new Color(0.95f, 0.95f, 0.95f, 0.9f);
            image.raycastTarget = false;
        }

        private static void CreateCrosshairDot(Transform parent, Sprite sprite, Vector2 size)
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
            image.sprite = sprite;
            image.color = new Color(0.95f, 0.95f, 0.95f, 0.9f);
            image.raycastTarget = false;
        }
    }
}
