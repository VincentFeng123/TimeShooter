using UnityEngine;

namespace TimeShooter
{
    public class ExplosionVisual : MonoBehaviour
    {
        private float duration = 0.3f;
        private float maxScale = 1f;
        private float elapsed;
        private Material material;
        private Color startColor = Color.white;

        public void Initialize(float scale, float lifetime)
        {
            maxScale = Mathf.Max(0.1f, scale);
            duration = Mathf.Max(0.05f, lifetime);

            var renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                material = renderer.material;
                startColor = material.color;
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - (1f - t) * (1f - t);

            float scale = Mathf.Lerp(0.1f, maxScale, eased);
            transform.localScale = Vector3.one * scale;

            if (material != null)
            {
                Color color = startColor;
                color.a = Mathf.Lerp(startColor.a, 0f, t);
                material.color = color;
            }

            if (elapsed >= duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
