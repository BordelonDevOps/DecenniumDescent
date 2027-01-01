        var game=v.RelayGame;
        var genesis=game.Save();
        Button B(string name)=>v.RelayPanel.Q<Button>(name);
        bool Usable(Button b)=>Visible(b)&&b.enabledInHierarchy;
        void Tap(Button b,string what){
            Require(Usable(b),"Missing UI "+what);
            var pt=b.worldBound.center;
            var pick=b.panel.Pick(pt);
            Require(pick==b||b.Contains(pick),"Occluded "+what+" at "+pt+" picked "+pick?.name);
            Press(b,true);
            Write($"Pointer {what} r{v.Revision} busy={v.InputBusy}");
        }
        IEnumerator Wait(Func<bool> when,string what,int frames=5){
            var cap=Now+25000;
            while(!when()&&Now<cap)yield return null;
            if(!when())Info("Timeout "+what);
            Require(when(),what+" timed out");
            for(int i=0;i<frames;i++)yield return null;
        }
        IEnumerator Idle(string why){
            var w=Wait(()=>!v.InputBusy&&!nav.Active&&v.Snapshot.SourceApproach.PendingActivity==null&&v.Snapshot.WorldTraversals.Length==0,why);
            while(w.MoveNext())yield return null;
        }
        IEnumerator Reset(){
            v.RelayRestart();
            var w=Wait(()=>!v.InputBusy&&v.Revision==1&&!v.AutoPartyEnabled&&v.SelectedActor==R.Thief,"repeat",13);
            while(w.MoveNext())yield return null;
            game=v.RelayGame;Fresh(game);
            Require(game.Save().SequenceEqual(genesis),"Repeat encounter changed the initial bytes");
        }
        var key=InputSystem.AddDevice<Keyboard>();key.MakeCurrent();
        void Esc(bool down){
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            key.MakeCurrent();InputSystem.QueueStateEvent(key,down?new KeyboardState(Key.Escape):new KeyboardState());
            InputSystem.Update();InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
        }
        void Record(string label){
            var s=game.Capture();
            var history=string.Join(",",s.Receipts.Select(x=>CommandHistory.Read(x).Kind));
            var row=$"{label}\t{s.Revision}\t{Seconds(s):F4}\t{v.SelectedActor}\t{s.SourceApproach.Phase}\t{s.SourcePoison.Doses.Count}\t{s.SourcePoison.Coatings.Count}\t{history}\t{Hash(game.Save())}";
            File.AppendAllText(Path.Combine(Folder,"scenario.tsv"),row+"\n");
            Write($"Checkpoint {label} r{s.Revision} clock={Seconds(s):F4}s");
        }
        File.WriteAllText(Path.Combine(Folder,"scenario.tsv"),"case\trevision\tseconds\tactor\tphase\tdoses\tcoatings\tcommands\tsaveSha256\n");
        Fresh(game);Record("fresh");
        Check(v.SelectedActor==R.Thief&&v.CanIssueWorldIntent&&!v.AutoPartyEnabled&&!v.RelayBlocked,"Thief selected with world control and no forced choices");
        var watchWords=new[]{"Enter campsite","Enter the campsite","Prepare · 8h","8 hours","Poison Watch","Skip Watch"};
        var displayed=v.RelayPanel.Query<TextElement>().ToList().Where(t=>Visible(t)).Select(t=>t.text??"").ToList();
        Check(!displayed.Any(text=>watchWords.Any(w=>text.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0))&&!Visible(B("poison-begin"))&&!Visible(B("poison-skip")),"No legacy gate or Watch labels presented");
        Check(Usable(B("ability-Hide"))&&Usable(B("infiltrate-hide"))&&Usable(B("open-poisons")),"Hide tile, Wait + Hide shortcut and optional poisons active together");
        Check(new CampfireSourceSession(seed:1,saved:genesis,fullReplay:true).Save().SequenceEqual(genesis),"Strict fresh load without duplicate entry");
        Composite("arrival",world);
        for(int i=0;i<20;i++)yield return null;
        Check(genesis.SequenceEqual(game.Save()),"Opening waits for deliberate input without clock or automatic rolls");
        Tap(B("open-poisons"),"review starting kit");
        for(int i=0;i<8;i++)yield return null;
        var recipes=new[]{"poison.bloodleech","poison.crippler","poison.venombite"};
        Check(Usable(B("poison-keep"))&&recipes.All(id=>Visible(v.RelayPanel.Q("dose-name-"+id)))&&genesis.SequenceEqual(game.Save()),"Three visible doses without starting a Watch");
        Composite("poisons",world);
        Tap(B("poison-keep"),"keep doses");for(int i=0;i<6;i++)yield return null;
        Check(!v.RelayBlocked&&v.CanIssueWorldIntent&&genesis.SequenceEqual(game.Save()),"Keep doses neither spends nor blocks movement");
        var automatic=B("party-switch");
        Tap(automatic,"start Auto");yield return null;
        Check(v.AutoPartyEnabled||v.SetupPending,"Auto Party can be requested without a poison decision");
        Esc(true);yield return null;Esc(false);
        for(int i=0;i<10;i++)yield return null;
        Check(!v.AutoPartyEnabled&&!v.SetupPending&&genesis.SequenceEqual(game.Save()),"Immediate takeover returns quiet r1");
        var flow=Reset();while(flow.MoveNext())yield return null;
        var shortest=Shortest(game,R.Thief);
        Tap(B("infiltrate-hide"),"Wait + Hide then cancel");
        Check(v.InputBusy,"Legal wait issued before Hide");
        Esc(true);yield return null;Esc(false);
        flow=Idle("cancel pending Wait + Hide");while(flow.MoveNext())yield return null;
        var idle=Now+950;while(Now<idle)yield return null;
        var cancelled=game.Capture();
        Check(cancelled.Revision==2&&shortest.MatchesReceipt(cancelled.Receipts.Last())&&cancelled.ObservationHideResults.Length==0&&cancelled.SourceApproach.PendingActivity==null&&!v.InputBusy&&v.AvailableOptions.Any(c=>c.Kind==CommandKind.Hide),"Escape honours paid wait, drops queued Hide and offers legal Hide again");
        Record("cancel-wait");
        flow=Reset();while(flow.MoveNext())yield return null;
        Tap(B("ability-Hide"),"single Hide tile");
        flow=Wait(()=>!v.InputBusy&&v.Snapshot.SourceApproach.PendingActivity?.Command.Kind==CommandKind.Hide,"Hide pending",2);while(flow.MoveNext())yield return null;
        Check(Usable(v.CancelPending),"Explicit Cancel available for paid Hide");
        Tap(v.CancelPending,"interrupt Hide");
        flow=Idle("interrupt Hide");while(flow.MoveNext())yield return null;
        var interrupted=game.Capture();
        Check(interrupted.SourceApproach.Activities.Any(a=>a.Command.Kind==CommandKind.Hide&&a.Status==SourceApproachActivityStatus.Cancelled)
            &&interrupted.ObservationHideResults.Length==0&&interrupted.WorldIntervals.Single(i=>i.ActorId==R.Thief).ActionSpent,"Cancelled Hide retains action cost and grants no hidden result");
        Record("cancel-hide");
        foreach(string action in new[]{"ability-Hide","infiltrate-hide"}){
            flow=Reset();while(flow.MoveNext())yield return null;
            Tap(B(action),"one-click "+action);
            if(!v.RelayFocus){
                flow=Wait(()=>!v.InputBusy&&v.Snapshot.SourceApproach.PendingActivity?.Command.Kind==CommandKind.Hide,"unfocused Hide pending",2);while(flow.MoveNext())yield return null;
                var hold=Now+1550;while(Now<hold)yield return null;
                Write("Observed "+v.PlaybackFacts);
                Check(v.IsFocusHeld&&v.Revision==3,"Unfocused batch holds paid Hide for longer than the playback duration");
                v.RelayFocus=true;Write("Isolated editor focus override enabled");
            }
            flow=Wait(()=>!v.InputBusy&&v.Snapshot.SourceApproach.Activities.Any(a=>a.Command.Kind==CommandKind.Hide&&a.Status==SourceApproachActivityStatus.Completed),"complete "+action);
            while(flow.MoveNext())yield return null;
            var direct=new CampfireSourceSession(seed:1,infiltration:true);
            Submit(direct,direct.Options(R.Thief).Single(c=>c.Kind==CommandKind.BeginCampfireApproach));Stage(direct);
            Check(v.Revision==stageRevision&&game.Save().SequenceEqual(direct.Save())&&v.CanIssueWorldIntent&&Seconds(v.Snapshot)<=12,action+" equals shortest legal wait, Hide, paid completion exactly");
            Record("hide-"+action);
        }
        Composite("after-hide",world);
        var seenSuccess=false;var seenFailure=false;
        foreach(var seed in CampfireSourceSession.PlayerSeeds){
            var probe=new CampfireSourceSession(seed:seed,infiltration:true);
            Submit(probe,probe.Options(R.Thief).Single(c=>c.Kind==CommandKind.BeginCampfireApproach));Stage(probe);
            var answers=probe.Capture().ObservationHideResults;
            seenSuccess|=answers.Any(h=>h.HiddenEstablished);
            seenFailure|=answers.Any(h=>!h.HiddenEstablished);
            if(seenSuccess&&seenFailure)break;
        }
        Check(seenSuccess&&seenFailure,"Native initial Hide can succeed and fail on supported starts; no observer identities or rolls exported");
        var route=new List<Vector2Int>();
        Require(nav.TryPreviewRoute(4,5,null,route,out _)&&route.Count>0,"Sight route not available");
        nav.MoveToCell(4,5);
        flow=Wait(()=>!v.InputBusy&&!nav.Active&&v.Snapshot.WorldTraversals.Length==0,"approach sight",60);while(flow.MoveNext())yield return null;
        var moved=game.Capture();var body=moved.Actors.Single(a=>a.Id==R.Thief);
        var exposed=moved.SourceApproach.Awareness.Any(a=>a.ThreatId==R.Thief&&CampfireSourceScenario.Enemies.Contains(a.ObserverId));
        Check(body.X==4&&body.Y==5&&moved.Encounter==null&&CampfireScoutedProfile.Staging(moved),"Thief reached sight via paid route without forced initiative");
        Write($"Sight test exposed={exposed} steps={route.Count}");
        Record("moved");
        Composite("moved",world);
        IEnumerator PrepareCoat(string recipe){
            Tap(B("open-poisons"),recipe+" tray");
            for(int i=0;i<7;i++)yield return null;
            if(Usable(B("poison-wait"))){
                Tap(B("poison-wait"),"explicit wait");
                var w=Idle("wait for bonus action");while(w.MoveNext())yield return null;
                if(!v.RelayBlocked){Tap(B("open-poisons"),"reopen tray");for(int i=0;i<6;i++)yield return null;}
            }
            Require(recipes.All(id=>Usable(B("coat-"+id+"-"+Weapon))),"Missing poison recipe or held-weapon option");
            Tap(B("coat-"+recipe+"-"+Weapon),"coat "+recipe);
        }
        flow=Reset();while(flow.MoveNext())yield return null;
        flow=PrepareCoat(recipes[0]);while(flow.MoveNext())yield return null;
        flow=Wait(()=>!v.InputBusy&&v.Snapshot.SourceApproach.PendingActivity?.Command.Kind==CommandKind.ApplyPreparedPoison,"coat pending",2);while(flow.MoveNext())yield return null;
        Tap(v.CancelPending,"interrupt coating");
        flow=Idle("cancel coating");while(flow.MoveNext())yield return null;
        Check(game.Capture().SourcePoison.Coatings.Count==0&&game.Capture().SourcePoison.Doses.Count==3
            &&game.Capture().SourceApproach.Activities.Any(a=>a.Command.Kind==CommandKind.ApplyPreparedPoison&&a.Status==SourceApproachActivityStatus.Cancelled),"Interrupted coat leaves doses intact");
        Record("cancel-coating");
        foreach(string id in recipes){
            flow=Reset();while(flow.MoveNext())yield return null;
            flow=PrepareCoat(id);while(flow.MoveNext())yield return null;
            flow=Wait(()=>!v.InputBusy&&v.Snapshot.SourcePoison.Coatings.Any(c=>c.Present),"coat committed");while(flow.MoveNext())yield return null;
            var s=game.Capture();var c=s.SourcePoison.Coatings.Single();
            var dose=s.SourcePoison.Doses.Single(d=>d.Id==c.DoseId);
            double until=(double)c.ExpiresAt.Numerator/c.ExpiresAt.Denominator;
            Check(c.WeaponId==Weapon&&dose.RecipeId==id&&Math.Abs(until-Seconds(s)-60)<1e-5&&Seconds(s)<=12&&s.SourcePoison.Active==null,"Exactly one "+id+" on sword, 60s lifetime without a Watch");
            var bytes=game.Save();
            var branch=new CampfireSourceSession(seed:1,saved:bytes,fullReplay:true);
            Check(branch.Save().SequenceEqual(bytes),"Strict reload "+id);
            for(int n=0;n<24&&Seconds(branch.Capture())<until;n++)Submit(branch,Shortest(branch,R.Thief));
            var expired=branch.Capture();
            Check(Seconds(expired)>=until&&!expired.SourcePoison.Coatings.Single().Present&&!branch.Options(R.Thief).Any(x=>x.Kind==CommandKind.ApplyPreparedPoison&&x.PoisonApply.DoseId==c.DoseId)
                &&expired.SourcePoison.Doses.Count(d=>!expired.SourcePoison.Coatings.Any(k=>k.DoseId==d.Id))==2,"Expiry closes "+id+" without returning spent dose");
            Record("coated-"+id);
        }
        flow=Reset();while(flow.MoveNext())yield return null;
        Check(genesis.SequenceEqual(game.Save())&&!v.InputBusy,"Refresh restores only the new profile, zero clock and three fresh doses");
    }
