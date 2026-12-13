using System;
using System.IO;
using System.Reflection;
using System.Linq;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireApproachRestartState {
 static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static string Stem=>Path.Combine(Application.dataPath,"../Temp/restore/campfire-approach/owner-before-restart");
 public static string Preserve(){
  var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
  Directory.CreateDirectory(Path.GetDirectoryName(Stem));
  if(File.Exists(Stem+".ddsave"))throw new InvalidOperationException("Preserved restart state already exists; refusing overwrite.");
  File.WriteAllBytes(Stem+".ddsave",new SnapshotCodec().Encode(v.Snapshot));
  var a=v.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");
  File.WriteAllLines(Stem+".txt",new[]{v.SelectedActor,a.value.ToString()});
  return Stem+" | revision "+v.Revision;
 }
 public static string Restore(){
  var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
  var bytes=File.ReadAllBytes(Stem+".ddsave");var info=File.ReadAllLines(Stem+".txt");
  v.CancelNavigation();typeof(CampfireAmbushView).GetField("session",F).SetValue(v,new CampfireSourceSession(saved:bytes));
  typeof(CampfireAmbushView).GetField("selected",F).SetValue(v,info[0]);
  typeof(CampfireAmbushView).GetMethod("Refresh",F).Invoke(v,new object[]{false});
  (typeof(CampfireAmbushView).GetField("StateReplaced",F).GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);
  v.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle").SetValueWithoutNotify(bool.Parse(info[1]));
  if(!bytes.SequenceEqual(new SnapshotCodec().Encode(v.Snapshot)))throw new InvalidOperationException("Restore byte mismatch");
  return "Owner snapshot restored byte-for-byte; no owner save files written; revision "+v.Revision;
 }
}
