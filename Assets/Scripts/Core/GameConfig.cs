using System.Collections.Generic;
using UnityEngine;

namespace TimeShooter
{
    public static class GameConfig
    {
        // Movement
        public const float WalkSpeed = 5.0f;
        public const float SprintSpeed = 8.5f;
        public const float SprintDuration = 3.2f;
        public const float SprintCooldown = 1.0f;
        public const float DashCooldown = 2.0f;
        public const float CrouchSpeed = 3.4f;
        public const float ProneSpeed = 2.3f;
        public const float CrouchTransitionTime = 0.25f;
        public const float ProneTransitionTime = 0.6f;
        public const float JumpHeight = 1.0f;
        public const float FallDamageThreshold = 4.5f;
        public const float FallGravityMultiplier = 2.2f;
        public const float LowJumpGravityMultiplier = 2.4f;

        public const float GrenadeRadius = 0.12f;
        public const float GrenadeBounceDamping = 0.55f;
        public const float GrenadeMinBounceSpeed = 0.6f;
        public const float GrenadeFuseSeconds = 2.2f;
        public const float GrenadeExplosionVfxDuration = 0.3f;
        public const float GrenadeSimulationStep = 1f / 120f;

        // Health
        public const float BaseMaxHealth = 100f;
        public const float CriticalHealthThreshold = 25f;
        public const float HealthRegenRate = 1f;
        public const float HealthRegenDelay = 2.5f;
        public const float HealthRegenMinThreshold = 70f;

        // Armor
        public struct ArmorConfig
        {
            public ArmorType Type;
            public float BonusHealth;
            public float SpeedPenalty;
        }

        public static readonly ArmorConfig NoArmor = new ArmorConfig
        {
            Type = ArmorType.None,
            BonusHealth = 0f,
            SpeedPenalty = 0f
        };

        public static readonly ArmorConfig LightArmor = new ArmorConfig
        {
            Type = ArmorType.Light,
            BonusHealth = 40f,
            SpeedPenalty = 0.5f
        };

        public static readonly ArmorConfig MediumArmor = new ArmorConfig
        {
            Type = ArmorType.Medium,
            BonusHealth = 90f,
            SpeedPenalty = 1.0f
        };

        public static readonly ArmorConfig HeavyArmor = new ArmorConfig
        {
            Type = ArmorType.Heavy,
            BonusHealth = 150f,
            SpeedPenalty = 1.5f
        };

        public const float EnergyShieldMax = 60f;
        public const float ShieldRegenDelay = 2.0f;
        public const float ShieldRegenRate = 8f;
        public const bool ShieldRegenEnabled = false;

        // Inventory limits
        public const int MaxMedkitCount = 3;
        public const int MaxGrenadeCount = 3;
        public const int MaxSpecialCharges = 2;
        public const int BackpackSlotCount = 12;

        public struct WeaponConfig
        {
            public WeaponId Id;
            public string Name;
            public float Damage;
            public float FireRate;
            public int MagSize;
            public float ReloadTime;
            public float Accuracy;
            public float Range;
            public float BulletSpeed;
            public bool SemiAuto;
            public float MovePenalty;
        }

