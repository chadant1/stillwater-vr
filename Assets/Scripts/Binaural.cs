using UnityEngine;

namespace Stillwater
{
    /// Small head model: interaural delay, head shadow, rear dulling, distance and occlusion.
    /// Unity has no built-in HRTF, and stereo panning is not enough when hearing is how you survive.
    [RequireComponent(typeof(AudioSource))]
    public class Binaural : MonoBehaviour
    {
        public float gain = 1, refDist = 1.6f; public bool occlude = true;
        const int N = 256; readonly float[] ring = new float[N]; int w; float zl, zr;
        volatile float dl, dr, gl, gr, kl = 1, kr = 1; float cdl, cdr, cgl, cgr, ckl = 1, ckr = 1; float occ; int sr;
        Transform ear;
        void OnEnable() { sr = AudioSettings.outputSampleRate; occ = -1; Tick(true); }
        void Update() { Tick(false); }
        public void Tick(bool snap)
        {
            if (!ear) { var c = Camera.main; if (!c) return; ear = c.transform; }
            Vector3 v = ear.InverseTransformPoint(transform.position); float d = v.magnitude; Vector3 n = d > 0.01f ? v / d : Vector3.forward;
            float near = 1 - Mathf.Clamp01(d / 0.25f), s = n.x * (1 - near * 0.5f);
            float target = occlude && LevelMap.I && !LevelMap.I.Sight(ear.position, transform.position) ? 1 : 0; occ = snap || occ < 0 ? target : Mathf.MoveTowards(occ, target, Time.deltaTime * 3);
            float g = gain * refDist / (refDist + Mathf.Max(0, d - 0.3f)) * Mathf.Exp(-d * 0.028f) * (1 - 0.45f * occ);
            float rear = Mathf.Clamp01(-n.z) * 0.35f, air = Mathf.Clamp01(d / 45f) * 0.5f;
            dl = Mathf.Max(0, s) * 0.00068f * sr; dr = Mathf.Max(0, -s) * 0.00068f * sr;
            gl = g * (1 - 0.55f * Mathf.Max(0, s)); gr = g * (1 - 0.55f * Mathf.Max(0, -s));
            float o = 1 - 0.86f * occ;
            kl = Mathf.Clamp((1 - 0.72f * Mathf.Max(0, s) - rear - air) * o, 0.05f, 1); kr = Mathf.Clamp((1 - 0.72f * Mathf.Max(0, -s) - rear - air) * o, 0.05f, 1);
            if (snap) { cdl = dl; cdr = dr; cgl = gl; cgr = gr; ckl = kl; ckr = kr; }
        }
        void OnAudioFilterRead(float[] x, int ch)
        {
            if (ch < 2) return; int n = x.Length / ch; float inv = 1f / n;
            float idl = (dl - cdl) * inv, idr = (dr - cdr) * inv, igl = (gl - cgl) * inv, igr = (gr - cgr) * inv, ikl = (kl - ckl) * inv, ikr = (kr - ckr) * inv;
            for (int i = 0; i < n; i++)
            {
                ring[w] = (x[i * ch] + x[i * ch + 1]) * 0.5f;
                cdl += idl; cdr += idr; cgl += igl; cgr += igr; ckl += ikl; ckr += ikr;
                zl += (Tap(cdl) - zl) * ckl; zr += (Tap(cdr) - zr) * ckr;
                x[i * ch] = zl * cgl; x[i * ch + 1] = zr * cgr; w = (w + 1) & (N - 1);
            }
        }
        float Tap(float d) { int k = (int)d; float f = d - k; return ring[(w - k) & (N - 1)] * (1 - f) + ring[(w - k - 1) & (N - 1)] * f; }
    }
}
