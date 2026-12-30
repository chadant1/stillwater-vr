"""The Bone Cisterns. One field -> stone mesh, bone facing, collision / water / nav map."""
import numpy as np, struct, sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swlib import *

RES = 0.125
X0, X1, Y0, Y1, Z0, Z1 = -17., 21., -2.25, 9.0, -15.5, 19.
COLS = [(x, z) for x in (-12.8, -10.2) for z in (9., 6., 3., 0., -3.)]
COL_R = 0.42
SINKS = [(-11.4, 7.4, 0.62), (-13.75, 4.6, 0.55)]
TUNNEL = [(6.5, 0.), (9.5, 0.), (12., 2.2), (12.3, 5.5), (14.2, 8.3), (17., 9.), (19., 9.)]
CRAWL = [(3.2, 10.3), (7.8, 10.3), (8.3, 7.6), (5.3, 4.6)]

def b2(x, z, x0, x1, z0, z1):
    qx, qz = np.abs(x-(x0+x1)/2)-(x1-x0)/2, np.abs(z-(z0+z1)/2)-(z1-z0)/2
    return np.sqrt(np.maximum(qx, 0)**2+np.maximum(qz, 0)**2) + np.minimum(np.maximum(qx, qz), 0)
def c2(x, z, a, b):
    t = seg_t((x, z), a, b); return np.sqrt((x-a[0]-t*(b[0]-a[0]))**2+(z-a[1]-t*(b[1]-a[1]))**2), t
def poly(x, z, pts):
    L = np.cumsum([0]+[np.hypot(pts[i+1][0]-pts[i][0], pts[i+1][1]-pts[i][1]) for i in range(len(pts)-1)])
    best, prog = np.full(x.shape, 1e9), np.zeros(x.shape)
    for i in range(len(pts)-1):
        d, t = c2(x, z, pts[i], pts[i+1]); m = d < best
        best = np.where(m, d, best); prog = np.where(m, (L[i]+t*(L[i+1]-L[i]))/L[-1], prog)
    return best, prog
def arch(d, r, h): return h*np.sqrt(np.clip(1-(d/r)**2, 0, 1))
def ss(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)

