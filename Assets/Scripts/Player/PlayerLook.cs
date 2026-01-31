using UnityEngine;

namespace TimeShooter
{
    public class PlayerLook : MonoBehaviour
    {
        private const float MinPitch = -70f;
        private const float MaxPitch = 80f;
        private const float MaxRecoilPitch = 45f;

        private PlayerController playerController;
        private float pitch;
        [SerializeField, Range(1f, 12f)]
        private float sensitivity = 6.5f;
        [SerializeField, Range(0f, 25f)]
        private float leanAngle = 12f;
        [SerializeField, Range(0f, 0.35f)]
        private float leanOffset = 0.15f;
        [SerializeField, Range(0f, 0.6f)]
        private float cameraLeanOffset = 0.4f;
        [SerializeField, Range(1f, 20f)]
        private float leanSpeed = 8f;
        private float recoilRecoverRemaining;
        private float recoilRecoverSpeed = 18f;
        private float recoilRecoverRatio = 0.15f;

        private float leanCurrent;
        private float leanTarget;
        private Quaternion basePivotLocalRot = Quaternion.identity;
        private Transform cameraTransform;
        private Vector3 baseCameraLocalPos;
        private Quaternion baseCameraLocalRot = Quaternion.identity;
        private bool cameraBaseCached;
        private Transform bodyTransform;
        private Vector3 baseBodyLocalPos;
        private Quaternion baseBodyLocalRot = Quaternion.identity;
        private bool bodyBaseCached;

        public void Initialize(PlayerController controller)
        {
            playerController = controller;
        }

        public void SetCamera(Transform camTransform)
        {
            if (camTransform == null)
            {
                return;
            }

            cameraTransform = camTransform;
            baseCameraLocalPos = cameraTransform.localPosition;
            baseCameraLocalRot = cameraTransform.localRotation;
            cameraBaseCached = true;
        }

        private void Awake()
        {
            basePivotLocalRot = transform.localRotation;
            CacheCameraTransform();
        }

        public void AddRecoil(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            pitch = Mathf.Clamp(pitch - amount, MinPitch, MaxPitch);

            float recoverKick = amount * recoilRecoverRatio;
            if (recoverKick > recoilRecoverRemaining)
            {
                recoilRecoverRemaining = Mathf.Min(recoverKick, MaxRecoilPitch);
            }
        }

        private void Update()
        {
            if (playerController != null && playerController.InputLocked)
            {
                return;
            }

            Vector2 mouseDelta = InputBridge.GetLookDelta();
            float mouseX = mouseDelta.x * sensitivity;
            float mouseY = mouseDelta.y * sensitivity;

            pitch -= mouseY;
            pitch = Mathf.Clamp(pitch, MinPitch, MaxPitch);

            if (recoilRecoverRemaining > 0f)
            {
                float recover = recoilRecoverSpeed * Time.deltaTime;
                float amount = Mathf.Min(recover, recoilRecoverRemaining);
                recoilRecoverRemaining -= amount;
                pitch = Mathf.Clamp(pitch + amount, MinPitch, MaxPitch);
            }

            UpdateLean(Time.deltaTime);

            // Pitch stays on the pivot, lean adds roll.
            var pitchRotation = Quaternion.Euler(pitch, 0f, 0f);
            var leanRotation = Quaternion.Euler(0f, 0f, leanCurrent);
            transform.localRotation = basePivotLocalRot * pitchRotation * leanRotation;
            if (transform.parent != null)
            {
                transform.parent.Rotate(Vector3.up * mouseX);
            }
        }

        private void CacheCameraTransform()
        {
            if (cameraTransform != null)
            {
                return;
            }

            var cam = GetComponentInChildren<Camera>(true);
            if (cam == null)
            {
                return;
            }

            cameraTransform = cam.transform;
            baseCameraLocalPos = cameraTransform.localPosition;
            baseCameraLocalRot = cameraTransform.localRotation;
            cameraBaseCached = true;
        }

        private void UpdateLean(float dt)
        {
            if (playerController != null && playerController.InputLocked)
            {
                leanTarget = 0f;
            }
            else if (InputBridge.GetKey(KeyCode.Q))
            {
                // Q = lean left
                leanTarget = leanAngle;
            }
            else if (InputBridge.GetKey(KeyCode.E))
            {
                // E = lean right
                leanTarget = -leanAngle;
            }
            else
            {
                leanTarget = 0f;
            }

            float speed = Mathf.Max(0.01f, leanSpeed);
            leanCurrent = Mathf.MoveTowards(leanCurrent, leanTarget, speed * dt * leanAngle);

            float leanRatio = leanCurrent / Mathf.Max(1f, leanAngle);
            if (!cameraBaseCached)
            {
                CacheCameraTransform();
            }

            if (cameraTransform != null)
            {
                var camPos = baseCameraLocalPos;
                camPos.x = baseCameraLocalPos.x + leanRatio * cameraLeanOffset;
                cameraTransform.localPosition = camPos;
            }
            if (bodyTransform == null && playerController != null)
            {
                bodyTransform = playerController.BodyRoot;
            }

            if (bodyTransform == null)
            {
                return;
            }

            if (!bodyBaseCached)
            {
                baseBodyLocalPos = bodyTransform.localPosition;
                baseBodyLocalRot = bodyTransform.localRotation;
                bodyBaseCached = true;
            }

            bodyTransform.localRotation = baseBodyLocalRot * Quaternion.Euler(0f, 0f, leanCurrent);
            var bodyPos = bodyTransform.localPosition;
            bodyPos.x = baseBodyLocalPos.x + leanRatio * leanOffset;
            bodyTransform.localPosition = bodyPos;
        }
    }
}
