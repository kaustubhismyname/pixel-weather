# Reads a screen recording of the widget: how often the lake changes, and three moments side by side.
import cv2, sys, numpy as np
v = cv2.VideoCapture(sys.argv[1]); x0, y0, x1, y1 = 40, int(sys.argv[3]) if len(sys.argv) > 3 else 1305, 1040, 0; y1 = y0 + 706
f = []; t = []
while True:
    ok, i = v.read()
    if not ok: break
    t.append(v.get(cv2.CAP_PROP_POS_MSEC)); f.append(i[y0:y1, x0:x1])
s = f[0].shape[0] / 706
def moved(a, b, r): return int((np.abs(a[r[0]:r[1]].astype(int) - b[r[0]:r[1]]).max(axis=2) > 40).sum())
for name, r in (('sky', (0, 380)), ('lake', (515, 640)), ('foot', (690, 706))):
    m = [moved(f[k - 1], f[k], r) for k in range(1, len(f))]
    at = [t[k + 1] for k, q in enumerate(m) if q > 60]
    gaps = np.diff(at) if len(at) > 1 else [0]
    print('%-5s changed %3d times in %.1f s, typically %.0f ms apart, longest pause %.0f ms' % (name, len(at), (t[-1] - t[0]) / 1000, np.median(gaps), max(gaps)))
pick = [f[len(f) * k // 4] for k in (1, 2, 3)]
cv2.imwrite(sys.argv[2], np.vstack([cv2.resize(p[330:706], None, fx=.8, fy=.8, interpolation=cv2.INTER_AREA) for p in pick]))
