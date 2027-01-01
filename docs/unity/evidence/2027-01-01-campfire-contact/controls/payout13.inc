        for(int i=0;i<12;i++)yield return null;
        byte[] common=null;
        foreach(string branch in new[]{"after","before"}){
            if(branch=="before"){
                v.RelayRestart();
                for(int i=0;i<900&&(v.InputBusy||v.Revision!=1);i++)yield return null;
            }
            var game=v.RelayGame;Formation(game,Arg("-trialInput"));Declare(game);
            foreach(var line in File.ReadLines(Path.Combine(Folder,"..","prefix13.tsv")).Skip(1)){
                var f=line.Split('\t');var actor=f[1];var kind=f[2];var id=f[3];
                var c=CampfireSourceSession.HasAutomaticDecision(game.Capture())?null:game.Options(actor).Single(x=>x.Id==id&&x.Kind.ToString()==kind);
                Submit(game,c);
                var s=game.Capture();
                var receipt=CommandHistory.Read(s.Receipts.Last());
                Require(s.Revision.ToString()==f[0]&&receipt.Kind.ToString()==kind&&receipt.Actor==actor&&receipt.Id==id,"Fresh prefix divergence "+line);
            }
            var initial=game.Capture();
            Require(initial.Revision==150&&initial.Encounter.CurrentActor==R.Cleric,"Fresh prefix must reach Cleric action");
            v.ColdRender();v.SelectActor(R.Cleric);
            for(int i=0;i<40;i++)yield return null;
            var sw=v.RelayPanel.Q<Button>("party-switch");var mover=world.RelayRoot(R.Cleric);
            var origin=CampfireTacticalWorld.Position(8,5);var goal=CampfireTacticalWorld.Position(7,5);
            Require(Vector3.Distance(mover.position,origin)<.0001f,"Cleric settled at paid origin");
            int observed=0;
            void Published(Snapshot b,Snapshot a){observed++;}
            v.StateCommitted+=Published;
            var rows=new List<string>{"frame\tms\tbusy\tauto\trev\tpaid\tbefore\tissued\tunlock\tx\tz\ttravel\tcommits"};
            Vector3 old=origin;float total=0,drift=0;double begin=Now;int first=Time.frameCount;
            int paidSignals=0;long seen=world.RelayPaidRevision;bool stopped=false;
            Before.Reset();Warm.Reset();Grant.Reset();Release.Reset();Calls=0;
            void Sample(){
                var at=mover.position;total+=Vector3.Distance(at,old);old=at;
                if(!Grant.IsSet)drift=Math.Max(drift,Vector3.Distance(at,origin));
                if(world.RelayPaidRevision!=seen){seen=world.RelayPaidRevision;if(seen==151)paidSignals++;}
                rows.Add($"{Time.frameCount-first}\t{Now-begin:F4}\t{v.InputBusy}\t{v.AutoPartyEnabled}\t{v.Revision}\t{seen}\t{Before.IsSet}\t{Warm.IsSet}\t{Release.IsSet}\t{at.x:F6}\t{at.z:F6}\t{total:F6}\t{observed}");
            }
            Press(sw);Check(v.AutoPartyEnabled,branch+" Auto enabled");
            double until=Now+7000;
            while(!Before.IsSet&&Now<until){Sample();yield return null;}
            Sample();
            Require(Before.IsSet&&v.InputBusy&&v.Revision==150,"Real automatic step at r151 required");
            Check(drift<=.0001&&total<=.0001&&observed==0,branch+" no movement before paid payload");
            if(branch=="before"){Press(sw);stopped=true;}
            Grant.Set();
            until=Now+7000;
            while(!Warm.IsSet&&Now<until){Sample();yield return null;}
            Require(Warm.IsSet,"Expected handoff before warming");
            until=Now+1200;
            while(Now<until){
                Sample();
                if(branch=="after"&&!stopped&&total>.1){Press(sw);stopped=true;}
                yield return null;
            }
            Check(stopped&&!v.AutoPartyEnabled&&v.InputBusy&&v.Revision==150&&observed==0,branch+" stop preserves old presentation through gate");
            Check(branch=="after"?paidSignals==1&&Math.Abs(total-2.15)<.001&&Vector3.Distance(old,goal)<.001:paidSignals==0&&total<.0001,
             $"{branch} paid handoff control signals={paidSignals} length={total:F6}");
            Release.Set();
            until=Now+8000;
            while((v.InputBusy||Vector3.Distance(old,goal)>.0001)&&Now<until){Sample();yield return null;}
            until=Now+600;
            while(Now<until){Sample();yield return null;}
            v.StateCommitted-=Published;
            var end=game.Capture();
            var save=game.Save();var last=CommandHistory.Read(end.Receipts.Last());
            File.WriteAllLines(Path.Combine(Folder,branch+".tsv"),rows);File.WriteAllBytes(Path.Combine(Folder,branch+".ddsave"),save);
            Check(end.Revision==151&&observed==1&&Calls==1&&last.Kind==CommandKind.TacticalStep&&last.Actor==R.Cleric&&!v.AutoPartyEnabled&&!v.InputBusy&&Math.Abs(total-2.15)<.001&&Vector3.Distance(old,goal)<.0001,
              $"{branch} current paid action settled once. r{end.Revision} signals={paidSignals} callbacks={observed} length={total:F6} hash={Hash(save)}");
            Check(save.SequenceEqual(new CampfireSourceSession(seed:1,saved:save,fullReplay:true).Save()),branch+" full replay bytes");
            if(common==null)common=save;else Check(common.SequenceEqual(save),"Identical timing branch saves");
        }
    }
    static readonly System.Threading.ManualResetEventSlim Before=new System.Threading.ManualResetEventSlim(false);
    static readonly System.Threading.ManualResetEventSlim Warm=new System.Threading.ManualResetEventSlim(false);
    static readonly System.Threading.ManualResetEventSlim Grant=new System.Threading.ManualResetEventSlim(false);
    static readonly System.Threading.ManualResetEventSlim Release=new System.Threading.ManualResetEventSlim(false);
    static int Calls;
    public static void BeforeHandoff(){
        System.Threading.Interlocked.Increment(ref Calls);
        Before.Set();
        if(!Grant.Wait(25000))throw new TimeoutException("Stopped before publication payment slot.");
    }
    public static void AfterHandoff(){
        Warm.Set();
        if(!Release.Wait(25000))throw new TimeoutException("Stopped before option warm.");
    }
}
