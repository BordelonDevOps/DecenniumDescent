    static string Sight(Snapshot state)=>string.Concat(CampfireSourceScenario.Enemies.Select(id=>CampfireTacticalWorld.CanDisplayActor(state,id)?"1":"0"));
    IEnumerator Exercise(){
        for(int i=0;i<800&&(v.InputBusy||v.Revision<1);i++)yield return null;
        Require(v.EncounterSeed==1&&v.Revision==1,"fresh infiltration seed");
        var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        var nav=UnityEngine.Object.FindFirstObjectByType<CampfirePointAndClick>();
        v.RelaySize(1600,900);world.RelaySize(1600,900);
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        for(int i=0;i<12;i++)yield return null;
        var injected=ForcedStale(world,nav);while(injected.MoveNext())yield return null;
        v.RelayRestart();for(int i=0;i<500&&(v.InputBusy||v.Revision!=1);i++)yield return null;
        using var trace=new StreamWriter(Path.Combine(Folder,"controls.tsv")){AutoFlush=true};
        trace.WriteLine("revision\tactor\tkind\ttarget\tpending\tprotective\tvisible\tthiefX\tthiefY\tthiefHp\tpaladinHp");
        long Hp(Snapshot s,string id)=>s.Lives.Single(l=>l.ActorId==id).Hp;
        bool At(Snapshot s,int y)=>s.Actors.Any(a=>a.Id==R.Thief&&a.X==8&&a.Y==y);
        bool Reaction(Snapshot s,string id)=>s.WorldIntervals.Single(i=>i.ActorId==id).ReactionAvailable;
        bool roundtrip(CampfireSourceSession game)=>new CampfireSourceSession(seed:1,saved:game.Save(),fullReplay:true).Save().SequenceEqual(game.Save());
        void Record(Snapshot prior,Snapshot state){
            var c=CommandHistory.Read(state.Receipts.Last());
            var t=state.Actors.Single(a=>a.Id==R.Thief);
            trace.WriteLine($"{state.Revision}\t{c.Actor}\t{c.Kind}\t{c.Target}\t{CampfireSourceSession.HasPendingResponse(state)}\t{state.SourceProtective?.Pending!=null}\t{Sight(state)}\t{t.X}\t{t.Y}\t{Hp(state,R.Thief)}\t{Hp(state,R.Paladin)}");
        }
        v.StateCommitted+=Record;
        Stage(v.RelayGame);v.ColdRender();v.SelectActor(R.Thief);
        for(int i=0;i<12;i++)yield return null;
        var old=Sight(v.Snapshot);
        Check(world.RelaySight()==old,"Initial six observer and rig visibility flags agree "+old);
        int leg=0;
        foreach(int x in new[]{4,2}){
            ++leg;long changes=0;int stale=0;
            var published=v.Revision;var oldAt=old;
            nav.MoveToCell(x,5);
            var limit=Now+60000;
            do{
                yield return null;
                if(v.Revision!=published){
                    published=v.Revision;
                    var current=Sight(v.Snapshot);
                    if(current!=oldAt){
                        changes++;
                        Write($"Visibility r{published} {oldAt}->{current} rigs={world.RelaySight()}");
                        oldAt=current;
                    }
                }
                if(Sight(v.Snapshot)!=world.RelaySight())stale++;
            }while((v.InputBusy||nav.Active)&&Now<limit);
            for(int i=0;i<100;i++)yield return null;
            var mask=Sight(v.Snapshot);var rig=world.RelaySight();
            bool gained=mask.Count(c=>c=='1')>old.Count(c=>c=='1');
            Check(!v.InputBusy&&!nav.Active&&v.Snapshot.Actors.Any(a=>a.Id==R.Thief&&a.X==x&&a.Y==5)
                &&v.Snapshot.Encounter==null&&mask==rig&&changes>0&&stale==0&&old!=mask&&gained==(leg==1),
                $"Leg {leg} visibility from {old} to {mask} rigs {rig} changed {changes} stale frames {stale}");
            old=mask;
        }
        Check(roundtrip(v.RelayGame),"Visibility route strict replay");
        var prepared=Departure(1);
        var setup=prepared.Save();
        File.WriteAllBytes(Path.Combine(Folder,"departure.ddsave"),setup);
        byte[] firstOffer=null;
        foreach(bool accept in new[]{true,false}){
            var game=accept?prepared:new CampfireSourceSession(seed:1,saved:setup,fullReplay:true);
            var before=game.Capture();
            Require(before.Revision==79&&At(before,6)&&SourceProtectiveRules.Available(before),"Expected departure r79");
            v.ObserveFresh(game);
            for(int i=0;i<25;i++)yield return null;
            var thief=world.RelayRoot(R.Thief);
            var anchor=CampfireTacticalWorld.Position(8,6);var goal=CampfireTacticalWorld.Position(8,5);
            var sent=nav.SubmittedSteps;
            var until=Now+18000;
            nav.MoveToCell(8,5);
            float peak=0;
            do{
                yield return null;
                peak=Math.Max(peak,Vector3.Distance(thief.position,anchor));
            }while((v.InputBusy||v.Revision<80)&&Now<until);
            for(int i=0;i<12;i++)yield return null;
            var hold=v.Snapshot;
            var movement=hold.TacticalMoves.Single(t=>t.Pending);
            Check(!v.InputBusy&&hold.Revision==80&&At(hold,6)&&movement.CostPaid==0&&movement.ResponseIndex==0
                &&movement.Reactors.Single()==CampfireSourceScenario.Enemies[0]&&CampfireSourceSession.HasAutomaticDecision(hold)
                &&nav.SubmittedSteps==sent+1&&peak<.002f,"Opportunity keeps Thief at origin, unspent move and one reactor. Drift "+peak);
            v.StepDwarfProbe();
            do{
                yield return null;
                peak=Math.Max(peak,Vector3.Distance(thief.position,anchor));
            }while((v.InputBusy||v.Revision<81)&&Now<until);
            for(int i=0;i<28;i++)yield return null;
            var pending=v.Snapshot;var offer=pending.SourceProtective?.Pending;
            var paused=pending.TacticalMoves.Single(t=>t.Id==movement.Id);
            var receipt=CommandHistory.Read(pending.Receipts.Last());
            Require(offer!=null&&receipt.Kind==CommandKind.RespondOpportunityAttack&&receipt.Combat.Choice,"Real opportunity must offer Interpose");
            Check(pending.Revision==81&&paused.Pending&&paused.CostPaid==0&&paused.ResponseIndex==1&&offer.Opportunity&&offer.Damage==5&&offer.Amount==3
                &&At(pending,6)&&Hp(pending,R.Thief)==Hp(before,R.Thief)&&Hp(pending,R.Paladin)==Hp(before,R.Paladin)
                &&!Reaction(pending,offer.AttackerId)&&Reaction(pending,R.Paladin)&&world.RelayPaidRevision!=81&&peak<.002f,
                $"D01 opportunity committed, no damage payment or early Thief motion under Interpose, drift {peak}");
            var bytes=game.Save();
            if(firstOffer==null){firstOffer=bytes;File.WriteAllBytes(Path.Combine(Folder,"pending.ddsave"),bytes);}
            Check(firstOffer.SequenceEqual(bytes)&&roundtrip(game),"Strict revalidated pending fork exactly matches accepted attack");
            v.CancelPlayerIntent();v.SelectActor(R.Thief);nav.MoveToCell(8,4);
            for(int i=0;i<18;i++)yield return null;
            var agree=v.RelayPanel.Q<Button>("interpose-accept");var refuse=v.RelayPanel.Q<Button>("interpose-decline");
            Check(!v.InputBusy&&bytes.SequenceEqual(game.Save())&&v.SelectedActor==R.Paladin&&Visible(agree)&&Visible(refuse)
                &&nav.SubmittedSteps==sent+1&&Vector3.Distance(thief.position,anchor)<.002f,"Pending Interpose resists cancellation, actor change and route");
            if(accept)Composite("pending",world);
            Press(accept?agree:refuse,true);
            double end=Now+16000;
            while((v.InputBusy||v.Revision==81||Vector3.Distance(thief.position,goal)>.0001f)&&Now<end)yield return null;
            for(int i=0;i<36;i++)yield return null;
            var settled=v.Snapshot;
            var step=settled.TacticalMoves.Single(t=>t.Id==movement.Id);
            var answer=settled.SourceProtective?.Last;
            var finalSwing=settled.MeleeAttacks.Single(x=>x.Id==offer.AttackId);
            var amount=accept?3:0;
            Check(answer!=null&&answer.Accepted==accept&&answer.Transferred==amount&&settled.SourceProtective.Pending==null&&settled.Revision==82
                &&!finalSwing.Pending&&finalSwing.Opportunity&&finalSwing.ResolvedRevision==82&&finalSwing.Damage.Total==5-amount
                &&Hp(settled,R.Thief)==Hp(before,R.Thief)-5+amount&&Hp(settled,R.Paladin)==Hp(before,R.Paladin)-amount
                &&Reaction(settled,R.Paladin)!=accept&&!Reaction(settled,offer.AttackerId),
                $"Interpose accept {accept} resolved once with transfer {amount}, Paladin {Hp(settled,R.Paladin)} Thief {Hp(settled,R.Thief)}");
            Check(!step.Pending&&step.CostPaid==5&&step.ResponseIndex==1&&step.ResolvedRevision==82&&At(settled,5)
                &&!v.InputBusy&&!nav.Active&&nav.SubmittedSteps==sent+1&&Vector3.Distance(thief.position,goal)<.0001f&&roundtrip(game),
                "Deferred step exactly once, settled and strict replay, accept "+accept);
            var label=accept?"accepted":"declined";
            File.WriteAllBytes(Path.Combine(Folder,label+".ddsave"),game.Save());
            Composite(label,world);
        }
        v.StateCommitted-=Record;
    }
