#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        // Do not reconstruct the attack in Unity. The session binds an admitted
        // command to this revision and shares its calculation with resolution.
        private static bool AttackRollAction(CommandKind kind,Snapshot s)
            =>IsShot(kind)||CampfireTacticalProfile.IsSelected(s)&&
                (kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.UseDivineSmite);
        private static bool Forecastable(Command c,Snapshot s)
            =>c!=null&&(AttackRollAction(c.Kind,s)||c.Combat?.Choice==true&&
                (c.Kind==CommandKind.RespondOverwatch||c.Kind==CommandKind.RespondOpportunityAttack&&CampfireTacticalProfile.IsSelected(s)));

        private CampfireAttackPreview ShotOdds(Command option)
        {
            return Forecastable(option,presentation)?session.PreviewAttack(option):null;
        }

        private static string OddsSummary(CampfireAttackPreview shot)
            =>!shot.Exact?"Odds unavailable":shot.PercentText+" hit · "+(shot.Disadvantage?"Disadvantage":shot.Advantage?"Advantage":"Normal");

        private string BackstabWarning(Command option)
        {
            if(option?.Actor!=CampfireSourceRosterContent.Soldier||option.ExpectedRevision!=Revision)return "";
            bool Conflicts(string mark)=>mark!=null&&(option.Kind==CommandKind.RespondOverwatch
                ?option.Combat?.Choice==true&&presentation.OverwatchOffers.Any(o=>o.Id==option.Target
                    &&o.OwnerId==option.Actor&&o.Status==OverwatchOfferStatus.Pending&&o.TargetId==mark)
                :IsShot(option.Kind)&&option.Target==mark);
            if(Conflicts(CampfirePartyGuide.SoldierBackstabMark(presentation)))return "\nFiring breaks Backstab";
            return Conflicts(CampfirePartyGuide.SoldierOpeningMark(presentation))?"\nFiring risks the prepared +2":"";
        }

        private string ShotChoiceLabel(Command option)
        {
            var label=CommandLabel(option,presentation);
            var shot=ShotOdds(option);
            if(shot==null)return label+BackstabWarning(option);
            if(option.Kind==CommandKind.RespondOverwatch)label="Fire at "+Name(shot.TargetId);
            return label+"\n"+OddsSummary(shot)+PositionTag(shot)+BackstabWarning(option);
        }

        internal Command PointerForecastOption {get;private set;}
        private Command heldPreview;
        internal Command ArmedShot
        {
            get{
                if(!IsTargeting||!AttackRollAction(targetingKind.Value,Snapshot)
                    ||!CampfireCommanderProfile.IsSelected(Snapshot))return null;
                var current=AimCommand();
                // Declaring an opening reserves intent. Only an executable shot needs a forecast.
                return current!=null&&AttackRollAction(current.Kind,Snapshot)?current:null;
            }
        }

        internal bool ShotSelected(Command option)=>option!=null&&ReferenceEquals(heldPreview,option);

        internal void MarkShotPreview(Command option)
        {
            heldPreview=option;
            RefreshAimHint();
        }

        private string ShotPointer(Command option,string caption)=>ShotPointer(option,caption,out _);
        private string ShotPointer(Command option,string caption,out CampfireAttackPreview shot)
        {
            PointerForecastOption=null;
            shot=ShotOdds(option);
            caption+=BackstabWarning(option);
            if(option?.Kind==CommandKind.DeclareCampfireOpening)return caption+"\nOdds on your turn";
            if(shot==null){
                // A legal shot is not permission to reconstruct a withheld forecast.
                if(option==null||!AttackRollAction(option.Kind,Snapshot)
                    ||!CampfireCommanderProfile.IsSelected(Snapshot))return caption;
                PointerForecastOption=option;
                return "<b>Odds unavailable</b>\n"+caption;
            }
            PointerForecastOption=option;
            if(!shot.Exact)return "<b>Odds unavailable</b>\n"+caption+"\nPrivate combat information";
            if(shot.AbilityLabel!="")return ForecastCard(shot,caption);
            string color=shot.Disadvantage?"#ffb37c":shot.Advantage?"#8be9c4":"#ffe3a7";
            string summary="<color="+color+"><b><size=16>"+OddsSummary(shot)+"</size></b></color>";
            string context=string.IsNullOrEmpty(shot.Reason)?"":"\n"+shot.Reason;
            if(shot.Disadvantage||shot.Advantage)
                context+="\n2d20 · keep "+(shot.Disadvantage?"lower":"higher");
            return summary+"\n"+caption+context;
        }

        private long logRound;
        private VisualElement combatLedger,reviewShield;
        private ScrollView combatScroll;
        private readonly Queue<string> combatEntries=new Queue<string>();

        private void BuildCombatLog(VisualElement menu)
        {
            AddButton(menu,"Combat log    [L]",ToggleCombatLog,"menu-actions").name="menu-combat-log";
            var review=AddButton(panel,"Combat log   [L]",ToggleCombatLog,"review-shortcut");
            review.name="field-combat-log";
            review.tooltip="Review attack rolls, damage, Bloodleech saves and Soldier shots without ending your turn.";
            reviewShield=Box(panel,"review-shield","review-shield");
            reviewShield.pickingMode=PickingMode.Position;
            combatLedger=Box(panel,"campfire-journal","hud-surface");
            var header=Box(combatLedger,"log-header","context-header");
            Text(header,"COMBAT LOG","context-title");
            logOrder=Text(header,"NEWEST FIRST","log-order");
            AddButton(header,"×",CloseCombatLog,"close-context").name="close-combat-log";
            BuildShotTabs();
            combatScroll=new ScrollView(ScrollViewMode.Vertical){name="combat-scroll",
                horizontalScrollerVisibility=ScrollerVisibility.Hidden};
            combatLedger.Add(combatScroll);
            journal=Text(combatScroll,"","journal-lines");
            journal.name="combat-history";
            CloseCombatLog();
        }
        private void CloseCombatLog()
        {
            if(combatLedger==null)return;
            if(CombatLogOpen)closedLogFrame=UnityEngine.Time.frameCount;
            combatLedger.style.display=reviewShield.style.display=DisplayStyle.None;
            panel?.RemoveFromClassList("log-open");
            if(resultPanel!=null&&combatLedger.parent==resultPanel){
                resultPanel.RemoveFromClassList("log-open");
                panel.Add(combatLedger);
            }
        }
        private void ToggleCombatLog()
        {
            if(CombatLogOpen){CloseCombatLog();return;}
            OpenCombatLog(resultPanel!=null&&shotHistory.Count!=0);
        }
        private void ClearCombatLog()
        {
            history.Clear();
            combatEntries.Clear();
            openingReports.Clear();
            reviewingOpening=false;
            shotHistory.Clear();
            meleeForecasts.Clear();
            shotScroll?.Clear();
            UpdateShotShortcut();
            PointerForecastOption=null;
            CloseCombatLog();
            if(journal!=null)journal.text="";
        }
        private void RefreshCombatLog()
        {
            if(journal==null)return;
            // The compact feed stays cheap during movement and automatic turns.
            if(CombatLogOpen&&shotsOnly){RefreshShotCards();return;}
            if(CombatLogOpen&&reviewingOpening){
                journal.text=openingReports.Count==0?"No first-round attacks observed since starting or loading this encounter."
                    :string.Join("\n\n",openingReports);
                return;
            }
            journal.text=CombatLogOpen?string.Join("\n\n",combatEntries.Reverse()):string.Join("\n",history);
        }
        private void Log(string text)=>Log(text,text);
        private void Log(string compact,string detail)
        {
            if(string.IsNullOrWhiteSpace(compact))return;
            history.Enqueue(compact);
            while(history.Count>5)history.Dequeue();
            long round=logRound;
            combatEntries.Enqueue((round>0?"<color=#d6b677>R"+round+"</color>    ":"")+detail);
            while(combatEntries.Count>320)combatEntries.Dequeue();
            RefreshCombatLog();
            RefreshFieldJournal();
        }

        private static string SignedRoll(int value)=>value.ToString("+0;-0;+0");
        private static string RollText(CombatAttackRoll roll,bool blocked=false)
            =>DefenseRollText(roll,blocked,false);

        private static string DefenseRollText(CombatAttackRoll roll,bool blocked,bool guard)
        {
            string dice=roll.Second==0?roll.First.ToString():roll.First+", "+roll.Second+"   →   "+roll.Selected;
            string outcome=roll.Critical?"CRITICAL":roll.Hit?"HIT":guard?"GUARD":blocked?"SHIELD BLOCK":"MISS";
            string selection=roll.Second==0||roll.First==roll.Second?"":roll.Selected>Math.Min(roll.First,roll.Second)?"higher":"lower";
            return "d20   "+dice+(selection==""?"":" ("+selection+")")+" "+SignedRoll(roll.Modifier)+" = "+(roll.Selected+roll.Modifier)
                +(!roll.Hit&&roll.Selected==1?" · natural 1":"")
                +"   <color="+(roll.Critical?"#ff9d54":roll.Hit?"#8fe3c1":guard?"#ffdc79":blocked?"#a2dffc":"#ffaf92")+">"+outcome+"</color>";
        }
        private static string ShotName(string kind)
        {
            switch(kind){
                case "ordinary":return "Crossbow";
                case "sniper":return "Sniper Shot";
                case "covering":return "Covering Fire";
                case "warning":return "Warning Shot";
                case "overwatch":return "Overwatch";
                default:return "Ranged attack";
            }
        }
        private static string RollFeed(string label,CombatAttackRoll roll,long damage)
        {
            string dice=roll.Second>0?roll.First+"/"+roll.Second+"→"+roll.Selected:roll.Selected.ToString();
            return label+" · "+dice+SignedRoll(roll.Modifier)+" · "+(roll.Critical?"Crit ":roll.Hit?"Hit ":"Miss")+(roll.Hit?damage.ToString():"");
        }

        private void LogRangedAttack(Snapshot before,Snapshot after,RangedAttackRecord shot,CampfireAttackPreview forecast,Command submitted)
        {
            var d=shot.Damage;
            var m=d.Amendment;
            string label=ShotName(m?.AttackKind);
            string formula="";
            if(shot.Attack.Hit){
                formula=(m==null?"Dice":d.Dice.Count+"d"+m.BaseDieSides)+" ["+string.Join(", ",d.Dice)+"]";
                if(m!=null){
                    if(m.DexterityModifier!=0)formula+=" "+SignedRoll(m.DexterityModifier)+" DEX";
                    if(m.AmmunitionModifier!=0)formula+=" "+SignedRoll(m.AmmunitionModifier)+" bolt";
                    if(m.OtherModifier!=0)formula+=" "+SignedRoll(m.OtherModifier)+" stance";
                    if(m.ConcealmentBonus>0)formula+=" +"+m.ConcealmentBonus+" concealment";
                }else formula+=" "+SignedRoll(d.FlatModifier);
                formula+=" = "+d.Total+" piercing";
            }
            string detail="<b>"+Name(shot.AttackerId)+"   ·   "+label+"   →   "+Name(shot.TargetId)+"</b>\n";
            if(shot.AttackerId==CampfireSourceRosterContent.Soldier){
                var entry=RecordShot(before,after,shot,forecast,submitted,label,formula);
                detail+=entry.ChanceLine+(entry.Terms==""?"":"\n"+entry.Terms)+"\n"+entry.Roll
                    +(entry.Formula.Length>0?"\n"+entry.Formula:"")+"\n"+entry.Impact;
            }else{
                detail+=RollText(shot.Attack);
                if(shot.Attack.Hit)detail+="\n"+formula+" · "+d.AfterDefense+" dealt";
            }
            RecordOpening(detail);
            Log(RollFeed(label,shot.Attack,d.AfterDefense),detail);
        }
        private const string SneakAttackId="thief.engine.sneak-attack";
        private static string MeleeWeaponLabel(MeleeSourceRecord source)
        {
            if(source==null)return "Melee";
            var name=source.WeaponProfileId.Split('.').Last().Replace('-',' ');
            return char.ToUpperInvariant(name[0])+name.Substring(1)
                +(source.FeatureId==CampfireMeleeProfile.HeavyBlowFeature?" · Heavy Blow":"");
        }

        // Use the completed hit, including the stance and dice recorded at attack time.
        // Current equipment, HP deltas and stance may all differ after a response.
        private static string MeleeDamageDetail(CombatDamageRoll damage,SourceInterposeResult interpose)
        {
            var facts=damage.Provenance;
            if(facts==null)return "Damage dice ["+string.Join(", ",damage.Dice)+"] · "+damage.Total+" damage";
            var source=facts.Source;
            string formula=string.Join(" + ",facts.Groups.Select(g=>
                (g.SourceId==SneakAttackId?"Sneak Attack":g.SourceId==source.WeaponProfileId||g.SourceId==source.FeatureId?"Weapon":"Extra")
                +" "+g.RolledDice.Count+"d"+g.DieSides+" ["+string.Join(", ",g.RolledDice)+"]"));
            string ability=source.AttackAbility==CharacterAbility.Dexterity?"DEX":source.AttackAbility==CharacterAbility.Strength?"STR":"base";
            formula+=" "+SignedRoll(source.BaseDamageModifier)+" "+ability;
            if(source.OtherDamageModifier!=0)
                formula+=" "+SignedRoll(source.OtherDamageModifier)+(source.OtherDamageModifier==2?" Aggressive":" other");
            var smite=damage.Smite;
            formula+="\n"+facts.RawDamage+" "+source.DamageType+" raw → "
                +(smite?.WeaponDefense.Effective??interpose?.Offer.Damage??damage.Total)+" after defense";
            if(facts.IgnoredFlatReduction>0)formula+=" · ignores up to "+facts.IgnoredFlatReduction+" flat reduction";
            if(smite!=null)
                formula+="\nSmite "+smite.Dice.Count+"d"+smite.DieSides+" ["+string.Join(", ",smite.Dice)+"] · "
                    +smite.RadiantDefense.Raw+" radiant raw → "+smite.RadiantDefense.Effective+" after defense · "+damage.Total+" total";
            return formula;
        }
        // Use only visible changes across the settlement revision. The paid hit
        // may have waited for Interpose and then a separate knockout decision.
        private static string MeleeImpact(Snapshot before,Snapshot after,string actor,long amount,bool direct,out string compact)
        {
            compact="";
            if(after.Revision!=before.Revision+1||!CampfireTacticalWorld.CanDisplayActor(before,actor)
                ||!CampfireTacticalWorld.CanDisplayActor(after,actor))return "";
            var old=before.Lives.Single(x=>x.ActorId==actor);
            var now=after.Lives.Single(x=>x.ActorId==actor);
            long temp=old.TemporaryHp-now.TemporaryHp,hp=old.Hp-now.Hp;
            // Concurrent effects can change a pool independently. Attribute
            // absorption only when the observed losses account for this hit.
            if(temp!=(direct?0:Math.Min(amount,old.TemporaryHp))||hp!=Math.Min(old.Hp,amount-temp))
                return " · Net change "+(now.TemporaryHp-old.TemporaryHp)+" temp HP, "+(now.Hp-old.Hp)+" HP";
            compact=(temp>0?temp+" temp · ":"")+hp+" HP lost";
            return " · "+temp+" temp HP absorbed · "+hp+" HP lost";
        }
        private void LogMeleeAttack(Snapshot before,Snapshot after,MeleeAttackRecord hit,bool backstab)
        {
            if(hit.Pending||hit.ResolvedRevision!=after.Revision)return;
            var facts=hit.Damage.Provenance;
            bool sneak=facts?.AppliedFeatureIds.Contains(SneakAttackId)==true;
            string label=backstab&&sneak?"Backstab":sneak?"Sneak Attack":Name(hit.AttackerId);
            string text=label+" → "+Name(hit.TargetId)+" · "+(hit.Attack.Critical?"Crit":hit.Attack.Hit?"Hit":"Miss");
            bool defended=SourceProtectiveRules.TryShieldDefense(before,after,hit,out var defense);
            bool guard=defended&&defense.GuardPrevented;
            bool blocked=defended&&!guard&&defense.Blocked;
            if(guard)text="Paladin · Guard vs "+Name(hit.AttackerId);
            else if(blocked)text="Paladin · Shield block vs "+Name(hit.AttackerId);
            string detail="<b>"+Name(hit.AttackerId)+" · "+MeleeWeaponLabel(facts?.Source)
                +(backstab&&sneak?" · Backstab":"")+" → "+Name(hit.TargetId)+"</b>\n"+DefenseRollText(hit.Attack,blocked,guard);
            // Only describe public rules on an already visible, resolved attack.
            // Never expose a particular observer's Hide result or episode state.
            if(hit.Revision==after.Revision&&(hit.TargetId==CampfireSourceRosterContent.Thief
                ||hit.AttackerId==CampfireSourceRosterContent.Thief)&&SourceThiefRules.Vanished(before)){
                if(hit.TargetId==CampfireSourceRosterContent.Thief)
                    detail+="\nVanish · Enemies can strike a known square without disadvantage from invisibility.";
                if(hit.AttackerId==CampfireSourceRosterContent.Thief)
                    detail+="\nVanish · No automatic advantage against a foe who knew your location. Hide is a separate check.";
            }
            if(defended){
                int cover=defense.CoverBonus;
                bool guarded=TestOnlyClubAttackPolicy.ActiveStance(before,hit.TargetId)?.Kind==CombatStance.Guarded;
                int bonus=defense.GuardApplied?SourceGuardRules.Bonus(before):0;
                detail+="\nAC "+(defense.WithoutShield-bonus)
                    +(defense.ShieldBonus>0?" + "+defense.ShieldBonus+" shield":"")
                    +(bonus>0?" + "+bonus+" Guard":"")+" = "+defense.ArmorClass
                    +(guarded?" · Guarded":"")+(SourceProtectiveRules.Active(before)?" · Protect":"")
                    +(cover>0?" · Includes cover +"+cover:"");
                if(defense.GuardApplied)
                    detail+=bonus>0?"\nGuard spent · First attack":"\nGuard spent · No extra AC";
                if(defense.ShieldBonus>0&&defense.ChancePercent.HasValue)
                    detail+=(defense.GuardApplied?"\nShield contribution to miss chance ":"\nShield block chance ")
                        +defense.ChancePercent.Value.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)
                        +"% · "+defense.RollMode;
            }
            if(meleeForecasts.TryGetValue(hit.Id,out var preview)){
                detail+=ForecastRecord(preview,hit.TargetId,hit.Attack);
                meleeForecasts.Remove(hit.Id);
            }
            if(hit.Attack.Hit){
                var response=after.SourceProtective?.Last;
                if(response?.Offer.AttackId!=hit.Id)response=null;
                detail+="\n"+MeleeDamageDetail(hit.Damage,response);
                if(response?.Accepted==true)
                    detail+="\nInterpose · "+response.Transferred+" redirected · "+hit.Damage.Total+" to "+Name(hit.TargetId);
                detail+=MeleeImpact(before,after,hit.TargetId,hit.Damage.Total,false,out var loss);
                if(loss!="")text+=" · "+loss;
                if(response?.Accepted==true)
                    detail+="\nPaladin · "+response.Transferred+" direct"
                        +MeleeImpact(before,after,CampfireProtectiveProfile.OwnerId,response.Transferred,true,out _);
            }
            RecordOpening(detail);
            Log(text,detail);
        }
    }
}
#endif
