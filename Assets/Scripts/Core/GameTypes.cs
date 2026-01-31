using UnityEngine;

namespace TimeShooter
{
    public enum WeaponId
    {
        BaseRifle,
        Smg,
        Shotgun,
        PrecisionPistol,
        MarksmanRifle,
        EmpLauncher,
        Knife
    }

    public enum EnemyType
    {
        Melee,
        ShortRange,
        Sniper,
        DroneOperator,
        Drone,
        Turret,
        LandMine,
        MiniBoss
    }

    public enum ItemId
    {
        Bandage,
        SmallMedkit,
        LargeMedkit,
        AdrenalineShot,
        NanoInjector,
        LightArmor,
        MediumArmor,
        HeavyArmor,
        Grenade,
        OverrideModule,
        WeaponPickup
    }

    public enum QuickSlotType
    {
        None,
        Weapon,
        Grenade,
        Item
    }

    public struct QuickSlot
    {
        public QuickSlotType Type;
        public int WeaponSlot;
        public ItemId ItemId;
    }

    public enum BackpackItemType
    {
        None,
        Weapon,
        Item
    }

    public struct BackpackItem
    {
        public BackpackItemType Type;
        public WeaponInstance Weapon;
        public ItemId ItemId;
        public int Count;
        public Sprite Icon;

        public bool IsEmpty => Type == BackpackItemType.None;
    }

    public enum EquipmentSlotType
    {
        Helmet,
        Armor,
        Leggings
    }

    public struct EquipmentSlot
    {
        public bool HasItem;
        public ItemId ItemId;
        public Sprite Icon;
    }

    public enum ArmorType
    {
        None,
        Light,
        Medium,
        Heavy
    }

    public enum StatusEffectType
    {
        Bleeding,
        Burn,
        Shock,
        Emp,
        Suppression
    }

    public enum Team
    {
        Player,
        Enemy
    }

    public enum SimUpdateCategory
    {
        Default,
        Enemy,
        Hazard,
        Projectile
    }

    public enum AdjustmentId
    {
        None,
        ReducedGlobalSpeed,
        FasterWeaponCooldown,
        EmergencyDash,
        OverrideFreezeEnemies,
        OverrideFreezeHazards,
        ExtraOverrideCharges
    }

    public struct DamageInfo
    {
        public float Amount;
        public Team SourceTeam;
        public StatusEffectType? StatusEffect;
        public float StatusDuration;
        public float StatusMagnitude;

        public DamageInfo(float amount, Team sourceTeam)
        {
            Amount = amount;
            SourceTeam = sourceTeam;
            StatusEffect = null;
            StatusDuration = 0f;
            StatusMagnitude = 0f;
        }

        public DamageInfo(float amount, Team sourceTeam, StatusEffectType statusEffect, float statusDuration, float statusMagnitude)
        {
            Amount = amount;
            SourceTeam = sourceTeam;
            StatusEffect = statusEffect;
            StatusDuration = statusDuration;
            StatusMagnitude = statusMagnitude;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform Root { get; }
        void ApplyDamage(DamageInfo info);
    }
}
