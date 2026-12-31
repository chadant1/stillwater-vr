"""Every sound in the game, synthesised. 44.1 kHz mono 16-bit unless noted."""
import numpy as np, wave, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swlib import OUT
SR = 44100; D = os.path.join(OUT, "audio"); os.makedirs(D, exist_ok=True)
R = np.random.default_rng(77)
T = lambda s: np.arange(int(s*SR))/SR
def bp(x, lo, hi, o=2):
    f = np.fft.rfft(x); k = np.fft.rfftfreq(len(x), 1/SR)+1e-3; return np.fft.irfft(f/np.sqrt(1+(lo/k)**(2*o))/np.sqrt(1+(k/hi)**(2*o)), len(x))
def noise(s, lo=20, hi=16000, o=2): n = bp(R.normal(size=int(s*SR)), lo, hi, o); return n/np.abs(n).max()
def lp_env(s, rate, seed=None):
    n = max(int(s*rate)+3, 4); v = R.uniform(0, 1, n); return np.interp(np.arange(int(s*SR))/SR*rate, np.arange(n), v)
def save(n, x, peak=.85, fi=.002, fo=.01, loop=0):
    x = np.asarray(x, float)
    if loop:
        k = int(loop*SR); w = np.sqrt(np.linspace(0, 1, k)); h = x[:k]*w+x[-k:]*w[::-1]; x = np.concatenate([h, x[k:-k]])
    else:
        a, b = int(fi*SR), int(fo*SR); x = x.copy(); x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b)
    x = x/np.abs(x).max()*peak
    with wave.open(os.path.join(D, n+".wav"), "wb") as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x*32767).astype("<i2").tobytes())
def add(b, x, at, g=1.):
    i = int(at*SR); e = min(len(b), i+len(x)); 
    if i < e: b[i:e] += x[:e-i]*g
def bubble(f, d=None, xi=None):
    """A ringing air bubble: the atom of every water sound."""
    d = 0.13/f*f**.5*.42 if d is None else d; xi = R.uniform(0, 3.) if xi is None else xi; t = T(min(d*7, .5)); return np.sin(2*np.pi*f*(t+xi*t*t*1.4))*np.exp(-t/d)*np.minimum(t/.0008, 1)
def bubbles(s, n, lo, hi, env, g=.5):
    b = np.zeros(int(s*SR)); c = np.cumsum(env)+1e-9; c /= c[-1]
    for u in R.uniform(0, 1, n): f = np.exp(R.uniform(np.log(lo), np.log(hi))); add(b, bubble(f), np.searchsorted(c, u)/SR, R.uniform(.15, 1)*(500/f)**.45*g)
    return b
def hump(s, a, p=1.6): t = np.linspace(0, 1, int(s*SR)); return np.where(t < a, (t/a)**p, ((1-t)/(1-a))**p)
def modes(fs, ds, gs, s, bend=0):
    t = T(s); return sum(g*np.sin(2*np.pi*f*t*(1+bend*np.exp(-t*30))+R.uniform(0, 6))*np.exp(-t/d) for f, d, g in zip(fs, ds, gs))
def voice(s, f0, form, breath=.15, jit=.02, rough=0.):
    """Glottal pulse train through formants. f0 / form entries are callables of 0..1 or constants."""
    n = int(s*SR); u = np.linspace(0, 1, n); f = (f0(u) if callable(f0) else np.full(n, f0))*(1+jit*(lp_env(s, 14)-.5)*2)*(1+rough*(lp_env(s, 60)-.5)*2)
    ph = np.cumsum(f)/SR; g = (1-(ph % 1))**3-.25; g = g*(1-rough*.7*(np.floor(ph) % 2))+breath*R.normal(size=n); out = np.zeros(n); B = 1024; w = np.hanning(B*2)
    k = np.fft.rfftfreq(B*2, 1/SR); pad = np.concatenate([np.zeros(B), g, np.zeros(B*2)]); o = np.zeros(len(pad))
    for i in range(0, len(pad)-2*B, B):
        q = min(max((i-B/2)/n, 0), 1); H = sum(a/(1+((k-(c(q) if callable(c) else c))/bw)**2) for c, bw, a in form)+.004; o[i:i+2*B] += np.fft.irfft(np.fft.rfft(pad[i:i+2*B]*w)*H)
    return o[B:B+n]

