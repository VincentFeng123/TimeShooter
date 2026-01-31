using UnityEngine;

namespace TimeShooter
{
    public class PlayerCombat : MonoBehaviour
    {
        public bool InputLocked { get; set; }
        public int ActiveWeaponSlot => activeWeaponSlot;
        public bool IsGrenadeMode => grenadeMode;
        public int ActiveQuickSlot => activeQuickSlot;
        public bool IsUsingItem => itemUsing;
        public bool IsItemMode => itemMode;
        public bool IsEmptySlotSelected => emptySlotSelected;
        public float ItemUseProgress => itemUseDuration > 0f ? Mathf.Clamp01(itemUseElapsed / itemUseDuration) : 0f;
        public ItemId ActiveItemId => activeItemId;
        public float CurrentSpread => currentSpread;

        private PlayerStats stats;
        private PlayerInventory inventory;
        private Camera playerCamera;
        private PlayerViewModel viewModel;
        private PlayerLook playerLook;

        private int activeWeaponSlot;
        private int activeQuickSlot = -1;
        private bool grenadeMode;
        private bool grenadeAiming;
        private bool specialMode;
        private bool itemMode;
        private bool itemUsing;
        private float itemUseElapsed;
        private float itemUseDuration;
        private ItemId activeItemId = ItemId.Bandage;
        private bool emptySlotSelected;
        private float fireRateMultiplier = 1f;

        private float adsLerp;
        private float defaultFov = 60f;
        private float adsFov = 45f;

        private LineRenderer trajectoryLine;
        private const int TrajectorySteps = 20;
        private const float GrenadeRaiseDuration = 0.28f;
        private const float GrenadeRaiseAngle = 80f;
        private static readonly Vector3 GrenadeRaiseOffset = new Vector3(0f, 0.06f, 0.04f);

        private struct ModelPose
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public bool Valid;
        }

        private Transform grenadeOrigin;
        private ModelPose handPose;
        private ModelPose grenadePose;
        private float grenadeHoldElapsed = -1f;
        private Vector3 lastGrenadeOrigin;
        private bool hasGrenadeOrigin;

        [Header("Grenade Spawn Offset")]
        [Tooltip("Local offset applied to grenade spawn position (X = right, Y = up, Z = forward)")]
        public Vector3 grenadeSpawnOffset = Vector3.zero;
        private float recoilBloom;
        private WeaponId lastRecoilWeapon = WeaponId.BaseRifle;
        private float currentSpread;

        public void Initialize(PlayerStats playerStats, PlayerInventory playerInventory)
        {
            stats = playerStats;
            inventory = playerInventory;
        }

        public void SetCamera(Camera cam)
        {
            playerCamera = cam;
            if (playerCamera != null)
            {
                defaultFov = playerCamera.fieldOfView;
            }

            playerLook = playerCamera != null ? playerCamera.GetComponentInParent<PlayerLook>() : null;
            CreateTrajectoryLine();
        }

        public void SetViewModel(PlayerViewModel model)
        {
            viewModel = model;
            grenadeOrigin = FindModelChild(viewModel != null ? viewModel.GrenadeModel : null, "Grenade");
            CacheGrenadePoses();
            UpdateViewModel();
        }

        public void RefreshActiveQuickSlot()
        {
            if (inventory == null)
            {
                return;
            }

            if (emptySlotSelected)
            {
                return;
            }

            if (grenadeMode)
            {
                int grenadeSlot = inventory.FindQuickSlotIndexForGrenade();
                if (grenadeSlot >= 0)
                {
                    activeQuickSlot = grenadeSlot;
                }
            }
            else if (itemMode)
            {
                int itemSlot = inventory.FindQuickSlotIndexForItem(activeItemId);
                if (itemSlot >= 0)
                {
                    activeQuickSlot = itemSlot;
                }
            }
            else
            {
                SyncActiveQuickSlotToWeapon();
            }
        }

        private void Update()
        {
            if (InputLocked || playerCamera == null)
            {
                return;
            }

            if (activeQuickSlot < 0)
            {
                SyncActiveQuickSlotToWeapon();
            }

            HandleWeaponSelection();
            HandleDropInput();
            EnsureGrenadeState();
            HandleAim();
            HandleItemUseInput();
            HandleFire();
            UpdateItemUse(Time.deltaTime);
            UpdateGrenadeAimState();
            UpdateViewModel();
            UpdateGrenadeHoldAnimation(Time.deltaTime);
            UpdateGrenadeOriginCache();

            UpdateWeaponTimers(Time.deltaTime);
            UpdateRecoil(Time.deltaTime);
            UpdateTrajectoryPreview();
            UpdateSpreadIndicator();
        }

