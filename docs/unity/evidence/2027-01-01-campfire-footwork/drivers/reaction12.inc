    // Same legal departure as CampfireInterposeOpportunityCases, on the infiltration profile.
    static CampfireSourceSession Departure(uint seed){
        var policy=CampfireSourceScenario.CreateInfiltrationPolicy(seed);
        var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
        Authority Grant(string actor,CommandKind kind)=>kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
            :CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
        Command Find(string actor,CommandKind kind,Func<Command,bool> match=null){
            var grant=Grant(actor,kind);
            return policy.DiscoverCommands(sim.Capture(),grant,actor)
                .FirstOrDefault(c=>c.Kind==kind&&(match==null||match(c))&&sim.QueryCommand(grant,c).Admissible);
        }
        void Play(string id,CommandKind k,Func<Command,bool> match=null){
            var c=Find(id,k,match);
            Require(c!=null,"Missing "+k+" "+id+" r"+sim.Capture().Revision);
            var result=sim.Execute(Grant(id,k),c);
            Require(result.Outcome==Outcome.Committed,"Rejected "+k+" "+result.Code);
        }
        void Walk(string actor,string route){
            foreach(char ch in route){
                int x=ch=='E'?1:ch=='W'?-1:0,y=ch=='N'?1:0;
                Play(actor,CommandKind.BeginWorldStep,c=>c.X==x&&c.Y==y&&c.Target=="walk");
                while(sim.Capture().WorldTraversals.Length!=0)Play(actor,CommandKind.AdvanceClock);
            }
        }
        Play(R.Thief,CommandKind.BeginCampfireApproach);
        Walk(R.Thief,"EEEEENNNNW");
        Walk(R.Paladin,"WNNEEEEEEENNWW");
        Play(R.Thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon&&c.CampfireOpening.Intent.Target=="");
        Play(R.Thief,CommandKind.DiscardCampfireOpening);
        for(int i=0;i<=10;i++){
            var actor=sim.Capture().Encounter.CurrentActor;
            if(actor==R.Paladin)Play(actor,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0);
            if(Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded)!=null)
                Play(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
            if(actor==R.Paladin)Play(actor,CommandKind.UseProtectiveStance);
            if(i<10)Play(actor,CommandKind.EndRegularTurn);
        }
        var s=sim.Capture();
        Require(s.Encounter.CurrentActor==R.Thief&&SourceProtectiveRules.Available(s),"Expected protected Thief at r"+s.Revision);
        var bytes=new SnapshotCodec().Encode(s);
        var game=new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true);
        Require(game.Save().SequenceEqual(bytes),"Departure strict bytes");
        return game;
    }