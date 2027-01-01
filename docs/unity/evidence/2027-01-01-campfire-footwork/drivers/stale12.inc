    public static volatile bool StaleControl;
    public static System.Threading.ManualResetEventSlim release=new System.Threading.ManualResetEventSlim(false);
    public static int Injections;
    public static void BeforeWarm(){
        if(StaleControl&&!release.Wait(9000))throw new TimeoutException("No paid movement within hold");
    }
    IEnumerator ForcedStale(CampfireTacticalWorld world,CampfirePointAndClick nav){
        v.RelayRestart();
        for(int i=0;i<500&&(v.InputBusy||v.Revision!=1);i++)yield return null;
        var game=v.RelayGame;
        // Exercise real quick-bar re-use with genuine session snapshots.
        Button Ability(CommandKind kind)=>v.RelayPanel.Q<Button>("ability-"+kind);
        string[] Badges(CommandKind kind,string css)=>Ability(kind).Query<Label>(className:css).ToList().Select(l=>l.text).ToArray();
        Label Ammo()=>Ability(CommandKind.ApplyPreparedPoison).Q<Label>(className:"ability-ammo");
        var empty=new CampfireSourceSession(seed:1,infiltration:true);
        Submit(empty,empty.Options(R.Thief).Single(c=>c.Kind==CommandKind.BeginCampfireApproach));
        v.SelectActor(R.Thief);
        for(int i=0;i<12;i++)yield return null;
        var poison=Ability(CommandKind.ApplyPreparedPoison);
        var dose=Ammo();
        Check(Visible(poison)&&Visible(dose)&&dose.text=="3"&&!Badges(CommandKind.PrepareBackstab,"ability-ammo").Contains("SET"),"Initial three doses and no Backstab SET");
        Formation(game,Arg("-trialInput"));
        v.ColdRender();
        for(int i=0;i<10;i++)yield return null;
        var set=Ability(CommandKind.PrepareBackstab).Q<Label>(className:"ability-ammo");
        bool retained=typeof(UI).GetMethod("BadgeAt",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!=null;
        var currentTile=Ability(CommandKind.ApplyPreparedPoison);var restoredDose=Ammo();
        bool kept=ReferenceEquals(currentTile,poison);
        Write("Badge slot retention present="+retained+" initialTileRetained="+kept+" initialDoseRetained="+ReferenceEquals(dose,restoredDose));
        v.ColdRender();
        for(int i=0;i<4;i++)yield return null;
        Check(ReferenceEquals(currentTile,Ability(CommandKind.ApplyPreparedPoison))
            &&(!retained||ReferenceEquals(restoredDose,Ammo())&&ReferenceEquals(set,Ability(CommandKind.PrepareBackstab).Q<Label>(className:"ability-ammo"))),
            "Same-state refresh reuses button and supported badge slots");
        set=Ability(CommandKind.PrepareBackstab).Q<Label>(className:"ability-ammo");
        Check(v.Revision==121&&v.SelectedActor==R.Thief
            &&(!retained||!kept||ReferenceEquals(dose,Ammo()))&&Visible(Ammo())&&Ammo().text=="2"&&Visible(set)&&set.text=="SET","Thief quick tile refresh shows two doses and a prepared Backstab");
        v.ObserveFresh(empty);
        for(int i=0;i<10;i++)yield return null;
        Check(v.Revision==1&&(!retained||!ReferenceEquals(currentTile,Ability(CommandKind.ApplyPreparedPoison))||ReferenceEquals(restoredDose,Ammo()))
            &&Visible(Ammo())&&Ammo().text=="3"&&set?.panel==null&&!Badges(CommandKind.PrepareBackstab,"ability-ammo").Contains("SET"),"Fresh Thief removes spent SET and restores three doses");
        v.ObserveFresh(game);v.SelectActor(R.Soldier);
        for(int i=0;i<10;i++)yield return null;
        var watch=Ability(CommandKind.PrepareOverwatch);
        var watchSet=watch.Query<Label>(className:"ability-state").ToList().SingleOrDefault(x=>x.text=="SET");
        Check(Visible(watch)&&Badges(CommandKind.PrepareOverwatch,"ability-state").Count(x=>x=="SET")==1,"Soldier shows one planned Overwatch SET");
        v.ObserveFresh(empty,R.Soldier);
        for(int i=0;i<10;i++)yield return null;
        Check(Visible(Ability(CommandKind.PrepareOverwatch))&&!Badges(CommandKind.PrepareOverwatch,"ability-state").Contains("SET")&&watchSet?.panel==null,"Fresh Soldier no longer shows Overwatch SET or previous badge");
        v.ObserveFresh(game);
        Declare(game);
        while(game.Capture().Revision<140)Submit(game,Pick(game,game.Capture(),out _));
        v.ColdRender();
        for(int i=0;i<12;i++)yield return null;
        var ordinary=Find("Ordinary weapon damage");
        Require(ordinary!=null,"Need r140 damage response");Press(ordinary);
        while(v.InputBusy)yield return null;
        var until=Now+1350;
        while(Now<until)yield return null;
        Require(v.Revision==141&&v.Snapshot.Encounter.CurrentActor==R.Paladin,"Expected Paladin before controlled tactical step");
        var start=CampfireTacticalWorld.Position(7,7);var end=CampfireTacticalWorld.Position(7,8);
        var root=world.RelayRoot(R.Paladin);
        float length=0;int events=0;
        void Dispatch(Snapshot prior,Snapshot state)=>events++;
        v.StateCommitted+=Dispatch;
        var sent=nav.SubmittedSteps;
        StaleControl=true;release.Reset();Injections=0;
        nav.MoveToCell(7,8);until=Now+14500;
        using var trace=new StreamWriter(Path.Combine(Folder,"stale.tsv")){AutoFlush=true};
        trace.WriteLine("frame\trevision\tpaid\tx\tz\tdistance\tinjections");
        var prev=start;int settled=0;
        bool pre=false;
        while(Now<until&&settled<25){
            var position=root.position;
            if(Injections>0&&v.Revision==141&&world.RelayPaidRevision==142)pre=true;
            length+=Vector3.Distance(prev,position);prev=position;
            trace.WriteLine($"{Time.frameCount}\t{v.Revision}\t{world.RelayPaidRevision}\t{position.x:F5}\t{position.z:F5}\t{length:F6}\t{Injections}");
            if(!v.InputBusy&&!nav.Active&&v.Revision==142&&Vector3.Distance(root.position,end)<.0001f)settled++;else settled=0;
            yield return null;
        }
        StaleControl=false;release.Set();
        v.StateCommitted-=Dispatch;
        int n=(int)(nav.SubmittedSteps-sent);
        var exact=Vector3.Distance(start,end);
        Write($"Forced stale sync r141 for r142 n={Injections} paidBeforeHud={pre} dispatch={events} steps={n} endFrames={settled} length={length:F5} expected={exact:F5} ");
        Check(Injections==1&&events==1&&n==1&&settled==25,"One stale synchronization, one HUD publication and exact endpoint");
        Check(Mathf.Abs(length-exact)<.001f,"Controlled stale sync advances exactly one paid edge");
        File.WriteAllBytes(Path.Combine(Folder,"stale.ddsave"),game.Save());
    }
