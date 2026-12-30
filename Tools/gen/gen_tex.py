"""Tiling textures. stone: RG normal, B height, A tone. Written as raw RGBA."""
import numpy as np, sys, os, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swlib import OUT
def fbm(n, beta, seed, lo=1, hi=None):
    r = np.random.default_rng(seed); f = np.fft.fft2(r.normal(size=(n, n))); k = np.fft.fftfreq(n)*n; K = np.hypot(*np.meshgrid(k, k, indexing='ij')); K[0, 0] = 1
    A = K**(-beta/2)*(K >= lo); A = A if hi is None else A*np.exp(-(K/hi)**2)
    A[0, 0] = 0; o = np.real(np.fft.ifft2(f*A)); return (o-o.mean())/o.std()
def normal(h, s):
    dx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*s; dy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))*s
    l = np.sqrt(dx*dx+dy*dy+1); return -dx/l*.5+.5, -dy/l*.5+.5
def write(name, ch):
    a = np.clip(np.stack(ch, -1), 0, 1); n = a.shape[0]
    with open(os.path.join(OUT, name+".rgba"), "wb") as f: f.write(struct.pack("<ii", n, n)); f.write((a*255+.5).astype(np.uint8).tobytes())
    print(name, n)
def stone(n=1024):
    y, x = np.meshgrid(np.arange(n)/n, np.arange(n)/n, indexing='ij'); r = np.random.default_rng(4)
    x2 = x+.0022*fbm(n, 3, 1); y2 = y+.0022*fbm(n, 3, 2); rows = 6; ri = np.floor((y2 % 1)*rows).astype(int); fy = (y2*rows) % 1
    edge = np.minimum(fy, 1-fy)/rows; tone = np.zeros((n, n)); lift = np.zeros((n, n))
    for i in range(rows):
        k = 4; cuts = np.sort((np.arange(k)+r.uniform(-.22, .22, k)+(.5 if i % 2 else 0))/k % 1); m = ri == i; xx = x2[m] % 1
        d = np.abs(xx[:, None]-cuts[None]); d = np.minimum(d, 1-d).min(1); edge[m] = np.minimum(edge[m], d); j = np.searchsorted(cuts, xx) % k
        tone[m] = r.uniform(-1, 1, k)[j]; lift[m] = r.uniform(-1, 1, k)[j]
    groove = np.clip(edge/.0085, 0, 1)**.6
    pits = np.clip(fbm(n, 1.2, 7, 10, 140)-1.25, 0, 2); rough = fbm(n, 2.1, 8, 3); chips = np.clip(fbm(n, 2.6, 9, 4, 60)-.9, 0, 1.4)*np.exp(-edge/.022)
    h = groove*.62+.05*lift+.036*rough-.07*pits-.30*chips
    nx, ny = normal(h, 11); stain = fbm(n, 3.2, 12, 1, 40)
    hh = (h-h.min())/(h.max()-h.min()); write("tex_stone", (nx, ny, hh, .5+.13*tone+.11*stain+.05*rough-.16*(1-groove)))
def grain(n=512):
    """Pores, stains and scratches with no masonry in them, for everything that is not a wall."""
    r = fbm(n, 2.0, 41, 4); p = np.clip(fbm(n, 1.1, 42, 14, 110)-1.2, 0, 2); st = fbm(n, 3.0, 43, 1, 40); h = .05*r-.10*p+.03*st; a, b = normal(h, 8); hh = (h-h.min())/(h.max()-h.min()); write("tex_grain", (a, b, hh, .5+.12*st+.07*r-.12*p))
def water(n=512):
    h = fbm(n, 3.6, 21, 3, 46); h2 = fbm(n, 3.2, 22, 5, 70); a, b = normal(h, 5.5); c, d = normal(h2, 5.); write("tex_water", (a, b, c, d))
def caustic(n=256):
    u = np.linspace(0, 1, n, endpoint=False); y, x = np.meshgrid(u, u, indexing='ij'); r = np.random.default_rng(3); out = []
    for k in range(2):
        p = r.uniform(0, 1, (26, 2)); D = np.stack([np.hypot((x-a+.5) % 1-.5, (y-b+.5) % 1-.5) for a, b in p]); D.sort(0); out.append(np.exp(-(D[1]-D[0])/.016)**.8)
    s = fbm(n, 2.4, 31, 2); write("tex_caustic", (out[0], out[1], s*.18+.5, np.ones((n, n))))
for k, f in dict(stone=stone, grain=grain, water=water, caustic=caustic).items():
    if k in sys.argv or not {"stone", "grain", "water", "caustic"} & set(sys.argv): f()
