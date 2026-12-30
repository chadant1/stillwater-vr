using UnityEngine;

namespace Stillwater
{
    /// The hydrographer: tracking, wading, and an honest account of how much water they are moving.
    [DefaultExecutionOrder(-50)]
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I; public static float PulseLog;
        // where gear sits, measured from the head in the body's facing
        public static readonly Vector3 LanternRest = new Vector3(-.15f, -.42f, .15f), StoneRest = new Vector3(-.25f, -.66f, .08f), ReelRest = new Vector3(.25f, -.66f, .08f);

        public Camera cam; public Transform[] hands = new Transform[2]; public GameObject[] open = new GameObject[2], fist = new GameObject[2];
        public Transform body;                                  // belt and chest rig
        public IRigDriver driver; public DesktopDriver desk; public readonly RigState s = new RigState();
        [HideInInspector] public Valve valveNear; [HideInInspector] public bool frozen, underAllowed;
        public Vector3 Offset => new Vector3(0, height + crouchY, 0);
        public Vector3 HeadPos => cam.transform.position; public Vector3 HeadFwd => cam.transform.forward;
        public Vector3 Feet => new Vector3(HeadPos.x, transform.position.y, HeadPos.z);
        public float Depth { get; private set; }
        public float Emission { get; private set; }              // continuous, 0..1
        public float Speed { get; private set; }
        public Vector3[] HandVel = new Vector3[2];
        public bool OnLedge => Depth < 0.06f;
        public readonly bool[] gripDown = new bool[2], gripUp = new bool[2], trigDown = new bool[2]; readonly bool[] gw = new bool[2], tw = new bool[2];
        public readonly object[] holding = new object[2];

        float height, crouchY, fallV, stride, turnLatch, dropFrom, slosh0, slosh1, strideSide = 1, handE, seatedT; bool calibrated, falling; Vector3 vel, headWas, bodyVel; readonly Vector3[] handWas = new Vector3[2]; float bodyYaw;
        readonly float[] rumble = new float[2]; float rumbleT; public float vignette;

        void Awake()
        {
            I = this; bool xr = XRDriver.Present || Application.platform == RuntimePlatform.Android;      /* on the headset the display may not be running yet */ desk = new DesktopDriver { yaw = transform.eulerAngles.y }; driver = xr ? new XRDriver() : desk;
            if (!xr) transform.rotation = Quaternion.identity;
            if (xr) { Application.onBeforeRender += Late; Unity.Collections.NativeLeakDetection.Mode = Unity.Collections.NativeLeakDetectionMode.Disabled; }
        }
        void Start() { Place(transform.position, desk.yaw); }
        void OnDestroy() { Application.onBeforeRender -= Late; }
        void Late() { XRDriver.Head(s); cam.transform.localPosition = s.headPos + Offset; cam.transform.localRotation = s.headRot; }

        public void Place(Vector3 p, float yaw)
        {
            if (driver == desk) { desk.yaw = yaw; desk.pitch = 0; } else transform.rotation = Quaternion.Euler(0, yaw - s.headRot.eulerAngles.y, 0);
            Vector3 h = transform.rotation * s.headPos; transform.position = new Vector3(p.x - h.x, LevelMap.I ? LevelMap.I.Floor(p) : p.y, p.z - h.z);
            if (!settled) { spawnP = p; spawnYaw = yaw; } vel = bodyVel = Vector3.zero; fallV = 0; Pose(); headWas = HeadPos; for (int i = 0; i < 2; i++) handWas[i] = hands[i].position; bodyYaw = cam.transform.eulerAngles.y;
        }
        bool settled; float settleT, spawnYaw, yawRaw; Vector3 spawnP, headRaw, worldRaw;
        /// Stand the player on the start mark once tracking is real, and keep them where they were if the headset recentres.
        void Settle(float dt)
        {
            if (driver == desk) return; if (!settled) { if (XRDriver.Tracked) settleT += dt; if (settleT > .4f) { settled = true; Place(spawnP, spawnYaw); XRDriver.Tune(); } }
            else { Vector3 j = s.headPos - headRaw; j.y = 0; if (j.magnitude > .6f) Place(worldRaw, yawRaw); } headRaw = s.headPos;
        }
        public Vector3 BodyPoint(Vector3 local) => HeadPos + Quaternion.Euler(0, bodyYaw, 0) * local;
        public Quaternion BodyRot => Quaternion.Euler(0, bodyYaw, 0);
        public void Rumble(int h, float a) { rumble[h] = Mathf.Max(rumble[h], a); }
        public void RumbleBoth(float a) { Rumble(0, a); Rumble(1, a); }

