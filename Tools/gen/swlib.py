"""Shared mesh / SDF helpers. Coordinates are Unity's: x right, y up, z forward, left-handed, metres."""
import numpy as np, struct, os

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
os.makedirs(OUT, exist_ok=True)

# ---------------------------------------------------------------- SDF primitives (p = (x,y,z) arrays)
def length(*a): return np.sqrt(sum(v * v for v in a))
def sphere(p, c, r): return length(p[0]-c[0], p[1]-c[1], p[2]-c[2]) - r
def ellipsoid(p, c, r):
    q = [(p[i]-c[i]) / r[i] for i in range(3)]
    k0 = length(*q); k1 = length(*[q[i] / r[i] for i in range(3)])
    return k0 * (k0 - 1.0) / np.maximum(k1, 1e-6)
def box(p, c, h, rnd=0.0):
    q = [np.abs(p[i]-c[i]) - (h[i]-rnd) for i in range(3)]
    return length(*[np.maximum(v, 0) for v in q]) + np.minimum(np.maximum(q[0], np.maximum(q[1], q[2])), 0) - rnd
def seg_t(p, a, b):
    ab = [b[i]-a[i] for i in range(len(a))]
    d = sum(v*v for v in ab) + 1e-12
    return np.clip(sum((p[i]-a[i])*ab[i] for i in range(len(a))) / d, 0, 1)
def capsule(p, a, b, ra, rb=None):
    rb = ra if rb is None else rb
    t = seg_t(p, a, b)
    return length(*[p[i] - (a[i] + t*(b[i]-a[i])) for i in range(3)]) - (ra + (rb-ra)*t)
def smin(a, b, k):
    h = np.clip(0.5 + 0.5*(b-a)/k, 0, 1)
    return b + (a-b)*h - k*h*(1-h)
def smax(a, b, k): return -smin(-a, -b, k)

# ---------------------------------------------------------------- noise
def vnoise(x, y, z, seed=0):
    """Cheap value noise, any shape, range about -1..1."""
    def h(i, j, k):
        n = (i.astype(np.int64)*374761393 + j.astype(np.int64)*668265263 + k.astype(np.int64)*2147483647 + seed*1274126177) & 0xffffffff
        n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
        return ((n ^ (n >> 16)) & 0xffff) / 32767.5 - 1.0
    xi, yi, zi = np.floor(x), np.floor(y), np.floor(z)
    fx, fy, fz = x-xi, y-yi, z-zi
    fx, fy, fz = [f*f*(3-2*f) for f in (fx, fy, fz)]
    r = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (fx if a else 1-fx) * (fy if b else 1-fy) * (fz if c else 1-fz)
                r = r + w * h(xi+a, yi+b, zi+c)
    return r

# ---------------------------------------------------------------- surface nets
def surface_nets(f, origin, res):
    """f<0 is solid. Returns verts, tris wound clockwise from outside (Unity front faces)."""
    nx, ny, nz = f.shape
    s = f < 0
    cnt = np.zeros((nx-1, ny-1, nz-1), np.int8)
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                cnt += s[a:nx-1+a, b:ny-1+b, c:nz-1+c]
    act = (cnt > 0) & (cnt < 8)
    idx = np.argwhere(act)
    ids = -np.ones(act.shape, np.int32); ids[act] = np.arange(len(idx))
    acc = np.zeros((len(idx), 3)); num = np.zeros(len(idx))
    corners = [(a, b, c) for a in (0, 1) for b in (0, 1) for c in (0, 1)]
    val = {c: f[idx[:, 0]+c[0], idx[:, 1]+c[1], idx[:, 2]+c[2]] for c in corners}
    for c in corners:
        for ax in range(3):
            if c[ax] == 0:
                d = list(c); d[ax] = 1; d = tuple(d)
                v0, v1 = val[c], val[d]
                m = (v0 < 0) != (v1 < 0)
                t = np.where(m, v0 / np.where(m, v0 - v1, 1), 0)
                pt = np.tile(np.array(c, float), (len(idx), 1)); pt[:, ax] = t
                acc[m] += pt[m]; num[m] += 1
    verts = (idx + acc / num[:, None]) * res + np.array(origin)
    tris = []
    for ax in range(3):
        u, v = (ax+1) % 3, (ax+2) % 3
        sl0 = [slice(1, -1)]*3; sl0[ax] = slice(0, -1)
        sl1 = [slice(1, -1)]*3; sl1[ax] = slice(1, None)
        a, b = s[tuple(sl0)], s[tuple(sl1)]
        e = np.argwhere(a != b)
        if not len(e): continue
        solid_first = a[e[:, 0], e[:, 1], e[:, 2]]
        base = e.copy(); base[:, u] += 1; base[:, v] += 1
        def g(du, dv):
            q = base.copy(); q[:, u] -= du; q[:, v] -= dv
            return ids[q[:, 0], q[:, 1], q[:, 2]]
        q0, q1, q2, q3 = g(1, 1), g(0, 1), g(0, 0), g(1, 0)
        # (u,v) counter-clockwise has normal +ax by the maths rule; Unity wants the opposite
        A = np.where(solid_first[:, None], np.stack([q0, q2, q1], 1), np.stack([q0, q1, q2], 1))
        B = np.where(solid_first[:, None], np.stack([q0, q3, q2], 1), np.stack([q0, q2, q3], 1))
        tris += [A, B]
    # Unity (left-handed): a clockwise triangle seen from outside has cross(b-a,c-a) pointing outward numerically
    t = np.concatenate(tris)[:, [0, 2, 1]]
    return verts, t

