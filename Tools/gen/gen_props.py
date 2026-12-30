"""Skull, femur, gear, gloves and the Dredged. Run with: blender -b -P gen_props.py"""
import numpy as np, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swlib import *

IRON, RUST = (.075, .070, .066, .62), (.150, .066, .032, .24)
BRASS, BRASSD = (.62, .40, .13, .85), (.30, .19, .07, .6)
WOOD, WOODD = (.17, .11, .065, .15), (.10, .065, .04, .2)
LEATHER = (.13, .075, .04, .35)

def ramp(a, lo, hi, g):
    a = a[:, None]; return np.concatenate([np.array(lo)*(1-a)+np.array(hi)*a, np.full((len(a), 1), g)], 1)
def bone_col(V, N, A):
    n = vnoise(V[:, 0]*38, V[:, 1]*38, V[:, 2]*38, 2)*.5+.5
    return ramp(np.clip(A*(.72+.38*n), 0, 1), (.035, .022, .012), (.66, .56, .39), .28)

def skull(p):
    x, y, z = np.abs(p[0]), p[1], p[2]; q = (x, y, z)
    d = ellipsoid(q, (0, .035, -.018), (.070, .074, .090))
    d = smin(d, ellipsoid(q, (0, .018, .045), (.050, .052, .038)), .025)          # brow / face
    d = smin(d, box(q, (0, -.040, .052), (.027, .030, .020), .012), .02)           # maxilla
    d = smin(d, capsule(q, (.052, -.012, .042), (.062, -.004, -.015), .0085), .014) # cheekbone
    d = smin(d, capsule(q, (0, .036, .080), (.034, .034, .070), .009), .012)        # brow ridge
    d = smax(d, -ellipsoid(q, (.027, .012, .083), (.0185, .0165, .030)), .006)      # orbit
    d = smax(d, -ellipsoid(q, (0, -.020, .082), (.0095, .017, .020)), .004)         # nose
    d = smax(d, -ellipsoid(q, (.062, .006, .035), (.018, .030, .024)), .01)         # temple
    jaw = capsule(q, (.046, -.030, .005), (.040, -.068, .018), .0095); jaw = smin(jaw, capsule(q, (.040, -.068, .018), (0, -.085, .064), .0105), .01)
    d = smin(d, jaw, .006)
    teeth = np.maximum(np.abs(z-.070)-.007, np.maximum(np.abs(y+.062)-.012, x-.026)); teeth = np.maximum(teeth, .0022-np.abs(((x+.0035) % .007)-.0035))
    return np.minimum(np.minimum(d, teeth), box(q, (0, -.062, .058), (.024, .012, .010), .004))
def skull_wall(p):
    """Simplified for the hundreds set into walls: deep sockets, solid jaw, no back."""
    x, y, z = np.abs(p[0]), p[1], p[2]; q = (x, y, z)
    d = ellipsoid(q, (0, .035, -.018), (.070, .074, .090))
    d = smin(d, ellipsoid(q, (0, .015, .045), (.052, .055, .040)), .025)
    d = smin(d, box(q, (0, -.050, .046), (.030, .040, .024), .012), .02)
    d = smin(d, capsule(q, (.050, -.014, .040), (.060, -.006, -.01), .010), .012)
    d = smax(d, -ellipsoid(q, (.028, .010, .083), (.021, .0185, .036)), .004)
    d = smax(d, -ellipsoid(q, (0, -.022, .080), (.011, .018, .022)), .003)
    d = smax(d, -box(q, (0, -.064, .078), (.022, .0035, .012)), .003)
    return smax(d, -(z+.035), .002)
def femur_end(p):
    x, y, z = p
    d = np.minimum(ellipsoid(p, (-.018, .003, .004), (.020, .024, .022)), ellipsoid(p, (.018, -.003, .004), (.019, .022, .021)))
    d = smin(d, capsule(p, (0, 0, -.10), (0, 0, 0), .014, .02), .012)
    return smax(d, -capsule(p, (0, -.03, .026), (0, .03, .026), .008), .006)
