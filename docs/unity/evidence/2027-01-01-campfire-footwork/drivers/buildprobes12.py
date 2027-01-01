from pathlib import Path
import difflib,hashlib
r=Path(__file__).resolve().parent
def write(source,name,d):
 old=(r/(source+'Probe.cs.txt')).read_text()
 assert old==(r/(('k2fight'if source=='Assault' else'k2'))/(source+'Probe.cs.txt')).read_text()
 assert d!=old
 (r/(name+'Probe.cs.txt')).write_text(d)
 (r/(name+'.patch.txt')).write_text(''.join(difflib.unified_diff(old.splitlines(True),d.splitlines(True),fromfile=source+'Probe.cs.txt',tofile=name+'Probe.cs.txt')))
 (r/('run'+name+'.ps1')).write_text((r/('run'+source+'.ps1')).read_text().replace(source+'Probe.cs.txt',name+'Probe.cs.txt'))
def replace(x,a,b):
 assert x.count(a)==1,a
 return x.replace(a,b)
route=(r/'k2'/'ApproachProbe.cs.txt').read_text()
route=replace(route,'        while(Now<capPhoto&&(v.InputBusy||nav.Active)){world.RelayClose(R.Thief);yield return null;}',"""        // Photographs only. Separate replay after the last tactical measurement.
        var corner=CampfireTacticalWorld.Position(1,3);
        var offset=new float[]{-.55f,-.10f,.06f,.48f};
        int still=0;
        while(Now<capPhoto&&(v.InputBusy||nav.Active)){
            world.RelayClose(R.Thief);
            var pt=again.position;
            var relative=(pt.z-corner.z)-(pt.x-corner.x);
            if(still<offset.Length&&relative>=offset[still]){
                Composite("thief-turn-"+(++still),world);
                Write($"Turn photo {still} pose={again.eulerAngles.y:F2} pos={pt} offset={relative:F3}");
            }
            yield return null;
        }
        Require(still==4,"Photo turn incomplete");""")
write('Approach','Step',route)
fight=(r/'k2fight'/'AssaultProbe.cs.txt').read_text()
fight=replace(fight,'        Check(struck,"Opening Backstab with Bloodleech attempt");','        Check(!struck,"Seed 1 did not resolve a successful first-round Backstab with Bloodleech");')
fight=replace(fight,'            Submit(repeat,receipt.Principal=="camp.enemies"?null:c);',"""            // Only validate this outcome in the untimed independent replay.
            var pre=receipt.Revision==124?repeat.Capture():null;
            if(pre!=null){
                Check(c.Actor==R.Thief&&c.Kind==CommandKind.AttackMeleeWeapon&&c.Target==CampfireSourceScenario.Enemies[2]
                    &&pre.RandomState==2657092299u&&CampfireCoordination.IsPlannedStrike(pre,c),
                    "Seed 1 r124 Thief attack matches prepared Backstab including weapon, target and starting RNG");
            }
            Submit(repeat,receipt.Principal=="camp.enemies"?null:c);
            if(pre!=null){
                var after=repeat.Capture();
                var hit=after.MeleeAttacks.Single(x=>x.Revision==124&&x.AttackerId==R.Thief&&x.TargetId==c.Target);
                var used=after.SourcePoison.AttackAttempts.Single(x=>x.AttackId==hit.Id);
                bool sneak=hit.Damage?.Provenance?.AppliedFeatureIds.Contains("thief.engine.sneak-attack")==true;
                Check(!hit.Attack.Hit&&!sneak&&!SourceMeleeClassRules.ResolvedBackstab(pre,after)&&after.RandomState==3031976842u
                    &&used.AttemptsBefore==2&&!used.Hit&&used.Status==SourcePoisonAttemptStatus.Missed
                    &&after.SourcePoison.Doses.Single(x=>x.Id==used.DoseId).RecipeId=="poison.bloodleech",
                    "Seed 1 r124 D03 missed, no Sneak Attack damage, Bloodleech attempt consumed and expected final RNG");
            }""")
write('Assault','Clash',fight)

