#!/usr/bin/env python3
"""Stage the standalone Galilee game alongside the existing Unity player."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import shutil
import subprocess

from release_contract import ROOT, contract, manifest_contract

PROFILE = contract('gospel-deep-water')
PLAYER = ROOT / 'Games/PathOfDawnFirstPerson/Web'
PROOF = ROOT / PROFILE['reportRoots']['PathOfDawn'] / 'Review'
PREFIX = 'games/path-of-dawn/'
MANIFEST = 'build-manifest.json'
BUDGET = 985_000_000
CLASSIC = PREFIX + 'classic.html'
ENTRY = PREFIX + 'index.html'
COVER = PREFIX + 'art/title.webp'
LFS = b'version https://git-lfs.github.com/spec/v1'


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def regular(path):
    require(path.is_file() and path.resolve() == path.absolute(), f'Expected regular file {path}')
    return path


def safe(name):
    p = PurePosixPath(name)
    require(name and p.parts and not p.is_absolute() and name == p.as_posix() and '\\' not in name
            and '..' not in p.parts, f'Invalid path {name}')
    return name


def read(path):
    return json.loads(regular(path).read_bytes())


def compact(value):
    return (json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(',', ':')) + '\n').encode()


def git(root, *args):
    return subprocess.check_output(['git', '--no-lazy-fetch', *args], cwd=root)


def blob(data):
    return hashlib.sha1(b'blob ' + str(len(data)).encode() + b'\0' + data).hexdigest()


def tree(root, ref, *paths):
    require(re.fullmatch('[0-9a-f]{40}', ref), 'Full Git revision required')
    result = {}
    for row in git(root, 'ls-tree', '-rz', ref, '--', *paths).split(b'\0'):
        if row:
            meta, name = row.split(b'\t', 1)
            mode, kind, oid = meta.split()
            require(kind == b'blob' and mode in (b'100644', b'100755'), 'Unexpected Git entry')
            result[safe(name.decode())] = oid.decode()
    return result


def source_file(path, objects):
    data = regular(path).read_bytes()
    name = path.relative_to(ROOT).as_posix()
    require(0 < len(data) <= 100 * 1024**2 and not data.startswith(LFS), 'Missing source bytes ' + name)
    digest = hashlib.sha256(data).hexdigest()
    pointer = LFS + f'\noid sha256:{digest}\nsize {len(data)}\n'.encode()
    require(objects.get(name) in (blob(data), blob(pointer)), 'Source differs from revision ' + name)
    return digest


def previous_site(baseline, ref):
    previous = read(baseline / MANIFEST)
    objects = tree(baseline, ref)
    require(manifest_contract(previous)['name'] == 'gospel-cast' and previous['publishReady'] is True
            and previous['gameRevisions']['FantasyCards'] == PROFILE['revisions']['FantasyCards'],
            'Verified pre-migration site required')
    require(set(objects) == set(previous['files']) | {MANIFEST} and CLASSIC not in objects,
            'Unexpected prior inventory')
    for name, oid in objects.items():
        data = regular(baseline / name).read_bytes()
        require(blob(data) == oid and not data.startswith(LFS), 'Baseline blob differs ' + name)
        if name != MANIFEST:
            require(hashlib.sha256(data).hexdigest() == previous['files'][name],
                    'Baseline digest differs ' + name)
    return previous


def browser_checks(proof, game):
    version = hashlib.sha256(compact(game)).hexdigest()
    require(proof['revision'] == PROFILE['revisions']['PathOfDawn']
            and proof['projectFingerprint'] == version, 'Untested game files')
    reports = proof['browser']
    for name, control in (('desktop', 'keyboard and mouse'), ('mobile', 'touch events')):
        report = reports[name]
        require(report['status'] == 'passed' and report['normalInput'] == control
                and report['webgl'] and not report['pageErrors'] and not report['consoleErrors']
                and not report['requestFailures'] and report['verifiedFiles'] == game, 'Browser check failed ' + name)
        require({'title', 'play', 'view', 'walk', 'resumed', 'map', 'journal', 'settings'} <= report['screens'].keys()
                and report['resumed'] and report['movement'][0][:2] != report['movement'][1][:2]
                and all(re.fullmatch('[0-9a-f]{64}', v) for v in report['screens'].values()),
                'Missing visual evidence ' + name)
    return version


def stage(args):
    previous = previous_site(args.baseline, args.baseline_public_commit)
    ci = read(args.ci)
    require(ci['commit'] == args.source_commit and ci['conclusions'] == {'core': 'success', 'pages-helper': 'success'},
            'Current CI required')
    sources = tree(ROOT, args.source_commit, 'Games/PathOfDawnFirstPerson', 'Tools/Web', PROOF.relative_to(ROOT).as_posix())
    game = {}
    changed = {'index.html': ROOT / 'Tools/Web/index.html'}
    expected = {name for name in sources if name.startswith(PLAYER.relative_to(ROOT).as_posix() + '/')}
    actual = {path.relative_to(ROOT).as_posix() for path in PLAYER.rglob('*') if path.is_file()}
    require(actual == expected, 'Player paths differ from revision')
    for name in sorted(actual):
        path = ROOT / name
        rel = safe(path.relative_to(PLAYER).as_posix())
        target = PREFIX + rel
        require(target == ENTRY or (target not in previous['files'] and target != CLASSIC
                and rel.split('/')[0] not in ('Build', 'ThirdParty')), 'Collision ' + rel)
        game[rel] = source_file(path, sources)
        changed[target] = path
    require({'index.html', 'vendor/three.min.js', 'vendor/three.LICENSE.txt'} <= game.keys(),
            'Launcher and Three.js distribution required')
    require(any('classic.html' in p.read_text() for p in PLAYER.iterdir() if p.suffix in ('.js', '.html')),
            'In-game link to the Unity player required')
    proof_file = PROOF / 'validation.json'
    source_file(proof_file, sources)
    proof = read(proof_file)
    require(COVER in changed and COVER in changed['index.html'].read_text(), 'Missing portal cover')
    for target in ('index.html', COVER):
        require(source_file(changed[target], sources) == proof['portal'][target], 'Portal differs ' + target)
    require(proof['priorPublic'] == args.baseline_public_commit and proof['priorMain'] == previous['sourceCommit'],
            'Prior revisions differ')
    classic = proof['classic']
    runtime = {Path(name).name: sha for name, sha in previous['files'].items() if name.startswith(PREFIX + 'Build/')}
    require(classic['status'] == 'passed' and classic['sha256'] == previous['files'][ENTRY]
            and classic['entry'] == CLASSIC and len(runtime) == 4 and classic['runtime'] == runtime,
            'The previous player needs a verified launch')
    fingerprint = browser_checks(proof, game)
    files = {name: args.baseline / name for name in previous['files']}
    files[CLASSIC] = files[ENTRY]
    files.update(changed)
    hashes = dict(previous['files'])
    hashes[CLASSIC] = hashes[ENTRY]
    hashes.update({name: hashlib.sha256(p.read_bytes()).hexdigest() for name, p in changed.items()})
    original = {'publicCommit': args.baseline_public_commit, 'sourceCommit': previous['sourceCommit']}
    manifest = dict(releaseProfile=PROFILE['name'], currentTargets=['Web'], createdUtc=datetime.now(timezone.utc).isoformat(),
                    publishReady=True, gameRevisions=PROFILE['revisions'], contentVersions=PROFILE['contents'],
                    sourceCommit=args.source_commit, sourceDirty=False, files=hashes,
                    browserProfiles=['Desktop', 'Mobile'], browserProfilesByGame={'PathOfDawn': ['Desktop', 'Mobile'], 'FantasyCards': []},
                    browserReportRootsByGame=PROFILE['reportRoots'], preservedGameBaselines={'FantasyCards': original},
                    classicPlayer=dict(original, entry=CLASSIC, revision=previous['gameRevisions']['PathOfDawn']),
                    currentBuilds={'PathOfDawn': {'projectFingerprint': fingerprint}},
                    currentBrowserReports={'PathOfDawn': {k: v['screens'] for k, v in proof['browser'].items()}},
                    siteBudgetBytesIncludingManifest=BUDGET)
    manifest_contract(manifest)
    raw = compact(manifest)
    total = sum(p.stat().st_size for p in files.values()) + len(raw)
    require(total < BUDGET, f'Site exceeds budget at {total} bytes')
    out = args.output.absolute()
    require(not out.exists() and out.resolve() == out, 'Fresh output directory required')
    out.mkdir()
    for name, source in files.items():
        target = out / safe(name)
        target.parent.mkdir(exist_ok=True, parents=True)
        shutil.copyfile(source, target)
        require(hashlib.sha256(target.read_bytes()).hexdigest() == hashes[name], 'Copy differs ' + name)
    (out / '.firstgame-web-output').write_text('Generated by Tools/Web/stage-deep-water.py\n')
    (out / MANIFEST).write_bytes(raw)
    print(json.dumps(dict(status='staged', files=len(files) + 1, bytes=total,
                          manifestSha256=hashlib.sha256(raw).hexdigest())))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for option in ('baseline', 'output', 'ci'):
        parser.add_argument('--' + option, type=Path, required=True)
    parser.add_argument('--source-commit', required=True)
    parser.add_argument('--baseline-public-commit', required=True)
    stage(parser.parse_args())
