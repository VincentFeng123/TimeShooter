using System;
using UnityEngine;

namespace TimeShooter
{
    public class PlayerInventory : MonoBehaviour
    {
        public const int HotbarSlotCount = 5;
        public const int QuickSlotCount = HotbarSlotCount - 1;
        public const int BackpackHotbarIndex = HotbarSlotCount - 1;
        public const int BackpackSlotCount = 12;

        [Serializable]
        public class Slot
        {
            public string ItemId;
            public int Count;
            public WeaponInstance Weapon;

            public bool IsEmpty => string.IsNullOrEmpty(ItemId);

            public void Clear()
            {
                ItemId = null;
                Count = 0;
                Weapon = null;
            }

            public void Set(string itemId, int count, WeaponInstance weapon = null)
            {
                ItemId = itemId;
                Count = count;
                Weapon = weapon;
            }

            public void CopyFrom(Slot other)
            {
                ItemId = other.ItemId;
                Count = other.Count;
                Weapon = other.Weapon;
            }
        }

        private Slot[] hotbar = new Slot[HotbarSlotCount];
        private Slot[] backpack = new Slot[BackpackSlotCount];

        public int SelectedHotbarIndex { get; private set; }

        public event Action OnInventoryChanged;

        private void Awake()
        {
            for (int i = 0; i < HotbarSlotCount; i++)
                hotbar[i] = new Slot();
            for (int i = 0; i < BackpackSlotCount; i++)
                backpack[i] = new Slot();

            ItemDatabase.Initialize();
        }

        private void Start()
        {
            InitializeDefaultLoadout();
        }

        private void InitializeDefaultLoadout()
        {
            // Slot 0: Rifle
            hotbar[0].Set("rifle", 1, new WeaponInstance(GameConfig.GetWeaponConfig(WeaponId.BaseRifle)));

            // Slot 1: Pistol
            hotbar[1].Set("pistol", 1, new WeaponInstance(GameConfig.GetWeaponConfig(WeaponId.PrecisionPistol)));

            // Slot 2: Grenades
            hotbar[2].Set("grenade", 2);

            // Slot 3: Knife
            hotbar[3].Set("knife", 1, new WeaponInstance(GameConfig.GetWeaponConfig(WeaponId.Knife)));

            // Slot 4: Backpack entry (reserved)
            hotbar[BackpackHotbarIndex].Clear();

            SelectedHotbarIndex = 0;
            OnInventoryChanged?.Invoke();
        }

        public Slot GetHotbarSlot(int index)
        {
            if (index < 0 || index >= HotbarSlotCount) return null;
            return hotbar[index];
        }

        public Slot GetBackpackSlot(int index)
        {
            if (index < 0 || index >= BackpackSlotCount) return null;
            return backpack[index];
        }