def femur(p):
    d = smin(np.minimum(sphere(p, (-.017, -.21, 0), .021), sphere(p, (.017, -.21, .004), .021)), capsule(p, (0, -.2, 0), (0, .19, .008), .0125), .02)
    d = smin(d, capsule(p, (0, .18, .008), (.035, .215, .008), .012), .015)
    return np.minimum(d, smin(sphere(p, (.044, .222, .008), .0215), sphere(p, (-.012, .2, .006), .018), .012))
def pebble(p):
    return ellipsoid(p, (0, 0, 0), (.026, .019, .022)) + .0025*vnoise(p[0]*70, p[1]*70, p[2]*70, 4)

# ------------------------------------------------------------------ gloves (grip-pose frame, right hand)
def glove(fist):
    def f(p):
        d = box(p, (.022, .000, .000), (.017, .044, .042), .016)
        d = smin(d, capsule(p, (.022, .04, 0), (.018, .10, -.004), .030, .034), .02)
        d = smin(d, capsule(p, (.018, .10, -.004), (.014, .27, -.01), .040, .056), .012)
        d = smin(d, torus_y(p, (.018, .105, -.004), .038, .008), .006)
        zs = (.033, .011, -.011, -.032); ln = (1., 1.08, 1., .82)
        for z, l in zip(zs, ln):
            if fist: pts = [(.020, -.040, z), (-.012, -.064, z*.95), (-.040, -.040, z*.9), (-.036, -.010, z*.9)]
            else: pts = [(.022, -.040, z), (.010, -.040-.040*l, z*1.12), (-.008, -.040-.068*l, z*1.18), (-.028, -.040-.086*l, z*1.2)]
            r = (.0125, .0118, .0108, .0098)
            for i in range(3): d = smin(d, capsule(p, pts[i], pts[i+1], r[i], r[i+1]), .005)
        th = [(.016, .022, .034), (-.012, .004, .054), (-.036, -.020, .046)] if fist else [(.016, .022, .034), (-.010, .002, .064), (-.030, -.026, .076)]
        for i in range(2): d = smin(d, capsule(p, th[i], th[i+1], .0165-.002*i, .0145-.002*i), .008)
        return d + .0012*vnoise(p[0]*90, p[1]*60, p[2]*90, 7)
    return f
def torus_y(p, c, R, r):
    a = np.sqrt((p[0]-c[0])**2+(p[2]-c[2])**2)-R; return np.sqrt(a*a+(p[1]-c[1])**2)-r
def glove_col(V, N, A):
    k = V[:, 1] > .098
    c = ramp(A, (.015, .009, .006), (.048, .040, .033), .55); s = ramp(A, (.01, .012, .012), (.055, .066, .060), .55)
    return np.where(k[:, None], s, c)

# ------------------------------------------------------------------ THE DREDGED
S_, E_, W_ = np.array((.20, .64, 0.)), np.array((.50, .34, .05)), np.array((.80, .00, .12))
H_ = np.array((.89, -.10, .15))
BONES = ["root", "spine", "chest", "neck", "head", "jaw", "upL", "loL", "haL", "fiL", "upR", "loR", "haR", "fiR"]
SEG = [((0, .05, 0), (0, -.95, -.35)), ((0, .05, 0), (0, .30, -.03)), ((0, .30, -.03), (0, .64, .0)), ((0, .64, .02), (0, .84, .11)),
       ((0, .86, .12), (0, 1.12, .16)), ((0, .845, .20), (0, .76, .255))]
for s in (-1, 1):
    m = np.array((s, 1, 1)); T = H_ + np.array((.11, -.20, .04))
    SEG += [(S_*m, E_*m), (E_*m, W_*m), (W_*m, H_*m), ((H_+np.array((.01, -.015, .003)))*m, T*m)]
