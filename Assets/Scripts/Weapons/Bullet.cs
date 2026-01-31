using UnityEngine;

namespace TimeShooter
{
    public class Bullet : MonoBehaviour
    {
        private static Material playerMaterial;
        private static Material enemyMaterial;
        private static Material playerTrailMaterial;
        private static Material enemyTrailMaterial;

        private Vector3 direction;
        private float speed;
        private float remainingDistance;
        private float damage;
        private Team sourceTeam;
        private StatusEffectType? statusEffect;
        private float statusDuration;
        private float statusMagnitude;

        public void Initialize(Vector3 dir, float bulletSpeed, float range, float damageAmount, Team team)
        {
            direction = dir.normalized;
            speed = bulletSpeed;
            remainingDistance = range;
            damage = damageAmount;
            sourceTeam = team;

            ApplyVisuals(team);
        }

        public void SetStatusEffect(StatusEffectType type, float duration, float magnitude)
        {
            statusEffect = type;
            statusDuration = duration;
            statusMagnitude = magnitude;
        }

        private void Update()
        {
            if (SimulationClock.Instance == null)
            {
                return;
            }

            float dt = SimulationClock.Instance.GetDeltaTime(SimUpdateCategory.Projectile);
            if (dt <= 0f)
            {
                return;
            }

            float distance = speed * dt;
            Vector3 start = transform.position;
            Vector3 end = start + direction * distance;

            if (Physics.Raycast(start, direction, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                var damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    // Check for friendly fire - pass through friendly units
                    if ((damageable is PlayerStats && sourceTeam == Team.Player) ||
                        (damageable is EnemyController && sourceTeam == Team.Enemy))
                    {
                        // Don't destroy bullet, but still consume range for the travel this frame.
                        float passthrough = Mathf.Min(0.1f, Mathf.Max(0f, distance - hit.distance));
                        float travelled = hit.distance + passthrough;
                        remainingDistance -= travelled;
                        if (remainingDistance <= 0f)
                        {
                            Destroy(gameObject);
                            return;
                        }

                        transform.position = start + direction * travelled;
                        return;
                    }

                    DamageInfo info;
                    if (statusEffect.HasValue)
                    {
                        info = new DamageInfo(damage, sourceTeam, statusEffect.Value, statusDuration, statusMagnitude);
                    }
                    else
                    {
                        info = new DamageInfo(damage, sourceTeam);
                    }
                    damageable.ApplyDamage(info);
                }

                Destroy(gameObject);
                return;
            }

            transform.position = end;
            remainingDistance -= distance;
            if (remainingDistance <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyVisuals(Team team)
        {
            Color color = team == Team.Player ? new Color(0.25f, 0.95f, 1f, 1f) : new Color(1f, 0.45f, 0.15f, 1f);

            var renderer = GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.material = GetMaterialForTeam(team, color, false);
            }

            var trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.startWidth = 0.08f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.04f;
            trail.material = GetMaterialForTeam(team, color, true);
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
        }

        private static Material GetMaterialForTeam(Team team, Color color, bool trail)
        {
            if (team == Team.Player)
            {
                if (trail)
                {
                    if (playerTrailMaterial == null)
                    {
                        playerTrailMaterial = CreateMaterial(color);
                    }
                    return playerTrailMaterial;
                }

                if (playerMaterial == null)
                {
                    playerMaterial = CreateMaterial(color);
                }
                return playerMaterial;
            }

            if (trail)
            {
                if (enemyTrailMaterial == null)
                {
                    enemyTrailMaterial = CreateMaterial(color);
                }
                return enemyTrailMaterial;
            }

            if (enemyMaterial == null)
            {
                enemyMaterial = CreateMaterial(color);
            }
            return enemyMaterial;
        }

        private static Material CreateMaterial(Color color)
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
