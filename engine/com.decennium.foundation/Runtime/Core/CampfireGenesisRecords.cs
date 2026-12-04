using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Content provenance only. A source binding is not an authority grant.</summary>
    public sealed class CampfireSourceBinding
    {
        public string Id { get; }
        public string Revision { get; }
        public string Path { get; }
        public string Sha256 { get; }
        public CampfireSourceBinding(string id,string revision,string path,string sha256)
        {
            if(!Validation.ValidId(id)||!CreatureActorRecord.Hex(revision,40)||!CreatureActorRecord.Hex(sha256,64)
                ||string.IsNullOrEmpty(path)||path.Length>512||path.Any(c=>c<32||c>126))
                throw new ArgumentException("Invalid Campfire source binding.");
            Id=id;Revision=revision;Path=path;Sha256=sha256;
        }
    }

    /// <summary>One authored creation step, never an earned advancement or command receipt.</summary>
    public sealed class CampfireBuildLevel
    {
        public int Ordinal { get; }
        public string ClassName { get; }
        public int ClassLevel { get; }
        public int BaseHp { get; }
        public IReadOnlyList<int> AbilitiesBefore { get; }
        public IReadOnlyList<int> AbilitiesAfter { get; }
        public IReadOnlyList<string> SelectedGrantIds { get; }
        public IReadOnlyList<string> AutomaticGrantIds { get; }
        public CampfireBuildLevel(int ordinal,string className,int classLevel,int baseHp,IEnumerable<int> abilitiesBefore,
            IEnumerable<int> abilitiesAfter,IEnumerable<string> selectedGrantIds,IEnumerable<string> automaticGrantIds=null)
        {
            if(ordinal<1||ordinal>20||classLevel<1||classLevel>20||baseHp<1||baseHp>100
                ||!Validation.ValidId(className))throw new ArgumentException("Invalid Campfire build level.");
            Ordinal=ordinal;ClassName=className;ClassLevel=classLevel;BaseHp=baseHp;
            AbilitiesBefore=CampfireGenesisProfile.Scores(abilitiesBefore);AbilitiesAfter=CampfireGenesisProfile.Scores(abilitiesAfter);
            SelectedGrantIds=CampfireGenesisProfile.Ids(selectedGrantIds,64);
            AutomaticGrantIds=CampfireGenesisProfile.Ids(automaticGrantIds??Array.Empty<string>(),64);
            if(SelectedGrantIds.Intersect(AutomaticGrantIds,StringComparer.Ordinal).Any())
                throw new ArgumentException("A creation grant cannot be both selected and automatic.");
        }
    }

    public sealed class CampfireCharacterGenesis
    {
        public string ActorId { get; }
        public string ProfileId { get; }
        public string AncestryId { get; }
        public string BackgroundId { get; }
        public string SubclassId { get; }
        public string Size { get; }
        public int WalkingSpeed { get; }
        public IReadOnlyList<int> StartingAbilities { get; }
        public IReadOnlyList<CampfireBuildLevel> Levels { get; }
        public IReadOnlyList<string> SourceBindingIds { get; }
        public IReadOnlyList<string> TrainingIds { get; }
        public CampfireCharacterGenesis(string actorId,string profileId,string ancestryId,string backgroundId,string subclassId,
            string size,int walkingSpeed,IEnumerable<int> startingAbilities,IEnumerable<CampfireBuildLevel> levels,
            IEnumerable<string> sourceBindingIds,IEnumerable<string> trainingIds)
        {
            if(new[]{actorId,profileId,ancestryId,backgroundId,subclassId}.Any(x=>!Validation.ValidId(x))
                ||(size!="Small"&&size!="Medium")||walkingSpeed<0||walkingSpeed>1000)
                throw new ArgumentException("Invalid Campfire character genesis.");
            var rows=levels?.ToArray();
            if(rows==null||rows.Length!=4||rows.Any(x=>x==null)
                ||!rows.Select(x=>x.Ordinal).SequenceEqual(Enumerable.Range(1,rows.Length)))
                throw new ArgumentException("Campfire requires four chronological creation levels.");
            StartingAbilities=CampfireGenesisProfile.Scores(startingAbilities);
            var before=StartingAbilities;
            var attained=new Dictionary<string,int>(StringComparer.Ordinal);
            foreach(var level in rows) {
                int prior=attained.TryGetValue(level.ClassName,out var count)?count:0;
                if(level.ClassLevel!=prior+1||!level.AbilitiesBefore.SequenceEqual(before))
                    throw new ArgumentException("Discontinuous Campfire creation chronology.");
                attained[level.ClassName]=level.ClassLevel;before=level.AbilitiesAfter;
            }
            ActorId=actorId;ProfileId=profileId;AncestryId=ancestryId;BackgroundId=backgroundId;SubclassId=subclassId;
            Size=size;WalkingSpeed=walkingSpeed;Levels=Array.AsReadOnly(rows);
            SourceBindingIds=CampfireGenesisProfile.Ids(sourceBindingIds,64);TrainingIds=CampfireGenesisProfile.Ids(trainingIds,128);
            if(SourceBindingIds.Count==0)throw new ArgumentException("A character requires source bindings.");
        }
    }

    /// <summary>Explicit initial allocation, not a purchase, preparation, reload or resource-restoration event.</summary>
    public sealed class CampfireInitialAllocation
    {
        public string Id { get; }
        public string ActorId { get; }
        public string Kind { get; }
        public string ProfileId { get; }
        public RuleQuantity Quantity { get; }
        public string Unit { get; }
        public string SourceBindingId { get; }
        public string ParentId { get; }
        public string Placement { get; }
        public CampfireInitialAllocation(string id,string actorId,string kind,string profileId,RuleQuantity quantity,string unit,
            string sourceBindingId,string parentId="",string placement="")
        {
            if(new[]{id,actorId,kind,profileId,unit,sourceBindingId}.Any(x=>!Validation.ValidId(x))
                ||parentId!=""&&!Validation.ValidId(parentId)||placement!=""&&!Validation.ValidId(placement))
                throw new ArgumentException("Invalid Campfire authored allocation.");
            Id=id;ActorId=actorId;Kind=kind;ProfileId=profileId;Quantity=quantity;Unit=unit;SourceBindingId=sourceBindingId;
            ParentId=parentId;Placement=placement;
        }
    }

    public sealed class CampfireGenesisRecord
    {
        public IReadOnlyList<CampfireSourceBinding> Sources { get; }
        public IReadOnlyList<CampfireCharacterGenesis> Characters { get; }
        public IReadOnlyList<CreatureActorRecord> Creatures { get; }
        public IReadOnlyList<CampfireInitialAllocation> Allocations { get; }
        public CampfireGenesisRecord(IEnumerable<CampfireSourceBinding> sources,IEnumerable<CampfireCharacterGenesis> characters,
            IEnumerable<CreatureActorRecord> creatures,IEnumerable<CampfireInitialAllocation> allocations)
        {
            var bindings=sources?.ToArray();var builds=characters?.ToArray();var enemies=creatures?.ToArray();var initial=allocations?.ToArray();
            if(bindings==null||bindings.Length<1||bindings.Length>128||bindings.Any(x=>x==null)
                ||builds==null||builds.Length!=4||builds.Any(x=>x==null)||enemies==null||enemies.Length!=6||enemies.Any(x=>x==null)
                ||initial==null||initial.Length>512||initial.Any(x=>x==null))throw new ArgumentException("Invalid Campfire genesis collections.");
            var actors=builds.Select(x=>x.ActorId).Concat(enemies.Select(x=>x.ActorId)).ToArray();
            if(bindings.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=bindings.Length
                ||actors.Distinct(StringComparer.Ordinal).Count()!=10||initial.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=initial.Length
                ||builds.Any(x=>x.SourceBindingIds.Any(id=>!bindings.Any(b=>b.Id==id)))
                ||enemies.Any(x=>!bindings.Any(b=>b.Revision==x.SourceRevision&&b.Path==x.SourcePath&&b.Sha256==x.SourceSha256))
                ||initial.Any(x=>!actors.Contains(x.ActorId,StringComparer.Ordinal)||!bindings.Any(b=>b.Id==x.SourceBindingId)))
                throw new ArgumentException("Invalid Campfire genesis references.");
            Sources=Array.AsReadOnly(bindings.OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray());
            Characters=Array.AsReadOnly(builds.OrderBy(x=>x.ActorId,StringComparer.Ordinal).ToArray());
            Creatures=Array.AsReadOnly(enemies.OrderBy(x=>x.ActorId,StringComparer.Ordinal).ToArray());
            Allocations=Array.AsReadOnly(initial.OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray());
        }
    }

    /// <summary>A live balance funded once by an explicit authored allocation; capacity alone never funds it.</summary>
    public sealed class CampfireResourcePoolRecord
    {
        public string ActorId { get; }
        public string ResourceId { get; }
        public int Maximum { get; }
        public int Current { get; }
        public string FundingId { get; }
        public int InitialAmount { get; }
        public long FundingRevision => 0;
        public CampfireResourcePoolRecord(string actorId,string resourceId,int maximum,int current,string fundingId,int initialAmount)
        {
            if(!Validation.ValidId(actorId)||!Validation.ValidId(resourceId)||!Validation.ValidId(fundingId)
                ||maximum<0||current<0||current>maximum||initialAmount<0||initialAmount>maximum)
                throw new ArgumentException("Invalid source-built resource balance.");
            ActorId=actorId;ResourceId=resourceId;Maximum=maximum;Current=current;FundingId=fundingId;InitialAmount=initialAmount;
        }
        public CampfireResourcePoolRecord Pay(int amount)
        {
            if(amount<0||amount>Current)throw new ArgumentException("Insufficient source resource balance.");
            return new CampfireResourcePoolRecord(ActorId,ResourceId,Maximum,Current-amount,FundingId,InitialAmount);
        }
    }

    public static class CampfireGenesisProfile
    {
        public const string Prefix="TEST_ONLY.campfire-source-v1-";
        public const byte Marker=0xC7;
        public static bool SelectedFingerprint(string fingerprint)=>fingerprint!=null&&(fingerprint.StartsWith(Prefix,StringComparison.Ordinal)||CampfireMeleeProfile.SelectedFingerprint(fingerprint));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&s.ContentFingerprint!=null
            &&SelectedFingerprint(s.ContentFingerprint);
        public static CampfireCharacterGenesis Character(Snapshot s,string actor)
            =>IsSelected(s)?s.CampfireGenesis.Characters.SingleOrDefault(x=>x.ActorId==actor):null;
        public static bool ValidGrant(Snapshot s,CharacterFeatureGrantRecord grant)
        {
            if(grant==null||grant.GrantedRevision!=0||grant.MilestoneId!="")return false;
            var build=Character(s,grant.ActorId);
            if(build==null)return false;
            var level=build.Levels.SingleOrDefault(x=>x.ClassName==grant.ClassName&&x.ClassLevel==grant.ClassLevel);
            return level!=null&&(grant.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection&&level.SelectedGrantIds.Contains(grant.FeatureId,StringComparer.Ordinal)
                ||grant.Origin==CharacterFeatureGrantOrigin.SourceBuildAutomatic&&level.AutomaticGrantIds.Contains(grant.FeatureId,StringComparer.Ordinal));
        }
        internal static IReadOnlyList<int> Scores(IEnumerable<int> scores)
        {
            var values=scores?.ToArray();
            if(values==null||values.Length!=6||values.Any(x=>x<1||x>100))throw new ArgumentException("Invalid Campfire ability scores.");
            return Array.AsReadOnly(values);
        }
        internal static IReadOnlyList<string> Ids(IEnumerable<string> ids,int maximum)
        {
            var values=ids?.ToArray();
            if(values==null||values.Length>maximum||values.Any(x=>!Validation.ValidId(x))
                ||values.Distinct(StringComparer.Ordinal).Count()!=values.Length)throw new ArgumentException("Invalid Campfire identifiers.");
            return Array.AsReadOnly(values.OrderBy(x=>x,StringComparer.Ordinal).ToArray());
        }
        internal static void Validate(Snapshot s)
        {
            bool fingerprint=SelectedFingerprint(s.ContentFingerprint);
            if((s.CampfireGenesis!=null)!=fingerprint)throw new ArgumentException("Campfire genesis envelope mismatch.");
            if(!fingerprint) {
                if(s.CampfireResources==null||s.CampfireResources.Length!=0)throw new ArgumentException("Campfire resources require their selected profile.");
                return;
            }
            if(s.Characters==null||s.Creatures==null||s.CharacterFeatureGrants==null||s.HealingRites==null
                ||s.CharacterMilestones==null||s.CharacterAdvancements==null
                ||s.Characters.Any(x=>x==null)||s.Creatures.Any(x=>x==null)||s.CharacterFeatureGrants.Any(x=>x==null))
                throw new ArgumentException("Invalid Campfire state collections.");
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||s.FerryWraith!=null
                ||s.ConnectedClericRp||s.ClericEntry!=null||s.HealingRites.Length!=0&&!CampfireHealingProfile.IsSelected(s))
                throw new ArgumentException("Invalid independently selected Campfire profile.");
            var genesis=s.CampfireGenesis;
            if(s.CharacterFeatureGrants.Any(x=>!ValidGrant(s,x)))
                throw new ArgumentException("Campfire grants must come from its chronological source build.");
            if(!s.Actors.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(genesis.Characters.Select(x=>x.ActorId)
                .Concat(genesis.Creatures.Select(x=>x.ActorId)).OrderBy(x=>x,StringComparer.Ordinal))
                ||s.Characters.Length!=4||s.Creatures.Length!=6
                ||s.Creatures.Any(x=>!genesis.Creatures.Any(origin=>origin.SameAs(x))))
                throw new ArgumentException("Campfire actor origins do not match the selected genesis.");
            foreach(var build in genesis.Characters) {
                var actor=s.Characters.SingleOrDefault(x=>x.ActorId==build.ActorId);
                if(actor==null||actor.ProfileId!=build.ProfileId||actor.Levels.Count<build.Levels.Count
                    ||!actor.Levels.Take(build.Levels.Count).Select(x=>x.ClassName+"|"+x.BaseHp)
                        .SequenceEqual(build.Levels.Select(x=>x.ClassName+"|"+x.BaseHp))
                    ||s.Revision==0&&!actor.Abilities.SequenceEqual(build.Levels.Last().AbilitiesAfter))
                    throw new ArgumentException("Campfire numerical character origin mismatch.");
                foreach(var level in build.Levels) {
                    foreach(var id in level.SelectedGrantIds)
                        if(s.CharacterFeatureGrants.Count(x=>x.ActorId==build.ActorId&&x.FeatureId==id
                            &&x.ClassName==level.ClassName&&x.ClassLevel==level.ClassLevel&&x.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection
                            &&ValidGrant(s,x))!=1)throw new ArgumentException("Missing Campfire selected genesis grant.");
                    foreach(var id in level.AutomaticGrantIds)
                        if(s.CharacterFeatureGrants.Count(x=>x.ActorId==build.ActorId&&x.FeatureId==id
                            &&x.ClassName==level.ClassName&&x.ClassLevel==level.ClassLevel&&x.Origin==CharacterFeatureGrantOrigin.SourceBuildAutomatic
                            &&ValidGrant(s,x))!=1)throw new ArgumentException("Missing Campfire automatic genesis grant.");
                }
            }
            if(s.ResonancePools==null||s.ResonancePools.Length>4||s.ResonancePools.Any(x=>x==null
                ||!genesis.Characters.Any(b=>b.ActorId==x.ActorId)||x.InitialFunding.Revision!=0)
                ||s.ResonancePools.Select(x=>x.ActorId).Distinct(StringComparer.Ordinal).Count()!=s.ResonancePools.Length)
                throw new ArgumentException("Invalid Campfire initial RP funding identities.");
            if(s.CampfireResources==null||s.CampfireResources.Length>16||s.CampfireResources.Any(x=>x==null
                ||!genesis.Characters.Any(b=>b.ActorId==x.ActorId)||s.Revision==0&&x.Current!=x.InitialAmount)
                ||s.CampfireResources.Select(x=>x.ActorId+"|"+x.ResourceId).Distinct(StringComparer.Ordinal).Count()!=s.CampfireResources.Length)
                throw new ArgumentException("Invalid Campfire resource identities or initial balances.");
            if(s.Revision==0&&(s.Receipts.Length!=0||s.CharacterMilestones.Length!=0||s.CharacterAdvancements.Length!=0))
                throw new ArgumentException("Authored creation is not earned history.");
        }
    }
}
