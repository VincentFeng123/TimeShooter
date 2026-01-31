using UnityEngine;

namespace TimeShooter
{
    public class LandMine : MonoBehaviour, IDamageable
    {
        public bool IsAlive => currentHealth > 0f;
        public Transform Root => transform;

        private float currentHealth;
        private float maxHealth;
        private float triggerRadius;
        private float damage;
        private bool triggered;
        private float fuseRemaining = 0.3f;

        private Transform player;
        private PlayerStats playerStats;

        private const float HealthBarHeight = 0.06f;
        private const float HealthBarMinWidth = 0.35f;
        private const float HealthBarMaxWidth = 0.8f;
        private const float HealthBarVerticalPadding = 0.15f;
        private const float HealthBarFillScale = 0.8f;

        private static Material healthFillMaterial;
        private static Material healthBgMaterial;
        private Transform healthBarRoot;
        private Transform healthBarFill;
        private Renderer cachedRenderer;
        private float healthBarWidth;

        public void Initialize(Transform playerTransform)
        {
            var config = GameConfig.GetEnemyConfig(EnemyType.LandMine);
            maxHealth = config.MaxHealth;
            currentHealth = maxHealth;
            triggerRadius = config.Range;
            damage = config.Damage;
            player = playerTransform;
            playerStats = playerTransform.GetComponent<PlayerStats>();
            cachedRenderer = GetComponentInChildren<Renderer>();
            CreateHealthBar();
            UpdateHealthBarVisual();
        }

        private void Update()
        {
            UpdateHealthBarVisual();
            if (!IsAlive || player == null || SimulationClock.Instance == null)
            {
                return;
            }

            float dt = SimulationClock.Instance.GetDeltaTime(SimUpdateCategory.Hazard);
            if (dt <= 0f)
            {
                return;
            }

            if (!triggered)
            {
                float distance = Vector3.Distance(transform.position, player.position);
                if (distance <= triggerRadius)
                {
                    triggered = true;
                }
            }
            else
            {
                fuseRemaining -= dt;
                if (fuseRemaining <= 0f)
                {
                    Explode();
                }
            }
        }

        private void Explode()
        {
            if (playerStats != null)
            {
                playerStats.ApplyDamage(new DamageInfo(damage, Team.Enemy));
            }
            Destroy(gameObject);
        }

        public void ApplyDamage(DamageInfo info)
        {
            if (!IsAlive)
            {
                return;
            }

            currentHealth -= info.Amount;
            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                Destroy(gameObject);
            }
        }

        private void CreateHealthBar()
        {
            if (healthBarRoot != null)
            {
                return;
            }

            healthBarWidth = HealthBarMinWidth;
            if (cachedRenderer != null)
            {
                healthBarWidth = Mathf.Clamp(cachedRenderer.bounds.size.x, HealthBarMinWidth, HealthBarMaxWidth);
            }

            var root = new GameObject("HealthBar");
            root.transform.SetParent(transform, false);
            healthBarRoot = root.transform;

            var background = GameObject.CreatePrimitive(PrimitiveType.Quad);
            background.name = "HealthBarBG";
            background.transform.SetParent(healthBarRoot, false);
            background.transform.localScale = new Vector3(healthBarWidth, HealthBarHeight, 1f);
            background.transform.localPosition = Vector3.zero;
            Destroy(background.GetComponent<Collider>());

            var backgroundRenderer = background.GetComponent<Renderer>();
            if (backgroundRenderer != null)
            {
                backgroundRenderer.sharedMaterial = GetHealthBarMaterial(false);
            }

            var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fill.name = "HealthBarFill";
            fill.transform.SetParent(healthBarRoot, false);
            fill.transform.localScale = new Vector3(healthBarWidth, HealthBarHeight * HealthBarFillScale, 1f);
            fill.transform.localPosition = Vector3.zero;
            Destroy(fill.GetComponent<Collider>());

            var fillRenderer = fill.GetComponent<Renderer>();
            if (fillRenderer != null)
            {
                fillRenderer.sharedMaterial = GetHealthBarMaterial(true);
            }

            healthBarFill = fill.transform;
        }

        private void UpdateHealthBarVisual()
        {
            if (healthBarRoot == null)
            {
                return;
            }

            healthBarRoot.position = GetHealthBarWorldPosition();
            if (player != null)
            {
                Vector3 lookDir = healthBarRoot.position - player.position;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    healthBarRoot.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            float normalized = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

            float fillWidth = healthBarWidth * normalized;
            if (healthBarFill != null)
            {
                healthBarFill.localScale = new Vector3(fillWidth, HealthBarHeight * HealthBarFillScale, 1f);
                healthBarFill.localPosition = new Vector3(-(healthBarWidth - fillWidth) * 0.5f, 0f, -0.01f);
            }
        }

        private Vector3 GetHealthBarWorldPosition()
        {
            if (cachedRenderer != null)
            {
                var bounds = cachedRenderer.bounds;
                return new Vector3(bounds.center.x, bounds.max.y + HealthBarVerticalPadding, bounds.center.z);
            }

            return transform.position + Vector3.up * 0.5f;
        }

        private static Material GetHealthBarMaterial(bool fill)
        {
            if (fill)
            {
                if (healthFillMaterial == null)
                {
                    healthFillMaterial = CreateBarMaterial(new Color(0.2f, 0.95f, 0.35f, 0.95f));
                }
                return healthFillMaterial;
            }

            if (healthBgMaterial == null)
            {
                healthBgMaterial = CreateBarMaterial(new Color(0f, 0f, 0f, 0.6f));
            }
            return healthBgMaterial;
        }

        private static Material CreateBarMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader);
            material.color = color;
            return material;
        }
    }
}
