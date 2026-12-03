"""Independent stdlib-only static review. Never imports or executes package code."""
import argparse
import collections
import datetime
import hashlib
import json
import math
from pathlib import Path
import struct


def sha(path):
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b''):
            digest.update(block)
    return digest.hexdigest()


def require(value, message):
    if not value:
        raise ValueError(message)


class GLB:
    def __init__(self, path):
        raw = path.read_bytes()
        require(len(raw) >= 20, 'Truncated GLB')
        magic, version, length = struct.unpack_from('<4sII', raw)
        require(magic == b'glTF' and version == 2 and length == len(raw), 'Invalid GLB header')
        chunks = []
        offset = 12
        while offset < length:
            require(offset + 8 <= length, 'Truncated chunk header')
            size, kind = struct.unpack_from('<II', raw, offset)
            offset += 8
            require(size % 4 == 0 and offset + size <= length, 'Invalid chunk size')
            chunks.append((kind, raw[offset:offset + size]))
            offset += size
        require([x[0] for x in chunks] == [0x4e4f534a, 0x004e4942], 'Expected JSON and embedded BIN chunks')
        self.doc = json.loads(chunks[0][1])
        self.binary = chunks[1][1]
        require(self.doc['asset']['version'] == '2.0', 'Wrong glTF asset version')
        buffers = self.doc['buffers']
        require(len(buffers) == 1 and 'uri' not in buffers[0], 'Unexpected external buffer')
        require(0 <= len(self.binary) - buffers[0]['byteLength'] <= 3, 'BIN length mismatch')
        self.cache = {}

    def accessor(self, index):
        if index in self.cache:
            return self.cache[index]
        a = self.doc['accessors'][index]
        require('sparse' not in a, 'Sparse accessor not supported by this bounded reviewer')
        view = self.doc['bufferViews'][a['bufferView']]
        require(view['buffer'] == 0, 'Invalid buffer reference')
        code, width = {5120: ('b', 1), 5121: ('B', 1), 5122: ('h', 2),
                       5123: ('H', 2), 5125: ('I', 4), 5126: ('f', 4)}[a['componentType']]
        components = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        size = width * components
        stride = view.get('byteStride', size)
        start = view.get('byteOffset', 0) + a.get('byteOffset', 0)
        end = start + max(0, a['count'] - 1) * stride + (size if a['count'] else 0)
        require(a['count'] > 0 and stride >= size and start >= view.get('byteOffset', 0)
                and end <= view.get('byteOffset', 0) + view['byteLength']
                and end <= len(self.binary), 'Accessor out of buffer bounds')
        rows = [struct.unpack_from('<' + code * components, self.binary, start + i * stride)
                for i in range(a['count'])]
        require(all(math.isfinite(x) for row in rows for x in row), 'Nonfinite accessor data')
        if a.get('normalized'):
            require(a['componentType'] in (5120, 5121, 5122, 5123), 'Invalid normalized type')
            divisor = {5120: 127, 5121: 255, 5122: 32767, 5123: 65535}[a['componentType']]
            rows = [tuple(max(-1, x / divisor) for x in row) for row in rows]
        self.cache[index] = rows
        return rows


