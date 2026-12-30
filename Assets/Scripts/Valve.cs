using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Rusted sluice wheel. Two hands turn it; speed is what makes it scream.
    public class Valve : MonoBehaviour
    {
        public Transform wheel; public float total = 720, turned; public bool open; float dir, rate, sndT, trial; readonly float[] last = new float[2]; readonly bool[] on = new bool[2]; public float Progress => Mathf.Clamp01(turned / total);
        public Vector3 RimPoint(float deg) { float a = deg * Mathf.Deg2Rad; return wheel.position + (transform.right * Mathf.Cos(a) + transform.up * Mathf.Sin(a)) * .27f; }
        float Ang(Vector3 p) { Vector3 d = p - wheel.position; return Mathf.Atan2(Vector3.Dot(d, transform.up), Vector3.Dot(d, transform.right)) * Mathf.Rad2Deg; }
        void Update()
        {
            var P = PlayerRig.I; if (!P) return; float dt = Mathf.Max(Time.deltaTime, 1e-4f); bool close = (P.HeadPos - wheel.position).magnitude < 1.5f; if (close && !open) P.valveNear = this; else if (P.valveNear == this) P.valveNear = null;
            float sum = 0; int n = 0;
            for (int i = 0; i < 2; i++)
            {
                Vector3 h = P.hands[i].position, l = h - wheel.position; float pl = Vector3.Dot(l, transform.forward), r = (l - transform.forward * pl).magnitude;
                if (!on[i] && !open && P.s.grip[i] > .55f && P.holding[i] == null && Mathf.Abs(pl) < .15f && r > .10f && r < .40f) { on[i] = true; P.holding[i] = this; last[i] = Ang(h); P.Rumble(i, .5f); }
                if (on[i] && (P.s.grip[i] < .35f || l.magnitude > .62f || open)) { on[i] = false; if (P.holding[i] == (object)this) P.holding[i] = null; }
                if (on[i]) { float a = Ang(h), d = Mathf.DeltaAngle(last[i], a); last[i] = a; if (r > .06f) sum += Mathf.Clamp(d, -25, 25); n++; }
            }
            float step = n > 0 ? sum / n * (n == 2 ? 1 : .3f) : 0; if (dir == 0) { trial += step; if (Mathf.Abs(trial) > 14) dir = Mathf.Sign(trial); }
            float fwd = Mathf.Max(0, step * (dir == 0 ? 0 : dir)); if (!open) { turned += fwd; wheel.Rotate(0, 0, fwd * (dir == 0 ? 1 : dir), Space.Self); }
            rate = Mathf.Lerp(rate, fwd / dt, 1 - Mathf.Exp(-dt * 8));
            if (rate > 6 && !open)
            {
                float k = Mathf.Clamp01((rate - 18) / 110f); for (int i = 0; i < 2; i++) if (on[i]) P.Rumble(i, .15f + .6f * k);
                if (Time.time > sndT) { sndT = Time.time + Random.Range(.55f, .9f); Sfx.I.Play("valve_squeal", wheel.position, .22f + .75f * k, Mathf.Lerp(.72f, 1.05f, k)); NoiseBus.Emit(wheel.position, .12f + .8f * k); }
            }
            if (!open && turned >= total) { open = true; Sfx.I.Play("valve_clunk", wheel.position, 1); P.RumbleBoth(1); NoiseBus.Emit(wheel.position, .8f); Director.I.ValveOpened(); }
        }
    }
}
