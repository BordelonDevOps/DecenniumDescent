from pathlib import Path
import uuid
root=Path.cwd(); lab=root/'engine/com.decennium.foundation/Laboratory/Model'
def edit(name,fn):
 p=lab/name;b=p.read_bytes();t=b.decode();e='\r\n' if b'\r\n' in b else '\n';v=fn(t.replace('\r\n','\n'));p.write_bytes(v.replace('\n',e).encode())
def rep(t,a,b):
 assert t.count(a)==1,(a,t.count(a))
 return t.replace(a,b)
def scenario(t):
 t=rep(t,'        public static Authority PlayerAuthority()', '        public static TestOnlySharedWorldPolicy CreateSmitePolicy(uint seed=1)\n            =>CreateLayOnHandsPolicy(seed).EnableSourceCampfireSmite();\n        public static Authority PlayerAuthority()')
 t=rep(t,'            return s;\n        }','            if(sourceCampfireSmite)s.SourceSmite=new SourceSmiteRecord(CampfireSourceRosterContent.Paladin,\n                "paladin",s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin").Revision);\n            return s;\n        }')
 t=rep(t,'            ||sourceCampfireLayOnHands&&kind==CommandKind.UseLayOnHands','            ||sourceCampfireLayOnHands&&kind==CommandKind.UseLayOnHands\n            ||sourceCampfireSmite&&(kind==CommandKind.ResolveMercifulSmite||kind==CommandKind.AllocateMercifulSmiteHealing)')
 t=rep(t,'            if(sourceCampfireHealing) {\n                foreach(var command in DiscoverSourceHealing(s,actor))yield return command;', '            if(sourceCampfireSmite) {\n                foreach(var command in DiscoverSourceSmite(s,authority,actor))yield return command;\n                if(s.SourceSmite.PendingHit!=null||CampfireSmiteProfile.PendingAllocation(s)!=null)yield break;\n            }\n            if(sourceCampfireHealing) {\n                foreach(var command in DiscoverSourceHealing(s,actor))yield return command;')
 return t
edit('CampfireSourceScenario.cs',scenario)
def assess(t):
 t=rep(t,'                || kind == CommandKind.UseDivineInvocation || kind == CommandKind.UseConsecrate || kind == CommandKind.UseLayOnHands','                || kind == CommandKind.UseDivineInvocation || kind == CommandKind.UseConsecrate || kind == CommandKind.UseLayOnHands\n                || kind == CommandKind.ResolveMercifulSmite || kind == CommandKind.AllocateMercifulSmiteHealing')
 t=rep(t,'                case CommandKind.UseLayOnHands: return SourceLayOnHandsConstraintV1(current,command);','                case CommandKind.UseLayOnHands: return SourceLayOnHandsConstraintV1(current,command);\n                case CommandKind.ResolveMercifulSmite:\n                case CommandKind.AllocateMercifulSmiteHealing: return SourceSmiteConstraintV1(current,command);')
 t=rep(t,'            if(CampfireHealingProfile.IsSelected(s)&&s.MercyPending!=null&&c.Kind!=CommandKind.SelectMercyBeneficiaries)','            var smite=SourceSmiteOpeningConstraint(s,c);if(smite!=null)return smite;\n            if(CampfireHealingProfile.IsSelected(s)&&s.MercyPending!=null&&c.Kind!=CommandKind.SelectMercyBeneficiaries)')
 return t
