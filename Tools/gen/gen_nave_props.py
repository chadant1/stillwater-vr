"""Pews, the congregation, candles, bell ropes, organ, and the Sexton. Run with: blender -b -P gen_nave_props.py"""
import numpy as np, sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swlib import *
from gen_props import ramp, IRON, RUST, BRASS, BRASSD, WOOD, WOODD
from gen_nave import gothic
TIN, OAK, OAKD, WAX = (.40, .39, .35, .82), (.115, .072, .042, .3), (.065, .042, .026, .35), (.70, .60, .42, .45)

def hard():
    # pew: its back stands a hand's breadth under the surface
    p = [cube((0, -.74, .02), (.90, .022, .20), OAK), cube((0, -.48, -.20), (.90, .24, .020), OAK), cube((0, -.235, -.20), (.92, .022, .034), OAKD), cube((0, -.42, .235), (.90, .012, .035), OAKD)]
    for s in (-1, 1): p += [cube((s*.92, -.72, 0), (.025, .48, .235), OAKD), lathe([(0, -.24), (.045, -.24), (.05, -.20), (.03, -.16), (.045, -.12), (.028, -.07), (0, -.06)], OAKD, 10).xf(None, (s*.92, 0, -.20))]
    save("pew", merge(p))
    save("votive", merge([lathe([(0, -.012), (.052, -.012), (.066, .016), (.070, .022), (.064, .022), (.050, -.002), (0, -.002)], BRASSD, 16), lathe([(0, 0), (.021, 0), (.022, .030), (.017, .043), (.010, .040), (0, .038)], WAX, 10), cyl((0, .038, 0), (.002, .052, 0), .0012, (.03, .02, .02, .1), 5)]))
    save("candles", merge([lathe([(0, 0), (r, 0), (r*1.03, h*.6), (r*.9, h), (0, h-.008)], WAX, 10).xf(None, (x, 0, z)) for x, z, r, h in ((0, 0, .028, .20), (.075, .03, .024, .13), (-.07, .035, .026, .16), (.03, -.07, .022, .09), (-.055, -.06, .020, .06), (.11, -.05, .019, .05))]+[lathe([(0, 0), (.15, 0), (.17, .008), (.11, .014), (0, .015)], WAX, 14)]))
    # rope: hangs from the vault, with the woollen grip the ringers called a sally
    r = [cyl((0, 1.55, 0), (0, 5.2, 0), .014, (.105, .082, .050, .1), 8), cyl((0, -.05, 0), (0, .55, 0), .014, (.105, .082, .050, .1), 8)]
    for i in range(10): y = .55+i*.1; r.append(lathe([(.014, y), (.027, y+.015), (.029, y+.05), (.027, y+.085), (.014, y+.1)], (.105, .018, .015, .1) if i % 2 else (.20, .175, .125, .1), 10))
    r.append(lathe([(0, -.12), (.022, -.11), (.030, -.07), (.018, -.03), (0, -.02)], (.20, .16, .10, .1), 8)); save("bellrope", merge(r))
    save("hook", merge([cube((0, .02, .008), (.035, .075, .008), IRON), cyl((0, .03, .01), (0, .045, .16), .009, IRON, 8), cyl((0, .045, .16), (0, .0, .185), .008, IRON, 8), cyl((0, .0, .185), (0, .035, .215), .007, IRON, 8, .004)]))
    # rood screen gate
    g = []
    for x in np.arange(-1.26, 1.27, .21): top = 1.0+float(gothic(np.array(x), 1.4, 1.7))-.05; g += [cyl((x, -1.25, 0), (x, top, 0), .017, IRON, 7), lathe([(0, 0), (.028, .02), (0, .11)], IRON, 6).xf(None, (x, -1.36, 0))]
    for y in (-.75, .10, .95): g.append(cube((0, y, 0), (1.32, .026, .014), RUST))
    for x in np.arange(-1.155, 1.16, .42): g.append(torus(.10, .010, RUST, 16, 6).xf(None, (x, .52, 0)))
    g += [cube((0, 1.55, .0), (.035, .55, .022), BRASSD), cube((0, 1.72, .0), (.26, .035, .022), BRASSD)]; save("roodgate", merge(g))
    # a bell that fell: canted, mouth down in the water
    save("bell", lathe([(0, .98), (.10, .98), (.12, .90), (.30, .86), (.38, .76), (.41, .50), (.47, .26), (.60, .06), (.66, 0), (.62, -.01), (.52, .10), (.40, .30), (.34, .70), (0, .78)], (.17, .19, .13, .72), 32))
    # what is left of the organ
    rng = np.random.default_rng(4); o = [cube((0, .45, -.05), (2.0, .48, .30), OAKD), cube((0, .97, .0), (2.08, .035, .36), OAK), cube((0, .30, .27), (.55, .04, .10), OAK)]
    for i, x in enumerate(np.linspace(-1.85, 1.85, 27)):
        k = abs(x)/1.85; h = 1.25+1.5*(.5+.5*np.cos(x*3.4))*(.6+.4*k)+.5*k; rr = .035+.016*(h-1.2); R = rot('z', rng.normal(0, 1.2)) if rng.random() > .15 else rot('z', rng.normal(0, 7))
        o.append(merge([lathe([(rr*.35, 0), (rr, .22), (rr, h), (rr*.92, h), (rr*.92, h-.05), (0, h-.06)], TIN, 12), cube((0, .28, rr*.92), (rr*.62, .035, .012), (.012, .011, .010, .2))]).xf(R, (x, 1.0, .02+.05*(i % 2))))
    save("organ", merge(o)); save("altar", merge([cube((0, .44, 0), (.80, .44, .32), (.24, .22, .18, .35)), cube((0, .91, 0), (.90, .045, .38), (.30, .27, .21, .45)), cube((0, .50, .326), (.30, .44, .006), (.13, .03, .03, .15))]))