        public static WeaponConfig GetWeaponConfig(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return new WeaponConfig
                    {
                        Id = WeaponId.Smg,
                        Name = "SMG",
                        Damage = 18f,
                        FireRate = 14f,
                        MagSize = 40,
                        ReloadTime = 2.3f,
                        Accuracy = 0.60f,
                        Range = 25f,
                        BulletSpeed = 45f,
                        SemiAuto = false,
                        MovePenalty = 0.02f
                    };
                case WeaponId.Shotgun:
                    return new WeaponConfig
                    {
                        Id = WeaponId.Shotgun,
                        Name = "Shotgun",
                        Damage = 8f,
                        FireRate = 1.1f,
                        MagSize = 6,
                        ReloadTime = 2.6f,
                        Accuracy = 0.45f,
                        Range = 12f,
                        BulletSpeed = 38f,
                        SemiAuto = true,
                        MovePenalty = 0f
                    };
                case WeaponId.PrecisionPistol:
                    return new WeaponConfig
                    {
                        Id = WeaponId.PrecisionPistol,
                        Name = "Precision Pistol",
                        Damage = 35f,
                        FireRate = 4f,
                        MagSize = 12,
                        ReloadTime = 1.5f,
                        Accuracy = 0.85f,
                        Range = 30f,
                        BulletSpeed = 55f,
                        SemiAuto = true,
                        MovePenalty = 0f
                    };
                case WeaponId.MarksmanRifle:
                    return new WeaponConfig
                    {
                        Id = WeaponId.MarksmanRifle,
                        Name = "Marksman Rifle",
                        Damage = 60f,
                        FireRate = 1.8f,
                        MagSize = 10,
                        ReloadTime = 2.8f,
                        Accuracy = 0.95f,
                        Range = 80f,
                        BulletSpeed = 70f,
                        SemiAuto = true,
                        MovePenalty = 0.08f
                    };
                case WeaponId.EmpLauncher:
                    return new WeaponConfig
                    {
                        Id = WeaponId.EmpLauncher,
                        Name = "EMP Launcher",
                        Damage = 5f,
                        FireRate = 0.8f,
                        MagSize = 5,
                        ReloadTime = 2.5f,
                        Accuracy = 0.8f,
                        Range = 35f,
                        BulletSpeed = 28f,
                        SemiAuto = true,
                        MovePenalty = 0f
                    };
                case WeaponId.Knife:
                    return new WeaponConfig
                    {
                        Id = WeaponId.Knife,
                        Name = "Knife",
                        Damage = 45f,
                        FireRate = 2.0f,
                        MagSize = 1,
                        ReloadTime = 0f,
                        Accuracy = 1.0f,
                        Range = 2f,
                        BulletSpeed = 0f,
                        SemiAuto = true,
                        MovePenalty = 0f
                    };
                default:
                    return new WeaponConfig
                    {
                        Id = WeaponId.BaseRifle,
                        Name = "Base Rifle",
                        Damage = 25f,
                        FireRate = 10f,
                        MagSize = 30,
                        ReloadTime = 2.0f,
                        Accuracy = 0.70f,
                        Range = 50f,
                        BulletSpeed = 55f,
                        SemiAuto = false,
                        MovePenalty = 0f
                    };
            }
        }

        public struct EnemyConfig
        {
            public EnemyType Type;
            public float MaxHealth;
            public float Speed;
            public float Damage;
            public float Range;
            public float FireRate;
            public float DetectionRange;
            public float ChargeTime;
            public float ControlRadius;
        }

