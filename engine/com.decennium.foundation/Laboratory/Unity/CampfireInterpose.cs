#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private VisualElement interposeCard;
        private bool AwaitingInterpose=>presentation?.SourceProtective?.Pending!=null;
        private void UpdateInterposeControl()
        {
            var status=interposeCard?.Q<Label>("interpose-control");
            if(status!=null)status.text=partyAuto?"AUTO PARTY   /   ESC TO TAKE OVER":"PALADIN   /   REACTION";
        }

        // A pending hit is still part of the game after Esc, inspection or restore.
        // Rebuild from the currently offered commands only. Never retain the choice.
        private void RefreshInterpose()
        {
            bool pending=AwaitingInterpose;
            panel.EnableInClassList("interpose-pending",pending);
            panel.EnableInClassList("interpose-impact",interposeVitalsHeld);
            interposeCard?.RemoveFromHierarchy();
            interposeCard=null;
            if(!pending)return;
            var offer=presentation.SourceProtective.Pending;
            var ally=Name(offer.TargetId);
            interposeCard=Box(panel,"interpose-card","hud-surface");
            interposeCard.Add(new CampfireHudArt.Engraving(CampfireHudArt.Finish.Panel));
            Portrait(interposeCard,offer.TargetId,"interpose-portrait","interpose-portrait");
            var text=Box(interposeCard,"interpose-info","interpose-info");
            Text(text,"","interpose-source").name="interpose-control";
            UpdateInterposeControl();
            long hp=presentation.Lives.Single(x=>x.ActorId==CampfireSourceRosterContent.Paladin).Hp;
            Text(text,ally+(offer.Critical?" · Critical hit":" · Hit")+" for "+offer.Damage,"interpose-title");
            Text(text,"If you interpose, the "+ally+" takes "+(offer.Damage-offer.Amount)+" before temp HP."
                +"\nPaladin takes "+offer.Amount+" directly to HP ("+hp+" HP now).","interpose-detail");
            if(hp<=offer.Amount)Text(text,"This will bring the Paladin to 0 HP.","interpose-risk");
            var choices=Box(interposeCard,"interpose-options","interpose-options");
            foreach(int answer in new[]{1,0}){
                var command=options.SingleOrDefault(c=>c.Kind==CommandKind.RespondInterpose&&c.X==answer
                    &&c.Actor==CampfireSourceRosterContent.Paladin&&c.Target==offer.AttackId&&c.ExpectedRevision==Revision);
                if(command==null)continue;
                bool accept=answer==1;
                var button=AddButton(choices,accept?"Interpose":"Decline",()=>{
                    if(!InputBusy&&presentation?.SourceProtective?.Pending==offer&&options.Contains(command))
                        ExecuteFromHud(command);
                },"interpose-choice");
                button.name=accept?"interpose-accept":"interpose-decline";
                button.tooltip=accept?"Spend the Paladin’s Reaction to protect the "+ally+"."
                    :"Let the hit resolve normally. Keep your Reaction.";
            }
            interposeCard.BringToFront();
        }
        private void OpenProtection()
        {
            if(!CanIssueWorldIntent||!CampfireProtectiveProfile.Owns(presentation,selected)){
                ShowUnavailableAbility(CommandKind.UseProtectiveStance);
                return;
            }
            var command=options.SingleOrDefault(c=>c.Kind==CommandKind.UseProtectiveStance
                &&c.Actor==selected&&c.ExpectedRevision==Revision);
            if(command==null){ShowUnavailableAbility(CommandKind.UseProtectiveStance);return;}
            ShowContext("Protective Stance");
            actions.Clear();actions.scrollOffset=UnityEngine.Vector2.zero;
            string armor=CampfireBlessingProfile.ArmorBonus(presentation,selected)>0?"Blessing already grants the stronger AC bonus."
                :"+1 AC until your next turn starts or you lose consciousness.";
            Text(actions,armor+" Stay beside an ally to intercept a weapon hit.","empty-state");
            AddButton(actions,"Enter stance   ·   Bonus Action",()=>{
                if(!InputBusy&&options.Contains(command))ExecuteFromHud(command);
            },"response-action").name="protective-enter";
            Text(actions,"Once per short rest","interpose-source");
            feedback.text="";
        }

        // Both portraits and both initiative bars stay on the previous, already
        // disclosed snapshot until the world releases the committed strike.
        internal string InterposingActor {get;set;}
        private bool interposeVitalsHeld;
        private Snapshot VitalsFor(Snapshot s,string actor)
            =>interposeVitalsHeld&&(actor==FrontlineImpactTarget||actor==InterposingActor)?PendingVitals??s:s;
    }
}
#endif
