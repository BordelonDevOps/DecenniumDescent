#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private bool preparationWindowRequested;
        private VisualElement preparationWindowFooter;

        private void ClearPreparationWindow()
        {
            preparationWindowRequested=false;
            contextPanel?.RemoveFromClassList("preparation-window");
            if(preparationWindowFooter!=null)preparationWindowFooter.style.display=DisplayStyle.None;
        }

        private void RefreshPreparationWindow()
        {
            if(!preparationWindowRequested)return;
            if(!IsPreparing||responseActor!=null||IsTargeting){ClearPreparationWindow();return;}
            BuildPreparationWindow();
        }

        private void BuildPreparationWindow()
        {
            if(!IsPreparing||responseActor!=null)return;
            contextTitle.text="Equipment & preparation";
            contextPanel.AddToClassList("preparation-window");contextPanel.style.display=DisplayStyle.Flex;
            var scroll=actions.scrollOffset;actions.Clear();
            var identity=Box(actions,"preparation-identity","preparation-identity");
            Portrait(identity,selected,"preparation-portrait","preparation-portrait");
            var identityText=Box(identity,"preparation-identity-text","preparation-identity-text");
            Text(identityText,Name(selected),"preparation-character-name");
            var life=presentation.Lives.Single(x=>x.ActorId==selected);
            Text(identityText,"Level 4 \u00b7 "+life.Hp+" / "+life.MaximumHp+" HP","preparation-character-detail");
            var interval=presentation.WorldIntervals.SingleOrDefault(x=>x.ActorId==selected);
            Text(identityText,life.Dead?"Fallen":life.Hp==0?"0 HP":interval==null?"Inspecting equipment"
                :interval.ActionSpent?"Action spent this interval":"Action unspent","preparation-character-state");

            var equipment=Box(actions,"preparation-equipment","preparation-equipment");
            var carried=presentation.PortableEquipment.Where(x=>x.CustodianId==selected&&x.ParentId=="").ToArray();
            var weapons=carried.Select(x=>new {Item=x,Ready=presentation.MeleeWeaponReadiness.SingleOrDefault(w=>w.ItemId==x.Id)})
                .Where(x=>x.Ready!=null).Select(x=>PreparationItemName(x.Item.Id)+" \u00b7 "
                    +(x.Ready.Kind==WeaponReadinessKind.Held?x.Ready.GripHands+" hand"+(x.Ready.GripHands==1?"":"s")
                        :x.Ready.Kind==WeaponReadinessKind.BodyStowed?"stowed":"on ground")).ToList();
            var crossbow=SelectedCrossbow();
            if(crossbow!=null&&crossbow.CustodianId==selected)weapons.Insert(0,PreparationItemName(crossbow.Id)+" \u00b7 "
                +(crossbow.HeldBy==selected?crossbow.GripHands+" hand"+(crossbow.GripHands==1?"":"s"):"on ground"));
            PreparationEquipmentRow(equipment,"weapon","Weapons",weapons.Count==0?"None carried":string.Join("\n",weapons.GroupBy(x=>x).Select(g=>g.Key+(g.Count()>1?" \u00d7"+g.Count():""))));
            var armor=carried.Where(x=>x.Placement==PortablePlacement.Worn&&x.ProfileId.StartsWith("armor-and-shields.",StringComparison.Ordinal)
                &&x.ProfileId!="armor-and-shields.shield").Select(x=>PreparationItemName(x.Id)).ToArray();
            PreparationEquipmentRow(equipment,"armor","Armor",armor.Length==0?"None worn":string.Join(", ",armor));
            var shield=carried.FirstOrDefault(x=>x.ProfileId=="armor-and-shields.shield");
            PreparationEquipmentRow(equipment,"shield","Shield",shield==null?"None carried":shield.Placement==PortablePlacement.Worn?"Worn"
                :shield.Placement==PortablePlacement.Ground?"On ground":shield.HeldHands>0?"Held \u00b7 loading hand occupied":"Carried");
            if(crossbow!=null){
                PreparationEquipmentRow(equipment,"ammo","Ammunition",SoldierMagazine(crossbow)+" loaded \u00b7 "+SoldierReserveBolts()+" reserve");
                var status=Text(equipment,SoldierReloadStatus(crossbow,SoldierReloadCard()),"preparation-readiness");
                status.name="preparation-reload-status";status.tooltip=SoldierReloadGuidance();
            }

            var choices=options.Where(PreparationCommand).ToArray();
            var cards=session.ActionCards(selected);
            foreach(var group in choices.GroupBy(PreparationCommandGroup).OrderBy(x=>x.Key)){
                Text(actions,group.Key,"preparation-section-title");
                foreach(var command in group){
                    var current=command;
                    string label=PreparationCommandLabel(command);
                    var button=AddButton(actions,"",()=>ExecuteFromHud(current),"preparation-action");
                    button.name="preparation-action-"+command.Kind+"-"+Array.IndexOf(choices,command);
                    button.userData=current;
                    var icon=new CampfireAbilityIcon(command.Kind,selected);icon.AddToClassList("preparation-action-icon");button.Add(icon);
                    var text=Text(button,label,"preparation-action-label");text.pickingMode=PickingMode.Ignore;
                    var card=cards.FirstOrDefault(x=>x.Kind==command.Kind);
                    button.tooltip=(card?.Description??label)+(string.IsNullOrEmpty(card?.EquipmentGuidance)?"":"\n"+card.EquipmentGuidance);
                }
            }
            if(choices.Length==0)Text(actions,"No equipment change is available right now.","preparation-readiness");
            var blocked=cards.Where(c=>PreparationKind(c.Kind)&&!c.Available).ToArray();
            if(blocked.Length>0){
                var reasons=new Foldout {text="Other preparation options \u00b7 "+blocked.Length,value=false};
                reasons.AddToClassList("preparation-blocked-options");actions.Add(reasons);
                foreach(var card in blocked)Text(reasons,AbilityTitle(card.Kind)+" \u2014 "+card.BlockedReason,"preparation-blocked-reason");
            }
            BuildPreparationWindowFooter();
            actions.scrollOffset=scroll;contextPanel.schedule.Execute(LayoutActionPopover);
        }

        private void PreparationEquipmentRow(VisualElement parent,string key,string label,string value)
        {
            var row=Box(parent,"preparation-equipment-"+key,"preparation-equipment-row");
            Text(row,label,"preparation-equipment-label");Text(row,value,"preparation-equipment-value");
        }

        private string PreparationItemName(string id)
        {
            string profile=presentation.PortableEquipment.FirstOrDefault(x=>x.Id==id)?.ProfileId
                ??presentation.RepeatingCrossbows.FirstOrDefault(x=>x.Id==id)?.ProfileId;
            if(profile==CampfireTenShotProfile.WeaponProfileId)return "Repeating heavy crossbow";
            if(string.IsNullOrEmpty(profile))return ItemName(presentation,id);
            string name=Readable(profile.Split('.').Last().Replace('-',' '));
            return char.ToUpperInvariant(name[0])+name.Substring(1);
        }

        private static bool PreparationKind(CommandKind kind)=>kind==CommandKind.HandleMeleeWeapon
            ||kind==CommandKind.HandlePortableEquipment||kind==CommandKind.EquipPortableItem||kind==CommandKind.DoffPortableShield
            ||kind==CommandKind.ReleaseMeleeGrip||kind==CommandKind.ReloadRepeatingCrossbow
            ||kind==CommandKind.BeginPoisonPreparation||kind==CommandKind.ApplyPreparedPoison;
        private static bool PreparationCommand(Command command)=>PreparationKind(command.Kind);
        private static string PreparationCommandGroup(Command command)=>command.Kind==CommandKind.ReloadRepeatingCrossbow?"RELOAD"
            :command.Kind==CommandKind.BeginPoisonPreparation||command.Kind==CommandKind.ApplyPreparedPoison?"POISON"
            :command.Kind==CommandKind.HandleMeleeWeapon||command.Kind==CommandKind.ReleaseMeleeGrip?"WEAPONS & HANDS":"SHIELD & EQUIPMENT";
        private string PreparationCommandLabel(Command command)
        {
            if(command.Kind==CommandKind.ReloadRepeatingCrossbow)return "Reload "+command.Ranged.Amount+" bolts \u00b7 "+SoldierSetupCost(command);
            if(command.Kind==CommandKind.DoffPortableShield)return "Remove shield \u00b7 "+SoldierSetupCost(command);
            if(command.Kind==CommandKind.HandleMeleeWeapon||command.Kind==CommandKind.HandlePortableEquipment)
                return Readable(command.Inventory.Handling.ToString())+" "+PreparationItemName(command.Target);
            if(command.Kind==CommandKind.EquipPortableItem)return "Equip "+PreparationItemName(command.Target);
            if(command.Kind==CommandKind.ReleaseMeleeGrip)return "Release one hand \u00b7 "+PreparationItemName(command.Target);
            return CommandLabel(command,presentation);
        }

        private void BuildPreparationWindowFooter()
        {
            if(preparationWindowFooter==null)preparationWindowFooter=Box(contextPanel,"preparation-window-footer","preparation-window-footer");
            preparationWindowFooter.Clear();preparationWindowFooter.style.display=DisplayStyle.Flex;
            var pending=presentation.SourceApproach.PendingActivity;
            var progress=options.FirstOrDefault(c=>c.Kind==CommandKind.AdvanceClock);
            if(pending!=null&&pending.Status.ToString()=="Pending"){
                Text(preparationWindowFooter,Name(pending.Command.Actor)+" \u00b7 "+AbilityTitle(pending.Command.Kind)+" in progress","preparation-readiness");
                if(!PreparationPlaybackActive)AddButton(preparationWindowFooter,"Resume preparation",ResumePreparationPlayback,"preparation-progress").name="preparation-progress";
                var cancel=options.FirstOrDefault(c=>c.Kind==CommandKind.CancelCampfireActivity);
                if(cancel!=null)AddButton(preparationWindowFooter,"Cancel preparation",()=>ExecuteFromHud(cancel),"preparation-progress");
            }else if(progress!=null){
                string label=presentation.SourcePoison.Active!=null?"Finish preparation Watch"
                    :presentation.WorldTraversals.Any(e=>e.Status==WorldTraversalStatus.Moving)?"Finish current step":"Wait for next action";
                AddButton(preparationWindowFooter,label,()=>ExecuteFromHud(progress),"preparation-progress").name="preparation-progress";
            }else Text(preparationWindowFooter,"Choose an available action, or close to position your party.","preparation-readiness");
        }
    }
}
#endif
