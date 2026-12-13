#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Decennium.Placeholders.Editor
{
    /// <summary>Explicit, scoped asset generation. Never runs automatically on unrelated imports.</summary>
    public static class DecenniumPlaceholderImporter
    {
        private const string Root = "Assets/DecenniumCampfireModels";
        private const string Models = Root + "/Models";
        private const string Generated = Root + "/Generated";
        private static readonly HashSet<string> Loops = new HashSet<string>(StringComparer.Ordinal)
            { "Idle", "Walk", "Run", "CrouchIdle", "CrouchWalk", "SitIdle", "CrossbowAim", "Channel" };

        [MenuItem("Decennium/Placeholders/Build Prefabs")]
        public static void BuildPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(Models))
                throw new InvalidOperationException("Copy the supplied FBXs into " + Models + " first.");
            bool builtIn = GraphicsSettings.currentRenderPipeline == null;
            Shader lit = Shader.Find(builtIn ? "Standard" : "Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find(builtIn ? "Sprites/Default" : "Universal Render Pipeline/Unlit");
            if (lit == null || unlit == null)
                throw new InvalidOperationException("The active renderer's Standard or URP shaders are unavailable. No pipeline setting was changed.");
            EnsureFolder(Generated + "/Materials");
            EnsureFolder(Generated + "/Controllers");
            EnsureFolder(Generated + "/Prefabs");
            EnsureFolder(Generated + "/Effects");
            var paths = AssetDatabase.FindAssets("t:Model", new[] { Models })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p, StringComparer.Ordinal).ToArray();
            if (paths.Length == 0) throw new InvalidOperationException("No FBX models found in " + Models);
            var palette = LoadPalette();
            foreach (string path in paths) BuildActor(path, lit, palette);
            BuildEffects(unlit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built " + paths.Length + " placeholder actor prefabs and cosmetic effects under " + Generated
                + ". No scene, pipeline, engine rule or saved state was modified.");
        }

        private static void BuildActor(string path, Shader lit, Dictionary<string, PaletteEntry> palette)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Not a model: " + path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var preliminary = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var roots = preliminary == null ? Array.Empty<Transform>()
                : preliminary.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Root").ToArray();
            if (roots.Length != 1) throw new InvalidOperationException("Expected one Root bone in " + path);
            importer.motionNodeName = AnimationUtility.CalculateTransformPath(roots[0], preliminary.transform);
            importer.importAnimation = true;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.optimizeBones = false;
            importer.optimizeGameObjects = false; // Preserve sockets and the explicit shared bone names.
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = ActionName(clip.name);
                clip.loopTime = Loops.Contains(clip.name);
                clip.loopPose = clip.loopTime;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var animationClips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                .OrderBy(c => c.name, StringComparer.Ordinal).ToArray();
            if (asset == null || animationClips.Length == 0)
                throw new InvalidOperationException("The model or its animations could not be imported: " + path);
            string name = Path.GetFileNameWithoutExtension(path);
            var instance = UnityEngine.Object.Instantiate(asset);
            instance.name = name;
            try
            {
                var converted = new Dictionary<Material, Material>();
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var original = materials[i];
                        if (original == null) continue;
                        if (!converted.TryGetValue(original, out var replacement))
                        {
                            string materialName = Safe(name + "_" + original.name);
                            string materialPath = Generated + "/Materials/" + materialName + ".mat";
                            replacement = UpsertMaterial(materialPath, lit);
                            Color color = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor")
                                : original.HasProperty("_Color") ? original.GetColor("_Color") : Color.gray;
                            float metallic = original.HasProperty("_Metallic") ? original.GetFloat("_Metallic") : 0f;
                            float smoothness = 0.25f;
                            if (palette.TryGetValue(original.name, out var authored))
                            {
                                if (!ColorUtility.TryParseHtmlString(authored.Srgb, out color))
                                    throw new InvalidOperationException("Invalid authored palette color for " + original.name);
                                metallic = authored.Metallic;
                                smoothness = authored.Smoothness;
                            }
                            else Debug.LogWarning("No authored palette entry for " + original.name + "; using imported FBX diffuse color.");
                            color.a = 1f;
                            SetMaterialColor(replacement, color);
                            if (replacement.HasProperty("_Metallic")) replacement.SetFloat("_Metallic", metallic);
                            if (replacement.HasProperty("_Smoothness")) replacement.SetFloat("_Smoothness", smoothness);
                            if (replacement.HasProperty("_Glossiness")) replacement.SetFloat("_Glossiness", smoothness);
                            converted.Add(original, replacement);
                        }
                        materials[i] = replacement;
                    }
                    renderer.sharedMaterials = materials;
                    // Authoring defaults only. No animation-driven or gameplay-driven equipment decisions.
                    string rendererName = renderer.gameObject.name;
                    if (rendererName.EndsWith("_AlternateStowedWeapon", StringComparison.Ordinal)) renderer.enabled = false;
                    else if (rendererName.EndsWith("_HeldWeapon", StringComparison.Ordinal))
                        renderer.enabled = !string.Equals(name, "Cleric", StringComparison.Ordinal);
                    else if (rendererName.EndsWith("_StowedWeapon", StringComparison.Ordinal)) renderer.enabled = true;
                }
                var animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                if (animator.avatar == null)
                    animator.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = BuildController(name, animationClips);
                if (instance.GetComponent<PlaceholderActorVisual>() == null) instance.AddComponent<PlaceholderActorVisual>();
                // This is a visual prefab: no game authority, navigation, physics or hit detection is added.
                if (string.Equals(name, "Cleric", StringComparison.Ordinal)) ClericShoulderMeshRepair.Apply(instance);
                PrefabUtility.SaveAsPrefabAsset(instance, Generated + "/Prefabs/" + name + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        private static AnimatorController BuildController(string name, AnimationClip[] clips)
        {
            string path = Generated + "/Controllers/" + name + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            // Keep the controller asset GUID stable on repeat runs, replacing only generated state content.
            foreach (var child in machine.states) machine.RemoveState(child.state);
            foreach (var child in machine.stateMachines) machine.RemoveStateMachine(child.stateMachine);
            foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
            foreach (var transition in machine.entryTransitions) machine.RemoveEntryTransition(transition);
            controller.parameters = Array.Empty<AnimatorControllerParameter>();
            var states = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            foreach (var clip in clips)
            {
                string action = ActionName(clip.name);
                if (states.ContainsKey(action)) throw new InvalidOperationException("Duplicate action '" + action + "' in " + name);
                var state = machine.AddState(action);
                state.motion = clip;
                state.writeDefaultValues = true;
                states.Add(action, state);
            }
            if (!states.TryGetValue("Idle", out var idle))
                throw new InvalidOperationException("Model has no Idle action: " + name);
            machine.defaultState = idle;
            foreach (var pair in states)
            {
                // Death holds its final pose; loops require an explicit host cue to leave them.
                if (Loops.Contains(pair.Key) || pair.Key == "Death") continue;
                var transition = pair.Value.AddTransition(idle);
                transition.hasExitTime = true;
                transition.exitTime = 1f;
                transition.hasFixedDuration = true;
                transition.duration = 0.08f;
                transition.canTransitionToSelf = false;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildEffects(Shader shader)
        {
            Effect("RadiantBurst", new Color(1f, 0.84f, 0.3f, 0.85f), shader, "orb", 0.55f, false);
            Effect("HealingRing", new Color(0.3f, 1f, 0.75f, 0.85f), shader, "ring", 1.0f, false);
            Effect("ConsecrationRing", new Color(1f, 0.78f, 0.25f, 0.6f), shader, "ring", 2.0f, true);
            Effect("WardSphere", new Color(0.35f, 0.7f, 1f, 0.18f), shader, "orb", 1.5f, true);
            Effect("PoisonPuff", new Color(0.55f, 0.9f, 0.25f, 0.55f), shader, "orb", 0.8f, false);
            Effect("VanishPuff", new Color(0.5f, 0.35f, 0.7f, 0.5f), shader, "orb", 0.7f, false);
            Effect("DetectionRing", new Color(0.4f, 0.8f, 1f, 0.65f), shader, "ring", 1.5f, false);
            Effect("IllusionRing", new Color(0.7f, 0.5f, 1f, 0.65f), shader, "ring", 1.5f, true);
            var bolt = new GameObject("Bolt");
            try
            {
                var mesh = Primitive(bolt.transform, PrimitiveType.Cylinder, "Shaft", new Vector3(0.018f, 0.18f, 0.018f));
                mesh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                mesh.GetComponent<Renderer>().sharedMaterial = EffectMaterial("Bolt", new Color(0.8f, 0.68f, 0.4f, 1f), shader, false);
                bolt.AddComponent<PlaceholderProjectile>();
                PrefabUtility.SaveAsPrefabAsset(bolt, Generated + "/Effects/Bolt.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(bolt); }
        }

        private static void Effect(string name, Color color, Shader shader, string shape, float duration, bool loop)
        {
            var root = new GameObject(name);
            try
            {
                Material material = EffectMaterial(name, color, shader, true);
                if (shape == "ring")
                {
                    var line = root.AddComponent<LineRenderer>();
                    line.useWorldSpace = false;
                    line.loop = true;
                    line.positionCount = 64;
                    line.widthMultiplier = 0.045f;
                    line.sharedMaterial = material;
                    for (int i = 0; i < 64; i++)
                    {
                        float angle = i * Mathf.PI * 2f / 64f;
                        line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0.035f, Mathf.Sin(angle)));
                    }
                }
                else
                {
                    var mesh = Primitive(root.transform, PrimitiveType.Sphere, "Pulse", Vector3.one);
                    mesh.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                    mesh.GetComponent<Renderer>().sharedMaterial = material;
                }
                var effect = root.AddComponent<PlaceholderEffect>();
                effect.Duration = duration;
                effect.Loop = loop;
                // Persistent areas/shields keep the host-supplied extent. Only opacity pulses.
                effect.AnimateScale = !loop;
                effect.StartScale = loop ? 0.95f : 0.35f;
                effect.EndScale = loop ? 1.05f : 1.2f;
                PrefabUtility.SaveAsPrefabAsset(root, Generated + "/Effects/" + name + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        private static GameObject Primitive(Transform parent, PrimitiveType type, string name, Vector3 scale)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localScale = scale;
            var collider = item.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            item.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return item;
        }
        private static Material EffectMaterial(string name, Color color, Shader shader, bool transparent)
        {
            var material = UpsertMaterial(Generated + "/Materials/VFX_" + name + ".mat", shader);
            SetMaterialColor(material, color);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", transparent ? 1f : 0f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)(transparent ? BlendMode.SrcAlpha : BlendMode.One));
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", transparent ? 0f : 1f);
            material.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            if (transparent) material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            else material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)(transparent ? RenderQueue.Transparent : RenderQueue.Geometry);
            EditorUtility.SetDirty(material);
            return material;
        }
        private static void SetMaterialColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }
        private static Material UpsertMaterial(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }
        [Serializable]
        private sealed class PaletteFile { public PaletteEntry[] Materials = Array.Empty<PaletteEntry>(); }
        [Serializable]
        private sealed class PaletteEntry
        {
            public string Name = "";
            public string Srgb = "";
            public float Metallic = 0f;
            public float Smoothness = 0.25f;
        }
        private static Dictionary<string, PaletteEntry> LoadPalette()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Editor/Palette.json");
            if (asset == null) throw new InvalidOperationException("Missing authored placeholder Palette.json.");
            var data = JsonUtility.FromJson<PaletteFile>(asset.text);
            if (data == null || data.Materials == null) throw new InvalidOperationException("Invalid placeholder palette.");
            return data.Materials.ToDictionary(p => p.Name, p => p, StringComparer.Ordinal);
        }
        private static string ActionName(string name)
        {
            int split = Math.Max(name.LastIndexOf('|'), name.LastIndexOf(':'));
            return split >= 0 ? name.Substring(split + 1) : name;
        }
        private static string Safe(string value)
            => string.Concat(value.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_'));
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