# ---------------------------------------------------------------------- water
def g_water():
    for i in range(6):
        b = np.zeros(int(1.2*SR)); f = R.uniform(900, 2300); add(b, bubble(f, .018, 2.5), .012); add(b, noise(.01, 2000, 9000)*np.exp(-T(.01)*600), 0, .25); add(b, bubble(f*.52, .03, 1.), .03, .35); save(f"drip_{i}", b, .7)
    for i in range(6):
        s = R.uniform(.9, 1.2); e = hump(s, .4); save(f"wade_slow_{i}", bubbles(s, 70, 180, 1100, e, .5)+noise(s, 90, 700)*e*.30+noise(s, 700, 2600)*e**2*.05, .7, .03, .1)
    for i in range(6):
        s = R.uniform(.55, .75); e = hump(s, .22, 1.3); save(f"wade_fast_{i}", bubbles(s, 170, 220, 2800, e, .5)+noise(s, 160, 1900)*e*.9+noise(s, 2000, 9000)*e**2*.35, .8, .01, .08)
    for i in range(5):
        s = R.uniform(1.0, 1.4); e = hump(s, .35); save(f"heavy_wade_{i}", bubbles(s, 90, 60, 520, e, .9)+noise(s, 35, 330)*e*1.1+noise(s, 400, 1500)*e**2*.10, .9, .03, .15)
    for i in range(3):
        s = 1.8; e = np.exp(-T(s)*3.2)*np.minimum(T(s)/.006, 1); save(f"splash_{i}", noise(s, 120, 7000)*e+bubbles(s, 260, 150, 2600, np.exp(-T(s)*2.4), .6)+modes([62], [.12], [1.6], s), .95)
    for i in range(3):
        b = np.zeros(int(.9*SR)); add(b, bubble(R.uniform(330, 470), .05, 3.4), .02, 1); add(b, noise(.05, 900, 7000)*np.exp(-T(.05)*90), 0, .45); add(b, bubbles(.5, 16, 700, 2200, np.exp(-T(.5)*8), .3), .06); save(f"plop_{i}", b, .8)
def g_water2():
    s = 14.; n = noise(s, 45, 9000, 1); slow = .75+.25*lp_env(s, 2.2); save("surge_loop", n*slow+noise(s, 25, 160)*.9+bubbles(s, 2600, 160, 1800, np.ones(int(s*SR)), .22), .92, loop=1.5)
    s = 10.; save("drain_loop", noise(s, 60, 2600, 1)*(.6+.4*lp_env(s, 5))+bubbles(s, 1500, 70, 700, np.ones(int(s*SR)), .4), .85, loop=1.)
    s = 8.; save("underwater_loop", noise(s, 20, 170, 2)+bubbles(s, 60, 90, 330, np.ones(int(s*SR)), .7), .8, loop=1.)
    s = 3.2; t = T(s); save("surge_rumble", noise(s, 16, 85, 2)*np.minimum(t/2.6, 1)**1.8+.16*noise(s, 300, 1500)*np.clip((t-1.6)/1.6, 0, 1)**2, .9, .05, .4)
    s = 5.; t = T(s); save("thunder", noise(s, 18, 130, 2)*np.exp(-t*.9)*(.35+.65*lp_env(s, 9))+noise(s, 100, 1400)*np.exp(-t*7)*.5, .95, .01, .6)
# ---------------------------------------------------------------------- stone, bone, metal
def clack(base, n, d, s=.5):
    fs = base*np.array([1, 1.58, 2.31, 3.12, 4.4])[:n]*R.uniform(.96, 1.04, n); x = modes(fs, d*np.linspace(1, .35, n), np.linspace(1, .4, n), s); add(x, noise(.012, 1500, 12000)*np.exp(-T(.012)*400), 0, .7); return x
