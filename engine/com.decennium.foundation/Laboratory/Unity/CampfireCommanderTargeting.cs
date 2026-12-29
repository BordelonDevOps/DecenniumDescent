#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        // The HUD keeps editing intent only. Each click must still match the current
        // native list, including the selected ally or exact set of volley targets.
        private long commanderRevision=-1;
        private string assessmentAlly;
        private Button fireVolley,reAimVolley;
        private readonly HashSet<string> volleyTargets=new HashSet<string>(StringComparer.Ordinal);
        private string[] volleyPreview=Array.Empty<string>();
        private bool ChoosingAssessment=>targetingKind==CommandKind.TacticalAssessment;
        private bool ChoosingSuppression=>targetingKind==CommandKind.SuppressionFire;
        private bool CommanderReady=>CanIssueWorldIntent&&commanderRevision==Revision&&selected==CampfireCommanderProfile.OwnerId;
        internal bool EditingVolley=>ChoosingSuppression&&VolleyX>=0;
        internal int VolleyX {get;private set;}=-1;
        internal int VolleyY {get;private set;}=-1;
        internal bool CommanderPicked(string actor)=>ChoosingAssessment&&actor==assessmentAlly
            ||ChoosingSuppression&&(EditingVolley?volleyTargets.Contains(actor):Array.IndexOf(volleyPreview,actor)>=0);

        private void BuildVolleyControls()
        {
            reAimVolley=AddButton(targetingPanel,"Re-aim",()=>{
                if(!EditingVolley||!CommanderReady)return;
                ResetVolley();
                feedback.text="";
                ClearAbilityAim();
                RefreshTargeting();
            },"suppression-reaim");
            reAimVolley.name="suppression-reaim";
            fireVolley=AddButton(targetingPanel,"Fire",()=>{
                var shot=SelectedVolley();
                if(shot!=null)ExecuteFromHud(shot);
            },"suppression-fire");
            fireVolley.name="suppression-fire";
            ResetVolley();
        }
        private void ResetVolley()
        {
            VolleyX=VolleyY=-1;
            volleyTargets.Clear();
            volleyPreview=Array.Empty<string>();
            fireVolley.style.display=reAimVolley.style.display=DisplayStyle.None;
        }
        private void ClearCommanderSelection()
        {
            bool restorePortraits=ChoosingAssessment;
            commanderRevision=-1;assessmentAlly=null;targetingKind=null;
            ResetVolley();
            if(panel==null)return;
            feedback.text="";
            if(restorePortraits)MarkTargetPortraits();
        }

        private Command AssessmentAim(string actor)
        {
            if(!CommanderReady||!ChoosingAssessment||string.IsNullOrEmpty(actor)||!PartyCanObserve(actor))return null;
            bool ally=CampfireSourceScenario.Party.Contains(actor);
            return options.FirstOrDefault(c=>c.Kind==CommandKind.TacticalAssessment&&c.ExpectedRevision==Revision&&c.Actor==selected
                &&(ally?c.Combat.WeaponId==actor:c.Combat.WeaponId==assessmentAlly&&c.Target==actor));
        }
        private void SelectAssessmentAlly(string actor)
        {
            if(AssessmentAim(actor)==null){feedback.text="Choose a marked companion other than the Soldier.";return;}
            assessmentAlly=actor;feedback.text="";
            ClearAbilityAim();
            RefreshTargeting();
        }

        private bool VolleyAt(Command c,int x,int y)=>c.Kind==CommandKind.SuppressionFire&&c.Actor==selected
            &&c.ExpectedRevision==Revision&&c.X==x&&c.Y==y;
        private Command PreviewVolley(int x,int y)
        {
            if(!CommanderReady)return null;
            // Prefer unreserved targets, then protect Backstab before an allied opener.
            string mark=CampfirePartyGuide.SoldierBackstabMark(presentation);
            string reserved=CampfirePartyGuide.SoldierOpeningMark(presentation);
            int score=int.MinValue;Command best=null;
            foreach(var c in options){
                if(!VolleyAt(c,x,y))continue;
                var ids=c.SuppressionFire.TargetIds;
                int value=ids.Length-(mark!=null&&ids.Contains(mark)?8:0)-(reserved!=null&&ids.Contains(reserved)?4:0);
                if(value<=score||!ids.All(PartyCanObserve))continue;
                score=value;best=c;
                if(score==3)break;
            }
            return best;
        }
        private bool VolleyTarget(string actor)=>CommanderReady&&CampfireSourceScenario.Enemies.Contains(actor)
            &&PartyCanObserve(actor)&&options.Any(c=>VolleyAt(c,VolleyX,VolleyY)&&c.SuppressionFire.TargetIds.Contains(actor));
        private Command SelectedVolley()=>!EditingVolley||!CommanderReady||volleyTargets.Count==0?null:
            options.FirstOrDefault(c=>VolleyAt(c,VolleyX,VolleyY)&&volleyTargets.SetEquals(c.SuppressionFire.TargetIds));
        private Command VolleyToggle(string actor)
        {
            if(!VolleyTarget(actor))return null;
            bool remove=volleyTargets.Contains(actor);
            if(remove&&volleyTargets.Count==1)return SelectedVolley(); // edit to empty, never a command
            int desired=volleyTargets.Count+(remove?-1:1);
            if(desired>3)return null;
            foreach(var c in options){
                if(!VolleyAt(c,VolleyX,VolleyY))continue;
                var ids=c.SuppressionFire.TargetIds;
                if(ids.Length==desired&&ids.All(id=>id==actor?!remove:volleyTargets.Contains(id)))return c;
            }
            return null;
        }
        private void EditVolley(Command offered)
        {
            if(!EditingVolley){
                VolleyX=offered.X;VolleyY=offered.Y;
                volleyTargets.UnionWith(offered.SuppressionFire.TargetIds);
            }else if(!volleyTargets.Remove(aimActor))volleyTargets.Add(aimActor);
            feedback.text="";
            ClearAbilityAim();
            RefreshTargeting();
        }
        private void RefreshCommanderSelection()
        {
            if(ChoosingAssessment){
                targetVariant=assessmentAlly??"";
                MarkTargetPortraits();
                return;
            }
            // The tactical guide cache uses the mode to distinguish the center
            // picker from the editor even when both display the same revision.
            targetVariant=EditingVolley?VolleyX+","+VolleyY:"";
            fireVolley.style.display=reAimVolley.style.display=EditingVolley?DisplayStyle.Flex:DisplayStyle.None;
            fireVolley.text="Fire   "+volleyTargets.Count+" / 3";
            fireVolley.SetEnabled(SelectedVolley()!=null);
        }
        private string CommanderHint(Command offered)
        {
            if(ChoosingAssessment){
                if(offered!=null)pointerCaption=CampfireSourceScenario.Party.Contains(aimActor)
                    ?"Choose "+Name(aimActor):"Assess "+Name(aimActor)+" for "+Name(assessmentAlly);
                return assessmentAlly==null?"Choose an ally or portrait first":Name(assessmentAlly)+"  +1 to hit\nClick a marked foe to assess";
            }
            string mark=CampfirePartyGuide.SoldierBackstabMark(presentation);
            string reserved=CampfirePartyGuide.SoldierOpeningMark(presentation);
            if(EditingVolley){
                if(offered!=null)pointerCaption=(volleyTargets.Contains(aimActor)?"Remove ":"Add ")+Name(aimActor)
                    +"\nDEX save · "+Protection(CampfireTacticalProfile.Cover(presentation,selected,aimActor));
                string picked=string.Join(", ",CampfireSourceScenario.Enemies.Where(volleyTargets.Contains).Select(id=>Name(id).Replace("Deep Dwarf ","#")));
                if(mark!=null&&volleyTargets.Contains(mark))return "Marked  "+picked+"\nFiring breaks Backstab";
                if(reserved!=null&&volleyTargets.Contains(reserved))return "Marked  "+picked+"\nRisks prepared +2";
                return (picked.Length==0?"Select 1–3 enemies":"Marked  "+picked)+"\nClick foes to adjust";
            }
            volleyPreview=offered?.SuppressionFire.TargetIds??Array.Empty<string>();
            if(offered!=null)pointerCaption="Place zone · "+volleyPreview.Length+" marked\nDEX save · Click to edit targets";
            if(mark!=null&&volleyPreview.Contains(mark))return "Firing breaks Backstab\nClick to edit targets";
            if(reserved!=null&&volleyPreview.Contains(reserved))return "Risks prepared +2\nClick to edit targets";
            return "Place a 15 ft square\nChoose up to 3 enemies";
        }

        private void RecordCommanderChanges(Snapshot before,Snapshot after)
        {
            if(!CampfireCommanderProfile.IsSelected(after)||before==null||after.Revision<=before.Revision)return;
            if(after.TacticalAssessments.Length>before.TacticalAssessments.Length){
                // Only the paid result owns the historical observation and armor category.
                var receipt=after.Receipts.LastOrDefault(x=>x.Revision==after.Revision);
                if(receipt==null)return;
                var result=session.ReadAssessment(CommandHistory.Read(receipt),after.Revision);
                if(result.Status!=TacticalAssessmentReadStatusV1.Available||result.CommitRevision!=after.Revision
                    ||!CampfireTacticalWorld.CanDisplayActor(after,result.Enemy)){
                    feedback.text="Tactical Assessment completed. Details unavailable.";
                    Log(feedback.text);return;
                }
                string observation=Name(result.Enemy)+" · "+result.ArmorCategory+" · "+Protection(result.SourceContext.Cover);
                string bonus=Name(result.Ally)+" gets +1 on their next attack against "+Name(result.Enemy);
                feedback.text=observation+"\n"+bonus;
                Log(Name(result.Ally)+" +1 vs "+Name(result.Enemy),"Tactical Assessment · "+observation+"\n"+bonus+" through the end of the Soldier’s next turn.");
            }
            if(after.SuppressionFireVolleys.Length<=before.SuppressionFireVolleys.Length)return;
            var volley=after.SuppressionFireVolleys.LastOrDefault(x=>x.Revision==after.Revision);
            if(volley==null)return;
            string roll=string.Join(" + ",volley.DamageDice);
            string headline="Suppression Fire · 1d6 rolled "+roll+" · DEX DC "+volley.SaveDc;
            var lines=new List<string>{headline+" · 3 bolts spent"};
            foreach(var target in volley.Targets){
                if(!CampfireTacticalWorld.CanDisplayActor(after,target.TargetActorId))continue;
                string save=target.SaveNatural==0?"automatic failure":"d20 "+target.SaveNatural
                    +" "+SignedRoll(target.SaveModifier)+" = "+target.SaveTotal;
                var cover=CampfireTacticalProfile.Cover(before,CampfireSourceRosterContent.Soldier,target.TargetActorId);
                lines.Add(Name(target.TargetActorId)+(cover==CombatCover.None?"":" · "+Protection(cover))+" · "+save+(target.SaveSucceeded?" saved · half":" failed · −10 ft Speed")
                    +" · "+target.AfterDefense+" piercing");
            }
            feedback.text=headline;
            string report=string.Join("\n",lines);
            RecordOpening(report);
            Log("Suppress · "+roll+" piercing · DC "+volley.SaveDc,report);
        }
    }
}
#endif
