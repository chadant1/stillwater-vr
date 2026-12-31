using UnityEngine;

namespace Stillwater
{
    /// A brass disc that takes you straight to another section. A whole second of palm, so nobody goes by accident.
    public class Passage : MonoBehaviour
    {
        public string scene; public Renderer disc; float t; MaterialPropertyBlock mb;
        void Awake() { mb = new MaterialPropertyBlock(); }
        void Update()
        {
            var P = PlayerRig.I; if (!P || !Stage.Now || t >= 1) return; bool touch = false; for (int i = 0; i < 2; i++) if (Vector3.Distance(P.hands[i].position, disc.transform.position) < .13f) { touch = true; P.Rumble(i, .15f + .4f * t); }
            t = touch ? t + Time.deltaTime / 1.1f : Mathf.Max(0, t - Time.deltaTime * 2); disc.GetPropertyBlock(mb); mb.SetColor("_Emit", new Color(.75f, .42f, .10f) * (.10f + t * 1.2f)); disc.SetPropertyBlock(mb);
            if (t >= 1) { Sfx.I.Play("marker_chime", disc.transform.position, .4f, .7f); Stage.Now.Leave(scene); }
        }
    }
}
