"""Audit the exact C# Command.Fingerprint rewrite. Run from engine/ under git.
Optional arguments --before and --after select explicit copies instead.
"""
import argparse, hashlib, json, re, subprocess
from pathlib import Path
base=Path(__file__).resolve().parent
parser=argparse.ArgumentParser()
parser.add_argument('--before',type=Path)
parser.add_argument('--after',type=Path,default=Path('com.decennium.foundation/Runtime/Core/Simulation.cs'))
parser.add_argument('--out',type=Path,default=base/'transform.json')
args=parser.parse_args()
previous="79f5f8140"
text0=args.before.read_bytes() if args.before else subprocess.check_output(['git','show',previous+':engine/com.decennium.foundation/Runtime/Core/Simulation.cs'])
text1=args.after.read_bytes()
def sha(raw):return hashlib.sha256(raw).hexdigest()
def check(value,reason):
    if not value:raise ValueError(reason)
def split(raw):
    a=raw.index(b'        internal string Fingerprint',raw.index(b'    public sealed class Command\n') if b'    public sealed class Command\n' in raw else raw.index(b'    public sealed class Command\r\n'))
    b=raw.index(b'        // Structural history consistency',a)
    return raw[:a],raw[a:b].decode('utf-8'),raw[b:]
head0,old,tail0=split(text0)
head1,new,tail1=split(text1)
check(head0==head1 and tail0==tail1,'A byte outside Command.Fingerprint changed')
# The property only uses ordinary double-quoted strings and expression syntax.
# Only discard whitespace outside string literals and the two added line comments.
def lex(source):
    tokens=re.findall(r'"(?:\\.|[^"\\])*"|//[^\r\n]*|\s+|[A-Za-z_]\w*|\d+|==|!=|=>|\+=|&&|\|\||\?\?|\S',source)
    check(''.join(tokens)==source,'unscanned text')
    return [t for t in tokens if not t.isspace() and not t.startswith('//')]
def tokenhash(tokens):return sha(json.dumps(tokens,separators=(',',':')).encode())
o,n=lex(old),lex(new)
check(o[:4]==['internal','string','Fingerprint','=>'] and o[-1]==';','unexpected original shape')
# Split the original at top-level string concatenation. Parenthesized ternaries
# can contain other ternaries, concatenations, or method calls without ambiguity.
expressions=[]
current=[]
depth=0
for token in o[4:-1]:
    if depth==0 and token=='+':
        expressions.append(current);current=[]
    else:
        depth += int(token=='(')-int(token==')')
        check(depth>=0,'unbalanced')
        current.append(token)
expressions.append(current)
check(depth==0,'unbalanced')
fields=expressions[:11]
check([f for f in fields[1::2]]==[['"|"']]*5,'base separators changed')
prefix=[]
for index,field in enumerate(fields):
    if index:prefix.append('+')
    prefix.extend(field)
expected=lex('internal string Fingerprint { get { string value =')+prefix+[';']
proof=[]
for index,part in enumerate(expressions[11:]):
    check(part[0]=='(' and part[-1]==')','payload shape')
    condition,body=part[1:part.index('?')],part[part.index('?')+1:-1]
    check(condition[1]=='==' and (condition[2:]==['null'] or condition==lex('OverwatchRider == OverwatchRider.None')),'guard shape')
    check(body[:2]==['""',':'],'empty payload branch')
    change=condition[:1]+['!=']+condition[2:]
    payload=body[2:]
    expected+=['if','(']+change+[')','value','+=']+payload+[';']
    proof.append(dict(position=index+1,field=condition[0],absentWhen=' '.join(condition),appendWhen=' '.join(change),
        payloadTokens=len(payload),payloadSHA256=tokenhash(payload),nestedSelectors=payload.count('?'),
        wireLiterals=[x.strip('"') for x in payload if x.startswith('"') and '-v' in x]))
expected+=lex('return value; } }')
check(n==expected,'candidate token sequence differs from exact independent conditional transformation')
check(len(proof)==26 and len(set(p['field'] for p in proof))==len(proof),'unexpected number or repetition of guards')
output={'parent':previous,'beforeSHA256':sha(text0),'afterSHA256':sha(text1),'outsidePropertyByteIdentical':True,
    'headerFields':['Kind','Actor','Target','ExpectedRevision','X','Y'],'headerSHA256':tokenhash(prefix),
    'guards':len(proof),'presenceCombinations':1<<len(proof),'payloadSequence':proof,
    'expectedPropertyTokenSHA256':tokenhash(expected),'actualPropertyTokenSHA256':tokenhash(n),
    'proof':'Each independent old absence test contributed an empty string or its exact payload. Each new inverse guard appends that same token sequence in that same order. No combination is excluded. This structural identity covers simultaneous payloads and all branches of nested version choices. The count describes possible presence masks, not a count of runtime executions.'}
args.out.write_text(json.dumps(output,indent=2)+'\n',encoding='utf8')
print('PASS',len(proof),'ordered payloads',len(n),'tokens',output['actualPropertyTokenSHA256'])