def dredged(p):
    x, y, z = p; q = (np.abs(x), y, z)
    d = capsule(q, (0, .02, -.01), (0, -.45, -.14), .105, .06)
    d = smin(d, capsule(q, (0, -.45, -.14), (0, -.95, -.35), .058, .022), .05)
    d = smin(d, capsule(q, (0, 0, -.01), (0, .30, -.035), .085, .075), .06)                 # starved belly
    d = smin(d, ellipsoid(q, (0, .47, -.005), (.158, .215, .118)), .05)                     # ribcage
    d = smax(d, -ellipsoid(q, (0, .22, .12), (.12, .13, .07)), .05)                         # hollow under the ribs
    rib = np.exp(-((y-.45)/.15)**2)*np.clip(np.abs(x)/.05, 0, 1)
    d = d - .0085*np.sin((y+np.abs(x)*.55+z*.35)*150)*rib
    d = smin(d, capsule(q, (.03, .635, .075), (.20, .665, .0), .017), .022)                 # clavicle
    d = smin(d, sphere(q, (.205, .64, 0), .046), .04)
    d = smin(d, capsule(q, (.06, .60, -.09), (.14, .40, -.115), .026, .018), .03)            # scapula
    for i in range(13):                                                                     # vertebrae
        yy = -.02+i*.052; zz = -.088-.036*np.exp(-((yy-.45)/.2)**2); d = smin(d, sphere(q, (0, yy, zz+.012), .017), .014)
    d = smin(d, capsule(q, (0, .62, .0), (0, .86, .115), .046, .040), .035)
    d = smin(d, capsule(q, (.028, .645, .06), (.036, .84, .125), .009), .012)                # neck cords
    # head: no eyes. Skin has grown over; the temples are two taut listening drums.
    h = ellipsoid(q, (0, .985, .135), (.082, .112, .118)); h = smin(h, ellipsoid(q, (0, 1.04, .05), (.07, .08, .10)), .05)
    h = smin(h, ellipsoid(q, (0, .895, .205), (.043, .055, .045)), .04)
    h = smax(h, -ellipsoid(q, (.036, .990, .262), (.024, .019, .022)), .022)                 # where eyes were
    h = smax(h, -ellipsoid(q, (.098, .975, .135), (.026, .046, .046)), .010)                 # the drums
    h = np.minimum(h, ellipsoid(q, (.074, .975, .135), (.008, .040, .040)))
    d = smin(d, h, .02)
    jaw = capsule(q, (.043, .885, .14), (.026, .800, .215), .012); jaw = smin(jaw, capsule(q, (.026, .800, .215), (0, .782, .245), .013), .012)
    d = smin(d, jaw, .010)
    d = smax(d, -ellipsoid(q, (0, .853, .238), (.021, .052, .050)), .008)                    # a mouth that never closes
    t = np.maximum(np.abs(z-.252)-.004, np.maximum(np.abs(np.abs(y-.853)-.046)-.010, np.abs(x)-.019)); t = np.maximum(t, .0016-np.abs(((np.abs(x)+.003) % .006)-.003))
    d = np.minimum(d, t)
    # arms too long for it
    d = smin(d, capsule(q, S_, E_, .036, .025), .03); d = smin(d, sphere(q, E_, .031), .02)
    d = smin(d, capsule(q, E_, W_, .029, .017), .016); d = smin(d, sphere(q, W_, .020), .012)
    d = smin(d, capsule(q, W_, H_, .021, .032), .015)
    tips = [(-.075, -.150, .085), (.015, -.215, .070), (.085, -.215, .025), (.135, -.165, -.035)]
    prev = None
    for i, tp in enumerate(tips):
        b = H_+np.array((-.014+.012*i, -.012, .026-.017*i)); e = H_+np.array(tp); mid = (b+e)/2+np.array((.012, .022, .010))
        d = smin(d, capsule(q, b, mid, .0105, .0095), .008); d = smin(d, sphere(q, mid, .0115), .004); d = smin(d, capsule(q, mid, e, .0092, .0045), .004)
        if prev is not None:                                                                  # webbing
            for k in (.25, .5, .72):
                a0 = prev[0]+(prev[1]-prev[0])*k; a1 = b+(mid-b)*k*1.2 if k < .7 else mid; d = smin(d, capsule(q, prev[0]+(prev[1]-prev[0])*k, b+(mid-b)*k, .0042), .012)
        prev = (b, mid)
    return d + .0022*vnoise(x*60, y*60, z*60, 21) + .004*vnoise(x*17, y*17, z*17, 22)
