using UnityEngine;

namespace Stillwater
{
    /// The bell that came down. Hit it with anything and it still has a voice: the best lie in the building.
    public class FallenBell : MonoBehaviour
    {
        public static int Struck; float quiet; public float radius = .72f, top = 1.0f;
        void Update()
        {
            if (Time.time < quiet) return; Vector3 a = transform.position; for (int i = 0; i < Floater.All.Count; i++) { var f = Floater.All[i]; if (f.mode != Floater.Mode.Fly) continue; Vector3 d = f.transform.position - a; float h = d.y; d.y = 0; if (d.magnitude < radius && h > -.3f && h < top && f.vel.magnitude > .8f) { f.vel = Vector3.Reflect(f.vel, d.normalized) * .4f; Strike(1); return; } }
            var P = PlayerRig.I; for (int i = 0; i < 2; i++) { Vector3 d = P.hands[i].position - a; float h = d.y; d.y = 0; if (d.magnitude < radius * .85f && h < top * .9f && P.HandVel[i].magnitude > 1.1f) { P.Rumble(i, 1); Strike(.7f); return; } }
        }
        void Strike(float k) { quiet = Time.time + 1.5f; Struck++; Vector3 a = transform.position; Sfx.I.Play("bell_toll", a + Vector3.up * .5f, .9f * k, 1.35f, 4); NoiseBus.Emit(a, k); for (int i = 0; i < 6; i++) WaterSim.I.Drop(LevelMap.I.Surface(a + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * .8f), .2f, .03f); if (Sexton.I) Sexton.I.Called(a); }
    }
}
