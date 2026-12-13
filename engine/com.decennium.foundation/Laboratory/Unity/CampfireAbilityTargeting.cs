#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    // UI intent only. Hover never assesses by mutation, spends resources or rolls dice.
    // Confirmation uses the current admitted command object, never a reconstructed command.
    public sealed partial class CampfireAmbushView
    {
        private VisualElement targetingPanel;
        private Label targetingTitle,targetingHint;
        private DropdownField targetingVariant;
        private CommandKind? targetingKind;
        private string targetVariant="",aimActor,approachTarget,approachVariant;
        private int aimX,aimY;
        private bool hasAim,approaching;
        private long aimRevision=-1;
        public CommandKind? TargetingKind=>targetingKind;
        public bool IsTargeting=>targetingKind.HasValue;
        public bool IsGroundTargeting=>targetingKind.HasValue&&GroundTargeted(targetingKind.Value);
        public bool AimIsValid=>AimCommand()!=null;
        public string AimedActor=>aimActor;
        public int AimedX=>aimX;
        public int AimedY=>aimY;
        public bool HasAim=>hasAim;
        internal string HoveredActor=>hoveredTarget;
        public bool AimCanAttemptApproach
        {
            get {
                if(targetingKind!=CommandKind.AttackMeleeWeapon||!hasAim||!CampfireSourceScenario.Enemies.Contains(aimActor)
                    ||!HasMeleeApproachReadiness()||presentation.Lives.Single(x=>x.ActorId==aimActor).Dead)return false;
                var actor=presentation.Actors.Single(x=>x.Id==selected);var target=presentation.Actors.Single(x=>x.Id==aimActor);
                return !CampfirePointAndClick.WithinMeleeHint(presentation,selected,aimActor);
            }
        }

        private void BuildTargetingPanel()
        {
            targetingPanel=Box(panel,"campfire-targeting","targeting-panel");targetingPanel.AddToClassList("hud-surface");
            var header=Box(targetingPanel,"targeting-header","targeting-header");
            targetingTitle=Text(header,"","targeting-title");
            AddButton(header,"Cancel · Esc",CancelNavigation,"targeting-cancel");
            targetingHint=Text(targetingPanel,"","targeting-hint");
            targetingVariant=new DropdownField("Mode");targetingVariant.AddToClassList("targeting-variant");
            targetingVariant.RegisterValueChangedCallback(e=>{targetVariant=e.newValue;RefreshAimHint();});
            targetingPanel.Add(targetingVariant);
            targetingPanel.RegisterCallback<GeometryChangedEvent>(_=>{
                if(IsTargeting&&feedback!=null)feedback.style.bottom=panel.layout.height-targetingPanel.layout.y+6;
            });
            targetingPanel.style.display=DisplayStyle.None;
        }
        private void BuildMercyPicker(Command[] commands)
        {
            Text(actions,"Choose companions for Mercy this round.","empty-state");
            var selectedRecipients=new HashSet<string>();
            var recipients=commands.SelectMany(c=>c.MercySelection.BeneficiaryIds).Distinct().ToArray();
            var confirm=new Button {text="Continue without Mercy"};confirm.AddToClassList("response-action");
            foreach(var actor in recipients){
                string id=actor;var toggle=new Toggle(Name(id));toggle.AddToClassList("recipient-choice");
                toggle.RegisterValueChangedCallback(e=>{
                    if(e.newValue)selectedRecipients.Add(id);else selectedRecipients.Remove(id);
                    confirm.text=selectedRecipients.Count==0?"Continue without Mercy":"Confirm Mercy recipients";
                    confirm.SetEnabled(commands.Any(c=>selectedRecipients.SetEquals(c.MercySelection.BeneficiaryIds)));
                });actions.Add(toggle);
            }
            confirm.clicked+=()=>{var c=commands.FirstOrDefault(x=>selectedRecipients.SetEquals(x.MercySelection.BeneficiaryIds));if(c!=null)Execute(c);};
            actions.Add(confirm);
        }
        private static string CardSection(CommandKind kind)
        {
            if(kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.ReloadRepeatingCrossbow||kind==CommandKind.ReleaseMeleeGrip)return "WEAPONS";
            if(kind==CommandKind.HandleMeleeWeapon||kind==CommandKind.HandlePortableEquipment||kind==CommandKind.EquipPortableItem||kind==CommandKind.DoffPortableShield)return "EQUIPMENT";
            if(kind==CommandKind.Hide||kind==CommandKind.Search||kind==CommandKind.TacticalStep||kind==CommandKind.TacticalRepositionStep||kind==CommandKind.SelectCombatStance||kind==CommandKind.StandFromProne||kind==CommandKind.Disengage||kind==CommandKind.DropProne)return "COMMON";
            return "CLASS";
        }
        private static bool GroundTargeted(CommandKind kind)=>kind==CommandKind.UseConsecrate||kind==CommandKind.DesignateOverwatch
            ||kind==CommandKind.TacticalStep||kind==CommandKind.TacticalRepositionStep||kind==CommandKind.Search;
        private static bool IsWorldTargeted(CommandKind kind)=>GroundTargeted(kind)||kind==CommandKind.AttackMeleeWeapon
            ||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.SniperShot||kind==CommandKind.WarningShot
            ||kind==CommandKind.CoveringFire||kind==CommandKind.UseHealingRite||kind==CommandKind.UseLayOnHands
            ||kind==CommandKind.CastKnownSpell||kind==CommandKind.OfferCommandStep||kind==CommandKind.UseDivineSmite;
        private bool BeginAbilityTargeting(CommandKind kind)
        {
            if(!IsWorldTargeted(kind))return false;
            if(responseActor!=null){feedback.text=Name(responseActor)+" must finish the pending response first.";return true;}
            var card=session.ActionCards(selected).FirstOrDefault(x=>x.Kind==kind);
            if(card==null)return false;
            // Melee can be aimed before range is reached; no attack is promised or submitted yet.
            bool canApproach=kind==CommandKind.AttackMeleeWeapon&&HasMeleeApproachReadiness();
            if(!card.Available&&!canApproach){ShowUnavailableAbility(kind);return true;}
            NavigationCancelled?.Invoke();CancelAbilityTargeting();
            panel.AddToClassList("is-targeting");
            targetingKind=kind;targetingTitle.text=AbilityTitle(kind);
            targetingPanel.style.display=DisplayStyle.Flex;contextPanel.style.display=DisplayStyle.None;
            HideAbilityTooltip();RefreshTargeting();
            foreach(var button in abilityButtons)button.Value.EnableInClassList("ability-selected",button.Key==kind);
            feedback.text="";
            return true;
        }
        public bool BeginPrimaryAttackTarget(string target)
        {
            if(presentation==null||!CampfireSourceScenario.Enemies.Contains(target)||!PartyCanObserve(target))return false;
            var body=presentation.Actors.Single(x=>x.Id==target);
            bool heldCrossbow=presentation.RepeatingCrossbows.Any(w=>w.HeldBy==selected&&w.CustodianId==selected
                &&presentation.Lives.Single(x=>x.ActorId==selected).HeldItems.Contains(w.Id));
            var kind=heldCrossbow
                ?CommandKind.AttackRepeatingCrossbow:CommandKind.AttackMeleeWeapon;
            if(!BeginAbilityTargeting(kind)||targetingKind!=kind)return false;
            PreviewAbilityTarget(target,body.X,body.Y);
            return true;
        }
        internal bool HasSelectedTargetAttack(string target)
            =>targetingKind.HasValue&&options.Any(command=>{
                var c=CampfireActionPresentationCatalog.Intent(command);
                return c.Actor==selected&&c.Target==target&&c.Kind==targetingKind.Value
                    &&(string.IsNullOrEmpty(targetVariant)||Variant(c)==targetVariant);
            });
        private bool HasMeleeApproachReadiness()=>(presentation?.Encounter?.CurrentActor==selected||IsPreparing)
            &&options.Any(c=>c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.BeginWorldStep)
            &&presentation.WorldIntervals.Any(x=>x.ActorId==selected&&!x.ActionSpent)
            &&presentation.MeleeWeaponReadiness.Any(x=>x.Kind==WeaponReadinessKind.Held
                &&presentation.PortableEquipment.Any(item=>item.Id==x.ItemId&&item.CustodianId==selected
                    &&item.ParentId==""&&item.Placement==PortablePlacement.Carried)
                &&presentation.Lives.Single(x=>x.ActorId==selected).HeldItems.Contains(x.ItemId));
        private void ShowUnavailableAbility(CommandKind kind)
        {
            var card=session.ActionCards(selected).FirstOrDefault(x=>x.Kind==kind);
            CancelNavigation();ShowContext(AbilityTitle(kind));actions.Clear();
            Text(actions,card?.BlockedReason??"No legal option in the current state.","empty-state");
            if(!string.IsNullOrEmpty(card?.EquipmentGuidance))Text(actions,card.EquipmentGuidance,"empty-state");
            // Readiness actions remain explicit paid native choices, never a free auto-equip.
            var readiness=options.Where(c=>c.Kind==CommandKind.HandleMeleeWeapon||c.Kind==CommandKind.HandlePortableEquipment
                ||c.Kind==CommandKind.DoffPortableShield||c.Kind==CommandKind.ReloadRepeatingCrossbow||c.Kind==CommandKind.SelectCombatStance);
            foreach(var c in readiness){var command=c;AddButton(actions,CommandLabel(command,presentation),()=>Execute(command),"command-action");}
            feedback.text=card?.BlockedReason??"Unavailable.";
        }
        private string Variant(Command c)
        {
            c=CampfireActionPresentationCatalog.Intent(c);
            if(c.Kind==CommandKind.AttackMeleeWeapon)return MeleeChoices(c,presentation).Replace('\n',' ');
            if(c.Kind==CommandKind.UseLayOnHands)return c.LayOnHands.Mode==LayOnHandsMode.Heal?"Heal "+c.LayOnHands.Points+" HP":"Cure Poisoned · 5 points";
            if(c.Kind==CommandKind.UseHealingRite){var cure=c.HealingRite?.CurePreference??RadianceCurePreference.None;return cure==RadianceCurePreference.None?"Heal":"Heal + cure "+cure;}
            return AbilityTitle(c.Kind);
        }
        private int VariantOrder(Command c)
        {
            c=CampfireActionPresentationCatalog.Intent(c);
            if(c.Kind!=CommandKind.AttackMeleeWeapon)return 0;
            var request=c.Combat;
            return (request.Knockout==AttackKnockoutMode.OrdinaryOutcome?0:100)
                +(request.PressInstruction==PressHitInstruction.KeepExisting?0:20)
                +(request.WeaponGripHands==1?0:10)
                +(request.WeaponAbility==(selected==CampfireSourceRosterContent.Thief?CharacterAbility.Dexterity:CharacterAbility.Strength)?0:1);
        }
        private void RefreshTargeting()
        {
            if(!targetingKind.HasValue||targetingPanel==null)return;
            var choices=options.Where(c=>CampfireActionPresentationCatalog.Intent(c).Kind==targetingKind.Value).OrderBy(VariantOrder).Select(Variant).Distinct().ToList();
            if(choices.Count>0&&string.IsNullOrEmpty(targetVariant))targetVariant=choices[0];
            if(!string.IsNullOrEmpty(targetVariant)&&!choices.Contains(targetVariant))choices.Insert(0,targetVariant);
            targetingVariant.choices=choices;targetingVariant.SetValueWithoutNotify(targetVariant);
            targetingVariant.style.display=choices.Count>1?DisplayStyle.Flex:DisplayStyle.None;
            if(choices.Count==1)targetingTitle.text=AbilityTitle(targetingKind.Value)+" · "+(targetVariant==AbilityTitle(targetingKind.Value)?"Choose a target":targetVariant);
            RefreshAimHint();
        }
        public void PreviewAbilityTarget(string actor,int x,int y)
        {
            if(!IsTargeting||hasAim&&aimActor==actor&&aimX==x&&aimY==y&&aimRevision==Revision)return;
            aimActor=actor;aimX=x;aimY=y;hasAim=true;aimRevision=Revision;RefreshAimHint();
        }
        public void ClearAbilityAim(){if(!hasAim&&aimActor==null)return;hasAim=false;aimActor=null;aimRevision=-1;if(IsTargeting)RefreshAimHint();}
        private Command AimCommand()
        {
            if(!targetingKind.HasValue||!hasAim)return null;
            var kind=targetingKind.Value;
            return options.FirstOrDefault(command=>{
                var c=CampfireActionPresentationCatalog.Intent(command);
                return c.Kind==kind&&(string.IsNullOrEmpty(targetVariant)||Variant(c)==targetVariant)
                    &&(kind==CommandKind.UseConsecrate?c.GetConsecrateRequest().X==aimX&&c.GetConsecrateRequest().Y==aimY
                       :GroundTargeted(kind)?c.X==aimX&&c.Y==aimY:c.Target==aimActor);
            });
        }
        private void RefreshAimHint()
        {
            if(targetingHint==null||!targetingKind.HasValue)return;
            bool valid=AimIsValid,canApproach=!valid&&AimCanAttemptApproach;
            string subject=GroundTargeted(targetingKind.Value)?"ground ("+aimX+", "+aimY+")":Name(aimActor);
            string hint=approaching?"Approaching "+Name(approachTarget)+" · attack checked again in range · Esc cancels"
                :!hasAim?GroundTargeted(targetingKind.Value)?"Aim at the ground · click to confirm":"Aim at a character · click to confirm"
                :valid?subject+(IsPreparing&&AimCommand()?.Kind==CommandKind.DeclareCampfireOpening?" · declare opening · initiative comes first":" · click to use "+AbilityTitle(targetingKind.Value))
                :canApproach?subject+" · click to approach · attack only if legal in range"
                :subject+" · unavailable for this target";
            if(targetingHint.text!=hint)targetingHint.text=hint;
            targetingPanel.EnableInClassList("target-valid",valid);
            targetingPanel.EnableInClassList("target-approach",canApproach||approaching);
            targetingPanel.EnableInClassList("target-invalid",hasAim&&!valid&&!canApproach&&!approaching);
        }
        public bool ConfirmAbilityTarget()
        {
            if(!IsTargeting)return false;
            var command=AimCommand();
            if(command==null){feedback.text="That target is not currently valid for "+AbilityTitle(targetingKind.Value)+".";return false;}
            Execute(command);return true;
        }
        public bool PrepareTargetedApproach(string target)
        {
            if(targetingKind!=CommandKind.AttackMeleeWeapon||!CampfireSourceScenario.Enemies.Contains(target))return false;
            approachTarget=target;approachVariant=targetVariant;approaching=true;RefreshAimHint();return true;
        }
        private bool TryFinishTargetedApproach(string target)
        {
            if(!approaching||approachTarget!=target||targetingKind!=CommandKind.AttackMeleeWeapon)return false;
            approaching=false;approachTarget=null;RefreshTargeting();
            var body=presentation.Actors.Single(x=>x.Id==target);PreviewAbilityTarget(target,body.X,body.Y);
            if(AimIsValid&&(string.IsNullOrEmpty(approachVariant)||approachVariant==targetVariant))ConfirmAbilityTarget();
            else feedback.text=AimIsValid?"Check the weapon mode, then click the target to attack.":"Movement stopped. The selected attack is unavailable from here.";
            approachVariant=null;return true;
        }
        internal void StopTargetedApproach()
        {
            if(approaching)CancelAbilityTargeting();
        }
        private void CancelAbilityTargeting()
        {
            targetingKind=null;targetVariant="";hasAim=false;aimActor=null;aimRevision=-1;approachTarget=null;approachVariant=null;approaching=false;
            panel?.RemoveFromClassList("is-targeting");
            if(feedback!=null)feedback.style.bottom=StyleKeyword.Null;
            if(targetingPanel!=null)targetingPanel.style.display=DisplayStyle.None;
            foreach(var button in abilityButtons)button.Value.RemoveFromClassList("ability-selected");
        }
    }
}
#endif
