using System;
using UnityEngine;

namespace Stillwater
{
    public enum Zone { Entry, Gallery, Rotunda, Sluice, Exit, Crawl, Porch, Nave, Aisle, Crossing, Transept, Gap, Chapel, Choir }

    /// The level as data: floor height, ceiling height and distance-to-wall on a 12.5 cm grid.
    /// Collision, wading depth, creature paths and the ripple simulation all read this one map.
    public class LevelMap : MonoBehaviour
    {
        public static LevelMap I;
        public TextAsset data;
        public float waterY;
        public bool gateClosed = true; public bool nave;
        /// the one barrier that opens: centre x, z and half sizes
        public Vector4 gate = new Vector4(6.85f, 0, .16f, 1.2f);
        public int nx, nz; public float x0, z0, res;
        float[] floor, ceil, body, plan;
        public Texture2D mapTex;

        static readonly int WaterYId = Shader.PropertyToID("_SW_WaterY");

        void Awake() { Load(); }

        public void Load()
        {
            I = this;
            var b = data.bytes;
            nx = BitConverter.ToInt32(b, 0); nz = BitConverter.ToInt32(b, 4);
            x0 = BitConverter.ToSingle(b, 8); z0 = BitConverter.ToSingle(b, 12); res = BitConverter.ToSingle(b, 16);
            int n = nx * nz, o = 20;
            float[] Rd() { var a = new float[n]; Buffer.BlockCopy(b, o, a, 0, n * 4); o += n * 4; return a; }
            floor = Rd(); ceil = Rd(); body = Rd(); plan = Rd();
            mapTex = new Texture2D(nx, nz, TextureFormat.RGHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "LevelMap" };
            var px = new ushort[n * 2];
            for (int i = 0; i < n; i++) { px[i * 2] = Mathf.FloatToHalf(floor[i]); px[i * 2 + 1] = Mathf.FloatToHalf(plan[i]); }
            mapTex.SetPixelData(px, 0); mapTex.Apply(false, false);
            Shader.SetGlobalTexture("_SW_Map", mapTex);
            // texel centres sit on grid points
            Shader.SetGlobalVector("_SW_Rect", new Vector4(x0 - res / 2, z0 - res / 2, 1f / (nx * res), 1f / (nz * res)));
            Shader.SetGlobalFloat(WaterYId, waterY);
        }

        void Update() { Shader.SetGlobalFloat(WaterYId, waterY); }

        float Bil(float[] a, float x, float z)
        {
            float u = Mathf.Clamp((x - x0) / res, 0, nx - 1.001f), v = Mathf.Clamp((z - z0) / res, 0, nz - 1.001f);
            int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * nx + i;
            return (a[k] * (1 - u) + a[k + 1] * u) * (1 - v) + (a[k + nx] * (1 - u) + a[k + nx + 1] * u) * v;
        }
        /// Nearest rather than blended, so ledge edges and tunnel mouths do not average with solid stone.
        float Near(float[] a, float x, float z)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt((x - x0) / res), 0, nx - 1), j = Mathf.Clamp(Mathf.RoundToInt((z - z0) / res), 0, nz - 1);
            return a[j * nx + i];
        }
        public float Floor(Vector3 p) => Near(floor, p.x, p.z);
        public float Ceil(Vector3 p) => Near(ceil, p.x, p.z);
        public float Depth(Vector3 p) => Mathf.Max(0, waterY - Floor(p));
        /// Distance to anything that stops a body. Negative = open space.
        public float Wall(Vector3 p)
        {
            float d = Bil(body, p.x, p.z);
            if (gateClosed)
            {
                float qx = Mathf.Abs(p.x - gate.x) - gate.z, qz = Mathf.Abs(p.z - gate.y) - gate.w;
                d = Mathf.Max(d, -Mathf.Max(qx, qz));
            }
            return d;
        }
        public float Stone(Vector3 p) => Bil(plan, p.x, p.z);
        public Vector3 WallGrad(Vector3 p)
        {
            const float e = 0.09f;
            var g = new Vector3(Wall(p + new Vector3(e, 0, 0)) - Wall(p - new Vector3(e, 0, 0)), 0, Wall(p + new Vector3(0, 0, e)) - Wall(p - new Vector3(0, 0, e)));
            return g.sqrMagnitude > 1e-10f ? g.normalized : Vector3.zero;
        }
        /// Push a circle out of the walls.
        public Vector3 Resolve(Vector3 p, float r)
        {
            for (int k = 0; k < 4; k++)
            {
                float d = Wall(p) + r; if (d <= 0) break;
                p -= WallGrad(p) * d;
            }
            return p;
        }
        public bool Sight(Vector3 a, Vector3 b)
        {
            float L = Vector3.Distance(a, b); int n = Mathf.CeilToInt(L / 0.25f);
            for (int i = 1; i < n; i++) if (Stone(Vector3.Lerp(a, b, i / (float)n)) > 0) return false;
            return true;
        }
        public Zone ZoneOf(Vector3 p)
        {
            if (nave)
            {
                if (p.z > 11.8f) return Zone.Porch; if (p.z < -9.0f) return Zone.Choir;
                if (p.z < -3.9f) return p.x < -3.6f ? Zone.Transept : p.x > 7.4f ? Zone.Chapel : p.x > 3.4f ? Zone.Gap : Zone.Crossing;
                return Mathf.Abs(p.x) > 3.4f ? Zone.Aisle : Zone.Nave;
            }
            if (p.x < -7.6f) return Zone.Gallery;
            if (p.x > 7.3f && p.z < 9.3f && (p.x > 10.5f || p.z < 3f)) return Zone.Exit;
            if (p.x > 3.6f && p.z > 6f) return Zone.Crawl;
            if (p.z > 7f) return Zone.Entry;
            if (p.z < -7.2f) return Zone.Sluice;
            return Zone.Rotunda;
        }
        public Vector3 Surface(Vector3 p) => new Vector3(p.x, waterY, p.z);
    }
}