def g_hard():
    for i in range(4):
        b = np.zeros(int(.9*SR)); add(b, clack(R.uniform(1100, 1700), 5, .018), 0); add(b, clack(R.uniform(1300, 1900), 5, .014), R.uniform(.09, .15), .4); add(b, clack(1500, 4, .012), R.uniform(.2, .26), .18); save(f"stone_clack_{i}", b)
    for i in range(4):
        s = 1.7; b = np.zeros(int(s*SR))
        for k in range(R.integers(8, 14)): add(b, clack(R.uniform(420, 1500), 4, R.uniform(.02, .045)), 1.1*R.uniform(0, 1)**1.7, R.uniform(.25, 1))
        add(b, bubbles(1., 40, 300, 1500, hump(1., .3), .35), .45); save(f"bone_clatter_{i}", b)
    for i in range(3): save(f"debris_knock_{i}", clack(R.uniform(260, 420), 5, .045, .6))
    for i in range(3):
        s = .22; e = hump(s, .7, 1.); x = noise(s, 1800, 7000)*e*.35*(1+np.sin(2*np.pi*95*T(s))); b = np.concatenate([x, np.zeros(int(.3*SR))]); add(b, modes([2380, 3710, 5290, 7060], [.05, .04, .03, .02], [1, .7, .5, .3], .3), .19, .8); save(f"shutter_{i}", b, .7)
    s = 1.6; save("lantern_douse", noise(s, 1600, 9000)*np.exp(-T(s)*3)*(.6+.4*lp_env(s, 40))+bubbles(s, 40, 400, 1500, np.exp(-T(s)*3), .4), .9)
    s = 6.; h = noise(s, 2400, 7500, 1)*.12*(.8+.2*lp_env(s, 8))
    for k in range(16): add(h, noise(.006, 1500, 9000)*np.exp(-T(.006)*700), R.uniform(0, s-.1), R.uniform(.1, .6))
    save("lantern_hiss", h, .5, loop=.6)
    b = np.zeros(int(.35*SR)); add(b, noise(.03, 2500, 9000)*np.exp(-T(.03)*120), 0); add(b, clack(3100, 3, .008, .1), .01, .4); save("lantern_strike", b, .7)
    b = np.zeros(int(.12*SR)); add(b, clack(3400, 3, .006, .1), 0); save("reel_tick", b, .5)
    for i in range(4):                                                              # stick-slip iron: the sluice wheel
        s = R.uniform(1.2, 1.8); u = np.linspace(0, 1, int(s*SR)); f = R.uniform(320, 470)*(1+.35*u-.2*u*u+.05*np.sin(u*R.uniform(20, 40))); ph = 2*np.pi*np.cumsum(f)/SR
        x = sum(np.sin(k*ph+R.uniform(0, 6))/k**.75*(1+.5*np.sin(2*np.pi*(23+4*k)*T(s)[:len(u)])) for k in range(1, 13)); x = np.tanh(x*1.4)*(.4+.6*lp_env(s, 26)); save(f"valve_squeal_{i}", bp(x+.5*noise(s, 80, 380)[:len(x)], 90, 6500)*hump(s, .2, .7)[:len(x)], .85, .02, .15)
    s = .9; save("valve_clunk", modes([84, 131, 212, 377, 560], [.16, .2, .15, .1, .07], [1, .8, .7, .5, .3], s)+.3*np.concatenate([noise(.03, 300, 5000), np.zeros(int(s*SR)-int(.03*SR))]))
    s = 6.5; t = T(s); g = noise(s, 28, 260, 1)*(.3+.7*lp_env(s, 17)); g += .35*bp(np.sign(np.sin(2*np.pi*np.cumsum(17+6*lp_env(s, 3))/SR))*R.normal(size=len(t)), 200, 2400); b = g/np.abs(g).max()*np.minimum(t/.2, 1)*(t < 5.7); add(b, modes([41, 66, 97, 160], [.4, .35, .3, .15], [1.6, 1, .8, .5], .8), 5.7); save("gate_grind", b, .95)
    s = 2.6; save("marker_chime", modes([523, 1046.5, 1411, 2093, 2790], [1., .8, .5, .4, .25], [1, .5, .35, .25, .12], s)+.2*np.concatenate([noise(.01, 2000, 8000), np.zeros(int(s*SR)-441)]), .6)
