using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Source-built Tactical Reposition. Existing receipts, route records and feature
    /// runtime own its history; exact historical Speed and route costs use canonical policy replay.</summary>
    public static class CampfireRepositionProfile
    {
        public const string Prefix="TEST_ONLY.campfire-repos-v1-";
        public const byte Marker=0xD2;
        public const string OwnerId=CampfireTechniquesProfile.OwnerId;
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireHazardProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsCommand(CommandKind kind)=>kind==CommandKind.ActivateTacticalReposition||kind==CommandKind.TacticalRepositionStep;
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)&&actor==OwnerId
            &&s.CharacterFeatureGrants.Any(g=>g.ActorId==actor&&g.FeatureId==CharacterFeatureIds.TacticalReposition
                &&g.ClassName=="Soldier"&&g.ClassLevel==2&&g.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection
                &&CampfireGenesisProfile.ValidGrant(s,g));
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            if(!IsSelected(s)||!IsCommand(c.Kind))return null;
            if(c.Actor!=OwnerId||!Validation.ValidId(c.Target)
                ||c.Kind==CommandKind.ActivateTacticalReposition&&(c.X!=0||c.Y!=0)
                ||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null
                ||c.IntimidatingPresence!=null||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null
                ||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null
                ||c.MercifulSmite!=null||c.SmiteHealing!=null||c.PoisonApply!=null)
                return new NativeCommandConstraintV1("UnexpectedSourceRepositionPayload","engine/com.decennium.foundation/Runtime/Core/CampfireRepositionProfile.cs",21);
            return null;
        }
        private static void Check(bool valid,string message){if(!valid)throw new ArgumentException(message);}
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            Check(!SelectedFingerprint(s.ContentFingerprint)||selected,"Source Reposition requires source genesis.");
            if(!selected)return;
            Check(s.TestOnly&&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&s.WorldSchedule!=null&&Owns(s,OwnerId),
                "Source Reposition lost its actual level2 selection.");
            var commands=s.Receipts.Select(x=>new {Row=x,Command=reader.Read(x)}).ToArray();
            int TurnAt(long revision) {
                var encounter=EncounterHistory.AtRevision(s,revision);
                Check(encounter!=null,"Source Reposition has no actual encounter.");
                int index=-1;
                for(int i=0;i<encounter.StartRevisions.Count;i++)if(encounter.StartRevisions[i]<=revision)index=i;
                Check(index>=0,"Source Reposition precedes the actual encounter Start.");
                return encounter.ObservedOrdinals[index];
            }
            var activations=commands.Where(x=>x.Command.Kind==CommandKind.ActivateTacticalReposition)
                .OrderBy(x=>x.Row.Revision).Select(x=>new {x.Row,x.Command,Turn=TurnAt(x.Row.Revision)}).ToArray();
            foreach(var use in commands.Where(x=>IsCommand(x.Command.Kind))) {
                var c=use.Command;int turn=TurnAt(use.Row.Revision);var encounter=EncounterHistory.AtRevision(s,use.Row.Revision);
                Check(PayloadConstraintV1(s,c)==null&&Owns(s,c.Actor)&&EncounterHistory.MatchesTurn(encounter,turn,OwnerId)
                    &&c.Target==encounter.Id+".turn."+turn.ToString(CultureInfo.InvariantCulture),
                    "Source Reposition lost its actual owner turn or request.");
                if(c.Kind==CommandKind.ActivateTacticalReposition) {
                    Check(!commands.Any(x=>x.Command.Actor==OwnerId&&(x.Command.Kind==CommandKind.SniperShot||x.Command.Kind==CommandKind.DesignateOverwatch)
                        &&TurnAt(x.Row.Revision)==turn),"Source Reposition reused a paid Sniper or Overwatch Bonus Action.");
                    continue;
                }
                var move=s.TacticalMoves.SingleOrDefault(x=>x.Revision==use.Row.Revision&&x.Kind==TacticalMoveKind.TacticalReposition);
                Check(move!=null&&move.ActorId==OwnerId&&move.TurnOrdinal==turn&&move.ToX==c.X&&move.ToY==c.Y
                    &&move.Status==TacticalMoveStatus.Completed&&move.ResolvedRevision==use.Row.Revision
                    &&move.Reactors.Count==0&&move.ResponseIndex==0&&move.CostPaid>0
                    &&move.ParentPressOffer==""&&move.ParentCommandStepOffer==""&&move.ParentDefensiveFormationId==""
                    &&activations.Any(x=>x.Turn==turn&&x.Row.Revision<use.Row.Revision),
                    "Source Reposition step lost its paid activation, completed route or no-OA identity.");
            }
            foreach(var move in s.TacticalMoves.Where(x=>x.Kind==TacticalMoveKind.TacticalReposition))
                Check(commands.Count(x=>x.Row.Revision==move.Revision&&x.Command.Kind==CommandKind.TacticalRepositionStep)==1,
                    "Source Reposition movement has no actual step receipt.");
            var runtime=s.CharacterFeatureRuntime.Single(x=>x.ActorId==OwnerId);int count=s.WorldSchedule.Order.Count;
            for(int i=1;i<activations.Length;i++)
                Check((long)activations[i].Turn-activations[i-1].Turn>=2L*count,"Source Reposition was activated before Recharge2 elapsed.");
            int remaining=activations.Length==0?0:(int)Math.Max(0L,2-(runtime.LastRegularStart-(long)activations.Last().Turn)/count);
            Check(runtime.RepositionRechargeRemaining==remaining,"Source Reposition recharge differs from actual activation and owner Starts.");
            var active=activations.LastOrDefault();
            bool open=active!=null&&s.InventoryCombat&&s.Encounter!=null&&s.Encounter.CurrentActor==OwnerId
                &&s.Encounter.TurnOrdinal==active.Turn&&!commands.Any(x=>x.Row.Revision>active.Row.Revision&&x.Command.Kind==CommandKind.EndRegularTurn
                    &&x.Command.Actor==OwnerId&&x.Command.Target==active.Command.Target);
            Check(runtime.RepositionTurnOrdinal==(open?active.Turn:-1),"Source Reposition budget lifetime differs from actual activation and own End.");
            if(open) {
                long paid=s.TacticalMoves.Where(x=>x.Kind==TacticalMoveKind.TacticalReposition&&x.TurnOrdinal==active.Turn).Sum(x=>x.CostPaid);
                Check(!runtime.BonusActionAvailable&&!s.BonusActions.Single(x=>x.ActorId==OwnerId).Available
                    &&checked(runtime.RepositionBudgetRemaining+paid)>0,"Source Reposition lost its paid Bonus Action or positive initial allowance.");
            }
            // The DTO deliberately does not invent a historical Speed field. The selected
            // policy's existing canonical replay recomputes speed/2 at activation, per-step
            // terrain costs, physical changes and ordinary movement without a second replay.
        }
    }
}