def rooms(x, z):
    """list of (plan sdf, floor y, ceiling y)"""
    R = []; one = np.ones_like(x)
    # 1 entry drop: dry ledge, broad steps, knee-deep hall
    fl = -0.45 + 0.75*np.clip(np.floor((z-12.2)/0.45)/4, 0, 1)
    R.append((b2(x, z, -3.5, 3.5, 7.7, 17.6), fl, 1.5*one + arch(x, 3.6, 1.7)))
    R.append((b2(x, z, -1.25, 1.25, 5.5, 8.2), -0.5*one, 1.0 + arch(x, 1.3, 0.9)))
    # entry -> gallery
    d, _ = c2(x, z, (-9.2, 10.), (-3., 10.)); R.append((d-0.95, -0.5*one, 1.05+arch(d, 0.97, 0.85)))
    # 2 west pillar gallery, groin vaulted on 3 m bays
    fl = np.full_like(x, -0.5)
    for sx, sz, sr in SINKS: fl = fl - 1.0*(1-ss(sr*0.72, sr, np.hypot(x-sx, z-sz)))
    bz = np.abs(((z-1.5+150) % 3.0)-1.5)          # 0 at bay edges (pillars), 1.5 mid-bay
    bz = 1.5-bz
    ax = np.where(x < -12.8, np.abs(x+13.65)/0.85, np.where(x < -10.2, np.abs(x+11.5)/1.3, np.abs(x+9.35)/0.85))
    hx = np.where((x > -12.8) & (x < -10.2), 1.35, 1.05)
    ce = 1.35 + np.maximum(hx*np.sqrt(np.clip(1-ax**2, 0, 1)), 1.2*np.sqrt(np.clip(1-(bz/1.5)**2, 0, 1)))
    R.append((b2(x, z, -14.5, -8.5, -6., 12.), fl, ce))
    # hiding ledge between pillars three and four
    R.append((b2(x, z, -15.65, -14.3, 0.65, 2.35), 0.05*one, 1.45+arch(z-1.5, 0.87, 0.55)))
    # gallery <-> rotunda
    d, _ = c2(x, z, (-9., 4.4), (-5., 3.6)); R.append((d-0.95, -0.55*one, 1.05+arch(d, 0.97, 0.85)))
    d, _ = c2(x, z, (-9., -3.4), (-5., -3.)); R.append((d-0.95, -0.55*one, 1.05+arch(d, 0.97, 0.85)))
    # 3 rotunda: waist-deep bowl with a shallower rim, ribbed dome, storm drain
    r = np.hypot(x, z); th = np.arctan2(z, x)
    rib = np.exp(-((((th/(2*np.pi)*10) % 1.0)-0.5)*2*np.pi*np.maximum(r, .6)/10/0.22)**2)
    fl = -0.95 + 0.35*ss(4.9, 5.6, r)
    ce = 2.7 + 4.0*np.sqrt(np.clip(1-(r/7.0)**2, 0, 1)) - 0.22*rib
    R.append((r-7.0+0.16*rib, fl, ce))
    R.append((r-0.85, fl, 12.*one))
    # rotunda ledge, for the last wait
    R.append((np.hypot(x-5.35, z+5.05)-0.95, 0.05*one, 1.5+arch(np.hypot(x-5.35, z+5.05), 1., .5)))
    # 4 sluice alcove
    R.append((c2(x, z, (0., -6.), (0., -10.6))[0]-0.75, -0.5*one, 0.95+arch(x, 0.78, 0.7)))
    R.append((b2(x, z, -2.2, 2.2, -14., -10.2), -0.45*one, 1.0+arch(x, 2.25, 1.15)))
    # 5 east ossuary: shallowing S-curve that narrows to a squeeze
    d, p = poly(x, z, TUNNEL)
    w = 0.95 - 0.16*ss(0.2, .6, p) - 0.38*ss(0.74, 0.84, p)
    R.append((d-w, -0.6+0.46*ss(0.05, 0.6, p)+0.2*ss(0.72, 0.92, p), 1.0+0.45*ss(0.45, 0.72, p)+arch(d, 1.0, 0.6)))
    R.append((np.hypot(x-19., z-9.)-1.15, 0.08*one, 1.55+arch(np.hypot(x-19., z-9.), 1.2, 0.8)))
    # the crawl: a low ossuary duct that closes the second loop of the figure-eight
    d, p = poly(x, z, CRAWL); R.append((d-0.8, -0.5*one, 0.38+arch(d, 0.85, 0.42)))
    return R

def redistance(d, res=0.125):
    """true distance to the nearest wall. min() of overlapping rooms leaves phantom seams inside doorways, narrow enough to stop a body"""
    P = []; n, m = d.shape; I, J = np.meshgrid(np.arange(n), np.arange(m), indexing="ij"); I = I.astype("f4"); J = J.astype("f4"); s = d > 0
    a = s[1:] != s[:-1]; t = (d[:-1]/(d[:-1]-d[1:]+1e-12))[a]; P.append(np.stack([I[:-1][a]+t, J[:-1][a]], 1))
    a = s[:, 1:] != s[:, :-1]; t = (d[:, :-1]/(d[:, :-1]-d[:, 1:]+1e-12))[a]; P.append(np.stack([I[:, :-1][a], J[:, :-1][a]+t], 1))
    P = np.concatenate(P).astype("f4"); q = np.stack([I.ravel(), J.ravel()], 1); o = np.empty(len(q), "f4")
    for k in range(0, len(q), 2000): o[k:k+2000] = ((q[k:k+2000, None]-P[None])**2).sum(2).min(1)
    o = np.sqrt(o).reshape(d.shape)*res
    return np.where(s, o, -o)

def columns(x, z, y=None):
    d = np.full(np.broadcast(x, z if y is None else y).shape, 1e9)
    for cx, cz in COLS:
        r = COL_R if y is None else COL_R + 0.10*(1-ss(-0.5, -0.2, y)) + 0.28*ss(1.05, 1.45, y)
        d = np.minimum(d, np.hypot(x-cx, z-cz)-r)
    return d

