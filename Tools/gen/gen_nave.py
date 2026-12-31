"""The Drowned Nave. Same method as gen_level.py: one field -> stone mesh, bone facing, collision / water / path map."""
import numpy as np, struct, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swlib import *
from gen_level import b2, ss, redistance

RES = 0.125
X0, X1, Y0, Y1, Z0, Z1 = -19., 19., -2.25, 9.0, -17.25, 17.25       # same grid size as the cisterns: the ripple field is shared
PIERS = [(x, z) for x in (-3.5, 3.5) for z in (10.5, 7.5, 4.5, 1.5, -1.5)]
PEWS = [(s*1.83, z) for z in (9., 7.6, 6.2, 4.8, 3.4, 2., .6, -.8) for s in (-1, 1)]
BELL = (1.75, -5.35, .72)

def gothic(d, r, h):
    c = (h*h-r*r)/(2*r); return np.sqrt(np.clip((r+c)**2-(np.abs(d)+c)**2, 0, None))
def steps(z, z0, n, run, y0, y1): return y0+(y1-y0)*np.clip(np.ceil((z0-z)/run), 0, n)/n

TOMBS = [(-8.7, -7.2, 2.1, 3.9), (7.2, 8.7, 6.6, 8.4), (-14.6, -13., -7.2, -5.3), (13., 14.6, -7.3, -5.4)]
def stair(x, z):
    """the floor, with five steps up to every tomb: you can leave one without falling off it"""
    d = np.full(x.shape, 9.)
    for t in TOMBS: d = np.minimum(d, b2(x, z, *t))
    return np.maximum(-1.2, .05-.25*np.ceil(np.maximum(d, 0)/.27))

def rooms(x, z):
    R = []; one = np.ones_like(x); bz = np.abs(((z-1.5+150) % 3.)-1.5); pier = 1.5-bz                     # pier: distance from the nearest pier line
    # porch: a dry landing and five steps down into it
    R.append((b2(x, z, -2.2, 2.2, 13., 16.7), steps(z, 15.3, 5, .36, .3, -1.2), 1.4+gothic(x, 2.25, 2.5)))
    R.append((b2(x, z, -1., 1., 11.4, 13.4), -1.2*one, 1.0+gothic(x, 1.05, 1.7)))
    # nave: pointed barrel with a rib at every pier
    rib = np.exp(-(pier/.17)**2)
    R.append((b2(x, z, -3.5, 3.5, -4.3, 12.), -1.2*one, 4.6+gothic(x, 3.55, 4.0)-.24*rib))
    # aisles, vaulted bay by bay; the arcade is what is left between them and the nave
    for s, z0 in ((-1, -4.3), (1, -3.4)):
        a, b = sorted((s*3.2, s*7.4)); ce = 1.45+np.maximum(gothic(s*x-5.3, 2.15, 2.3), gothic(bz-0*one, 1.5, 2.0)*0+gothic(1.5-pier, 1.5, 2.0))-.12*rib
        R.append((b2(x, z, a, b, z0, 12.), stair(x, z), ce))
    # two tomb niches, dry
    for x0, x1, zc in ((-8.7, -7.2, 3.), (7.2, 8.7, 7.5)): R.append((b2(x, z, x0, x1, zc-.9, zc+.9), .05*one, 1.35+gothic(z-zc, .93, 1.0)))
    # crossing, under the open tower
    R.append((b2(x, z, -3.5, 3.5, -8.6, -4.), -1.2*one, 5.0+gothic(x, 3.55, 3.6)-.2*np.exp(-((np.abs(z+6.3)-2.2)/.2)**2)))
    R.append((np.hypot(x, z+6.3)-1.7, -1.2*one, 12.*one))
    # north transept and its tomb
    R.append((b2(x, z, -13.2, -3.3, -8.5, -4.), stair(x, z), 2.0+gothic(z+6.25, 2.3, 3.4)-.16*np.exp(-((((x+3.3) % 3.3)-1.65)/.16)**2)))
    R.append((b2(x, z, -14.6, -13., -7.2, -5.3), .05*one, 1.45+gothic(z+6.25, 1., 1.05)))
    # south transept: the vault came down. A flooded gap, then what is left of the chapel
    R.append((b2(x, z, 3.2, 7.6, -7.1, -5.5), -1.2*one, .43+.05*np.sin(x*3.1)*np.cos(z*4)))
    R.append((b2(x, z, 7.3, 13.2, -8.5, -4.2), stair(x, z), 1.6+gothic(z+6.35, 2.2, 2.6)))
    R.append((b2(x, z, 13., 14.6, -7.3, -5.4), .05*one, 1.45+gothic(z+6.35, 1., 1.05)))
    # choir: gate, steps, altar
    R.append((b2(x, z, -1.35, 1.35, -9.7, -8.3), -1.2*one, 1.0+gothic(x, 1.4, 1.7)))
    R.append((b2(x, z, -3.2, 3.2, -14.6, -9.3), steps(z, -11.2, 5, .42, -1.2, .15), 3.2+gothic(x, 3.25, 3.8)))
    R.append((np.hypot(x, z+14.)-2.85, .15*one, 3.2+gothic(np.hypot(x, z+14.), 2.9, 3.2)))
    return R