def dredged_col(V, N, A):
    n = vnoise(V[:, 0]*14, V[:, 1]*14, V[:, 2]*14, 31)*.5+.5; m = vnoise(V[:, 0]*45, V[:, 1]*45, V[:, 2]*45, 32)*.5+.5
    vein = np.exp(-(vnoise(V[:, 0]*22, V[:, 1]*13, V[:, 2]*22, 33)/.07)**2)
    c = np.array((.50, .52, .46))*(1-.38*n[:, None]) + np.array((.0, .035, .03))*n[:, None]
    c = c*(1-.42*vein[:, None]*np.array((.7, .9, .55))) * (.8+.25*m[:, None])
    low = np.clip((.05-V[:, 1])/.5, 0, 1)[:, None]; c = c*(1-.7*low)                           # stained black below the waterline
    mouth = (np.hypot(np.hypot(V[:, 0]/.024, (V[:, 1]-.853)/.056), (V[:, 2]-.232)/.05) < 1.12)[:, None]; c = np.where(mouth, c*np.array((.30, .10, .10)), c)
    drum = (np.hypot((V[:, 1]-.975)/.040, (V[:, 2]-.135)/.040) < 1)[:, None] & (np.abs(V[:, 0:1]) > .05); c = np.where(drum, c*np.array((1.0, .62, .55)), c)
    fing = np.clip((-.18-V[:, 1])/.12, 0, 1)[:, None]*(np.abs(V[:, 0:1]) > .5); c = c*(1-.75*fing)
    return np.concatenate([c*(A[:, None]**1.2), np.full((len(V), 1), .82)], 1)
def weights(V):
    D = []
    for a, b in SEG:
        a, b = np.array(a, float), np.array(b, float); t = np.clip(((V-a)@(b-a))/((b-a)@(b-a)), 0, 1)
        D.append(np.linalg.norm(V-a-t[:, None]*(b-a), axis=1))
    D = np.stack(D, 1); D[:, 5] = np.where((V[:, 1] < .835) & (V[:, 1] > .74) & (V[:, 2] > .16), 0.001, 9.)
    for i, s in ((6, 1), (7, 1), (8, 1), (9, 1), (10, -1), (11, -1), (12, -1), (13, -1)):
        side = -1 if i < 10 else 1
        D[:, i] = np.where(V[:, 0]*side < .02, 9., D[:, i])
    w = 1/(D+.012)**5; ix = np.argsort(-w, 1)[:, :4]; ww = np.take_along_axis(w, ix, 1); return ix, ww/ww.sum(1, keepdims=True)
def hair():
    """Wet weed and hair, as double-sided ribbons."""
    rng = np.random.default_rng(5); ms = []
    def strand(p, L, w, sway):
        n = 6; V = []; N = []
        for i in range(n+1):
            t = i/n; c = np.array(p)+np.array((sway[0]*t*t, -L*t, sway[1]*t*t)); r = w*(1-t*.75)
            V += [c+np.array((-r, 0, 0)), c+np.array((r, 0, 0))]; N += [(0, .1, 1)]*2
        T = [[2*i, 2*i+1, 2*i+2] for i in range(n)]+[[2*i+1, 2*i+3, 2*i+2] for i in range(n)]
        a = M(V, N, np.tile((.035, .04, .03, .8), (len(V), 1)), T); b = M(V, -np.array(N, float), a.c, T)
        return [a.xf(rot('y', 0)), b]
    for i in range(46):
        a = rng.uniform(.55*np.pi, 2.45*np.pi); r = rng.uniform(.75, 1.)
        p = np.array((.080*np.cos(a)*r, 1.02+.05*rng.uniform(-1, 1)*(1-r)+.04, .07+.10*np.sin(a)*r))
        if p[2] > .16: p[2] -= .06
        ang = rng.uniform(0, 180)
        for m in strand((0, 0, 0), rng.uniform(.25, .55), rng.uniform(.004, .011), (rng.normal(0, .03), -rng.uniform(0, .07))): ms.append(m.xf(rot('y', ang), p))
    return merge(ms)