# ---------------------------------------------------------------------- the Dredged
def g_creature():
    s = 9.; e = np.clip(np.sin(2*np.pi*T(s)/4.5), 0, 1)**1.4+.55*np.clip(np.sin(2*np.pi*T(s)/4.5+np.pi), 0, 1)**2
    b = voice(s, 52, [(330, 90, 1), (870, 120, .5), (2300, 300, .2)], 1.3, .1, .5)*e+bubbles(s, 160, 110, 420, e+.03, .10)*np.abs(voice(s, 52, [(330, 90, 1)], 1.)).max(); save("dredged_breath", b, .8, loop=.4)
    for i in range(5):                                                              # throat clicks: it is sounding the room
        b = np.zeros(int(1.2*SR)); n = R.integers(5, 13); t0 = 0
        for k in range(n): add(b, modes([R.uniform(850, 1150), 1900, 2750], [.007, .005, .004], [1, .7, .4], .06), t0, .5+.5*k/n); t0 += R.uniform(.030, .036)*(1+1.6*(1-k/n)**2)
        save(f"dredged_click_{i}", b, .8)
    for i in range(4):
        s = R.uniform(2.4, 3.6); a = R.uniform(66, 92); save(f"dredged_moan_{i}", voice(s, lambda u: a*(1+.5*np.sin(np.pi*u)**2-.25*u), [(lambda q: 300+260*np.sin(np.pi*q), 70, 1), (lambda q: 720+330*q, 90, .7), (2450, 200, .22)], .35, .05, .45)*hump(s, .35, .8), .9, .05, .3)
    for i in range(2):
        s = 1.7; x = voice(s, lambda u: 300+640*np.minimum(u*5, 1)*(1-.45*u), [(820, 160, 1), (1500, 200, .9), (3100, 300, .8)], .7, .09, .6)+.8*voice(s, lambda u: 95+40*u, [(420, 100, 1), (1000, 150, .6)], .6, .1, .8); save(f"dredged_shriek_{i}", np.tanh(x/np.abs(x).max()*3.2)*hump(s, .06, .7), .98, .004, .2)
    s = 1.1; b = np.zeros(int(s*SR)); add(b, modes([44, 61], [.09, .06], [1, .5], .4), 0); add(b, modes([50, 72], [.07, .05], [.7, .4], .4), .27); save("heartbeat", b, .9)
    s = 4.; t = T(s); st = sum(np.sin(2*np.pi*f*t*(1+.012*t)+R.uniform(0, 6)) for f in (61, 64.7, 92, 97.5, 185, 196, 415, 440, 466)); save("sting", (np.tanh(st*.35)+noise(s, 200, 3000)*.25)*np.exp(-t*1.15), .9, .004, .5)
    s = 1.0; save("grab", noise(s, 40, 900)*np.exp(-T(s)*5)+modes([48, 75, 110], [.15, .12, .1], [1.2, .8, .5], s)+bubbles(s, 160, 120, 900, np.exp(-T(s)*3), .6), .95)
def g_amb():
    s = 32.; t = T(s); d = sum(a*np.sin(2*np.pi*f*t+2.5*np.sin(2*np.pi*r*t+p)) for f, a, r, p in ((36.7, 1, .05, 0), (55, .6, .07, 1), (58.3, .42, .043, 2), (82.4, .18, .09, 3), (110.6, .10, .031, 4)))
    air = noise(s, 90, 520, 1)*(.25+.6*lp_env(s, .35))+noise(s, 500, 1500, 2)*.05*lp_env(s, .6)
    save("amb_drone", d/np.abs(d).max()*.65+air*.45, .7, loop=3.)
    s = 16.; b = bubbles(s, 260, 700, 3200, np.ones(int(s*SR)), .2)+noise(s, 700, 5200, 1)*.10; save("rain_trickle", b, .6, loop=1.)
def g_warn():                                                                       # easier mode: it shakes its bones as it comes near
    for i in range(3):
        b = np.zeros(int(1.1*SR))
        for q in range(3):                                                          # three shakes, so it is never mistaken for its clicking
            t0 = q*.28; e = t0+.17
            while t0 < e: add(b, modes([R.uniform(1900, 2700), R.uniform(3400, 4300), 5900], [.009, .006, .004], [1, .8, .5], .06), t0, R.uniform(.55, 1)); add(b, clack(R.uniform(620, 900), 4, .012, .06), t0, .35); t0 += R.uniform(.013, .021)
        save(f"dredged_rattle_{i}", b, .85)
    s = 2.4; save("dredged_ebb", noise(s, 220, 1500, 1)*hump(s, .22, 1.3)+.35*voice(s, lambda u: 70-22*u, [(330, 90, 1), (800, 140, .5)], 1., .06, .4)*hump(s, .3, 1.), .75, .05, .4)
