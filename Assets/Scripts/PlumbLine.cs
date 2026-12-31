using UnityEngine;

namespace Stillwater
{
    /// Sounding line. Pay it out with the trigger; feel the bottom through your hand.
    public class PlumbLine : MonoBehaviour
    {
        public static PlumbLine I; public Transform bob; public LineRenderer line; int holder = -1; public float len = .12f; Vector3 bp, bv; bool wet, bottom; float tick; MaterialPropertyBlock mb; public float lastSounding = -1; public bool Held => holder >= 0;
        void Awake() { I = this; mb = new MaterialPropertyBlock(); bp = transform.position; }
        void LateUpdate()
        {
            var P = PlayerRig.I; var L = LevelMap.I; if (!P) return; float dt = Mathf.Max(Time.deltaTime, 1e-4f), pay = 0;
            for (int i = 0; i < 2; i++)
            {
                if (holder == i) { if (P.gripUp[i]) { holder = -1; P.holding[i] = null; } else { pay = P.s.trig[i] > .08f ? P.s.trig[i] * 1.5f : P.s.prim[i] ? -1.4f : 0; } }
                else if (holder < 0 && P.gripDown[i] && P.holding[i] == null && Vector3.Distance(P.hands[i].position, P.BodyPoint(PlayerRig.ReelRest)) < .19f && !Lantern.I.Claims(P.hands[i].position, Vector3.Distance(P.hands[i].position, P.BodyPoint(PlayerRig.ReelRest)))) { holder = i; P.holding[i] = this; P.Rumble(i, .3f); }
            }
            if (holder >= 0) { transform.SetPositionAndRotation(P.hands[holder].position, P.hands[holder].rotation); } else { transform.SetPositionAndRotation(P.BodyPoint(PlayerRig.ReelRest), P.BodyRot); pay = len > .13f ? -3 : 0; }
            if (bottom && pay > 0) pay = 0; len = Mathf.Clamp(len + pay * dt, .12f, 3.4f); if (Mathf.Abs(pay) > .05f) { tick += Mathf.Abs(pay) * dt; if (tick > .125f) { tick = 0; Sfx.I.Play("reel_tick", transform.position, .12f, 1, .4f); if (holder >= 0) P.Rumble(holder, .25f); } }
            Vector3 a = transform.position; Vector3 was = bp; float drag = bp.y < L.waterY ? 5 : .9f; bv += (Vector3.down * 9.8f - bv * drag) * dt; bp += bv * dt; Vector3 d = bp - a; if (d.magnitude > len) bp = a + d.normalized * len;
            float fl = L.Floor(bp) + .07f; bool hit = false; if (bp.y < fl) { bp.y = fl; hit = true; } if (L.Stone(bp) > -.03f) { var g = L.WallGrad(bp); bp -= g * (L.Stone(bp) + .03f); }
            bv = Vector3.ClampMagnitude((bp - was) / dt, 6); bob.position = bp; bob.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, (a - bp).normalized, .8f));
            if (holder >= 0)
            {
                if (hit && !bottom && L.Floor(bp) < L.waterY) { lastSounding = L.waterY - L.Floor(bp); P.Rumble(holder, .9f); Sfx.I.Play("debris_knock", bp, .12f, .7f, .5f); }
                if (bp.y < L.waterY && !wet) { float v = Mathf.Abs(bv.y); Sfx.I.Play(v > .55f ? "plop" : "drip", bp, Mathf.Clamp01(.1f + v * .45f)); WaterSim.I.Splash(bp, .10f, -.05f * Mathf.Clamp(v, .15f, 1.4f)); NoiseBus.Emit(bp, v > .55f ? Mathf.Clamp(v * .45f, .25f, .8f) : .04f); }
            }
            bottom = hit; wet = bp.y < L.waterY; line.SetPosition(0, a); float slack = Mathf.Max(0, len - Vector3.Distance(a, bp)); line.SetPosition(1, (a + bp) / 2 + Vector3.down * Mathf.Min(slack * .3f, .2f)); line.SetPosition(2, bp + Vector3.up * .03f); line.GetPropertyBlock(mb); mb.SetFloat("_Len", len); line.SetPropertyBlock(mb);
        }
    }
}
