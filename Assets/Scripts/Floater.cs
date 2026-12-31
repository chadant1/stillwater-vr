using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Anything loose: skulls, crate lids, buckets, long bones, pebbles. It floats or sinks, knocks, and can be thrown.
    public class Floater : MonoBehaviour
    {
        public enum Mode { Rest, Float, Fly, Held, Sunk }
        public static readonly List<Floater> All = new List<Floater>();
        public Mode mode = Mode.Float; public float radius = .1f, ride = 0, loud = .5f; public bool sinks, grabbable = true, upright; public string knock = "stone_clack";
        [HideInInspector] public Vector3 vel; Vector3 spin; int hand; float quiet, seed, beastT = -9; Quaternion rest; bool wasWet;
        void OnEnable() { All.Add(this); seed = Random.value * 50; rest = transform.rotation; quiet = Time.time + 1.5f; } void OnDisable() { All.Remove(this); }
        public void Grab(int h) { mode = Mode.Held; hand = h; PlayerRig.I.holding[h] = this; }
        public void Launch(Vector3 v, Vector3 w) { mode = Mode.Fly; vel = v; spin = w; wasWet = false; quiet = 0; }
        void Update()
        {
            var P = PlayerRig.I; var L = LevelMap.I; if (!P || !L) return; float dt = Mathf.Min(Time.deltaTime, .04f); Vector3 p = transform.position;
            if (grabbable && mode != Mode.Held && mode != Mode.Sunk) for (int i = 0; i < 2; i++) if (P.gripDown[i] && P.holding[i] == null && Vector3.Distance(P.hands[i].position, p) < radius + .09f) { Grab(i); return; }
            switch (mode)
            {
                case Mode.Held:
                    Transform h = P.hands[hand]; transform.SetPositionAndRotation(h.position - h.right * (hand == 0 ? -.03f : .03f), h.rotation);
                    if (P.gripUp[hand]) { P.holding[hand] = null; Launch(P.HandVel[hand] * 1.35f, Random.insideUnitSphere * 300); }
                    break;
                case Mode.Fly:
                    vel += Vector3.down * 9.8f * dt; Vector3 q = p + vel * dt; transform.Rotate(spin * dt, Space.World);
                    if (L.Stone(q) > -radius * .6f) { Vector3 n = -L.WallGrad(q); float into = -Vector3.Dot(vel, n); if (into > 0) { vel += n * into * 1.45f; vel *= .6f; Knock(p, Mathf.Clamp01(into * .22f) * 1.0f); } q = L.Resolve(p, radius); q.y = p.y + vel.y * dt; }
                    if (q.y > L.Ceil(q) - radius && vel.y > 0) { vel.y *= -.35f; Knock(q, .5f); }
                    float fl = L.Floor(q); if (q.y < L.waterY && fl < L.waterY - .03f)
                    {
                        if (!wasWet) { wasWet = true; float k = Mathf.Clamp01(vel.magnitude / 7f + .25f); Sfx.I.Play(radius > .07f ? "splash" : "plop", q, .4f + .5f * k, radius > .07f ? 1.4f : 1f); WaterSim.I.Splash(q, .10f + radius, -.10f * k - .03f); Fx.Spray(q, (int)(12 * k + radius * 60), 1.3f); NoiseBus.Emit(q, Mathf.Clamp01(loud * (.55f + .6f * k))); }
                        if (sinks) { mode = Mode.Sunk; Destroy(gameObject, 1); } else { mode = Mode.Float; vel *= .25f; rest = Quaternion.Euler(0, transform.eulerAngles.y, 0) * Quaternion.Euler(Random.Range(-40, 40), 0, Random.Range(-30, 30)); }
                    }
                    else if (q.y < fl + radius * .5f) { q.y = fl + radius * .5f; if (vel.magnitude > .5f) { Knock(q, Mathf.Clamp01(vel.magnitude * .15f)); vel = new Vector3(vel.x * .5f, -vel.y * .3f, vel.z * .5f); spin *= .5f; } else mode = Mode.Rest; }
                    transform.position = q; break;
                case Mode.Float:
                    vel.y = 0; Push(P, dt); vel *= Mathf.Exp(-dt * .55f); vel += new Vector3(Mathf.PerlinNoise(seed, Time.time * .05f) - .47f, 0, Mathf.PerlinNoise(Time.time * .05f, seed) - .47f) * .012f * dt; Vector3 f = p + vel * dt; float w = L.Stone(f) + radius;
                    if (w > 0) { Vector3 g = L.WallGrad(f); if (g == Vector3.zero) { f = p; vel = Vector3.zero; } float into = Vector3.Dot(vel, g); f -= g * w; if (into > 0) { if (into > .16f) { Knock(f, Mathf.Clamp01(into * 1.1f)); WaterSim.I.Splash(f, .15f, .02f); } vel -= g * into * 1.4f; } }
                    for (int k = 0; k < All.Count; k++) { var o = All[k]; if (o == this || o.mode != Mode.Float) continue; Vector3 d = f - o.transform.position; d.y = 0; float r = radius + o.radius, m = d.magnitude; if (m < r && m > 1e-3f) { d /= m; float c = Vector3.Dot(o.vel - vel, d); f += d * (r - m) * .5f; if (Time.time - beastT < 4) o.beastT = beastT; if (c > 0) { vel += d * c * .9f; o.vel -= d * c * .9f; if (c > .18f) Knock(f, Mathf.Clamp01(c * .9f)); } } }
                    if (L.Depth(f) < .03f) f = p; float sp = vel.magnitude; if (sp > .12f) { WaterSim.I.Drop(f, radius, .006f * sp); }
                    float bob = WaterSim.I.Bob(f) + Mathf.Sin(Time.time * .9f + seed) * .004f; f.y = Mathf.Lerp(p.y, L.waterY + ride + bob, dt * 6); transform.position = f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(bob * 260 + Mathf.Sin(Time.time * .7f + seed) * 2.5f, 0, Mathf.Cos(Time.time * .6f + seed) * 2.5f + vel.x * 14) * rest, dt * 3); break;
            }
        }
        void Push(PlayerRig P, float dt)
        {
            Vector3 p = transform.position; Shove(P.HeadPos, radius + .24f, P.Speed, dt); for (int i = 0; i < 2; i++) { Vector3 h = P.hands[i].position; if (Mathf.Abs(h.y - p.y) < .13f + radius * .3f) { Vector3 d = p - h; d.y = 0; if (d.magnitude < radius + .07f) { Vector3 v = P.HandVel[i]; v.y = 0; vel = Vector3.Lerp(vel, v, dt * 14); P.Rumble(i, .12f + v.magnitude * .2f); } } }
            if (Threat.Now && Threat.Now.isActiveAndEnabled) if (Shove(Threat.Now.transform.position, radius + .32f, Threat.Now.Speed, dt)) beastT = Time.time;
        }
        bool Shove(Vector3 c, float r, float sp, float dt) { Vector3 d = transform.position - c; d.y = 0; float m = d.magnitude; if (m < r && m > .001f) { vel += d / m * ((r - m) * 7 + sp * 1.2f) * dt * 4; return true; } return false; }
        void Knock(Vector3 p, float k) { if (Time.time < quiet || k < .06f) return; quiet = Time.time + .18f; Sfx.I.Play(knock, p, Mathf.Clamp01(k * .9f)); if (Time.time - beastT > 4) NoiseBus.Emit(p, Mathf.Clamp01(k * loud * 1.5f)); }     // it knows the sound of its own wake
    }
}
