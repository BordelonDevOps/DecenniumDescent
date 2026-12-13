// External build operation; retains each Development Player under a unique artifact directory.
using System;
using System.IO;
using Decennium.Foundation.EditorTools;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering.Universal;
public static class CampfireFreshFightBuild
{
    [Serializable] private sealed class Record {public string result;public int errors;public int warnings;public ulong bytes;public string executable;public string unity;public string scene;public bool development;}
    public static string Run()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode before building.");
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/player-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));
        if(Directory.Exists(folder))throw new IOException("Build destination already exists: "+folder);
        Directory.CreateDirectory(folder);string executable=Path.Combine(folder,"CampfireAmbush.exe");
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/DecenniumTestOnly/Campfire3DPipeline.asset");
        if(pipeline==null||!File.Exists(CampfirePlayableBuilder.ScenePath))throw new InvalidOperationException("Existing campfire scene or renderer missing.");
        var previous=QualitySettings.renderPipeline;string product=PlayerSettings.productName;BuildReport report;
        try {
            PlayerSettings.productName="Decennium Descent - Campfire Ambush";QualitySettings.renderPipeline=pipeline;
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{CampfirePlayableBuilder.ScenePath},locationPathName=executable,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
        } finally {QualitySettings.renderPipeline=previous;PlayerSettings.productName=product;AssetDatabase.SaveAssets();}
        string result=Path.Combine(folder,"BUILD_RESULT.json");
        File.WriteAllText(result,JsonUtility.ToJson(new Record{result=report.summary.result.ToString(),errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,bytes=report.summary.totalSize,executable=executable,unity=Application.unityVersion,scene=CampfirePlayableBuilder.ScenePath,development=true},true));
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Build failed: "+result);
        return result;
    }
}