        // RULE 2: Swap any two slots
        public bool SwapSlots(bool sourceIsHotbar, int sourceIndex, bool targetIsHotbar, int targetIndex)
        {
            if ((sourceIsHotbar && IsBackpackHotbarSlot(sourceIndex)) ||
                (targetIsHotbar && IsBackpackHotbarSlot(targetIndex)))
            {
                return false;
            }

            Slot source = sourceIsHotbar ? GetHotbarSlot(sourceIndex) : GetBackpackSlot(sourceIndex);
            Slot target = targetIsHotbar ? GetHotbarSlot(targetIndex) : GetBackpackSlot(targetIndex);

            if (source == null || target == null) return false;
            if (source.IsEmpty) return false;
            if (sourceIsHotbar == targetIsHotbar && sourceIndex == targetIndex) return false;

            // Stack same items if possible
            if (!target.IsEmpty && source.ItemId == target.ItemId && IsStackable(source.ItemId))
            {
                int maxStack = GetMaxStack(source.ItemId);
                int canAdd = maxStack - target.Count;
                if (canAdd > 0)
                {
                    int toAdd = Mathf.Min(canAdd, source.Count);
                    target.Count += toAdd;
                    source.Count -= toAdd;
                    if (source.Count <= 0) source.Clear();
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            // Swap
            string tempId = target.ItemId;
            int tempCount = target.Count;
            WeaponInstance tempWeapon = target.Weapon;

            target.ItemId = source.ItemId;
            target.Count = source.Count;
            target.Weapon = source.Weapon;

            source.ItemId = tempId;
            source.Count = tempCount;
            source.Weapon = tempWeapon;

            OnInventoryChanged?.Invoke();
            return true;
        }

        // RULE 1: Drop from hotbar (G key)
        public bool DropFromHotbar(int index, int quantity = 1)
        {
            if (IsBackpackHotbarSlot(index))
            {
                return false;
            }

            var slot = GetHotbarSlot(index);
            if (slot == null || slot.IsEmpty) return false;

            int toDrop = Mathf.Min(quantity, slot.Count);
            SpawnDroppedItem(slot.ItemId, toDrop, slot.Weapon);

            slot.Count -= toDrop;
            if (slot.Count <= 0) slot.Clear();

            OnInventoryChanged?.Invoke();
            return true;
        }

        // RULE 1: Drop from backpack (drag outside)
        public bool DropFromBackpack(int index, int quantity = int.MaxValue)
        {
            var slot = GetBackpackSlot(index);
            if (slot == null || slot.IsEmpty) return false;

            int toDrop = Mathf.Min(quantity, slot.Count);
            SpawnDroppedItem(slot.ItemId, toDrop, slot.Weapon);

            slot.Count -= toDrop;
            if (slot.Count <= 0) slot.Clear();

            OnInventoryChanged?.Invoke();
            return true;
        }

        private void SpawnDroppedItem(string itemId, int count, WeaponInstance weapon)
        {
            Vector3 dropPos = GetDropPosition();
            var def = ItemDatabase.Get(itemId);
            if (def == null) return;

            if (def.IsWeapon && def.WeaponType.HasValue)
            {
                ItemPickup.SpawnWeaponPickup(def.WeaponType.Value, dropPos, true);
            }
            else if (def.LegacyItemId.HasValue)
            {
                ItemPickup.SpawnItemPickup(def.LegacyItemId.Value, dropPos, count);
            }
        }

        private Vector3 GetDropPosition()
        {
            var cam = Camera.main;
            if (cam != null)
                return cam.transform.position + cam.transform.forward * 1.5f;
            return transform.position + transform.forward * 1.5f;
        }

        // RULE 4: Pickup always to backpack
        public bool PickupItem(string itemId, int count, WeaponInstance weapon = null)
        {
            // First try to stack
            if (IsStackable(itemId))
            {
                int remaining = count;

                // Stack in backpack first
                for (int i = 0; i < BackpackSlotCount && remaining > 0; i++)
                {
                    if (backpack[i].ItemId == itemId)
                    {
                        int maxStack = GetMaxStack(itemId);
                        int canAdd = maxStack - backpack[i].Count;
                        if (canAdd > 0)
                        {
                            int toAdd = Mathf.Min(canAdd, remaining);
                            backpack[i].Count += toAdd;
                            remaining -= toAdd;
                        }
                    }
                }

                // Then stack in hotbar
                for (int i = 0; i < QuickSlotCount && remaining > 0; i++)
                {
                    if (hotbar[i].ItemId == itemId)
                    {
                        int maxStack = GetMaxStack(itemId);
                        int canAdd = maxStack - hotbar[i].Count;
                        if (canAdd > 0)
                        {
                            int toAdd = Mathf.Min(canAdd, remaining);
                            hotbar[i].Count += toAdd;
                            remaining -= toAdd;
                        }
                    }
                }

                if (remaining <= 0)
                {
                    OnInventoryChanged?.Invoke();
                    return true;
                }
                count = remaining;
            }

            // RULE 3: Find empty backpack slot
            for (int i = 0; i < BackpackSlotCount; i++)
            {
                if (backpack[i].IsEmpty)
                {
                    backpack[i].Set(itemId, count, weapon);
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            // Backpack full
            return false;
        }

        public bool IsBackpackFull()
        {
            for (int i = 0; i < BackpackSlotCount; i++)
                if (backpack[i].IsEmpty) return false;
            return true;
        }

        public void SelectHotbar(int index)
        {
            if (index < 0 || index >= QuickSlotCount) return;
            SelectedHotbarIndex = index;
        }

        public Slot GetSelectedSlot()
        {
            return GetHotbarSlot(SelectedHotbarIndex);
        }

        private bool IsStackable(string itemId)
        {
            var def = ItemDatabase.Get(itemId);
            return def != null && def.Stackable;
        }

        private int GetMaxStack(string itemId)
        {
            var def = ItemDatabase.Get(itemId);
            return def?.MaxStack ?? 1;
        }

        // Legacy compatibility
        public int GrenadeCount => GetTotalCount("grenade");
        public int OverrideCharges => GetTotalCount("override_module");
        public int BandageCount => GetTotalCount("bandage");
        public int SmallMedkitCount => GetTotalCount("small_medkit");
        public int LargeMedkitCount => GetTotalCount("large_medkit");
        public int AdrenalineCount => GetTotalCount("adrenaline");
        public int NanoInjectorCount => GetTotalCount("nano_injector");
        public int LightArmorCount => GetTotalCount("light_armor");
        public int MediumArmorCount => GetTotalCount("medium_armor");
        public int HeavyArmorCount => GetTotalCount("heavy_armor");

        public int GetTotalCount(string itemId)
        {
            int total = 0;
            for (int i = 0; i < QuickSlotCount; i++)
                if (hotbar[i].ItemId == itemId) total += hotbar[i].Count;
            for (int i = 0; i < BackpackSlotCount; i++)
                if (backpack[i].ItemId == itemId) total += backpack[i].Count;
            return total;
        }

        public int GetItemCount(ItemId itemId)
        {
            string id = ItemDatabase.GetIdFromLegacy(itemId);
            return id != null ? GetTotalCount(id) : 0;
        }

        public bool ConsumeItem(string itemId, int amount = 1)
        {
            for (int i = 0; i < QuickSlotCount && amount > 0; i++)
            {
                if (hotbar[i].ItemId == itemId)
                {
                    int take = Mathf.Min(amount, hotbar[i].Count);
                    hotbar[i].Count -= take;
                    amount -= take;
                    if (hotbar[i].Count <= 0) hotbar[i].Clear();
                }
            }
            for (int i = 0; i < BackpackSlotCount && amount > 0; i++)
            {
                if (backpack[i].ItemId == itemId)
                {
                    int take = Mathf.Min(amount, backpack[i].Count);
                    backpack[i].Count -= take;
                    amount -= take;
                    if (backpack[i].Count <= 0) backpack[i].Clear();
                }
            }
            OnInventoryChanged?.Invoke();
            return amount <= 0;
        }

        public bool ConsumeItem(ItemId itemId)
        {
            string id = ItemDatabase.GetIdFromLegacy(itemId);
            return id != null && ConsumeItem(id, 1);
        }

        public bool ConsumeFromHotbarSlot(int index, int amount = 1)
        {
            if (IsBackpackHotbarSlot(index))
            {
                return false;
            }

            var slot = GetHotbarSlot(index);
            if (slot == null || slot.IsEmpty || slot.Count < amount) return false;
            slot.Count -= amount;
            if (slot.Count <= 0) slot.Clear();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void AddOverrideCharges(int count)
        {
            PickupItem("override_module", count);
        }

        public WeaponInstance GetWeaponSlot(int index)
        {
            if (index >= 0 && index < QuickSlotCount)
                return hotbar[index].Weapon;
            return null;
        }

        public void SetWeaponSlot(int index, WeaponInstance weapon)
        {
            if (index >= 0 && index < QuickSlotCount)
            {
                hotbar[index].Weapon = weapon;
                OnInventoryChanged?.Invoke();
            }
        }

        public QuickSlot GetQuickSlot(int index)
        {
            if (index < 0 || index >= QuickSlotCount)
            {
                return new QuickSlot { Type = QuickSlotType.None, WeaponSlot = -1 };
            }

            var slot = GetHotbarSlot(index);
            if (slot == null || slot.IsEmpty)
                return new QuickSlot { Type = QuickSlotType.None, WeaponSlot = -1 };

            var def = ItemDatabase.Get(slot.ItemId);
            if (def == null)
                return new QuickSlot { Type = QuickSlotType.None, WeaponSlot = -1 };

            if (def.IsWeapon)
                return new QuickSlot { Type = QuickSlotType.Weapon, WeaponSlot = index };
            if (slot.ItemId == "grenade")
                return new QuickSlot { Type = QuickSlotType.Grenade, WeaponSlot = -1 };
            if (def.LegacyItemId.HasValue)
                return new QuickSlot { Type = QuickSlotType.Item, ItemId = def.LegacyItemId.Value, WeaponSlot = -1 };

            return new QuickSlot { Type = QuickSlotType.None, WeaponSlot = -1 };
        }

        public bool CanUseItem(ItemId itemId, PlayerStats stats)
        {
            if (stats == null) return false;
            if (GetItemCount(itemId) <= 0) return false;

            var config = GameConfig.GetItemConfig(itemId);
            if (itemId == ItemId.AdrenalineShot) return true;
            if (itemId == ItemId.Bandage && stats.HasStatus(StatusEffectType.Bleeding)) return true;

            float cap = config.HealCap > 0f ? Mathf.Min(config.HealCap, stats.MaxHealth) : stats.MaxHealth;
            return config.HealAmount <= 0f || stats.CurrentHealth < cap;
        }

        public bool TryUseItem(ItemId itemId, PlayerStats stats)
        {
            if (!CanUseItem(itemId, stats)) return false;
            if (!ConsumeItem(itemId)) return false;

            var config = GameConfig.GetItemConfig(itemId);
            float cap = config.HealCap > 0f ? Mathf.Min(config.HealCap, stats.MaxHealth) : stats.MaxHealth;

            switch (itemId)
            {
                case ItemId.Bandage:
                    stats.ClearStatus(StatusEffectType.Bleeding);
                    stats.Heal(config.HealAmount, cap);
                    break;
                case ItemId.SmallMedkit:
                case ItemId.LargeMedkit:
                    stats.Heal(config.HealAmount, cap);
                    break;
                case ItemId.AdrenalineShot:
                    stats.Heal(config.HealAmount, cap);
                    stats.ApplyAdrenaline(config.SpeedBoost, config.Duration);
                    break;
                case ItemId.NanoInjector:
                    stats.FullHeal();
                    break;
            }
            return true;
        }

        public void ResetForStage()
        {
            for (int i = 0; i < QuickSlotCount; i++)
                if (hotbar[i].Weapon != null) hotbar[i].Weapon.ResetAmmo();
            for (int i = 0; i < BackpackSlotCount; i++)
                if (backpack[i].Weapon != null) backpack[i].Weapon.ResetAmmo();
        }

        // Equipment
        private EquipmentSlot[] equipmentSlots = new EquipmentSlot[3];
        public int EquipmentSlotCount => 3;
        public int WeaponSlotCount => QuickSlotCount;

        public EquipmentSlot GetEquipmentSlot(EquipmentSlotType type) => equipmentSlots[(int)type];
        public void SetEquipmentSlot(EquipmentSlotType type, EquipmentSlot slot) => equipmentSlots[(int)type] = slot;
        public void ClearEquipmentSlot(EquipmentSlotType type) => equipmentSlots[(int)type] = default;
        public bool IsEquipmentSlotEmpty(EquipmentSlotType type) => !equipmentSlots[(int)type].HasItem;

        public ArmorType GetEquippedArmorType()
        {
            for (int i = 0; i < equipmentSlots.Length; i++)
            {
                if (!equipmentSlots[i].HasItem) continue;
                switch (equipmentSlots[i].ItemId)
                {
                    case ItemId.HeavyArmor: return ArmorType.Heavy;
                    case ItemId.MediumArmor: return ArmorType.Medium;
                    case ItemId.LightArmor: return ArmorType.Light;
                }
            }
            return ArmorType.None;
        }

        public void ApplyEquippedArmor(PlayerStats stats)
        {
            if (stats == null) return;
            stats.ApplyArmor(GetEquippedArmorType());
        }

        public bool TryEquipArmorToSlot(ItemId itemId, EquipmentSlotType slotType, Sprite icon)
        {
            string stringId = ItemDatabase.GetIdFromLegacy(itemId);
            if (string.IsNullOrEmpty(stringId)) return false;

            for (int i = 0; i < BackpackSlotCount; i++)
            {
                if (backpack[i].ItemId == stringId)
                {
                    backpack[i].Count--;
                    if (backpack[i].Count <= 0) backpack[i].Clear();

                    equipmentSlots[(int)slotType] = new EquipmentSlot
                    {
                        ItemId = itemId,
                        Icon = icon,
                        HasItem = true
                    };

                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }
            return false;
        }

        public bool CanAddItem(ItemId itemId)
        {
            string stringId = ItemDatabase.GetIdFromLegacy(itemId);
            if (string.IsNullOrEmpty(stringId)) return false;

            if (ItemDatabase.IsStackable(stringId))
            {
                for (int i = 0; i < BackpackSlotCount; i++)
                {
                    if (backpack[i].ItemId == stringId)
                    {
                        int maxStack = ItemDatabase.GetMaxStack(stringId);
                        if (backpack[i].Count < maxStack) return true;
                    }
                }
            }

            for (int i = 0; i < BackpackSlotCount; i++)
                if (backpack[i].IsEmpty) return true;

            return false;
        }

        public int FindEmptyWeaponSlotIndex()
        {
            for (int i = 0; i < QuickSlotCount; i++)
                if (hotbar[i].IsEmpty) return i;
            return -1;
        }

        public int FindQuickSlotIndexForWeapon(int weaponSlotIndex)
        {
            if (weaponSlotIndex >= 0 && weaponSlotIndex < QuickSlotCount)
                if (hotbar[weaponSlotIndex].Weapon != null) return weaponSlotIndex;
            return -1;
        }

        public int FindQuickSlotIndexForGrenade()
        {
            for (int i = 0; i < QuickSlotCount; i++)
                if (hotbar[i].ItemId == "grenade") return i;
            return -1;
        }

        public int FindQuickSlotIndexForItem(ItemId itemId)
        {
            string stringId = ItemDatabase.GetIdFromLegacy(itemId);
            if (string.IsNullOrEmpty(stringId)) return -1;
            for (int i = 0; i < QuickSlotCount; i++)
                if (hotbar[i].ItemId == stringId) return i;
            return -1;
        }

        private static bool IsBackpackHotbarSlot(int index)
        {
            return index == BackpackHotbarIndex;
        }
    }
}
