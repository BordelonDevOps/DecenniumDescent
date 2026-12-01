using System;
using System.Collections.Generic;

namespace Decennium.Foundation
{
    internal enum NativeExecutionEventKindV1 { Action, Reaction, Dash, MovementFeet, PressEntitlement, WorldEdgeCompleted, ResearchModifier, ManufacturingModifier, ResearchResolved, MiningResolved, FillResolved, AgreementAccepted }

    // Transient evidence of actual native operations. Never persisted, never a
    // gameplay ledger, and never an authorization to disclose its actor/value.
    internal sealed class NativeExecutionEventV1
    {
        internal string Actor { get; }
        internal NativeExecutionEventKindV1 Kind { get; }
        internal RuleQuantity Amount { get; }
        internal string SubjectId { get; }
        internal string CauseId { get; }
        internal long Integer { get; }
        internal NativeExecutionEventV1(string actor,NativeExecutionEventKindV1 kind,RuleQuantity amount,
            string subjectId=null,long integer=0,string causeId=null)
        { Actor=actor;Kind=kind;Amount=amount;SubjectId=subjectId;Integer=integer;CauseId=causeId; }
    }

    internal sealed class NativeExecutionEvidenceV1
    {
        internal bool Complete { get; }
        internal Command Command { get; }
        internal string Principal { get; }
        internal IReadOnlyList<NativeExecutionEventV1> Events { get; }
        internal NativeExecutionEvidenceV1(bool complete,Command command,string principal,NativeExecutionEventV1[] events)
        { Complete=complete;Command=command;Principal=principal;Events=Array.AsReadOnly(events); }
    }

    internal sealed class NativeExecutionCaptureV1 : IDisposable
    {
        [ThreadStatic] private static NativeExecutionCaptureV1 current;
        private readonly NativeExecutionCaptureV1 previous;
        private readonly Snapshot candidate;
        private readonly Command command;
        private readonly string principal;
        private readonly List<NativeExecutionEventV1> events=new List<NativeExecutionEventV1>();
        private bool supported,failed,disposed;
        private NativeExecutionCaptureV1(Snapshot candidate,Command command,string principal)
        { this.candidate=candidate;this.command=command;this.principal=principal;previous=current;current=this; }
        // Core opens this only for the authoritative resolution call, and closes
        // it before candidate validation/replay. A copied probe cannot match.
        internal static NativeExecutionCaptureV1 Enter(Snapshot candidate,Command command,string principal)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.Resolver);
            return new NativeExecutionCaptureV1(candidate,command,principal);
        }
        internal static void Support(Snapshot state)
        { if(current!=null&&ReferenceEquals(current.candidate,state))current.supported=true; }
        internal static void Record(Snapshot state,string actor,NativeExecutionEventKindV1 kind,RuleQuantity amount)
        {
            Append(state,actor,kind,amount,null,0,null);
        }
        // Work details are captured where the native check/terminal transition happens.
        // A null cause means the actual executing command; an explicit empty cause
        // stays empty and cannot be presented as a known resolver identity.
        internal static void RecordWork(Snapshot state,string actor,NativeExecutionEventKindV1 kind,
            string subjectId,long integer=0,string causeId=null)
        { Append(state,actor,kind,default,subjectId,integer,causeId); }
        private static void Append(Snapshot state,string actor,NativeExecutionEventKindV1 kind,
            RuleQuantity amount,string subjectId,long integer,string causeId)
        {
            var capture=current;
            if(capture==null||capture.disposed||!ReferenceEquals(capture.candidate,state))return;
            // Evidence capacity is not a gameplay limit. A failed/incomplete
            // collector suppresses details rather than changing native execution.
            if(capture.failed)return;
            try {
                if(capture.events.Count>=8192) {capture.failed=true;return;}
                capture.events.Add(new NativeExecutionEventV1(actor,kind,amount,subjectId,integer,causeId??capture.command.Id));
            } catch(Exception) {capture.failed=true;}
        }
        internal NativeExecutionEvidenceV1 Freeze()
        {
            try {return new NativeExecutionEvidenceV1(supported&&!failed,command,principal,events.ToArray());}
            catch(Exception) {return null;}
        }
        public void Dispose()
        { if(disposed)return;disposed=true;current=previous; }
    }
}
