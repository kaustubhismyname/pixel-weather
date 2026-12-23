"""What the widget does as the desktop changes round it. desktop.py DATA-FOLDER PID"""
import sys; sys.path.insert(0, __file__.rsplit('/', 1)[0]); from drive import *
data, pid = sys.argv[1], int(sys.argv[2]); bad = 0; me = widget(); run = os.path.dirname(data)
def check(what, ok, seen=''):
    global bad; bad += not ok; print(('ok    ' if ok else 'WRONG ') + what, seen, flush=True)
def prop(w, name): return subprocess.run([T + '/xprop', '-id', str(w), name], capture_output=True, text=True).stdout
x.XCreateSimpleWindow.restype = C.c_ulong; x.XGetSelectionOwner.restype = C.c_ulong
def atom(n): return x.XInternAtom(d, n.encode(), 0)
def win(X, Y, W, H, colour=0x808080):
    w = x.XCreateSimpleWindow(d, C.c_ulong(root), X, Y, W, H, 0, C.c_ulong(0), C.c_ulong(colour)); x.XStoreName(d, C.c_ulong(w), b'cover')
    h = (C.c_long * 18)(); h[0] = 1 | 2 | 4; C.cast(C.byref(h, 8), C.POINTER(C.c_int))[0] = X; C.cast(C.byref(h, 8), C.POINTER(C.c_int))[1] = Y
    x.XSetNormalHints(d, C.c_ulong(w), h); x.XMapWindow(d, C.c_ulong(w)); x.XSync(d, 0); time.sleep(0.4); return w
def gone(w): x.XDestroyWindow(d, C.c_ulong(w)); x.XSync(d, 0)
class Msg(C.Structure): _fields_ = [('type', C.c_int), ('serial', C.c_ulong), ('sent', C.c_int), ('d', P), ('w', C.c_ulong), ('t', C.c_ulong), ('f', C.c_int), ('l', C.c_long * 5), ('pad', C.c_long * 24)]
def tell(w, what, *l):
    m = Msg(33, 0, 1, d, w, atom(what), 32, (C.c_long * 5)(*l)); x.XSendEvent(d, C.c_ulong(root), 0, C.c_long(1 << 19 | 1 << 20), C.byref(m)); x.XSync(d, 0)
def number(name):
    t, f, n, r, p = C.c_ulong(), C.c_int(), C.c_ulong(), C.c_ulong(), P()
    x.XGetWindowProperty(d, C.c_ulong(root), C.c_ulong(atom(name)), C.c_long(0), C.c_long(64), 0, C.c_ulong(0), C.byref(t), C.byref(f), C.byref(n), C.byref(r), C.byref(p))
    return [C.cast(p, C.POINTER(C.c_ulong))[i] for i in range(n.value)] if p.value else []
def spent(seconds): a = usage(pid)[0]; time.sleep(seconds); return (usage(pid)[0] - a) / seconds * 100
def shown(): X, Y, W, H = rect(me); return pixels(area=(X + 60, Y + 60, 200, 150))[2]

X, Y, W, H = card()
rest = spent(4); check('at rest it takes little of one core', rest < 6, f'{rest:.1f}% of one core')
w = win(X - 60, Y - 60, W + 160, H + 160); order = number('_NET_CLIENT_LIST_STACKING')
check('it stays under other windows', order.index(me) < order.index(w)); time.sleep(1.5)
hid = spent(4); check('covered, it does nothing', hid < 0.6, f'{hid:.1f}%')
half = win(20, 700, 50, 50); gone(w); time.sleep(0.5); a = shown(); time.sleep(0.6); check('uncovered, it moves again', a != shown()); gone(half)
a, b = win(X - 60, Y - 60, W // 2 + 60, H + 160), win(X + W // 2 - 1, Y - 60, W, H + 160); time.sleep(1.5); hid = spent(3); check('covered by two together, too', hid < 0.6, f'{hid:.1f}%'); gone(a)
time.sleep(1.2); part = spent(3); check('half covered, it goes on', part > 0.5, f'{part:.1f}%'); gone(b); time.sleep(0.3)
w = win(X - 60, Y - 60, W + 160, H + 160); xdo('mousemove', X + 130, Y + 60, 'sleep', '0.05', 'key', '--clearmodifiers', 'Shift_L')
tell(root, '_NET_SHOWING_DESKTOP', 1); time.sleep(1.8); sd = number('_NET_SHOWING_DESKTOP'); a = shown(); time.sleep(0.6)
check('"show desktop" leaves it in view', sd == [1] and a != shown() and rect(me)[:2] == (X - (rect(me)[2] - W) // 2, Y - (rect(me)[2] - W) // 2), rect(me))
tell(root, '_NET_SHOWING_DESKTOP', 0); time.sleep(1.8); order = number('_NET_CLIENT_LIST_STACKING'); check('  and after that it is under the others again', me in order and order.index(me) < order.index(w))
xdo('mousemove', 5, 990); e = dict(os.environ); subprocess.run([run + '/PixelWeather', '--data', data], env=e); time.sleep(0.5); order = number('_NET_CLIENT_LIST_STACKING')
check('started again, the first one comes forward', order.index(me) > order.index(w)); time.sleep(5); order = number('_NET_CLIENT_LIST_STACKING'); check('  and goes back', order.index(me) < order.index(w)); gone(w)
full = win(0, 0, 1600, 1000); tell(full, '_NET_WM_STATE', 1, atom('_NET_WM_STATE_FULLSCREEN'), 0, 1); time.sleep(1.8); hid = spent(3); check('it rests while something fills the screen', hid < 0.6, f'{hid:.1f}%'); gone(full); time.sleep(0.5)
x.XSetSelectionOwner(d, C.c_ulong(atom('_NET_WM_CM_S0')), C.c_ulong(win(1500, 900, 20, 20)), C.c_ulong(0)); x.XSync(d, 0); time.sleep(1.6)
img = pixels(me); alpha = [img[2][i] for i in range(3, len(img[2]), 4)]; png('tests/out/l-shadow.png', img, (196, 206, 214))
check('with a compositor it has its shadow and round corners', 0 in alpha and 70 in alpha and alpha.count(255) > W * H * 0.98, f'{len(set(alpha))} kinds of transparency')
c, m = usage(pid); print('memory', m, 'processor seconds', c); print('all as it should be' if not bad else f'{bad} WRONG'); sys.exit(bad > 0)
