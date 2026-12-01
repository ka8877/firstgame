"""Play Mary's optional visit through the live Unity canvas with ordinary keyboard or touch input."""
from io import BytesIO
from pathlib import Path
import re
import sys
from time import monotonic

# The same driver is also launched with runpy by the public-origin validator.
sys.path.insert(0, str(Path(__file__).resolve().parent))
import browser_smoke as smoke


def play_visitation(page, browser, profile, report, tessdata):
    touch = profile == 'mobile'
    session = page.context.new_cdp_session(page) if touch else None
    item = 'water' if touch else 'bread'
    report['selectedSupply'] = item
    report['normalInput'] = 'touch events' if touch else 'keyboard and mouse'
    confirmed = report['confirmed'] = {}

    def press(position):
        if touch:
            smoke.do_touch(session, page, position, ms=400)
        else:
            page.mouse.click(**smoke.point(page, position), delay=400)
        page.wait_for_timeout(550)

    def observe(name, bounds, words, psm=7):
        deadline = monotonic() + 90
        pixels, observed = None, ''
        while monotonic() < deadline:
            pixels = page.screenshot(timeout=55000)
            frame = smoke.actual_canvas(page, BytesIO(pixels))
            observed = smoke.visible_text(frame, bounds, tessdata, psm)
            normalized = re.sub(r'\s+', '', observed)
            if any(word in normalized for word in words):
                smoke.screenshot(page, report, name, pixels)
                return observed
            page.wait_for_timeout(500)
        if pixels:
            smoke.screenshot(page, report, name + '-last-visible', pixels)
        raise AssertionError(f'{name} did not show {words}: {observed!r}')

    def leave_title(position):
        title_bounds = (70, 369, 277, 402)
        def title_is_visible():
            pixels = page.screenshot(timeout=55000)
            frame = smoke.actual_canvas(page, BytesIO(pixels))
            return '새여정시작' in re.sub(r'\s+', '', smoke.visible_text(frame, title_bounds, tessdata))
        deadline = monotonic() + 30
        while not title_is_visible() and monotonic() < deadline:
            page.wait_for_timeout(500)
        assert title_is_visible(), 'The New Journey button must be completely rendered before interaction.'
        page.wait_for_timeout(1100)
        for _ in range(4):
            press(position)
            page.wait_for_timeout(850)
            if not title_is_visible():
                return
        raise AssertionError('The title still shows after a confirmed ordinary click on its active control.')

    def reload_slot():
        page.reload(wait_until='domcontentloaded', timeout=35000)
        smoke.wait_title(page)
        leave_title((.18086, .82292))

    def open_and_close_bible(name):
        press((.902, .075))
        observe(name, (20, 0, 940, 215), ('성경전서', '성경', '말씀'), 11)
        press((.86, .928))

    packed_button = (665, 453, 890, 497)
    dialogue = (148, 369, 913, 469)
    blessing = ('가운데복', '복을받', '네가품은', '이루어지리라', '믿은너는')
    song = ('제영혼', '주님을높', '제마음', '구원하시', '기뻐해요')

    smoke.screenshot(page, report, 'title')
    leave_title((.18086, .71181))
    observe('annunciation', dialogue, ('요셉과정혼', '마리아는다윗', '정혼한처녀'), 6)
    press((.832, .903))
    observe('gabriel', dialogue, ('두려워하지', '아들을낳을', '이름을예수라'), 6)
    press((.832, .903))
    observe('mary-invitation', (713, 467, 872, 501), ('길떠날채비', '떠날채비'))
    press((.832, .903))
    observe('packing-choice', (45, 428, 882, 515), ('무엇을챙', '챙길까요', '물병챙기기'), 11)
    if touch:
        # The tall leather loop is the projected grip of the physical waterskin, above the UI tray.
        press((.489, .455))
    else:
        page.keyboard.press('1', delay=150)
    page.wait_for_timeout(950)
    smoke.screenshot(page, report, 'packing-action')
    confirmed['packed'] = observe('packed-supply', packed_button, ('산길로출발', '산길로', '출발'))
    open_and_close_bible('packing-bible')
    observe('packed-after-book', packed_button, ('산길로출발', '산길로', '출발'))
    reload_slot()
    observe('packed-resumed', packed_button, ('산길로출발', '산길로', '출발'))
    press((.815, .879))
    page.wait_for_timeout(650)
    smoke.screenshot(page, report, 'departure')
    confirmed['greeting'] = observe('elizabeth-greeting', dialogue, blessing, 6)
    open_and_close_bible('greeting-bible')
    observe('greeting-after-book', dialogue, blessing, 6)
    reload_slot()
    confirmed['restoredGreeting'] = observe('greeting-restored', dialogue, blessing, 6)
    press((.832, .903))
    confirmed['maryReply'] = observe('mary-reply', dialogue, song, 6)
    press((.832, .903))
    confirmed['joseph'] = observe('joseph-return', dialogue, ('잉태를알게', '드러내지않고', '끊고자생각', '알게된요셉'), 6)
    if session:
        session.detach()


if __name__ == '__main__':
    smoke.main(play_visitation)
