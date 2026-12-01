using System;

namespace Decennium.Foundation
{
    // Immutable returned failure, never ambient state. Null is native success.
    // Legacy adapters expose only Code; an unconverted origin remains explicitly absent.
    internal sealed class NativeResolutionFailureV1
    {
        internal string Code { get; }
        internal NativeCommandConstraintV1 Constraint { get; }
        internal NativeAssessmentEnforcementStageV1? Stage { get; }
        internal Command EffectiveCommand { get; }
        internal NativeResolutionFailureV1(string code,NativeCommandConstraintV1 constraint=null,
            NativeAssessmentEnforcementStageV1? stage=null,Command effectiveCommand=null)
        { Code=code;Constraint=constraint;Stage=stage;EffectiveCommand=effectiveCommand; }
        internal NativeResolutionFailureV1 AtStage(NativeAssessmentEnforcementStageV1 stage)
            =>new NativeResolutionFailureV1(Code,Constraint,stage,EffectiveCommand);
        internal NativeResolutionFailureV1 ForCommand(Command command)
            =>EffectiveCommand==null?new NativeResolutionFailureV1(Code,Constraint,Stage,command):this;
        internal static NativeResolutionFailureV1 AtOrigin(string code,string path,int line,
            NativeAssessmentEnforcementStageV1 stage=NativeAssessmentEnforcementStageV1.NativeEligibility)
            =>new NativeResolutionFailureV1(code,new NativeCommandConstraintV1(code,path,line),stage);
        public static implicit operator NativeResolutionFailureV1(string code)
            =>code==null?null:new NativeResolutionFailureV1(code);
        public static implicit operator NativeResolutionFailureV1(NativeCommandConstraintV1 constraint)
            =>constraint==null?null:new NativeResolutionFailureV1(constraint.NativeCode,constraint,NativeAssessmentEnforcementStageV1.NativeEligibility);
        public static bool operator ==(NativeResolutionFailureV1 left,NativeResolutionFailureV1 right)
            =>ReferenceEquals(left,right)||!ReferenceEquals(left,null)&&!ReferenceEquals(right,null)&&left.Code==right.Code;
        public static bool operator !=(NativeResolutionFailureV1 left,NativeResolutionFailureV1 right)=>!(left==right);
        public override bool Equals(object other)=>other is NativeResolutionFailureV1 value&&this==value;
        public override int GetHashCode()=>Code?.GetHashCode()??0;
        public override string ToString()=>Code;
    }

    internal interface ICommandResolutionFactsPolicyV1
    { NativeResolutionFailureV1 ResolveFailureV1(Snapshot candidate,Command command); }
    internal interface ICommandAdmissionFactsPolicyV1
    { NativeResolutionFailureV1 AssessAdmissionFailureV1(Snapshot current,Command command); }
    internal interface IVerifiedCommandResolutionFactsV1
    { NativeResolutionFailureV1 ResolveNextFailureV1(VerifiedSimulationOrigin origin,Snapshot predecessor,Snapshot candidate,Command command); }
}
