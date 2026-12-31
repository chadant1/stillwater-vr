using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Blind. Hunts by sound, moved water and warmth. It goes where it last heard you, never where you are.
    public class Dredged : Threat
    {
        public enum S { Patrol, Investigate, Listen, Hunt, Grab, Jammed, Dormant }
        public static Dredged I;
        public Transform[] bones; public Vector3[] heads, tails; public Transform model; public Renderer[] skins;
        public bool sleeper;
        public S state = S.Patrol; public float alert, floorAlert; public float speedMul = 1; public Vector3 lastHeard;
        public override Vector3 HeadPos => bones[4].position; public bool chase; public override bool Warns => !chase && state != S.Grab && state != S.Jammed && state != S.Dormant;
        readonly List<Vector3> path = new List<Vector3>(); readonly Queue<Vector3> script = new Queue<Vector3>(); int pi; Vector3 goal; float repath, timer, clickT, stepT, moanT, pauseT, mimicT = -1, grabT; AudioClip mimic; Vector3 vel; float yaw;
        AudioSource breath; public string Trace = ""; public System.Action<string> Hunts; float ph, sink, sinkT, lean, look, jaw, jawT, twitch, twitchT; Vector3 lookAt; readonly Vector3[] hand = new Vector3[2]; float reach; public float Closest = 99; float shiver, rise;

        void Awake() { if (!sleeper) { I = this; Now = this; } for (int i = 0; i < 2; i++) hand[i] = transform.position; yaw = transform.eulerAngles.y; }
        void OnEnable() { if (!sleeper) NoiseBus.Heard += Hear; } void OnDisable() { NoiseBus.Heard -= Hear; }
        void Start()
        {
            if (sleeper) return; breath = Sfx.I.Loop("dredged_breath", bones[4], Vector3.zero, .55f, 1.1f); var f = breath.gameObject.AddComponent<AudioReverbFilter>(); f.reverbPreset = AudioReverbPreset.User; rev = f; clickT = 4; moanT = 7;
        }
        AudioReverbFilter rev;

        public void Warp(Vector3 p, float y) { transform.position = p; yaw = y; path.Clear(); script.Clear(); state = S.Patrol; alert = 0; vel = Vector3.zero; chase = false; calm = 0; grabT = 0; pauseT = 1; timer = 0; mimicT = -1; for (int i = 0; i < 2; i++) hand[i] = p; }
        public void Send(params Vector3[] pts) { script.Clear(); foreach (var p in pts) script.Enqueue(p); path.Clear(); pauseT = 0; if (state == S.Listen || state == S.Investigate) state = S.Patrol; }
        public bool Scripted => script.Count > 0;
        public void ListenHere(Vector3 p, float t) { lastHeard = p; lookAt = p; EnterListen(t); }
        public void Startle(Vector3 p, float t = 2.2f) { if (state != S.Patrol) return; pauseT = t; lookAt = p; twitchT = 0; if (Random.value < .6f) Click(); }
        public override void Mimic(AudioClip c, float delay) { mimic = c; mimicT = delay; }

        void Hear(Vector3 p, float loud, bool player)
        {
            if (!isActiveAndEnabled || state == S.Grab || state == S.Jammed || state == S.Dormant) return; float k = NoiseBus.Perceived(p, transform.position, loud); if (k < .045f) return;
            float d = Vector3.Distance(p, transform.position); Vector2 er = Random.insideUnitCircle * Mathf.Min(d * .12f, 1.6f) * (1 - Mathf.Clamp01(k)); lastHeard = p + new Vector3(er.x, 0, er.y); lookAt = lastHeard; alert = Mathf.Clamp01(alert + k * 1.05f); twitchT = 0; repath = 0; if (k > .35f) calm = 0; Why = $"noise {loud:0.00} at {d:0.0} m, {(player ? "player" : "world")}";
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0 || !LevelMap.I) return; if (sleeper) { Sleep(dt); return; } var P = PlayerRig.I; if (!P) return;
            Vector3 me = transform.position, pl = P.HeadPos; Vector3 dv = pl - me; dv.y = 0; float dist = dv.magnitude; Closest = Mathf.Min(Closest, dist);
            if (state != S.Grab && state != S.Jammed && state != S.Dormant)
            {
                // continuous hearing: your wading, your hands, your breath
                float k = NoiseBus.Perceived(P.Feet, me, P.Emission); if (k > .05f) { alert = Mathf.Clamp01(alert + (k - .04f) * dt * 1.5f); if (k > .07f) { lastHeard = P.Feet; lookAt = pl; Why = $"wading {P.Emission:0.00} at {dist:0.0} m"; } }
                // warmth: an open lantern on that skin
                float heat = Lantern.I ? Lantern.I.Heat : 0, hd = Lantern.I ? Vector3.Distance(Lantern.I.Flame, HeadPos) : 99; if (heat > .1f && hd < 2.4f && LevelMap.I.Sight(me, pl)) { alert = Mathf.Clamp01(alert + heat * (1 - hd / 2.4f) * dt * 1.1f + dt * .10f); lastHeard = P.Feet; lookAt = pl; Why = $"heat {heat:0.00} at {hd:0.0} m"; }
                if (k < .05f) alert = Mathf.MoveTowards(alert, floorAlert, dt * (state == S.Hunt ? .05f : .075f));
                calm -= dt; if (calm > 0 && !chase) alert = Mathf.Min(alert, .66f);      // it has just missed you and is unsure: a moment to stand still or back off
                if (dist < (P.OnLedge ? .62f : .56f) && (!P.OnLedge || P.Emission > .06f || alert > .55f) && !P.frozen) { BeginGrab(); }
                else if (dist < 1.35f && alert > .76f && (P.Emission > .05f || heat > .3f && hd < 1.5f) && !P.frozen) BeginGrab();
                if (dist < 2.6f) P.RumbleBoth(Mathf.Clamp01((2.6f - dist) / 2.6f) * (.05f + .28f * Mathf.Clamp01(Speed)) * (.5f + .5f * Mathf.Sin(Time.time * 7)));
            }
            float want = 0; sinkT = 0; jawT = .1f; reach = 0;
            switch (state)
            {
                case S.Patrol:
                    if (chase) { state = S.Hunt; break; }
                    if (alert > .72f) { EnterHunt(); break; } if (alert > .30f && script.Count == 0 || alert > .5f) { state = S.Investigate; script.Clear(); path.Clear(); Click(); break; }
                    if (pauseT > 0) { pauseT -= dt; break; }
                    if (path.Count == 0) { goal = script.Count > 0 ? script.Dequeue() : Director.I.NextWaypoint(me); if (!PathGrid.Find(me, goal, .36f, path) && path.Count < 2) { path.Clear(); pauseT = 1; } pi = 0; }
                    want = .62f; if (Follow(ref want, dt, dist < 1.3f)) { path.Clear(); pauseT = script.Count > 0 ? .3f : Random.Range(1.5f, 4f); lookAt = me + Random.onUnitSphere * 4; } break;
                case S.Investigate:
                    if (alert > .76f) { EnterHunt(); break; } repath -= dt; if (repath <= 0) { repath = .7f; PathGrid.Find(me, lastHeard, .36f, path); pi = 0; } want = 1.0f; sinkT = .25f;
                    if (Follow(ref want, dt, false) || Flat(me, lastHeard) < 1.0f) EnterListen(Random.Range(4f, 6.5f)); break;
                case S.Listen:
                    timer -= dt; lookAt = Vector3.Lerp(lookAt, lastHeard + Vector3.up, dt); if (dist < 2.6f) lookAt = Vector3.Lerp(lookAt, pl, dt * 1.6f); clickT -= dt * 2; if (alert > .76f) { EnterHunt(); break; } if (timer <= 0) { state = S.Patrol; path.Clear(); alert = Mathf.Min(alert, .22f); pauseT = .5f; } break;
                case S.Hunt:
                    repath -= dt; if (chase) lastHeard = P.Feet; if (repath <= 0) { repath = .35f; PathGrid.Find(me, lastHeard, .34f, path); pi = 0; } want = chase ? Mathf.Lerp(1.45f, 2.6f, Mathf.InverseLerp(2.2f, 9f, dist)) : 2.0f; sinkT = dist > 2.6f && !chase ? 1 : .15f; jawT = .7f; reach = Mathf.Clamp01((3.2f - dist) / 2);
                    bool end = Follow(ref want, dt, false); if (chase) { if (me.x > 14.4f && end && dist > .9f) { state = S.Jammed; Shriek(); Director.I.Jammed(); } } else if (end || Flat(me, lastHeard) < .7f) { alert = .42f; calm = 3.5f; EnterListen(Random.Range(5f, 8f)); } break;
                case S.Grab: Grabbing(P, dt); want = 0; break;
                case S.Jammed: reach = 1; jawT = 1; lookAt = pl; shiver = 1; stepT -= dt; if (stepT <= 0) { stepT = Random.Range(.35f, 1.1f); Sfx.I.Play(Random.value < .3f ? "dredged_moan" : "bone_clatter", HeadPos, .55f, .8f); } break;
                case S.Dormant: sinkT = 1.6f; break;
            }
            Speed = Mathf.Lerp(Speed, want * speedMul, dt * 3); Move(dt, dist, P); Voice(dt, dist); Animate(dt, P); 
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        float calm; public string Why = ""; float moanAt; void EnterHunt() { state = S.Hunt; script.Clear(); path.Clear(); repath = 0; if (Time.time > moanAt) { moanAt = Time.time + 5; Sfx.I.Play("dredged_moan", HeadPos, .9f, 1.25f); } Trace += "H"; Hunts?.Invoke(Why); Director.I.Hunted(); }
        void EnterListen(float t) { state = S.Listen; timer = t; path.Clear(); Speed = 0; Click(); Trace += "L"; }
        void Click() { clickT = Random.Range(2.5f, 6f); Sfx.I.Play("dredged_click", HeadPos, .8f, Random.Range(.85f, 1.1f)); }
        void Shriek() => Sfx.I.Play("dredged_shriek", HeadPos, 1, Random.Range(.85f, 1f), 2.4f);

        bool Follow(ref float want, float dt, bool skirt)
        {
            while (pi < path.Count && Flat(path[pi], transform.position) < .32f) pi++; if (pi >= path.Count) return true; Vector3 d = path[pi] - transform.position; d.y = 0; d.Normalize();
            if (skirt) { Vector3 a = transform.position - PlayerRig.I.HeadPos; a.y = 0; float m = a.magnitude; d = (d + a / Mathf.Max(m, .1f) * Mathf.Clamp01((1.15f - m) * 2.2f)).normalized; }   // drawn close, not walking through you
            float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * (state == S.Hunt ? 260 : 95)); want *= Mathf.Clamp01(1.25f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 90f); vel = Vector3.Lerp(vel, d, dt * 5); return false;
        }
        void Move(float dt, float dist, PlayerRig P)
        {
            if (state == S.Grab) return; var L = LevelMap.I; Vector3 p = transform.position; { float surge = state == S.Hunt ? .8f + .4f * Mathf.Abs(Mathf.Sin(ph * Mathf.PI)) : Mathf.Max(.12f, Mathf.Pow(Mathf.Abs(Mathf.Sin(ph * Mathf.PI)), .8f) * 1.5f); p += vel * (Speed * surge * dt); p = L.Resolve(p, .30f); }
            sink = Mathf.MoveTowards(sink, sinkT, dt * 1.1f); float depth = L.Depth(p), fl = L.Floor(p); float shallow = Mathf.Clamp01(1 - (depth - .15f) / .55f); lean = Mathf.Lerp(lean, shallow * 52 + (state == S.Hunt ? 14 : 0), dt * 3); rise = Mathf.MoveTowards(rise, state == S.Listen && dist < 2.4f ? Mathf.Clamp(P.HeadPos.y - 1.0f - L.waterY, 0, .66f) : depth > .4f && state != S.Hunt ? .10f : 0, dt * (state == S.Listen ? .30f : .45f));      // it stands up, slowly, until its face is level with yours
            float baseY = rise + Mathf.Max(L.waterY - .06f - Mathf.Min(sink, depth * 1.25f) * .82f, fl + .30f - .3f * sink); p.y = Mathf.Lerp(transform.position.y, baseY, dt * 5); transform.position = p; transform.rotation = Quaternion.Euler(0, yaw, 0);
            ph += dt * (.35f + Speed * .62f) * (Speed > .05f ? 1 : 0); stepT -= dt * 0;
            if (Speed > .06f && depth > .05f)
            {
                Vector3 f = transform.forward, s = L.Surface(p); WaterSim.I.Drop(s + f * .3f, .28f, .0085f * Speed); WaterSim.I.Drop(s - f * .25f, .30f, -.0080f * Speed); int st = Mathf.FloorToInt(ph); if (st != stepN) { stepN = st; Vector3 hp = s + f * .45f + transform.right * (st % 2 == 0 ? .35f : -.35f); Sfx.I.Play("heavy_wade", hp, Mathf.Clamp01(.45f + Speed * .3f) * (sink > .7f ? .45f : 1), Speed > 1.3f ? 1.15f : .85f, 2f); WaterSim.I.Splash(hp, .3f, .035f + .02f * Speed); if (sink < .7f) Fx.Spray(hp, 6, .8f); }
            }
        }
        int stepN;
        void Voice(float dt, float dist)
        {
            clickT -= dt; if (clickT <= 0 && state != S.Grab && sink < .8f) Click(); moanT -= dt; if (moanT <= 0) { moanT = Random.Range(14f, 28f); if (state == S.Patrol) Sfx.I.Play("dredged_moan", HeadPos, .5f, Random.Range(.75f, .95f)); }
            if (mimicT > 0 && (state == S.Listen || state == S.Patrol && dist > 4)) { mimicT -= dt; if (mimicT <= 0 && mimic) { Sfx.I.PlayClip(mimic, HeadPos, 1.3f, .80f, 2f); jaw = 1; Trace += "M"; } }
            breath.GetComponent<Binaural>().gain = Mathf.Lerp(.55f, .05f, sink); breath.pitch = state == S.Hunt ? 1.45f : state == S.Listen ? .7f : 1; Sfx.RoomOf(LevelMap.I.ZoneOf(transform.position), out float d, out float l); rev.decayTime = d; rev.room = l; rev.dryLevel = 0; rev.reverbLevel = -200; rev.decayHFRatio = .5f; rev.roomHF = -1200;
        }

        void BeginGrab() { if (state == S.Grab) return; state = S.Grab; grabT = 0; PlayerRig.I.frozen = true; Shriek(); Sfx.I.Play("grab", PlayerRig.I.HeadPos, 1); Trace += "G"; Director.I.Taken(); }
        void Grabbing(PlayerRig P, float dt)
        {
            grabT += dt; Vector3 f = P.HeadFwd; f.y = 0; f.Normalize(); Vector3 t = P.HeadPos + f * Mathf.Lerp(1.0f, .58f, Mathf.Clamp01(grabT * 2.2f)); t.y = P.HeadPos.y - .93f + Mathf.Clamp01(grabT * 3) * .04f - (grabT > 1.5f ? (grabT - 1.5f) * .5f : 0); transform.position = Vector3.Lerp(transform.position, t, 1 - Mathf.Exp(-dt * 14)); Vector3 b = P.HeadPos - transform.position; yaw = Mathf.Atan2(b.x, b.z) * Mathf.Rad2Deg; transform.rotation = Quaternion.Euler(0, yaw, 0); sink = 0; lean = Mathf.Lerp(lean, 6, dt * 8); lookAt = P.HeadPos; jawT = 1; reach = 1; shiver = 1; P.RumbleBoth(1); WaterSim.I.Splash(LevelMap.I.Surface(transform.position), .5f, Random.Range(-.03f, .03f));
        }

        // ------------------------------------------------------------ body
        void Aim(int b, Vector3 bind, Vector3 dir) { Quaternion r = transform.rotation; bones[b].rotation = Quaternion.FromToRotation(r * bind, dir) * r; }
        void Animate(float dt, PlayerRig P)
        {
            Quaternion R = transform.rotation; float t = Time.time, listen = state == S.Listen ? 1 : 0; shiver = Mathf.MoveTowards(shiver, 0, dt * 2);
            float sway = Mathf.Sin(ph * Mathf.PI) * 9 * Mathf.Clamp01(Speed), sh = (Mathf.PerlinNoise(t * 23, 1) - .5f) * 16 * shiver; bones[0].position = transform.position; bones[0].rotation = R * Quaternion.Euler(lean * .75f, sway * .4f, -sway * .5f);
            bones[1].localRotation = Quaternion.Euler(lean * .15f + 6 * listen + Mathf.Sin(t * 1.4f) * 1.5f, sway * .5f, sway * .4f + sh * .3f); bones[2].localRotation = Quaternion.Euler(-lean * .25f + 5 * listen + Mathf.Sin(t * 1.4f + .6f) * 2.2f, sway * .6f, sway * .5f); bones[3].localRotation = Quaternion.Euler(-lean * .45f, 0, sh * .5f);
            // the head moves like a bird's: stillness, then a snap
            twitchT -= dt; if (twitchT <= 0) { twitchT = Random.Range(.25f, state == S.Listen ? 1.1f : 2.6f); twitch = Random.Range(-32f, 32f); }
            Vector3 to = lookAt - HeadPos; if (to.sqrMagnitude < .05f || state == S.Patrol && pauseT <= 0) to = transform.forward * 3 + Vector3.down * .4f; Vector3 loc = Quaternion.Inverse(R) * to.normalized; float hy = Mathf.Clamp(Mathf.Atan2(loc.x, loc.z) * Mathf.Rad2Deg, -95, 95), hx = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(loc.y, -1, 1)) * Mathf.Rad2Deg, -40, 45); Quaternion ht = R * Quaternion.Euler(hx, hy, twitch * (state == S.Grab ? .3f : 1) + sh); headR = Quaternion.Slerp(headR, ht, 1 - Mathf.Exp(-dt * 13)); bones[4].rotation = headR;
            jaw = Mathf.Lerp(jaw, jawT, dt * 7); bones[5].localRotation = Quaternion.Euler(jaw * 38 + Mathf.Sin(t * 2.1f) * 2, 0, sh * .3f);
            for (int i = 0; i < 2; i++) Arm(i, dt, listen, P);
        }
        Quaternion headR = Quaternion.identity;
        void Arm(int i, float dt, float listen, PlayerRig P)
        {
            float sd = i == 0 ? -1 : 1; int u = i == 0 ? 6 : 10; Vector3 r = transform.right * sd, f = transform.forward; Vector3 S0 = bones[u].position; float a = Mathf.Repeat(ph * .5f + (i == 0 ? 0 : .5f), 1), y = LevelMap.I.waterY; Vector3 surf = LevelMap.I.Surface(transform.position); surf.y = Mathf.Max(y, LevelMap.I.Floor(transform.position) + .02f);
            Vector3 tgt; if (a < .5f) { float k = a * 2; tgt = surf + f * Mathf.Lerp(.05f, .78f, k) + r * (.42f - .06f * k) + Vector3.up * (.05f + .26f * Mathf.Sin(k * Mathf.PI)); } else { float k = a * 2 - 1; tgt = surf + f * Mathf.Lerp(.78f, .05f, k) + r * .40f - Vector3.up * .06f * Mathf.Sin(k * Mathf.PI); }
            if (Speed < .08f) tgt = Vector3.Lerp(surf + f * .28f + r * .46f + Vector3.up * .05f, surf + f * .42f + r * .50f + Vector3.up * .035f, listen);          // palms flat on the water
            if (reach > 0) { Vector3 g = state == S.Grab ? P.HeadPos + r * .24f + f * .02f + Vector3.down * .10f : Vector3.MoveTowards(S0, P.HeadPos + Vector3.down * .35f, .85f) + r * .12f + Random.insideUnitSphere * .03f; tgt = Vector3.Lerp(tgt, g, reach); }
            hand[i] = Vector3.Lerp(hand[i], tgt, 1 - Mathf.Exp(-dt * (state == S.Grab ? 16 : 8))); Vector3 bu = tails[u] - heads[u], bl = tails[u + 1] - heads[u + 1], bh = tails[u + 2] - heads[u + 2], bf = tails[u + 3] - heads[u + 3]; float la = bu.magnitude, lb = bl.magnitude; Vector3 d = hand[i] - S0; float L = Mathf.Clamp(d.magnitude, .12f, (la + lb) * .995f); d.Normalize(); float c = (la * la + L * L - lb * lb) / (2 * la * L), h = la * Mathf.Sqrt(Mathf.Max(0, 1 - c * c)); Vector3 pole = Vector3.ProjectOnPlane(r * .8f + Vector3.up * .75f - f * .25f, d).normalized; Vector3 E = S0 + d * (la * c) + pole * h;
            Aim(u, bu, E - S0); Aim(u + 1, bl, hand[i] - bones[u + 1].position); Vector3 hd = Speed < .08f && reach < .5f ? f * .75f + r * .35f + Vector3.down * .12f : (hand[i] - E).normalized * .7f + f * .6f + Vector3.down * .15f; if (reach > .5f) hd = (P.HeadPos - bones[u + 2].position).normalized; Aim(u + 2, bh, hd); Aim(u + 3, bf, Vector3.Slerp(hd.normalized, Vector3.down, .18f + (Speed > .08f ? .2f : 0) + .1f * Mathf.Sin(Time.time * 3 + i * 2)));
        }

        // ------------------------------------------------------------ the ones on the bottom
        public float wake; Vector3 sp; bool turnedOnce;
        void Sleep(float dt)
        {
            var P = PlayerRig.I; if (!P) return; float d = Flat(P.HeadPos, bones[4].position); float w = Director.I && Director.I.drained && d < 2.2f ? 1 : 0; wake = Mathf.MoveTowards(wake, w, dt * .35f); if (wake > .02f && !turnedOnce) { turnedOnce = true; Sfx.I.Play("dredged_click", bones[4].position, .5f, .7f); }
            Quaternion b = transform.rotation; Vector3 to = (P.HeadPos - bones[4].position).normalized; Quaternion lk = Quaternion.FromToRotation(b * Vector3.forward, to) * b; bones[4].rotation = Quaternion.Slerp(b * Quaternion.Euler(0, 35, 18), lk, Mathf.SmoothStep(0, 1, wake) * .85f); bones[5].localRotation = Quaternion.Euler(6 + 22 * wake, 0, 0);
            Aim(6, tails[6] - heads[6], Vector3.Slerp(b * new Vector3(-1, -.3f, .1f), Vector3.up * .8f + to * .5f, wake * .8f)); Aim(7, tails[7] - heads[7], Vector3.Slerp(b * new Vector3(-.6f, -.8f, .1f), Vector3.up * .7f + to * .7f, wake * .8f)); Aim(8, tails[8] - heads[8], Vector3.Slerp(b * new Vector3(-.5f, -.8f, .1f), to, wake)); Aim(10, tails[10] - heads[10], b * new Vector3(.9f, .5f, .1f)); Aim(11, tails[11] - heads[11], b * new Vector3(.3f, 1f, .15f));
        }
    }
}
