using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Explicit TEST_ONLY successor. No implicit upgrade of an existing approach save.</summary>
    public static class CampfireCompletionProfile
    {
        public const string Prefix="TEST_ONLY.campfire-finish-v1-";
        public const byte Marker=0xD8;
        public const string ContentBinding="wire134|turns=256|moves=512|melee=256|press=256|receipts=1024|reserve-exit-start-and-receipt|native-end-fixed-encounter";
        public static bool SelectedFingerprint(string value)=>value!=null&&value.StartsWith(Prefix,StringComparison.Ordinal);
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&s.TestOnly
            &&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&SelectedFingerprint(s.ContentFingerprint);
    }

    /// <summary>Owner-directed Campfire loadout. The V1 completion fingerprint
    /// suffix is hexadecimal, so the new non-hex subprefix cannot name a prior run.
    /// Existing wire 134 already carries the weapon profile, grip and ordered lots.</summary>
    public static class CampfireTenShotProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"t1-";
        public const string WeaponProfileId="campfire.repeating-heavy-crossbow-10.v1";
        public const string ContentBinding="campfire-soldier-v1|"+WeaponProfileId+"|hands=2|capacity=10|initial=10+20|issued-shield=none|reload-at-most=5";
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)
            ||CampfireScoutedProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)&&SelectedFingerprint(s.ContentFingerprint);
        public static int Capacity(Snapshot s,RepeatingCrossbowRecord weapon)
            =>IsSelected(s)&&weapon?.ProfileId==WeaponProfileId&&weapon.Id==CampfireOverwatchProfile.WeaponId?10:5;
    }

    /// <summary>Fixed scouting information is independent of direct sight, awareness and targeting.</summary>
    public static class CampfireScoutedProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"s1-";
        public const string ContentBinding="scouted-camp-v1|stationary-six-known|occupied-until-declaration|paid-movement|no-fire-staging|direct-targets|earned-ambush-opener-v1";
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)
            ||CampfireFeintProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Staging(Snapshot s)=>IsSelected(s)&&s.SourceApproach!=null&&s.SourceApproach.Initiative==null
            &&(s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation||s.SourceApproach.Phase==CampfireApproachPhase.Approach);
        public static bool Scouted(Snapshot s,string id)=>Staging(s)&&CampfireApproachProfile.Enemies.Contains(id);
    }

    /// <summary>Versioned authored scene facts and structural joins. Admission and historical
    /// predicates are replayed by the selected native policy, never inferred from artwork.</summary>
    public static class CampfireApproachProfile
    {
        public const string Prefix="TEST_ONLY.campfire-approach-v1-",SceneId="campfire.approach.v1",MapBinding="campfire.ruins.15x13.v1";
        public const string ClockPrincipal="camp.approach-clock";
        public const byte Marker=0xD7;
        public const int Width=15,Height=13;
        // Literal scenario facts are included by the owning policy in its content fingerprint.
        public const string ContentBinding="map=15x13;opaque=2..8,4/4,6..8/6..7,11/9..10,11;fire=8,8-enterable;light=normal;cover=no-partial;starts=3,1/4,1/3,2/4,2/8,7/10,7/6,8/7,9/9,9/10,9;prepared-ground=unbound-false";
        public static readonly IReadOnlyList<string> Party=Array.AsReadOnly(new[]{"camp.party.paladin","camp.party.cleric","camp.party.soldier","camp.party.thief"});
        public static readonly IReadOnlyList<string> Enemies=Array.AsReadOnly(Enumerable.Range(1,6).Select(i=>"camp.deep-dwarf."+i.ToString("00",System.Globalization.CultureInfo.InvariantCulture)).ToArray());
        public static readonly IReadOnlyList<string> Actors=Array.AsReadOnly(Party.Concat(Enemies).ToArray());
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireCompletionProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        // This encounter uses the ordinary fixed-calendar exit. Zero HP can mean
        // unconscious or stable, and neither outcome is a death.
        internal static bool SideEliminated(Snapshot s)
            =>Enemies.All(id=>s.Lives.Any(x=>x.ActorId==id&&x.Dead))
                ||Party.All(id=>s.Lives.Any(x=>x.ActorId==id&&x.Dead));

        internal static bool IsRegularEnd(Snapshot s,Command command)
            =>command?.Kind==CommandKind.EndRegularTurn||command?.Kind==CommandKind.EndFixedEncounter&&CampfireCompletionProfile.IsSelected(s);

        // EndFixedEncounter observes the next start. If that start produces a
        // mandatory choice the encounter is still active despite the exit receipt.
        internal static bool HasClosedEncounter(Snapshot s)
        {
            if(!CampfireCompletionProfile.IsSelected(s)||s.SourceApproach?.Entry==null||s.InventoryCombat||s.Encounter==null
                ||s.InventoryTurnActor!=""||s.InventoryInteractions!=0||s.Encounter.StartRevisions.Last()!=s.Revision
                ||s.RuleClock!=s.Encounter.StartAt(s.Encounter.TurnOrdinal)||s.WorldSchedule.ProcessedSlot!=s.Encounter.TurnOrdinal
                ||s.SourceApproach.Opening?.Status==SourceOpeningIntentStatus.Pending||!SideEliminated(s))return false;
            int turn=s.Encounter.TurnOrdinal-1;
            var receipt=s.Receipts.LastOrDefault();
            if(turn<0||receipt==null||receipt.Revision!=s.Revision)return false;
            var command=CommandHistory.Read(receipt);
            return command.Kind==CommandKind.EndFixedEncounter&&EncounterHistory.MatchesTurn(s.Encounter,turn,command.Actor)
                &&receipt.Principal==(Party.Contains(command.Actor)?"camp.player":"camp.enemies")
                &&command.Target==s.Encounter.Id+".turn."+turn.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        public static bool Opaque(int x,int y)=>y==4&&x>=2&&x<=8||x==4&&y>=6&&y<=8||y==11&&(x==6||x==7||x==9||x==10);
        public static bool SupportsAnchor(int x,int y)=>x>=0&&x<Width&&y>=0&&y<Height&&!Opaque(x,y);
        public static bool SupportsAnchor(Snapshot s,int x,int y)=>IsSelected(s)&&SupportsAnchor(x,y);
        public static int FireX(Snapshot s)=>IsSelected(s)?8:CampfireHazardProfile.CellX;
        public static int FireY(Snapshot s)=>IsSelected(s)?8:CampfireHazardProfile.CellY;
        public static bool IsLocal(Snapshot s,string actor)=>IsSelected(s)&&s.SourceApproach!=null&&Actors.Contains(actor)
            &&(Party.Contains(actor)||s.SourceApproach?.Phase!=CampfireApproachPhase.SecuredPreparation);
        public static int StartX(string actor)=>actor switch {
            "camp.party.paladin"=>3,"camp.party.cleric"=>4,"camp.party.soldier"=>3,"camp.party.thief"=>4,
            "camp.deep-dwarf.01"=>8,"camp.deep-dwarf.02"=>10,"camp.deep-dwarf.03"=>6,
            "camp.deep-dwarf.04"=>7,"camp.deep-dwarf.05"=>9,"camp.deep-dwarf.06"=>10,
            _=>throw new ArgumentException("Unknown source Campfire actor.",nameof(actor)) };
        public static int StartY(string actor)=>actor switch {
            "camp.party.paladin"=>1,"camp.party.cleric"=>1,"camp.party.soldier"=>2,"camp.party.thief"=>2,
            "camp.deep-dwarf.01"=>7,"camp.deep-dwarf.02"=>7,"camp.deep-dwarf.03"=>8,
            "camp.deep-dwarf.04"=>9,"camp.deep-dwarf.05"=>9,"camp.deep-dwarf.06"=>9,
            _=>throw new ArgumentException("Unknown source Campfire actor.",nameof(actor)) };
        // The parked design proposed fortified posts, but no accepted complete intact,
        // occupied-lair/familiarity binding is retained for this scene. Scenery grants none.
        public static bool PreparedGroundQualified(string actor,int x,int y)=>false;
        public static bool IsOpeningAttack(CommandKind kind)=>kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.AttackRepeatingCrossbow
            ||kind==CommandKind.SniperShot||kind==CommandKind.UseDivineSmite;
        public static bool IsCommand(CommandKind kind)=>kind==CommandKind.BeginCampfireApproach||kind==CommandKind.DeclareCampfireOpening||kind==CommandKind.PrepareBackstab
            ||kind==CommandKind.ResolveCampfireInitiativeTie||kind==CommandKind.CancelCampfireActivity||kind==CommandKind.DiscardCampfireOpening;
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            const string site="engine/com.decennium.foundation/Runtime/Core/CampfireApproachProfile.cs";
            if(!IsCommand(c.Kind)&&c.CampfireOpening==null&&c.CampfireInitiativeTie==null)return null;
            if(!IsSelected(s))return new NativeCommandConstraintV1("CampfireApproachUnsupported",site,34);
            if(!IsCommand(c.Kind)||(c.Kind==CommandKind.DeclareCampfireOpening||c.Kind==CommandKind.PrepareBackstab)!=(c.CampfireOpening!=null)
                ||(c.Kind==CommandKind.ResolveCampfireInitiativeTie)!=(c.CampfireInitiativeTie!=null)
                ||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.OverwatchRider!=OverwatchRider.None
                ||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null||c.HarvestSelection!=null||c.MiningSelection!=null
                ||c.ProspectingExposure!=null||c.RouteMappingWork!=null||c.IntimidatingPresence!=null||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null
                ||c.SanctuaryResponse!=null||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null
                ||c.MercifulSmite!=null||c.SmiteHealing!=null||c.PoisonApply!=null||c.X!=0||c.Y!=0)
                return new NativeCommandConstraintV1("UnexpectedCampfireApproachPayload",site,36);
            if(c.CampfireOpening!=null&&(c.Actor!=c.CampfireOpening.Intent.Actor||c.Target!=c.CampfireOpening.Intent.Target))
                return new NativeCommandConstraintV1("OpeningIdentityMismatch",site,44);
            return null;
        }
        public static IEnumerable<string> OpeningInventoryOwners(Snapshot s,Command declaration)
        {
            var c=declaration.CampfireOpening?.Intent;
            if(!IsSelected(s)||c==null||c.Kind==CommandKind.UseDivineSmite)return Array.Empty<string>();
            var owners=new HashSet<string>(StringComparer.Ordinal){c.Actor};
            string weaponId=c.Combat?.WeaponId??c.Ranged?.WeaponId;
            var ids=new HashSet<string>(StringComparer.Ordinal);if(weaponId!=null)ids.Add(weaponId);
            var crossbow=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==weaponId);
            if(crossbow!=null){owners.Add(crossbow.OwnerId);ids.Add(CampfireOverwatchProfile.AmmoLotId);foreach(var id in crossbow.LoadedBoltLots)ids.Add(id);}
            foreach(var lot in s.AmmunitionLots.Where(x=>ids.Contains(x.Id)))owners.Add(lot.OwnerId);
            foreach(var item in s.PortableEquipment.Where(x=>ids.Contains(x.Id)||ids.Contains(x.LinkedId))){var current=item;var seen=new HashSet<string>(StringComparer.Ordinal);
                while(current!=null&&seen.Add(current.Id)){owners.Add(current.OwnerId);current=current.ParentId==""?null:s.PortableEquipment.SingleOrDefault(x=>x.Id==current.ParentId);}}
            return owners.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        }
        private static void ValidateExactMoves(Snapshot s)
        {
            var entry=s.SourceApproach.Entry;
            if(entry!=null)foreach(var edge in entry.Traversals){
                foreach(var move in s.TacticalMoves.Where(x=>x.ActorId==edge.ActorId&&x.Revision>entry.Revision).OrderBy(x=>x.Revision)){
                    Check(move.SourceApproachContext!=null,"An entry-edge continuation omitted exact movement provenance.");
                    if(move.Status==TacticalMoveStatus.Completed)break;
                }
            }
            foreach(var move in s.TacticalMoves.Where(x=>x.SourceApproachContext!=null)){
                var context=move.SourceApproachContext;var edge=entry?.Traversals.SingleOrDefault(x=>x.ActorId==move.ActorId);
                Check(edge!=null&&move.Revision>entry.Revision&&move.Kind==TacticalMoveKind.Ordinary&&move.FromX==edge.FromX&&move.FromY==edge.FromY,
                    "Exact tactical move lost its actual entry edge.");
                Check((move.ToX==edge.FromX&&move.ToY==edge.FromY)||(move.ToX==edge.ToX&&move.ToY==edge.ToY),"Exact continuation must choose one real edge endpoint.");
                RuleQuantity Coordinate(int origin,int destination){var fraction=edge.DistanceFeet.Scale(1,5);return destination>=origin?new RuleQuantity(origin)+fraction:new RuleQuantity(origin)-fraction;}
                RuleQuantity x=edge.FromX==edge.ToX?new RuleQuantity(edge.FromX):Coordinate(edge.FromX,edge.ToX);
                RuleQuantity y=edge.FromY==edge.ToY?new RuleQuantity(edge.FromY):Coordinate(edge.FromY,edge.ToY);
                var distance=move.ToX==edge.FromX&&move.ToY==edge.FromY?edge.DistanceFeet:new RuleQuantity(5)-edge.DistanceFeet;
                Check(context.FromX==x&&context.FromY==y&&distance>default(RuleQuantity)
                    &&Enumerable.Range(1,4).Any(factor=>context.CostFeet==distance.Scale(factor)),"Exact continuation changed its origin or required distance.");
                Check(!s.TacticalMoves.Any(prior=>prior.ActorId==move.ActorId&&prior.Revision>entry.Revision&&prior.Revision<move.Revision
                    &&prior.Status==TacticalMoveStatus.Completed),"Completed entry continuation was reused.");
                if(move.Status==TacticalMoveStatus.Completed)Check(move.CostPaid>=5&&move.CostPaid<=20&&move.CostPaid%5==0
                    &&context.CostFeet==distance.Scale(move.CostPaid/5),"Nominal movement record differs from exact charged distance.");
                bool laterCompletion=s.TacticalMoves.Any(later=>later.ActorId==move.ActorId&&later.Revision>move.Revision&&later.Status==TacticalMoveStatus.Completed);
                if(move.Status!=TacticalMoveStatus.Completed&&!laterCompletion){var live=s.WorldTraversals.SingleOrDefault(v=>v.ActorId==move.ActorId);
                    Check(live!=null&&live.StartedRevision==edge.StartedRevision&&live.FromX==edge.FromX&&live.FromY==edge.FromY
                        &&live.ToX==edge.ToX&&live.ToY==edge.ToY&&live.DistanceFeet==edge.DistanceFeet,"Uncompleted movement lost its exact physical position.");}
            }
        }
        private static void ValidateGroundPoses(Snapshot s)
        {
            var entry=s.SourceApproach.Entry;
            foreach(var pose in s.SourceApproach.GroundPoses){
                Check(entry!=null&&pose.Revision>=entry.Revision&&pose.Revision<=s.Revision
                    &&pose.At>=entry.At&&pose.At<=s.RuleClock,"Exact ground pose is outside its actual entry history.");
                var receipt=s.Receipts.SingleOrDefault(x=>x.Revision==pose.Revision);
                Check(receipt!=null,"Exact item drop lacks its actual causal receipt.");
                CommandHistory.Read(receipt);
                var edge=entry.Traversals.SingleOrDefault(x=>x.ActorId==pose.SourceActorId);
                Check(edge!=null&&edge.DistanceFeet>default(RuleQuantity)&&edge.DistanceFeet<new RuleQuantity(5),
                    "Exact item drop lacks a real partial entry edge.");
                var fraction=edge.DistanceFeet.Scale(1,5);
                RuleQuantity Coordinate(int from,int to)=>from==to?new RuleQuantity(from)
                    :to>from?new RuleQuantity(from)+fraction:new RuleQuantity(from)-fraction;
                Check(pose.X==Coordinate(edge.FromX,edge.ToX)&&pose.Y==Coordinate(edge.FromY,edge.ToY),
                    "Exact item drop differs from its source actor's retained position.");
                Check(!s.TacticalMoves.Any(m=>m.ActorId==pose.SourceActorId&&m.Revision>entry.Revision
                    &&m.Status==TacticalMoveStatus.Completed&&m.ResolvedRevision<=pose.Revision),
                    "An anchored actor reused an earlier exact entry pose for an item drop.");
                var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==pose.ItemId);
                var crossbow=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==pose.ItemId);
                Check(item!=null||crossbow!=null,"Exact ground pose has no real physical item.");
                if(item!=null)Check(item.CustodianId==pose.SourceActorId&&item.ParentId==""&&item.Placement==PortablePlacement.Ground
                    &&item.HeldHands==0&&item.GroundX==edge.FromX&&item.GroundY==edge.FromY,
                    "Exact ground item lost its grounded custody or legacy anchor carrier.");
                if(crossbow!=null)Check(crossbow.CustodianId==pose.SourceActorId&&crossbow.HeldBy==""&&crossbow.GripHands==0
                    &&crossbow.CellX==edge.FromX&&crossbow.CellY==edge.FromY,
                    "Exact ground crossbow lost its unheld custody or legacy anchor carrier.");
                var readiness=s.MeleeWeaponReadiness.SingleOrDefault(x=>x.ItemId==pose.ItemId);
                Check(readiness==null||readiness.Kind==WeaponReadinessKind.Ground,"Exact ground weapon remains readied.");
                Check(!s.Lives.Any(x=>x.HeldItems.Contains(pose.ItemId)),"Exact ground item is still held by a body.");
                // Actual prior held custody, drop consequence and later removal are
                // proved by canonical command replay; this current row grants no item.
            }
        }
        private static void Check(bool valid,string reason){if(!valid)throw new ArgumentException(reason);}
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            Check((s.SourceApproach!=null)==selected&&(!SelectedFingerprint(s.ContentFingerprint)||selected),"Approach profile/envelope mismatch.");
            if(!selected){Check(!s.TacticalMoves.Any(x=>x.SourceApproachContext!=null),"Exact movement context requires source133.");return;}
            var a=s.SourceApproach;
            Check(s.TestOnly&&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&s.WorldSchedule!=null
                &&s.WorldSchedule.Order.OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(Actors.OrderBy(x=>x,StringComparer.Ordinal)),"Approach calendar/roster mismatch.");
            // The common journal is ordered and dense. Prove uniqueness for
            // this pass before indexing. Retain the original lookup otherwise.
            bool dense=CampfireCompletionProfile.IsSelected(s);
            for(int i=0;dense&&i<s.Receipts.Length;i++)dense=s.Receipts[i].Revision==i+1L;
            Command Receipt(string id,long revision)
            {
                var r=dense&&revision>0&&revision<=s.Receipts.Length
                    ?s.Receipts[(int)revision-1]
                    :s.Receipts.SingleOrDefault(x=>x.Id==id&&x.Revision==revision);
                Check(r!=null&&r.Id==id&&r.Revision==revision&&revision<=s.Revision,"Approach cause lacks its actual receipt.");
                return reader.Read(r);
            }
            void At(RuleTime at){Check(at>=default(RuleTime)&&at<=s.RuleClock,"Approach event is outside the actual clock.");}
            Check((a.Phase==CampfireApproachPhase.SecuredPreparation)==(a.BeginRevision==0),"Approach phase lacks its begin cause.");
            if(a.BeginRevision!=0){var c=Receipt(a.BeginCommandId,a.BeginRevision);Check(c.Kind==CommandKind.BeginCampfireApproach&&c.Target==SceneId,"Invalid actual approach begin.");At(a.BeganAt.Value);}
            Check((a.Initiative!=null)==(a.Phase==CampfireApproachPhase.InitiativeChoice||a.Phase==CampfireApproachPhase.Combat),"Initiative phase mismatch.");
            Check((a.Entry!=null)==(a.Phase==CampfireApproachPhase.Combat),"Combat entry phase mismatch.");
            if(CampfireCompletionProfile.IsSelected(s)){
                if(a.Entry!=null&&!s.InventoryCombat)Check(HasClosedEncounter(s),"Missing actual source encounter exit.");
                else {
                    var capacity=CombatHistoryCapacity.For(s);
                    Check(capacity.WithinActiveBudget(s),
                        "Unsettled Campfire state spent the reserved exit history.");
                }
            }
            Check(a.Awareness.GroupBy(x=>x.ObserverId+"|"+x.ThreatId).All(g=>g.Count()==1),"Duplicate persistent threat awareness.");
            foreach(var x in a.Awareness){Receipt(x.CauseId,x.Revision);At(x.At);Check(x.Revision>=a.BeginRevision,"Awareness precedes locality.");}
            if(a.Initiative!=null){var i=a.Initiative;Receipt(i.CommandId,i.Revision);At(i.At);Check(i.Revision>=a.BeginRevision,"Initiative precedes approach.");}
            foreach(var limit in a.Awareness.Where(x=>x.Kind==SourceThreatEvidenceKind.SightEntryLimit)){
                Check(a.Initiative!=null&&limit.Revision==a.Initiative.Revision&&limit.At==a.Initiative.At&&limit.CauseId==a.Initiative.CommandId,
                    "Sight-entry-limit lost its exact initiating boundary.");
                var edges=a.Entry?.Traversals??s.WorldTraversals;
                Check(edges.Any(x=>(x.ActorId==limit.ObserverId||x.ActorId==limit.ThreatId)&&x.StartedRevision<=limit.Revision),
                    "Sight-entry-limit lacks the committed movement edge.");
                // This record deliberately supplies no ObserverKnowledge, direct sight,
                // Hidden removal or attack benefit. Those need their independent producer.
            }
            if(a.Entry!=null){var e=a.Entry;Receipt(e.CommandId,e.Revision);At(e.At);
                Check(e.Revision>=a.Initiative.Revision&&e.At==a.Initiative.At&&s.WorldSchedule.Id==e.EncounterCalendarId
                    &&s.WorldSchedule.Origin==e.At&&s.WorldSchedule.Order.SequenceEqual(e.Order),"Entry lost its actual rolled epoch.");
                var drawByActor=a.Draws.ToDictionary(x=>x.ActorId,StringComparer.Ordinal);
                for(int n=1;n<e.Order.Count;n++){var earlier=drawByActor[e.Order[n-1]];var later=drawByActor[e.Order[n]];
                    Check(earlier.Total>=later.Total,"Initiative order differs from its rolled totals.");
                    if(earlier.Total==later.Total){Check(!(Party.Contains(earlier.ActorId)&&Enemies.Contains(later.ActorId)),"NPC tie precedence changed.");
                        if(Enemies.Contains(earlier.ActorId)&&Enemies.Contains(later.ActorId))Check(StringComparer.Ordinal.Compare(earlier.ActorId,later.ActorId)<0,"NPC tie identity order changed.");}}
                bool playerTie=a.Draws.Where(x=>Party.Contains(x.ActorId)).GroupBy(x=>x.Total).Any(g=>g.Count()>1);
                if(playerTie){var choice=Receipt(e.CommandId,e.Revision);Check(choice.Kind==CommandKind.ResolveCampfireInitiativeTie&&choice.CampfireInitiativeTie!=null,"PC initiative tie lacks its actual priority choice.");
                    var priority=choice.CampfireInitiativeTie.ActorOrder.ToList();
                    foreach(var tied in a.Draws.Where(x=>Party.Contains(x.ActorId)).GroupBy(x=>x.Total).Where(g=>g.Count()>1))
                        Check(e.Order.Where(id=>tied.Any(x=>x.ActorId==id)).SequenceEqual(tied.OrderBy(x=>priority.IndexOf(x.ActorId)).Select(x=>x.ActorId)),"PC tie differs from its priority choice.");}
                foreach(var x in e.Actors)if(x.FirstEndRevision!=0){var c=Receipt(x.FirstEndCommandId,x.FirstEndRevision);Check(IsRegularEnd(s,c)&&c.Actor==x.ActorId&&x.FirstEndRevision>=e.Revision,"Invalid first-turn End.");}
            }
            if(a.Opening!=null){var o=a.Opening;var c=Receipt(o.CommandId,o.Revision);At(o.At);
                Check(c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening!=null&&c.CampfireOpening.Intent.Fingerprint==o.Intent.Fingerprint
                    &&c.CampfireOpening.Intent.Id==o.Intent.Id,"Opening intent differs from its declaration.");
                if(o.Status!=SourceOpeningIntentStatus.Pending){var resolved=Receipt(o.ResolutionCommandId,o.ResolvedRevision);
                    if(o.Status==SourceOpeningIntentStatus.Executed){Check(a.Entry!=null&&resolved.Id==o.Intent.Id,"Opening execution lost its original identity.");
                        string turn=resolved.Combat?.TurnId??resolved.Ranged?.TurnId??"campfire.unused.turn";
                        Check(new CampfireOpeningRequest(o.Intent).Rebind(resolved.ExpectedRevision,turn,resolved.Target).Fingerprint==resolved.Fingerprint,"Opening changed its choices.");}
                    else Check(resolved.Kind==CommandKind.DiscardCampfireOpening&&resolved.Target==o.CommandId&&resolved.Actor==o.Intent.Actor,"Opening discard lacks its actual explicit command.");}
            }
            foreach(var x in a.PreparedGroundUses){Receipt(x.CauseId,x.Revision);At(x.At);}
            foreach(var x in a.Activities){var c=Receipt(x.Command.Id,x.Revision);At(x.StartedAt);Check(c.Fingerprint==x.Command.Fingerprint,"Activity changed its actual command.");
                var epoch=WorldTiming.FindEpoch(s,x.CalendarId);Check(epoch!=null,"Activity epoch is missing.");
                bool action=c.Kind==CommandKind.ReloadRepeatingCrossbow||c.Kind==CommandKind.DoffPortableShield||c.Kind==CommandKind.EquipPortableItem||c.Kind==CommandKind.Hide||c.Kind==CommandKind.Search;
                bool bonus=c.Kind==CommandKind.ApplyPreparedPoison;
                bool handling=c.Kind==CommandKind.HandleMeleeWeapon||c.Kind==CommandKind.HandlePortableEquipment;
                Check(Party.Contains(c.Actor)&&(action||bonus||handling)&&x.ActionPaid==action&&x.BonusActionPaid==bonus
                    &&x.DueAt==x.StartedAt.AddSeconds(action||bonus?6:1),"Activity cost/duration differs from its approved operation.");
                Check(x.IntervalStart==epoch.LatestStart(c.Actor,epoch.SlotAt(x.StartedAt)),"Activity lost its actual interval identity.");
                if(action||bonus)Check(x.IntervalStart>=0&&x.StartedAt==epoch.Start(x.IntervalStart),"Full-interval activity did not begin at its own Start.");
                if(x.Status!=SourceApproachActivityStatus.Pending){Receipt(x.EndCommandId,x.EndRevision);At(x.EndedAt.Value);}}
            ValidateExactMoves(s);
            ValidateGroundPoses(s);
            // Detection positions, action reservations, surprise, initiative modifiers/ties,
            // actual visibility and opening invalidation are checked by canonical policy replay.
        }
    }
}
