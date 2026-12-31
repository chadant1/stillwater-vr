using UnityEngine;

namespace Stillwater
{
    /// A candle on the water. It goes out when something large passes beneath it, and nobody is ever seen lighting it again.
    public class Votive : MonoBehaviour
    {
        public Renderer flame; public bool lit = true; float k = 1, seed, dark; Floater f; MaterialPropertyBlock mb; public static int Snuffed;
        void Awake() { mb = new MaterialPropertyBlock(); f = GetComponent<Floater>(); seed = Random.value * 90; }
        void Update()
        {
            var B = Sexton.I; float dt = Time.deltaTime; float over = B ? B.Over(transform.position) : 99;
            if (lit && (over < .75f || f && f.mode == Floater.Mode.Fly)) { lit = false; dark = Random.Range(13f, 22f); Snuffed++; Sfx.I.Play("candle_out", transform.position, .32f, 1, 1); }
            if (!lit) { dark -= dt; if (dark < 0 && over > 4.5f) { lit = true; k = 0; } }
            k = Mathf.MoveTowards(k, lit ? 1 : 0, dt * (lit ? .7f : 9)); flame.enabled = k > .01f; float low = 1 - .45f * NoiseBus.Mask, n = Mathf.PerlinNoise(Time.time * (4 + 9 * NoiseBus.Mask), seed); mb.SetFloat("_Amount", Mathf.Clamp01(k * low * (.70f + .4f * n) * Mathf.Clamp01(.35f + over * .35f))); flame.SetPropertyBlock(mb);
        }
    }
}
