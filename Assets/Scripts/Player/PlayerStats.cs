using System.Collections.Generic;
using UnityEngine;

namespace TimeShooter
{
    public class PlayerStats : MonoBehaviour, IDamageable
    {
        public bool IsAlive => CurrentHealth > 0f;
        public Transform Root => transform;

        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float ShieldMax { get; private set; }
        public float CurrentShield { get; private set; }
        public bool ShieldDisabled { get; private set; }

        public float ArmorSpeedPenalty { get; private set; }
        public float SpeedMultiplier { get; private set; } = 1f;
        public float AccuracyMultiplier { get; private set; } = 1f;

        public bool IsCritical => CurrentHealth <= GameConfig.CriticalHealthThreshold;

        private readonly List<StatusEffectInstance> activeEffects = new List<StatusEffectInstance>();
        private float lastDamageSimTime;
        private float adrenalineRemaining;
        private float adrenalineMultiplier = 1f;
        private float suppressionMultiplier = 1f;
        private float shockMultiplier = 1f;

        private ArmorType armorType = ArmorType.None;

        public System.Action<float> OnDamaged;

        private void Start()
        {
            ApplyArmor(armorType);
            CurrentHealth = MaxHealth;
            ShieldMax = GameConfig.EnergyShieldMax;
            CurrentShield = 0f;
        }

        private void Update()
        {
            float dt = SimulationClock.Instance != null ? SimulationClock.Instance.GetDeltaTime(SimUpdateCategory.Default) : Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            UpdateStatusEffects(dt);
            UpdateRegeneration(dt);
            UpdateAdrenaline(dt);

            SpeedMultiplier = suppressionMultiplier * adrenalineMultiplier;
            AccuracyMultiplier = shockMultiplier;
        }

        public void ApplyArmor(ArmorType type)
        {
            armorType = type;
            GameConfig.ArmorConfig config = GameConfig.NoArmor;
            if (type == ArmorType.Light)
            {
                config = GameConfig.LightArmor;
            }
            else if (type == ArmorType.Medium)
            {
                config = GameConfig.MediumArmor;
            }
            else if (type == ArmorType.Heavy)
            {
                config = GameConfig.HeavyArmor;
            }

            MaxHealth = GameConfig.BaseMaxHealth + config.BonusHealth;
            ArmorSpeedPenalty = config.SpeedPenalty;
            CurrentHealth = Mathf.Min(CurrentHealth, MaxHealth);
        }

        public void ApplyDamage(DamageInfo info)
        {
            if (!IsAlive)
            {
                return;
            }

            float remainingDamage = info.Amount;

            if (!ShieldDisabled && CurrentShield > 0f)
            {
                float absorbed = Mathf.Min(CurrentShield, remainingDamage);
                CurrentShield -= absorbed;
                remainingDamage -= absorbed;
            }

            if (remainingDamage > 0f)
            {
                CurrentHealth = Mathf.Max(0f, CurrentHealth - remainingDamage);
            }

            if (info.StatusEffect.HasValue)
            {
                ApplyStatus(info.StatusEffect.Value, info.StatusDuration, info.StatusMagnitude);
            }

            lastDamageSimTime = SimulationClock.Instance != null ? SimulationClock.Instance.SimTime : Time.time;
            OnDamaged?.Invoke(info.Amount);

            if (CurrentHealth <= 0f)
            {
                CurrentHealth = 0f;
            }
        }

        public void Heal(float amount, float cap)
        {
            float maxAllowed = Mathf.Min(cap, MaxHealth);
            if (CurrentHealth >= maxAllowed)
            {
                return;
            }

            CurrentHealth = Mathf.Min(CurrentHealth + amount, maxAllowed);
        }

        public void FullHeal()
        {
            CurrentHealth = MaxHealth;
            CurrentShield = ShieldMax;
        }

        public void RestoreHealth(bool restoreShield)
        {
            CurrentHealth = MaxHealth;
            CurrentShield = restoreShield ? ShieldMax : 0f;
            ShieldDisabled = false;
            lastDamageSimTime = SimulationClock.Instance != null ? SimulationClock.Instance.SimTime : Time.time;
        }

