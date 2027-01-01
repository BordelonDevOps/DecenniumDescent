        for(int i=0;i<12;i++)yield return null;
        var mouse=InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();
        void rightClick(bool down){
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,down?new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right):new MouseState());
            InputSystem.Update();InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
        }
        foreach(string mode in new[]{"stale","early"}){
            if(mode=="early"){
                v.RelayRestart();
                for(int i=0;i<900&&(v.InputBusy||v.Revision!=1);i++)yield return null;
            }
            var g=v.RelayGame;Stage(g);v.ColdRender();v.SelectActor(R.Thief);
            for(int i=0;i<36;i++)yield return null;
            var root=world.RelayRoot(R.Thief);
            var lf=root.GetComponentsInChildren<Transform>(true).Single(z=>z.name=="Foot.L");
            var rf=root.GetComponentsInChildren<Transform>(true).Single(z=>z.name=="Foot.R");
            var before=g.Save();long first=v.Revision;var from=root.position;float yaw=root.eulerAngles.y;
            var l0=lf.position;var r0=rf.position;
            int start=Time.frameCount;
            var lines=new List<string>{"frame\tms\trev\tbusy\tactive\theld\tlift\tlDist\trDist\tdrift\tyaw\tqueued\tauto"};
            var party=v.RelayPanel.Q<Button>("party-switch");
            bool queued()=>party.text.Contains("Queued");
            int frames=0,stable=0;float drift=0,maxYaw=0,maxLift=0,lateLift=0,lateMove=0;double t=Now;
            void Sample(bool late=false){
                var a=lf.position;var b=rf.position;
                float lift=Mathf.Max(a.y-l0.y,b.y-r0.y),turn=Mathf.Abs(Mathf.DeltaAngle(yaw,root.eulerAngles.y)),error=Vector3.Distance(root.position,from);
                drift=Mathf.Max(drift,error);
                if(!GateRelease.IsSet){maxYaw=Mathf.Max(maxYaw,turn);maxLift=Mathf.Max(maxLift,lift);frames++;}
                if(late){lateLift=Mathf.Max(lateLift,Mathf.Max(Mathf.Abs(a.y-l0.y),Mathf.Abs(b.y-r0.y)));lateMove=Mathf.Max(lateMove,Mathf.Max(Vector3.Distance(a,l0),Vector3.Distance(b,r0)));stable++;}
                lines.Add($"{Time.frameCount-start}\t{Now-t:F4}\t{v.Revision}\t{v.InputBusy}\t{nav.Active}\t{!GateRelease.IsSet}\t{lift:F6}\t{Vector3.Distance(a,l0):F6}\t{Vector3.Distance(b,r0):F6}\t{error:F6}\t{turn:F4}\t{queued()}\t{v.AutoPartyEnabled}");
            }
            GateEntered.Reset();GateRelease.Reset();Reject=mode=="stale";Attempts=0;Result=null;Mode=true;
            var limit=Now+15000;
            nav.MoveToCell(1,7);
            while(!GateEntered.IsSet&&Now<limit){Sample();yield return null;}
            double pause=Now+350;
            while(Now<pause){Sample();yield return null;}
            Check(GateEntered.IsSet&&Attempts==1&&v.InputBusy&&nav.Active&&v.Revision==first&&g.Save().SequenceEqual(before),mode+" first BeginWorldStep held before submission, bytes unchanged");
            Check(frames>4&&maxLift>.01f&&drift<=.0001f&&maxYaw<=.001f,$"{mode} raised heel, fixed first pose origin: frames={frames} lift={maxLift:F6} yaw={maxYaw:F4} drift={drift:F6}");
            if(mode=="early"){
                Press(party);Sample();
                Check(queued(),"Auto queued while entering first step");
                rightClick(true);Sample();yield return null;rightClick(false);
                for(int j=0;j<4;j++){Sample();yield return null;}
                Check(!queued()&&!v.AutoPartyEnabled&&v.InputBusy&&v.Revision==first,"Right click withdraws queued Auto before any receipt");
            }
            GateRelease.Set();
            limit=Now+20000;
            while((v.InputBusy||nav.Active)&&Now<limit){Sample();yield return null;}
            double settleAt=Now+700;double end=settleAt+550;
            while(Now<end){Sample(Now>=settleAt);yield return null;}
            Mode=false;
            var state=g.Capture();var save=g.Save();
            File.WriteAllLines(Path.Combine(Folder,mode+".tsv"),lines);File.WriteAllBytes(Path.Combine(Folder,mode+".ddsave"),save);
            Write($"{mode} result {Result?.Outcome} {Result?.Code} status={nav.Status} r{state.Revision} calls={Attempts} stable={stable} drift={drift:F7} late lift={lateLift:F6} late distance={lateMove:F6} hash={Hash(save)}");
            Check(!queued()&&!v.AutoPartyEnabled&&!v.InputBusy&&!nav.Active&&drift<=.0001f&&Attempts==1&&stable>4,mode+" no duplicate, no late motion or activation");
            if(mode=="stale"){
                Check(Result!=null&&Result.Outcome!=Outcome.Committed&&v.Revision==first&&state.Revision==first&&before.SequenceEqual(save),"Stale revision rejected by real session, exact pre-move bytes");
                Check(lateMove<=.002f&&lateLift<=.002f,$"Both rejected-step ankles recover and stay settled: error={lateMove:F6}");
            }else{
                Check(Result!=null&&Result.Outcome==Outcome.Committed&&state.Revision==first+1&&v.Revision==first+1&&state.WorldTraversals.Length==1&&CommandHistory.Read(state.Receipts.Last()).Kind==CommandKind.BeginWorldStep,"One accepted start receipt after cancellation, no implicit AdvanceClock");
            }
            Check(save.SequenceEqual(new CampfireSourceSession(seed:1,saved:save,fullReplay:true).Save()),mode+" strict replay");
        }
    }
    static readonly System.Threading.ManualResetEventSlim GateEntered=new System.Threading.ManualResetEventSlim(false);
    static readonly System.Threading.ManualResetEventSlim GateRelease=new System.Threading.ManualResetEventSlim(false);
    static volatile bool Mode,Reject;
    static int Attempts;
    static volatile CommandResult Result;
    public static CommandResult SubmitFirst(CampfireSourceSession owner,Command c){
        if(!Mode||c.Kind!=CommandKind.BeginWorldStep)return owner.SubmitPlayer(c);
        if(System.Threading.Interlocked.Increment(ref Attempts)==1){
            GateEntered.Set();
            if(!GateRelease.Wait(25000))throw new TimeoutException("Probe was not released.");
            if(Reject)c=new Command(c.Id,c.Actor,c.ExpectedRevision-1,c.Kind,c.Target,c.X,c.Y);
        }
        Result=owner.SubmitPlayer(c);
        return Result;
    }
}
#endif