def build():
    xs, ys, zs = np.arange(X0, X1+1e-6, RES), np.arange(Y0, Y1+1e-6, RES), np.arange(Z0, Z1+1e-6, RES)
    X, Z = np.meshgrid(xs, zs, indexing='ij')
    RM = rooms(X, Z)
    # ------------------------------------------------ gameplay map
    plan = np.full(X.shape, 1e9); floor = np.full(X.shape, 1e9); ceil = np.full(X.shape, -1e9)
    for pl, fl, ce in RM:
        ins = pl < 0.02
        floor = np.where(ins, np.minimum(floor, fl), floor); ceil = np.where(ins, np.maximum(ceil, ce), ceil)
        plan = np.minimum(plan, pl)
    plan = np.maximum(plan, -columns(X, Z)); floor = np.where(floor > 1e8, 1.0, floor); ceil = np.where(ceil < -1e8, 0., ceil)
    body = np.maximum(plan, -b2(X, Z, -1.5, 1.5, 7.0, 7.5))      # barred opening: sightline and ripples, no bodies
    body = redistance(body)
    with open(os.path.join(OUT, "levelmap.bytes"), "wb") as f:
        f.write(struct.pack("<iifff", len(xs), len(zs), X0, Z0, RES))
        for a in (floor, ceil, body, plan): f.write(a.T.astype("<f4").tobytes())   # row = z
    # ------------------------------------------------ 3D open space (negative = air)
    open3 = np.full((len(xs), len(ys), len(zs)), 1e3, np.float32)
    Y = ys[None, :, None]
    for pl, fl, ce in RM:
        g = np.maximum(pl[:, None, :], np.maximum(Y-ce[:, None, :], fl[:, None, :]-Y))
        open3 = np.minimum(open3, g.astype(np.float32))
    open3 = np.maximum(open3, -columns(X[:, None, :], Z[:, None, :], Y).astype(np.float32))
    XX, YY, ZZ = np.meshgrid(xs, ys, zs, indexing='ij', sparse=False)
    near = np.abs(open3) < 0.6
    n = 0.045*vnoise(XX[near]*1.3, YY[near]*1.3, ZZ[near]*1.3, 3) + 0.03*vnoise(XX[near]*3.1, YY[near]*3.1, ZZ[near]*3.1, 9)
    open3[near] += n.astype(np.float32)
    solid = -open3            # negative = stone
    solid[:, -1, :] = np.maximum(solid[:, -1, :], 0.01) * 0 - 1   # cap the storm drain
    v, t = surface_nets(solid, (X0, Y0, Z0), RES)
    n = grad_normals(solid, (X0, Y0, Z0), RES, v)
    ao = sdf_ao(solid, (X0, Y0, Z0), RES, v, n, (0.15, 0.35, 0.8, 1.6), 0.9)
    # lichen: pale green, just above the waterline, only where it is safe to stand
    lich = np.zeros(len(v))
    for cx, cz, r in ((-14.7, 1.5, 1.35), (5.0, -4.7, 1.45), (0., 12.9, 2.6), (18.6, 9., 1.6)):
        lich = np.maximum(lich, 1-ss(r*0.55, r, np.hypot(v[:, 0]-cx, v[:, 2]-cz)))
    nz = vnoise(v[:, 0]*5, v[:, 1]*5, v[:, 2]*5, 5)*.6 + vnoise(v[:, 0]*11, v[:, 1]*11, v[:, 2]*11, 6)*.4
    lich *= ss(-0.05, 0.06, v[:, 1])*(1-ss(0.12, 0.62, v[:, 1]+0.25*nz))*ss(-0.25, 0.45, nz)
    c = np.stack([ao, lich, np.zeros(len(v)), np.ones(len(v))], 1)
    # drop triangles nobody can ever see: outside faces of the volume
    cen = v[t].mean(1)
    keep = (cen[:, 0] > X0+.3) & (cen[:, 0] < X1-.3) & (cen[:, 2] > Z0+.3) & (cen[:, 2] < Z1-.3) & (cen[:, 1] > Y0+.2)
    t, cen = t[keep], cen[keep]
    # chunk for culling and per-object light limits
    key = (np.floor((cen[:, 0]-X0)/6.5).astype(int)*100 + np.floor((cen[:, 2]-Z0)/6.5).astype(int))
    os.system("")
    for f in os.listdir(OUT):
        if f.startswith(("stone_", "bones_")): os.remove(os.path.join(OUT, f))
    for k in np.unique(key):
        tt = t[key == k]; u, inv = np.unique(tt, return_inverse=True)
        save(f"stone_{k:04d}", M(v[u], n[u], c[u], inv.reshape(-1, 3)))
    print("stone tris", len(t))
    return solid

