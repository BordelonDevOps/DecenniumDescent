using System.Collections.Generic;
using UnityEngine;

namespace Decennium.Placeholders
{
    /// <summary>Cosmetic pose snapshot for an already-authorized illusion. No actor clone,
    /// combat identity, components, visibility decision or targeting behavior is copied.</summary>
    public sealed class PlaceholderGhost : MonoBehaviour
    {
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();

        public static GameObject Create(Transform visualSource, Vector3 offset, Material ghostMaterial, float seconds = 1f)
        {
            if (visualSource == null || ghostMaterial == null) return null;
            var root = new GameObject("PresentationGhost");
            root.transform.SetPositionAndRotation(visualSource.position + offset, visualSource.rotation);
            var owner = root.AddComponent<PlaceholderGhost>();
            foreach (var source in visualSource.GetComponentsInChildren<Renderer>())
            {
                if (!source.enabled || !source.gameObject.activeInHierarchy) continue;
                Mesh mesh = null;
                var skinned = source as SkinnedMeshRenderer;
                if (skinned != null)
                {
                    mesh = new Mesh { name = "TemporaryGhostPose" };
                    skinned.BakeMesh(mesh);
                    owner.ownedMeshes.Add(mesh);
                }
                else
                {
                    var filter = source.GetComponent<MeshFilter>();
                    if (filter != null) mesh = filter.sharedMesh;
                }
                if (mesh == null) continue;
                var part = new GameObject(source.name + "_ghost");
                part.transform.SetParent(root.transform, false);
                part.transform.SetPositionAndRotation(source.transform.position + offset, source.transform.rotation);
                part.transform.localScale = source.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                var materials = new Material[mesh.subMeshCount];
                for (int i = 0; i < materials.Length; i++) materials[i] = ghostMaterial;
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            var effect = root.AddComponent<PlaceholderEffect>();
            effect.Duration = Mathf.Max(0.05f, seconds);
            effect.AnimateScale = false;
            return root;
        }
        private void OnDestroy()
        {
            foreach (var mesh in ownedMeshes) if (mesh != null) Destroy(mesh);
        }
    }
}
