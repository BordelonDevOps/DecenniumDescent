#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfireLabFrames
{
    public static void Capture(){
        if(Application.isPlaying)throw new InvalidOperationException();
        var go=new GameObject("Inspect setup"){hideFlags=HideFlags.HideAndDontSave};
        var doc=go.AddComponent<UIDocument>();
        var settings=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/DecenniumTestOnly/Campfire3DPanel.asset"));
        doc.panelSettings=settings;
        var view=go.AddComponent<CampfireAmbushView>();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        FieldInfo F(string k)=>typeof(CampfireAmbushView).GetField(k,flags);
        void Call(string k,params object[] args)=>typeof(CampfireAmbushView).GetMethod(k,flags).Invoke(view,args);
        void Shot(string k,int width=1280,int height=720)=>CampfireOffscreen.Capture(doc,"../artifacts/campfire-poison-ui/"+k+".png",width,height);
        void Order(CommandKind k){
            var c=view.AvailableOptions.First(o=>o.Kind==k);
            var revision=view.Revision;
            Call("ExecuteFromHud",c,null);
            var t=(Task)F("pendingCommand").GetValue(view);
            if(t==null||!t.Wait(TimeSpan.FromSeconds(20)))throw new InvalidOperationException("No job "+k);
            Call("Update");
            if(view.Revision!=revision+1)throw new InvalidOperationException("No commit "+k);
        }
        try {
            var sheet=AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss");
            if(sheet==null)throw new Exception("USS missing");
            view.Configure(sheet,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            Call("Initialize");
            Shot("First");
            view.SelectActor(CampfireSourceRosterContent.Thief);
            Order(CommandKind.BeginPoisonPreparation);
            Shot("Watch");
            Order(CommandKind.AdvanceClock);
            Shot("Ready");
            Order(CommandKind.AdvanceClock);
            Shot("Picker"); Shot("Compact",1024,640);Shot("Wide",1920,1080);
            Order(CommandKind.ApplyPreparedPoison);Order(CommandKind.AdvanceClock);
            Shot("Coated");
            Order(CommandKind.BeginCampfireApproach);Order(CommandKind.Hide);Order(CommandKind.AdvanceClock);
            Shot("Sneak");
        }finally{
            var clone=(PanelSettings)F("runtimePanelSettings").GetValue(view);
            F("runtimePanelSettings").SetValue(view,null);
            UnityEngine.Object.DestroyImmediate(go);
            if(clone!=null)UnityEngine.Object.DestroyImmediate(clone);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
#endif