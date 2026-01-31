using UnityEngine;

namespace TimeShooter
{
    public class PlayerController : MonoBehaviour
    {
        private const float Gravity = -9.81f;
        private const float StandHeight = 1.8f;
        private const float CrouchHeight = 1.2f;
        private const float ProneHeight = 0.8f;
        private const float DefaultDashDuration = 0.2f;
        private const float DefaultDashSpeed = 15f;

        public bool InputLocked { get; set; }
        public float LastMoveDistance { get; private set; }
        public float SpeedRatio { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsProne { get; private set; }
        public bool IsSprinting { get; private set; }
        public float SprintRemaining => sprintRemaining;
        public float SprintCooldown => sprintCooldown;
        public int DashCharges => dashCooldownRemaining <= 0f ? 1 : 0;

        private CharacterController controller;
        private PlayerStats stats;
        private Vector3 velocity;
        private Vector3 lastPosition;

        private float sprintRemaining = GameConfig.SprintDuration;
        private float sprintCooldown;

        private bool dashEnabled = true;
        private float dashRemaining;
        private float dashCooldownRemaining;
        private float dashDuration = DefaultDashDuration;
        private float dashSpeed = DefaultDashSpeed;
        private float dashCooldownMultiplier = 1f;

        private float fallStartHeight;
        private bool wasGrounded;

        private Transform cameraPivot;
        private Transform bodyRoot;

        private float currentHeight;
        private float targetHeight;
        private float heightStart;
        private float heightTransitionElapsed;
        private float heightTransitionDuration;

        public void Initialize(PlayerStats playerStats)
        {
            stats = playerStats;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            lastPosition = transform.position;
            currentHeight = controller != null ? controller.height : StandHeight;
            targetHeight = currentHeight;
        }

        private void Update()
        {
            if (InputLocked)
            {
                LastMoveDistance = 0f;
                SpeedRatio = 0f;
                return;
            }

            HandlePostureToggles();
            UpdatePostureHeight();
            HandleDash();
            HandleMovement();
            HandleFallDamage();
        }

        private void HandlePostureToggles()
        {
            if (InputBridge.GetKeyDown(KeyCode.C))
            {
                IsCrouching = !IsCrouching;
                if (IsCrouching)
                {
                    IsProne = false;
                }
                ApplyControllerHeight();
            }

            if (InputBridge.GetKeyDown(KeyCode.X))
            {
                IsProne = !IsProne;
                if (IsProne)
                {
                    IsCrouching = false;
                }
                ApplyControllerHeight();
            }
        }

        private void HandleDash()
        {
            if (!dashEnabled)
            {
                return;
            }

            if (dashCooldownRemaining > 0f)
            {
                dashCooldownRemaining -= Time.deltaTime;
            }

            if (IsCrouching || IsProne)
            {
                return;
            }

            if (dashRemaining <= 0f && InputBridge.GetKeyDown(KeyCode.Z) && dashCooldownRemaining <= 0f)
            {
                dashRemaining = dashDuration;
                dashCooldownRemaining = Mathf.Max(0.2f, GameConfig.DashCooldown * dashCooldownMultiplier);
            }
        }

        private void HandleMovement()
        {
            Vector2 moveInput = InputBridge.GetMoveAxis();
            var input = new Vector3(moveInput.x, 0f, moveInput.y);
            input = Vector3.ClampMagnitude(input, 1f);

            var baseSpeed = GameConfig.WalkSpeed - stats.ArmorSpeedPenalty;
            if (IsCrouching)
            {
                baseSpeed = GameConfig.CrouchSpeed - stats.ArmorSpeedPenalty;
            }
            else if (IsProne)
            {
                baseSpeed = GameConfig.ProneSpeed - stats.ArmorSpeedPenalty;
            }

            baseSpeed *= stats.SpeedMultiplier;
            baseSpeed *= 1f - GetWeaponMovePenalty();

            IsSprinting = false;
            if (!IsCrouching && !IsProne && InputBridge.GetKey(KeyCode.LeftShift) && input.sqrMagnitude > 0.01f)
            {
                if (sprintCooldown <= 0f && sprintRemaining > 0f)
                {
                    IsSprinting = true;
                }
            }

            if (IsSprinting)
            {
                baseSpeed = GameConfig.SprintSpeed - stats.ArmorSpeedPenalty;
                baseSpeed *= stats.SpeedMultiplier;
                sprintRemaining -= Time.deltaTime;
                if (sprintRemaining <= 0f)
                {
                    sprintRemaining = 0f;
                    sprintCooldown = GameConfig.SprintCooldown;
                    IsSprinting = false;
                }
            }
            else
            {
                if (sprintCooldown > 0f)
                {
                    sprintCooldown -= Time.deltaTime;
                }
                else if (sprintRemaining < GameConfig.SprintDuration)
                {
                    sprintRemaining = Mathf.Min(GameConfig.SprintDuration, sprintRemaining + Time.deltaTime);
                }
            }

            Vector3 moveDir = (transform.right * input.x + transform.forward * input.z).normalized;

            if (dashRemaining > 0f)
            {
                baseSpeed = dashSpeed;
                moveDir = transform.forward;
                dashRemaining -= Time.deltaTime;
            }

            if (controller.isGrounded)
            {
                if (InputBridge.GetKeyDown(KeyCode.Space) && !IsProne)
                {
                    velocity.y = Mathf.Sqrt(GameConfig.JumpHeight * -2f * Gravity);
                }
                else if (velocity.y < 0f)
                {
                    velocity.y = -2f;
                }
            }
            else
            {
                float gravity = Gravity;
                if (velocity.y < 0f)
                {
                    gravity *= GameConfig.FallGravityMultiplier;
                }
                else if (!InputBridge.GetKey(KeyCode.Space))
                {
                    gravity *= GameConfig.LowJumpGravityMultiplier;
                }

                velocity.y += gravity * Time.deltaTime;
            }

            Vector3 movement = moveDir * baseSpeed;
            movement.y = velocity.y;

            controller.Move(movement * Time.deltaTime);

            var currentPosition = transform.position;
            LastMoveDistance = Vector3.Distance(currentPosition, lastPosition);
            lastPosition = currentPosition;

            IsMoving = LastMoveDistance > 0.0001f;
            float actualSpeed = Time.deltaTime > 0f ? LastMoveDistance / Time.deltaTime : 0f;
            SpeedRatio = Mathf.Clamp(actualSpeed / GameConfig.WalkSpeed, 0f, 2f);
        }

        private void HandleFallDamage()
        {
            bool grounded = controller.isGrounded;
            if (!wasGrounded && grounded)
            {
                float fallDistance = fallStartHeight - transform.position.y;
                if (fallDistance > GameConfig.FallDamageThreshold)
                {
                    float damage = 5f * (fallDistance - GameConfig.FallDamageThreshold);
                    stats.ApplyDamage(new DamageInfo(damage, Team.Enemy));
                }
            }

            if (wasGrounded && !grounded)
            {
                fallStartHeight = transform.position.y;
            }

            wasGrounded = grounded;
        }

        private float GetWeaponMovePenalty()
        {
            if (GameManager.Instance == null || GameManager.Instance.Inventory == null || GameManager.Instance.Combat == null)
            {
                return 0f;
            }

            var weapon = GameManager.Instance.Inventory.GetWeaponSlot(GameManager.Instance.Combat.ActiveWeaponSlot);
            return weapon != null ? Mathf.Clamp01(weapon.Config.MovePenalty) : 0f;
        }

        private void ApplyControllerHeight()
        {
            float height = StandHeight;
            if (IsCrouching)
            {
                height = CrouchHeight;
            }
            else if (IsProne)
            {
                height = ProneHeight;
            }

            bool involvesProne = Mathf.Abs(height - ProneHeight) < 0.01f || Mathf.Abs(currentHeight - ProneHeight) < 0.01f;
            float duration = involvesProne ? GameConfig.ProneTransitionTime : GameConfig.CrouchTransitionTime;
            BeginHeightTransition(height, duration);
        }

        private void BeginHeightTransition(float height, float duration)
        {
            targetHeight = height;
            heightStart = currentHeight;
            heightTransitionElapsed = 0f;
            heightTransitionDuration = Mathf.Max(0.01f, duration);
        }

        private void UpdatePostureHeight()
        {
            if (Mathf.Abs(currentHeight - targetHeight) < 0.001f && heightTransitionDuration <= 0f)
            {
                return;
            }

            if (heightTransitionDuration <= 0f)
            {
                currentHeight = targetHeight;
            }
            else
            {
                heightTransitionElapsed = Mathf.Min(heightTransitionElapsed + Time.deltaTime, heightTransitionDuration);
                float t = Mathf.Clamp01(heightTransitionElapsed / heightTransitionDuration);
                t = t * t * (3f - 2f * t);
                currentHeight = Mathf.Lerp(heightStart, targetHeight, t);
                if (heightTransitionElapsed >= heightTransitionDuration)
                {
                    heightTransitionDuration = 0f;
                    currentHeight = targetHeight;
                }
            }

            if (controller != null)
            {
                controller.height = currentHeight;
                controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);
            }
            UpdateViewHeights();
        }

