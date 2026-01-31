using UnityEngine;

namespace TimeShooter
{
    public class EnemyController : MonoBehaviour, IDamageable
    {
        public bool IsAlive => currentHealth > 0f;
        public Transform Root => transform;
        public EnemyType Type => config.Type;
        public bool IsDisabled => disabled;

        // --- 核心引用 ---
        private GameConfig.EnemyConfig config;
        private float currentHealth;
        private Transform player;
        private PlayerStats playerStats;
        private PlayerStealth playerStealth;
        private StageManager stageManager;

        // --- 动画核心 (简单 int 逻辑) ---
        private Animator animator;
        // 使用 Hash 提高性能
        private static readonly int StateHash = Animator.StringToHash("AnimState"); 
        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");

        private enum AnimState { Idle = 0, Move = 1 }

        // --- 战斗状态变量 ---
        private float attackCooldown;
        private float sniperCharge;
        private float droneRetreatTime;
        private bool alerted;
        private bool disabled;
        private EnemyController operatorOwner;
        private bool hasOperatorAssignment;
        private float empDisableRemaining;
        private float bossChargeRemaining;

        // --- UI 常量 ---
        private const float HealthBarHeight = 0.08f;
        private const float HealthBarMinWidth = 0.5f;
        private const float HealthBarMaxWidth = 1.6f;
        private const float HealthBarVerticalPadding = 0.25f;
        private const float HealthBarFillScale = 0.8f;
        private static Material healthFillMaterial;
        private static Material healthBgMaterial;
        private Transform healthBarRoot;
        private Transform healthBarFill;
        private Renderer cachedRenderer;
        private float healthBarWidth;

        public void Initialize(EnemyType type, Transform playerTransform, StageManager manager)
        {
            config = GameConfig.GetEnemyConfig(type);
            currentHealth = config.MaxHealth;
            player = playerTransform;
            playerStats = playerTransform.GetComponent<PlayerStats>();
            playerStealth = playerTransform.GetComponent<PlayerStealth>();
            stageManager = manager;
            
            cachedRenderer = GetComponentInChildren<Renderer>();
            animator = GetComponentInChildren<Animator>(); // 获取子物体上的 Animator

            CreateHealthBar();
            UpdateHealthBarVisual();
        }

        public void AssignOperator(EnemyController operatorController)
        {
            operatorOwner = operatorController;
            hasOperatorAssignment = operatorOwner != null;
        }

        private void Update()
        {
            RefreshPlayerReference();
            UpdateHealthBarVisual();

            if (!IsAlive || player == null || SimulationClock.Instance == null) return;

            // 玩家死亡处理
            if (playerStats != null && !playerStats.IsAlive)
            {
                alerted = false;
                SetAnimState(AnimState.Idle);
                return;
            }

            float dt = SimulationClock.Instance.GetDeltaTime(SimUpdateCategory.Enemy);
            if (dt <= 0f) return;

            // EMP 禁用处理
            if (empDisableRemaining > 0f)
            {
                empDisableRemaining -= dt;
                SetAnimState(AnimState.Idle);
                return;
            }

            // 无人机操作员逻辑
            if (Type == EnemyType.Drone && hasOperatorAssignment)
            {
                if (operatorOwner == null || !operatorOwner.IsAlive) disabled = true;
            }

            if (disabled)
            {
                SetAnimState(AnimState.Idle);
                return;
            }

            // 警戒逻辑
            if (!alerted)
            {
                alerted = DetectPlayer();
                if (!alerted) { SetAnimState(AnimState.Idle); return; }
            }

            attackCooldown -= dt;

            // 敌人行为分支
            switch (Type)
            {
                case EnemyType.Melee: UpdateMelee(dt); break;
                case EnemyType.ShortRange: UpdateRanged(dt, StatusEffectType.Suppression, 2f, 0.3f); break;
                case EnemyType.Sniper: UpdateSniper(dt); break;
                case EnemyType.Drone: UpdateDrone(dt); break;
                case EnemyType.Turret: UpdateTurret(dt); break;
                case EnemyType.MiniBoss: UpdateMiniBoss(dt); break;
            }
        }

        // --- 动画辅助方法 ---
        private void SetAnimState(AnimState state)
        {
            if (animator != null) animator.SetInteger(StateHash, (int)state);
        }

        private void PlayAttackAnimation()
        {
            if (animator != null) animator.SetTrigger(AttackTriggerHash);
        }

