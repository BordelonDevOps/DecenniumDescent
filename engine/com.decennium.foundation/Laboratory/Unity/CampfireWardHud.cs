#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private static string StrainText(CastingStrainRecord strain)
            =>"Dissonance "+strain.Dissonance+" · Refrain "+strain.Refrain;

        private string WardCost(CommandKind kind)
        {
            if(kind==CommandKind.EndSanctuary)return "Free · End concentration";
            bool ranked=kind==CommandKind.CastShield||kind==CommandKind.CastSanctuary;
            var strain=presentation.SourceWard?.Strain;
            if(ranked&&strain!=null){
                var facts=CharacterRuleFacts.ForActor(presentation,CampfireSourceRosterContent.Cleric);
                if(strain.RankedBlocked(facts.ProficiencyBonus,facts.AbilityModifier(CharacterAbility.Wisdom)))
                    return "Ranked spell blocked · Dissonance "+strain.Dissonance;
            }
            int rp=TestOnlySharedWorldPolicy.WardCost(presentation,kind);
            string timing=kind==CommandKind.CastShield?"Reaction":"Action";
            return timing+" · "+rp+" RP · 30 ft"+(kind==CommandKind.CastSanctuary?" · Concentration":"");
        }

        private void ShowWardTooltip(CommandKind kind,CampfireActionCard card)
        {
            tooltipTarget.text=WardCost(kind);
            if(kind==CommandKind.EndSanctuary){
                if(card?.Available==true)tooltipChoices.text="Click to dismiss Sanctuary.";
                return;
            }
            if(kind==CommandKind.CastShield){
                if(card?.Available==true)tooltipChoices.text="Respond when an attack is declared.";
                return;
            }
            if(card?.Available!=true)return;
            tooltipChoices.text="Click a marked character or portrait.";
            if(kind==CommandKind.CastSanctuary&&presentation.SourceChant?.Active==true)
                tooltipChoices.text="Casting ends Sacred Chant. Choose a marked ally or portrait.";
        }

        private static string WardStatus(Snapshot s,string actor)
        {
            var state=s.SourceWard;
            if(state==null||string.IsNullOrEmpty(actor))return "";
            string armor=state.ShieldTarget==actor?"Shield spell":"";
            if(state.WardTarget==actor)armor+=(armor.Length>0?" · ":"")+"Arcane Ward";
            if(state.SanctuaryTarget==actor)armor+=(armor.Length>0?" · ":"")+"Sanctuary";
            return armor;
        }
        private void MarkWardPortrait(Button card,Snapshot s,string id)
        {
            string wards=WardStatus(s,id);
            var prior=card.Q<Label>(className:"party-ward");
            if(wards.Length==0){prior?.RemoveFromHierarchy();return;}
            portraitInfo[id]+="\n"+wards;
            card.tooltip=portraitInfo[id];
            string badge=s.SourceWard.ShieldTarget==id?"Shield":s.SourceWard.WardTarget==id?"Ward":"";
            if(s.SourceWard.SanctuaryTarget==id)badge+=(badge.Length>0?" · ":"")+"Sanct.";
            var label=prior??Text(card,"","party-ward");
            label.text=badge;
            label.pickingMode=PickingMode.Ignore;
        }

        private void ShieldChoices(Snapshot s)
        {
            var offer=s.SourceWard;
            string source=DisplayTurnActor(s,offer.PendingAttacker);
            var patient=s.Lives.Single(l=>l.ActorId==offer.PendingTarget);
            var quote=CampfirePartyGuide.PendingShieldArmor(s);
            string armor=quote.HasValue?"AC "+quote.Value.Before+" to "+quote.Value.After+"  ·  "
                +(quote.Value.Before==quote.Value.After?"No improvement":"Strongest bonus applies"):"Strongest AC bonus applies";
            Text(actions,source+" targets "+Name(offer.PendingTarget)+"  ·  "+patient.Hp+"/"+patient.MaximumHp+" HP\n"
                +armor+"\nLasts until the Cleric’s next turn.","empty-state");
            foreach(var option in options.Where(c=>c.Kind==CommandKind.CastShield||c.Kind==CommandKind.DeclineShield)
                .OrderBy(c=>c.Kind==CommandKind.CastShield?0:1)){
                bool cast=option.Kind==CommandKind.CastShield;
                string label="Decline   ·   Keep Reaction and RP";
                if(cast){
                    int cost=TestOnlySharedWorldPolicy.WardCost(s,option.Kind);
                    int left=s.ResonancePools.Single(pool=>pool.ActorId==option.Actor).Current-cost;
                    label="Shield   ·   Reaction   ·   "+cost+" RP   ·   "+left+" RP left";
                }
                var button=AddButton(actions,label,()=>{
                    if(!InputBusy&&presentation?.SourceWard==offer&&options.Contains(option))ExecuteFromHud(option);
                },"response-action");
                button.name=cast?"shield-accept":"shield-decline";
            }
        }

        private static string WardSaveText(Snapshot s)
        {
            var state=s.SourceWard;
            if(state==null||state.SaveRevision<=0||state.SaveRevision!=s.Revision)return "";
            bool concentration=state.SaveDamage>0;
            if(!concentration&&!CampfireTacticalWorld.CanDisplayActor(s,state.SaveActor))return "";
            string roll="d20 "+state.SaveRoll+" "+SignedRoll(state.SaveModifier)+" vs DC "+state.SaveDc;
            string result=concentration
                ?(state.SavePassed?"Concentration held":"Concentration lost")
                :Name(state.SaveActor)+(state.SavePassed?" passes WIS save":" fails WIS save");
            return "Sanctuary · "+result+"\n"+roll;
        }

        private void RecordWardChanges(Snapshot before,Snapshot after,Command command)
        {
            var state=after.SourceWard;
            var prior=before.SourceWard;
            string save=WardSaveText(after);
            if(save.Length>0){
                feedback.text=save;
                Log(save.Replace("\n"," · "),save);
            }
            if(!string.IsNullOrEmpty(prior?.WardTarget)&&string.IsNullOrEmpty(state.WardTarget))
                Log("Arcane Ward expired · "+Name(prior.WardTarget));
            if(!string.IsNullOrEmpty(prior?.ShieldTarget)&&string.IsNullOrEmpty(state.ShieldTarget))
                Log("Cleric’s Shield spell expired · "+Name(prior.ShieldTarget));
            if(!string.IsNullOrEmpty(prior?.SanctuaryTarget)&&string.IsNullOrEmpty(state.SanctuaryTarget)){
                string end=command.Kind==CommandKind.StartSacredChant?" · Replaced by Sacred Chant"
                    :command.Kind==CommandKind.EndSanctuary?" · Concentration released":"";
                feedback.text="Sanctuary ended · "+Name(prior.SanctuaryTarget)+end;
                Log(feedback.text);
            }
            if(command.Kind==CommandKind.DeclineShield){
                feedback.text="Cleric declined Shield spell · Reaction kept.";
                Log(feedback.text);
                return;
            }
            if(!WardTargeted(command.Kind)&&command.Kind!=CommandKind.CastShield)return;
            string action=AbilityTitle(command.Kind)+" · "+DisplayTurnActor(after,command.Target);
            string effect=command.Kind==CommandKind.CastSpareTheDying?"Stable at 0 HP"
                :command.Kind==CommandKind.CastSanctuary?"WIS DC "+state.SanctuaryDc+" · Concentrating"
                :command.Kind==CommandKind.CastShield?"+5 AC until next Cleric turn":"+1 AC until next Cleric turn";
            string report=action+"\n"+effect;
            feedback.text=report;
            Log(action,report+"\n"+(command.Kind==CommandKind.CastShield?"Reaction":"Action")+" · "
                +(state.RpPaid-prior.RpPaid)+" RP · "+StrainText(state.Strain));
        }
    }
}
#endif
