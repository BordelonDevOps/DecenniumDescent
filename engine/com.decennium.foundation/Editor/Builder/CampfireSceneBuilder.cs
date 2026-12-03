#if DECENNIUM_TEST_ONLY
using System;
using System.IO;
using Decennium.Foundation.Laboratory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.EditorTools
{
    public static class CampfireSceneBuilder
    {
        public const string ScenePath="Assets/DecenniumTestOnly/CampfireAmbush.unity";
        [MenuItem("Decennium/TEST_ONLY/Create or open Campfire Ambush")]
        public static void CreateOrOpen()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            if(File.Exists(ScenePath))
            {
                var existing=EditorSceneManager.OpenScene(ScenePath);
                var document=UnityEngine.Object.FindFirstObjectByType<UIDocument>();
                if(document!=null&&document.panelSettings==null)
                {
                    document.panelSettings=AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/DecenniumTestOnly/CampfirePanel.asset");
                    EditorUtility.SetDirty(document);EditorSceneManager.MarkSceneDirty(existing);
                    EditorSceneManager.SaveScene(existing);
                }
                return;
            }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            const string folder="Assets/DecenniumTestOnly";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets","DecenniumTestOnly");
            var settings=ScriptableObject.CreateInstance<PanelSettings>();settings.scaleMode=PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution=new Vector2Int(1280,720);
            AssetDatabase.CreateAsset(settings,folder+"/CampfirePanel.asset");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Camp camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=3.3f;
            camera.transform.position=new Vector3(3.6f,2,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.045f,.075f,.065f);
            var host=new GameObject("TEST_ONLY_CampfireAmbush");host.AddComponent<UIDocument>().panelSettings=settings;
            host.AddComponent<CampfireAmbushView>().Configure(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss"),Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            host.GetComponent<UIDocument>().panelSettings=settings;
            EditorUtility.SetDirty(host.GetComponent<UIDocument>());
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Camp scene save failed.");
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