# ------------------------------------------------------------------ hard-surface gear
def lantern():
    b = [lathe([(0, 0), (.052, 0), (.055, .006), (.055, .034), (.046, .042), (.030, .046), (0, .046)], BRASSD, 24),
         lathe([(.050, .150), (.054, .154), (.050, .166), (.030, .190), (.018, .196), (.018, .206), (.028, .210), (.0, .218)], BRASS, 24),
         torus(.040, .0032, IRON, 20, 6, 180).xf(None, (0, .200, 0)), lathe([(.0, .046), (.010, .046), (.009, .060), (.004, .066), (0, .066)], BRASSD, 10)]
    for i in range(4):
        a = np.pi/4+i*np.pi/2; b.append(cyl((.047*np.sin(a), .036, .047*np.cos(a)), (.047*np.sin(a), .156, .047*np.cos(a)), .0032, BRASS, 6))
    save("lantern", merge(b))
    sh = [lathe([(.0505, 0), (.0505, .104)], BRASSD, 24), lathe([(.0485, .104), (.0485, 0)], IRON, 24).xf(None), torus(.0505, .002, BRASS, 24, 6).xf(rot('x', 90), (0, .104, 0)), cyl((0, .09, .050), (0, .09, .070), .005, BRASS, 8), lathe([(0, 0), (.009, .001), (.009, .006), (0, .008)], BRASS, 10).xf(rot('x', 90), (0, .09, .068))]
    sh[1].n *= -1
    sh[1].n = -flat_normals(sh[0].v, orient(sh[0].v, sh[0].n, sh[0].t))[:1].repeat(len(sh[1].v), 0)*0 - np.stack([sh[1].v[:, 0], 0*sh[1].v[:, 0], sh[1].v[:, 2]], 1)/.0485
    save("lantern_shutter", merge(sh))
def valve():
    R = .27; b = [torus(R, .018, RUST, 36, 10), lathe([(0, -.03), (.05, -.03), (.055, .0), (.05, .035), (.025, .05), (0, .05)], IRON, 16).xf(rot('x', 90))]
    for i in range(5):
        a = 2*np.pi*i/5+.3; b.append(cyl((.04*np.cos(a), .04*np.sin(a), 0), (R*np.cos(a), R*np.sin(a), 0), .013, RUST, 8)); b.append(cyl((R*np.cos(a), R*np.sin(a), 0), ((R+.035)*np.cos(a), (R+.035)*np.sin(a), 0), .015, RUST, 8, .011))
    save("valve", merge(b))
    p = [cyl((0, 0, -.02), (0, 0, -.42), .032, IRON, 12), lathe([(0, 0), (.16, 0), (.16, .03), (.08, .05), (.06, .08), (0, .08)], RUST, 20).xf(rot('x', -90), (0, 0, -.34)),
         cyl((-.55, .55, -.32), (-.55, -1.6, -.32), .075, RUST, 14), cyl((.62, 1.0, -.34), (.62, -1.6, -.34), .055, IRON, 14)]
    for y in (.3, -.5): p.append(lathe([(.075, -.03), (.10, -.03), (.10, .03), (.075, .03)], IRON, 14).xf(None, (-.55, y, -.32)))
    save("valve_mount", merge(p))
