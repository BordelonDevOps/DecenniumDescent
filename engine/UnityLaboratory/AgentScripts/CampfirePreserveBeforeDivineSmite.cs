using System;
using System.IO;
using System.Linq;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfirePreserveBeforeDivineSmite {
 public static string Run(){
  var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();if(!Application.isPlaying||v==null)throw new InvalidOperationException("Actual campfire is not running.");
  var dir=Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName,"artifacts","campfire-playable");Directory.CreateDirectory(dir);
  var stem=Path.Combine(dir,"owner-before-divine-smite-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));
  File.WriteAllBytes(stem+".ddsave",new SnapshotCodec().Encode(v.Snapshot));
  var automatic=v.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");
  File.WriteAllLines(stem+".txt",new[]{"selected="+v.SelectedActor,"revision="+v.Revision,"automatic="+automatic.value,"savePath="+v.SavePath});
  foreach(var path in new[]{v.SavePath,v.SavePath+".bak"})if(File.Exists(path))File.Copy(path,stem+"."+Path.GetFileName(path));
  return stem+" | revision "+v.Revision+" | selected "+v.SelectedActor;
 }
}
