using UnityEngine;

namespace TimeShooter
{
    public class SimulationClock : MonoBehaviour
    {
        public static SimulationClock Instance { get; private set; }

        public float SimTime { get; private set; }
        public float SimDeltaTime { get; private set; }
        public float SimTimeScale { get; private set; }

        public float GlobalSpeedMultiplier { get; private set; } = 1f;
        public bool ForceFreezeAll { get; private set; }

        private float enemyFreezeRemaining;
        private float hazardFreezeRemaining;

        private float lastSimDelta;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void SetGlobalSpeedMultiplier(float multiplier)
        {
            GlobalSpeedMultiplier = Mathf.Clamp(multiplier, 0.2f, 2.0f);
        }

        public void FreezeAll(bool freeze)
        {
            ForceFreezeAll = freeze;
        }

        public void TriggerEnemyFreeze(float duration)
        {
            enemyFreezeRemaining = Mathf.Max(enemyFreezeRemaining, duration);
        }

        public void TriggerHazardFreeze(float duration)
        {
            hazardFreezeRemaining = Mathf.Max(hazardFreezeRemaining, duration);
        }

        public float GetDeltaTime(SimUpdateCategory category)
        {
            if (ForceFreezeAll)
            {
                return 0f;
            }

            switch (category)
            {
                case SimUpdateCategory.Enemy:
                    return enemyFreezeRemaining > 0f ? 0f : lastSimDelta;
                case SimUpdateCategory.Hazard:
                    return hazardFreezeRemaining > 0f ? 0f : lastSimDelta;
                default:
                    return lastSimDelta;
            }
        }

        public void UpdateClock(float playerMoveDistance, float speedRatio)
        {
            if (ForceFreezeAll || playerMoveDistance <= 0.0001f)
            {
                SimDeltaTime = 0f;
                SimTimeScale = 0f;
            }
            else
            {
                SimTimeScale = Mathf.Clamp(speedRatio, 0.2f, 2.0f) * GlobalSpeedMultiplier;
                SimDeltaTime = Time.deltaTime * SimTimeScale;
            }

            SimTime += SimDeltaTime;
            lastSimDelta = SimDeltaTime;

            if (enemyFreezeRemaining > 0f)
            {
                enemyFreezeRemaining = Mathf.Max(0f, enemyFreezeRemaining - SimDeltaTime);
            }

            if (hazardFreezeRemaining > 0f)
            {
                hazardFreezeRemaining = Mathf.Max(0f, hazardFreezeRemaining - SimDeltaTime);
            }
        }
    }
}
