using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Bones stacked by someone who did not expect visitors. Touch one and they all go.
    public class BonePile : MonoBehaviour
    {
        public Floater[] bones; public bool fallen;
        void Update()
        {
            var P = PlayerRig.I; if (fallen || !P) return; Vector3 p = transform.position; Vector3 h = P.HeadPos - p; h.y = 0; bool hit = h.magnitude < .36f && P.Speed > .25f; for (int i = 0; i < 2; i++) { hit |= Vector3.Distance(P.hands[i].position, p + Vector3.up * .12f) < .17f; }
            foreach (var b in bones) if (b && b.mode == Floater.Mode.Held) hit = true; if (hit) Fall();
        }
        public void Fall() { if (fallen) return; fallen = true; Vector3 outw = -LevelMap.I.WallGrad(transform.position); foreach (var b in bones) if (b && b.mode == Floater.Mode.Rest) b.Launch(outw * Random.Range(.4f, 1.3f) + Random.insideUnitSphere * .5f, Random.insideUnitSphere * 220); Sfx.I.Play("bone_clatter", transform.position, 1); NoiseBus.Emit(transform.position, .95f); PlayerRig.I.RumbleBoth(.6f); }
    }
}
