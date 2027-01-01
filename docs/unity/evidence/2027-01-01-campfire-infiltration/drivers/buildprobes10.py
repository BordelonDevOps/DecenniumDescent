from pathlib import Path
r=Path(__file__).resolve().parent
def common(mode):
 s=(r/(mode+'Probe.cs.txt')).read_text()
 s=s[:s.index('    static void Stage(')]+(r/'Opening10.inc').read_text()+s[s.index('    public static void Formation('):]
 s=s.replace('v.Revision==0,"fresh seed"','v.Revision==1,"fresh infiltration seed"').replace('v.Revision!=0','v.Revision!=1')
 s=s.replace('v.Revision<0','v.Revision<1')
 return s
def write(mode,base,s):
 (r/(mode+'Probe.cs.txt')).write_text(s)
 (r/('run'+mode+'.ps1')).write_text((r/('run'+base+'.ps1')).read_text().replace(base+'Probe.cs.txt',mode+'Probe.cs.txt'))
p=common('Paid')
p=p.replace('v.Revision==22','v.Revision==stageRevision+16').replace('v.Revision==8','v.Revision==stageRevision+2').replace('v.Revision==10','v.Revision==stageRevision+4')
p=p.replace('pre==22&&v.Revision==24','pre==stageRevision+16&&v.Revision==stageRevision+18')
p=p.replace('Check(Hash(tactical.Save())=="6658B7552015324FC8A84FAD4E932E66709D1CAFD1BA6E8F4B310A59441F870C","r124 matches independent seed 1 opening");','''var openingRevision=OpeningTrace(tactical);
        var opening=tactical.Save();File.WriteAllBytes(Path.Combine(Folder,"opening.ddsave"),opening);
        Check(opening.SequenceEqual(new CampfireSourceSession(seed:1,saved:opening,fullReplay:true).Save()),"fresh opening strict roundtrip");''')
p=p.replace('tactical.Capture().Revision<142','tactical.Capture().Revision<openingRevision+18').replace('v.Revision==142','v.Revision==openingRevision+18')
p=p.replace('Submit(tactical,Lead(tactical));','Declare(tactical);')
write('Approach','Paid',p)
f=common('Fight')
f=f.replace('Check(Hash(opening)=="6658B7552015324FC8A84FAD4E932E66709D1CAFD1BA6E8F4B310A59441F870C","r124 fresh opening");','''var openingRevision=OpeningTrace(game);
        Check(CampfireCoordination.BackstabPlan(game.Capture())?.Target==CampfireSourceScenario.Enemies[2],"Backstab prepared against dwarf 03");
        bool struck=false;''')
f=f.replace('long eventRev=124','long eventRev=openingRevision').replace('snapshot.Revision-124','snapshot.Revision-openingRevision')
f=f.replace('new CampfireSourceSession(seed:1,bastion:true)','new CampfireSourceSession(seed:1,infiltration:true)').replace('receipt.Revision==124','receipt.Revision==openingRevision').replace('Independent replay reaches r124','Independent replay reaches exact opening')
f=f.replace('var c=CommandHistory.Read(after.Receipts.Last());','''var c=CommandHistory.Read(after.Receipts.Last());
            if(after.Encounter?.Round==1&&c.Actor==R.Thief&&c.Kind==CommandKind.AttackMeleeWeapon){
                var blade=after.MeleeAttacks.LastOrDefault(x=>x.AttackerId==R.Thief&&x.TargetId==CampfireSourceScenario.Enemies[2]);
                if(blade!=null){
                    bool sneak=blade.Damage.Provenance?.AppliedFeatureIds.Contains("thief.engine.sneak-attack")==true;
                    bool strike=SourceMeleeClassRules.ResolvedBackstab(before,after);
                    bool used=after.SourcePoison.AttackAttempts.Any(x=>x.AttackId==blade.Id&&x.DoseId==after.SourcePoison.Doses.Single(d=>d.RecipeId=="poison.bloodleech").Id);
                    Write($"Opening attack r{after.Revision} Backstab={strike} sneak={sneak} hit={blade.Attack.Hit} BloodleechAttempt={used}");
                    struck|=strike&&used;
                }
            }''')
f=f.replace('var snapshot=game.Capture();','''var snapshot=game.Capture();
        Check(struck,"Opening Backstab with Bloodleech attempt");''')
f=f.replace('Submit(game,Lead(game));\n        var opening=game.Save();','Declare(game);\n        var opening=game.Save();')
write('Assault','Fight',f)
if (r/'Arrival10.inc').exists():
 h=common('Hud')
 h=h[:h.index('        using var checks=')]+(r/'Arrival10.inc').read_text()+h[h.index('    Texture2D grabUI'):];h=h.replace('internal string HudFeedback','''internal bool RelayFocus;
        internal string PlaybackFacts=>$"focused={Application.isFocused} relayFocus={RelayFocus} playback={PreparationPlaybackActive} paused={preparationPaused} elapsed={preparationVisualElapsed:F3} menu={panel.ClassListContains("menu-open")}";
        internal bool IsFocusHeld=>!Application.isFocused&&!RelayFocus&&PreparationPlaybackActive&&!preparationPaused&&preparationVisualElapsed==0&&!panel.ClassListContains("menu-open");
        internal Button CancelPending=>preparationPlaybackCancel;
        internal bool SetupPending=>ChoosingPartySetup;
        internal bool RelayBlocked=>WatchDecision||ChoosingDoses;
        internal string HudFeedback''')
 write('Arrival','Hud',h)
