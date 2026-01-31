using System.Collections.Generic;
using UnityEngine;

namespace TimeShooter
{
    public class ItemDefinition
    {
        public string Id;
        public string DisplayName;
        public Sprite Icon;
        public bool Stackable;
        public int MaxStack = 1;
        public bool IsWeapon;
        public WeaponId? WeaponType;
        public ItemId? LegacyItemId;
    }

    public static class ItemDatabase
    {
        private static Dictionary<string, ItemDefinition> items;
        private static bool initialized;

        public static void Initialize()
        {
            if (initialized)
            {
                return;
            }

            items = new Dictionary<string, ItemDefinition>
            {
                // Consumables
                ["bandage"] = new ItemDefinition
                {
                    Id = "bandage",
                    DisplayName = "Bandage",
                    Stackable = true,
                    MaxStack = GameConfig.MaxMedkitCount,
                    IsWeapon = false,
                    LegacyItemId = ItemId.Bandage
                },
                ["small_medkit"] = new ItemDefinition
                {
                    Id = "small_medkit",
                    DisplayName = "Small Medkit",
                    Stackable = true,
                    MaxStack = GameConfig.MaxMedkitCount,
                    IsWeapon = false,
                    LegacyItemId = ItemId.SmallMedkit
                },
                ["large_medkit"] = new ItemDefinition
                {
                    Id = "large_medkit",
                    DisplayName = "Large Medkit",
                    Stackable = true,
                    MaxStack = GameConfig.MaxMedkitCount,
                    IsWeapon = false,
                    LegacyItemId = ItemId.LargeMedkit
                },
                ["adrenaline"] = new ItemDefinition
                {
                    Id = "adrenaline",
                    DisplayName = "Adrenaline",
                    Stackable = true,
                    MaxStack = GameConfig.MaxMedkitCount,
                    IsWeapon = false,
                    LegacyItemId = ItemId.AdrenalineShot
                },
                ["nano_injector"] = new ItemDefinition
                {
                    Id = "nano_injector",
                    DisplayName = "Nano Injector",
                    Stackable = true,
                    MaxStack = 1,
                    IsWeapon = false,
                    LegacyItemId = ItemId.NanoInjector
                },

                // Armor
                ["light_armor"] = new ItemDefinition
                {
                    Id = "light_armor",
                    DisplayName = "Light Armor",
                    Stackable = true,
                    MaxStack = 1,
                    IsWeapon = false,
                    LegacyItemId = ItemId.LightArmor
                },
                ["medium_armor"] = new ItemDefinition
                {
                    Id = "medium_armor",
                    DisplayName = "Medium Armor",
                    Stackable = true,
                    MaxStack = 1,
                    IsWeapon = false,
                    LegacyItemId = ItemId.MediumArmor
                },
                ["heavy_armor"] = new ItemDefinition
                {
                    Id = "heavy_armor",
                    DisplayName = "Heavy Armor",
                    Stackable = true,
                    MaxStack = 1,
                    IsWeapon = false,
                    LegacyItemId = ItemId.HeavyArmor
                },

                // Throwables
                ["grenade"] = new ItemDefinition
                {
                    Id = "grenade",
                    DisplayName = "Grenade",
                    Stackable = true,
                    MaxStack = GameConfig.MaxGrenadeCount,
                    IsWeapon = false,
                    LegacyItemId = ItemId.Grenade
                },

                // Special
                ["override_module"] = new ItemDefinition
                {
                    Id = "override_module",
                    DisplayName = "Override Module",
                    Stackable = true,
                    MaxStack = GameConfig.MaxSpecialCharges,
                    IsWeapon = false,
                    LegacyItemId = ItemId.OverrideModule
                },

                // Weapons
                ["rifle"] = new ItemDefinition
                {
                    Id = "rifle",
                    DisplayName = "Base Rifle",
                    Stackable = false,
                    MaxStack = 1,
                    IsWeapon = true,
                    WeaponType = WeaponId.BaseRifle
                },
                ["smg"] = new ItemDefinition
                {
                    Id = "smg",
                    DisplayName = "SMG",
                    Stackable = false,
                    MaxStack = 1,
                    IsWeapon = true,
                    WeaponType = WeaponId.Smg
                },
                ["shotgun"] = new ItemDefinition
                {
                    Id = "shotgun",
                    DisplayName = "Shotgun",
                    Stackable = false,
                    MaxStack = 1,
                    IsWeapon = true,
                    WeaponType = WeaponId.Shotgun
                },
                ["pistol"] = new ItemDefinition
                {
                    Id = "pistol",
                    DisplayName = "Precision Pistol",
                    Stackable = false,
                    MaxStack = 1,
                    IsWeapon = true,
                    WeaponType = WeaponId.PrecisionPistol
                },
                ["marksman"] = new ItemDefinition
                {
                    Id = "marksman",
                    DisplayName = "Marksman Rifle",
                    Stackable = false,
                    MaxStack = 1,
                    IsWeapon = true,
                    WeaponType = WeaponId.MarksmanRifle
                },
                ["emp_launcher"] = new ItemDefinition
                {
                    Id = "emp_launcher",
                    DisplayName = "EMP Launcher",
                    Stackable = false,
                    MaxStack = 1,
                    IsWeapon = true,
                    WeaponType = WeaponId.EmpLauncher
                },
                ["knife"] = new ItemDefinition
                {
                    Id = "knife",
                    DisplayName = "Knife",
                    Stackable = false,
                    MaxStack = 1,
                    IsWeapon = true,
                    WeaponType = WeaponId.Knife
                }
            };

            initialized = true;
        }

        public static ItemDefinition Get(string id)
        {
            if (!initialized)
            {
                Initialize();
            }

            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            items.TryGetValue(id, out ItemDefinition def);
            return def;
        }

        public static bool Exists(string id)
        {
            if (!initialized)
            {
                Initialize();
            }

            return !string.IsNullOrEmpty(id) && items.ContainsKey(id);
        }

        public static bool IsStackable(string id)
        {
            var def = Get(id);
            return def != null && def.Stackable;
        }

        public static int GetMaxStack(string id)
        {
            var def = Get(id);
            return def?.MaxStack ?? 1;
        }

        public static bool IsWeapon(string id)
        {
            var def = Get(id);
            return def != null && def.IsWeapon;
        }

        public static string GetIdFromLegacy(ItemId legacyId)
        {
            if (!initialized)
            {
                Initialize();
            }

            foreach (var kvp in items)
            {
                if (kvp.Value.LegacyItemId == legacyId)
                {
                    return kvp.Key;
                }
            }
            return null;
        }

        public static ItemId? GetLegacyIdFromString(string stringId)
        {
            if (string.IsNullOrEmpty(stringId))
            {
                return null;
            }

            var def = Get(stringId);
            return def?.LegacyItemId;
        }

        public static string GetIdFromWeapon(WeaponId weaponId)
        {
            if (!initialized)
            {
                Initialize();
            }

            foreach (var kvp in items)
            {
                if (kvp.Value.WeaponType == weaponId)
                {
                    return kvp.Key;
                }
            }
            return null;
        }

        public static IEnumerable<ItemDefinition> GetAllItems()
        {
            if (!initialized)
            {
                Initialize();
            }

            return items.Values;
        }
    }
}