edit('SharedCommandAssessmentV1.cs',assess)
edit('SharedWorldCommandQueries.cs',lambda t:rep(t,'            if (c.Kind == CommandKind.UseLayOnHands) return QuerySourceLayOnHands(s,c);','            if (c.Kind == CommandKind.UseLayOnHands) return QuerySourceLayOnHands(s,c);\n            if (c.Kind == CommandKind.ResolveMercifulSmite || c.Kind == CommandKind.AllocateMercifulSmiteHealing) return QuerySourceSmite(s,c);'))
edit('TestOnlySharedWorldPolicy.cs',lambda t:rep(t,'            if (c.Kind == CommandKind.UseLayOnHands) return ResolveSourceLayOnHandsFailureV1(s,c);','            if (c.Kind == CommandKind.UseLayOnHands) return ResolveSourceLayOnHandsFailureV1(s,c);\n            if (c.Kind == CommandKind.ResolveMercifulSmite) return ResolveSourceSmiteElectionFailureV1(s,c);\n            if (c.Kind == CommandKind.AllocateMercifulSmiteHealing) return ResolveSourceSmiteHealingFailureV1(s,c);'))
edit('SharedWorldCombatPolicy.cs',lambda t:rep(t,'            =>s.MercyPending!=null||PendingSanctuary(s)!=null', '            =>s.SourceSmite?.PendingHit!=null||CampfireSmiteProfile.PendingAllocation(s)!=null\n            ||s.MercyPending!=null||PendingSanctuary(s)!=null'))
def tactical(t):
 t=rep(t,'string technique,out TacticalAttackEffects effects)\n        {\n            effects=ForAttack','string technique,out TacticalAttackEffects effects,long? originalAttackRevision=null)\n        {\n            long attackRevision=originalAttackRevision??checked(s.Revision+1);\n            effects=ForAttack')
 # Only this method changes the consumed chronology; all previous callers retain their original default.
 start=t.index('        internal static NativeResolutionFailureV1 CaptureAndConsumeFailureV1')
 end=t.index('        public static void ApplyHit',start)
 block=t[start:end].replace('x.Resolve(SoldierTacticalEffectStatus.Consumed,s.Revision+1,attackId)','x.Resolve(SoldierTacticalEffectStatus.Consumed,attackRevision,attackId)').replace('x.Resolve(TacticalAssessmentStatus.Consumed,s.Revision+1,attackId)','x.Resolve(TacticalAssessmentStatus.Consumed,attackRevision,attackId)')
 return t[:start]+block+t[end:]