        private void MoveTowardsPlayer(float dt)
        {
            Vector3 dir = (player.position - transform.position).normalized;
            Vector3 moveVec = new Vector3(dir.x, 0f, dir.z);
            transform.position += moveVec * config.Speed * dt;
            
            if (moveVec.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveVec), dt * 10f);
            }
            SetAnimState(AnimState.Move);
        }

        // --- 行为逻辑集成 ---

        private void UpdateMelee(float dt)
        {
            float distance = Vector3.Distance(transform.position, player.position);
            if (distance > config.Range)
            {
                MoveTowardsPlayer(dt);
            }
            else
            {
                SetAnimState(AnimState.Idle);
                if (attackCooldown <= 0f)
                {
                    attackCooldown = 1f / Mathf.Max(0.1f, config.FireRate);
                    PlayAttackAnimation();
                    playerStats.ApplyDamage(new DamageInfo(config.Damage, Team.Enemy, StatusEffectType.Bleeding, 10f, 0f));
                }
            }
        }

        private void UpdateRanged(float dt, StatusEffectType status, float statusDuration, float statusMagnitude)
        {
            float distance = Vector3.Distance(transform.position, player.position);
            if (distance > config.Range * 0.85f)
            {
                MoveTowardsPlayer(dt);
            }
            else
            {
                SetAnimState(AnimState.Idle);
                if (attackCooldown <= 0f)
                {
                    attackCooldown = 1f / Mathf.Max(0.1f, config.FireRate);
                    PlayAttackAnimation();
                    FireEnemyBullet(config.Damage, status, statusDuration, statusMagnitude);
                }
            }
        }

        private void UpdateSniper(float dt)
        {
            float distance = Vector3.Distance(transform.position, player.position);
            if (distance > config.Range)
            {
                SetAnimState(AnimState.Idle);
                return;
            }

            if (sniperCharge <= 0f && attackCooldown <= 0f)
            {
                sniperCharge = config.ChargeTime;
                return;
            }

            if (sniperCharge > 0f)
            {
                sniperCharge -= dt;
                if (sniperCharge <= 0f)
                {
                    attackCooldown = 1f / Mathf.Max(0.1f, config.FireRate);
                    PlayAttackAnimation();
                    FireEnemyBullet(config.Damage, StatusEffectType.Shock, 1.5f, 0.2f);
                }
            }
        }

        private void UpdateDrone(float dt)
        {
            float distance = Vector3.Distance(transform.position, player.position);
            if (droneRetreatTime > 0f)
            {
                droneRetreatTime -= dt;
                Vector3 retreat = (transform.position - player.position).normalized;
                transform.position += retreat * config.Speed * dt;
                SetAnimState(AnimState.Move);
                return;
            }

            if (distance > config.Range)
            {
                MoveTowardsPlayer(dt);
            }
            else
            {
                SetAnimState(AnimState.Idle);
                if (attackCooldown <= 0f)
                {
                    attackCooldown = 1f / Mathf.Max(0.1f, config.FireRate);
                    PlayAttackAnimation();
                    playerStats.ApplyDamage(new DamageInfo(config.Damage, Team.Enemy));
                    droneRetreatTime = 0.5f;
                }
            }
        }

        private void UpdateTurret(float dt)
        {
            float distance = Vector3.Distance(transform.position, player.position);
            if (distance > config.Range)
            {
                SetAnimState(AnimState.Idle);
                return;
            }

            Vector3 targetDir = (player.position - transform.position).normalized;
            Quaternion targetRot = Quaternion.LookRotation(new Vector3(targetDir.x, 0f, targetDir.z));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 60f * dt);

            if (attackCooldown <= 0f)
            {
                attackCooldown = 1f / Mathf.Max(0.1f, config.FireRate);
                PlayAttackAnimation();
                FireEnemyBullet(config.Damage, StatusEffectType.Suppression, 2f, 0.4f);
            }
        }

        private void UpdateMiniBoss(float dt)
        {
            float distance = Vector3.Distance(transform.position, player.position);
            if (bossChargeRemaining > 0f)
            {
                bossChargeRemaining -= dt;
                MoveTowardsPlayer(dt * 2f); // 冲锋时播放 Move 动画
                if (distance <= config.Range)
                {
                    PlayAttackAnimation();
                    playerStats.ApplyDamage(new DamageInfo(config.Damage, Team.Enemy, StatusEffectType.Suppression, 2f, 0.4f));
                    bossChargeRemaining = 0f;
                }
                return;
            }

            if (distance > config.Range * 1.5f)
            {
                MoveTowardsPlayer(dt);
            }
            else
            {
                SetAnimState(AnimState.Idle);
                if (attackCooldown <= 0f)
                {
                    attackCooldown = 1f / Mathf.Max(0.1f, config.FireRate);
                    if (Random.value < 0.35f)
                    {
                        bossChargeRemaining = 0.6f;
                    }
                    else
                    {
                        PlayAttackAnimation();
                        FireEnemyBullet(config.Damage, StatusEffectType.Burn, 5f, 0f);
                    }
                }
            }
        }

        // --- 核心工具方法 ---

        private void RefreshPlayerReference()
        {
            var controller = GameManager.Instance != null ? GameManager.Instance.PlayerController : null;
            if (controller == null) return;

            if (player != controller.transform)
            {
                player = controller.transform;
                playerStats = controller.GetComponent<PlayerStats>();
                playerStealth = controller.GetComponent<PlayerStealth>();
                alerted = false;
            }
        }

        private bool DetectPlayer()
        {
            float baseDetection = config.DetectionRange > 0f ? config.DetectionRange : 12f;
            float multiplier = 1f;
            if (playerStealth != null)
            {
                multiplier = playerStealth.NoiseMultiplier * playerStealth.PostureMultiplier * playerStealth.LightExposureMultiplier;
            }

            float detectionRange = baseDetection * multiplier;
            float distance = Vector3.Distance(transform.position, player.position);
            if (distance > detectionRange) return false;

            Vector3 origin = transform.position + Vector3.up * 0.7f;
            Vector3 target = player.position + Vector3.up * 1.0f;
            Vector3 direction = (target - origin).normalized;
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, detectionRange, ~0, QueryTriggerInteraction.Ignore);
            
            if (hits.Length == 0) return false;

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)) continue;
                return hit.collider.GetComponentInParent<PlayerStats>() != null;
            }
            return false;
        }

        private void FireEnemyBullet(float damageAmount, StatusEffectType status, float statusDuration, float statusMagnitude)
        {
            var bulletGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulletGo.name = "EnemyBullet";
            bulletGo.transform.position = transform.position + Vector3.up * 0.8f;
            bulletGo.transform.localScale = Vector3.one * 0.1f;
            Object.Destroy(bulletGo.GetComponent<SphereCollider>());

            var collider = bulletGo.AddComponent<SphereCollider>();
            collider.isTrigger = true;

            var bullet = bulletGo.AddComponent<Bullet>();
            Vector3 direction = (player.position - transform.position).normalized;
            bullet.Initialize(direction, 40f, config.Range + 5f, damageAmount, Team.Enemy);
            bullet.SetStatusEffect(status, statusDuration, statusMagnitude);
        }

        public void ApplyDamage(DamageInfo info)
        {
            if (!IsAlive) return;

            currentHealth -= info.Amount;
            if (info.StatusEffect.HasValue && info.StatusEffect.Value == StatusEffectType.Emp)
            {
                empDisableRemaining = Mathf.Max(empDisableRemaining, info.StatusDuration);
            }
            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                stageManager?.NotifyEnemyKilled(this);
                Destroy(gameObject);
            }
        }

        // --- 简化的血条逻辑 ---

        private void CreateHealthBar()
        {
            if (healthBarRoot != null) return;
            healthBarWidth = cachedRenderer != null ? Mathf.Clamp(cachedRenderer.bounds.size.x, HealthBarMinWidth, HealthBarMaxWidth) : HealthBarMinWidth;

            var root = new GameObject("HealthBar");
            root.transform.SetParent(transform, false);
            healthBarRoot = root.transform;

            var background = CreateBarQuad("HealthBarBG", GetHealthBarMaterial(false), new Vector3(healthBarWidth, HealthBarHeight, 1f));
            var fill = CreateBarQuad("HealthBarFill", GetHealthBarMaterial(true), new Vector3(healthBarWidth, HealthBarHeight * HealthBarFillScale, 1f));
            healthBarFill = fill.transform;
        }

        private GameObject CreateBarQuad(string n, Material m, Vector3 s)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = n;
            go.transform.SetParent(healthBarRoot, false);
            go.transform.localScale = s;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        private void UpdateHealthBarVisual()
        {
            if (healthBarRoot == null) return;

            healthBarRoot.position = GetHealthBarWorldPosition();
            if (player != null)
            {
                Vector3 lookDir = healthBarRoot.position - player.position;
                if (lookDir.sqrMagnitude > 0.001f) healthBarRoot.rotation = Quaternion.LookRotation(lookDir);
            }

            float normalized = config.MaxHealth > 0f ? Mathf.Clamp01(currentHealth / config.MaxHealth) : 0f;
            float fillWidth = healthBarWidth * normalized;
            healthBarFill.localScale = new Vector3(fillWidth, HealthBarHeight * HealthBarFillScale, 1f);
            healthBarFill.localPosition = new Vector3(-(healthBarWidth - fillWidth) * 0.5f, 0f, -0.01f);
        }

        private Vector3 GetHealthBarWorldPosition() => cachedRenderer != null ? 
            new Vector3(cachedRenderer.bounds.center.x, cachedRenderer.bounds.max.y + HealthBarVerticalPadding, cachedRenderer.bounds.center.z) : 
            transform.position + Vector3.up * 1.4f;

        private static Material GetHealthBarMaterial(bool fill)
        {
            if (fill) return healthFillMaterial ??= CreateBarMaterial(new Color(0.2f, 0.95f, 0.35f, 0.95f));
            return healthBgMaterial ??= CreateBarMaterial(new Color(0f, 0f, 0f, 0.6f));
        }

        private static Material CreateBarMaterial(Color color)
        {
            var material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color"));
            material.color = color;
            return material;
        }
    }
}