        void Pose()
        {
            cam.transform.localPosition = s.headPos + Offset; cam.transform.localRotation = s.headRot;
            for (int i = 0; i < 2; i++) { hands[i].localPosition = s.pos[i] + Offset; hands[i].localRotation = s.rot[i]; }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); var L = LevelMap.I; if (L == null || dt <= 0) return;
            driver.Read(s, dt); Settle(dt);
            for (int i = 0; i < 2; i++)
            {
                bool g = s.grip[i] > (gw[i] ? .35f : .55f), t = s.trig[i] > (tw[i] ? .3f : .6f);
                gripDown[i] = g && !gw[i]; gripUp[i] = !g && gw[i]; trigDown[i] = t && !tw[i]; gw[i] = g; tw[i] = t; open[i].SetActive(!g); fist[i].SetActive(g);
            }
            if (!calibrated && settled && s.headPos.y > 0.3f) { seatedT += dt; if (seatedT > 1f) { calibrated = true; if (s.headPos.y < 1.3f) height = 1.6f - s.headPos.y; } }
            crouchY = Mathf.MoveTowards(crouchY, s.crouch ? -.55f : 0, dt * 1.6f);

            // snap turn about the head
            if (Mathf.Abs(s.turn) > .7f && turnLatch == 0) { turnLatch = Mathf.Sign(s.turn); transform.RotateAround(cam.transform.position, Vector3.up, 45 * turnLatch); bodyYaw += 45 * turnLatch; Pose(); headWas = HeadPos; for (int i = 0; i < 2; i++) handWas[i] = hands[i].position; }
            else if (Mathf.Abs(s.turn) < .4f) turnLatch = 0;

            // wading
            Vector3 want = Vector3.zero;
            if (!frozen && s.move.sqrMagnitude > .02f)
            {
                Vector3 f = cam.transform.forward; f.y = 0; f.Normalize(); Vector3 r = Vector3.Cross(Vector3.up, f);
                want = (f * s.move.y + r * s.move.x) * Mathf.Lerp(1.85f, 1.2f, Mathf.Clamp01(Depth / .95f)) * (s.crouch ? .7f : 1);
            }
            vel = Vector3.MoveTowards(vel, want, dt * (Depth > .3f ? 2.6f : 5f)); Vector3 before = transform.position; transform.position += vel * dt; Pose();
            if (HeadPos.y > L.Ceil(HeadPos) - .06f && L.Ceil(HeadPos) < L.Ceil(headWas) - .02f) { transform.position = before; vel = Vector3.zero; Pose(); }
            Vector3 h0 = HeadPos, h1 = L.Resolve(h0, .22f); transform.position += new Vector3(h1.x - h0.x, 0, h1.z - h0.z);

            // the floor, including the parts that are not there
            float eye = s.headPos.y + height + crouchY, fl = L.Floor(HeadPos), target = underAllowed ? fl : Mathf.Max(fl, L.waterY + .11f - eye); Vector3 rp = transform.position;
            if (rp.y > target + .005f)
            {
                if (!falling && rp.y - target > .3f) { falling = true; dropFrom = rp.y; }
                fallV = Mathf.Min(fallV + 7f * dt, 3.2f); rp.y = Mathf.Max(target, rp.y - fallV * dt);
                if (rp.y <= target + .005f && falling) { Landed(dropFrom - target); falling = false; }
            }
            else { rp.y = Mathf.MoveTowards(rp.y, target, dt * 1.5f); fallV = 0; falling = false; }
            transform.position = rp; Pose(); Depth = Mathf.Max(0, L.waterY - Mathf.Max(fl, rp.y));

            // gear follows the hips, not the eyes
            float hy = cam.transform.eulerAngles.y, dy = Mathf.DeltaAngle(bodyYaw, hy); if (driver == desk) bodyYaw = hy; else if (Mathf.Abs(dy) > 25) bodyYaw += (dy - 25 * Mathf.Sign(dy)) * Mathf.Min(1, dt * 8); else bodyYaw += dy * dt * .8f;
            body.SetPositionAndRotation(HeadPos, BodyRot);

