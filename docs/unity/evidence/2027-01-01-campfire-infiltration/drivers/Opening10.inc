    static long stageRevision;
    const string Weapon="camp.party.thief.shortsword.1";
    static string Recipes(Snapshot s)=>string.Join(",",s.SourcePoison.Doses.Select(d=>d.RecipeId).OrderBy(x=>x));
    static double Seconds(Snapshot s)=>s.RuleClock.Numerator==0?0:(double)s.RuleClock.Numerator/s.RuleClock.Denominator;
    static void Fresh(CampfireSourceSession g){
        var s=g.Capture();
        Require(s.Revision==1&&s.RuleClock==default(RuleTime)&&s.Encounter==null&&s.SourceApproach.Phase==CampfireApproachPhase.Approach
            &&s.SourceApproach.PendingActivity==null&&s.SourcePoison.Active==null&&s.SourcePoison.Coatings.Count==0
            &&Recipes(s)=="poison.bloodleech,poison.crippler,poison.venombite","Unexpected initial phase, stock or clock");
        var c=CommandHistory.Read(s.Receipts.Single());
        Require(c.Actor==R.Thief&&c.Kind==CommandKind.BeginCampfireApproach,"Unexpected fresh entry");
        Require(!g.Options(R.Thief).Any(x=>x.Kind==CommandKind.BeginPoisonPreparation||x.Kind==CommandKind.BeginCampfireApproach),"Unexpected Watch/entry option");
    }
    static Command Shortest(CampfireSourceSession g,string actor){
        var c=g.Options(actor).Where(x=>x.Kind==CommandKind.AdvanceClock&&x.X>0&&x.Y>0)
            .OrderBy(x=>(double)x.X/x.Y).FirstOrDefault();
        Require(c!=null&&(double)c.X/c.Y<=6,"No legal short step r"+g.Capture().Revision+" "+actor);
        return c;
    }
    static void Finish(CampfireSourceSession g,string actor){
        for(int i=0;i<24;i++){
            var s=g.Capture();
            if(s.SourceApproach.PendingActivity==null&&s.WorldTraversals.Length==0)return;
            Submit(g,Shortest(g,actor));
        }
        throw new Exception("Activity or traversal failed to settle");
    }
    static void Stage(CampfireSourceSession g){
        Fresh(g);
        Command hide=g.Options(R.Thief).FirstOrDefault(x=>x.Kind==CommandKind.Hide);
        if(hide==null){
            Submit(g,Shortest(g,R.Thief));
            hide=g.Options(R.Thief).FirstOrDefault(x=>x.Kind==CommandKind.Hide);
        }
        Require(hide!=null,"No Hide after first available action");
        Submit(g,hide);
        Finish(g,R.Thief);
        var s=g.Capture();
        Require(s.SourceApproach.Activities.Any(a=>a.Command.Id==hide.Id&&a.Status==SourceApproachActivityStatus.Completed)&&Seconds(s)<=12,"No completed Hide within the initial two actions");
        stageRevision=s.Revision;
        Write($"Fresh Hide setup r{stageRevision} elapsed={Seconds(s):F3}s");
    }
    static void Stage(CampfireSourceSession game,string path){
        Stage(game);
        foreach(var row in File.ReadLines(path).Skip(1)){
            var f=row.Split('\t');
            if(f[1]!="BeginWorldStep")continue;
            var d=f[3].Split('.');int dx=int.Parse(d[d.Length-2]),dy=int.Parse(d[d.Length-1]);
            var move=game.Options(f[0]).FirstOrDefault(c=>c.Kind==CommandKind.BeginWorldStep&&c.Target==f[2]&&c.X==dx&&c.Y==dy);
            Require(move!=null,$"Missing legal step {f[0]} {dx},{dy} r{game.Capture().Revision}");
            Submit(game,move);Finish(game,f[0]);
        }
        var dose=game.Capture().SourcePoison.Doses.Single(d=>d.RecipeId=="poison.bloodleech");
        Command Coat()=>game.Options(R.Thief).FirstOrDefault(c=>c.Kind==CommandKind.ApplyPreparedPoison&&c.Target==Weapon&&c.PoisonApply.DoseId==dose.Id);
        if(Coat()==null)Submit(game,Shortest(game,R.Thief));
        Require(Coat()!=null,"Bloodleech unavailable in matching position");
        Submit(game,Coat());Finish(game,R.Thief);
        Require(game.Capture().SourcePoison.Coatings.Any(c=>c.DoseId==dose.Id&&c.WeaponId==Weapon&&c.Present),"Bloodleech did not coat sword");
    }
    static void Declare(CampfireSourceSession game){
        bool Known(Snapshot s)=>s.ObserverKnowledge.Any(x=>CampfireSourceScenario.Enemies.Contains(x.ObserverId)
            &&CampfireSourceScenario.Party.Contains(x.TargetId)&&x.CurrentLocationKnown);
        var before=game.Capture();
        Require(!Known(before)&&CampfireScoutedProfile.Staging(before)&&before.SourceApproach.Initiative==null,"Staging defender awareness unexpectedly released");
        Require(CampfireCoordination.BackstabPlan(before)?.Target==CampfireSourceScenario.Enemies[2],"Expected prepared Backstab against D03");
        Submit(game,Lead(game));
        var after=game.Capture();
        bool seen=Known(after);
        bool thiefSeen=after.ObserverKnowledge.Any(x=>CampfireSourceScenario.Enemies.Contains(x.ObserverId)&&x.TargetId==R.Thief&&x.CurrentLocationKnown);
        int surprised=after.SourceApproach.Entry.Actors.Count(x=>CampfireSourceScenario.Enemies.Contains(x.ActorId)&&x.Surprised);
        Write($"Infiltration exposure pre=False post={seen} thief={thiefSeen} surprised={surprised} r{before.Revision}->{after.Revision}");
        Require(seen&&after.SourceApproach.Initiative!=null&&!CampfireScoutedProfile.Staging(after),"Initiative failed to release defender awareness");
    }
    static long OpeningTrace(CampfireSourceSession game){
        var s=game.Capture();
        var lines=new List<string>{"revision\tactor\tkind\ttarget\tx\ty\tid"};
        foreach(var receipt in s.Receipts){
            var c=CommandHistory.Read(receipt);
            Require(c.Kind!=CommandKind.BeginPoisonPreparation&&c.Kind!=CommandKind.InterruptPoisonPreparation,"Legacy preparation in fresh profile");
            lines.Add($"{receipt.Revision}\t{c.Actor}\t{c.Kind}\t{c.Target}\t{c.X}\t{c.Y}\t{c.Id}");
        }
        Require(s.Encounter!=null&&s.SourcePoison.Coatings.Count==1&&s.SourcePoison.Coatings.Single().Present&&Seconds(s)<600,"Unexpected entry");
        File.WriteAllLines(Path.Combine(Folder,"formation.tsv"),lines);
        Write($"Opening r{s.Revision} elapsed={Seconds(s):F3}s sha256={Hash(game.Save())}");
        return s.Revision;
    }
