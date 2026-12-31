using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// It swims the way it once walked the aisles. It cannot see and it cannot leave the water: all it knows is what the water tells it.
    /// Stand still and it goes past, close enough to feel.
    public class Sexton : Threat
    {
        public enum S { Rounds, Taste, Circle, Hunt, Grab, Barred, Dormant }
        public static Sexton I; const int N = 10; const float Step = .32f;
        public Transform[] bones; public Vector3[] heads, tails;
        public S state; public float alert, floorAlert, speedMul = 1; public Vector3 lastHeard; public bool chase; public int brushes; public float Closest = 99; public string Trace = "", Why = ""; public System.Action<string> Hunts;
        public override Vector3 HeadPos => bones[0].position; public override bool Warns => !chase && state != S.Grab && state != S.Barred && state != S.Dormant;
        readonly Vector3[] p = new Vector3[N], q = new Vector3[N]; readonly Vector4[] ghost = new Vector4[4]; static readonly int Ghost = Shader.PropertyToID("_SW_Ghost"), GhostOn = Shader.PropertyToID("_SW_GhostOn");
        readonly List<Vector3> path = new List<Vector3>(); readonly Queue<Vector3> script = new Queue<Vector3>(); int pi; float yaw, repath, timer, pauseT, calm, orbit, passT, brushT, cryT, grabT, stuck, ph, jaw, jawT, deep = .42f, rear, wakeT, lineX; bool passing; Vector3 passTo, was; AudioSource wake;

        void Awake() { I = this; Now = this; yaw = transform.eulerAngles.y; Lay(transform.position); }
        void OnEnable() { NoiseBus.Heard += Hear; } void OnDisable() { NoiseBus.Heard -= Hear; Shader.SetGlobalFloat(GhostOn, 0); }
        void Start() { wake = Sfx.I.Loop("under_loop", bones[3], Vector3.zero, 0, 1.3f); }
        void Lay(Vector3 at) { Vector3 b = -(Quaternion.Euler(0, yaw, 0) * Vector3.forward); for (int i = 0; i < N; i++) p[i] = at + b * (Step * i); }

        public void Warp(Vector3 at, float y) { at.y = LevelMap.I.waterY - .42f; transform.position = at; yaw = y; Lay(at); path.Clear(); script.Clear(); state = S.Rounds; alert = 0; chase = false; calm = grabT = rear = stuck = 0; pauseT = .5f; Speed = 0; deep = .42f; }
        public void Send(params Vector3[] pts) { script.Clear(); foreach (var a in pts) script.Enqueue(a); path.Clear(); pauseT = 0; if (state == S.Taste || state == S.Circle) state = S.Rounds; }
        public bool Scripted => script.Count > 0;
        /// A bell, or a gate: it knows exactly what that was and where.
        public void Called(Vector3 at) { if (state == S.Grab || state == S.Barred || state == S.Dormant || chase) return; script.Clear(); lastHeard = at; alert = .62f; state = S.Taste; repath = 0; called = 14; Trace += "C"; }
        float called;

        void Hear(Vector3 at, float loud, bool player)
        {
            if (!isActiveAndEnabled || state == S.Grab || state == S.Barred || state == S.Dormant) return; float k = NoiseBus.Perceived(at, transform.position, loud); if (k < .05f) return;
            float d = Vector3.Distance(at, transform.position); Vector2 er = Random.insideUnitCircle * Mathf.Min(d * .10f, 1.4f) * (1 - Mathf.Clamp01(k)); lastHeard = at + new Vector3(er.x, 0, er.y); alert = Mathf.Clamp01(alert + k * .95f); repath = 0; if (k > .35f) calm = 0; Why = $"noise {loud:0.00} at {d:0.0} m";
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        static bool Swims(Vector3 a) => LevelMap.I.Depth(a) > .62f;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); var P = PlayerRig.I; var L = LevelMap.I; if (dt <= 0 || !P || !L) return;
            Vector3 me = transform.position, pl = P.Feet; float dist = Flat(me, pl); Closest = Mathf.Min(Closest, dist); bool dry = P.Depth < .5f;
            if (state != S.Grab && state != S.Barred && state != S.Dormant)
            {
                float k = dry ? 0 : NoiseBus.Perceived(pl, me, P.Emission); called -= dt;
                if (k > .05f) { alert = Mathf.Clamp01(alert + (k - .045f) * dt * 1.35f); if (k > .08f) { if (called <= 0 || k > .2f) lastHeard = pl; Why = $"wading {P.Emission:0.00} at {dist:0.0} m"; } }
                else alert = Mathf.MoveTowards(alert, floorAlert, dt * (state == S.Hunt ? .06f : .085f));
                calm -= dt; if (calm > 0 && !chase) alert = Mathf.Min(alert, .64f);
                if (!dry && !P.frozen && Free(P)) { if (state == S.Hunt && dist < .62f || dist < .95f && (P.Emission > .26f || alert > .82f && P.Emission > .05f)) Grab(); else if (dist < .78f) Brush(P); }
                if (dist < 3.4f && !dry) P.RumbleBoth(Mathf.Clamp01(1 - dist / 3.4f) * (.04f + .26f * Mathf.Clamp01(Speed)) * (.55f + .45f * Mathf.Sin(Time.time * 5)));      // water pushed against your legs
            }
            float want = 0, dive = .42f; jawT = .15f;
            switch (state)
            {
                case S.Rounds:
                    if (chase) { state = S.Hunt; break; } if (alert > .74f) { Hunt(); break; } if (alert > .32f && script.Count == 0 || alert > .5f) { state = S.Taste; script.Clear(); repath = 0; break; }
                    if (pauseT > 0) { pauseT -= dt; want = .16f; break; }
                    if (path.Count == 0) { Vector3 g = script.Count > 0 ? script.Dequeue() : NaveDirector.I.NextStation(me); if (!PathGrid.Find(me, g, .30f, path) && path.Count < 2) { path.Clear(); pauseT = .6f; } pi = 0; }
                    want = .92f; if (Follow(ref want, dt, 70)) { path.Clear(); pauseT = script.Count > 0 ? 0 : Random.Range(.2f, 1.4f); } break;
                case S.Taste:
                    if (alert > .78f) { Hunt(); break; } dive = .34f; want = called > 0 ? 1.65f : 1.15f; repath -= dt; if (repath <= 0) { repath = .8f; PathGrid.Find(me, lastHeard, .28f, path); pi = 0; }
                    if (Follow(ref want, dt, 110) || Flat(me, lastHeard) < 1.3f) Circle(called > 0 ? Random.Range(8f, 11f) : Random.Range(6f, 9f)); break;
                case S.Circle:
                    timer -= dt; dive = .30f; want = .62f; if (alert > .80f) { Hunt(); break; } if (timer <= 0) { state = S.Rounds; path.Clear(); called = 0; alert = Mathf.Min(alert, .2f); pauseT = 0; break; }
                    if (!passing && passT > 0) { passT -= dt; if (passT <= 0 && dist < 3.4f && !dry) { passing = true; Vector3 d = pl - me; d.y = 0; d.Normalize(); passTo = pl + d * 1.5f + Vector3.Cross(Vector3.up, d) * (Random.value < .5f ? .42f : -.42f); } }        // through your legs, to see whether you move
                    if (passing) { want = .75f; if (Steer(passTo, ref want, dt, 120) < .5f || stuck > .7f) { passing = false; passT = Random.Range(3f, 5f); } }
                    else { orbit += dt * .62f / 1.35f; Steer(lastHeard + new Vector3(Mathf.Cos(orbit), 0, Mathf.Sin(orbit)) * 1.35f, ref want, dt, 100); } break;
                case S.Hunt:
                    repath -= dt; if (chase) lastHeard = pl; if (repath <= 0) { repath = .3f; PathGrid.Find(me, lastHeard, .26f, path); pi = 0; } want = chase ? Mathf.Lerp(1.35f, 2.35f, Mathf.InverseLerp(2f, 8f, dist)) : 2.0f; dive = .11f; jawT = .8f;
                    bool end = Follow(ref want, dt, 230) || stuck > .8f; if (chase) { if (dry && (dist < 1.8f || stuck > .35f || end)) { state = S.Barred; cryT = .4f; Trace += "B"; } } else if (end || Flat(me, lastHeard) < .6f) { alert = .45f; calm = 3.5f; lastHeard = me; Circle(Random.Range(6f, 9f)); } break;
                case S.Grab: Grabbing(P, dt); break;
                case S.Barred: Bar(P, dt); break;
                case S.Dormant: dive = 1.0f; want = .1f; break;
            }
            Speed = Mathf.Lerp(Speed, want * speedMul, dt * 3); if (state != S.Grab && state != S.Barred) Move(dt, dive, L); Body(dt, P); Voice(dt, dist);
            float near = Mathf.Clamp01(1.6f - dist / 5f); Shader.SetGlobalFloat(GhostOn, near); if (near > 0) { for (int i = 0; i < 4; i++) { Vector3 g = q[i * 3]; ghost[i] = new Vector4(g.x, g.y, g.z, .20f - .035f * i); } Shader.SetGlobalVectorArray(Ghost, ghost); }
        }
        /// It cannot reach through a wall or up on to dry stone.
        bool Free(PlayerRig P) => LevelMap.I.Sight(transform.position, P.Feet);
        void Circle(float t) { state = S.Circle; timer = t; passT = Random.Range(1.6f, 2.8f); passing = false; Vector3 d = transform.position - lastHeard; orbit = Mathf.Atan2(d.z, d.x); path.Clear(); Trace += "O"; }
        void Hunt() { state = S.Hunt; script.Clear(); path.Clear(); repath = 0; Trace += "H"; Hunts?.Invoke(Why); if (Time.time > cryT) { cryT = Time.time + 6; Sfx.I.Play("sexton_cry", transform.position, .55f, .60f, 2.4f); } NaveDirector.I.Hunted(); }
        void Brush(PlayerRig P)
        {
            P.RumbleBoth(.55f + .3f * Mathf.Sin(Time.time * 40)); if (Time.time < brushT) return; brushT = Time.time + 4.5f; brushes++; Sfx.I.Play("brush", LevelMap.I.Surface(P.Feet) + (transform.position - P.Feet).normalized * .25f, .8f, 1, .8f); WaterSim.I.Splash(LevelMap.I.Surface(transform.position), .3f, .03f);
        }
        float Steer(Vector3 to, ref float want, float dt, float turn)
        {
            Vector3 d = to - transform.position; d.y = 0; float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * turn); want *= Mathf.Clamp(1.2f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 100f, .12f, 1); return d.magnitude;
        }
        bool Follow(ref float want, float dt, float turn)
        {
            while (pi < path.Count && Flat(path[pi], transform.position) < .42f) pi++; if (pi >= path.Count) return true;
            if (state != S.Hunt && stuck > 1.2f) { stuck = 0; return true; } Steer(path[pi], ref want, dt, turn); return false;
        }
        void Move(float dt, float dive, LevelMap L)
        {
            Vector3 a = transform.position, f = Quaternion.Euler(0, yaw, 0) * Vector3.forward, b = a + f * (Speed * (.86f + .28f * Mathf.Sin(ph)) * dt); b = L.Resolve(b, .22f);
            if (!Swims(b)) { Vector3 x = new Vector3(b.x, 0, a.z), z = new Vector3(a.x, 0, b.z); b = Swims(x) ? x : Swims(z) ? z : a; }
            stuck = Flat(a, b) < Speed * dt * .3f && Speed > .3f ? stuck + dt : 0; deep = Mathf.MoveTowards(deep, dive, dt * .45f); b.y = Mathf.Max(L.waterY - deep, L.Floor(b) + .22f); transform.position = b; transform.rotation = Quaternion.Euler(0, yaw, 0); rear = Mathf.MoveTowards(rear, 0, dt);
            if (Speed > .1f)
            {   // a swell with nothing on top of it; when it hunts, a ridge
                float near = Mathf.InverseLerp(.5f, .1f, deep); Vector3 s = L.Surface(b); WaterSim.I.Drop(s + f * .25f, .34f, (.0045f + .0065f * near) * Speed); WaterSim.I.Drop(s - f * .55f, .30f, -(.0040f + .0060f * near) * Speed); wakeT -= dt * Speed;
                if (wakeT < 0) { wakeT = near > .7f ? .8f : 1.5f; WaterSim.I.Splash(s, .3f, .016f + .03f * near); if (near > .7f) { Sfx.I.Play("heavy_wade", s, .5f, 1.2f, 2); Fx.Spray(s, 5, .9f); } }
            }
        }
        // ------------------------------------------------------------ taking you, and failing to
        void Grab() { if (state == S.Grab) return; state = S.Grab; grabT = 0; PlayerRig.I.frozen = true; Sfx.I.Play("sexton_cry", HeadPos, 1, 1, 3); Sfx.I.Play("grab", PlayerRig.I.HeadPos, 1); WaterSim.I.Splash(LevelMap.I.Surface(transform.position), .6f, -.16f); Fx.Spray(LevelMap.I.Surface(transform.position), 50, 2.4f); Trace += "G"; NaveDirector.I.Taken(); }
        void Grabbing(PlayerRig P, float dt)
        {
            grabT += dt; Vector3 f = P.HeadFwd; f.y = 0; f.Normalize(); Vector3 t = P.HeadPos + f * Mathf.Lerp(.95f, .50f, Mathf.Clamp01(grabT * 2)); t.y = P.HeadPos.y - .05f - (grabT > 1.5f ? (grabT - 1.5f) * .5f : 0); transform.position = Vector3.Lerp(transform.position, t, 1 - Mathf.Exp(-dt * 11)); Vector3 b = P.HeadPos - transform.position; yaw = Mathf.Atan2(b.x, b.z) * Mathf.Rad2Deg; transform.rotation = Quaternion.Euler(0, yaw, 0); rear = Mathf.MoveTowards(rear, 1, dt * 5); jawT = 1.2f; P.RumbleBoth(1); WaterSim.I.Splash(LevelMap.I.Surface(transform.position), .5f, Random.Range(-.03f, .03f));
        }
        /// The steps are as far as it goes. It rears, and lets you know.
        void Bar(PlayerRig P, float dt)
        {
            Vector3 d = P.HeadPos - transform.position; d.y = 0; yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 160); transform.rotation = Quaternion.Euler(0, yaw, 0); float sw = Mathf.Sin(Time.time * 1.1f); rear = Mathf.MoveTowards(rear, .90f + .1f * sw, dt * 1.6f); Vector3 a = transform.position; a.y = Mathf.Lerp(a.y, LevelMap.I.waterY + .74f + .20f * sw, dt * 2.5f); transform.position = a; jawT = .9f;
            cryT -= dt; if (cryT <= 0) { cryT = Random.Range(3.5f, 6f); Sfx.I.Play("sexton_cry", HeadPos, .85f, Random.Range(.8f, 1f), 3); } if (Random.value < dt * 5) { Vector3 s = LevelMap.I.Surface(a) + Random.insideUnitSphere * .5f; s.y = LevelMap.I.waterY; WaterSim.I.Splash(s, .3f, .05f); Fx.Spray(s, 8, 1.2f); }
        }
        void Voice(float dt, float dist) { if (wake) { wake.GetComponent<Binaural>().gain = state == S.Dormant ? 0 : .30f + .75f * Mathf.Clamp01(Speed / 1.6f); wake.pitch = .8f + .25f * Speed; } }

        // ------------------------------------------------------------ body: the neck leads, everything else arrives
        void Aim(int b, Quaternion r, Vector3 dir) => bones[b].rotation = Quaternion.FromToRotation(r * (tails[b] - heads[b]), dir) * r;
        void Body(float dt, PlayerRig P)
        {
            Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward, face = f; ph += dt * (1.3f + Speed * 3.4f); p[0] = transform.position; float floor = LevelMap.I.Floor(p[0]) + .12f;
            for (int i = 1; i < N; i++) { Vector3 d = p[i] - p[i - 1]; if (rear > 0) d = Vector3.Slerp(d.normalized, (Vector3.down * 1.1f - f * (.15f + .22f * i)).normalized, rear * Mathf.Clamp01(1.25f - i * .13f)); d.Normalize(); p[i] = p[i - 1] + d * Step; float y = Mathf.Lerp(p[i].y, LevelMap.I.waterY - deep - .05f, dt * 1.5f * (1 - rear)); p[i].y = Mathf.Max(y, floor); }
            for (int i = 0; i < N; i++) { Vector3 d = i == 0 ? p[0] - p[1] : p[i - 1] - p[i]; Vector3 r = Vector3.Cross(Vector3.up, d); if (r.sqrMagnitude < 1e-3f) r = transform.right; q[i] = p[i] + r.normalized * (Mathf.Sin(ph - i * .72f) * (.012f + .016f * i) * Mathf.Clamp01(.35f + Speed)); }
            Vector3 up = Vector3.Slerp(Vector3.up, -face, Mathf.Clamp01(rear * 1.1f)); Vector3 look = rear > .3f ? (P.HeadPos - q[0]).normalized : Vector3.Slerp((q[0] - q[1]).normalized, f, .5f); bones[0].SetPositionAndRotation(q[0], Quaternion.Slerp(bones[0].rotation, Quaternion.LookRotation(look, Vector3.up) * Quaternion.Euler(0, 0, Mathf.Sin(ph * .5f) * 7 + (rear > .3f ? (Mathf.PerlinNoise(Time.time * 14, 0) - .5f) * 22 : 0)), 1 - Mathf.Exp(-dt * 12)));
            for (int i = 1; i < N; i++) bones[i].SetPositionAndRotation(q[i - 1], Quaternion.LookRotation(q[i - 1] - q[i], up)); jaw = Mathf.Lerp(jaw, jawT, dt * 6); bones[10].localRotation = Quaternion.Euler(jaw * 21, 0, 0);
            for (int s = 0; s < 2; s++)
            {   // arms folded back along it like fins, until it wants something
                int u = 11 + s * 2; float sd = s == 0 ? -1 : 1; Quaternion r = bones[1].rotation; float row = Mathf.Sin(ph * .5f + s * 1.6f); Vector3 back = r * new Vector3(sd * (.35f + .18f * row), -.10f, -1).normalized, back2 = r * new Vector3(-sd * .12f, -.06f, -1).normalized; Vector3 to = (P.HeadPos + P.cam.transform.right * (sd * -.12f) + Vector3.down * .16f - bones[u].position).normalized; float k = state == S.Grab ? Mathf.Clamp01(grabT * 3) : state == S.Barred ? .75f + .2f * row : 0;
                Aim(u, r, Vector3.Slerp(back, (to + r * new Vector3(sd * .7f, 0, 0)).normalized, k)); Aim(u + 1, r, Vector3.Slerp(back2, to, k));
            }
        }
        /// Is any of it under this point?
        public float Over(Vector3 a) { float m = 99; for (int i = 0; i < N; i += 3) m = Mathf.Min(m, Flat(q[i], a)); return m; }
    }
}
