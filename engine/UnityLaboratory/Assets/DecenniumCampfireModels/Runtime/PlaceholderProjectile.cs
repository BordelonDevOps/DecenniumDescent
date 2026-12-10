using UnityEngine;

namespace Decennium.Placeholders
{
    /// <summary>Interpolates a displayed projectile between host-supplied endpoints.
    /// No raycast, collision, target acquisition, hit callback, damage or ammo consumption.</summary>
    public sealed class PlaceholderProjectile : MonoBehaviour
    {
        private Vector3 start;
        private Vector3 end;
        private float duration;
        private float arcHeight;
        private float elapsed;
        private bool launched;

        public void Launch(Vector3 source, Vector3 destination, float visualSeconds = 0.2f, float visualArc = 0f)
        {
            start = source;
            end = destination;
            duration = Mathf.Max(0.01f, visualSeconds);
            arcHeight = visualArc;
            elapsed = 0f;
            launched = true;
            transform.position = start;
        }

        private void Update()
        {
            if (!launched) return;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(start, end, t) + Vector3.up * (4f * arcHeight * t * (1f - t));
            Vector3 direction = position - transform.position;
            if (direction.sqrMagnitude > 0.000001f) transform.rotation = Quaternion.LookRotation(direction);
            transform.position = position;
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