def sample(f, origin, res, p):
    q = (p - np.array(origin)) / res
    q = np.clip(q, 0, np.array(f.shape) - 1.001)
    i = q.astype(int); r = q - i
    out = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (r[:, 0] if a else 1-r[:, 0])*(r[:, 1] if b else 1-r[:, 1])*(r[:, 2] if c else 1-r[:, 2])
                out = out + w * f[i[:, 0]+a, i[:, 1]+b, i[:, 2]+c]
    return out

def grad_normals(f, origin, res, p, e=0.75):
    n = np.zeros_like(p)
    for ax in range(3):
        d = np.zeros(3); d[ax] = res*e
        n[:, ax] = sample(f, origin, res, p+d) - sample(f, origin, res, p-d)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)

def sdf_ao(f, origin, res, p, n, dists, strength=1.0):
    ao = np.ones(len(p))
    for i, d in enumerate(dists):
        ao -= strength * (0.55 / (i+1.0)) * np.clip((d - sample(f, origin, res, p + n*d)) / d, 0, 1)
    return np.clip(ao, 0.04, 1)

def orient(v, n, t):
    """Make every triangle's numeric cross product agree with its vertex normals (= Unity front face)."""
    c = np.cross(v[t[:, 1]]-v[t[:, 0]], v[t[:, 2]]-v[t[:, 0]])
    bad = (c * (n[t[:, 0]]+n[t[:, 1]]+n[t[:, 2]])).sum(1) < 0
    t = t.copy(); t[bad] = t[bad][:, [0, 2, 1]]
    return t

def flat_normals(v, t):
    c = np.cross(v[t[:, 1]]-v[t[:, 0]], v[t[:, 2]]-v[t[:, 0]])
    n = np.zeros_like(v)
    for i in range(3): np.add.at(n, t[:, i], c)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)

# ---------------------------------------------------------------- mesh container
class M:
    def __init__(s, v, n, c, t): s.v, s.n, s.c, s.t = np.asarray(v, float), np.asarray(n, float), np.asarray(c, float), np.asarray(t, int)
    def xf(s, R=None, T=(0, 0, 0), S=1.0):
        R = np.eye(3) if R is None else R
        S = np.array(S)*np.ones(3)
        n = (s.n / S) @ R.T; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        t = s.t if np.prod(S) > 0 else s.t[:, [0, 2, 1]]
        return M((s.v*S) @ R.T + np.array(T), n, s.c, t)
    def tint(s, k): return M(s.v, s.n, np.clip(s.c * np.array(k), 0, 1), s.t)

def merge(ms):
    o = 0; T = []
    for m in ms: T.append(m.t + o); o += len(m.v)
    return M(np.concatenate([m.v for m in ms]), np.concatenate([m.n for m in ms]), np.concatenate([m.c for m in ms]), np.concatenate(T))

def rot(ax, deg):
    a = np.radians(deg); c, s = np.cos(a), np.sin(a)
    return {'x': np.array([[1, 0, 0], [0, c, -s], [0, s, c]]), 'y': np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]), 'z': np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])}[ax]
def look(fwd, up=(0, 1, 0)):
    f = np.array(fwd, float); f /= np.linalg.norm(f)
    r = np.cross(up, f); r /= max(np.linalg.norm(r), 1e-9)
    return np.stack([r, np.cross(f, r), f], 1)

def save(name, m, weights=None):
    v, n, c, t = m.v, m.n, m.c, orient(m.v, m.n, m.t)
    area = np.linalg.norm(np.cross(v[t[:, 1]]-v[t[:, 0]], v[t[:, 2]]-v[t[:, 0]]), axis=1)
    t = t[area > 1e-12]
    with open(os.path.join(OUT, name + ".swm"), "wb") as f:
        f.write(struct.pack("<4sIII", b"SWM1", len(v), len(t), 0 if weights is None else 1))
        f.write(v.astype("<f4").tobytes()); f.write(n.astype("<f4").tobytes())
        f.write((np.clip(c, 0, 1)*255+.5).astype(np.uint8).tobytes())
        f.write(t.astype("<u4").tobytes())
        if weights is not None:
            f.write(weights[0].astype(np.uint8).tobytes()); f.write(weights[1].astype("<f4").tobytes())
    print(f"  {name}: {len(v)} v {len(t)} t")

