param([string]$probe='', [string]$pattern='', [string]$trace='observations.jsonl', [string]$actions='')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath "$PSScriptRoot/../../UnityLaboratory"
$read=@'
var v=UnityEngine.Object.FindFirstObjectByType<Decennium.Foundation.Laboratory.CampfireAmbushView>();
if(v==null)return "no scene";
var fields=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
object Read(string name)=>v.GetType().GetField(name,fields)?.GetValue(v);
string Label(string name)=>(Read(name) as UnityEngine.UIElements.TextElement)?.text;
var s=v.Snapshot;
var root=v.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
var buttons=UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(root).ToList();
var requests=new System.Collections.Generic.List<string>();
void Push(string id,bool stop=false){
 foreach(var b in buttons){
 if(b.name!=id&&b.text?.Replace("\n"," ")!=id)continue;
 if(!(b.worldBound.width>0&&b.worldBound.height>0)||!b.visible||!b.enabledInHierarchy)continue;
 var hit=b.panel.Pick(b.worldBound.center);
 if(hit!=b&&!b.Contains(hit)){requests.Add("occluded "+id+" by "+hit?.name);continue;}
 using(var e=UnityEngine.UIElements.NavigationSubmitEvent.GetPooled()){e.target=b;b.SendEvent(e);}
 requests.Add(id+" busy="+v.InputBusy+" r="+v.Revision);
 if(stop&&v.InputBusy){v.CancelPlayerIntent();requests.Add("cancel during "+id);}
 return;
 }
 requests.Add("not pressed "+id);
}
void Aim(string target,bool submit){
 var body=System.Linq.Enumerable.First(s.Actors,x=>x.Id==target);
 v.PreviewAbilityTarget(target,body.X,body.Y);
 requests.Add(target+"? "+v.TargetingPointerHint);
 if(submit)requests.Add("confirmation="+v.ConfirmAbilityTarget());
}
var nav=UnityEngine.Object.FindFirstObjectByType<Decennium.Foundation.Laboratory.CampfirePointAndClick>();
var pos=new System.Collections.Generic.List<string>();
foreach(var body in s.Actors)pos.Add($"{body.Id}({body.X},{body.Y})");
__DO__
var ui=new System.Collections.Generic.List<string>();
foreach(var b in buttons){
var r=b.worldBound;
if(!(r.width>0&&r.height>0)||!b.visible||!b.enabledInHierarchy)continue;
var p=r.center;
ui.Add($"{b.name}/{b.text}/{b.tooltip?.Split('\n')[0]}@{(int)p.x},{UnityEngine.Screen.height-(int)p.y}");
}
return new {requests,pos,display=(Read("approachPanel") as UnityEngine.UIElements.VisualElement)?.resolvedStyle.display.ToString(),sightTarget=Read("sightTarget"),bound=System.Object.ReferenceEquals(Read("sightSnapshot"),v.Snapshot),valid=v.AimIsValid,route=nav.Active,receipts=s.Receipts.Length,playback=v.PreparationPlaybackActive,w=UnityEngine.Screen.width,h=UnityEngine.Screen.height,frame=UnityEngine.Time.frameCount,r=v.Revision,who=v.SelectedActor,busy=v.InputBusy,auto=v.AutoPartyEnabled,mode=Label("partySwitch"),handoff=Read("<OpeningHandoff>k__BackingField"),aim=v.AimedActor,ability=v.TargetingKind?.ToString(),pointer=v.TargetingPointerHint,hint=Label("approachHint"),status=Label("approachStatus"),feedback=Label("feedback"),open=s.SourceApproach?.Opening?.Intent?.Target,phase=s.SourceApproach?.Phase.ToString(),turn=s.Encounter?.CurrentActor,controls=ui};
'@
function Get-RelayObservation {
  $line=unity command script eval ($read.Replace('__DO__',$probe)) --format json
  $line | Add-Content -LiteralPath "$PSScriptRoot/$trace"
  $s=$line|ConvertFrom-Json
  $script:sample=$s
  $s | Select-Object -ExcludeProperty controls,pos |ConvertTo-Json -Compress
  if($pattern){$s.controls|Where-Object{$_ -match $pattern} |ForEach-Object{$_ -replace '(.{38}).*(@\d+,\d+)$','$1$2'}}
}
foreach($op in $actions.Split(';')){
  if($op -eq ''){continue}
  $parts=$op.Split(',')
  if($parts[0] -eq 'key'){unity command runtime simulate_key --key $parts[1] --format json}
  else{unity command runtime simulate_pointer --x $parts[0] --y $parts[1] --action $($parts[2]??'click') --button $($parts[3]??'left') --format json}
}
Get-RelayObservation