# ------------------------------------------------------------------ the congregation: linen, wet through, over what is under it
def mourner(p):
    x, y, z = p; q = (np.abs(x), y, z); a = np.arctan2(x, z+.02)
    d = ellipsoid(q, (0, .025, -.005), (.076, .112, .100)); d = smin(d, capsule(q, (0, .045, .072), (.038, .040, .058), .015), .02); d = smin(d, ellipsoid(q, (0, -.070, .040), (.044, .050, .052)), .025)
    d = smin(d, capsule(q, (0, .030, .096), (0, -.012, .112), .008, .012), .014); d = smin(d, capsule(q, (.050, -.008, .060), (.036, -.050, .055), .012), .02)                      # nose and cheekbones, pushing at the cloth
    d = smin(d, capsule(q, (0, -.03, -.028), (0, -.33, -.02), .082, .175), .05); d = smin(d, capsule(q, (0, -.29, -.03), (.215, -.345, -.035), .080, .074), .08)
    d = smin(d, capsule(q, (0, -.42, -.02), (0, -1.50, .0), .165, .25), .09); d = smin(d, capsule(q, (.215, -.36, -.02), (.21, -.62, .06), .072, .06), .05); d = smin(d, capsule(q, (.21, -.62, .06), (.02, -.50, .235), .058, .042), .05)     # hands together, under it
    d = smax(d, -ellipsoid(q, (.032, .016, .104), (.022, .017, .030)), .013); d = smax(d, -ellipsoid(q, (0, -.076, .100), (.020, .038, .055)), .012)
    k = np.clip((-.16-y)/.55, 0, 1); hang = np.sin(a*8+vnoise(x*3, y*1.6, z*3, 3)*3.2)*.6+np.sin(a*19+vnoise(x*5, y*2.2, z*5, 4)*4)*.4
    return d-(.0035+.017*k)*hang*np.clip((.10-y)/.1, 0, 1)-.0045*vnoise(x*21, y*8, z*21, 8)*(.35+k)-.0015*vnoise(x*60, y*40, z*60, 9)