def inspect_model(path, metadata):
    glb = GLB(path)
    doc = glb.doc
    for i in range(len(doc['accessors'])):
        glb.accessor(i)
    nodes = doc['nodes']
    parents = {}
    for index, node in enumerate(nodes):
        for child in node.get('children', []):
            require(0 <= child < len(nodes) and child not in parents, 'Invalid or multiple node parent')
            parents[child] = index
    for index in range(len(nodes)):
        visited = set()
        cursor = index
        while cursor in parents:
            require(cursor not in visited, 'Node hierarchy cycle')
            visited.add(cursor)
            cursor = parents[cursor]
    require(len(doc['skins']) == 1, 'Expected one common model skin')
    skin = doc['skins'][0]
    joints = skin['joints']
    require(len(joints) == len(set(joints)) == metadata['bones'] == 22, 'Bone count mismatch')
    names = [nodes[i]['name'] for i in joints]
    require(len(set(names)) == 22 and 'Root' in names, 'Duplicate/missing named bones')
    topology = sorted((nodes[i]['name'], nodes[parents[i]]['name'] if parents.get(i) in joints else None) for i in joints)
    bind = glb.accessor(skin['inverseBindMatrices'])
    require(len(bind) == 22 and all(len(row) == 16 for row in bind), 'Invalid inverse-bind matrices')
    renderers = []
    triangles = 0
    for node in nodes:
        if 'mesh' not in node:
            continue
        require(node.get('skin') == 0, 'Mesh missing expected skin')
        mesh = doc['meshes'][node['mesh']]
        influences = collections.Counter()
        vertex_count = 0
        local_triangles = 0
        max_weight_error = 0.0
        max_influences = 0
        for primitive in mesh['primitives']:
            require(primitive.get('mode', 4) == 4, 'Nontriangle primitive')
            attrs = primitive['attributes']
            positions = glb.accessor(attrs['POSITION'])
            indices = glb.accessor(primitive['indices'])
            require(len(indices) % 3 == 0 and all(0 <= row[0] < len(positions) for row in indices), 'Invalid triangle index')
            vertex_count += len(positions)
            local_triangles += len(indices) // 3
            joint_rows = glb.accessor(attrs['JOINTS_0'])
            weights = glb.accessor(attrs['WEIGHTS_0'])
            require(len(joint_rows) == len(weights) == len(positions), 'Skin vertex count mismatch')
            for js, ws in zip(joint_rows, weights):
                require(len(js) == len(ws) == 4 and all(0 <= j < 22 for j in js), 'Invalid joint indices')
                require(all(w >= 0 for w in ws), 'Negative skin weight')
                error = abs(sum(ws) - 1)
                require(error <= 1e-4, 'Unnormalized skin weights')
                max_weight_error = max(max_weight_error, error)
                max_influences = max(max_influences, sum(w > 1e-7 for w in ws))
                for joint, weight in zip(js, ws):
                    if weight > 1e-7:
                        influences[names[joint]] += 1
        triangles += local_triangles
        renderers.append({'name': node['name'], 'skin': 0, 'exportedVertices': vertex_count,
                          'triangles': local_triangles, 'weightedBones': sorted(influences),
                          'maximumNonzeroInfluencesPerVertex': max_influences,
                          'maximumWeightSumError': max_weight_error})
    require({r['name'] for r in renderers} == {r['name'] for r in metadata['renderers']}, 'Renderer metadata mismatch')
    require(triangles == metadata['triangles'], 'Triangle metadata mismatch')
    expected = {x['clip']: x for x in metadata['clips']}
    require(len(expected) == len(metadata['clips']), 'Duplicate metadata clip')
    require({a['name'] for a in doc['animations']} == set(expected), 'Animation roster mismatch')
    clips = []
    for animation in doc['animations']:
        name = animation['name']
        meta = expected[name]
        seen = set()
        timing = []
        root_translation_constant = True
        rotation_norm_error = 0.0
        keys = 0
        for channel in animation['channels']:
            target = channel['target']
            require(target['node'] in joints and target['path'] in ('translation', 'rotation', 'scale'), 'Unexpected animation target')
            identity = (target['node'], target['path'])
            require(identity not in seen, 'Duplicate animation channel')
            seen.add(identity)
            sampler = animation['samplers'][channel['sampler']]
            require(sampler.get('interpolation', 'LINEAR') in ('LINEAR', 'STEP'), 'Unsupported interpolation in bounded review')
            time_rows = glb.accessor(sampler['input'])
            times = [r[0] for r in time_rows]
            require(doc['accessors'][sampler['input']]['type'] == 'SCALAR' and len(times) >= 2,
                    'Invalid animation times')
            require(times[0] >= 0 and all(b > a for a, b in zip(times, times[1:])), 'Nonmonotonic animation times')
            require(abs(times[0] - meta['frames'][0] / meta['fps']) <= 1e-5
                    and abs(times[-1] - meta['frames'][1] / meta['fps']) <= 1e-5
                    and abs(times[-1] - times[0] - meta['duration_seconds']) <= 1e-5, 'Clip frame/duration mismatch')
            require(all(abs(t * meta['fps'] - round(t * meta['fps'])) < 2e-4 for t in times), 'Keys not on declared frame grid')
            values = glb.accessor(sampler['output'])
            width = 4 if target['path'] == 'rotation' else 3
            require(len(values) == len(times) and all(len(v) == width for v in values), 'Animation output shape mismatch')
            if target['path'] == 'rotation':
                error = max(abs(math.sqrt(sum(x*x for x in v)) - 1) for v in values)
                require(error < 1e-4, 'Invalid rotation quaternion')
                rotation_norm_error = max(rotation_norm_error, error)
            if nodes[target['node']]['name'] == 'Root' and target['path'] == 'translation':
                root_translation_constant = all(max(abs(a-b) for a, b in zip(values[0], v)) < 1e-6 for v in values)
            timing.append((times[0], times[-1], len(times)))
            keys += len(times)
        require(len(seen) == 66 and len(animation['samplers']) == 66, 'Expected complete 22-bone TRS channels')
        require(meta['in_place'] is True and meta['gameplay_events'] is False, 'Metadata claims gameplay animation authority')
        clips.append({'name': name, 'channels': len(seen), 'samplers': len(animation['samplers']),
                      'keySamplesAcrossChannels': keys, 'keyCountRange': [min(x[2] for x in timing), max(x[2] for x in timing)],
                      'startSeconds': min(x[0] for x in timing), 'endSeconds': max(x[1] for x in timing),
                      'declaredDurationSeconds': meta['duration_seconds'], 'frameGridFps': meta['fps'],
                      'timesStrictlyIncreasing': True, 'rootTranslationConstant': root_translation_constant,
                      'maximumQuaternionNormError': rotation_norm_error})
    require(all(c['rootTranslationConstant'] for c in clips), 'Unexpected animated Root translation')
    forbidden = {'modelstats', 'hitpoints', 'armorclass', 'damagedice', 'movementrange', 'abilityscores'}
    suspicious = []
    def scan(value, trail):
        if isinstance(value, dict):
            for key, child in value.items():
                if key.lower().replace('_', '') in forbidden:
                    suspicious.append(trail + '/' + key)
                scan(child, trail + '/' + key)
        elif isinstance(value, list):
            for index, child in enumerate(value):
                scan(child, trail + '/' + str(index))
    scan(doc, 'gltf')
    scan(metadata, 'metadata')
    require(not suspicious, 'Mechanical stat key in model data')
    return {'id': metadata['id'], 'role': metadata['role'], 'glbSha256': sha(path),
            'skinCount': 1, 'jointCount': 22, 'jointOrder': names, 'topology': topology,
            'topologySha256': hashlib.sha256(json.dumps(topology, separators=(',', ':')).encode()).hexdigest(),
            'restPoseSha256': hashlib.sha256(json.dumps([nodes[i] for i in joints], sort_keys=True).encode()).hexdigest(),
            'triangles': triangles, 'renderers': renderers, 'clips': clips,
            'accessorsDecoded': len(glb.cache), 'mechanicalStatKeysFound': suspicious,
            'declaredHeightMetersArtOnly': metadata['height_m']}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('package', type=Path)
    parser.add_argument('--output', type=Path)
    args = parser.parse_args()
    package = args.package.resolve()
    output = args.output or package.parent / 'MODEL_STRUCTURE_REVIEW.json'
    manifest = json.loads((package / 'MANIFEST.json').read_text(encoding='utf-8-sig'))
    errors = []
    entries = []
    seen = set()
    for entry in manifest['entries']:
        relative = entry['path']
        path = (package / relative).resolve()
        require(path.is_relative_to(package) and relative not in seen, 'Unsafe/duplicate manifest path')
        seen.add(relative)
        ok = path.is_file() and path.stat().st_size == entry['bytes'] and sha(path) == entry['sha256']
        entries.append({'path': relative, 'bytes': entry['bytes'], 'sha256': entry['sha256'], 'matches': ok})
        if not ok:
            errors.append('Manifest mismatch: ' + relative)
    actual = {p.relative_to(package).as_posix() for p in package.rglob('*') if p.is_file()}
    unlisted = sorted(actual - seen - {'MANIFEST.json'})
    if unlisted:
        errors.append('Unlisted package files: ' + repr(unlisted))
    documents = []
    for path in sorted((package / 'Docs').glob('*.json')):
        data = json.loads(path.read_text(encoding='utf-8-sig'))
        documents.append({'path': path.relative_to(package).as_posix(), 'sha256': sha(path),
                          'topLevelKeys': sorted(data) if isinstance(data, dict) else 'array'})
    expected_ids = ['Paladin', 'Cleric', 'Soldier', 'Thief'] + ['DeepDwarf%02d' % i for i in range(1, 7)]
    glbs = sorted((package / 'PortableGLB').glob('*.glb'))
    require({p.stem for p in glbs} == set(expected_ids), 'GLB roster mismatch')
    models = []
    for path in glbs:
        try:
            meta = json.loads((package / 'Docs' / (path.stem + '.json')).read_text(encoding='utf-8-sig'))
            require(meta['id'] == path.stem, 'Metadata ID mismatch')
            models.append(inspect_model(path, meta))
        except Exception as error:
            errors.append(path.name + ': ' + repr(error))
    fbx = sorted((package / 'Assets/DecenniumPlaceholders/Models').glob('*.fbx'))
    require({p.stem for p in fbx} == set(expected_ids), 'FBX file roster mismatch')
    roles = dict(collections.Counter(m['role'] for m in models))
    topology_hashes = sorted({m['topologySha256'] for m in models})
    if len(topology_hashes) != 1:
        errors.append('Joint hierarchy differs across models')
    clips = [clip for m in models for clip in m['clips']]
    summary = json.loads((package / 'Docs/PACKAGE_SUMMARY.json').read_text(encoding='utf-8-sig'))
    if summary['models'] != len(models) or summary['clip_instances_per_format'] != len(clips):
        errors.append('Package summary count mismatch, possibly due to preceding model failures')
    report = {'schemaVersion': 1, 'reviewer': 'campfire_native_map',
              'reviewedAtUtc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
              'status': 'PASS_STATIC_STRUCTURE' if not errors else 'FAIL_STATIC_STRUCTURE',
              'scope': 'Independent Python stdlib GLB JSON/BIN and metadata inspection; supplied scripts were not executed.',
              'package': str(package), 'reviewScriptSha256': sha(Path(__file__)),
              'manifestSha256': sha(package / 'MANIFEST.json'), 'manifestEntries': entries,
              'unlistedFiles': unlisted, 'errors': errors, 'metadataDocumentsParsed': documents,
              'actualRoleCounts': roles, 'modelCount': len(models), 'fbxFilesPresent': len(fbx),
              'fbxValidation': 'Existence and manifest hashes only; no FBX decode, Blender or Unity import performed.',
              'clipInstances': len(clips), 'distinctClipNames': sorted({c['name'] for c in clips}),
              'animationChannels': sum(c['channels'] for c in clips),
              'animationTimeOrigin': 'Exported keys use declared Blender frame numbers divided by 30, beginning at frame 1 (1/30 second), not time zero. Key span matches declared duration.',
              'reviewerCorrection': 'The initial independent checker incorrectly assumed zero-based key times. Actual binary inspection established the documented frame-1 origin; the checker now verifies frame endpoints and elapsed duration against metadata.',
              'trianglesTotal': sum(m['triangles'] for m in models),
              'sharedJointTopology': len(topology_hashes) == 1, 'topologyHashes': topology_hashes,
              'distinctRestPoseHashes': len({m['restPoseSha256'] for m in models}), 'models': models,
              'authorityBoundary': {'modelStatsDataDetected': False,
                  'allRoleClipMetadataGameplayEventsFalse': True,
                  'interpretation': 'Mesh dimensions, role labels, clip names, frame durations and cosmetic attachments supply no gameplay statistics or command authority. Runtime presentation scripts were not executed or exhaustively audited here.'},
              'limits': ['Same named 22-bone hierarchy establishes structural compatibility only; proportions/rest poses differ and generic clip retargeting across actors is not validated.',
                         'Equipment is represented by separately skinned mesh groups and their observed bone weights, not authoritative native item custody or dynamic attachment procedures.',
                         'No visual pose/mesh-quality judgment, contact/IK/foot-locking check, certified Humanoid Avatar, FBX import, Unity rig/Animator playback, Play Mode or Windows build qualification.',
                         'Supplied Blender/export/static validation reports were parsed as package data, not adopted as independent runtime evidence.']}
    output.write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({'status': report['status'], 'manifestEntries': len(entries), 'errors': errors,
                      'roleCounts': roles, 'models': len(models), 'clipInstances': len(clips),
                      'distinctClipNames': len(report['distinctClipNames']), 'channels': report['animationChannels'],
                      'triangles': report['trianglesTotal'], 'output': str(output)}))
    return 1 if errors else 0


if __name__ == '__main__':
    raise SystemExit(main())
