using UnityEngine;

namespace TimeShooter
{
    public class PlayerStealth : MonoBehaviour
    {
        private const float BaseDetection = 12f;
        private const float CrouchDetection = 7f;
        private const float ProneDetection = 3f;

        public float NoiseMultiplier { get; private set; } = 1f;
        public float PostureMultiplier { get; private set; } = 1f;
        public float LightExposureMultiplier { get; private set; } = 1f;

        private PlayerController controller;
        private int lightZones;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (controller == null)
            {
                return;
            }

            if (controller.IsProne)
            {
                PostureMultiplier = ProneDetection / BaseDetection;
            }
            else if (controller.IsCrouching)
            {
                PostureMultiplier = CrouchDetection / BaseDetection;
            }
            else
            {
                PostureMultiplier = 1f;
            }

            float noise = Mathf.Clamp(controller.SpeedRatio, 0.1f, 2f);
            NoiseMultiplier = noise;
            LightExposureMultiplier = lightZones > 0 ? 1.5f : 1f;
        }

        public void EnterLightZone()
        {
            lightZones++;
        }

        public void ExitLightZone()
        {
            lightZones = Mathf.Max(0, lightZones - 1);
        }
    }
}
