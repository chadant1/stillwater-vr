using UnityEngine;

namespace Stillwater
{
    /// Brass lantern. The Dredged is blind, so light is not what gives you away: heat is, and so is the iron sleeve.
    public class Lantern : MonoBehaviour
    {
        public static Lantern I; public Transform shutter; public Light beam, fill; public Renderer flame, lens; public bool lit = true;
        public float closed; float target, swingT, flick = 1, relight, strikeT, slideSnd; int stop, holder = -1, slideHand = -1; float slideY; Vector3 up = Vector3.up, vel, was; AudioSource hiss; MaterialPropertyBlock mb; float gutter, wetT;
        static readonly float[] Stops = { 0, .82f, 1 };
        public bool Held => holder >= 0; public Transform Hung { get; private set; } public int Holder => holder;
        /// It hangs on the side of the hand that used it last, so neither hand has to reach across.
        public float Side { get; private set; } = -1; float sideX = -1;
        Vector3 Rest(PlayerRig P) { Vector3 r = PlayerRig.LanternRest; r.x = Mathf.Abs(r.x) * sideX; return P.BodyPoint(r); }
        /// Is a hand closer to the hanging lantern than to the hip gear it was about to take?
        public bool Claims(Vector3 h, float other) => holder < 0 && Vector3.Distance(h, transform.position + transform.up * .12f) < Mathf.Min(other, .23f);
        void Take(int i, PlayerRig P) { if (holder >= 0) P.holding[holder] = null; holder = i; Hung = null; Side = i == 0 ? -1 : 1; P.holding[i] = this; P.Rumble(i, .4f); }
        public float Heat => lit ? 1 - closed : 0; public Vector3 Flame => transform.position + transform.up * .09f;
        void Awake() { I = this; mb = new MaterialPropertyBlock(); }
        void Start() { hiss = Sfx.I.Loop("lantern_hiss", transform, Vector3.zero, .10f, .3f); }
        public void Restore()
        {
            var P = PlayerRig.I; for (int i = 0; i < 2; i++) if (P && (P.holding[i] == (object)this || P.holding[i] == (object)shutter)) P.holding[i] = null;      // or that hand could never pick anything up again
            lit = true; stop = 0; target = 0; relight = 0; holder = slideHand = -1; Hung = null;
        }
        public void SetStop(int s) { stop = s; target = Stops[s]; Sfx.I.Play("shutter", transform.position, .45f, 1, .5f); NoiseBus.Emit(transform.position, .10f); }
        void LateUpdate()
        {
            var P = PlayerRig.I; if (!P) return; float dt = Mathf.Max(Time.deltaTime, 1e-4f); sideX = Mathf.MoveTowards(sideX, Side, dt * 5); Vector3 rest = Rest(P);
            for (int i = 0; i < 2; i++)
            {
                Vector3 h = P.hands[i].position; float dBail = Vector3.Distance(h, transform.position + transform.up * .23f), dKnob = Vector3.Distance(h, shutter.position + transform.up * .09f + transform.forward * .06f), dAny = Vector3.Distance(h, transform.position + transform.up * .12f);
                if (holder == i) { if (P.trigDown[i]) { if (lit) SetStop((stop + 1) % 3); } if (P.gripUp[i]) { holder = -1; P.holding[i] = null; Hung = LanternHook.Near(h); Sfx.I.Play("shutter", transform.position, .15f, 1.5f, .5f); } }
                else if (P.gripDown[i] && P.holding[i] == null && (dAny < .23f || holder >= 0 && dBail < .20f))
                {
                    if (holder >= 0 && dKnob < .13f && dKnob < dBail) { slideHand = i; slideY = Vector3.Dot(h, transform.up) - target * .10f; P.holding[i] = shutter; }
                    else Take(i, P);      // from the chest, or straight out of the other hand
                }
                else if (holder < 0 && P.trigDown[i] && P.holding[i] == null && dAny < .24f && lit) SetStop((stop + 1) % 3);
                if (slideHand == i)
                {
                    if (P.gripUp[i]) { slideHand = -1; P.holding[i] = null; stop = target > .95f ? 2 : target > .4f ? 1 : 0; }
                    else { float t = Mathf.Clamp01((Vector3.Dot(h, transform.up) - slideY) / .10f), r = Mathf.Abs(t - target) / dt; target = t; if (r > .6f) { P.Rumble(i, .25f); if (Time.time > slideSnd) { slideSnd = Time.time + .2f; Sfx.I.Play("shutter", transform.position, Mathf.Clamp01(r * .12f), 1, .5f); NoiseBus.Emit(transform.position, Mathf.Clamp(r * .05f, .04f, .4f)); } } }
                }
                if (!lit && !Wet() && P.s.trig[i] > .5f && dAny < .30f)
                {
                    relight += dt; P.Rumble(i, .2f); if (Time.time > strikeT) { strikeT = Time.time + .45f; Sfx.I.Play("lantern_strike", transform.position, .5f, 1, .5f); NoiseBus.Emit(transform.position, .14f); flick = .5f; }
                    if (relight > 2f) { lit = true; relight = 0; stop = 1; target = Stops[1]; }
                }
            }
            closed = Mathf.MoveTowards(closed, target, dt * 9);
            Vector3 pos = holder >= 0 ? P.hands[holder].position : Hung ? Hung.position : rest + P.BodyRot * new Vector3(0, .0f, 0) + Vector3.up * .11f, fwd;
            if (holder >= 0) { fwd = -P.hands[holder].up; fwd.y = 0; if (fwd.sqrMagnitude < .05f) fwd = P.BodyRot * Vector3.forward; } else fwd = Hung ? Hung.forward : P.BodyRot * Vector3.forward;
            Vector3 v = (pos - was) / dt; was = pos; if (v.magnitude > 8) v = Vector3.zero; Vector3 acc = (v - vel) / dt; vel = Vector3.Lerp(vel, v, .3f); Vector3 hang = Vector3.up * 9.8f + Vector3.ClampMagnitude(acc, 14) * .35f; up = Vector3.Slerp(up, hang.normalized, 1 - Mathf.Exp(-dt * 5)).normalized;
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, up).normalized, up); transform.position = pos - up * .235f;
            shutter.localPosition = new Vector3(0, -.055f + .10f * closed, 0);
            bool soaked = lit && Wet(); wetT = soaked ? wetT + dt : 0; if (soaked && LevelMap.I.nave && wetT < .8f) { flick = .25f; if (holder >= 0) P.Rumble(holder, .6f); }      // chest-deep, a dipped lamp spits before it drowns
            else if (soaked) { lit = false; relight = 0; Sfx.I.Play("lantern_douse", transform.position, .9f, 1, 1); NoiseBus.Emit(transform.position, .55f); Fx.Steam(transform.position + Vector3.up * .1f); P.RumbleBoth(.5f); }

