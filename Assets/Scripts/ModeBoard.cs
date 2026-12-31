using UnityEngine;

namespace Stillwater
{
    /// The choice on the entry ledge: a palm on one brass disc or the other. The one with a flame on it is in force.
    public class ModeBoard : MonoBehaviour
    {
        public Renderer easier, original; public Renderer[] flame; readonly float[] t = new float[2], glow = new float[2]; MaterialPropertyBlock mb;
        void Awake() { mb = new MaterialPropertyBlock(); }
        void Update()
        {
            var P = PlayerRig.I; if (!P || !Forewarning.I) return; float dt = Time.deltaTime; int now = Difficulty.Easier ? 0 : 1;
            for (int k = 0; k < 2; k++)
            {
                var d = k == 0 ? easier : original; var o = k == 0 ? original : easier; bool touch = false;
                for (int i = 0; i < 2; i++) { float a = Vector3.Distance(P.hands[i].position, d.transform.position); if (a < .14f && a < Vector3.Distance(P.hands[i].position, o.transform.position)) { touch = true; if (k != now) P.Rumble(i, .15f + .35f * t[k]); } }
                t[k] = touch && k != now ? t[k] + dt / .7f : Mathf.Max(0, t[k] - dt * 2); if (t[k] >= 1) { t[k] = 0; glow[k] = 3; now = k; Forewarning.I.Choose(k == 0, d.transform.position); }
                glow[k] = Mathf.MoveTowards(glow[k], k == now ? .55f : 0, dt * 2.5f); d.GetPropertyBlock(mb); mb.SetColor("_Emit", new Color(.75f, .42f, .10f) * (glow[k] + t[k] * .4f)); mb.SetColor("_Tint", Color.white * (k == now ? 1 : .32f)); d.SetPropertyBlock(mb); flame[k].enabled = k == now;
            }
        }
    }
}
