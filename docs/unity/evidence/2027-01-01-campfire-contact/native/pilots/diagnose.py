from pathlib import Path
import sys
src=Path('com.decennium.foundation')
out=Path('artifacts/lag13/diag')
out.mkdir(exist_ok=True)
core=src/'Runtime/Core'
lab=src/'Laboratory/Model'
pers=src/'Runtime/Persistence'
def mark(name):return 'LagNative.Mark("'+name+'");'
def edit(path,pairs):
    s=path.read_text(encoding='utf-8-sig')
    for a,b in pairs:
        assert s.count(a)==1,(path,a)
        s=s.replace(a,b)
    (out/path.name).write_text(s)
def around(s,name):return(s,mark(name+'.start')+s+mark(name+'.end'))
def after(s,name):return(s,s+mark(name))
def before(s,name):return(s,mark(name)+s)
src0=Path("artifacts/lag13/diagnose-core.py").read_text().replace("artifacts/lagNative/diag","artifacts/lag13/diag")
exec(src0)
edit(out/'Simulation.cs',[
    around('Snapshot candidate = state.Copy();','candidate.copy'),
    around('                    ValidateCandidateShape(candidate);','validate'),
    around('var committed = candidate.Copy();','committed.copy'),
    before('var committed = candidate.Copy();','verification.finish')
])
edit(pers/'SnapshotCodec.cs',[
    around('Validation.Snapshot(state);','encode.validation'),
    around('Validation.Snapshot(s);','decode.validation'),
    before('using (var stream = new MemoryStream(capacity))','encode.begin'),
    before('writer.Write(state.Receipts.Length);','encode.header'),
    ('if(continuationJournal)return CombatJournalStream.Pack(stream.GetBuffer(),checked((int)stream.Length));',
    mark('encode.body')+'if(continuationJournal){var packed=CombatJournalStream.Pack(stream.GetBuffer(),checked((int)stream.Length));'+mark('encode.pack')+'return packed;}')
])
edit(lab/'VerifiedSharedWorldCheckpoint.cs',[
    before('string ownerFailure = VerifyOwner(origin, predecessor);','Verify.owner'),
    before('string failure = policy.ValidateState(candidate,','Verify.rows'),
    before('if (!Matches(predecessor, canonicalPredecessor))','Verify.policy'),
    around('var replay = codec.Decode(canonicalPredecessor);','decode'),
    around('var reconstructed = codec.Encode(replay);','reencode'),
    after('nextBytes = reconstructed;','candidate.compare')
])
edit(lab/'CampfireSourceSession.cs',[
    around('var result=simulation.Execute(authority,command);','simulation'),
    around('var command=Choose(s,actor,Options(actor));','enemy.choice')
])


