using UnityEngine;

namespace Stillwater
{
    /// Forearm vial. The cork reads depth, shivers with the noise you make, and swings before a surge.
    public class WristGauge : MonoBehaviour
    {
        public Transform cork; float z, v;
        void Update()
        {
            if (!PlayerRig.I) return; float dt = Mathf.Min(Time.deltaTime, .05f), t = Mathf.Lerp(-.024f, .024f, Mathf.Clamp01(PlayerRig.I.Depth / 1.5f)), pre = Director.I ? Director.I.Omen : 0;
            t += Mathf.Sin(Time.time * 43) * .004f * NoiseBus.PlayerPeak + Mathf.Sin(Time.time * 9) * .012f * pre; v += ((t - z) * 160 - v * 12) * dt; z = Mathf.Clamp(z + v * dt, -.026f, .026f); cork.localPosition = new Vector3(0, 0, z);
        }
    }
}
