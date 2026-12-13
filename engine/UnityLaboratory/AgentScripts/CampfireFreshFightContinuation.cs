// Opt-in API-assisted continuation of the EXISTING live session. Never installs a
// snapshot, constructs gameplay commands, edits native fields, or writes the owner slot.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Stopwatch=System.Diagnostics.Stopwatch;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfireFreshFightContinuation
{
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly SnapshotCodec Codec=new SnapshotCodec();
    static bool running;
    static string Hash(byte[] data){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();}
    static void Write(string path,object value)=>File.WriteAllText(path,JsonConvert.SerializeObject(value,Formatting.Indented));
    static async Task Frames(int count=2){int first=Time.frameCount;var limit=DateTime.UtcNow.AddSeconds(8);while(Time.frameCount-first<count){if(DateTime.UtcNow>limit)throw new TimeoutException("Frame pump stopped");await Task.Delay(20);}}
    static object State(Snapshot s)=>new {
        s.Revision,s.RandomState,clock=s.RuleClock.ToString(),phase=s.SourceApproach?.Phase.ToString(),
        actor=s.Encounter?.CurrentActor,turn=s.Encounter?.TurnOrdinal,recordedStarts=s.Encounter?.StartRevisions.Count,
        party=s.Lives.Where(l=>CampfireSourceScenario.Party.Contains(l.ActorId)).Select(l=>new{l.ActorId,l.Hp,l.MaximumHp,l.TemporaryHp,l.Dead,l.Stable}).ToArray(),
        visibleEnemies=s.Lives.Where(l=>CampfireSourceScenario.Enemies.Contains(l.ActorId)&&CampfireTacticalWorld.CanDisplayActor(s,l.ActorId))
            .Select(l=>new{l.ActorId,l.Hp,l.MaximumHp,l.TemporaryHp,l.Dead}).ToArray(),
        resources=s.CampfireResources,resonance=s.ResonancePools,
        partyIntervals=s.WorldIntervals.Where(x=>CampfireSourceScenario.Party.Contains(x.ActorId)).ToArray(),
        loaded=s.RepeatingCrossbows.Select(x=>new{x.Id,count=x.LoadedBoltLots.Count}).ToArray(),
        snapshotSHA256=Hash(Codec.Encode(s))};
    static string Feedback(CampfireAmbushView view)=>(typeof(CampfireAmbushView).GetField("feedback",Private)?.GetValue(view) as Label)?.text;
    static bool Response(Command c)=>c.Kind.ToString().StartsWith("Respond",StringComparison.Ordinal)
        ||c.Kind==CommandKind.ResolveKnockout||c.Kind==CommandKind.ResolveMercifulSmite
        ||c.Kind==CommandKind.AllocateMercifulSmiteHealing||c.Kind==CommandKind.SelectMercyBeneficiaries||c.Kind==CommandKind.ResolveOverwatchRider;
    static Command ResponseChoice(IEnumerable<Command> source)
    {
        var options=source.Where(Response).ToArray();
        var mercy=options.Where(c=>c.Kind==CommandKind.SelectMercyBeneficiaries).OrderByDescending(c=>c.MercySelection.BeneficiaryIds.Count).FirstOrDefault();
        if(mercy!=null)return mercy;
        var smite=options.Where(c=>c.Kind==CommandKind.ResolveMercifulSmite&&!c.MercifulSmite.Declined).OrderBy(c=>c.MercifulSmite.RpPaid).FirstOrDefault();
        if(smite!=null)return smite;
        // Accept an actual attack opportunity; ordinary lethal/KO outcome is explicit.
        var attack=options.Where(c=>c.Kind==CommandKind.RespondOpportunityAttack&&c.Combat.Choice&&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome).FirstOrDefault();
        if(attack!=null)return attack;
        var overwatch=options.FirstOrDefault(c=>c.Kind==CommandKind.RespondOverwatch&&c.Combat.Choice);
        if(overwatch!=null)return overwatch;
        var ordinary=options.FirstOrDefault(c=>c.Kind==CommandKind.ResolveKnockout&&!c.Combat.Choice);
        if(ordinary!=null)return ordinary;
        // Other continuations use an already admitted option; no manufactured allocation.
        return options.FirstOrDefault();
    }
    static Command ChooseParty(CampfireAmbushView view,CampfireSourceSession session,Snapshot s)
    {
        // Responses may belong to a companion other than the current turn actor.
        foreach(string id in CampfireSourceScenario.Party){view.SelectActor(id);var response=ResponseChoice(view.AvailableOptions);if(response!=null)return response;}
        string actor=s.Encounter?.CurrentActor;
        if(!CampfireSourceScenario.Party.Contains(actor))return null;
        view.SelectActor(actor);var options=view.AvailableOptions.ToArray();
        var stance=options.FirstOrDefault(c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Aggressive);
        if(stance!=null)return stance;
        var stand=options.FirstOrDefault(c=>c.Kind==CommandKind.StandFromProne);if(stand!=null)return stand;
        var visible=CampfireSourceScenario.Enemies.Where(id=>CampfireTacticalWorld.CanDisplayActor(s,id)&&s.Lives.Any(l=>l.ActorId==id&&!l.Dead&&l.Hp>0)).ToArray();
        var kinds=actor==CampfireSourceRosterContent.Cleric?new[]{CommandKind.UseDivineSmite,CommandKind.AttackMeleeWeapon}
            :actor==CampfireSourceRosterContent.Soldier?new[]{CommandKind.SniperShot,CommandKind.AttackRepeatingCrossbow,CommandKind.AttackMeleeWeapon}
            :new[]{CommandKind.AttackMeleeWeapon};
        foreach(var kind in kinds){
            var attack=options.Where(c=>c.Kind==kind&&visible.Contains(c.Target)
                &&(c.Combat==null||c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome))
                .OrderBy(c=>s.Lives.Single(l=>l.ActorId==c.Target).Hp)
                .ThenByDescending(c=>c.Combat!=null&&c.Combat.WeaponAbility==(actor==CampfireSourceRosterContent.Thief?CharacterAbility.Dexterity:CharacterAbility.Strength))
                .ThenBy(c=>c.Target,StringComparer.Ordinal).FirstOrDefault();
            if(attack!=null)return attack;
        }
        if(actor==CampfireSourceRosterContent.Soldier){var reload=options.FirstOrDefault(c=>c.Kind==CommandKind.ReloadRepeatingCrossbow);if(reload!=null)return reload;}
        // Existing host suggestion is only a fallback; never manufacture or cache a command.
        var suggested=session.SuggestPlayer(actor);
        var admitted=suggested==null?null:options.FirstOrDefault(c=>ReferenceEquals(c,suggested));
        if(admitted!=null&&admitted.Kind!=CommandKind.TacticalStep&&admitted.Kind!=CommandKind.EndRegularTurn
            &&(!CampfireSourceScenario.Enemies.Contains(admitted.Target)||visible.Contains(admitted.Target)))return admitted;
        // Same bounded greedy strategy as the host, using only currently visible enemies.
        // No path search, hidden-target guidance, free movement, Dash or invented detour.
        if(visible.Length>0){
            var body=s.Actors.Single(x=>x.Id==actor);var targets=s.Actors.Where(x=>visible.Contains(x.Id)).ToArray();
            long Distance(int x,int y)=>targets.Min(t=>Math.Max(Math.Abs((long)x-t.X),Math.Abs((long)y-t.Y)));
            long Tie(int x,int y)=>targets.Min(t=>Math.Abs((long)x-t.X)+Math.Abs((long)y-t.Y));
            var step=options.Where(c=>(c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.TacticalRepositionStep)&&(Distance(c.X,c.Y)<Distance(body.X,body.Y)
                ||Distance(c.X,c.Y)==Distance(body.X,body.Y)&&Tie(c.X,c.Y)<Tie(body.X,body.Y)))
                .OrderBy(c=>Distance(c.X,c.Y)).ThenBy(c=>Tie(c.X,c.Y)).ThenBy(c=>c.X).ThenBy(c=>c.Y).FirstOrDefault();
            if(step!=null)return step;
            if(actor==CampfireSourceRosterContent.Soldier&&Distance(body.X,body.Y)>1){
                var reposition=options.FirstOrDefault(c=>c.Kind==CommandKind.ActivateTacticalReposition);
                if(reposition!=null)return reposition;
            }
        }
        return options.FirstOrDefault(c=>c.Kind==CommandKind.EndRegularTurn);
    }
    public static Task<string> Run()=>Continue(40);
    public static async Task<string> Continue(int maxCommands)
    {
        if(running)throw new InvalidOperationException("A continuation is already running");
        if(maxCommands<1||maxCommands>40)throw new ArgumentOutOfRangeException(nameof(maxCommands),"Use one bounded chunk of 1–40 commands");
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(view==null||world==null||world.Navigation.Active||view.PreparationPlaybackActive||view.Snapshot.Encounter==null||!CampfireApproachProfile.IsSelected(view.Snapshot))
            throw new InvalidOperationException("Existing idle source133 combat View required; no state was changed");
        var session=(CampfireSourceSession)typeof(CampfireAmbushView).GetField("session",Private).GetValue(view);
        var refresh=typeof(CampfireAmbushView).GetMethod("Refresh",Private);var changes=typeof(CampfireAmbushView).GetMethod("RecordChanges",Private);
        var auto=view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");
        if(session==null||auto==null||refresh==null||changes==null)throw new InvalidOperationException("Existing live host/presentation seam unavailable");
        string selected=view.SelectedActor;bool oldAuto=auto.value;
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight/continuation-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));
        Directory.CreateDirectory(dir);running=true;auto.SetValueWithoutNotify(false);
        var rows=new List<object>();string status="STOPPED",reason="Command limit",error=null;object firstOutcome=null;var initial=session.Capture();var final=initial;
        void SaveReport()=>Write(Path.Combine(dir,"report.json"),new {status,reason,error,classification="API_ASSISTED_EXISTING_LIVE_SESSION_CONTINUATION",maxCommands,commandCount=rows.Count,
            scope="Exact admitted View commands plus the existing live host StepEnemy. No snapshot installation, native-field mutation, new gameplay command, owner-slot write or full-fight guarantee. Runtime is left at the reached state; auto-enemy preference is restored afterward.",
            before=State(initial),after=State(final),firstNonInProgress=firstOutcome,commands=rows,
            reflectionSeams=new[]{"Read CampfireAmbushView.session (never assign)","Invoke existing RecordChanges/Refresh after public live session.StepEnemy", "Read feedback label for a View refusal"},
            helperSHA256=Hash(File.ReadAllBytes(Path.Combine(Application.dataPath,"../AgentScripts/CampfireFreshFightContinuation.cs")))});
        try{
            File.WriteAllBytes(Path.Combine(dir,"before.ddsave"),Codec.Encode(initial));
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"before.png"));await Frames();
            var deadline=DateTime.UtcNow.AddSeconds(100);
            for(int index=0;index<maxCommands;index++){
                if(DateTime.UtcNow>deadline){reason="100-second wall-time bound";break;}
                if(!ReferenceEquals(session,typeof(CampfireAmbushView).GetField("session",Private).GetValue(view))){reason="Live session replaced externally";break;}
                var before=session.Capture();string state=session.BattleOutcome;
                if(state!="In progress"){
                    firstOutcome=new {label=state,state=State(before),alreadyPresent=index==0};
                    File.WriteAllBytes(Path.Combine(dir,"first-outcome.ddsave"),Codec.Encode(before));ScreenCapture.CaptureScreenshot(Path.Combine(dir,"first-outcome.png"));await Frames();
                    reason="First non-in-progress label (downed is not dead): "+state;break;
                }
                var selectionTimer=Stopwatch.StartNew();var command=ChooseParty(view,session,before);selectionTimer.Stop();
                CommandResult enemyResult=null;string method;double executionMilliseconds=0;double? refreshMilliseconds=null;
                if(command!=null){
                    if(!view.AvailableOptions.Contains(command)||command.ExpectedRevision!=before.Revision){reason="Current option changed before execution";break;}
                    method="View.Execute(current admitted option)";var timer=Stopwatch.StartNew();view.Execute(command);timer.Stop();executionMilliseconds=timer.Elapsed.TotalMilliseconds;
                }else{
                    method="Existing live session.StepEnemy";var timer=Stopwatch.StartNew();enemyResult=session.StepEnemy();timer.Stop();executionMilliseconds=timer.Elapsed.TotalMilliseconds;
                    var afterEnemy=session.Capture();
                    timer.Restart();
                    if(enemyResult?.Outcome==Outcome.Committed){changes.Invoke(view,new object[]{before,afterEnemy});refresh.Invoke(view,new object[]{false});
                        var receipt=afterEnemy.Receipts.LastOrDefault(r=>r.Revision>before.Revision);if(receipt!=null)command=CommandHistory.Read(receipt);}
                    else refresh.Invoke(view,new object[]{false});
                    timer.Stop();refreshMilliseconds=timer.Elapsed.TotalMilliseconds;
                }
                final=session.Capture();bool committed=command!=null&&final.Revision==before.Revision+1&&final.Receipts.Any(r=>r.Id==command.Id&&r.Revision==final.Revision);
                rows.Add(new {index,method,command=command==null?null:new {command.Id,kind=command.Kind.ToString(),command.Actor,command.Target,command.X,command.Y,command.ExpectedRevision},
                    receiptFingerprint=command==null?null:final.Receipts.SingleOrDefault(r=>r.Id==command.Id)?.Fingerprint,
                    outcome=committed?"Committed":enemyResult?.Outcome.ToString()??"No View commit",code=enemyResult?.Code,feedback=Feedback(view),
                    selectionAndOptionProjectionMilliseconds=selectionTimer.Elapsed.TotalMilliseconds,executionMilliseconds,refreshMilliseconds,
                    timingScope=command!=null&&method.StartsWith("View",StringComparison.Ordinal)?"View.Execute includes native submission, RecordChanges and Refresh; their internal portions are not separately instrumented. No CUA latency included.":"Public StepEnemy and existing RecordChanges/Refresh measured separately; no CUA latency included.",
                    before=State(before),after=State(final)});
                SaveReport();
                if(!committed){reason=enemyResult==null&&command==null?"No admitted command/progress":"Refusal or unexpected revision; see last row";break;}
                await Frames();
                string outcome=session.BattleOutcome;
                if(outcome!="In progress"){
                    final=session.Capture();firstOutcome=new {label=outcome,state=State(final),alreadyPresent=false};
                    File.WriteAllBytes(Path.Combine(dir,"first-outcome.ddsave"),Codec.Encode(final));ScreenCapture.CaptureScreenshot(Path.Combine(dir,"first-outcome.png"));await Frames();
                    reason="First non-in-progress label (downed is not dead): "+outcome;break;
                }
            }
        }catch(Exception ex){status="FAIL";reason="Exception";error=ex.ToString();}
        finally{
            try{
                final=session.Capture();File.WriteAllBytes(Path.Combine(dir,"after.ddsave"),Codec.Encode(final));
                ScreenCapture.CaptureScreenshot(Path.Combine(dir,"after.png"));await Frames();
                view.SelectActor(selected);SaveReport();
            }finally{auto.SetValueWithoutNotify(oldAuto);running=false;}
        }
        return dir+" | "+status+" | "+rows.Count+" attempted commands | "+reason;
    }
}