# ---------------------------------------------------------------- parametric parts (colour = r,g,b,gloss/metal)
def lathe(prof, col, seg=20, c=(0, 0, 0), smooth=True, arc=360):
    """prof: list of (radius, y) from bottom to top."""
    prof = np.array(prof, float); k = len(prof)
    a = np.radians(np.linspace(0, arc, seg+1))
    V, N, T = [], [], []
    for i in range(k-1):
        p, q = prof[i], prof[i+1]
        d = q-p; nn = np.array([d[1], -d[0]]); nn /= max(np.linalg.norm(nn), 1e-9)
        b = len(V)*2*(seg+1)
        ring = lambda r: np.stack([r[0]*np.sin(a), np.full_like(a, r[1]), r[0]*np.cos(a)], 1)
        V.append(np.concatenate([ring(p), ring(q)]))
        nr = np.stack([nn[0]*np.sin(a), np.full_like(a, nn[1]), nn[0]*np.cos(a)], 1); N.append(np.concatenate([nr, nr]))
        for j in range(seg): T += [[b+j, b+seg+1+j, b+j+1], [b+j+1, b+seg+1+j, b+seg+2+j]]
    V, N = np.concatenate(V)+np.array(c), np.concatenate(N)
    return M(V, N, np.tile(col, (len(V), 1)), T)
def cyl(a, b, r, col, seg=12, r2=None):
    a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b-a); r2 = r if r2 is None else r2
    m = lathe([(0, 0), (r, 0), (r2, L), (0, L)], col, seg)
    y = (b-a)/L; h = np.array([1., 0, 0]) if abs(y[0]) < .9 else np.array([0, 0, 1.])
    x = np.cross(y, h); x /= np.linalg.norm(x)
    return m.xf(np.stack([x, y, np.cross(x, y)], 1), a)
def torus(R, r, col, seg=24, sub=8, arc=360):
    a = np.radians(np.linspace(0, arc, seg+1)); b = np.linspace(0, 2*np.pi, sub+1)
    A, B = np.meshgrid(a, b, indexing='ij')
    n = np.stack([np.cos(A)*np.cos(B), np.sin(A)*np.cos(B), np.sin(B)], -1).reshape(-1, 3)
    v = np.stack([R*np.cos(A), R*np.sin(A), 0*A], -1).reshape(-1, 3) + r*n
    T = []
    for i in range(seg):
        for j in range(sub):
            q = i*(sub+1)+j; T += [[q, q+1, q+sub+1], [q+1, q+sub+2, q+sub+1]]
    return M(v, n, np.tile(col, (len(v), 1)), T)
def cube(c, h, col, R=None):
    V, N, T = [], [], []
    for ax in range(3):
        for s in (-1, 1):
            u, w = (ax+1) % 3, (ax+2) % 3; b = len(V)
            for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                p = np.zeros(3); p[ax] = s*h[ax]; p[u] = i*h[u]; p[w] = j*h[w]; V.append(p)
                n = np.zeros(3); n[ax] = s; N.append(n)
            T += [[b, b+1, b+2], [b, b+2, b+3]]
    m = M(np.array(V), np.array(N), np.tile(col, (24, 1)), T)
    return m.xf(R, c)

# ---------------------------------------------------------------- SDF model -> decimated mesh (needs Blender)
def sdf_mesh(fn, lo, hi, res, target, colour, ao=(0.01, 0.025, 0.05), ao_strength=1.0):
    import bpy
    ax = [np.arange(lo[i]-2*res, hi[i]+2*res, res) for i in range(3)]
    P = np.meshgrid(*ax, indexing='ij'); f = fn(P).astype(np.float64)
    org = [a[0] for a in ax]
    v, t = surface_nets(f, org, res)
    me = bpy.data.meshes.new("t"); me.from_pydata(v.tolist(), [], t.tolist()); me.update()
    ob = bpy.data.objects.new("t", me); bpy.context.scene.collection.objects.link(ob)
    if target < len(t):
        md = ob.modifiers.new("d", 'DECIMATE'); md.ratio = target / len(t); md.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get(); dg.update(); ev = ob.evaluated_get(dg).to_mesh()
    V = np.array([x.co[:] for x in ev.vertices]); ev.calc_loop_triangles()
    T = np.array([x.vertices[:] for x in ev.loop_triangles])
    bpy.data.objects.remove(ob)
    N = grad_normals(f, org, res, V, 1.0)
    A = sdf_ao(f, org, res, V, N, ao, ao_strength)
    C = colour(V, N, A)
    return M(V, N, C, T)
