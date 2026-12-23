"""Looks at and handles the widget on the test desktop: X through ctypes, so nothing needs installing."""
import ctypes as C, os, struct, subprocess, sys, time, zlib
x = C.CDLL('libX11.so.6'); P = C.c_void_p; T = os.environ.get('PIXELWEATHER_TOOLS', os.path.expanduser('~/pixelweather-build'))
for n in ('XOpenDisplay', 'XGetImage', 'XInternAtom'): getattr(x, n).restype = P
x.XDefaultRootWindow.restype = C.c_ulong; x.XInternAtom.restype = C.c_ulong
class Image(C.Structure): _fields_ = [('w', C.c_int), ('h', C.c_int), ('off', C.c_int), ('format', C.c_int), ('data', P), ('order', C.c_int), ('unit', C.c_int), ('bit', C.c_int), ('pad', C.c_int), ('depth', C.c_int), ('stride', C.c_int), ('bpp', C.c_int)]
d = P(x.XOpenDisplay(os.environ.get('DISPLAY', ':87').encode())); root = x.XDefaultRootWindow(d)
def xdo(*a):
    e = dict(os.environ, LD_LIBRARY_PATH=T + '/tools/usr/lib/x86_64-linux-gnu')
    return subprocess.run([T + '/tools/usr/bin/xdotool'] + [str(v) for v in a], env=e, capture_output=True, text=True).stdout.strip()
def windows(name='^Pixel Weather$'): return [int(v) for v in xdo('search', '--onlyvisible', '--name', name).split()]
def rect(w):
    v = dict(l.split('=') for l in xdo('getwindowgeometry', '--shell', w).split('\n') if '=' in l)
    return tuple(int(v[k]) for k in ('X', 'Y', 'WIDTH', 'HEIGHT'))
def pixels(w=None, area=None):
    """(width, height, bytes as B G R A)"""
    X, Y, W, H = area or ((0, 0) + rect(w)[2:] if w else (0, 0, 1600, 1000))
    if not w: X, Y = max(0, X), max(0, Y); W, H = min(W, 1600 - X), min(H, 1000 - Y)
    x.XSync(d, 0); p = x.XGetImage(d, C.c_ulong(w or root), X, Y, W, H, C.c_ulong(0xffffffff), 2)
    i = C.cast(p, C.POINTER(Image)).contents; b = C.string_at(i.data, i.stride * H); x.XFree(P(i.data)); x.XFree(P(p)); return W, H, b
def png(path, img, over=None):
    """Saves it; with `over`, laid on that colour by its transparency."""
    W, H, b = img; o = bytearray()
    for y in range(H):
        o.append(0)
        for q in range(y * W * 4, (y + 1) * W * 4, 4):
            B, G, R, A = b[q:q + 4]
            if over: R, G, B = (min(255, c + s * (255 - A) // 255) for c, s in zip((R, G, B), over))
            o += bytes((R, G, B))
    k = lambda t, v: struct.pack('>I', len(v)) + t + v + struct.pack('>I', zlib.crc32(t + v))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + k(b'IHDR', struct.pack('>IIBBBBB', W, H, 8, 2, 0, 0, 0)) + k(b'IDAT', zlib.compress(bytes(o), 6)) + k(b'IEND', b''))
def widget():
    for w in windows():
        if rect(w)[2] >= 320: return w
def card():
    """Where the card itself is: x, y, width, height."""
    X, Y, W, H = rect(widget()); m = -(-22 * 0 or 0)
    cw = min(range(276, W), key=lambda c: abs(c + 2 * -(-22 * c // 276) - W)); m = (W - cw) // 2; return X + m, Y + m, cw, H - 2 * m
def move(X, Y): xdo('mousemove', X, Y)
def click(X, Y, button=1): xdo('mousemove', X, Y, 'sleep', '0.05', 'mousedown', button, 'sleep', '0.05', 'mouseup', button)
def drag(X, Y, X2, Y2, steps=12, wait=0.02):
    xdo('mousemove', X, Y, 'sleep', '0.05', 'mousedown', 1)
    for i in range(1, steps + 1): xdo('mousemove', X + (X2 - X) * i // steps, Y + (Y2 - Y) * i // steps); time.sleep(wait)
    time.sleep(0.15); xdo('mouseup', 1)
def settings(folder): return dict(l.strip().split('=', 1) for l in open(folder + '/PixelWeather.ini') if '=' in l)
def usage(pid):
    s = open(f'/proc/{pid}/stat').read().rsplit(')', 1)[1].split()
    m = {l.split(':')[0]: int(l.split()[1]) for l in open(f'/proc/{pid}/status') if l.startswith(('VmRSS', 'RssAnon'))}
    return (int(s[11]) + int(s[12])) / os.sysconf('SC_CLK_TCK'), m
