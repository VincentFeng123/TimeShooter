using UnityEngine;

namespace TimeShooter
{
    public class WeaponRecoil : MonoBehaviour
    {
        [Header("Position Kick")]
        public Vector3 positionKick = new Vector3(0f, 0.01f, -0.06f);
        public Vector3 positionRandom = new Vector3(0.002f, 0.002f, 0.003f);

        [Header("Rotation Kick (degrees)")]
        public Vector3 rotationKick = new Vector3(-2.5f, 0.6f, 0.3f);
        public Vector3 rotationRandom = new Vector3(0.4f, 0.4f, 0.4f);

        [Header("Timing")]
        public float kickSmoothTime = 0.05f;
        public float returnSmoothTime = 0.12f;
        public float rotationKickSpeed = 24f;
        public float rotationReturnSpeed = 18f;

        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private Vector3 positionVelocity;
        private Vector3 targetPosition;
        private Quaternion targetRotation;
        private bool returning;
        private bool initialized;

        private void Awake()
        {
            CacheOriginal();
            ResetImmediate();
        }

        private void OnEnable()
        {
            CacheOriginal();
            ResetImmediate();
        }

        private void OnDisable()
        {
            ResetImmediate();
        }

        private void LateUpdate()
        {
            if (!initialized)
            {
                return;
            }

            float smoothTime = returning ? returnSmoothTime : kickSmoothTime;
            transform.localPosition = Vector3.SmoothDamp(transform.localPosition, targetPosition, ref positionVelocity, smoothTime);

            float rotationSpeed = (returning ? rotationReturnSpeed : rotationKickSpeed) * Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, rotationSpeed);

            if (!returning && IsCloseToTarget())
            {
                returning = true;
                targetPosition = originalPosition;
                targetRotation = originalRotation;
            }
        }

        public void FireRecoil()
        {
            EnsureInitialized();

            Vector3 positionOffset = positionKick + new Vector3(
                Random.Range(-positionRandom.x, positionRandom.x),
                Random.Range(-positionRandom.y, positionRandom.y),
                Random.Range(-positionRandom.z, positionRandom.z)
            );

            Vector3 rotationOffset = rotationKick + new Vector3(
                Random.Range(-rotationRandom.x, rotationRandom.x),
                Random.Range(-rotationRandom.y, rotationRandom.y),
                Random.Range(-rotationRandom.z, rotationRandom.z)
            );

            targetPosition = originalPosition + positionOffset;
            targetRotation = originalRotation * Quaternion.Euler(rotationOffset);
            returning = false;
        }

        private void CacheOriginal()
        {
            originalPosition = transform.localPosition;
            originalRotation = transform.localRotation;
            initialized = true;
        }

        private void ResetImmediate()
        {
            if (!initialized)
            {
                return;
            }

            positionVelocity = Vector3.zero;
            targetPosition = originalPosition;
            targetRotation = originalRotation;
            transform.localPosition = originalPosition;
            transform.localRotation = originalRotation;
            returning = false;
        }

        private void EnsureInitialized()
        {
            if (!initialized)
            {
                CacheOriginal();
                ResetImmediate();
            }
        }

        private bool IsCloseToTarget()
        {
            if ((transform.localPosition - targetPosition).sqrMagnitude > 0.0001f)
            {
                return false;
            }

            return Quaternion.Angle(transform.localRotation, targetRotation) <= 0.5f;
        }
    }
}
