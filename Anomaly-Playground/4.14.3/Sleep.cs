
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class Bunker
    {
        internal static int calling; bool[] stir; bool sleepy; int turn1; struct Bitten { internal int x0, y0, x1, y1; } readonly List<Bitten> bitten = new List<Bitten>(); const int Room1 = 1500;
        internal static void Uncover(int cell) { var b = me; if (ReferenceEquals(b, null) || !b.sleepy) return; int c = (cell * 2 - X0) / Part; if (c >= 0 && c < b.stir.Length) b.stir[c] = true; }
        void Wakers()
        {
            if (!sleepy || step < 6 || step % 2 != 0) return; int n = stir.Length;
            if (calling > 0) calling--; if (step % 24 == 0) foreach (var m in SandWorld.Men) if (m != null && Awake1(m)) { int c = (Mathf.FloorToInt(m.Centre.x / Px) - X0) / Part; for (int k = -1; k < 2; k++) if (c + k >= 0 && c + k < n) stir[c + k] = true; }
            for (int k = 0; k < n; k++) { turn1 = (turn1 + 1) % n; if (!stir[turn1]) continue; stir[turn1] = false; Rouse(turn1); if (calling > 0 && k < n / 2 && step % 4 == 0) continue; return; }
        }
        static bool Awake1(SiltBody m) { return m.mode == Mode.Whole || m.mode == Mode.Heap; }
        static float Depth1(SiltBody m, float u) { var w = SandWorld.Get(); return m.mode == Mode.Heap || ReferenceEquals(w.quickBy, m) && u > w.ql - .3f && u < w.qr + .3f ? 16f : 3f; }
        void Rouse(int c)
        {
            var w = SandWorld.Get(); int x0 = c * Part, low = H, high = -1; if (w.Room < Room1) return; bool more = false;
            for (int x = x0; x < x0 + Part; x += 2)
            {
                int cell = (X0 + x) / 2; float u = (X0 + x + 1) * Px;
                for (int y = 1; y < H - 1; y += 2)
                {
                    int i = y * W + x; if (mat[i] != Pack || mat[i + W] != Air) continue;
                    int at = (Y0 + y + 1) / 2, want = calling > 0 ? 3 : 1; float top = (Y0 + y + 1) * Px; foreach (var m in SandWorld.Men) if (m != null && Awake1(m)) { Vector2 p = m.Centre; float d = Mathf.Abs(p.x - u), r = 1.5f + m.size * .5f; if (d < r && p.y > top - 1f && p.y < top + 2.5f * m.size + 1f) want = Mathf.Max(want, Mathf.RoundToInt(Depth1(m, u) * Mathf.Min(1f, (r - d) / .8f))); }
                    int have = w.Over1(cell, at, want + 1); if (have >= want) continue; int take = Mathf.Min(6, want - have + (want == 1 ? 1 : 0)); if (want - have > 6) more = true; bool first = true;
                    for (int q = 0; q < take; q++)
                    {
                        int y1 = y - q * 2; if (y1 < 1 || mat[y1 * W + x] != Pack) break; if (first) { w.Unrest(cell, at); first = false; }
                        mat[y1 * W + x] = mat[y1 * W + x + 1] = mat[(y1 - 1) * W + x] = mat[(y1 - 1) * W + x + 1] = Air; w.Lay1(cell, at - 1 - q, (Y0 + y1 - 1) * Px, null); low = Mathf.Min(low, y1 - 1); high = Mathf.Max(high, y1);
                    }
                }
            }
            if (more) stir[c] = true; if (high < 0) return; Again(x0, low, x0 + Part - 1, high);
        }
        internal static void Snap(int cell, ref int cy, ref float y0)
        {
            var b = me; if (ReferenceEquals(b, null) || !b.sleepy) return; int x = cell * 2 - X0, y = cy * 2 - Y0 + 1; if (x < 0 || x >= W) return;
            for (int k = 0; k < 4; k++) for (int s = -1; s < 2; s += 2) { int q = y + s * k * 2; if (q < 1 || q >= H - 1 || b.mat[q * W + x] != Pack || b.mat[(q + 1) * W + x] != Air) continue; cy = (Y0 + q + 1) / 2; y0 = (Y0 + q + 1) * Px; return; }
        }
        void Again(int x0, int y0, int x1, int y1)
        {
            for (int gy = Mathf.Max(0, (y0 - 3) / C); gy <= Mathf.Min(GH - 1, (y1 + 3) / C); gy++) for (int gx = Mathf.Max(0, (x0 - 3) / C); gx <= Mathf.Min(GW - 1, (x1 + 3) / C); gx++) { int c = 0; for (int b = 0; b < C; b++) for (int q = 0; q < C; q++) if (mat[(gy * C + b) * W + gx * C + q] != Air) c++; sol[gy * GW + gx] = c >= 5; }
            for (int cy = Mathf.Max(0, y0 / Part); cy <= Mathf.Min(H / Part - 1, (y1 + 3) / Part); cy++) dirty.Add(cy * (W / Part) + x0 / Part);
        }
        bool Spill(int x, int y, Vector2 v) { if ((x & 1) != 0 || (y & 1) != 0) return true; var w = SandWorld.Get(); return w.Room > 900 && w.Spawn(new Vector2((X0 + x + 1) * Px, (Y0 + y + 1) * Px), v, 4f, SandGrid.Tone(Random.Range(3, 11)), null) != null; }
        void Undermine() { if (bitten.Count == 0) return; var w = SandWorld.Get(); foreach (var b in bitten) w.Undermine((X0 + b.x0) / 2 - 1, (Y0 + b.y0) / 2 - 2, (X0 + b.x1) / 2 + 1, (Y0 + b.y1) / 2 + 3); bitten.Clear(); }
        void Strew()
        {
            var w = SandWorld.Get(); if (SandWorld.Men.Count == 0) w.sortLayer = layer; if (!strewn) return;
            for (int x = 0; x < W; x += 2) for (int y = 0; y < H; y += 2) { byte a = art[y * W + x].a; if (a < 30 || a >= 100) continue; bool first = y > 0 && mat[(y - 1) * W + x] != Air; float f = (Y0 + y) * Px; w.Lay1((X0 + x) / 2, (Y0 + y) / 2, f, first ? Physics2D.OverlapPoint(new Vector2((X0 + x + 1) * Px, f - .05f), SandWorld.SolidMask) : null); }
        }
        bool strewn;
    }

    public partial class SandWorld
    {
        internal int Over1(int x, int y, int most) { int n = 0; while (n < most && At(x, y + n) != null) n++; return n; }
        internal void Lay1(int x, int y, float y0, Collider2D under) { var g = Spawn(new Vector2((x + .5f) * S, y0 + S * .5f), Vector2.zero, 4f, SandGrid.Tone(Random.Range(3, 11)), null); if (g == null) return; g.floor = under; g.on = null; Lie(g, x, y, y0); }
        internal void Unrest(int x, int y) { var h = At(x, y); if (h != null) foreach (var g in h.g) { g.floor = null; g.on = null; } }
        internal void Undermine(int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) { var h = At(x, y); if (h == null || At(x, y - 1) != null || packed.ContainsKey(x) || Stone1((x + .5f) * S, h.y0 - .02f) || Stone1((x + .5f) * S, h.y0 - .05f)) continue; for (int i = h.g.Count - 1; i >= 0; i--) if (i < h.g.Count) Wake(h.g[i]); }
        }
    }
}