edit('SoldierTacticalFeatures.cs',tactical)
def attacks(t):
 t=rep(t,'RolledDamage result,MeleeDamageProvenance provenance=null)\n            =>new CombatDamageRoll(dice,total,diceWords,seed,result.NextRandomState,result.WordsConsumed,result.WoundRoll?.Natural??0,result.InjuryD6??0,result.StableD4??0,provenance);',
 'RolledDamage result,MeleeDamageProvenance provenance=null,SourceSmiteDamageRecord smite=null)\n            =>new CombatDamageRoll(dice,total,diceWords,seed,result.NextRandomState,result.WordsConsumed,result.WoundRoll?.Natural??0,result.InjuryD6??0,result.StableD4??0,provenance,smite);')
 t=rep(t,'            facts=new MeleeAttackFactsV1{Request=request,Unarmed=unarmed,CreatureAttack=creatureAttack,Weapon=weapon,SourceWeapon=sourceWeapon,Attacker=attacker,Target=target};',
 '            var smiteCapacity=TestOnlySharedWorldPolicy.SourceSmiteAttackCapacity(s,c,false);if(smiteCapacity!=null)return smiteCapacity;\n            facts=new MeleeAttackFactsV1{Request=request,Unarmed=unarmed,CreatureAttack=creatureAttack,Weapon=weapon,SourceWeapon=sourceWeapon,Attacker=attacker,Target=target};')
 t=rep(t,'            NativeResolutionFailureV1 captureFailure=SoldierTacticalFeatures.CaptureAndConsumeFailureV1(s,attackId,c.Actor,c.Target,"",out _);if(captureFailure!=null)return captureFailure;\n','')
 split='            ConsecrationRules.RecordAttack(s,attackId,c.Actor,modifier);\n            if(sourceWeapon!=null)TestOnlySharedWorldPolicy.SourceMeleeSetGrip(s,sourceWeapon.Item.Id,sourceWeapon.Hands);\n            uint next=roll.NextRandomState;CombatDamageRoll damage;bool pending=false;'
 replacement='''            if(hit.Hit&&TestOnlySharedWorldPolicy.SourceSmiteCanOffer(s,c,opportunity)) {
                TestOnlySharedWorldPolicy.SourceMeleeSetGrip(s,sourceWeapon.Item.Id,sourceWeapon.Hands);
                TestOnlySharedWorldPolicy.OpenSourceSmiteHit(s,c,attackId,attack,sourceWeapon.Source(otherAttack,
                    ActiveStance(s,c.Actor)?.Kind==CombatStance.Aggressive?2:0),sourceWeapon.DieSides,target);
                return null;
            }
            return CompleteMeleeDamage(s,c,opportunity,facts,attackId,s.Revision+1,attack,advantage,disadvantage,otherAttack);
        }

        internal static NativeCommandConstraintV1 AssessSourceSmiteResume(Snapshot s,SourceSmiteOfferRecord offer)
        {
            var command=new Command(offer.CommandId,offer.ActorId,offer.Revision-1,CommandKind.AttackMeleeWeapon,
                offer.TargetId,combat:offer.Request);
            // The original Action is already paid. Recheck unchanged physical facts, not another Action.
            var failure=AssessMeleeAttackConstraintV1(s,command,out var facts,smiteContinuation:true);if(failure!=null)return failure;
            if(facts.SourceWeapon==null||facts.SourceWeapon.DieSides!=offer.WeaponDieSides
                ||!facts.SourceWeapon.Source(offer.WeaponSource.OtherAttackModifier,offer.WeaponSource.OtherDamageModifier).SameAs(offer.WeaponSource)
                ||facts.SourceWeapon.Item.OwnerId!=offer.WeaponOwnerId||facts.SourceWeapon.Item.CustodianId!=offer.WeaponCustodianId
                ||!facts.Target.SameAs(offer.TargetBefore)||s.RandomState!=offer.Attack.RandomAfter)
                return TestOnlySharedWorldPolicy.SourceSmiteConstraint("MercifulSmiteFrozenFactsChanged");
            return null;
        }
        internal static NativeResolutionFailureV1 ResumeSourceSmite(Snapshot s,SourceSmiteOfferRecord offer,int rpPaid)
        {
            var failure=AssessSourceSmiteResume(s,offer);if(failure!=null)return failure;
            var c=new Command(offer.CommandId,offer.ActorId,offer.Revision-1,CommandKind.AttackMeleeWeapon,
                offer.TargetId,combat:offer.Request);
            failure=AssessMeleeAttackConstraintV1(s,c,out var facts,smiteContinuation:true);if(failure!=null)return failure;
            return CompleteMeleeDamage(s,c,false,facts,offer.AttackId,offer.Revision,offer.Attack,false,false,
                offer.WeaponSource.OtherAttackModifier,offer,rpPaid);
        }
        private static NativeResolutionFailureV1 CompleteMeleeDamage(Snapshot s,Command c,bool opportunity,
            MeleeAttackFactsV1 facts,string attackId,long attackRevision,CombatAttackRoll attack,
            bool advantage,bool disadvantage,int otherAttack,SourceSmiteOfferRecord smiteOffer=null,int smiteRp=0)
        {
            var request=facts.Request;bool unarmed=facts.Unarmed,creatureAttack=facts.CreatureAttack;
            var weapon=facts.Weapon;var sourceWeapon=facts.SourceWeapon;var attacker=facts.Attacker;var target=facts.Target;
            var attackerFacts=ActorNumericFacts.ForActor(s,c.Actor);
            int strengthModifier=attackerFacts.AbilityModifier(CharacterAbility.Strength);
            bool critical=attack.Critical;
            NativeResolutionFailureV1 captureFailure=SoldierTacticalFeatures.CaptureAndConsumeFailureV1(
                s,attackId,c.Actor,c.Target,"",out _,attackRevision);if(captureFailure!=null)return captureFailure;
            ConsecrationRules.RecordAttack(s,attackId,c.Actor,attack.Modifier);
            if(sourceWeapon!=null)TestOnlySharedWorldPolicy.SourceMeleeSetGrip(s,sourceWeapon.Item.Id,sourceWeapon.Hands);
            uint next=attack.RandomAfter;CombatDamageRoll damage;bool pending=false;'''
 t=rep(t,split,replacement)
 # Original hit-only block now belongs to the shared continuation.
 start=t.index('        private static NativeResolutionFailureV1 CompleteMeleeDamage')
 end=t.index('        internal static string ResolveReadyAttack',start)
 b=t[start:end].replace('if(hit.Hit)','if(attack.Hit)')
 b=rep(b,'                total=SharedTypedDamage.Resolve(s,attackId,c.Target,sourceWeapon?.DamageType??(creatureAttack?"fire":"bludgeoning"),total,ignoredFlatReduction:ignored).Effective;',
 '''                SourceSmiteDamageRecord smite=null;
                if(smiteOffer!=null&&smiteRp>0) {
                    smite=SourceSmiteDamageRules.RollAndResolve(s,smiteOffer,smiteRp,total,next);
                    next=smite.RandomAfter;words=checked(words+smite.WordsConsumed);total=smite.CombinedEffective;
                } else total=SharedTypedDamage.Resolve(s,attackId,c.Target,sourceWeapon?.DamageType??(creatureAttack?"fire":"bludgeoning"),total,ignoredFlatReduction:ignored).Effective;''')
 b=rep(b,'                damage=DamageRecord(dice,total,words,next,result,provenance);next=result.NextRandomState;pending=result.Pending!=null;',
 '''                if(smite!=null&&result.Pending==null)smite=SourceSmiteDamageRules.Complete(smite,result.Outcome);
                damage=DamageRecord(dice,total,words,next,result,provenance,smite);next=result.NextRandomState;pending=result.Pending!=null;''')
 b=b.replace('new PressRecord(c.Actor,c.Target,s.Revision+1,','new PressRecord(c.Actor,c.Target,attackRevision,')
 b=b.replace('new MeleeAttackRecord(attackId,s.Revision+1,pending?0:s.Revision+1,','new MeleeAttackRecord(attackId,attackRevision,pending?0:s.Revision+1,')
 t=t[:start]+b+t[end:]
 # Skip capacity only for the exact retained continuation; regular attack checks still reserve it.
 t=rep(t,'private static NativeCommandConstraintV1 AssessMeleeAttackConstraintV1(Snapshot s,Command c,out MeleeAttackFactsV1 facts)',
 'private static NativeCommandConstraintV1 AssessMeleeAttackConstraintV1(Snapshot s,Command c,out MeleeAttackFactsV1 facts,bool smiteContinuation=false)')
 t=rep(t,'var smiteCapacity=TestOnlySharedWorldPolicy.SourceSmiteAttackCapacity(s,c,false);','var smiteCapacity=smiteContinuation?null:TestOnlySharedWorldPolicy.SourceSmiteAttackCapacity(s,c,false);')
 t=rep(t,'!d.SameAs(DamageRecord(d.Dice.ToArray(),d.Total,d.DiceWords,d.EffectsSeed,prior,d.Provenance))','!d.SameAs(DamageRecord(d.Dice.ToArray(),d.Total,d.DiceWords,d.EffectsSeed,prior,d.Provenance,d.Smite))')
 t=rep(t,'DamageRecord(d.Dice.ToArray(),d.Total,d.DiceWords,d.EffectsSeed,result,d.Provenance),pending.Opportunity,pending.PressInstruction)',
 'DamageRecord(d.Dice.ToArray(),d.Total,d.DiceWords,d.EffectsSeed,result,d.Provenance,\n                    d.Smite==null?null:SourceSmiteDamageRules.Complete(d.Smite,result.Outcome)),pending.Opportunity,pending.PressInstruction)')
 t=rep(t,'            TestOnlySharedWorldPolicy.SettleSpellDamage(s,pending.TargetId,pending.AttackerId,c.Id,d.Total);return null;',
 '            TestOnlySharedWorldPolicy.SettleSpellDamage(s,pending.TargetId,pending.AttackerId,c.Id,d.Total);\n            TestOnlySharedWorldPolicy.FinishSourceSmiteWithoutRecipients(s,c);return null;')
 return t
edit('TestOnlyClubAttackPolicy.cs',attacks)
meta=lab/'SourceCampfireSmite.cs.meta'
assert not meta.exists();meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n',newline='\n')
print('Root Smite integration written; not compiled or accepted.')