            // flame: gutters when something large displaces the air near it
            float menace = Threat.Now && Threat.Now.isActiveAndEnabled ? Mathf.Clamp01(1 - Vector3.Distance(Threat.Now.HeadPos, transform.position) / 5.5f) : 0; gutter = Mathf.Lerp(gutter, menace, dt * 2);
            float n = Mathf.PerlinNoise(Time.time * (5 + 9 * gutter), .3f) * .7f + Mathf.PerlinNoise(Time.time * 17, 7.1f) * .3f; flick = Mathf.Lerp(flick, Mathf.Lerp(.86f + .2f * n, .30f + .75f * n, gutter), 1 - Mathf.Exp(-dt * 20));
            float open = lit ? 1 - closed : 0, k = lit ? flick : 0; 
            beam.enabled = lit && closed < .995f; fill.enabled = beam.enabled; beam.transform.SetPositionAndRotation(Flame + transform.forward * .02f, Quaternion.LookRotation(transform.forward * 1f + Vector3.down * .10f, Vector3.up));
            beam.spotAngle = Mathf.Lerp(34, 138, open); beam.innerSpotAngle = beam.spotAngle * .45f; beam.intensity = k * Mathf.Lerp(3.0f, 7.5f, open) * (closed < .995f ? 1 : 0); fill.transform.position = Flame + Vector3.up * .05f; fill.intensity = k * open * 1.3f;
            float glow = lit ? k * Mathf.Clamp01(open * 1.2f + .02f * (closed < .995f ? 1 : 0)) : 0; flame.enabled = lit && closed < .995f; mb.SetFloat("_Amount", Mathf.Clamp01(glow + .05f)); flame.SetPropertyBlock(mb);
            flame.transform.position = Flame; Shader.SetGlobalVector("_SW_Lantern", new Vector4(Flame.x, Flame.y, Flame.z, glow));
            if (hiss) hiss.GetComponent<Binaural>().gain = lit ? .05f + .08f * open : 0;
        }
        bool Wet() => transform.position.y + .03f < LevelMap.I.waterY && LevelMap.I.Stone(transform.position) < 0;
    }
}