        public static EnemyConfig GetEnemyConfig(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Melee:
                    return new EnemyConfig
                    {
                        Type = EnemyType.Melee,
                        MaxHealth = 160f,
                        Speed = 3.8f,
                        Damage = 12f,
                        Range = 1.2f,
                        FireRate = 1.2f,
                        DetectionRange = 28f,
                        ChargeTime = 0f,
                        ControlRadius = 0f
                    };
                case EnemyType.ShortRange:
                    return new EnemyConfig
                    {
                        Type = EnemyType.ShortRange,
                        MaxHealth = 110f,
                        Speed = 2.2f,
                        Damage = 25f,
                        Range = 8f,
                        FireRate = 2.5f,
                        DetectionRange = 18f,
                        ChargeTime = 0f,
                        ControlRadius = 0f
                    };
                case EnemyType.Sniper:
                    return new EnemyConfig
                    {
                        Type = EnemyType.Sniper,
                        MaxHealth = 45f,
                        Speed = 0f,
                        Damage = 65f,
                        Range = 70f,
                        FireRate = 0.8f,
                        DetectionRange = 40f,
                        ChargeTime = 0.7f,
                        ControlRadius = 0f
                    };
                case EnemyType.DroneOperator:
                    return new EnemyConfig
                    {
                        Type = EnemyType.DroneOperator,
                        MaxHealth = 70f,
                        Speed = 0f,
                        Damage = 0f,
                        Range = 0f,
                        FireRate = 0f,
                        DetectionRange = 30f,
                        ChargeTime = 0f,
                        ControlRadius = 40f
                    };
                case EnemyType.Drone:
                    return new EnemyConfig
                    {
                        Type = EnemyType.Drone,
                        MaxHealth = 30f,
                        Speed = 6.5f,
                        Damage = 8f,
                        Range = 1.8f,
                        FireRate = 1.5f,
                        DetectionRange = 26f,
                        ChargeTime = 0f,
                        ControlRadius = 0f
                    };
                case EnemyType.Turret:
                    return new EnemyConfig
                    {
                        Type = EnemyType.Turret,
                        MaxHealth = 180f,
                        Speed = 0f,
                        Damage = 35f,
                        Range = 25f,
                        FireRate = 3f,
                        DetectionRange = 24f,
                        ChargeTime = 0f,
                        ControlRadius = 0f
                    };
                case EnemyType.LandMine:
                    return new EnemyConfig
                    {
                        Type = EnemyType.LandMine,
                        MaxHealth = 10f,
                        Speed = 0f,
                        Damage = 999f,
                        Range = 1.2f,
                        FireRate = 0f,
                        DetectionRange = 0f,
                        ChargeTime = 0f,
                        ControlRadius = 0f
                    };
                default:
                    return new EnemyConfig
                    {
                        Type = EnemyType.MiniBoss,
                        MaxHealth = 600f,
                        Speed = 1.5f,
                        Damage = 50f,
                        Range = 2.2f,
                        FireRate = 1.0f,
                        DetectionRange = 35f,
                        ChargeTime = 0f,
                        ControlRadius = 0f
                    };
            }
        }

        public struct ItemConfig
        {
            public ItemId Id;
            public string Name;
            public float HealAmount;
            public float HealCap;
            public float SpeedBoost;
            public float Duration;
            public float UseDuration;
            public int MaxStack;
        }

        public static ItemConfig GetItemConfig(ItemId id)
        {
            switch (id)
            {
                case ItemId.Bandage:
                    return new ItemConfig
                    {
                        Id = ItemId.Bandage,
                        Name = "Bandage",
                        HealAmount = 15f,
                        HealCap = 0f,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 1.4f,
                        MaxStack = MaxMedkitCount
                    };
                case ItemId.SmallMedkit:
                    return new ItemConfig
                    {
                        Id = ItemId.SmallMedkit,
                        Name = "Small Medkit",
                        HealAmount = 35f,
                        HealCap = 0f,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 1.8f,
                        MaxStack = MaxMedkitCount
                    };
                case ItemId.LargeMedkit:
                    return new ItemConfig
                    {
                        Id = ItemId.LargeMedkit,
                        Name = "Large Medkit",
                        HealAmount = 75f,
                        HealCap = 90f,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 2.4f,
                        MaxStack = MaxMedkitCount
                    };
                case ItemId.AdrenalineShot:
                    return new ItemConfig
                    {
                        Id = ItemId.AdrenalineShot,
                        Name = "Adrenaline",
                        HealAmount = 25f,
                        HealCap = 0f,
                        SpeedBoost = 1.2f,
                        Duration = 4.0f,
                        UseDuration = 1.0f,
                        MaxStack = MaxMedkitCount
                    };
                case ItemId.NanoInjector:
                    return new ItemConfig
                    {
                        Id = ItemId.NanoInjector,
                        Name = "Nano Injector",
                        HealAmount = 999f,
                        HealCap = GameConfig.BaseMaxHealth,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 2.6f,
                        MaxStack = 1
                    };
                case ItemId.LightArmor:
                    return new ItemConfig
                    {
                        Id = ItemId.LightArmor,
                        Name = "Light Armor",
                        HealAmount = 0f,
                        HealCap = 0f,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 1.0f,
                        MaxStack = 1
                    };
                case ItemId.MediumArmor:
                    return new ItemConfig
                    {
                        Id = ItemId.MediumArmor,
                        Name = "Medium Armor",
                        HealAmount = 0f,
                        HealCap = 0f,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 1.2f,
                        MaxStack = 1
                    };
                case ItemId.HeavyArmor:
                    return new ItemConfig
                    {
                        Id = ItemId.HeavyArmor,
                        Name = "Heavy Armor",
                        HealAmount = 0f,
                        HealCap = 0f,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 1.4f,
                        MaxStack = 1
                    };
                case ItemId.Grenade:
                    return new ItemConfig
                    {
                        Id = ItemId.Grenade,
                        Name = "Grenade",
                        HealAmount = 0f,
                        HealCap = 0f,
                        SpeedBoost = 0f,
                        Duration = 0f,
                        UseDuration = 0f,
                        MaxStack = MaxGrenadeCount
                    };
                default:
                    return new ItemConfig
                    {
                        Id = ItemId.OverrideModule,
                        Name = "Override Module",
                        HealAmount = 0f,
                        HealCap = 0f,
                        SpeedBoost = 0f,
                        Duration = 3.0f,
                        UseDuration = 0f,
                        MaxStack = MaxSpecialCharges
                    };
            }
        }
    }
}
