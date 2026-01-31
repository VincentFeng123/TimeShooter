using UnityEngine;

namespace TimeShooter
{
    public class Grenade : MonoBehaviour
    {
        private const float TrailTimeNormal = 0.35f;
        private const float TrailTimeTimespot = 1.2f;
        private static readonly Color TrailColor = new Color(1f, 0.75f, 0.3f, 0.9f);
        private static Material trailMaterial;

        private Vector3 velocity;
        private float fuseRemaining;
        private float explosionRadius;
        private float damage;
        private float blastForce;
        private bool exploded;
        private TrailRenderer trail;

        public void Initialize(Vector3 initialVelocity, float fuseSeconds, float radius, float damageAmount, float force)
        {
            velocity = initialVelocity;
            fuseRemaining = fuseSeconds;
            explosionRadius = radius;
            damage = damageAmount;
            blastForce = force;
            EnsureTrail();
            UpdateTrailState();
        }

        private void Update()
        {
            if (SimulationClock.Instance == null)
            {
                return;
            }

            UpdateTrailState();

            float dt = SimulationClock.Instance.GetDeltaTime(SimUpdateCategory.Projectile);
            if (dt <= 0f)
            {
                return;
            }

            float remaining = dt;
            float step = Mathf.Min(GameConfig.GrenadeSimulationStep, dt);
            while (remaining > 0f && !exploded)
            {
                float subStep = Mathf.Min(step, remaining);
                SimulateStep(subStep);
                fuseRemaining -= subStep;
                if (fuseRemaining <= 0f)
                {
                    Explode();
                    break;
                }

                remaining -= subStep;
            }
        }

        private void EnsureTrail()
        {
            if (trail == null)
            {
                trail = GetComponent<TrailRenderer>();
            }

            if (trail == null)
            {
                trail = gameObject.AddComponent<TrailRenderer>();
            }

            trail.time = TrailTimeNormal;
            trail.startWidth = 0.12f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.04f;
            trail.material = GetTrailMaterial();
            trail.startColor = TrailColor;
            trail.endColor = new Color(TrailColor.r, TrailColor.g, TrailColor.b, 0f);
        }

        private void UpdateTrailState()
        {
            if (trail == null)
            {
                return;
            }

            bool timeStopped = SimulationClock.Instance != null && SimulationClock.Instance.SimDeltaTime <= 0f;
            trail.time = timeStopped ? TrailTimeTimespot : TrailTimeNormal;
        }

        private static Material GetTrailMaterial()
        {
            if (trailMaterial != null)
            {
                return trailMaterial;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            trailMaterial = new Material(shader);
            trailMaterial.color = TrailColor;
            return trailMaterial;
        }

        private void SimulateStep(float dt)
        {
            velocity += Physics.gravity * dt;
            Vector3 movement = velocity * dt;
            if (movement.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            if (Physics.SphereCast(transform.position, GameConfig.GrenadeRadius, movement.normalized,
                out RaycastHit hit, movement.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.point + hit.normal * GameConfig.GrenadeRadius;
                velocity = Vector3.Reflect(velocity, hit.normal) * GameConfig.GrenadeBounceDamping;
                if (velocity.magnitude < GameConfig.GrenadeMinBounceSpeed)
                {
                    velocity = Vector3.zero;
                }
            }
            else
            {
                transform.position += movement;
            }
        }

        private void Explode()
        {
            exploded = true;
            SpawnExplosionFx();
            var hits = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (var hit in hits)
            {
                var damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.ApplyDamage(new DamageInfo(damage, Team.Player));
                }

                var rb = hit.attachedRigidbody;
                if (rb != null)
                {
                    rb.AddExplosionForce(blastForce, transform.position, explosionRadius);
                }
            }

            Destroy(gameObject);
        }

        private void SpawnExplosionFx()
        {
            var prefab = Resources.Load<GameObject>("VFX/GrenadeExplosion");
            if (prefab != null)
            {
                Instantiate(prefab, transform.position, Quaternion.identity);
                return;
            }

            var fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fx.name = "GrenadeExplosionFx";
            fx.transform.position = transform.position;
            fx.transform.localScale = Vector3.one * 0.1f;

            var collider = fx.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            var renderer = fx.GetComponent<Renderer>();
            if (renderer != null)
            {
                var mat = new Material(Shader.Find("Standard"));
                mat.color = new Color(1f, 0.55f, 0.2f, 0.85f);
                renderer.material = mat;
            }

            var visual = fx.AddComponent<ExplosionVisual>();
            visual.Initialize(explosionRadius * 2.2f, GameConfig.GrenadeExplosionVfxDuration);
        }
    }
}