        public void ResetStatus()
        {
            activeEffects.Clear();
            ShieldDisabled = false;
            adrenalineRemaining = 0f;
            adrenalineMultiplier = 1f;
            suppressionMultiplier = 1f;
            shockMultiplier = 1f;
            SpeedMultiplier = 1f;
            AccuracyMultiplier = 1f;
        }

        public void ApplyStatus(StatusEffectType type, float duration, float magnitude)
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i].Type == type)
                {
                    activeEffects[i] = new StatusEffectInstance(type, duration, magnitude);
                    return;
                }
            }

            activeEffects.Add(new StatusEffectInstance(type, duration, magnitude));
        }

        public void ClearStatus(StatusEffectType type)
        {
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                if (activeEffects[i].Type == type)
                {
                    activeEffects.RemoveAt(i);
                }
            }
        }

        public bool HasStatus(StatusEffectType type)
        {
            foreach (var effect in activeEffects)
            {
                if (effect.Type == type)
                {
                    return true;
                }
            }
            return false;
        }

        public IReadOnlyList<StatusEffectInstance> GetStatusEffects()
        {
            return activeEffects;
        }

        public void ApplyAdrenaline(float speedMultiplier, float duration)
        {
            adrenalineMultiplier = speedMultiplier;
            adrenalineRemaining = duration;
        }

        private void UpdateStatusEffects(float dt)
        {
            float speedMultiplier = 1f;
            float accuracyMultiplier = 1f;
            bool empActive = false;

            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                var effect = activeEffects[i];
                effect.Remaining -= dt;

                switch (effect.Type)
                {
                    case StatusEffectType.Bleeding:
                        ApplyDamage(new DamageInfo(2f * dt, Team.Enemy));
                        break;
                    case StatusEffectType.Burn:
                        ApplyDamage(new DamageInfo(5f * dt, Team.Enemy));
                        break;
                    case StatusEffectType.Shock:
                        accuracyMultiplier *= Mathf.Clamp(1f - effect.Magnitude, 0.4f, 1f);
                        break;
                    case StatusEffectType.Emp:
                        empActive = true;
                        break;
                    case StatusEffectType.Suppression:
                        speedMultiplier *= Mathf.Clamp(1f - effect.Magnitude, 0.3f, 1f);
                        break;
                }

                if (effect.Remaining <= 0f)
                {
                    activeEffects.RemoveAt(i);
                }
                else
                {
                    activeEffects[i] = effect;
                }
            }

            shockMultiplier = accuracyMultiplier;
            suppressionMultiplier = speedMultiplier;
            ShieldDisabled = empActive;
            if (ShieldDisabled)
            {
                CurrentShield = 0f;
            }
        }

        private void UpdateRegeneration(float dt)
        {
            float simTime = SimulationClock.Instance != null ? SimulationClock.Instance.SimTime : Time.time;
            if (CurrentHealth > GameConfig.HealthRegenMinThreshold && CurrentHealth < MaxHealth)
            {
                if (simTime - lastDamageSimTime > GameConfig.HealthRegenDelay)
                {
                    CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + GameConfig.HealthRegenRate * dt);
                }
            }

            if (GameConfig.ShieldRegenEnabled && !ShieldDisabled && CurrentShield < ShieldMax)
            {
                if (simTime - lastDamageSimTime > GameConfig.ShieldRegenDelay)
                {
                    CurrentShield = Mathf.Min(ShieldMax, CurrentShield + GameConfig.ShieldRegenRate * dt);
                }
            }
        }

        private void UpdateAdrenaline(float dt)
        {
            if (adrenalineRemaining > 0f)
            {
                adrenalineRemaining -= dt;
                if (adrenalineRemaining <= 0f)
                {
                    adrenalineRemaining = 0f;
                    adrenalineMultiplier = 1f;
                }
            }
        }

        public struct StatusEffectInstance
        {
            public StatusEffectType Type;
            public float Remaining;
            public float Magnitude;

            public StatusEffectInstance(StatusEffectType type, float remaining, float magnitude)
            {
                Type = type;
                Remaining = remaining;
                Magnitude = magnitude;
            }
        }
    }
}
