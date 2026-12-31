using UnityEngine;

namespace Stillwater
{
    /// The headset microphone. Loudness only drives the game; a short scrap of your voice may be kept in memory
    /// so the Dredged can say it back. Nothing is written to disk or sent anywhere.
    public class MicListener : MonoBehaviour
    {
        public static MicListener I; public bool useMic = true; public float Level { get; private set; } AudioClip rec; float leakHold; readonly float[] buf = new float[512], outp = new float[256]; float noiseFloor = .01f, voiced, cool; int last; const int Rate = 16000; bool asked; public float debugLevel;
        void Awake() { I = this; }
        void Start()
        {
            if (Application.isBatchMode || !useMic) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) { UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone); asked = true; return; }
#endif
            Begin();
        }
        void Begin() { if (Microphone.devices.Length > 0) rec = Microphone.Start(null, true, 6, Rate); }
        void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (asked && !rec && UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) { asked = false; Begin(); }
#endif
            float dt = Time.deltaTime, target = debugLevel; cool -= dt;
            if (rec)
            {
                int pos = Microphone.GetPosition(null); if (pos != last && pos >= 0)
                {
                    int st = (pos - buf.Length + rec.samples) % rec.samples; rec.GetData(buf, st); last = pos; float s = 0; foreach (var v in buf) s += v * v; float rms = Mathf.Sqrt(s / buf.Length);
                    AudioListener.GetOutputData(outp, 0); float o = 0; foreach (var v in outp) o += v * v; float leak = Mathf.Sqrt(o / outp.Length) * .30f;       // the headset's own speakers
                    if (Forewarning.I && Forewarning.I.Sounding) leak = leakHold = Mathf.Max(leak * 1.5f, leakHold - Time.deltaTime * .1f); else leakHold = 0;      // easier mode: its warning must never count as your voice
                    noiseFloor = Mathf.Lerp(noiseFloor, rms, rms < noiseFloor ? .1f : .0015f); float clean = Mathf.Max(0, rms - leak - noiseFloor * 2.2f); target = Mathf.Clamp01(Mathf.Pow(clean / .11f, .7f)); if (clean < .008f) target = 0;
                    if (target > .3f) voiced += dt; else if (voiced > 0) { if (voiced > .3f && cool <= 0 && Threat.Now) { cool = 25; Threat.Now.Mimic(Scrap(pos, Mathf.Min(voiced + .35f, 1.8f)), Random.Range(12f, 26f)); } voiced = 0; }
                }
            }
            Level = Mathf.Lerp(Level, target, 1 - Mathf.Exp(-dt * (target > Level ? 25 : 5)));
        }
        AudioClip Scrap(int pos, float sec)
        {
            int n = (int)(sec * Rate); var d = new float[n]; rec.GetData(d, (pos - n + rec.samples) % rec.samples); float pk = .02f; foreach (var v in d) pk = Mathf.Max(pk, Mathf.Abs(v)); int f = Rate / 20; for (int i = 0; i < n; i++) d[i] *= .8f / pk * Mathf.Clamp01(i / (float)f) * Mathf.Clamp01((n - i) / (float)f); var c = AudioClip.Create("echo", n, 1, Rate, false); c.SetData(d, 0); return c;
        }
    }
}
