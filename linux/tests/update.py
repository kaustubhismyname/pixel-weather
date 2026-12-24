"""The notice of a newer version, on the test desktop: run.sh update 89. It ends with one real question to GitHub."""
import sys; sys.path.insert(0, __file__.rsplit('/', 1)[0]); from drive import *
data = sys.argv[1]; bad = 0; opened = os.path.join(os.path.dirname(data), 'opened')
def check(what, ok, seen=''):
    global bad; bad += not ok; print(('ok    ' if ok else 'WRONG ') + what, seen, flush=True)
def until(f, t=4):
    e = time.time() + t
    while time.time() < e:
        v = f()
        if v: return v
        time.sleep(0.05)
    return f()
X, Y, W, H = card()
def spot():
    """How the middle of the dot differs from the sky beside it."""
    w, h, b = pixels(area=(X + W - round(W * .045) - 1, Y + round(W * .045) - 1, 2, 2)); return sum(b[:3])
def menu(key, shot=None):
    click(X + 130, Y + 60, 3); w = until(lambda: [v for v in windows('.*') if v != widget() and 200 < rect(v)[3] < 900]); time.sleep(0.35)
    if shot and w: a = rect(w[0]); png(shot, pixels(area=(a[0] - 140, a[1] - 90, a[2] + 160, a[3] + 110)))
    xdo('key', key); time.sleep(0.5)
with_dot = spot(); png('tests/out/l-dot.png', pixels(area=(X - 10, Y - 10, W + 20, H + 20)))
menu('u', 'tests/out/l-update.png')
check('the notice opens the page', until(lambda: os.path.exists(opened) and open(opened).read().strip() == 'https://github.com/rishabh1057d/pixel-weather/releases/latest'))
menu('d'); check('the check can be turned off', until(lambda: settings(data)['updates'] == '0'))
time.sleep(0.3); without = spot(); check('  and the dot goes with it', abs(with_dot - without) > 60, (with_dot, without))
os.remove(opened); menu('u'); time.sleep(0.5); xdo('key', 'Escape'); check('  and the line in the menu', not os.path.exists(opened))
menu('d'); check('turned on, it asks GitHub at once', until(lambda: settings(data)['latest'] != '9.9.9', 25), settings(data)['latest'])
check('  and keeps when', abs(float(settings(data)['checked']) - time.time()) < 60)
print('all as it should be' if not bad else f'{bad} WRONG'); sys.exit(bad > 0)