def g_nave():
    s = 9.8; t = T(s); u = t/s; sag = 1-.05*np.exp(-t*2.2)-.09*np.clip((t-7.4)/2.4, 0, 1)**2; env = np.clip(t/1.1, 0, 1)**1.5*np.clip((s-t)/2.4, 0, 1)**1.3; b = np.zeros(len(t))   # the organ, still breathing
    for f, a in ((41.2, 1.), (55, .9), (82.6, .7), (110.4, .8), (130.4, .62), (164.1, .55), (174.9, .38), (220.9, .40), (262.8, .3), (349.6, .22), (524.8, .10)):
        d = 1+R.normal(0, .003); ph = 2*np.pi*np.cumsum(f*d*sag*(1+.0025*np.sin(2*np.pi*R.uniform(3, 6)*t)))/SR; w = .75+.25*lp_env(s, R.uniform(2, 7)); b += a*w*sum(np.sin(k*ph+R.uniform(0, 6))/k**1.25 for k in range(1, 9))
    save("organ_chord", np.tanh((b/np.abs(b).max()+noise(s, 300, 4200, 1)*.16*(.6+.4*lp_env(s, 9)))*1.5)*env, .95, .02, .3)
    s = 3.3; t = T(s); x = noise(s, 160, 2400, 1)*(t/s)**1.6*.8+.25*bp(np.sign(np.sin(2*np.pi*np.cumsum(9+7*lp_env(s, 3))/SR))*R.normal(size=len(t)), 260, 1500)*(t/s); add(x, voice(2.6, lambda q: 46+16*q, [(300, 90, 1), (700, 140, .4)], .8, .05, .5), .6, .35); save("organ_breath", x*np.clip((s-t)/.12, 0, 1), .8, .05, .05)
    s = 8.; f0 = 87.; b = modes([f0*k for k in (.5, 1, 1.19, 1.5, 2.01, 2.52, 2.66, 3.01, 4.03, 5.4)], [3.2, 2.2, 1.9, 1.3, 1.1, .7, .6, .5, .35, .2], [.9, 1, .8, .5, .85, .4, .3, .35, .25, .2], s)+.4*np.concatenate([noise(.02, 500, 6000), np.zeros(int(s*SR)-int(.02*SR))]); save("bell_toll", b*(1+.18*np.sin(2*np.pi*1.7*T(s))), .95, .001, .6)
    for i in range(3): s = R.uniform(.7, 1.1); save(f"rope_creak_{i}", bp(np.sign(np.sin(2*np.pi*np.cumsum(R.uniform(26, 38)*(1+.6*lp_env(s, 5)))/SR))*(.4+.6*lp_env(s, 30)), 240, 2600)*hump(s, .4, .9), .6, .02, .1)
    s = 9.; save("under_loop", noise(s, 45, 240, 1)*(.45+.55*lp_env(s, 1.3))+bubbles(s, 90, 130, 520, np.ones(int(s*SR)), .12)+.25*noise(s, 300, 900, 1)*lp_env(s, 2)**2, .7, loop=1.)          # something long, displacing water
    for i in range(3): s = 1.3; b = noise(s, 90, 900, 1)*hump(s, .35, 1.4)*(.6+.4*lp_env(s, 24)); add(b, modes([58, 83], [.10, .07], [1, .6], .5), .12, .7); add(b, bubbles(.7, 24, 200, 900, hump(.7, .3), .3), .4, .5); save(f"brush_{i}", b, .85, .03, .15)
    s = 13.; b = sum(a*voice(s, (lambda q, f=f, v=v, p=p: f*(1+.006*np.sin(2*np.pi*(v*q*s+p)))), [(260, 70, 1), (1050, 150, .10), (2300, 260, .03)], .10, .012, 0)*(.6+.4*lp_env(s, .5)) for f, a, v, p in ((98, 1, 4.6, 0), (110, .8, 5.1, .3), (130.8, .7, 4.3, .6), (146.6, .45, 5.4, .1), (197, .5, 4.9, .8), (233.4, .22, 5.2, .5))); save("choir_hum", b, .6, loop=1.6)
    for i in range(3): s = .45; save(f"candle_out_{i}", noise(s, 1800, 9000)*np.exp(-T(s)*11)+.3*noise(s, 300, 1500)*np.exp(-T(s)*20), .6)
    s = 2.6; x = sum(voice(s, (lambda q, f=f: f*(1+.25*np.minimum(q*4, 1)-.30*q)), [(700, 140, 1), (1150, 180, .8), (2700, 300, .4)], .4, .06, .5) for f in (147, 220, 233, 311)); b = np.tanh(x/np.abs(x).max()*2.6)*hump(s, .1, .8); add(b, noise(1.2, 100, 5000)*np.exp(-T(1.2)*3), 0, .7); save("sexton_cry", b, .98, .004, .3)
G = dict(nave=g_nave, warn=g_warn, water=g_water, water2=g_water2, hard=g_hard, creature=g_creature, amb=g_amb)
for k in [a for a in sys.argv if a in G]: R = np.random.default_rng(sum(map(ord, k))); G[k](); print("audio", k)
