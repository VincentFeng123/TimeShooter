using UnityEngine;

namespace TimeShooter
{
    [RequireComponent(typeof(Collider))]
    public class LightExposureVolume : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            var stealth = other.GetComponentInParent<PlayerStealth>();
            if (stealth != null)
            {
                stealth.EnterLightZone();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var stealth = other.GetComponentInParent<PlayerStealth>();
            if (stealth != null)
            {
                stealth.ExitLightZone();
            }
        }
    }
}
