using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Brass survey mark. Lay a palm on it to log the station; it is also where you wake.
    public class Marker : MonoBehaviour
    {
        public static readonly List<Marker> All = new List<Marker>(); public Renderer disc; public Vector3 spawn; public float spawnYaw; public bool logged, final; float t, glow; MaterialPropertyBlock mb;
        void OnEnable() { All.Add(this); mb = new MaterialPropertyBlock(); } void OnDisable() { All.Remove(this); }
        void Update()
        {
            var P = PlayerRig.I; if (!P) return; float dt = Time.deltaTime; bool touch = false; for (int i = 0; i < 2; i++) if (Vector3.Distance(P.hands[i].position, transform.position) < .16f) { touch = true; if (!logged) P.Rumble(i, .15f + .35f * t); }
            if (!logged) { t = touch ? t + dt / .8f : Mathf.Max(0, t - dt); if (t >= 1) { logged = true; glow = 3; Sfx.I.Play("marker_chime", transform.position, .35f); NoiseBus.Emit(transform.position, .06f); Director.I.Logged(this); } }
            glow = Mathf.MoveTowards(glow, logged ? .22f : 0, dt * 2); disc.GetPropertyBlock(mb); mb.SetColor("_Emit", new Color(.75f, .42f, .10f) * (glow + t * .4f * (logged ? 0 : 1))); disc.SetPropertyBlock(mb);
        }
    }
}
