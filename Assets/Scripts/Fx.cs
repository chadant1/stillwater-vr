using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Small pooled particle bursts.
    public class Fx : MonoBehaviour
    {
        public static Fx I; public ParticleSystem spray, steam, drip; void Awake() { I = this; }
        public static void Spray(Vector3 p, int n, float v) { if (!I) return; for (int i = 0; i < n; i++) { var a = Random.insideUnitCircle; I.spray.Emit(new ParticleSystem.EmitParams { position = p + new Vector3(a.x, .02f, a.y) * .15f, velocity = new Vector3(a.x * .8f, Random.Range(.5f, 1.2f), a.y * .8f) * v, startSize = Random.Range(.008f, .028f), startLifetime = Random.Range(.3f, .65f) }, 1); } }
        public static void Steam(Vector3 p) { if (!I) return; for (int i = 0; i < 14; i++) I.steam.Emit(new ParticleSystem.EmitParams { position = p, velocity = Random.insideUnitSphere * .25f + Vector3.up * .5f, startSize = Random.Range(.08f, .2f), startLifetime = Random.Range(.7f, 1.5f) }, 1); }
        public static void Drip(Vector3 p, float fall) { if (I) I.drip.Emit(new ParticleSystem.EmitParams { position = p + Vector3.up * fall, velocity = Vector3.down * .5f, startSize = .02f, startLifetime = Mathf.Sqrt(2 * fall / 9.8f) }, 1); }
    }
}