            worldRaw = HeadPos; yawRaw = cam.transform.eulerAngles.y; Displace(dt); Haptics(dt);
        }

        void Landed(float drop)
        {
            if (Depth < .3f) return; float k = Mathf.Clamp01(drop / .9f); WaterSim.I.Splash(HeadPos, .4f, -.16f * k); Sfx.I.Play(k > .5f ? "splash" : "wade_fast", LevelMap.I.Surface(HeadPos), .5f + .5f * k); NoiseBus.Emit(Feet, .35f + .65f * k); RumbleBoth(.3f + .7f * k);
            WaterSim.I.agitation = 1; Fx.Spray(LevelMap.I.Surface(HeadPos), (int)(60 * k), 2.2f);
        }

        void Displace(float dt)
        {
            var W = WaterSim.I; var L = LevelMap.I;
            Vector3 hv = (HeadPos - headWas) / dt; headWas = HeadPos; float vy = hv.y; hv.y = 0; if (hv.magnitude > 6) hv = Vector3.zero; bodyVel = Vector3.Lerp(bodyVel, hv, 1 - Mathf.Exp(-dt * 9)); Speed = bodyVel.magnitude;
            float wet = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Depth / .3f)), eB = Mathf.Pow(Mathf.Clamp01((Speed - .06f) / 1.45f), 2f) * wet;
            if (wet > 0 && Speed > .08f)
            {
                Vector3 d = bodyVel / Speed, at = L.Surface(HeadPos);
                W.Drop(at + d * .22f, .22f, .0052f * Speed * wet); W.Drop(at - d * .20f, .24f, -.0050f * Speed * wet); W.agitation = Mathf.Max(W.agitation, Mathf.Clamp01(Speed * .75f) * wet);
                stride += Speed * dt;
                if (stride > .62f)
                {
                    stride = 0; strideSide = -strideSide; Vector3 foot = at + Vector3.Cross(Vector3.up, d) * .14f * strideSide; bool fast = Speed > .85f;
                    Sfx.I.Play(fast ? "wade_fast" : "wade_slow", foot, Mathf.Clamp(.10f + Speed * .55f, .1f, .95f) * Mathf.Lerp(.5f, 1, wet), Depth < .3f ? 1.25f : .95f, .8f); W.Splash(foot, .2f, .03f * Speed * wet); if (fast) Fx.Spray(foot, 10, 1.1f);
                }
            }
            float e = eB, hMax = 0;
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = hands[i].position, v = (p - handWas[i]) / dt; handWas[i] = p; if (v.magnitude > 12) v = Vector3.zero; HandVel[i] = Vector3.Lerp(HandVel[i], v, 1 - Mathf.Exp(-dt * 16));
                if (Depth > .02f && p.y < L.waterY + .03f && p.y > L.waterY - .5f && L.Stone(p) < 0)
                {
                    float sp = HandVel[i].magnitude; if (sp < .07f) continue; W.Drop(p, .09f, -.010f * Mathf.Min(sp, 2.5f)); W.agitation = Mathf.Max(W.agitation, Mathf.Clamp01(sp * .5f));
                    hMax = Mathf.Max(hMax, Mathf.Clamp01(Mathf.Pow(Mathf.Max(0, sp - .22f) / 1.7f, 1.3f))); Rumble(i, Mathf.Clamp01(sp * .16f));
                    ref float c = ref (i == 0 ? ref slosh0 : ref slosh1); if (sp > .4f && Time.time > c) { c = Time.time + .32f; Sfx.I.Play(sp > 1.3f ? "wade_fast" : "wade_slow", p, Mathf.Clamp01(sp * .4f), 1.35f, .7f); }
                }
            }
            handE = Mathf.Max(hMax, handE - dt * 2); e = Mathf.Clamp01(e + handE * .8f); if (MicListener.I) e = Mathf.Clamp01(e + MicListener.I.Level);
            Emission = frozen ? 0 : e; NoiseBus.PlayerPeak = Mathf.Max(NoiseBus.PlayerPeak - dt * .8f, Emission);
            vignette = Mathf.MoveTowards(vignette, vel.magnitude > .15f || falling ? .85f : 0, dt * 3.5f);
        }
        void Haptics(float dt)
        {
            rumbleT -= dt; if (rumbleT > 0) return; rumbleT = .04f; for (int i = 0; i < 2; i++) { if (rumble[i] > .01f) driver.Pulse(i, rumble[i], .05f); rumble[i] = 0; }
        }
    }
}