def bones(solid):
    """Skull courses and long-bone ends set into the stone."""
    rng = np.random.default_rng(11)
    d = np.load(os.path.join(OUT, "bone_parts.npz"))
    sk = M(d['sv'], d['sn'], d['sc'], d['st']); fe = M(d['fv'], d['fn'], d['fc'], d['ft'])
    parts = []
    def put(m, p, out, s, roll=6, tone=None):
        o = np.array(out, float); o /= np.linalg.norm(o)
        R = look(o) @ rot('z', rng.normal(0, roll)) @ rot('y', rng.normal(0, roll)) @ rot('x', rng.normal(0, roll*.6))
        k = rng.uniform(.62, 1.) if tone is None else tone
        parts.append((np.array(p), m.xf(R, p, s*rng.uniform(.94, 1.06)).tint((k, k*rng.uniform(.94, 1), k*rng.uniform(.86, 1), 1))))
    def course(px, pz, nx, nz, ys_s, ys_f, pitch_ok=True):
        for y in ys_s: put(sk, (px, y, pz), (nx, 0, nz), 1.0)
        for y in ys_f: put(fe, (px+nx*.0, y+rng.normal(0, .008), pz+nz*.0), (nx, 0, nz), 1.0, 25)
    # columns
    for cx, cz in COLS:
        for k, y in enumerate((0.30, 0.86)):
            for i in range(13):
                a = 2*np.pi*(i+.5*k)/13; put(sk, (cx+np.cos(a)*.385, y, cz+np.sin(a)*.385), (np.cos(a), 0, np.sin(a)), 1.0)
        for k, y in enumerate((0.08, 0.50, 0.59, 0.68)):
            for i in range(26):
                a = 2*np.pi*(i+.5*(k % 2))/26; put(fe, (cx+np.cos(a)*.415, y, cz+np.sin(a)*.415), (np.cos(a), 0, np.sin(a)), 1.0, 25)
    # alcove back wall
    for r, y in enumerate((0.42, 0.68, 0.94, 1.2)):
        for i in range(6): put(sk, (-15.655, y, 0.85+.25*i+(.06 if r % 2 else -.02)), (1, 0, 0), 1.0)
    # exit tunnel walls
    P = np.array(TUNNEL); L = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]
    for side in (-1, 1):
        for y, step, m in ((0.62, .235, sk), (0.42, .085, fe), (0.33, .085, fe), (0.24, .085, fe), (0.82, .085, fe)):
            for s in np.arange(2.2, 11.3, step):
                i = np.searchsorted(L, s)-1; f = (s-L[i])/(L[i+1]-L[i]); c = P[i]+(P[i+1]-P[i])*f; dr = (P[i+1]-P[i])/(L[i+1]-L[i])
                nr = np.array([-dr[1], dr[0]])*side
                # march to the wall
                q = np.array([[c[0]+nr[0]*k, y, c[1]+nr[1]*k] for k in np.arange(.3, 1.4, .02)])
                hit = np.argmax(sample(solid, (X0, Y0, Z0), RES, q) < 0.0)
                if hit == 0: continue
                put(m, q[hit]+np.array([nr[0], 0, nr[1]])*(.045 if m is sk else .012), (-nr[0], 0, -nr[1]), 1.0, 6 if m is sk else 25)
    # rotunda drum: a ring of witnesses, all facing the water
    for y, off in ((1.75, 0), (2.02, .5)):
        for i in range(120):
            a = 2*np.pi*(i+off)/120
            q = np.array([[np.cos(a)*k, y, np.sin(a)*k] for k in np.arange(6.2, 7.4, .02)])
            s = sample(solid, (X0, Y0, Z0), RES, q); hit = np.argmax(s < 0)
            if s[hit] < 0 and hit > 0: put(sk, q[hit]+np.array([np.cos(a), 0, np.sin(a)])*.04, (-np.cos(a), -.18, -np.sin(a)), 1.08)
    key = [int(np.floor((p[0]-X0)/6.5))*100+int(np.floor((p[2]-Z0)/6.5)) for p, _ in parts]
    for k in sorted(set(key)):
        save(f"bones_{k:04d}", merge([m for (p, m), q in zip(parts, key) if q == k]))
    print("bones set:", len(parts))

if __name__ == "__main__":
    bones(build())