def piers(x, z, y=None):
    d = np.full(np.broadcast(x, z if y is None else y).shape, 1e9)
    for cx, cz in PIERS:
        th = np.arctan2(z-cz, x-cx); r = .40+.055*np.abs(np.cos(2*th))**3
        if y is not None: r = r+.12*(1-ss(-1.05, -.8, y))+.30*ss(1.1, 1.5, y)
        d = np.minimum(d, np.hypot(x-cx, z-cz)-r)
    return d

def build():
    xs, ys, zs = np.arange(X0, X1+1e-6, RES), np.arange(Y0, Y1+1e-6, RES), np.arange(Z0, Z1+1e-6, RES)
    X, Z = np.meshgrid(xs, zs, indexing='ij'); RM = rooms(X, Z)
    plan = np.full(X.shape, 1e9); floor = np.full(X.shape, 1e9); ceil = np.full(X.shape, -1e9)
    for pl, fl, ce in RM:
        ins = pl < .02; floor = np.where(ins, np.minimum(floor, fl), floor); ceil = np.where(ins, np.maximum(ceil, ce), ceil); plan = np.minimum(plan, pl)
    plan = np.maximum(plan, -piers(X, Z)); floor = np.where(floor > 1e8, 1., floor); ceil = np.where(ceil < -1e8, 0., ceil)
    body = plan.copy()
    for px, pz in PEWS: body = np.maximum(body, -b2(X, Z, px-.92, px+.92, pz-.22, pz+.22))
    body = np.maximum(body, -(np.hypot(X-BELL[0], Z-BELL[1])-BELL[2])); body = np.maximum(body, -b2(X, Z, -.95, .95, -15.2, -14.4)); body = redistance(body)
    assert len(xs) == 305 and len(zs) == 277
    with open(os.path.join(OUT, "navemap.bytes"), "wb") as f:
        f.write(struct.pack("<iifff", len(xs), len(zs), X0, Z0, RES))
        for a in (floor, ceil, body, plan): f.write(a.T.astype("<f4").tobytes())
    open3 = np.full((len(xs), len(ys), len(zs)), 1e3, np.float32); Y = ys[None, :, None]
    for pl, fl, ce in RM: open3 = np.minimum(open3, np.maximum(pl[:, None, :], np.maximum(Y-ce[:, None, :], fl[:, None, :]-Y)).astype(np.float32))
    open3 = np.maximum(open3, -piers(X[:, None, :], Z[:, None, :], Y).astype(np.float32))
    i = np.nonzero(np.abs(open3) < .6); x, y, z = xs[i[0]], ys[i[1]], zs[i[2]]
    open3[i] += (.045*vnoise(x*1.3, y*1.3, z*1.3, 13)+.03*vnoise(x*3.1, y*3.1, z*3.1, 19)).astype(np.float32)
    # rubble where the south vault came down
    m = (x > 3.) & (x < 8.2) & (z < -5) & (z > -7.6) & (y > .2); open3[i[0][m], i[1][m], i[2][m]] += (.10*np.abs(vnoise(x[m]*2.2, y[m]*2.2, z[m]*2.2, 23))).astype(np.float32)
    solid = -open3; solid[:, -1, :] = -1
    v, t = surface_nets(solid, (X0, Y0, Z0), RES); v, t = thin(v, t, .46); n = grad_normals(solid, (X0, Y0, Z0), RES, v); ao = sdf_ao(solid, (X0, Y0, Z0), RES, v, n, (.15, .35, .8, 1.6), .9)
    lich = np.zeros(len(v))
    for cx, cz, r in ((-7.9, 3., 1.5), (7.9, 7.5, 1.5), (-13.6, -6.25, 1.6), (13.6, -6.35, 1.6), (0., 14.6, 2.4), (0., -12.4, 2.6)): lich = np.maximum(lich, 1-ss(r*.55, r, np.hypot(v[:, 0]-cx, v[:, 2]-cz)))
    nz = vnoise(v[:, 0]*5, v[:, 1]*5, v[:, 2]*5, 5)*.6+vnoise(v[:, 0]*11, v[:, 1]*11, v[:, 2]*11, 6)*.4
    lich *= ss(-.05, .06, v[:, 1])*(1-ss(.12, .62, v[:, 1]+.25*nz))*ss(-.25, .45, nz); c = np.stack([ao, lich, np.zeros(len(v)), np.ones(len(v))], 1)
    cen = v[t].mean(1); keep = (cen[:, 0] > X0+.3) & (cen[:, 0] < X1-.3) & (cen[:, 2] > Z0+.2) & (cen[:, 2] < Z1-.3) & (cen[:, 1] > Y0+.2); t, cen = t[keep], cen[keep]
    key = np.floor((cen[:, 0]-X0)/6.5).astype(int)*100+np.floor((cen[:, 2]-Z0)/6.5).astype(int)
    for f in os.listdir(OUT):
        if f.startswith(("nstone_", "nbones_")): os.remove(os.path.join(OUT, f))
    for k in np.unique(key): u, inv = np.unique(t[key == k], return_inverse=True); save(f"nstone_{k:04d}", M(v[u], n[u], c[u], inv.reshape(-1, 3)))
    print("nave stone tris", len(t)); return solid

