using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Newtonsoft.Json;

public static class CampfireVictoryCompilationEvidence
{
    static string Hash(string path) { using(var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
    static string Resolve(string path)
    {
        if(Path.IsPathRooted(path)) return path;
        var package=UnityEditor.PackageManager.PackageInfo.FindForAssetPath(path);
        if(package!=null) return Path.Combine(package.resolvedPath,path.Substring(package.assetPath.Length).TrimStart('/','\\'));
        return Path.Combine(Directory.GetParent(Application.dataPath).FullName,path);
    }
    public static string Run()
    {
        if(EditorApplication.isCompiling||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation is not clean.");
        var assemblies=CompilationPipeline.GetAssemblies().Where(a=>a.name.StartsWith("Decennium.")).Select(a=>new {
            name=a.name,defines=a.defines,output=a.outputPath,sha256=Hash(Resolve(a.outputPath)),
            sources=a.sourceFiles.Select(p=>new {path=p,sha256=Hash(Resolve(p))}).ToArray()
        }).ToArray();
        var report=new {at=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,playing=Application.isPlaying,
            compiling=EditorApplication.isCompiling,compilationFailed=EditorUtility.scriptCompilationFailed,assemblies};
        string repo=Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).Parent.FullName;
        string output=Path.Combine(repo,"docs/unity/evidence/2026-12-14-campfire-performance-and-victory/UNITY_COMPILATION.json");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output,JsonConvert.SerializeObject(report,Formatting.Indented));
        return assemblies.Length+" assemblies; "+assemblies.Sum(a=>a.sources.Length)+" source files; "+output;
    }
}
