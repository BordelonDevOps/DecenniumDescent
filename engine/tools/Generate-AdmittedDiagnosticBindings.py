"""Generate the implemented fixed-code subset from the agreed exact-origin index.

Subject-dependent projections are deliberately not guessed. Their implementation
remains in INT05_CURRENT_BACKLOG.json; this generator is not a completeness proof.
"""
import argparse
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]
packet = root / 'docs/unity/evidence/2026-11-23-int05-admitted-command-surface'
target = root / 'engine/com.decennium.foundation/Laboratory/Model/AssessmentDiagnosticBindingsV1.cs'
index = json.loads((packet / 'DIAGNOSTIC_ORIGIN_INDEX.json').read_text(encoding='utf-8-sig'))
selected = {'InvalidRequest', 'AuthorityUnavailable', 'RequestUnavailable',
            'CommandIdentityConflict', 'CommandRevisionStale'}
rows = [(row['path'], row['line'], row['nativeToken'],
         row['effectiveSourceBinding']['proposedPublicCode']) for row in index['origins']
        if row['effectiveSourceBinding']['proposedPublicCode'] in selected]
assert len({row[:3] for row in rows}) == len(rows), 'Duplicate exact native origin'
lines = ['#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)',
         'using System.Collections.Generic;', 'namespace Decennium.Foundation.Laboratory {',
         '    internal static class AssessmentDiagnosticBindingsV1 {',
         '        private static readonly Dictionary<(string,int,string),ExpeditionConstraintCodeV1> Codes =',
         '            new Dictionary<(string,int,string),ExpeditionConstraintCodeV1> {']
for path, line, token, code in rows:
    lines.append('                { (' + json.dumps(path) + ',' + str(line) + ','
                 + json.dumps(token) + '), ExpeditionConstraintCodeV1.' + code + ' },')
lines += ['            };',
          '        internal static bool TryGet(NativeCommandConstraintV1 constraint,out ExpeditionConstraintCodeV1 code) {',
          '            code=default;return constraint!=null && Codes.TryGetValue((constraint.SourcePath,constraint.SourceLine,constraint.NativeCode),out code);',
          '        }', '    }', '}', '#endif']
expected = '\n'.join(lines) + '\n'
parser = argparse.ArgumentParser()
parser.add_argument('--check', action='store_true')
args = parser.parse_args()
if args.check:
    assert target.read_text(encoding='utf-8') == expected, 'Generated diagnostic bindings are stale'
else:
    target.write_text(expected, encoding='utf-8', newline='\n')
print(f'{len(rows)} exact fixed-code origins; subject-dependent mappings remain open.')