def mourner_col(V, N, A):
    n = vnoise(V[:, 0]*22, V[:, 1]*7, V[:, 2]*22, 41)*.5+.5; r = np.clip(vnoise(V[:, 0]*30, V[:, 1]*2.2, V[:, 2]*30, 44)*1.4, 0, 1)[:, None]; c = np.array((.155, .148, .118))*(.50+.5*n[:, None])*(1-.62*r)*np.clip(A, 0, 1)[:, None]**2.0
    hole = np.minimum(np.hypot(np.hypot((np.abs(V[:, 0])-.032)/.022, (V[:, 1]-.016)/.018), (V[:, 2]-.092)/.035), np.hypot(np.hypot(V[:, 0]/.019, (V[:, 1]+.078)/.034), (V[:, 2]-.085)/.04))[:, None]; c = c*np.clip(.12+.88*(hole-.55)/.6, .12, 1)
    low = np.clip((-.22-V[:, 1])/.35, 0, 1)[:, None]; return np.concatenate([c*(1-.6*low), np.full((len(V), 1), .16)], 1)

# ------------------------------------------------------------------ THE SEXTON. It swims the way it once walked the aisles.
N_C = 10; STEP = .32
SEG = [((0, .03, .24), (0, .01, -.04))]+[((0, 0, -.04-STEP*(i-1)), (0, 0, -.04-STEP*i)) for i in range(1, N_C)]+[((0, -.055, .10), (0, -.075, .20))]
for s in (-1, 1): SEG += [((s*.175, .02, -.22), (s*.34, -.02, -.60)), ((s*.34, -.02, -.60), (s*.36, -.05, -1.12))]
NAMES = [f"c{i}" for i in range(N_C)]+["jaw", "upL", "loL", "upR", "loR"]
def sexton(p):
    x, y, z = p; q = (np.abs(x), y, z)
    d = ellipsoid(q, (0, .035, .10), (.078, .092, .125)); d = smin(d, ellipsoid(q, (0, -.005, .185), (.052, .062, .060)), .035)                     # long bald skull, face forward
    d = smax(d, -ellipsoid(q, (.036, .030, .222), (.022, .015, .020)), .020)                                                                            # lids grown shut
    d = smax(d, -ellipsoid(q, (0, -.038, .235), (.034, .046, .075)), .012)                                                                              # the mouth of someone holding a note
    rr = np.hypot(x/.035, (y+.038)/.047); d = np.minimum(d, np.maximum(np.maximum(np.abs(z-.214)-.010, np.abs(rr-.96)*.03-.0045), .0022-np.abs(((np.arctan2(y+.04, x)*.036+10) % .009)-.0045)))
    d = smin(d, capsule(q, (0, .01, .02), (0, .0, -.16), .050, .060), .04)
    d = smin(d, ellipsoid(q, (0, -.012, -.42), (.165, .115, .29)), .07); rib = np.exp(-((z+.45)/.2)**2)*np.clip(np.abs(x)/.05, 0, 1); d = d-.008*np.sin((z+np.abs(x)*.5+y*.3)*140)*rib
    d = smin(d, capsule(q, (0, -.01, -.65), (0, -.01, -1.15), .10, .085), .06); d = smin(d, capsule(q, (0, -.01, -1.15), (0, .0, -2.95), .085, .012), .05)
    for i in range(30): zz = -.12-i*.093; h = .080+.055*np.exp(-((zz+.45)/.25)**2)-.03*np.clip((-zz-1.)/1.9, 0, 1)*2.; d = smin(d, capsule(q, (0, h-.03, zz), (0, h+.022, zz-.022), .013, .005), .012)    # the ridge that breaks the surface
    fin = np.maximum(np.abs(x)-.004, np.maximum(np.abs(y)-(.10-.012*np.sin(z*40))*np.clip((-z-1.5)/.6, 0, 1)*np.clip((z+3.05)/.4, 0, 1), np.maximum(z+1.5, -z-3.05))); d = smin(d, fin, .02)
    d = smin(d, sphere(q, (.17, .02, -.20), .05), .04); d = smin(d, capsule(q, (.175, .02, -.22), (.34, -.02, -.60), .036, .026), .03); d = smin(d, sphere(q, (.34, -.02, -.60), .030), .02); d = smin(d, capsule(q, (.34, -.02, -.60), (.36, -.045, -1.0), .027, .017), .012)
    for i, (dx, dy) in enumerate(((.035, .012), (.008, .0), (-.02, -.002), (-.042, .012))): d = smin(d, capsule(q, (.36+dx*.35, -.045, -1.0), (.37+dx*1.5, -.055+dy, -1.27+.03*abs(i-1.5)), .010, .0045), .010)
    return d+.0022*vnoise(x*55, y*55, z*55, 51)+.0035*vnoise(x*15, y*15, z*15, 52)
