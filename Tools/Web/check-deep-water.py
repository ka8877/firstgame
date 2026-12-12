#!/usr/bin/env python3
"""Exercise the shipped chapter with keyboard/mouse or emulated touchscreen input."""
import argparse
import hashlib
import json
from pathlib import Path
from urllib.parse import urljoin, urlsplit

from playwright.sync_api import sync_playwright

WEB = Path(__file__).resolve().parents[2] / 'Games/PathOfDawnFirstPerson/Web'


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def walk_with_touch(page):
    box = page.locator('#stick').bounding_box()
    require(box, 'Missing virtual stick')
    x, y = box['x'] + box['width'] / 2, box['y'] + box['height'] / 2
    session = page.context.new_cdp_session(page)
    try:
        session.send('Input.dispatchTouchEvent', {'type': 'touchStart', 'touchPoints': [{'x': x, 'y': y}]})
        for delta in (12, 24, 36):
            session.send('Input.dispatchTouchEvent', {'type': 'touchMove', 'touchPoints': [{'x': x, 'y': y - delta}]})
            page.wait_for_timeout(140)
        page.wait_for_timeout(820)
        session.send('Input.dispatchTouchEvent', {'type': 'touchEnd', 'touchPoints': []})
    finally:
        session.detach()


def check(page, args, report):
    touch = args.profile == 'mobile'
    web = args.player
    files = {p.relative_to(web).as_posix(): digest(p.read_bytes()) for p in sorted(web.rglob('*')) if p.is_file()}
    require('index.html' in files, 'Missing web entry')
    page.set_default_timeout(45000)
    page.on('pageerror', lambda exc: report['pageErrors'].append(str(exc)))
    page.on('console', lambda msg: report['consoleErrors'].append(msg.text) if msg.type == 'error' else None)
    page.on('requestfailed', lambda request: report['requestFailures'].append(urlsplit(request.url).path))

    def choose(selector, key=None):
        if touch:
            page.locator(selector).tap()
        elif key:
            page.keyboard.press(key)
        else:
            page.locator(selector).click()
        page.wait_for_timeout(480)

    def shot(key):
        frame = page.screenshot(path=str(args.output / (key + '.png')))
        require(len(frame) > 12000, 'Suspiciously empty capture ' + key)
        report['screens'][key] = digest(frame)
        print(args.profile, key, len(frame), flush=True)

    entry = page.goto(args.url, wait_until='domcontentloaded')
    require(entry.ok and files['index.html'] == digest(entry.body()), 'Incorrect launcher')
    page.locator('#begin').wait_for()
    page.evaluate('document.fonts.ready.then(()=>true)')
    page.wait_for_timeout(950)
    require('깊은 데로' in page.title(), 'Incorrect title')
    shot('title')
    choose('#titleOptions')
    classic = page.locator('#panel a[href*="classic.html"]')
    require(classic.count() == 1 and urljoin(page.url, classic.get_attribute('href')) == urljoin(page.url, 'classic.html'),
            'Previous version unavailable')
    choose('#panel .close', 'Escape')
    choose('#begin')
    page.locator('#world canvas').first.wait_for()
    page.locator('#hud').wait_for()
    page.locator('#location').wait_for(state='hidden')
    page.wait_for_timeout(500)
    report['webgl'] = page.locator('#world canvas').first.evaluate("""canvas => {
        const gl = canvas.getContext('webgl2') || canvas.getContext('webgl');
        return gl && !gl.isContextLost() && gl.getParameter(gl.VERSION);
    }""")
    require(report['webgl'], 'No active WebGL context')
    report['task'] = page.locator('#task').inner_text()
    require(report['task'].strip(), 'Missing current objective')
    shot('play')

    def saved():
        return page.evaluate("JSON.parse(localStorage.getItem('galilee.deep.v1'))")

    initial = saved()
    if touch:
        walk_with_touch(page)
    else:
        page.keyboard.down('w')
        page.wait_for_timeout(1150)
        page.keyboard.up('w')
    page.wait_for_timeout(700)
    shot('walk')
    report['movement'] = [initial['pos'], saved()['pos']]
    require(report['movement'][0][:2] != report['movement'][1][:2], 'No movement recorded')
    choose('#viewBtn', 'v')
    page.locator('#toast').wait_for(state='hidden')
    require(page.evaluate("JSON.parse(localStorage.getItem('galilee.view.v1')).third === false"),
            'First-person switch failed')
    shot('view')
    for key, selector, shortcut in (('map', '#map', 'm'), ('journal', '#journalBtn', 'j'), ('settings', '#settingsBtn', 'Escape')):
        choose(selector, shortcut)
        page.locator('#panel').wait_for()
        title = page.locator('#panelTitle').inner_text()
        require(title.strip(), 'Empty panel ' + key)
        report['panels'][key] = title
        page.wait_for_function("document.querySelector('#veil').getAnimations().every(a => a.playState === 'finished')")
        page.evaluate('new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done(true))))')
        shot(key)
        if key == 'settings':
            choose('#panel button:has-text("저장하고 시작 화면으로")')
        else:
            choose('#panel .close', 'Escape')
        page.locator('#panel').wait_for(state='hidden')
    slot = saved()
    page.reload(wait_until='domcontentloaded')
    require('이어서' in page.locator('#begin').inner_text(), 'Missing continue option after reload')
    choose('#begin')
    page.locator('#hud').wait_for()
    page.locator('#location').wait_for(state='hidden')
    restored = saved()
    require(slot['zone'] == restored['zone'] and slot['step'] == restored['step']
            and all(abs(a - b) < .01 for a, b in zip(slot['pos'], restored['pos'])),
            'Restored a different area, step or location')
    report['resumed'] = {'zone': restored['zone'], 'step': restored['step'], 'position': restored['pos']}
    shot('resumed')
    report['verifiedFiles'] = page.evaluate("""async files => {
        const result = {};
        for (const name of files) {
            const response = await fetch(new URL(name, location.href), {cache:'force-cache'});
            if (!response.ok) throw Error(name + ' returned ' + response.status);
            const hash = await crypto.subtle.digest('SHA-256', await response.arrayBuffer());
            result[name] = Array.from(new Uint8Array(hash), n => n.toString(16).padStart(2, '0')).join('');
        }
        return result;
    }""", list(files))
    require(report['verifiedFiles'] == files, 'Browser resources differ from release')
    require(not report['pageErrors'] and not report['consoleErrors'] and not report['requestFailures'],
            'Browser reported errors')


