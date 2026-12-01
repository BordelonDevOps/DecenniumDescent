#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Collections.Generic;
namespace Decennium.Foundation.Laboratory
{
    /// <summary>One registered recipe association retained after payload coalescing.</summary>
    public sealed class ExpeditionDiscoveryRecipeV1
    {
        public string VariantKey { get; }
        public int VariantOrdinal { get; }
        public int ExampleOrdinal { get; }
        public IReadOnlyList<ExpeditionCostDescriptionV1> KnownCosts { get; }
        internal ExpeditionDiscoveryRecipeV1(ExpeditionCommandDescriptionV1 description,ExpeditionCommandExampleV1 example)
        {
            VariantKey=description.VariantKey;VariantOrdinal=description.VariantOrdinal;ExampleOrdinal=example.ExampleOrdinal;
            KnownCosts=ExpeditionCatalogCollectionsV1.Copy(example.KnownCosts);
        }
    }
    public sealed class ExpeditionDiscoveredCommandV1
    {
        public Command Command { get; }
        public ExpeditionAssessmentV1 Assessment { get; }
        public IReadOnlyList<ExpeditionDiscoveryRecipeV1> Recipes { get; }
        internal ExpeditionDiscoveredCommandV1(ExpeditionCommandExampleV1 example,IEnumerable<ExpeditionDiscoveryRecipeV1> recipes)
        { Command=example.Command;Assessment=example.Assessment;Recipes=ExpeditionCatalogCollectionsV1.Copy(recipes); }
    }
    /// <summary>Finite illustrative requests, never an exhaustive domain or reserved permission.</summary>
    public sealed class ExpeditionDiscoveryV1
    {
        public int ApiVersion=>1;
        public long ObservedRevision { get; }
        public string Profile { get; }
        public bool TestOnly=>true;
        public string Actor { get; }
        public ExpeditionCatalogDispositionV1 Disposition { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        public ExpeditionDomainKindV1 CandidateCoverage=>ExpeditionDomainKindV1.IllustrativeOnly;
        public IReadOnlyList<ExpeditionCommandDescriptionV1> Operations { get; }
        public IReadOnlyList<ExpeditionDiscoveredCommandV1> Candidates { get; }
        internal ExpeditionDiscoveryV1(ExpeditionCommandCatalogV1 catalog,IEnumerable<ExpeditionDiscoveredCommandV1> candidates)
        {
            ObservedRevision=catalog.ObservedRevision;Profile=catalog.Profile;Actor=catalog.Actor;
            Disposition=catalog.Disposition;Diagnostic=catalog.Diagnostic;
            Operations=ExpeditionCatalogCollectionsV1.Copy(catalog.Operations);Candidates=ExpeditionCatalogCollectionsV1.Copy(candidates);
        }
    }
    public enum ExpeditionChoiceKindV1 { Sanctuary, Knockout, Opportunity, Press, ManufacturingQuality, StrainRecovery }
    public enum ExpeditionChoiceContextV1 { TacticalAndManufacturing, StrainRecovery }
    /// <summary>An actual authorized pending identity. Priority applies only within Context.</summary>
    public sealed class ExpeditionChoiceV1
    {
        public string DecisionId { get; }
        public string Owner { get; }
        public long ObservedRevision { get; }
        public ExpeditionChoiceKindV1 Kind { get; }
        public ExpeditionChoiceContextV1 Context { get; }
        public int? NativePriority { get; }
        public IReadOnlyList<ExpeditionCommandDescriptionV1> Responses { get; }
        internal ExpeditionChoiceV1(string id,string owner,long revision,ExpeditionChoiceKindV1 kind,
            ExpeditionChoiceContextV1 context,int? priority,IEnumerable<ExpeditionCommandDescriptionV1> responses)
        { DecisionId=id;Owner=owner;ObservedRevision=revision;Kind=kind;Context=context;NativePriority=priority;Responses=ExpeditionCatalogCollectionsV1.Copy(responses); }
    }
    public sealed class ExpeditionChoiceCatalogV1
    {
        public int ApiVersion=>1;
        public long ObservedRevision { get; }
        public string Profile { get; }
        public bool TestOnly=>true;
        public string Actor { get; }
        public ExpeditionCatalogDispositionV1 Disposition { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        // Supported domains remain present even when there is no actual offer.
        public IReadOnlyList<ExpeditionCommandDescriptionV1> Operations { get; }
        public IReadOnlyList<ExpeditionChoiceV1> Choices { get; }
        // Ordinary command parameter elections have no fabricated decision/offer ID.
        public IReadOnlyList<ExpeditionCommandDescriptionV1> EmbeddedElections { get; }
        internal ExpeditionChoiceCatalogV1(ExpeditionCommandCatalogV1 catalog,IEnumerable<ExpeditionChoiceV1> choices,
            IEnumerable<ExpeditionCommandDescriptionV1> elections,bool projectionFailed=false)
        {
            ObservedRevision=catalog.ObservedRevision;Profile=catalog.Profile;Actor=catalog.Actor;
            Disposition=projectionFailed?ExpeditionCatalogDispositionV1.ProjectionUnavailable:catalog.Disposition;
            Diagnostic=projectionFailed?new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection):catalog.Diagnostic;
            Operations=ExpeditionCatalogCollectionsV1.Copy(catalog.Operations);Choices=ExpeditionCatalogCollectionsV1.Copy(choices);
            EmbeddedElections=ExpeditionCatalogCollectionsV1.Copy(elections);
        }
    }
}
#endif