def misc():
    save("gauge", merge([cube((0, 0, 0), (.022, .006, .044), LEATHER), cube((0, .006, 0), (.017, .004, .040), BRASSD), cyl((0, .016, -.036), (0, .016, -.030), .0095, BRASS, 12), cyl((0, .016, .030), (0, .016, .036), .0095, BRASS, 12),
         torus(.036, .006, LEATHER, 20, 6).xf(np.diag([1, .92, 2.0]), (0, -.032, 0))] + [cube((.0105, .0112, -.024+.008*i), (.004 if i % 2 else .006, .0006, .0006), (.9, .85, .6, .2)) for i in range(7)]))
    save("gauge_glass", cyl((0, .016, -.030), (0, .016, .030), .0078, (.55, .75, .62, 1.), 12))
    save("gauge_cork", merge([cyl((0, .016, -.003), (0, .016, .003), .0062, (.62, .30, .10, .2), 10), cyl((0, .021, 0), (0, .030, 0), .0012, (.95, .25, .08, .3), 6)]))
    save("reel", merge([cyl((-.018, 0, 0), (.018, 0, 0), .022, (.42, .36, .24, .1), 16), lathe([(0, -.021), (.038, -.021), (.038, -.017), (0, -.017)], BRASS, 20).xf(rot('z', 90)), lathe([(0, .017), (.038, .017), (.038, .021), (0, .021)], BRASS, 20).xf(rot('z', 90)),
         cyl((.021, 0, 0), (.034, 0, 0), .004, IRON, 6), cyl((.034, 0, 0), (.034, .026, 0), .003, IRON, 6), cyl((.030, .026, 0), (.048, .026, 0), .005, WOOD, 8), cyl((0, 0, 0), (0, 0, -.09), .010, WOOD, 10)]))
    save("bob", lathe([(0, -.075), (.008, -.055), (.017, -.018), (.018, .006), (.010, .016), (.004, .020), (.004, .028), (0, .030)], BRASS, 16))
    rng = np.random.default_rng(2)
    save("lid", merge([cube((-.21+.14*i, rng.normal(0, .003), rng.normal(0, .02)), (.066, .011, .30+rng.normal(0, .02)), WOOD) for i in range(4)] + [cube((0, .018, z), (.27, .009, .035), WOODD) for z in (-.19, .19)]))
    bk = lathe([(0, -.13), (.105, -.13), (.14, .13), (.146, .134), (.146, .142), (.134, .142), (.10, -.115), (0, -.115)], RUST, 20)
    save("bucket", merge([bk, torus(.142, .005, IRON, 18, 6, 180).xf(rot('x', 62), (0, .13, 0))]))
    # surveying marker: brass disc with engraved ring, hand-sized dish
    save("marker", merge([lathe([(0, 0), (.10, 0), (.105, .008), (.10, .020), (.088, .022), (.082, .012), (.03, .010), (.026, .024), (.012, .034), (0, .036)], BRASS, 32), torus(.060, .0035, BRASSD, 32, 6).xf(rot('x', 90), (0, .013, 0))] +
         [cube((.072*np.cos(a), .012, .072*np.sin(a)), (.008, .004, .0018), BRASSD, rot('y', -np.degrees(a))) for a in np.arange(0, 2*np.pi, np.pi/6)]))
    # beacon
    save("beacon", merge([cyl((0, 0, 0), (0, 1.05, 0), .022, BRASSD, 12), lathe([(0, 0), (.16, 0), (.15, .03), (.04, .06), (0, .06)], IRON, 20), lathe([(0, 1.05), (.07, 1.05), (.078, 1.07), (.07, 1.09), (0, 1.09)], BRASS, 20), lathe([(.07, 1.27), (.082, 1.28), (.05, 1.33), (.012, 1.36), (0, 1.38)], BRASS, 20)] +
         [cyl((.066*np.cos(a), 1.08, .066*np.sin(a)), (.066*np.cos(a), 1.28, .066*np.sin(a)), .004, BRASS, 6) for a in np.arange(0, 2*np.pi, np.pi/3)]))
    # iron
    bars = [cyl((x, -.6, 0), (x, 2.0, 0), .024, IRON, 8) for x in np.arange(-1.2, 1.21, .30) if not (.2 < x < .7)] + [cube((0, y, 0), (1.35, .028, .012), RUST) for y in (.02, 1.45)]
    bars += [cyl((.45, -.6, .0), (.43, .15, .05), .024, IRON, 8), cyl((.45, 2.0, 0), (.50, 1.3, -.08), .024, IRON, 8)]
    save("bars", merge(bars))
    g = lathe([(1.02, -.05), (1.10, -.05), (1.10, .05), (1.02, .05), (1.02, -.05)], IRON, 32)
    save("floorgrate", merge([g] + [cube((x, 0, 0), (.02, .035, np.sqrt(max(1.06**2-x*x, 0.01))), RUST) for x in np.arange(-.9, .91, .18)]))
    save("raingrate", merge([cyl((x, 0, -np.sqrt(max(.95**2-x*x, .01))), (x, 0, np.sqrt(max(.95**2-x*x, .01))), .022, IRON, 6) for x in np.arange(-.72, .73, .24)] + [cyl((-.95, .03, z), (.95, .03, z), .018, IRON, 6) for z in (-.4, .4)]))
    # portcullis slab for the exit: lifted stone lattice
    sl = [cube((0, y, 0), (1.15, .13, .12), (.115, .11, .10, .3)) for y in np.arange(-.9, 1.9, .46)] + [cube((x, .5, 0), (.12, 1.5, .10), (.10, .097, .09, .3)) for x in np.arange(-.96, .97, .48)]
    save("exitgate", merge(sl))
    n = 14; sc = lathe([(.0, 0), (.4, .05), (1, 0)], IRON, 6)
    save("satchel", merge([cube((0, 0, 0), (.055, .05, .03), LEATHER), cube((0, .045, .004), (.058, .012, .034), (.09, .05, .03, .4)), cyl((0, .035, .036), (0, .035, .042), .008, BRASS, 10)]))
    save("holster", merge([torus(.034, .005, BRASSD, 18, 6)]))
    save("lens", lathe([(.040, .048), (.044, .060), (.044, .140), (.040, .150)], (.9, .55, .2, 1), 20))