def run(args):
    mobile = args.profile == 'mobile'
    width, height = (844, 390) if mobile else (1280, 720)
    args.output.mkdir(parents=True)
    report = dict(status='failed', profile=args.profile, viewport=[width, height],
                  normalInput='touch events' if mobile else 'keyboard and mouse', screens={}, panels={},
                  pageErrors=[], consoleErrors=[], requestFailures=[])
    with sync_playwright() as api:
        flags = ['--disable-dev-shm-usage', '--ignore-gpu-blocklist', '--lang=ko-KR']
        if args.headed:
            flags += ['--ozone-platform=x11', '--use-gl=angle', '--use-angle=gl']
        browser = api.chromium.launch(executable_path=args.chromium, headless=not args.headed, args=flags,
                                      proxy={'server': args.proxy} if args.proxy else None)
        try:
            report['chromium'] = browser.version
            page = browser.new_page(locale='ko-KR', viewport={'width': width, 'height': height},
                                    device_scale_factor=1, has_touch=mobile, is_mobile=mobile)
            check(page, args, report)
            report['status'] = 'passed'
        finally:
            (args.output / 'report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n')
            browser.close()


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('url')
    parser.add_argument('profile', choices=['desktop', 'mobile'])
    parser.add_argument('output', type=Path)
    parser.add_argument('--chromium')
    parser.add_argument('--headed', action='store_true')
    parser.add_argument('--proxy')
    parser.add_argument('--player', type=Path, default=WEB)
    run(parser.parse_args())