def sexton_col(V, N, A):
    n = vnoise(V[:, 0]*12, V[:, 1]*12, V[:, 2]*12, 61)*.5+.5; vein = np.exp(-(vnoise(V[:, 0]*20, V[:, 1]*20, V[:, 2]*9, 63)/.07)**2)[:, None]
    c = np.array((.62, .63, .58))*(1-.30*n[:, None]); c = c*(1-.36*vein*np.array((.6, .75, .45))); c = c*(1-.35*np.clip((V[:, 1:2]-.06)/.08, 0, 1))
    m = (np.hypot(V[:, 0]/.030, (V[:, 1]+.040)/.044) < 1.0) & (V[:, 2] > .13); c = np.where(m[:, None], c*np.array((.28, .08, .08)), c); return np.concatenate([c*(A[:, None]**1.2), np.full((len(V), 1), .84)], 1)
def weights(V):
    D = []
    for a, b in SEG: a, b = np.array(a, float), np.array(b, float); t = np.clip(((V-a)@(b-a))/((b-a)@(b-a)), 0, 1); D.append(np.linalg.norm(V-a-t[:, None]*(b-a), axis=1))
    D = np.stack(D, 1); D[:, 10] = .004+.16*np.clip((V[:, 1]+.052)/.030, 0, 1)+.16*np.clip((.115-V[:, 2])/.06, 0, 1)+9.*(V[:, 2] < .04)
    for i, s in ((11, -1), (12, -1), (13, 1), (14, 1)): out = None; edge = .150+.070*np.clip((-V[:, 2]-.22)/.14, 0, 1); D[:, i] = D[:, i]*.5+.8*np.clip((edge-V[:, 0]*s)/.045, 0, 1)**1.3+9.*(V[:, 0]*s < .05)
    far = (V[:, 2] < -.37) & (np.abs(V[:, 0]) > .205); D[:, :10] = np.where(far[:, None], 9., D[:, :10])      # the hands belong to the arms, not to the flank they rest on
    w = 1/(D+.02)**4; ix = np.argsort(-w, 1)[:, :4]; ww = np.take_along_axis(w, ix, 1); ww[:, 2:] *= .3; return ix, ww/ww.sum(1, keepdims=True)
def hair():
    rng = np.random.default_rng(9); ms = []
    for i in range(54):
        a = rng.uniform(0, 2*np.pi); p = np.array((.070*np.cos(a), .04+.085*np.sin(a)*.95, rng.uniform(-.02, .10))); L = rng.uniform(.35, .95); w = rng.uniform(.004, .010); n = 7; V = []; NN = []; sw = rng.normal(0, .06, 2); u = np.array((np.sin(a), -np.cos(a), 0))
        if p[1] < -.01: continue
        for k in range(n+1): t = k/n; c = p+np.array((sw[0]*t*t+.02*np.sin(t*7+i), sw[1]*t*t*.5, -L*t)); r = w*(1-t*.7); V += [c-u*r, c+u*r]; NN += [(np.cos(a), np.sin(a), .1)]*2
        T = [[2*k, 2*k+1, 2*k+2] for k in range(n)]+[[2*k+1, 2*k+3, 2*k+2] for k in range(n)]; m = M(V, NN, np.tile((.03, .034, .028, .8), (len(V), 1)), T); ms += [m, M(V, -np.array(NN, float), m.c, T)]
    return merge(ms)
if __name__ == "__main__":
    hard(); save("mourner", sdf_mesh(mourner, (-.34, -1.52, -.32), (.34, .16, .34), .0095, 2600, mourner_col, (.012, .035, .08), 1.5))
    s = sdf_mesh(sexton, (-.48, -.16, -3.1), (.48, .20, .30), .0085, 11000, sexton_col, (.015, .04, .09), 1.2); save("sexton", s, weights(s.v)); h = hair(); save("sexton_hair", h, weights(h.v))
    json.dump({"names": NAMES, "heads": [list(map(float, a)) for a, _ in SEG], "tails": [list(map(float, b)) for _, b in SEG]}, open(os.path.join(OUT, "sexton_rig.json"), "w")); print("NAVE PROPS OK")