        private void HandleWeaponSelection()
        {
            // Number keys 1-4 (slot 5 is backpack)
            for (int i = 0; i < PlayerInventory.QuickSlotCount; i++)
            {
                if (InputBridge.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SelectHotbarSlot(i);
                    return;
                }
            }

            // Scroll wheel
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.1f)
            {
                int slotCount = PlayerInventory.QuickSlotCount;
                if (slotCount <= 0)
                {
                    return;
                }

                int current = Mathf.Clamp(inventory.SelectedHotbarIndex, 0, slotCount - 1);
                int next = scroll > 0
                    ? (current - 1 + slotCount) % slotCount
                    : (current + 1) % slotCount;
                SelectHotbarSlot(next);
            }
        }

        private void SelectHotbarSlot(int index)
        {
            if (inventory == null)
            {
                return;
            }

            if (index < 0 || index >= PlayerInventory.QuickSlotCount)
            {
                return;
            }

            CancelItemUse();
            inventory.SelectHotbar(index);

            var slot = inventory.GetHotbarSlot(index);
            if (slot.IsEmpty)
            {
                SelectEmptySlot(index);
                return;
            }

            var def = ItemDatabase.Get(slot.ItemId);
            if (def == null)
            {
                SelectEmptySlot(index);
                return;
            }

            if (def.IsWeapon)
            {
                activeWeaponSlot = index;
                grenadeMode = false;
                specialMode = false;
                grenadeAiming = false;
                itemMode = false;
                emptySlotSelected = false;
                activeQuickSlot = index;
            }
            else if (def.LegacyItemId == ItemId.Grenade)
            {
                if (slot.Count <= 0)
                {
                    SelectEmptySlot(index);
                    return;
                }
                grenadeMode = true;
                specialMode = false;
                grenadeAiming = false;
                itemMode = false;
                emptySlotSelected = false;
                activeQuickSlot = index;
            }
            else if (def.LegacyItemId.HasValue)
            {
                grenadeMode = false;
                specialMode = false;
                grenadeAiming = false;
                itemMode = true;
                activeItemId = def.LegacyItemId.Value;
                if (slot.Count <= 0)
                {
                    SelectEmptySlot(index);
                    return;
                }
                emptySlotSelected = false;
                activeQuickSlot = index;
            }
            else
            {
                SelectEmptySlot(index);
            }
        }

        private void HandleDropInput()
        {
            if (!InputBridge.GetKeyDown(KeyCode.G))
            {
                return;
            }

            if (inventory == null)
            {
                return;
            }

            // Don't drop while dragging in UI
            if (GameManager.Instance != null && GameManager.Instance.UI != null && GameManager.Instance.UI.IsDragging)
            {
                return;
            }

            int selectedIndex = inventory.SelectedHotbarIndex;
            var slot = inventory.GetHotbarSlot(selectedIndex);
            if (slot.IsEmpty)
            {
                return;
            }

            CancelItemUse();

            // Shift+G = drop all, G = drop 1
            int qty = Input.GetKey(KeyCode.LeftShift) ? slot.Count : 1;
            inventory.DropFromHotbar(selectedIndex, qty);

            // Check if slot is now empty
            var updatedSlot = inventory.GetHotbarSlot(selectedIndex);
            if (updatedSlot.IsEmpty)
            {
                SelectEmptySlot(selectedIndex);
            }
        }

        private void HandleAim()
        {
            bool aiming = InputBridge.GetMouseButton(1);
            float target = aiming ? 1f : 0f;
            adsLerp = Mathf.MoveTowards(adsLerp, target, Time.deltaTime / 1.0f);
            if (playerCamera != null)
            {
                playerCamera.fieldOfView = Mathf.Lerp(defaultFov, adsFov, adsLerp);
            }
        }

        private void HandleItemUseInput()
        {
            if (!itemMode || itemUsing || inventory == null || stats == null)
            {
                return;
            }

            if (InputBridge.GetMouseButtonDown(0))
            {
                StartItemUse();
            }
        }

        private void HandleFire()
        {
            if (InputBridge.GetKeyDown(KeyCode.R))
            {
                WeaponInstance reloadWeapon = GetActiveWeapon();
                if (reloadWeapon != null)
                {
                    reloadWeapon.StartReload();
                }
            }

            if (!InputBridge.GetMouseButton(0))
            {
                return;
            }

            if (emptySlotSelected)
            {
                return;
            }

            if (itemMode || itemUsing)
            {
                return;
            }

            if (grenadeMode)
            {
                return;
            }

            if (specialMode)
            {
                if (SimulationClock.Instance != null && SimulationClock.Instance.SimDeltaTime <= 0f)
                {
                    return;
                }

                UseSpecial();
                return;
            }

            WeaponInstance weapon = GetActiveWeapon();
            if (weapon == null)
            {
                return;
            }

            if (!weapon.CanFire)
            {
                return;
            }

            if (weapon.Config.Id == WeaponId.Knife)
            {
                PerformMelee(weapon);
                weapon.TriggerShot(fireRateMultiplier);
                return;
            }

            if (!weapon.HasAmmo)
            {
                return;
            }

            if (weapon.Config.SemiAuto && !InputBridge.GetMouseButtonDown(0))
            {
                return;
            }

            FireProjectileWeapon(weapon);
        }

        private void FireProjectileWeapon(WeaponInstance weapon)
        {
            weapon.TriggerShot(fireRateMultiplier);
            weapon.ConsumeAmmo();
            ApplyRecoil(weapon);
            AddRecoilBloom(weapon);

            if (weapon.Config.Id == WeaponId.Shotgun)
            {
                FireShotgun(weapon);
                return;
            }

            FireBullet(weapon, playerCamera.transform.forward, 0f);
        }

        private void FireShotgun(WeaponInstance weapon)
        {
            int pellets = 9;
            for (int i = 0; i < pellets; i++)
            {
                FireBullet(weapon, playerCamera.transform.forward, 7.5f);
            }
        }

        private void FireBullet(WeaponInstance weapon, Vector3 direction, float extraSpread)
        {
            float accuracy = Mathf.Clamp01(weapon.Config.Accuracy * stats.AccuracyMultiplier);
            float baseSpread = Mathf.Lerp(6f, 0.5f, accuracy);
            float spreadScale = GetWeaponSpreadScale(weapon.Config.Id);
            float movementSpread = GetMovementSpreadPenalty(weapon.Config.Id);
            float spread = baseSpread * spreadScale + movementSpread + recoilBloom + extraSpread;
            Vector3 spreadDir = ApplySpread(direction, spread);

            var bulletGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulletGo.name = "Bullet";
            bulletGo.transform.position = playerCamera.transform.position + spreadDir * 0.5f;
            bulletGo.transform.localScale = Vector3.one * 0.12f;
            Object.Destroy(bulletGo.GetComponent<SphereCollider>());

            var collider = bulletGo.AddComponent<SphereCollider>();
            collider.isTrigger = true;

            var bullet = bulletGo.AddComponent<Bullet>();
            bullet.Initialize(spreadDir, weapon.Config.BulletSpeed, weapon.Config.Range, weapon.Config.Damage, Team.Player);

            if (weapon.Config.Id == WeaponId.EmpLauncher)
            {
                bullet.SetStatusEffect(StatusEffectType.Emp, 4f, 1f);
            }
        }

        private void PerformMelee(WeaponInstance weapon)
        {
            var ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.SphereCast(ray, 0.6f, out RaycastHit hitInfo, weapon.Config.Range))
            {
                var damageable = hitInfo.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.ApplyDamage(new DamageInfo(weapon.Config.Damage, Team.Player));
                }
            }
        }

        public void SetFireRateMultiplier(float multiplier)
        {
            fireRateMultiplier = Mathf.Clamp(multiplier, 0.5f, 2f);
        }

        private void ThrowGrenade()
        {
            int selectedIndex = inventory.SelectedHotbarIndex;
            var slot = inventory.GetHotbarSlot(selectedIndex);

            if (slot.IsEmpty || slot.ItemId != "grenade" || slot.Count <= 0)
            {
                return;
            }

            // IMPORTANT: Capture grenade origin BEFORE consuming/hiding the grenade model
            Vector3 spawnPosition = GetGrenadeOrigin();

            // Consume one grenade from the hotbar slot
            inventory.ConsumeFromHotbarSlot(selectedIndex, 1);

            // Check if slot is now empty
            var updatedSlot = inventory.GetHotbarSlot(selectedIndex);
            if (updatedSlot.IsEmpty || updatedSlot.Count <= 0)
            {
                grenadeMode = false;
                grenadeAiming = false;
                SelectEmptySlot(selectedIndex);
            }

            var grenadeGo = CreateGrenadeInstance();
            grenadeGo.transform.position = spawnPosition;

            var grenade = grenadeGo.AddComponent<Grenade>();
            Vector3 launchVelocity = playerCamera.transform.forward * 8f + Vector3.up * 2.5f;
            grenade.Initialize(launchVelocity, GameConfig.GrenadeFuseSeconds, 4f, 80f, 6f);
        }

        private GameObject CreateGrenadeInstance()
        {
            var prefab = Resources.Load<GameObject>("Models/GrenadeModel");
            GameObject grenadeGo;
            if (prefab != null)
            {
                grenadeGo = Instantiate(prefab);
                grenadeGo.name = "Grenade";
            }
            else
            {
                grenadeGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                grenadeGo.name = "Grenade";
                grenadeGo.transform.localScale = Vector3.one * 0.2f;
            }

            var collider = grenadeGo.GetComponent<Collider>();
            if (collider == null)
            {
                collider = grenadeGo.AddComponent<SphereCollider>();
            }

            foreach (var col in grenadeGo.GetComponentsInChildren<Collider>())
            {
                col.isTrigger = true;
            }
            return grenadeGo;
        }

        private void UseSpecial()
        {
            if (inventory.OverrideCharges <= 0)
            {
                return;
            }

            if (!inventory.ConsumeItem(ItemId.OverrideModule))
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.StageManager != null)
            {
                GameManager.Instance.StageManager.TriggerOverride();
            }
        }

        private void UpdateWeaponTimers(float dt)
        {
            // Update timers for all weapons in hotbar
            for (int i = 0; i < PlayerInventory.QuickSlotCount; i++)
            {
                var slot = inventory.GetHotbarSlot(i);
                if (slot.Weapon != null)
                {
                    slot.Weapon.UpdateTimers(dt);
                }
            }
        }

        private void CreateTrajectoryLine()
        {
            if (trajectoryLine != null)
            {
                return;
            }

            var lineGo = new GameObject("GrenadeTrajectory");
            lineGo.transform.SetParent(transform, false);
            trajectoryLine = lineGo.AddComponent<LineRenderer>();
            trajectoryLine.positionCount = TrajectorySteps;
            trajectoryLine.startWidth = 0.02f;
            trajectoryLine.endWidth = 0.02f;
            trajectoryLine.material = new Material(Shader.Find("Sprites/Default"));
            trajectoryLine.startColor = Color.yellow;
            trajectoryLine.endColor = Color.yellow;
            trajectoryLine.enabled = false;
        }

        private void UpdateTrajectoryPreview()
        {
            if (trajectoryLine == null)
            {
                return;
            }

            if (!grenadeMode || !grenadeAiming || inventory == null)
            {
                trajectoryLine.enabled = false;
                return;
            }

            var slot = inventory.GetHotbarSlot(inventory.SelectedHotbarIndex);
            if (slot.IsEmpty || slot.ItemId != "grenade" || slot.Count <= 0)
            {
                trajectoryLine.enabled = false;
                return;
            }

            trajectoryLine.enabled = true;
            SimulateGrenadeTrajectory();
        }

        private void UpdateGrenadeAimState()
        {
            if (!grenadeMode)
            {
                grenadeAiming = false;
                return;
            }

            if (inventory == null)
            {
                grenadeAiming = false;
                return;
            }

            // Check current slot has grenades
            var slot = inventory.GetHotbarSlot(inventory.SelectedHotbarIndex);
            if (slot.IsEmpty || slot.ItemId != "grenade" || slot.Count <= 0)
            {
                grenadeAiming = false;
                return;
            }

            if (InputBridge.GetMouseButtonDown(0))
            {
                grenadeAiming = true;
            }

            if (InputBridge.GetMouseButtonUp(0) && grenadeAiming)
            {
                grenadeAiming = false;
                ThrowGrenade();
            }
        }

        private void SimulateGrenadeTrajectory()
        {
            Vector3 position = GetGrenadeOrigin();
            Vector3 velocity = playerCamera.transform.forward * 8f + Vector3.up * 2.5f;
            float dt = 1.2f / (TrajectorySteps - 1);
            float radius = GameConfig.GrenadeRadius;

            for (int i = 0; i < TrajectorySteps; i++)
            {
                trajectoryLine.SetPosition(i, position);

                velocity += Physics.gravity * dt;
                Vector3 movement = velocity * dt;
                if (movement.sqrMagnitude <= 0.000001f)
                {
                    continue;
                }

                if (Physics.SphereCast(position, radius, movement.normalized, out RaycastHit hit, movement.magnitude,
                    ~0, QueryTriggerInteraction.Ignore))
                {
                    position = hit.point + hit.normal * radius;
                    velocity = Vector3.Reflect(velocity, hit.normal) * GameConfig.GrenadeBounceDamping;
                    if (velocity.magnitude < GameConfig.GrenadeMinBounceSpeed)
                    {
                        velocity = Vector3.zero;
                    }
                }
                else
                {
                    position += movement;
                }
            }
        }

        private Vector3 GetGrenadeOrigin()
        {
            Vector3 origin;
            bool usedViewModelOrigin = TryGetGrenadeOrigin(out origin);
            if (usedViewModelOrigin)
            {
                lastGrenadeOrigin = origin;
                hasGrenadeOrigin = true;
            }
            else if (hasGrenadeOrigin)
            {
                origin = lastGrenadeOrigin;
            }
            else if (playerCamera != null)
            {
                origin = playerCamera.transform.position + playerCamera.transform.forward * 0.8f;
            }
            else
            {
                origin = transform.position + transform.forward * 0.8f;
            }

            // Only apply the offset when falling back to a camera-based origin.
            if (!usedViewModelOrigin && playerCamera != null && grenadeSpawnOffset != Vector3.zero)
            {
                origin += playerCamera.transform.right * grenadeSpawnOffset.x;
                origin += playerCamera.transform.up * grenadeSpawnOffset.y;
                origin += playerCamera.transform.forward * grenadeSpawnOffset.z;
            }

            return origin;
        }

        private void UpdateGrenadeOriginCache()
        {
            if (TryGetGrenadeOrigin(out Vector3 origin))
            {
                lastGrenadeOrigin = origin;
                hasGrenadeOrigin = true;
            }
        }

        private bool TryGetGrenadeOrigin(out Vector3 origin)
        {
            var resolvedViewModel = ResolveViewModel();

            // First priority: Use explicit GrenadeThrowPoint if assigned
            if (resolvedViewModel != null && resolvedViewModel.GrenadeThrowPoint != null)
            {
                origin = resolvedViewModel.GrenadeThrowPoint.position;
                return true;
            }

            // Second priority: use the held grenade mesh position (tracks the raise animation).
            if (resolvedViewModel != null && resolvedViewModel.GrenadeModel != null)
            {
                var grenadeModel = resolvedViewModel.GrenadeModel;

                // Prefer a child named "Grenade" if present (matches the visible mesh).
                if (grenadeOrigin == null)
                {
                    grenadeOrigin = FindModelChild(grenadeModel, "Grenade");
                }

                if (grenadeOrigin != null)
                {
                    // Use the transform position directly to avoid mesh-bounds offsets.
                    origin = grenadeOrigin.position;
                    return true;
                }

                // Fall back to any renderer on the grenade model, then to the model root.
                origin = grenadeModel.transform.position;
                return true;
            }

            origin = Vector3.zero;
            return false;
        }

        private PlayerViewModel ResolveViewModel()
        {
            if (viewModel != null)
            {
                return viewModel;
            }

            viewModel = GetComponentInChildren<PlayerViewModel>(true);
            return viewModel;
        }

        private void UpdateGrenadeHoldAnimation(float dt)
        {
            if (viewModel == null)
            {
                return;
            }

            if (!handPose.Valid || !grenadePose.Valid)
            {
                CacheGrenadePoses();
            }

            bool shouldRaise = grenadeMode && grenadeAiming && viewModel.GrenadeModel != null;
            if (!shouldRaise)
            {
                grenadeHoldElapsed = -1f;
                ResetGrenadePose();
                return;
            }

            if (grenadeHoldElapsed < 0f)
            {
                grenadeHoldElapsed = 0f;
            }
            grenadeHoldElapsed += dt;

            float t = Mathf.Clamp01(grenadeHoldElapsed / GrenadeRaiseDuration);
            ApplyGrenadePose(t);
        }

        private void ApplyGrenadePose(float t)
        {
            Quaternion raiseRotation = Quaternion.Euler(-GrenadeRaiseAngle * t, 0f, 0f);
            Vector3 offset = GrenadeRaiseOffset * t;

            if (viewModel.HandModel != null && handPose.Valid)
            {
                var handTransform = viewModel.HandModel.transform;
                handTransform.localPosition = handPose.Position + offset;
                handTransform.localRotation = handPose.Rotation * raiseRotation;
            }

            if (viewModel.GrenadeModel != null && grenadePose.Valid)
            {
                var grenadeTransform = viewModel.GrenadeModel.transform;
                grenadeTransform.localPosition = grenadePose.Position + offset;
                grenadeTransform.localRotation = grenadePose.Rotation * raiseRotation;
            }
        }

        private void ResetGrenadePose()
        {
            if (viewModel == null)
            {
                return;
            }

            if (viewModel.HandModel != null && handPose.Valid)
            {
                var handTransform = viewModel.HandModel.transform;
                handTransform.localPosition = handPose.Position;
                handTransform.localRotation = handPose.Rotation;
            }

            if (viewModel.GrenadeModel != null && grenadePose.Valid)
            {
                var grenadeTransform = viewModel.GrenadeModel.transform;
                grenadeTransform.localPosition = grenadePose.Position;
                grenadeTransform.localRotation = grenadePose.Rotation;
            }
        }

        private void CacheGrenadePoses()
        {
            if (viewModel == null)
            {
                handPose.Valid = false;
                grenadePose.Valid = false;
                return;
            }

            CacheModelPose(viewModel.HandModel, ref handPose);
            CacheModelPose(viewModel.GrenadeModel, ref grenadePose);
        }

        private static void CacheModelPose(GameObject model, ref ModelPose pose)
        {
            if (model == null)
            {
                pose.Valid = false;
                return;
            }

            pose.Position = model.transform.localPosition;
            pose.Rotation = model.transform.localRotation;
            pose.Valid = true;
        }

        private void UpdateViewModel()
        {
            if (viewModel == null)
            {
                return;
            }

            if (emptySlotSelected)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.None);
                return;
            }

            if (grenadeMode && inventory != null)
            {
                var slot = inventory.GetHotbarSlot(inventory.SelectedHotbarIndex);
                if (!slot.IsEmpty && slot.ItemId == "grenade" && slot.Count > 0)
                {
                    viewModel.SetActive(PlayerViewModel.ViewType.Grenade);
                    return;
                }
            }

            if (itemMode)
            {
                if (inventory != null && inventory.GetItemCount(activeItemId) > 0)
                {
                    viewModel.SetItem(activeItemId);
                    viewModel.SetActive(PlayerViewModel.ViewType.Item);
                }
                else
                {
                    viewModel.SetActive(PlayerViewModel.ViewType.None);
                }
                return;
            }

            var weapon = GetActiveWeapon();
            if (weapon == null)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.None);
                return;
            }

            if (weapon.Config.Id == WeaponId.Knife)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.Knife);
            }
            else if (weapon.Config.Id == WeaponId.PrecisionPistol)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.Pistol);
            }
            else if (weapon.Config.Id == WeaponId.Smg)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.Smg);
            }
            else if (weapon.Config.Id == WeaponId.Shotgun)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.Shotgun);
            }
            else if (weapon.Config.Id == WeaponId.MarksmanRifle)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.Marksman);
            }
            else if (weapon.Config.Id == WeaponId.EmpLauncher)
            {
                viewModel.SetActive(PlayerViewModel.ViewType.EmpLauncher);
            }
            else
            {
                viewModel.SetActive(PlayerViewModel.ViewType.Rifle);
            }
        }

        private WeaponInstance GetActiveWeapon()
        {
            // Get weapon from the selected hotbar slot
            var slot = inventory.GetHotbarSlot(activeWeaponSlot);
            return slot.Weapon;
        }

        private void EnsureGrenadeState()
        {
            if (!grenadeMode || inventory == null)
            {
                return;
            }

            // Check if current hotbar slot still has grenades
            var slot = inventory.GetHotbarSlot(inventory.SelectedHotbarIndex);
            if (slot.IsEmpty || slot.ItemId != "grenade" || slot.Count <= 0)
            {
                grenadeMode = false;
                grenadeAiming = false;
                SelectEmptySlot(inventory.SelectedHotbarIndex);
            }
        }

        public void EquipQuickSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= PlayerInventory.QuickSlotCount)
            {
                return;
            }

            SelectQuickSlot(slotIndex);
        }

        private void SelectQuickSlot(int slotIndex)
        {
            if (inventory == null)
            {
                return;
            }

            if (slotIndex < 0 || slotIndex >= PlayerInventory.QuickSlotCount)
            {
                return;
            }

            // Keep selected hotbar index aligned with the quick slot the UI equips.
            inventory.SelectHotbar(slotIndex);
            CancelItemUse();
            var slot = inventory.GetQuickSlot(slotIndex);
            if (slot.Type == QuickSlotType.None)
            {
                SelectEmptySlot(slotIndex);
                return;
            }

            if (slot.Type == QuickSlotType.Weapon)
            {
                activeWeaponSlot = slot.WeaponSlot;
                grenadeMode = false;
                specialMode = false;
                grenadeAiming = false;
                itemMode = false;
                emptySlotSelected = false;
                activeQuickSlot = slotIndex;
            }
            else if (slot.Type == QuickSlotType.Grenade)
            {
                if (inventory.GrenadeCount <= 0)
                {
                    SelectEmptySlot(slotIndex);
                    return;
                }

                grenadeMode = true;
                specialMode = false;
                grenadeAiming = false;
                itemMode = false;
                emptySlotSelected = false;
                activeQuickSlot = slotIndex;
            }
            else if (slot.Type == QuickSlotType.Item)
            {
                grenadeMode = false;
                specialMode = false;
                grenadeAiming = false;
                itemMode = true;
                activeItemId = slot.ItemId;
                if (inventory.GetItemCount(slot.ItemId) <= 0)
                {
                    SelectEmptySlot(slotIndex);
                    return;
                }
                emptySlotSelected = false;
                activeQuickSlot = slotIndex;
            }
        }

        private void SelectEmptySlot(int slotIndex)
        {
            grenadeMode = false;
            grenadeAiming = false;
            specialMode = false;
            itemMode = false;
            CancelItemUse();
            emptySlotSelected = true;
            activeQuickSlot = slotIndex;
        }

        private void SyncActiveQuickSlotToWeapon()
        {
            if (inventory == null)
            {
                return;
            }

            int slotIndex = inventory.FindQuickSlotIndexForWeapon(activeWeaponSlot);
            if (slotIndex >= 0)
            {
                activeQuickSlot = slotIndex;
            }
        }

        private void StartItemUse()
        {
            if (inventory == null || stats == null)
            {
                return;
            }

            if (activeItemId == ItemId.Bandage)
            {
                var bandageConfig = GameConfig.GetItemConfig(activeItemId);
                float cap = bandageConfig.HealCap > 0f ? Mathf.Min(bandageConfig.HealCap, stats.MaxHealth) : stats.MaxHealth;
                if (stats.CurrentHealth >= cap && !stats.HasStatus(StatusEffectType.Bleeding))
                {
                    int capValue = Mathf.RoundToInt(cap);
                    GameManager.Instance?.UI?.ShowMessage("Bandage requires health below " + capValue + ".");
                    return;
                }
            }

            if (!inventory.CanUseItem(activeItemId, stats))
            {
                return;
            }

            var config = GameConfig.GetItemConfig(activeItemId);
            itemUseDuration = Mathf.Max(0.1f, config.UseDuration);
            itemUseElapsed = 0f;
            itemUsing = true;
        }

        private void UpdateItemUse(float dt)
        {
            if (!itemUsing)
            {
                return;
            }

            if (!InputBridge.GetMouseButton(0))
            {
                CancelItemUse();
                return;
            }

            itemUseElapsed += dt;
            if (itemUseElapsed < itemUseDuration)
            {
                return;
            }

            itemUsing = false;
            itemUseElapsed = itemUseDuration;
            inventory.TryUseItem(activeItemId, stats);
            if (inventory.GetItemCount(activeItemId) <= 0)
            {
                itemMode = false;
                SelectEmptySlot(activeQuickSlot);
            }
        }

        private void CancelItemUse()
        {
            if (!itemUsing)
            {
                return;
            }

            itemUsing = false;
            itemUseElapsed = 0f;
            itemUseDuration = 0f;
        }

        private static Transform FindModelChild(GameObject root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name))
            {
                return null;
            }

            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var transform in transforms)
            {
                if (transform != null && transform.name == name)
                {
                    return transform;
                }
            }

            return null;
        }

        private void ApplyRecoil(WeaponInstance weapon)
        {
            if (playerLook == null || weapon == null)
            {
                return;
            }

            float kick = GetWeaponRecoilKick(weapon.Config.Id);
            if (kick <= 0f)
            {
                return;
            }

            playerLook.AddRecoil(kick);
            viewModel?.FireWeaponRecoil(weapon.Config.Id);
        }

        private void AddRecoilBloom(WeaponInstance weapon)
        {
            if (weapon == null)
            {
                return;
            }

            WeaponId id = weapon.Config.Id;
            if (id != lastRecoilWeapon)
            {
                recoilBloom = 0f;
                lastRecoilWeapon = id;
            }

            recoilBloom = Mathf.Min(recoilBloom + GetWeaponRecoilBloomKick(id), GetWeaponRecoilBloomMax(id));
        }

        private void UpdateRecoil(float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            WeaponInstance weapon = GetActiveWeapon();
            if (weapon != null && weapon.Config.Id != lastRecoilWeapon)
            {
                recoilBloom = 0f;
                lastRecoilWeapon = weapon.Config.Id;
            }

            if (recoilBloom <= 0f)
            {
                return;
            }

            recoilBloom = Mathf.MoveTowards(recoilBloom, 0f, GetWeaponRecoilBloomRecovery(lastRecoilWeapon) * dt);
        }

        private float GetMovementSpreadPenalty(WeaponId id)
        {
            var controller = GameManager.Instance != null ? GameManager.Instance.PlayerController : null;
            if (controller == null || !controller.IsMoving)
            {
                return 0f;
            }

            float speedFactor = Mathf.Clamp01(controller.SpeedRatio);
            float penalty = GetWeaponMovementSpread(id) * speedFactor;

            if (controller.IsProne)
            {
                penalty *= 0.55f;
            }
            else if (controller.IsCrouching)
            {
                penalty *= 0.75f;
            }

            return penalty;
        }

        private float GetWeaponSpreadScale(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return 1.15f;
                case WeaponId.Shotgun:
                    return 1.2f;
                case WeaponId.PrecisionPistol:
                    return 0.9f;
                case WeaponId.MarksmanRifle:
                    return 0.75f;
                case WeaponId.EmpLauncher:
                    return 1.05f;
                default:
                    return 1f;
            }
        }

        private float GetWeaponMovementSpread(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return 2.2f;
                case WeaponId.Shotgun:
                    return 1.4f;
                case WeaponId.PrecisionPistol:
                    return 1.2f;
                case WeaponId.MarksmanRifle:
                    return 2.6f;
                case WeaponId.EmpLauncher:
                    return 2.0f;
                default:
                    return 1.6f;
            }
        }

        private float GetWeaponRecoilKick(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return 0.8f;
                case WeaponId.Shotgun:
                    return 3.2f;
                case WeaponId.PrecisionPistol:
                    return 1.6f;
                case WeaponId.MarksmanRifle:
                    return 2.8f;
                case WeaponId.EmpLauncher:
                    return 2.0f;
                default:
                    return 1.2f;
            }
        }

        private float GetWeaponRecoilBloomKick(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return 0.35f;
                case WeaponId.Shotgun:
                    return 1.2f;
                case WeaponId.PrecisionPistol:
                    return 0.7f;
                case WeaponId.MarksmanRifle:
                    return 1.0f;
                case WeaponId.EmpLauncher:
                    return 0.9f;
                default:
                    return 0.6f;
            }
        }

        private float GetWeaponRecoilBloomMax(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return 3.5f;
                case WeaponId.Shotgun:
                    return 4.5f;
                case WeaponId.PrecisionPistol:
                    return 3.0f;
                case WeaponId.MarksmanRifle:
                    return 4.0f;
                case WeaponId.EmpLauncher:
                    return 3.5f;
                default:
                    return 3.2f;
            }
        }

        private float GetWeaponRecoilBloomRecovery(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return 6.5f;
                case WeaponId.Shotgun:
                    return 5.0f;
                case WeaponId.PrecisionPistol:
                    return 6.0f;
                case WeaponId.MarksmanRifle:
                    return 4.5f;
                case WeaponId.EmpLauncher:
                    return 5.5f;
                default:
                    return 6.0f;
            }
        }

        private void UpdateSpreadIndicator()
        {
            if (inventory == null || stats == null || emptySlotSelected || grenadeMode || itemMode || specialMode)
            {
                currentSpread = 0f;
                return;
            }

            WeaponInstance weapon = GetActiveWeapon();
            if (weapon == null)
            {
                currentSpread = 0f;
                return;
            }

            float accuracy = Mathf.Clamp01(weapon.Config.Accuracy * stats.AccuracyMultiplier);
            float baseSpread = Mathf.Lerp(6f, 0.5f, accuracy);
            float spreadScale = GetWeaponSpreadScale(weapon.Config.Id);
            float movementSpread = GetMovementSpreadPenalty(weapon.Config.Id);
            currentSpread = baseSpread * spreadScale + movementSpread + recoilBloom;
        }

        private Vector3 ApplySpread(Vector3 direction, float spreadAngle)
        {
            if (spreadAngle <= 0f)
            {
                return direction;
            }

            float yaw = Random.Range(-spreadAngle, spreadAngle);
            float pitch = Random.Range(-spreadAngle, spreadAngle);
            Quaternion spreadRot = Quaternion.Euler(pitch, yaw, 0f);
            return spreadRot * direction;
        }
    }
}
