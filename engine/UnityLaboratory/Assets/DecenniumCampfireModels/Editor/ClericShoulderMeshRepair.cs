#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace Decennium.Placeholders.Editor
{
    /// <summary>Removes the two cloth end caps hidden by the supplied Cleric's coplanar steel sleeve caps.</summary>
    public static class ClericShoulderMeshRepair
    {
        private const string Root = "Assets/DecenniumCampfireModels";
        private const string ModelPath = Root + "/Models/Cleric.fbx";
        private const string PrefabPath = Root + "/Generated/Prefabs/Cleric.prefab";
        private const string MeshPath = Root + "/Generated/Meshes/ClericBody.asset";
        private const string ControllerPath = Root + "/Generated/Controllers/Cleric.controller";

        [Serializable] private sealed class RepairReport
        {
            public string status, sourceFbxSHA256, controllerSHA256, meshAssetSHA256, prefabSHA256;
            public string sourceGeometrySHA256, repairedGeometrySHA256;
            public int verticesBefore, verticesAfter, trianglesBefore, trianglesAfter;
            public int removedLeft, removedRight;
            public int[] removedClothTriangles;
            public bool vertexAttributesUnchanged, retainedIndicesUnchanged, otherSubmeshesUnchanged;
            public bool sourceFbxUnchanged, controllerUnchanged;
        }

        [MenuItem("Decennium/Placeholders/Repair Cleric Shoulder Caps")]
        public static void RepairFromMenu() => Debug.Log(Run());

        public static string Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before repairing this asset.");
            string sourceHash = FileHash(ModelPath), controllerHash = FileHash(ControllerPath);
            var instance = PrefabUtility.LoadPrefabContents(PrefabPath);
            RepairReport report;
            try
            {
                report = ApplyRepair(instance);
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(instance); }
            AssetDatabase.SaveAssets();
            report.sourceFbxSHA256 = FileHash(ModelPath);
            report.controllerSHA256 = FileHash(ControllerPath);
            report.sourceFbxUnchanged = sourceHash == report.sourceFbxSHA256;
            report.controllerUnchanged = controllerHash == report.controllerSHA256;
            report.meshAssetSHA256 = FileHash(MeshPath);
            report.prefabSHA256 = FileHash(PrefabPath);
            report.status = report.sourceFbxUnchanged && report.controllerUnchanged ? "PASS" : "FAIL";
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../artifacts/campfire-close-camera/shoulder-repair-"
                + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "report.json"), JsonUtility.ToJson(report, true));
            if (report.status != "PASS") throw new InvalidOperationException("Unexpected source/controller change: " + output);
            return output;
        }

        // Called only by the explicit placeholder builder; never a global import callback.
        public static void Apply(GameObject instance) => ApplyRepair(instance);

        private static RepairReport ApplyRepair(GameObject instance)
        {
            var sourceActor = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var sourceSkin = sourceActor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Cleric_Body");
            var destination = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Cleric_Body");
            Mesh source = sourceSkin.sharedMesh;
            int cloth = Array.FindIndex(sourceSkin.sharedMaterials, m => m.name.EndsWith("_cloth", StringComparison.Ordinal));
            int steel = Array.FindIndex(sourceSkin.sharedMaterials, m => m.name.EndsWith("_steel", StringComparison.Ordinal));
            if (cloth < 0 || steel < 0 || source.blendShapeCount != 0)
                throw new InvalidOperationException("Unexpected Cleric mesh/material layout; no asset changed.");
            var vertices = source.vertices;
            var weights = source.boneWeights;
            var clothIndices = source.GetTriangles(cloth);
            var steelIndices = source.GetTriangles(steel);
            var remove = new HashSet<int>();
            var perSide = new List<int>();
            float tolerance = Mathf.Max(source.bounds.size.x, source.bounds.size.y, source.bounds.size.z) * 0.00001f;
            foreach (string name in new[] { "UpperArm.L", "UpperArm.R" })
            {
                int bone = Array.FindIndex(sourceSkin.bones, b => b.name == name);
                if (bone < 0) throw new InvalidOperationException("Missing " + name);
                int countBefore = remove.Count;
                for (int i = 0; i < clothIndices.Length; i += 3)
                {
                    if (!RigidTriangle(clothIndices, i, weights, bone)) continue;
                    Vector3 a = vertices[clothIndices[i]], b = vertices[clothIndices[i + 1]], c = vertices[clothIndices[i + 2]];
                    Vector3 normal = TriangleNormal(a, b, c);
                    var cover = new List<Vector3>();
                    int capTriangles = 0;
                    for (int j = 0; j < steelIndices.Length; j += 3)
                    {
                        if (!RigidTriangle(steelIndices, j, weights, bone)) continue;
                        Vector3 x = vertices[steelIndices[j]], y = vertices[steelIndices[j + 1]], z = vertices[steelIndices[j + 2]];
                        if (Vector3.Dot(normal, TriangleNormal(x, y, z)) < 0.99999f
                            || Mathf.Abs(Vector3.Dot(normal, x - a)) > tolerance
                            || Mathf.Abs(Vector3.Dot(normal, y - a)) > tolerance
                            || Mathf.Abs(Vector3.Dot(normal, z - a)) > tolerance) continue;
                        cover.Add(x); cover.Add(y); cover.Add(z); capTriangles++;
                    }
                    // The authored ten-sided, convex cap has exactly eight triangles.
                    if (capTriangles != 8) continue;
                    int axis = Mathf.Abs(normal.x) > Mathf.Abs(normal.y)
                        ? (Mathf.Abs(normal.x) > Mathf.Abs(normal.z) ? 0 : 2)
                        : (Mathf.Abs(normal.y) > Mathf.Abs(normal.z) ? 1 : 2);
                    var hull = ConvexHull(cover.Select(v => Project(v, axis)).ToArray());
                    if (hull.Count == 10 && Inside(hull, Project(a, axis), tolerance * tolerance)
                        && Inside(hull, Project(b, axis), tolerance * tolerance)
                        && Inside(hull, Project(c, axis), tolerance * tolerance)) remove.Add(i / 3);
                }
                perSide.Add(remove.Count - countBefore);
            }
            if (perSide[0] != 8 || perSide[1] != 8 || remove.Count != 16)
                throw new InvalidOperationException("Expected exactly eight covered cloth cap triangles per shoulder; found "
                    + string.Join(", ", perSide) + ". No asset changed.");
            int[] retained = Enumerable.Range(0, clothIndices.Length / 3).Where(i => !remove.Contains(i))
                .SelectMany(i => new[] { clothIndices[i * 3], clothIndices[i * 3 + 1], clothIndices[i * 3 + 2] }).ToArray();
            Mesh repaired = UnityEngine.Object.Instantiate(source);
            repaired.name = "Cleric_Body_NoOverlappingSleeveCaps";
            repaired.SetTriangles(retained, cloth, false);
            var report = new RepairReport
            {
                verticesBefore = source.vertexCount, verticesAfter = repaired.vertexCount,
                trianglesBefore = source.triangles.Length / 3, trianglesAfter = repaired.triangles.Length / 3,
                removedLeft = perSide[0], removedRight = perSide[1], removedClothTriangles = remove.OrderBy(i => i).ToArray(),
                vertexAttributesUnchanged = AttributesEqual(source, repaired),
                retainedIndicesUnchanged = repaired.GetTriangles(cloth).SequenceEqual(retained),
                otherSubmeshesUnchanged = Enumerable.Range(0, source.subMeshCount).Where(i => i != cloth)
                    .All(i => source.GetTriangles(i).SequenceEqual(repaired.GetTriangles(i))),
                sourceGeometrySHA256 = GeometryHash(source), repairedGeometrySHA256 = GeometryHash(repaired)
            };
            if (!report.vertexAttributesUnchanged || !report.retainedIndicesUnchanged || !report.otherSubmeshesUnchanged)
            {
                UnityEngine.Object.DestroyImmediate(repaired);
                throw new InvalidOperationException("Repair changed data outside the covered cap indices; no asset changed.");
            }
            if (!AssetDatabase.IsValidFolder(Root + "/Generated/Meshes")) AssetDatabase.CreateFolder(Root + "/Generated", "Meshes");
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing == null) { AssetDatabase.CreateAsset(repaired, MeshPath); existing = repaired; }
            else { EditorUtility.CopySerialized(repaired, existing); UnityEngine.Object.DestroyImmediate(repaired); }
            destination.sharedMesh = existing;
            EditorUtility.SetDirty(existing);
            return report;
        }

        private static Vector3 TriangleNormal(Vector3 a, Vector3 b, Vector3 c)
        {
            // Imported vertices are in 1/100-scale local units. Vector3.normalized
            // discards valid cap cross products below its 1e-5 magnitude cutoff.
            Vector3 cross = Vector3.Cross(b - a, c - a);
            float length = cross.magnitude;
            return length > 0f ? cross / length : Vector3.zero;
        }
        private static bool RigidTriangle(int[] indices, int offset, BoneWeight[] weights, int bone)
            => Enumerable.Range(offset, 3).All(i => weights[indices[i]].boneIndex0 == bone && weights[indices[i]].weight0 == 1f);
        private static Vector2 Project(Vector3 v, int axis) => axis == 0 ? new Vector2(v.y, v.z)
            : axis == 1 ? new Vector2(v.x, v.z) : new Vector2(v.x, v.y);
        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        private static List<Vector2> ConvexHull(Vector2[] points)
        {
            var sorted = points.Distinct().OrderBy(p => p.x).ThenBy(p => p.y).ToArray();
            var hull = new List<Vector2>();
            foreach (var p in sorted) { while (hull.Count >= 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1); hull.Add(p); }
            int lower = hull.Count;
            for (int i = sorted.Length - 2; i >= 0; i--) { var p = sorted[i]; while (hull.Count > lower && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1); hull.Add(p); }
            if (hull.Count > 1) hull.RemoveAt(hull.Count - 1);
            return hull;
        }
        private static bool Inside(List<Vector2> hull, Vector2 p, float tolerance)
            => Enumerable.Range(0, hull.Count).All(i => Cross(hull[i], hull[(i + 1) % hull.Count], p) >= -tolerance);
        private static bool AttributesEqual(Mesh a, Mesh b)
        {
            if (!a.vertices.SequenceEqual(b.vertices) || !a.normals.SequenceEqual(b.normals) || !a.tangents.SequenceEqual(b.tangents)
                || !a.colors32.SequenceEqual(b.colors32) || !a.boneWeights.SequenceEqual(b.boneWeights) || !a.bindposes.SequenceEqual(b.bindposes)
                || a.bounds != b.bounds || a.indexFormat != b.indexFormat || a.subMeshCount != b.subMeshCount) return false;
            for (int channel = 0; channel < 8; channel++) { var x = new List<Vector4>(); var y = new List<Vector4>(); a.GetUVs(channel, x); b.GetUVs(channel, y); if (!x.SequenceEqual(y)) return false; }
            return true;
        }
        private static string GeometryHash(Mesh mesh)
        {
            using (var data = new MemoryStream())
            using (var writer = new BinaryWriter(data))
            {
                writer.Write(mesh.vertexCount); foreach (var v in mesh.vertices) { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); }
                writer.Write(mesh.subMeshCount); for (int i = 0; i < mesh.subMeshCount; i++) { int[] indices = mesh.GetTriangles(i); writer.Write(indices.Length); foreach (int index in indices) writer.Write(index); }
                writer.Flush(); return Hash(data.ToArray());
            }
        }
        private static string FileHash(string assetPath) => Hash(File.ReadAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath))));
        private static string Hash(byte[] bytes) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
    }
}
#endif
