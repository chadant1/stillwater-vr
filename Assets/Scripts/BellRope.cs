using UnityEngine;

namespace Stillwater
{
    /// A ringer's rope. Haul it down, let it rise, haul again. Hard is quick and it creaks; gentle is slow and it does not.
    public class BellRope : MonoBehaviour
    {
        public static BellRope InReach; public Transform rope; public float need = 1.9f, pulled; public bool rung; float heard; readonly bool[] on = new bool[2]; readonly float[] last = new float[2]; float off, sndT, rate, peak;
        public float Progress => Mathf.Clamp01(pulled / need);
        void OnDisable() { if (InReach == this) InReach = null; }
        void Update()
        {
            var P = PlayerRig.I; if (!P) return; float dt = Mathf.Max(Time.deltaTime, 1e-4f), low = 0; bool held = false; Vector3 a = transform.position; Vector3 hd = P.HeadPos - a; hd.y = 0; if (hd.magnitude < 1.15f && !rung) InReach = this; else if (InReach == this) InReach = null;
            for (int i = 0; i < 2; i++)
            {
                Vector3 h = P.hands[i].position, l = h - a; float r = new Vector2(l.x, l.z).magnitude; if (!on[i] && P.s.grip[i] > .55f && P.holding[i] == null && r < .16f && l.y > .15f && l.y < 1.75f) { on[i] = true; P.holding[i] = this; last[i] = h.y - off; P.Rumble(i, .4f); }
                if (on[i] && (P.s.grip[i] < .35f || r > .55f)) { on[i] = false; if (P.holding[i] == (object)this) P.holding[i] = null; } if (on[i]) { held = true; low = Mathf.Min(low, Mathf.Clamp(h.y - last[i], -.62f, 0)); }
            }
            float was = off; off = held ? Mathf.MoveTowards(off, low, dt * 3) : Mathf.MoveTowards(off, 0, dt * .9f); float down = Mathf.Max(0, was - off); if (!rung && held) pulled += down; rope.localPosition = new Vector3(0, off, 0); rope.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * .8f) * .5f, 0, Mathf.Sin(Time.time * .63f) * .5f);
            rate = Mathf.Lerp(rate, held ? down / dt : 0, 1 - Mathf.Exp(-dt * 16)); peak = Mathf.Max(peak, rate); if (rate > .08f && !rung)
            {
                float k = Mathf.Clamp01((peak - .40f) / .9f); for (int i = 0; i < 2; i++) if (on[i]) P.Rumble(i, .12f + .5f * k); if (Time.time > sndT || k > heard + .25f) { heard = k; peak = 0; sndT = Time.time + Random.Range(.5f, .8f); Sfx.I.Play("rope_creak", a + Vector3.up * 1.6f, .25f + .6f * k, .8f + .3f * k); NoiseBus.Emit(a, .08f + .65f * k); }
            }
            else if (Time.time > sndT) heard = 0;
            if (!rung && pulled >= need) { rung = true; for (int i = 0; i < 2; i++) if (on[i]) P.Rumble(i, 1); NaveDirector.I.Rung(this); }
        }
        /// For the keyboard: one hand going down with the rope and coming back up without it.
        public Vector3 Pull(float angle, out float grip) { float k = Mathf.Repeat(angle, 180) / 180; bool down = k < .62f; grip = k > .05f && down ? 1 : 0; return transform.position + Vector3.up * (down ? Mathf.Lerp(.85f, .38f, Mathf.Clamp01((k - .08f) / .5f)) : Mathf.Lerp(.38f, .85f, (k - .62f) / .3f)); }
    }
}
