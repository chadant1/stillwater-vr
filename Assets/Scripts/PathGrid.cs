using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// A* on a 25 cm grid read from the level map.
    public static class PathGrid
    {
        const float C = .25f; static int w, h; static float[] g; static int[] from, stamp; static int run; static readonly List<(float f, int i)> heap = new List<(float, int)>();
        static Vector3 At(int i) { var L = LevelMap.I; return new Vector3(L.x0 + (i % w) * C, 0, L.z0 + (i / w) * C); }
        static int Idx(Vector3 p) { var L = LevelMap.I; return Mathf.Clamp(Mathf.RoundToInt((p.z - L.z0) / C), 0, h - 1) * w + Mathf.Clamp(Mathf.RoundToInt((p.x - L.x0) / C), 0, w - 1); }
        static void Push(float f, int i) { heap.Add((f, i)); int k = heap.Count - 1; while (k > 0) { int p = (k - 1) / 2; if (heap[p].f <= heap[k].f) break; (heap[p], heap[k]) = (heap[k], heap[p]); k = p; } }
        static int Pop() { int r = heap[0].i; int n = heap.Count - 1; heap[0] = heap[n]; heap.RemoveAt(n); int k = 0; while (true) { int a = 2 * k + 1, m = k; if (a < n && heap[a].f < heap[m].f) m = a; if (a + 1 < n && heap[a + 1].f < heap[m].f) m = a + 1; if (m == k) break; (heap[m], heap[k]) = (heap[k], heap[m]); k = m; } return r; }
        public static bool Find(Vector3 a, Vector3 b, float radius, List<Vector3> path)
        {
            var L = LevelMap.I; path.Clear(); int W = Mathf.CeilToInt(L.nx * L.res / C), H = Mathf.CeilToInt(L.nz * L.res / C); if (g == null || W != w || H != h) { w = W; h = H; g = new float[w * h]; from = new int[w * h]; stamp = new int[w * h]; run = 0; }
            int s = Free(Idx(a), radius), t = Free(Idx(b), radius); if (s < 0 || t < 0) return false; run += 2; heap.Clear(); g[s] = 0; stamp[s] = run; from[s] = -1; Push(0, s); Vector3 bt = At(t); int best = s; float bd = 1e9f; int it = 0;
            while (heap.Count > 0 && it++ < 14000)
            {
                int i = Pop(); if (stamp[i] == run + 1) continue; stamp[i] = run + 1; Vector3 pi = At(i); float hd = (pi - bt).sqrMagnitude; if (hd < bd) { bd = hd; best = i; } if (i == t) break; int x = i % w, z = i / w;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue; int X = x + dx, Z = z + dz; if (X < 0 || Z < 0 || X >= w || Z >= h) continue; int j = Z * w + X; if (stamp[j] == run + 1) continue; Vector3 pj = At(j); float d = L.Wall(pj); if (d > -radius) continue;
                    float c = g[i] + C * (dx != 0 && dz != 0 ? 1.414f : 1) * (1 + 1.2f * Mathf.Clamp01(1 + (d + radius) * 3)); if (stamp[j] == run && g[j] <= c) continue; g[j] = c; stamp[j] = run; from[j] = i; Push(c + Vector3.Distance(pj, bt), j);
                }
            }
            for (int i = best, k = 0; i >= 0 && k < 2000; i = from[i], k++) path.Add(At(i)); path.Reverse();
            for (int i = 0; i + 2 < path.Count;) { if (Clear(path[i], path[i + 2], radius)) path.RemoveAt(i + 1); else i++; }
            return best == t;
        }
        static bool Clear(Vector3 a, Vector3 b, float r) { int n = Mathf.CeilToInt(Vector3.Distance(a, b) / .2f); for (int i = 0; i <= n; i++) if (LevelMap.I.Wall(Vector3.Lerp(a, b, i / (float)Mathf.Max(n, 1))) > -r) return false; return true; }
        static int Free(int i, float r)
        {
            if (LevelMap.I.Wall(At(i)) < -r) return i; int x = i % w, z = i / w, b = -1; float bd = 1e9f;
            for (int dz = -9; dz <= 9; dz++) for (int dx = -9; dx <= 9; dx++) { int X = x + dx, Z = z + dz; if (X < 0 || Z < 0 || X >= w || Z >= h) continue; float d = dx * dx + dz * dz; if (d < bd && LevelMap.I.Wall(At(Z * w + X)) < -r) { bd = d; b = Z * w + X; } } return b;
        }
    }
}
