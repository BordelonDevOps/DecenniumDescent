#if DECENNIUM_TEST_ONLY
using System;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Decennium.Foundation.EditorTools
{
    /// <summary>Builds the owner-requested source roster scene without overwriting the historical club fixture.</summary>
    public static class CampfirePlayableBuilder
    {
        public const string ScenePath="Assets/DecenniumTestOnly/CampfireAmbush3D.unity";
        [MenuItem("Decennium/Campfire/Open playable source scene")]
        public static void CreateOrOpen()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play Mode before building the scene.");
            if(File.Exists(ScenePath)) {EditorSceneManager.OpenScene(ScenePath);return;}
            Create();
        }
        [MenuItem("Decennium/Campfire/Rebuild source scene")]
        public static void Create()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play Mode before building the scene.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var names=new[]{"Paladin","Cleric","Soldier","Thief","DeepDwarf01","DeepDwarf02","DeepDwarf03","DeepDwarf04","DeepDwarf05","DeepDwarf06"};
            var models=names.Select(name=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DecenniumCampfireModels/Generated/Prefabs/"+name+".prefab")).ToArray();
            if(models.Any(m=>m==null))throw new InvalidOperationException("Import the supplied models using Decennium > Placeholders > Build Prefabs first.");
            const string panelPath="Assets/DecenniumTestOnly/Campfire3DPanel.asset";
            var panel=AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            if(panel==null){panel=ScriptableObject.CreateInstance<PanelSettings>();AssetDatabase.CreateAsset(panel,panelPath);}
            panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;panel.referenceResolution=new Vector2Int(1600,900);panel.match=.5f;
            panel.themeStyleSheet=AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss");
            EditorUtility.SetDirty(panel);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            const string rendererPath="Assets/DecenniumTestOnly/Campfire3DRenderer.asset";
            const string pipelinePath="Assets/DecenniumTestOnly/Campfire3DPipeline.asset";
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if(renderer==null){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();AssetDatabase.CreateAsset(renderer,rendererPath);}
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if(pipeline==null){pipeline=UniversalRenderPipelineAsset.Create(renderer);AssetDatabase.CreateAsset(pipeline,pipelinePath);}
            pipeline.supportsHDR=true;pipeline.msaaSampleCount=4;pipeline.shadowDistance=40;
            var pipelineFields=new SerializedObject(pipeline);
            pipelineFields.FindProperty("m_MainLightShadowsSupported").boolValue=true;
            pipelineFields.FindProperty("m_AdditionalLightShadowsSupported").boolValue=true;
            pipelineFields.FindProperty("m_AdditionalLightsRenderingMode").intValue=(int)LightRenderingMode.PerPixel;
            pipelineFields.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);
            var camera=new GameObject("Tactical camera").AddComponent<Camera>();camera.tag="MainCamera";
            camera.orthographic=true;camera.orthographicSize=9.1f;camera.nearClipPlane=.1f;camera.farClipPlane=100;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.055f,.07f);
            camera.transform.SetPositionAndRotation(new Vector3(0,16,-12),Quaternion.Euler(52,0,0));camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=true;
            var key=new GameObject("Moonlight").AddComponent<Light>();key.type=LightType.Directional;key.color=new Color(.60f,.75f,.88f);key.intensity=1.15f;
            key.transform.rotation=Quaternion.Euler(48,-35,0);key.shadows=LightShadows.Soft;key.shadowStrength=.68f;
            var rim=new GameObject("Clearing fill").AddComponent<Light>();rim.type=LightType.Directional;rim.color=new Color(.58f,.67f,.65f);rim.intensity=.35f;rim.transform.rotation=Quaternion.Euler(35,150,0);
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.28f,.35f,.40f);RenderSettings.ambientEquatorColor=new Color(.20f,.23f,.24f);RenderSettings.ambientGroundColor=new Color(.12f,.13f,.12f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=camera.backgroundColor;RenderSettings.fogStartDistance=27;RenderSettings.fogEndDistance=48;
            const string volumePath="Assets/DecenniumTestOnly/CampfireAtmosphere.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
            if(profile==null)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,volumePath);
                var tone=profile.Add<Tonemapping>(true);tone.mode.value=TonemappingMode.ACES;
                var bloom=profile.Add<Bloom>(true);bloom.intensity.value=.25f;bloom.threshold.value=1.1f;
                var vignette=profile.Add<Vignette>(true);vignette.intensity.value=.18f;
                var color=profile.Add<ColorAdjustments>(true);color.contrast.value=5;color.saturation.value=5;color.postExposure.value=.35f;
                foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
                EditorUtility.SetDirty(profile);
            }
            var volume=new GameObject("Camp atmosphere").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
            var host=new GameObject("Campfire source encounter");host.AddComponent<UIDocument>().panelSettings=panel;
            var view=host.AddComponent<CampfireAmbushView>();view.Configure(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss"),Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            var world=new GameObject("Campfire clearing and actor presentation").AddComponent<CampfireTacticalWorld>();world.Configure(view,camera,models,pipeline);
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Unable to save the playable campfire scene.");
            AssetDatabase.SaveAssets();Debug.Log("Campfire source scene saved with all ten supplied model references.");
        }
        [MenuItem("Decennium/Campfire/Build Windows playable")]
        public static void BuildWindows()
        {
            CreateOrOpen();
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-playable/Windows"));Directory.CreateDirectory(folder);
            // Let URP's build-time variant collection see this scene's actual 3D renderer.
            // Restore the laboratory's existing renderer as soon as the build returns.
            var previous=QualitySettings.renderPipeline;string previousProduct=PlayerSettings.productName;BuildReport report;
            try {
                PlayerSettings.productName="Decennium Descent - Campfire Ambush";
                QualitySettings.renderPipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/DecenniumTestOnly/Campfire3DPipeline.asset");
                report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=Path.Combine(folder,"CampfireAmbush.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            } finally {QualitySettings.renderPipeline=previous;PlayerSettings.productName=previousProduct;AssetDatabase.SaveAssets();}
            var output=Path.Combine(folder,"BUILD_RESULT.json");File.WriteAllText(output,JsonUtility.ToJson(new BuildRecord{result=report.summary.result.ToString(),errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,bytes=report.summary.totalSize},true));
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Campfire Player build failed; inspect "+output);
        }
        [Serializable] private sealed class BuildRecord{public string result;public int errors;public int warnings;public ulong bytes;}
    }
}
#endif
