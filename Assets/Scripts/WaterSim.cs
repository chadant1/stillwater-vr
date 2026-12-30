using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stillwater
{
    /// GPU ripple field over the whole level. Every wade, hand, stone, drip and creature writes into it.
    public class WaterSim : MonoBehaviour
    {
        public static WaterSim I;
        public Shader shader;
        const int W = 608, H = 552; const float Speed = 1.55f, Dt = 1f / 72f;
        RenderTexture a, b, res; Material m; CommandBuffer cb;
        readonly List<Vector4> q = new List<Vector4>(); readonly Vector4[] drops = new Vector4[24];
        float acc; public float agitation;
        public struct Ring { public Vector3 p; public float t, amp; }
        readonly List<Ring> rings = new List<Ring>();

        void OnEnable()
        {
            I = this; m = new Material(shader); cb = new CommandBuffer { name = "SW ripples" };
            RenderTexture Mk() { var r = new RenderTexture(W, H, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, useMipMap = false }; r.Create(); return r; }
            a = Mk(); b = Mk(); res = Mk();
            cb.SetRenderTarget(a); cb.ClearRenderTarget(false, true, Color.clear); cb.SetRenderTarget(b); cb.ClearRenderTarget(false, true, Color.clear); cb.SetRenderTarget(res); cb.ClearRenderTarget(false, true, Color.clear);
            Graphics.ExecuteCommandBuffer(cb); cb.Clear();
            Shader.SetGlobalTexture("_SW_Ripple", res);
        }
        void OnDisable() { if (a) a.Release(); if (b) b.Release(); if (res) res.Release(); cb?.Release(); }

        /// radius in metres, amplitude in metres of displacement
        public void Drop(Vector3 p, float radius, float amp)
        {
            var L = LevelMap.I; if (L == null || q.Count >= 96) return;
            q.Add(new Vector4((p.x - L.x0 + L.res / 2) / (L.nx * L.res), (p.z - L.z0 + L.res / 2) / (L.nz * L.res), radius / 0.0625f, amp));
        }
        /// A drop that floating things also feel.
        public void Splash(Vector3 p, float radius, float amp)
        {
            Drop(p, radius, amp);
            if (rings.Count > 20) rings.RemoveAt(0);
            rings.Add(new Ring { p = p, t = Time.time, amp = Mathf.Abs(amp) });
        }
        public float Bob(Vector3 p)
        {
            float y = 0, now = Time.time;
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                float age = now - rings[i].t; if (age > 5) { rings.RemoveAt(i); continue; }
                float dx = p.x - rings[i].p.x, dz = p.z - rings[i].p.z, d = Mathf.Sqrt(dx * dx + dz * dz) - age * Speed;
                if (d > -1.6f && d < 0.25f) y += rings[i].amp * Mathf.Sin(d * 9f) * Mathf.Exp(-age * 0.8f) * Mathf.Exp(d * 1.2f);
            }
            return Mathf.Clamp(y, -0.05f, 0.05f);
        }

        void LateUpdate()
        {
            agitation = Mathf.MoveTowards(agitation, 0, Time.deltaTime * 0.22f);
            Shader.SetGlobalFloat("_SW_Agitation", agitation);
            if (LevelMap.I == null) return;
            acc = Mathf.Min(acc + Time.deltaTime, Dt * 3); int steps = 0;
            m.SetTexture("_Plan", LevelMap.I.mapTex);
            m.SetVector("_Texel", new Vector4(1f / W, 1f / H, W, H));
            float c = Speed * Dt / 0.0625f; m.SetVector("_K", new Vector4(c * c, 0.996f, 0.0625f, 0.965f));
            while (acc >= Dt && steps < 3)
            {
                acc -= Dt; steps++;
                int n = Mathf.Min(q.Count, 24); for (int i = 0; i < n; i++) drops[i] = q[i];
                q.RemoveRange(0, n);
                cb.Clear(); cb.SetGlobalVectorArray("_Drops", drops); cb.SetGlobalInt("_DropN", n);
                cb.SetGlobalTexture("_Src", a); cb.SetRenderTarget(b, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
                cb.DrawProcedural(Matrix4x4.identity, m, 0, MeshTopology.Triangles, 3);
                Graphics.ExecuteCommandBuffer(cb); (a, b) = (b, a);
            }
            if (steps == 0) return;
            cb.Clear(); cb.SetGlobalTexture("_Src", a); cb.SetRenderTarget(res, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            cb.DrawProcedural(Matrix4x4.identity, m, 1, MeshTopology.Triangles, 3); Graphics.ExecuteCommandBuffer(cb);
        }
        public RenderTexture Result => res;
    }
}
