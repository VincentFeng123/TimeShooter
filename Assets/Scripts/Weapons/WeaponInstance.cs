using UnityEngine;

namespace TimeShooter
{
    public class WeaponInstance
    {
        public GameConfig.WeaponConfig Config { get; }
        public int CurrentAmmo { get; private set; }
        public int ReserveAmmo { get; private set; }
        public int MaxReserveAmmo { get; private set; }
        public bool IsReloading => reloadRemaining > 0f;
        public bool HasAmmo => CurrentAmmo > 0;
        public bool CanFire => fireCooldownRemaining <= 0f && !IsReloading;
        public int TotalAmmo => CurrentAmmo + ReserveAmmo;

        private float fireCooldownRemaining;
        private float reloadRemaining;

        public WeaponInstance(GameConfig.WeaponConfig config)
        {
            Config = config;
            MaxReserveAmmo = Mathf.Max(0, Config.MagSize * 3);
            if (Config.Id == WeaponId.Knife)
            {
                MaxReserveAmmo = 0;
            }
            ResetAmmo();
        }

        public void ResetAmmo()
        {
            CurrentAmmo = Config.MagSize;
            ReserveAmmo = MaxReserveAmmo;
            fireCooldownRemaining = 0f;
            reloadRemaining = 0f;
        }

        public void UpdateTimers(float dt)
        {
            if (fireCooldownRemaining > 0f)
            {
                fireCooldownRemaining -= dt;
            }

            if (reloadRemaining > 0f)
            {
                reloadRemaining -= dt;
                if (reloadRemaining <= 0f)
                {
                    CompleteReload();
                }
            }
        }

        public void TriggerShot(float rateMultiplier = 1f)
        {
            fireCooldownRemaining = 1f / Mathf.Max(0.1f, Config.FireRate * rateMultiplier);
        }

        public void ConsumeAmmo()
        {
            if (CurrentAmmo > 0)
            {
                CurrentAmmo--;
            }
        }

        public void StartReload()
        {
            if (IsReloading || CurrentAmmo >= Config.MagSize || Config.ReloadTime <= 0f || ReserveAmmo <= 0)
            {
                return;
            }

            reloadRemaining = Config.ReloadTime;
        }

        private void CompleteReload()
        {
            if (ReserveAmmo <= 0)
            {
                return;
            }

            int needed = Config.MagSize - CurrentAmmo;
            if (needed <= 0)
            {
                return;
            }

            int take = Mathf.Min(ReserveAmmo, needed);
            ReserveAmmo -= take;
            CurrentAmmo += take;
        }
    }
}
