"""Drives the running widget on the test desktop as a hand would. behave.py DATA-FOLDER PID"""
import sys; sys.path.insert(0, __file__.rsplit('/', 1)[0]); from drive import *
data, pid = sys.argv[1], int(sys.argv[2]); bad = 0
def check(what, ok, seen=''):
    global bad; bad += not ok; print(('ok    ' if ok else 'WRONG ') + what, seen, flush=True)
def strip():
    """Where the hand (the sun or moon on the bars) stands: the lightest column over them."""
    X, Y, W, H = card(); w, h, b = pixels(area=(X, Y + H * 80 // 100, W, H * 10 // 100)); best = [0] * w
    for y in range(h):
        for i in range(w): q = (y * w + i) * 4; best[i] += b[q] + b[q + 1] + b[q + 2] > 560
    n = sum(best); return round(sum(i * v for i, v in enumerate(best)) / n) if n else -1
def children(kind):
    o = []
    for p in os.listdir('/proc'):
        if p.isdigit():
            try:
                if kind in open(f'/proc/{p}/cmdline').read().split('\0'): o.append(int(p))
            except OSError: pass
    return o
def until(f, t=4):
    e = time.time() + t
    while time.time() < e:
        v = f()
        if v: return v
        time.sleep(0.05)
    return f()

X, Y, W, H = card()
drag(X + 100, Y + 100, X + 40, Y + 160); time.sleep(0.3); a = card()
check('drag moves it', a == (X - 60, Y + 60, W, H), a); check('  and it is kept', settings(data)['x'] == str(X - 60), settings(data)['x'])
X, Y, W, H = card(); drag(X + W - 7, Y + H - 7, X + W + 93, Y + H + 93); time.sleep(0.4); a = card()
check('the corner makes it larger, in its shape', a[:2] == (X, Y) and 360 < a[2] < 400 and abs(a[3] - a[2] * 284 / 276) <= 1, a)
png('tests/out/l-large.png', pixels(area=(a[0] - 20, a[1] - 20, a[2] + 40, a[3] + 40)))
X, Y, W, H = card(); drag(X + 3, Y + H // 2, X + 3 + 500, Y + H // 2); time.sleep(0.4); a = card()
check('never smaller than 276', a[2] == 276 and abs(a[0] + a[2] - X - W) <= 1, a)
X, Y, W, H = card(); s0 = strip(); drag(X + s0, Y + H - 40, X + 200, Y + H - 40, 20); time.sleep(1.2); s1 = strip()
png('tests/out/l-hour.png', pixels(area=(X - 10, Y - 10, W + 20, H + 20)))
time.sleep(6); s2 = strip(); check('the hour follows the hand and stays', abs(s1 - 200) < 14 and s1 == s2, (s0, s1, s2))
click(X + 130, Y + 60); time.sleep(0.5); mid = strip(); time.sleep(2.5); s3 = strip()
check('a click on the sky glides back to now', abs(s3 - s0) <= 2 and mid != s1, (mid, s3)); check('  and moves nothing', card() == (X, Y, W, H), card())

def menu(*keys):
    t = time.time(); click(X + 130, Y + 60, 3); w = until(lambda: [v for v in windows('.*') if v != widget() and 200 < rect(v)[3] < 900]); took = time.time() - t
    time.sleep(0.35)
    if keys: xdo('key', *keys)
    return w, took
w, took = menu(); check('a right-click opens the menu', bool(w), f'{took:.2f} s')
if w: a = rect(w[0]); png('tests/out/l-menu.png', pixels(area=(a[0] - 140, a[1] - 90, a[2] + 160, a[3] + 110)))
xdo('key', 'Escape'); check('  Escape closes it', until(lambda: not children('--menu')))
def option(letter, key, want):
    menu(letter); r = until(lambda: settings(data).get(key) == want); check(f'menu: {key} = {want}', r); until(lambda: not children('--menu')); time.sleep(0.2)
option('f', 'fahrenheit', '1'); option('f', 'fahrenheit', '0'); option('2', 'clock24', '1'); option('i', 'bigtime', '1')
time.sleep(0.3); png('tests/out/l-clock.png', pixels(area=(X - 10, Y - 10, W + 20, H + 20)))
option('t', 'bigtime', '0'); option('2', 'clock24', '0'); option('a', 'animate', '0'); option('a', 'animate', '1')
start = os.path.join(os.path.dirname(data), 'config/autostart/pixelweather.desktop')
menu('l'); check('menu: starts at login', until(lambda: os.path.exists(start)) and 'Exec="' in open(start).read()); until(lambda: not children('--menu')); time.sleep(0.2)
menu('l'); check('menu: and no longer', until(lambda: not os.path.exists(start))); until(lambda: not children('--menu')); time.sleep(0.2)
menu('k'); check('menu: locked', until(lambda: settings(data)['locked'] == '1')); until(lambda: not children('--menu')); time.sleep(0.2)
drag(X + 100, Y + 100, X + 160, Y + 160); time.sleep(0.3); check('  a locked one stays', card()[:2] == (X, Y), card()); option('k', 'locked', '0')
menu('s'); time.sleep(0.3); xdo('key', 'm'); check('menu: Medium', until(lambda: settings(data)['size'] == '414')); time.sleep(0.4); check('  drawn so', card()[2] == 414, card())
until(lambda: not children('--menu')); X, Y, W, H = card(); menu('s'); time.sleep(0.3); xdo('key', 's'); until(lambda: settings(data)['size'] == '276'); time.sleep(0.4); X, Y, W, H = card()
menu('b'); w = until(lambda: children('--about')); time.sleep(0.8); v = [q for q in windows() if q != widget()]; check('menu: About', bool(v))
if v: png('tests/out/l-about.png', pixels(v[0])); xdo('windowfocus', v[0]); xdo('key', 'Return')
until(lambda: not children('--about'))
menu('c'); until(lambda: children('--city')); v = until(lambda: [q for q in windows() if q != widget()]); time.sleep(0.6); check('menu: the city window', bool(v))
if v:
    xdo('windowfocus', v[0]); time.sleep(0.2); xdo('key', 'ctrl+a'); xdo('type', 'Bergen'); xdo('key', 'Return'); time.sleep(3)
    png('tests/out/l-city.png', pixels(v[0])); xdo('key', 'Return')
    check('  another city is taken', until(lambda: settings(data)['city'] == 'Bergen', 3), settings(data)['city']); time.sleep(4)
    png('tests/out/l-bergen.png', pixels(area=(X - 10, Y - 10, W + 20, H + 20)))
print('all as it should be' if not bad else f'{bad} WRONG'); sys.exit(bad > 0)
