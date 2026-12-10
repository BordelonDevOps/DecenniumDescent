using UnityEngine;

namespace Decennium.Placeholders
{
    /// <summary>Simple cosmetic pulse. It never queries targets or changes gameplay.</summary>
    [DisallowMultipleComponent]
    public sealed class PlaceholderEffect : MonoBehaviour
    {
        [Min(0.05f)] public float Duration = 0.8f;
        public bool Loop;
        public bool DestroyWhenFinished = true;
        public bool AnimateScale = true;
        public float StartScale = 0.5f;
        public float EndScale = 1.2f;
        private float elapsed;
        private Vector3 authoredScale;
        private Renderer[] renderers;
        private Color[] colors;
        private float[] authoredAlphas;
        private int[] colorProperties;
        private MaterialPropertyBlock properties;

        private void Awake() => EnsurePresentation();

        private void EnsurePresentation()
        {
            if (renderers != null) return;
            authoredScale = transform.localScale;
            renderers = GetComponentsInChildren<Renderer>(true);
            colors = new Color[renderers.Length];
            authoredAlphas = new float[renderers.Length];
            colorProperties = new int[renderers.Length];
            properties = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                var material = renderers[i].sharedMaterial;
                string property = material != null && material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                colorProperties[i] = Shader.PropertyToID(property);
                colors[i] = material != null && material.HasProperty(property) ? material.GetColor(property) : Color.white;
                authoredAlphas[i] = colors[i].a;
            }
        }
        /// <summary>Instance-only cosmetic tint; retains authored fade opacity and shared materials.</summary>
        public void SetTint(Color tint)
        {
            EnsurePresentation();
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color(tint.r, tint.g, tint.b, authoredAlphas[i] * tint.a);
        }
        /// <summary>Sets the authored display scale after instantiation. The host supplies this
        /// from an already-authorized visual extent; this component calculates no rule radius.</summary>
        public void SetVisualScale(Vector3 scale)
        {
            authoredScale = scale;
            transform.localScale = scale;
        }

        private void OnEnable() { elapsed = 0f; }
        private void Update()
        {
            elapsed += Time.deltaTime;
            float duration = Mathf.Max(0.05f, Duration);
            float fraction = Mathf.Clamp01(elapsed / duration);
            if (AnimateScale) transform.localScale = authoredScale * Mathf.Lerp(StartScale, EndScale, fraction);
            for (int i = 0; i < renderers.Length; i++)
            {
                Color color = colors[i];
                color.a *= 1f - fraction;
                renderers[i].GetPropertyBlock(properties);
                properties.SetColor(colorProperties[i], color);
                renderers[i].SetPropertyBlock(properties);
            }
            if (elapsed < duration) return;
            if (Loop) elapsed %= duration;
            else if (DestroyWhenFinished) Destroy(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