def gloves():
    for nme, fist in (("open", False), ("fist", True)):
        g = sdf_mesh(glove(fist), (-.07, -.145, -.075), (.085, .285, .10), .0036, 3000, glove_col, (.008, .02, .04), 1.0)
        save(f"glove_{nme}_R", g); save(f"glove_{nme}_L", g.xf(None, (0, 0, 0), (-1, 1, 1)))
if __name__ == "__main__" and "gear" in sys.argv: lantern(); valve(); misc(); gloves()
elif __name__ == "__main__":
    lo, hi = (-.085, -.10, -.115), (.085, .115, .10)
    ao = (.008, .02, .04)
    big = sdf_mesh(skull, lo, hi, .0032, 3200, bone_col, ao, 1.3); save("skull", big)
    small = sdf_mesh(skull_wall, lo, hi, .0032, 460, bone_col, ao, 1.5); save("skull_low", small)
    fe = sdf_mesh(femur_end, (-.045, -.035, -.03), (.045, .035, .035), .004, 60, bone_col, ao, 1.3)
    np.savez(os.path.join(OUT, "bone_parts.npz"), sv=small.v, sn=small.n, sc=small.c, st=small.t, fv=fe.v, fn=fe.n, fc=fe.c, ft=fe.t)
    save("femur", sdf_mesh(femur, (-.05, -.245, -.035), (.075, .255, .04), .004, 500, bone_col, ao, 1.2))
    save("pebble", sdf_mesh(pebble, (-.03,)*3, (.03,)*3, .003, 220, lambda V, N, A: ramp(A, (.2, .2, .18), (.62, .60, .53), .15)))
    gloves()
    lantern(); valve(); misc()
    d = sdf_mesh(dredged, (-1.08, -1.0, -.42), (1.08, 1.14, .32), .0085, 15000, dredged_col, (.015, .04, .09), 1.2)
    save("dredged_static", d); save("dredged", d, weights(d.v))
    h = hair(); wh = np.zeros((len(h.v), 4), int); wh[:, 0] = 4; wh[:, 1] = 2; ww = np.zeros((len(h.v), 4)); k = np.clip((.88-h.v[:, 1])/.5, 0, .7); ww[:, 0] = 1-k; ww[:, 1] = k
    save("dredged_hair", h, (wh, ww))
    import json; json.dump({"names": BONES, "heads": [list(map(float, a)) for a, _ in SEG], "tails": [list(map(float, b)) for _, b in SEG]}, open(os.path.join(OUT, "dredged_rig.json"), "w"))
    print("PROPS OK")
