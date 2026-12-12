"""Explicit release presets; an unchanged game keeps its earlier evidence."""
from pathlib import Path
import hashlib
import json

ROOT = Path(__file__).resolve().parents[2]
MODERN = {
    'name': 'modern',
    'revisions': {'FantasyCards': 'fm-modern-2026-10-26', 'PathOfDawn': 'gospel-modern-2026-10-26'},
    'contents': {'FantasyCards': 'fm-classic-0.1.0', 'PathOfDawn': 'gospel-0.1.0'},
    'reportRoots': {game: 'Artifacts/Validation/Modern' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': []
}
FIDELITY = {
    'name': 'fm-fidelity',
    'revisions': {'FantasyCards': 'fm-fidelity-2026-10-27', 'PathOfDawn': 'gospel-modern-2026-10-26'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {'FantasyCards': 'Artifacts/Validation/FmFidelity', 'PathOfDawn': 'Artifacts/Validation/Modern'},
    'preservedGames': ['PathOfDawn']
}
DETAIL = {
    'name': 'detail',
    'revisions': {'FantasyCards': 'fm-detail-2026-10-27', 'PathOfDawn': 'gospel-natural-2026-10-27'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/Detail' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': []
}
ARCANA = {
    'name': 'arcana',
    'revisions': {'FantasyCards': 'fm-arcana-2026-10-27', 'PathOfDawn': 'gospel-authored-2026-10-27'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/Arcana' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': []
}

RESTORATION = {
    'name': 'restoration',
    'revisions': {'FantasyCards': 'fm-restoration-2026-10-27', 'PathOfDawn': 'gospel-toon-2026-10-27'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/Restoration' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': []
}

LUMINOUS = {
    'name': 'luminous',
    'revisions': {'FantasyCards': 'fm-restoration-2026-10-27', 'PathOfDawn': 'gospel-luminous-2026-10-28'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {'FantasyCards': 'Artifacts/Validation/Restoration', 'PathOfDawn': 'Artifacts/Validation/Luminous'},
    'preservedGames': ['FantasyCards']
}


RENEWAL = {
    'name': 'renewal',
    'revisions': {'FantasyCards': 'fm-chronicle-2026-10-29', 'PathOfDawn': 'gospel-chronicle-2026-10-29'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/Chronicle' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}

QUEST = {
    'name': 'quest',
    'revisions': {'FantasyCards': 'fm-quest-2026-10-30', 'PathOfDawn': 'gospel-journey-2026-10-30'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/Quest' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}


REPRISE = {
    'name': 'reprise',
    'revisions': {'FantasyCards': 'fm-reprise-2026-11-02', 'PathOfDawn': 'gospel-storybook-2026-11-02'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/Reprise' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}


RESTAGE = {
    'name': 'restage',
    'revisions': {'FantasyCards': 'fm-restage-2026-11-02', 'PathOfDawn': 'gospel-canopy-2026-11-02'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/Restage' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}


NATIVITY = {
    'name': 'nativity',
    'revisions': {'FantasyCards':'fm-nativity-2026-11-02','PathOfDawn':'gospel-nativity-2026-11-02'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game:'Artifacts/Validation/Nativity' for game in ('FantasyCards','PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}

ENCOUNTER = {
    'name': 'autonomy-g1',
    'revisions': {'FantasyCards': 'fm-nativity-2026-11-02', 'PathOfDawn': 'gospel-encounter-2026-11-03'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {'FantasyCards': 'Artifacts/Validation/Nativity', 'PathOfDawn': 'Artifacts/Validation/Autonomy/G1-2026-11-03'},
    'preservedGames': ['FantasyCards'],
    'currentTargets': ['Web']
}

FACING = {
    'name': 'autonomy-g2',
    'revisions': {'FantasyCards': 'fm-nativity-2026-11-02', 'PathOfDawn': 'gospel-facing-2026-11-03'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {'FantasyCards': 'Artifacts/Validation/Nativity', 'PathOfDawn': 'Artifacts/Validation/Autonomy/G2-2026-11-03/BrowserV2'},
    'preservedGames': ['FantasyCards'],
    'currentTargets': ['Web']
}


CANON_ART = {
    'name': 'canon-art',
    'revisions': {'FantasyCards': 'fm-canon-2026-11-09', 'PathOfDawn': 'gospel-canon-2026-11-09'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/CanonArt-2026-11-09' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}

LIVING_CLASSIC = {
    'name': 'living-classic',
    'revisions': {'FantasyCards': 'fm-classic-ui-2026-11-10', 'PathOfDawn': 'gospel-living-rpg-2026-11-10'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/LivingRpgClassic-2026-11-10' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}

CLIENT_MOTION = {
    'name': 'client-motion',
    'revisions': {'FantasyCards': 'fm-client-match-2026-11-11', 'PathOfDawn': 'gospel-character-motion-2026-11-11'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/ClientMotion-2026-11-11' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}

GOSPEL_NPR = {
    'name': 'gospel-npr',
    'revisions': {'FantasyCards': 'fm-client-match-2026-11-11', 'PathOfDawn': 'gospel-npr-2026-11-11'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/GospelNpr-2026-11-11' for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': ['FantasyCards'],
    'currentTargets': ['Web']
}

CLASSIC_NPR = {
    'name': 'classic-npr',
    'revisions': {'FantasyCards': 'fm-classic-library-2026-11-16',
                  'PathOfDawn': 'gospel-npr-polish-2026-11-16'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/ClassicNpr-2026-11-16'
                    for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}


SHARP_ILLUSTRATION = {
    'name': 'sharp-illustration',
    'revisions': {'FantasyCards': 'fm-sharp-client-2026-11-17',
                  'PathOfDawn': 'gospel-illustrated-anime-2026-11-17'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {game: 'Artifacts/Validation/SharpIllustration-2026-11-17'
                    for game in ('FantasyCards', 'PathOfDawn')},
    'preservedGames': [],
    'currentTargets': ['Web']
}


GOSPEL_VISUAL = {
    'name': 'gospel-visual',
    'revisions': {'FantasyCards': 'fm-sharp-client-2026-11-17',
                  'PathOfDawn': 'gospel-hero-visual-2026-11-20'},
    'contents': dict(MODERN['contents']),
    'reportRoots': {'FantasyCards': 'Artifacts/Validation/SharpIllustration-2026-11-17',
                    'PathOfDawn': 'Artifacts/Validation/GospelPolishRelease-2026-11-20'},
    'preservedGames': ['FantasyCards'],
    'currentTargets': ['Web']
}


GOSPEL_GALILEE = {
    **GOSPEL_VISUAL,
    'name': 'gospel-galilee',
    'revisions': {**GOSPEL_VISUAL['revisions'], 'PathOfDawn': 'gospel-galilee-cast-2026-11-27'},
    'reportRoots': {**GOSPEL_VISUAL['reportRoots'], 'PathOfDawn': 'Artifacts/Validation/GalileeCast'},
}


GOSPEL_ATELIER = {
    **GOSPEL_GALILEE,
    'name': 'gospel-atelier',
    'revisions': {**GOSPEL_GALILEE['revisions'], 'PathOfDawn': 'gospel-principal-atelier-2026-11-27'},
    'reportRoots': {**GOSPEL_GALILEE['reportRoots'], 'PathOfDawn': 'Artifacts/Validation/GalileeAtelier'},
}


GOSPEL_FIGURE = {
    **GOSPEL_ATELIER,
    'name': 'gospel-figure',
    'revisions': {**GOSPEL_ATELIER['revisions'], 'PathOfDawn': 'gospel-galilee-figure-2026-11-28'},
    'reportRoots': {**GOSPEL_ATELIER['reportRoots'], 'PathOfDawn': 'Artifacts/Validation/GalileeFigure'},
}


GOSPEL_NAZARETH_OPENING = {
    **GOSPEL_FIGURE,
    'name': 'gospel-nazareth-opening',
    'revisions': {**GOSPEL_FIGURE['revisions'], 'PathOfDawn': 'gospel-nazareth-opening-2026-12-01'},
    'reportRoots': {**GOSPEL_FIGURE['reportRoots'], 'PathOfDawn': 'Artifacts/Validation/NazarethOpening'},
}


GOSPEL_VISITATION = {
    **GOSPEL_NAZARETH_OPENING,
    'name': 'gospel-visitation',
    'revisions': {**GOSPEL_NAZARETH_OPENING['revisions'], 'PathOfDawn': 'gospel-visitation-2026-12-01'},
    'reportRoots': {**GOSPEL_NAZARETH_OPENING['reportRoots'], 'PathOfDawn': 'Artifacts/Validation/GospelVisitation'},
}


GOSPEL_CAST = {
    **GOSPEL_VISITATION,
    'name': 'gospel-cast',
    'revisions': {**GOSPEL_VISITATION['revisions'], 'PathOfDawn': 'gospel-cast-2026-12-10'},
    'reportRoots': {**GOSPEL_VISITATION['reportRoots'], 'PathOfDawn': 'Artifacts/Validation/GospelCast'},
}


GOSPEL_DEEP_WATER = {
    **GOSPEL_CAST,
    'name': 'gospel-deep-water',
    'revisions': {**GOSPEL_CAST['revisions'], 'PathOfDawn': 'gospel-deep-water-2026-12-13'},
    'contents': {**GOSPEL_CAST['contents'], 'PathOfDawn': 'gospel-deep-water-0.1.0'},
    'reportRoots': {**GOSPEL_CAST['reportRoots'], 'PathOfDawn': 'Artifacts/Validation/GospelDeepWater'},
}


def contract(name):
    if name == 'gospel-deep-water':
        return GOSPEL_DEEP_WATER
    if name == 'gospel-cast':
        return GOSPEL_CAST
    if name == 'gospel-visitation':
        return GOSPEL_VISITATION
    if name == 'gospel-nazareth-opening':
        return GOSPEL_NAZARETH_OPENING
    if name == 'gospel-figure':
        return GOSPEL_FIGURE
    if name == 'gospel-atelier':
        return GOSPEL_ATELIER
    if name == 'gospel-galilee':
        return GOSPEL_GALILEE
    if name == 'gospel-visual':
        return GOSPEL_VISUAL
    if name == 'sharp-illustration':
        return SHARP_ILLUSTRATION
    if name == 'classic-npr':
        return CLASSIC_NPR
    if name == 'gospel-npr':
        return GOSPEL_NPR
    if name == 'client-motion':
        return CLIENT_MOTION
    if name == 'living-classic':
        return LIVING_CLASSIC
    if name == 'canon-art':
        return CANON_ART
    if name == 'autonomy-g2':
        return FACING
    if name == 'autonomy-g1':
        return ENCOUNTER
    if name == 'nativity':
        return NATIVITY
    if name == 'restage':
        return RESTAGE
    if name == 'reprise':
        return REPRISE
    if name == 'quest':
        return QUEST
    if name == 'renewal':
        return RENEWAL
    if name == 'luminous':
        return LUMINOUS
    if name == 'restoration':
        return RESTORATION
    if name == 'modern':
        return MODERN
    if name == 'fm-fidelity':
        return FIDELITY
    if name == 'detail':
        return DETAIL
    if name == 'arcana':
        return ARCANA
    raise ValueError('Unknown explicit release profile: ' + str(name))


def manifest_contract(manifest):
    value = contract(manifest.get('releaseProfile', 'modern'))
    if manifest.get('gameRevisions') != value['revisions'] or manifest.get('contentVersions') != value['contents']:
        raise ValueError('Manifest revisions/content differ from its explicit release profile')
    if value.get('currentTargets') and manifest.get('currentTargets') != value['currentTargets']:
        raise ValueError('Manifest targets differ from the current explicit Web-only release')
    return value


def preserved_public():
    folder = ROOT / 'Artifacts/Validation/FmFidelity'
    record = json.loads((folder / 'preserved-gospel.json').read_text())
    for row in record['publicFiles']:
        path = folder / 'PreservedPublic' / row['file']
        if (not path.is_file() or path.stat().st_size != row['bytes']
                or hashlib.sha256(path.read_bytes()).hexdigest() != row['sha256']):
            raise ValueError('Preserved Gospel public file changed: ' + row['file'])
    return folder / 'PreservedPublic', record