        private void UpdateViewHeights()
        {
            if (cameraPivot != null)
            {
                float cameraHeight = controller != null ? Mathf.Max(0.4f, controller.height - 0.2f) : 1.6f;
                var pivotPos = cameraPivot.localPosition;
                pivotPos.y = cameraHeight;
                cameraPivot.localPosition = pivotPos;
            }

            if (bodyRoot != null)
            {
                float bodyHeight = controller != null ? controller.height * 0.5f : 0.9f;
                var bodyPos = bodyRoot.localPosition;
                bodyPos.y = bodyHeight;
                bodyRoot.localPosition = bodyPos;
            }
        }

        public void EnableDash(bool enabled, int charges)
        {
            dashEnabled = enabled;
            if (enabled)
            {
                dashCooldownRemaining = 0f;
            }
        }

        public void SetDashCooldownMultiplier(float multiplier)
        {
            dashCooldownMultiplier = Mathf.Clamp(multiplier, 0.35f, 2f);
        }

        public void ResetDashCharges(int charges)
        {
            dashCooldownRemaining = 0f;
            dashRemaining = 0f;
        }

        public void SetViewTargets(Transform pivot, Transform body)
        {
            cameraPivot = pivot;
            bodyRoot = body;
            UpdateViewHeights();
        }

        public Transform BodyRoot => bodyRoot;
    }
}