def thin(v, t, ratio):
    """The nave is one long view, seen twice with its reflection: half the triangles, kept where the stone actually turns."""
    import bpy
    me = bpy.data.meshes.new("n"); me.from_pydata(v.tolist(), [], t.tolist()); me.update(); ob = bpy.data.objects.new("n", me); bpy.context.scene.collection.objects.link(ob)
    md = ob.modifiers.new("d", 'DECIMATE'); md.ratio = ratio; md.use_collapse_triangulate = True; dg = bpy.context.evaluated_depsgraph_get(); dg.update(); ev = ob.evaluated_get(dg).to_mesh(); ev.calc_loop_triangles()
    V = np.empty(len(ev.vertices)*3); ev.vertices.foreach_get("co", V); T = np.empty(len(ev.loop_triangles)*3, int); ev.loop_triangles.foreach_get("vertices", T); bpy.data.objects.remove(ob); return V.reshape(-1, 3), T.reshape(-1, 3)

def bones(solid):
    rng = np.random.default_rng(23); d = np.load(os.path.join(OUT, "bone_parts.npz")); sk = M(d['sv'], d['sn'], d['sc'], d['st']); fe = M(d['fv'], d['fn'], d['fc'], d['ft']); parts = []
    def put(m, p, out, s=1., roll=6):
        o = np.array(out, float); o /= np.linalg.norm(o); R = look(o)@rot('z', rng.normal(0, roll))@rot('y', rng.normal(0, roll))@rot('x', rng.normal(0, roll*.6)); k = rng.uniform(.62, 1.)
        parts.append((np.array(p), m.xf(R, p, s*rng.uniform(.94, 1.06)).tint((k, k*rng.uniform(.94, 1), k*rng.uniform(.86, 1), 1))))
    for cx, cz in PIERS:
        for i in range(13): a = 2*np.pi*i/13; put(sk, (cx+np.cos(a)*.415, .72, cz+np.sin(a)*.415), (np.cos(a), 0, np.sin(a)))
        for k, y in enumerate((.50, .94)):
            for i in range(26): a = 2*np.pi*(i+.5*k)/26; put(fe, (cx+np.cos(a)*.43, y, cz+np.sin(a)*.43), (np.cos(a), 0, np.sin(a)), 1., 25)
    # backs of the four tombs
    for x, zc, nx, w in ((-8.72, 3., 1, .8), (8.72, 7.5, -1, .8), (-14.62, -6.25, 1, .85), (14.62, -6.35, -1, .85)):
        for r, y in enumerate((.42, .68, .94, 1.2)):
            for zz in np.arange(zc-w+.12, zc+w, .25): put(sk, (x, y, zz+(.06 if r % 2 else -.02)), (nx, 0, 0))
    # a frieze along both aisles, looking in
    for s in (-1, 1):
        for zz in np.arange(-3.2 if s > 0 else -4., 11.8, .24):
            if abs(zz-(3. if s < 0 else 7.5)) < 1.15: continue
            q = np.array([[s*k, 1.22, zz] for k in np.arange(6.6, 7.9, .02)]); h = np.argmax(sample(solid, (X0, Y0, Z0), RES, q) < 0)
            if h: put(sk, q[h]+np.array([s*.045, 0, 0]), (-s, -.12, 0))
    key = [int(np.floor((p[0]-X0)/6.5))*100+int(np.floor((p[2]-Z0)/6.5)) for p, _ in parts]
    for k in sorted(set(key)): save(f"nbones_{k:04d}", merge([m for (p, m), q in zip(parts, key) if q == k]))
    print("nave bones set:", len(parts))
if __name__ == "__main__": bones(build()); print("NAVE OK")
