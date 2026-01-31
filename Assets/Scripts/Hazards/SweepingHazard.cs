using UnityEngine;

namespace TimeShooter
{
    [RequireComponent(typeof(Collider))]
    public class SweepingHazard : MonoBehaviour
    {
        public float rotationSpeed = 40f;
        public StatusEffectType effectType = StatusEffectType.Burn;
        public float effectDuration = 5f;
        public float effectMagnitude = 0f;
        public float tickDamage = 5f;

        private void Update()
        {
            if (SimulationClock.Instance == null)
            {
                return;
            }

            float dt = SimulationClock.Instance.GetDeltaTime(SimUpdateCategory.Hazard);
            if (dt <= 0f)
            {
                return;
            }

            transform.Rotate(Vector3.up, rotationSpeed * dt, Space.World);
        }

        private void OnTriggerStay(Collider other)
        {
            if (SimulationClock.Instance == null)
            {
                return;
            }

            float dt = SimulationClock.Instance.GetDeltaTime(SimUpdateCategory.Hazard);
            if (dt <= 0f)
            {
                return;
            }

            var stats = other.GetComponentInParent<PlayerStats>();
            if (stats != null)
            {
                stats.ApplyDamage(new DamageInfo(tickDamage * dt, Team.Enemy, effectType, effectDuration, effectMagnitude));
            }
        }
    }
}
