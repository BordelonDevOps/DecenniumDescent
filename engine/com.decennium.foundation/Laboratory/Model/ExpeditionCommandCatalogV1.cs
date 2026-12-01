#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public enum ExpeditionDomainKindV1 { FiniteComplete, Constrained, IllustrativeOnly }
    public enum ExpeditionParameterDisclosureV1 { Described, Withheld }
    public enum ExpeditionParameterRequirementV1 { Required, Optional, NativeConditional }
    public enum ExpeditionDispatchRouteV1 { Player, SessionOperator, ExplicitDefender, AutomaticDefender }
    public enum ExpeditionOperationSupportV1 { Selected, NotSelected, NativeUnavailable, HostRouteNotEstablished, HostUnavailable }
    public enum ExpeditionCatalogDispositionV1 { Available, NotAuthorized, StaleObservation, ProjectionUnavailable }
    public enum ExpeditionCostKindV1 { RequestedElapsedTime, OutgoingTurnBoundary, Action, Reaction, MovementFeet, PressFollowEntitlement, PendingProcedureWait, HandlingElapsedTime, Interaction, ReservedInventory, ReservedWorkDuration, ImmediateElapsedTime, ConsumedInventory, GuidanceEffect, ScheduledCheckDelay, ReservedReceiver, ReservedCapacity, UsableHands, WorkPhaseDuration, ServiceFee, QuotedValue, ConditionalPayment, ConditionalAcquisition, PlannedSupport, NonexclusiveDesignation, ResonancePoints, ConvictionPoints }
    public enum ExpeditionCostTriggerV1 { Request, NativeAttackExecution, NativeMovementCompletion, NativePressAcceptance, NativeActionExecution, NativeWorldEdgeProgress, NativeDashPayment, NativeProcedureDue, NativeHandlingExecution, NativeInteractionPayment, NativeSecondInteractionPayment, NativeIntakeReservation, NativeCareReservation, NativeDoseUse, NativeMedicineCheck, NativeTreatmentStart, NativeInteractionWorkReservation, NativeTrapSetupStart, NativeWorkReservation, NativeMealDelivery, NativeMagicalPayment }
    public enum ExpeditionSourceStatusV1 { OriginalRule, AdoptedProvisionalDecision, ExplicitFixture }
    public enum ExpeditionCostFormulaV1 { None, MiningSelectedCategoryDuration }

    internal static class ExpeditionCatalogCollectionsV1
    {
        internal static IReadOnlyList<T> Copy<T>(IEnumerable<T> values)
        {
            var copy=(values??Array.Empty<T>()).ToArray();
            if(copy.Any(x=>x is null))throw new ArgumentException("Projection collection contains null.");
            return Array.AsReadOnly(copy);
        }
    }

    /// <summary>A source-bound request domain, not a set of permission tokens.
    /// Empty identity sentinels are allowed only in parameter values, never facts.
    /// All applicable domains for a parameter are conjunctive; their bounds intersect.</summary>
    public sealed class ExpeditionParameterDomainV1
    {
        public string ParameterPath { get; }
        public bool CallerSettable { get; }
        public ExpeditionParameterDisclosureV1 Disclosure { get; }
        public string WhenParameterPath { get; }
        public ExpeditionValueV1 WhenValue { get; }
        public ExpeditionValueKindV1 ValueKind { get; }
        public ExpeditionCardinalityV1 Cardinality { get; }
        public ExpeditionIntegerWidthV1? IntegerWidth { get; }
        public string CodeFamily { get; }
        public string UnitId { get; }
        public ExpeditionQuantityDimensionV1? Dimension { get; }
        public ExpeditionParameterRequirementV1 Requirement { get; }
        public ExpeditionDomainKindV1 DomainKind { get; }
        public IReadOnlyList<ExpeditionValueV1> Alternatives { get; }
        public IReadOnlyList<ExpeditionValueV1> Examples { get; }
        public ExpeditionValueV1 LowerBound { get; }
        public ExpeditionValueV1 UpperBound { get; }
        public bool LowerInclusive { get; }
        public bool UpperInclusive { get; }
        public IReadOnlyList<string> ConstraintCodes { get; }
        internal ExpeditionParameterDomainV1(string path,ExpeditionValueKindV1 kind,
            ExpeditionParameterRequirementV1 requirement,ExpeditionDomainKindV1 domain,
            IEnumerable<ExpeditionValueV1> alternatives=null,IEnumerable<ExpeditionValueV1> examples=null,
            ExpeditionValueV1 lower=null,ExpeditionValueV1 upper=null,bool lowerInclusive=true,bool upperInclusive=true,
            ExpeditionIntegerWidthV1? width=null,string codeFamily=null,string unit=null,
            ExpeditionQuantityDimensionV1? dimension=null,IEnumerable<string> constraints=null,
            ExpeditionCardinalityV1 cardinality=ExpeditionCardinalityV1.Scalar,
            string whenParameterPath=null,ExpeditionValueV1 whenValue=null,
            ExpeditionParameterDisclosureV1 disclosure=ExpeditionParameterDisclosureV1.Described,bool callerSettable=true)
        {
            if(string.IsNullOrEmpty(path)||!path.StartsWith("Command.",StringComparison.Ordinal))throw new ArgumentException("Native parameter path required.");
            if((whenParameterPath==null)!=(whenValue==null)||whenParameterPath!=null
                &&(!whenParameterPath.StartsWith("Command.",StringComparison.Ordinal)||whenParameterPath==path))
                throw new ArgumentException("A distinct native selector and its typed value are required together.");
            bool withheld=disclosure==ExpeditionParameterDisclosureV1.Withheld;
            if(!Enum.IsDefined(typeof(ExpeditionParameterDisclosureV1),disclosure)
                ||withheld&&(kind!=ExpeditionValueKindV1.Quantity||unit!=null||dimension.HasValue
                    ||lower!=null||upper!=null||domain==ExpeditionDomainKindV1.FiniteComplete))
                throw new ArgumentException("Withheld quantity metadata cannot disclose a unit, magnitude or exhaustive domain.");
            if(kind==ExpeditionValueKindV1.Integer&&!width.HasValue
                ||kind!=ExpeditionValueKindV1.Integer&&width.HasValue
                ||kind==ExpeditionValueKindV1.Code&&string.IsNullOrEmpty(codeFamily)
                ||kind!=ExpeditionValueKindV1.Code&&codeFamily!=null
                ||kind==ExpeditionValueKindV1.Quantity&&!withheld&&(string.IsNullOrEmpty(unit)==!dimension.HasValue)
                ||kind!=ExpeditionValueKindV1.Quantity&&(unit!=null||dimension.HasValue))
                throw new ArgumentException("Parameter scalar metadata mismatch.");
            Alternatives=ExpeditionCatalogCollectionsV1.Copy(alternatives);
            Examples=ExpeditionCatalogCollectionsV1.Copy(examples);
            if(withheld&&(Alternatives.Count!=0||Examples.Count!=0))throw new ArgumentException("Withheld quantity has numeric values.");
            if(domain!=ExpeditionDomainKindV1.FiniteComplete&&Alternatives.Count!=0)
                throw new ArgumentException("Partial domains cannot claim exhaustive alternatives.");
            if((lower!=null||upper!=null)&&kind!=ExpeditionValueKindV1.Integer
                &&kind!=ExpeditionValueKindV1.Quantity&&kind!=ExpeditionValueKindV1.Time)
                throw new ArgumentException("Only exact numeric bounds are supported.");
            foreach(var value in Alternatives.Concat(Examples).Concat(new[]{lower,upper}.Where(x=>x!=null)))
                if(value.Kind!=kind||value.IntegerWidth!=width||value.CodeFamily!=codeFamily
                    ||value.UnitId!=unit||value.Dimension!=dimension)
                    throw new ArgumentException("Parameter value does not match its declared domain.");
            CallerSettable=callerSettable;Disclosure=disclosure;WhenParameterPath=whenParameterPath;WhenValue=whenValue;
            ParameterPath=path;ValueKind=kind;Cardinality=cardinality;IntegerWidth=width;CodeFamily=codeFamily;
            UnitId=unit;Dimension=dimension;Requirement=requirement;DomainKind=domain;
            LowerBound=lower;UpperBound=upper;LowerInclusive=lowerInclusive;UpperInclusive=upperInclusive;
            ConstraintCodes=ExpeditionCatalogCollectionsV1.Copy(constraints);
        }
    }

    /// <summary>Known source-bound cost/duration semantics. Parameter references describe
    /// a requested amount; they are not observed payment, elapsed time or predicted effects.</summary>
    public sealed class ExpeditionCostDescriptionV1
    {
        public string Key { get; }
        public ExpeditionCostKindV1 Kind { get; }
        public ExpeditionValueV1 Amount { get; }
        public ExpeditionCostTriggerV1 Trigger { get; }
        public string PerQuantityUnitId { get; }
        public string WhenParameterPath { get; }
        public ExpeditionValueV1 WhenValue { get; }
        public IReadOnlyList<string> ParameterReferences { get; }
        public ExpeditionCostFormulaV1 Formula { get; }
        public IReadOnlyList<ExpeditionValueV1> FormulaArguments { get; }=Array.Empty<ExpeditionValueV1>();
        internal ExpeditionCostDescriptionV1(string key,ExpeditionCostKindV1 kind,
            ExpeditionValueV1 amount=null,params string[] parameters)
            :this(key,kind,ExpeditionCostTriggerV1.Request,amount,parameters) { }
        internal ExpeditionCostDescriptionV1(string key,ExpeditionCostKindV1 kind,ExpeditionCostTriggerV1 trigger,
            ExpeditionValueV1 amount=null,params string[] parameters)
        { Key=key;Kind=kind;Trigger=trigger;Amount=amount;ParameterReferences=ExpeditionCatalogCollectionsV1.Copy(parameters); }
        internal ExpeditionCostDescriptionV1(string key,ExpeditionCostKindV1 kind,ExpeditionCostTriggerV1 trigger,
            ExpeditionValueV1 amount,string whenPath,ExpeditionValueV1 whenValue,IEnumerable<string> parameters)
            :this(key,kind,trigger,amount,parameters?.ToArray())
        {
            if(whenPath!="Command.Target"||whenValue?.Kind!=ExpeditionValueKindV1.Identity)
                throw new ArgumentException("A public target must qualify remaining work.");
            WhenParameterPath=whenPath;WhenValue=whenValue;
        }
        // Arguments[0] is the current publicly visible accessible category count.
        // The source formula uses selected CategoryIds.Count and Hurried; examples carry its exact result.
        internal ExpeditionCostDescriptionV1(string key,ExpeditionCostKindV1 kind,ExpeditionCostTriggerV1 trigger,
            ExpeditionCostFormulaV1 formula,IEnumerable<ExpeditionValueV1> arguments,params string[] parameters)
            :this(key,kind,trigger,null,parameters)
        {
            FormulaArguments=ExpeditionCatalogCollectionsV1.Copy(arguments);
            if(formula!=ExpeditionCostFormulaV1.MiningSelectedCategoryDuration||FormulaArguments.Count!=1
                ||FormulaArguments[0].Kind!=ExpeditionValueKindV1.Integer||FormulaArguments[0].Integer<=0)
                throw new ArgumentException("The mining duration formula needs a positive public category count.");
            Formula=formula;
        }
        // Amount is a rate per one exact source unit; references identify the requested multiplier.
        internal ExpeditionCostDescriptionV1(string key,ExpeditionCostKindV1 kind,ExpeditionCostTriggerV1 trigger,
            ExpeditionValueV1 amount,string perUnit,string whenPath,ExpeditionValueV1 whenValue,IEnumerable<string> parameters)
        {
            if(amount?.Kind!=ExpeditionValueKindV1.Time||string.IsNullOrEmpty(perUnit)
                ||whenPath!="Command.Target"||whenValue?.Kind!=ExpeditionValueKindV1.Identity)
                throw new ArgumentException("A source unit and public target must qualify an intake rate.");
            Key=key;Kind=kind;Trigger=trigger;Amount=amount;PerQuantityUnitId=perUnit;
            WhenParameterPath=whenPath;WhenValue=whenValue;ParameterReferences=ExpeditionCatalogCollectionsV1.Copy(parameters);
        }
    }
    public sealed class ExpeditionPublicSourceV1
    {
        public string Identity { get; }
        public ExpeditionSourceStatusV1 Status { get; }
        internal ExpeditionPublicSourceV1(string identity,ExpeditionSourceStatusV1 status)
        { if(string.IsNullOrEmpty(identity))throw new ArgumentException("Source identity required.");Identity=identity;Status=status; }
    }
    public sealed class ExpeditionCommandExampleV1
    {
        public int ExampleOrdinal { get; }
        public Command Command { get; }
        public ExpeditionAssessmentV1 Assessment { get; }
        public IReadOnlyList<ExpeditionCostDescriptionV1> KnownCosts { get; }
        internal ExpeditionCommandExampleV1(int ordinal,Command command,ExpeditionAssessmentV1 assessment,
            IEnumerable<ExpeditionCostDescriptionV1> knownCosts=null)
        { ExampleOrdinal=ordinal;Command=command??throw new ArgumentNullException(nameof(command));Assessment=assessment??throw new ArgumentNullException(nameof(assessment));KnownCosts=ExpeditionCatalogCollectionsV1.Copy(knownCosts); }
    }
    public enum ExpeditionEffectDurationKindV1 { NoPersistentEffect, ElapsedTime, NextActualCasterStart, ThirdOriginalOwnerStart }
    /// <summary>Source declaration only; no prediction that execution creates or retains an effect.</summary>
    public sealed class ExpeditionEffectDescriptionV1
    {
        public ExpeditionEffectDurationKindV1 DurationKind { get; }
        public ExpeditionValueV1 Duration { get; }
        public bool RequiresConcentration { get; }
        public ExpeditionValueV1 Radius { get; }
        internal ExpeditionEffectDescriptionV1(ExpeditionEffectDurationKindV1 kind,bool concentration=false,
            RuleTime? duration=null,RuleQuantity? radius=null)
        {
            if((kind==ExpeditionEffectDurationKindV1.ElapsedTime)!=duration.HasValue)
                throw new ArgumentException("Elapsed effect duration requires its exact source time.");
            DurationKind=kind;RequiresConcentration=concentration;
            Duration=duration.HasValue?ExpeditionValueV1.OfTime(duration.Value):null;
            Radius=radius.HasValue?ExpeditionValueV1.OfQuantity(radius.Value,ExpeditionQuantityDimensionV1.DistanceFeet):null;
        }
    }
    public sealed class ExpeditionCommandDescriptionV1
    {
        public CommandKind Kind { get; }
        public string VariantKey { get; }
        public int VariantOrdinal { get; }
        public ExpeditionDispatchRouteV1 DispatchRoute { get; }
        public ExpeditionOperationSupportV1 Support { get; }
        public ExpeditionEffectDescriptionV1 Effect { get; }
        public IReadOnlyList<ExpeditionParameterDomainV1> Parameters { get; }
        public IReadOnlyList<string> RequiredAbsentPayloads { get; }
        public IReadOnlyList<string> RequiredPresentPayloads { get; }
        public IReadOnlyList<ExpeditionCostDescriptionV1> KnownCosts { get; }
        public IReadOnlyList<ExpeditionConditionalObligationV1> ConditionalObligations { get; }
        public IReadOnlyList<ExpeditionPublicSourceV1> Sources { get; }
        public ExpeditionDomainKindV1 ExampleCoverage { get; }
        public IReadOnlyList<ExpeditionCommandExampleV1> Examples { get; }
        internal ExpeditionCommandDescriptionV1(CommandKind kind,string variant,int ordinal,ExpeditionDispatchRouteV1 route,
            ExpeditionOperationSupportV1 support,IEnumerable<ExpeditionParameterDomainV1> parameters,
            IEnumerable<ExpeditionCostDescriptionV1> costs,IEnumerable<ExpeditionConditionalObligationV1> obligations,
            IEnumerable<ExpeditionPublicSourceV1> sources,ExpeditionDomainKindV1 exampleCoverage,
            IEnumerable<ExpeditionCommandExampleV1> examples,IEnumerable<string> requiredAbsentPayloads=null,IEnumerable<string> requiredPresentPayloads=null,
            ExpeditionEffectDescriptionV1 effect=null)
        {
            Kind=kind;VariantKey=variant;VariantOrdinal=ordinal;DispatchRoute=route;Support=support;Effect=effect;
            RequiredAbsentPayloads=ExpeditionCatalogCollectionsV1.Copy(requiredAbsentPayloads);
            RequiredPresentPayloads=ExpeditionCatalogCollectionsV1.Copy(requiredPresentPayloads);
            Parameters=ExpeditionCatalogCollectionsV1.Copy(parameters);KnownCosts=ExpeditionCatalogCollectionsV1.Copy(costs);
            ConditionalObligations=ExpeditionCatalogCollectionsV1.Copy(obligations);Sources=ExpeditionCatalogCollectionsV1.Copy(sources);
            ExampleCoverage=exampleCoverage;Examples=ExpeditionCatalogCollectionsV1.Copy(examples);
        }
    }
    public sealed class ExpeditionCommandCatalogV1
    {
        public int ApiVersion=>1;
        public long ObservedRevision { get; }
        public string Profile { get; }
        public bool TestOnly=>true;
        public string Actor { get; }
        public ExpeditionCatalogDispositionV1 Disposition { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        public IReadOnlyList<ExpeditionCommandDescriptionV1> Operations { get; }
        internal ExpeditionCommandCatalogV1(long revision,string profile,string actor,ExpeditionCatalogDispositionV1 disposition,
            IEnumerable<ExpeditionCommandDescriptionV1> operations=null,ExpeditionDiagnosticV1 diagnostic=null)
        {
            ObservedRevision=revision;Profile=profile;Actor=actor;Disposition=disposition;Diagnostic=diagnostic;
            Operations=ExpeditionCatalogCollectionsV1.Copy(operations);
        }
    }
}
#endif
