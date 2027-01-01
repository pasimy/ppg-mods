
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class SandGrid
    {
        internal int w, h, total, count;
        internal bool[] solid, have, claimed;
        internal Color32[] col, buf;
        internal Texture2D tex;
        internal SpriteRenderer sr;
        internal Transform t;
        internal Vector2 pivot;
        internal float ppu, cost = 1f, owed;
        internal bool dirty, changed, grit;
        static readonly List<int> A = new List<int>();
        static int[] mark = new int[0];
        static readonly Color32 None = new Color32(0, 0, 0, 0);

        internal SandGrid(int w, int h, Vector2 pivot, float ppu, Transform t)
        {
            this.w = w; this.h = h; this.pivot = pivot; this.ppu = ppu; this.t = t;
            int n = w * h;
            glass = new bool[n]; split = new bool[n]; gap = new bool[n]; heat = new float[n]; solid = new bool[n]; have = new bool[n]; claimed = new bool[n]; col = new Color32[n]; buf = new Color32[n];
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
            dirty = true;
        }

        internal static SandGrid FromArt(string[] rows, Transform t, int skip = 1, float coarse = 1f)
        {
            int h = rows.Length / skip, w = rows[0].Length / skip;
            var g = new SandGrid(w, h, new Vector2(w * .5f, h * .5f), 1f / (ModAPI.PixelSize * coarse), t);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) g.Paint(x, y, rows[(h - 1 - y) * skip][x * skip], .62f);
            return g;
        }

        internal void Paint(int x, int y, char c, float keep = .3f, float dark = 0f)
        {
            int i = y * w + x;
            if (c == '.') return;
            solid[i] = true; col[i] = c >= 'y' ? Tone(c) : Shade1((c - 'a') * keep + (1f - keep) * 6.7f - dark + (Random.value - .5f) * 3.6f - (Random.value < .06f ? 2.6f : 0f)); total++;
        }

        internal static Color32 Tone(char c)
        {
            if (c == 'y') return new Color32(255, 233, 176, 255);
            if (c == 'z') return new Color32(42, 28, 14, 255);
            return Tone(c - 'a');
        }
        static Color32 Shade1(float t) { return Tone(Mathf.RoundToInt(Mathf.Clamp(t, 1f, 11f))); }
        internal static Color32 Tone(int i)
        {
            float k = Mathf.Clamp(i, 0, 11) / 11f;
            return new Color32((byte)(84 + 142 * k), (byte)(60 + 134 * k), (byte)(32 + 102 * k), 255);
        }

        internal Sprite MakeSprite()
        {
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(pivot.x / w, pivot.y / h), ppu, 0, SpriteMeshType.FullRect);
        }

        internal void Fill() { for (int i = 0; i < have.Length; i++) if (solid[i]) Set(i, true); }

        internal bool hard;
        internal bool[] gap; internal int gapN;
        internal int Full { get { return count + gapN; } }
        internal bool Held(int i) { return have[i] || gap[i]; }
        internal void Hide(int i) { if (!have[i]) return; gap[i] = true; gapN++; have[i] = false; count--; buf[i] = None; dirty = true; }
        internal void Show(int i) { if (!gap[i]) return; gap[i] = false; gapN--; have[i] = true; count++; Paint(i); }
        internal void ShowAll() { if (gapN > 0) for (int i = 0; i < gap.Length; i++) Show(i); }

        internal void Set(int i, bool on)
        {
            if (on && gap[i]) { Show(i); return; }
            if (have[i] == on || !solid[i]) return; split[i] = false;
            if (!on) { if (glass[i]) { glass[i] = false; glassN--; } heat[i] = 0f; }
            have[i] = on; count += on ? 1 : -1; buf[i] = on ? col[i] : None; dirty = changed = true;
        }

        internal void Tint(int i, Color32 c) { col[i] = c; if (have[i]) { buf[i] = c; dirty = true; } }

        internal Vector2 Local(int i) { return new Vector2((i % w + .5f - pivot.x) / ppu, (i / w + .5f - pivot.y) / ppu); }
        internal Vector2 World(int i) { return t.TransformPoint(Local(i)); }
        internal Vector2 ToCell(Vector2 world)
        {
            Vector2 p = t.InverseTransformPoint(world);
            return p * ppu + pivot;
        }

        internal void Flush()
        {
            if (!dirty || tex == null) return;
            dirty = false; tex.SetPixels32(buf); tex.Apply(false, false);
        }

        internal void Eject(int i, Vector2 vel, SiltBody owner, float clod)
        {
            if (!have[i]) return;
            Vector2 p = World(i); bool gl = glass[i]; Color32 c = gl ? GlassTone(i) : col[i];
            if (gl && !breaking && heat[i] <= .75f) { cracks.Add(i); changed = true; return; }
            Set(i, false);
            owed += cost;
            float amt = Random.value < clod ? 4f : 1f;
            if (owed < amt) { if (clod > 0f || owed < 1f) return; amt = 1f; }
            if (cost > 4f) { amt = 4f; for (int k = 0; k < 40 && owed >= 8f; k++) { owed -= 4f; var o = SandWorld.Get().Spawn(p + Random.insideUnitCircle * .6f / ppu * Mathf.Sqrt(cost), vel * Random.Range(.7f, 1.1f), 4f, c, owner); if (o != null) { o.grit = grit; o.glass = gl; } } }
            owed -= amt;
            var q = SandWorld.Get().Spawn(p, vel, amt, c, owner); if (q != null) { q.grit = grit; q.glass = gl; }
        }

        internal int Knock(Vector2 world, float r, Vector2 vel, float spread, SiltBody owner)
        {
            Vector2 c = ToCell(world); int n = 0;
            int x0 = Mathf.Max(0, (int)(c.x - r - 1)), x1 = Mathf.Min(w - 1, (int)(c.x + r + 1));
            int y0 = Mathf.Max(0, (int)(c.y - r - 1)), y1 = Mathf.Min(h - 1, (int)(c.y + r + 1));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * w + x;
                    if (!have[i]) continue;
                    float dx = x + .5f - c.x, dy = y + .5f - c.y;
                    if (dx * dx + dy * dy > r * r * (.6f + Random.value * .7f)) continue;
                    Eject(i, vel * (.4f + Random.value * .9f) + Random.insideUnitCircle * spread, owner, .25f); n++;
                }
            return n;
        }

        internal void Line(Vector2 a, Vector2 b, float r, Vector2 vel, SiltBody owner)
        {
            int n = Mathf.Clamp((int)((b - a).magnitude * ppu), 1, 40);
            for (int k = 0; k <= n; k++) Knock(Vector2.Lerp(a, b, k / (float)n), r, vel, 1.2f, owner);
        }

        internal void DropAll(Vector2 vel, float spread, SiltBody owner, float clod)
        {
            ShowAll(); if (glassN > 0) { A.Clear(); for (int i = 0; i < have.Length; i++) if (have[i] && glass[i] && heat[i] <= .75f) A.Add(i); Pieces(new List<int>(A), Middle(A), vel, 1.2f, owner); A.Clear(); } breaking = true;
            for (int i = 0; i < have.Length; i++)
                if (have[i]) Eject(i, vel + Random.insideUnitCircle * spread, owner, clod);
            breaking = false; cracks.Clear();
            if (owner != null) owner.reserve += owed;
            owed = 0f;
        }

        bool[] root; internal void Root() { root = new bool[w * h]; for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) { int i = y * w + x; if (!solid[i]) continue; bool foot = true; for (int d = 1; d < 5 && y + d < h; d++) if (!solid[i + d * w]) foot = false; if (y < 2 || foot && Down1(x, y)) { root[i] = true; if (y + 1 < h) root[i + w] = true; } break; } }
        bool Down1(int x, int y) { return y < Mathf.Min(46, h / 3) && footing > y; } internal int footing;
        internal int DropLoose(bool ground, Vector2 vel, SiltBody owner, int reach = 1)
        {
            int n = w * h, best = -1, bestN = 0, id = 0, dropped = 0;
            if (mark.Length < n) mark = new int[n];
            for (int i = 0; i < n; i++) mark[i] = 0;
            if (ground)
            {
                id = 1; A.Clear();
                if (root != null) { for (int i = 0; i < n; i++) if (root[i] && Held(i)) { mark[i] = 1; A.Add(i); } } else for (int y = 0; y < 2 && y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; if (Held(i)) { mark[i] = 1; A.Add(i); } }
                Flood(1, reach); best = 1;
            }
            else
                for (int i = 0; i < n; i++)
                {
                    if (!Held(i) || mark[i] != 0) continue;
                    A.Clear(); A.Add(i); mark[i] = ++id;
                    int m = Flood(id, reach);
                    if (m > bestN) { bestN = m; best = id; }
                }
            return Drop(best, vel, owner);
        }

        internal int DropFrom(List<int> from, Vector2 vel, SiltBody owner, int reach)
        {
            int n = w * h; if (mark.Length < n) mark = new int[n]; for (int i = 0; i < n; i++) mark[i] = 0; A.Clear(); foreach (int i in from) if (Held(i) && mark[i] == 0) { mark[i] = 1; A.Add(i); } Flood(1, reach); return Drop(1, vel, owner);
        }

        int Drop(int best, Vector2 vel, SiltBody owner)
        {
            int n = w * h, dropped = 0; List<int> gl = null; breaking = true;
            for (int i = 0; i < n; i++)
            {
                if (!Held(i) || mark[i] == best) continue; dropped++; Show(i);
                if (glass[i] && heat[i] <= .75f) { if (gl == null) gl = new List<int>(); gl.Add(i); } else Eject(i, vel + Random.insideUnitCircle * .3f, owner, .5f);
            }
            breaking = false; if (gl != null) Pieces(gl, Middle(gl), vel, .5f, owner); return dropped;
        }

        int Flood(int id, int reach)
        {
            int m = 0;
            while (A.Count > 0)
            {
                int i = A[A.Count - 1]; A.RemoveAt(A.Count - 1); m++;
                int x = i % w, y = i / w;
                for (int dy = -reach; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        int X = x + dx, Y = y + dy;
                        if (X < 0 || Y < 0 || X >= w || Y >= h) continue;
                        int j = Y * w + X;
                        if (Held(j) && mark[j] == 0) { mark[j] = id; A.Add(j); }
                    }
            }
            return m;
        }

        internal void Boxes(List<BoxCollider2D> L, GameObject go, int step, PhysicsMaterial2D mat)
        {
            int W = (w + step - 1) / step, H = (h + step - 1) / step, used = 0;
            var on = new bool[W * H];
            for (int Y = 0; Y < H; Y++)
                for (int X = 0; X < W; X++)
                {
                    int n = 0, m = 0;
                    for (int y = Y * step; y < Y * step + step && y < h; y++)
                        for (int x = X * step; x < X * step + step && x < w; x++) { m++; if (Held(y * w + x)) n++; }
                    on[Y * W + X] = n * 2 >= m && n > 0;
                }
            for (int Y = 0; Y < H; Y++)
                for (int X = 0; X < W; X++)
                {
                    if (!on[Y * W + X]) continue;
                    int x2 = X; while (x2 + 1 < W && on[Y * W + x2 + 1]) x2++;
                    int y2 = Y; bool go2 = true;
                    while (go2 && y2 + 1 < H) { for (int x = X; x <= x2; x++) if (!on[(y2 + 1) * W + x]) { go2 = false; break; } if (go2) y2++; }
                    for (int y = Y; y <= y2; y++) for (int x = X; x <= x2; x++) on[y * W + x] = false;
                    BoxCollider2D b;
                    if (used < L.Count) b = L[used]; else { b = go.AddComponent<BoxCollider2D>(); L.Add(b); }
                    used++;
                    float ax = X * step, bx = Mathf.Min(w, (x2 + 1) * step), ay = Y * step, by = Mathf.Min(h, (y2 + 1) * step);
                    b.size = new Vector2((bx - ax) / ppu, (by - ay) / ppu);
                    b.offset = new Vector2(((ax + bx) * .5f - pivot.x) / ppu, ((ay + by) * .5f - pivot.y) / ppu);
                    b.sharedMaterial = mat; b.enabled = true;
                }
            for (int i = used; i < L.Count; i++) L[i].enabled = false;
            changed = false;
        }


        internal bool[] glass, split; internal float[] heat; internal int glassN; readonly List<int> hot = new List<int>(), cracks = new List<int>(); bool breaking;

        Color32 GlassTone(int i)
        {
            if (split[i]) return new Color32(244, 252, 246, 245);
            int x = i % w, y = i / w; bool edge = x == 0 || x == w - 1 || y == 0 || y == h - 1 || !glass[i - 1] || !glass[i + 1] || !glass[i - w] || !glass[i + w];
            if ((x + y * 2 + w) % 11 < 2) return new Color32(228, 244, 232, 215);
            return edge ? new Color32(112, 156, 142, 225) : new Color32(158, 200, 184, 150);
        }
        void Paint(int i)
        {
            if (!have[i]) return; Color32 c = glass[i] ? GlassTone(i) : col[i]; float k = Mathf.Clamp01(heat[i]);
            if (k > .04f) { Color32 m = k > .7f ? new Color32(255, 240, 176, 255) : k > .35f ? new Color32(255, 170, 58, 255) : new Color32(196, 66, 26, 255); c = Mix(c, m, Mathf.Min(1f, k * 1.7f)); }
            buf[i] = c; dirty = true;
        }
        static Color32 Mix(Color32 a, Color32 b, float t) { return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t)); }

        internal void Warm(int i, float amt)
        {
            if (!have[i] || amt <= 0f) return; if (heat[i] <= 0f) hot.Add(i); heat[i] = Mathf.Min(1.25f, heat[i] + amt); if (heat[i] > .8f) split[i] = false;
            if (heat[i] >= 1f && !glass[i]) { glass[i] = true; glassN++; } Paint(i);
        }
        internal void Heat(Vector2 world, float r, float amt)
        {
            Vector2 c = ToCell(world);
            for (int y = Mathf.Max(0, (int)(c.y - r - 1)); y <= Mathf.Min(h - 1, (int)(c.y + r + 1)); y++) for (int x = Mathf.Max(0, (int)(c.x - r - 1)); x <= Mathf.Min(w - 1, (int)(c.x + r + 1)); x++)
                { float dx = x + .5f - c.x, dy = y + .5f - c.y, d = (dx * dx + dy * dy) / (r * r); if (d < 1.3f) Warm(y * w + x, amt * Mathf.Max(.25f, 1f - d * .6f) * Random.Range(.7f, 1.2f)); }
        }
        internal void Bore(Vector2 at, Vector2 dir, float r, float amt)
        {
            if (dir.sqrMagnitude < 1e-6f) return; dir = dir.normalized; float step = .5f / ppu;
            for (int k = -4; k < (w + h) * 2; k++)
            {
                Vector2 p = at + dir * (step * k), c = ToCell(p); int x = Mathf.FloorToInt(c.x), y = Mathf.FloorToInt(c.y); if (x < 0 || y < 0 || x >= w || y >= h) continue; int i = y * w + x; if (!have[i]) continue;
                if (glass[i]) { if (heat[i] < .4f) Warm(i, amt * .35f); continue; }
                Heat(p, r, amt); return;
            }
        }
        internal static bool Hot(global::Shot s, PhysicalBehaviour ph, float was) { return s.cartridge == null && ph.Temperature > was + 1f; }
        internal void Bolt(global::Shot s)
        {
            Vector2 d = -s.normal; float r = 1.7f + Mathf.Min(2.2f, s.damage * .012f); int n = 5 + (int)Mathf.Min(9f, s.damage * .05f); Knock(s.point, .9f, s.normal * 3f, 1.6f, null);
            for (int k = 0; k < n; k++) Heat(s.point + d * (k / ppu), r * (1f - k * .5f / n), 1.15f);
        }
        internal void Cool(float dt)
        {
            for (int k = hot.Count - 1; k >= 0; k--)
            {
                int i = hot[k]; if (have[i]) { float was = heat[i]; heat[i] = Mathf.Max(0f, was - dt * (glass[i] ? .3f : .25f)); Paint(i); }
                if (!have[i] || heat[i] <= 0f) { hot[k] = hot[hot.Count - 1]; hot.RemoveAt(hot.Count - 1); }
            }
        }
        static Vector2 mid0; Vector2 Middle(List<int> L) { mid0 = Vector2.zero; foreach (int i in L) mid0 += World(i); return L.Count > 0 ? mid0 / L.Count : mid0; }

        internal void Shatter(SiltBody owner)
        {
            if (cracks.Count == 0) { hard = false; return; } if (glassN == 0) { cracks.Clear(); hard = false; return; }
            int n = w * h; if (mark.Length < n) mark = new int[n]; for (int i = 0; i < n; i++) mark[i] = 0; A.Clear(); var all = new List<int>(); Vector2 o = Vector2.zero; int hit = 0; bool was = false;
            foreach (int c in cracks) if (have[c] && glass[c] && mark[c] == 0) { mark[c] = 1; A.Add(c); o += World(c); hit++; }
            cracks.Clear(); if (hit == 0) return; o /= hit;
            for (int q = 0; q < A.Count; q++)
            {
                int i = A[q], x = i % w, y = i / w; all.Add(i); was |= split[i];
                for (int dy = -1; dy < 2; dy++) for (int dx = -1; dx < 2; dx++)
                    { int X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; int j = Y * w + X; if (!have[j] || !glass[j] || heat[j] > .75f || mark[j] != 0 || all.Count + A.Count > 1200) continue; mark[j] = 1; A.Add(j); }
            }
            A.Clear();
            float blow = Mathf.Max(whack, hard ? 2.2f : Mathf.Min(4f, .7f + hit * .1f)); hard = false; whack = 0f; strain += blow;
            if (strain < 3.1f + Mathf.Sqrt(all.Count) * .22f && all.Count > 6)
            {
                Vector2 c = ToCell(o); float a = Random.value * 6.28f; int rays = Mathf.Clamp(2 + (int)blow, 3, 7); for (int r = 0; r < rays; r++, a += 6.28f / rays * Random.Range(.7f, 1.3f)) { Vector2 p = c; float b = a; int len = Random.Range(3, 10); for (int k = 0; k < len; k++) { int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y); if (x < 0 || y < 0 || x >= w || y >= h) break; int i = y * w + x; if (have[i] && glass[i]) { split[i] = true; Paint(i); } b += Random.Range(-.5f, .5f); p += new Vector2(Mathf.Cos(b), Mathf.Sin(b)); } }
                return;
            }
            strain = 0f; Foley.Play("glass", .7f, Random.Range(.9f, 1.25f));
            breaking = true; foreach (int i in all) { int x = i % w, y = i / w; for (int dy = -1; dy < 2; dy++) for (int dx = -1; dx < 2; dx++) { int X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; int j = Y * w + X; if (have[j] && !glass[j] && Random.value < .3f) Eject(j, (World(j) - o).normalized * Random.Range(.5f, 2.4f) + Random.insideUnitCircle, owner, .2f); } } breaking = false;
            Pieces(all, o, Vector2.zero, 2.6f, owner);
        }

        float whack, strain; internal void Whack(float k) { whack = Mathf.Max(whack, k); }
        internal void Crack(Vector2 world, float r) { Vector2 c = ToCell(world); for (int i = 0; i < have.Length; i++) if (have[i] && glass[i] && (new Vector2(i % w + .5f, i / w + .5f) - c).sqrMagnitude < r * r) { cracks.Add(i); changed = true; } }
        internal bool Pane(int x, int y) { if (x < 0 || y < 0 || x >= w || y >= h) return false; int i = y * w + x; return have[i] && glass[i]; }
        internal bool Glazed(Vector2 world) { Vector2 c = ToCell(world); int g = 0, n = 0; for (int y = Mathf.Max(0, (int)c.y - 2); y <= Mathf.Min(h - 1, (int)c.y + 2); y++) for (int x = Mathf.Max(0, (int)c.x - 2); x <= Mathf.Min(w - 1, (int)c.x + 2); x++) { int i = y * w + x; if (!have[i]) continue; n++; if (glass[i]) g++; } return n > 0 && g * 2 >= n; }
        internal void Burst(Vector2 v, float force) { for (int i = 0; i < have.Length; i++) heat[i] = 0f; var L = new List<int>(); for (int i = 0; i < have.Length; i++) if (have[i] && glass[i]) L.Add(i); Pieces(L, Middle(L), v, force, null); }

        void Pieces(List<int> L, Vector2 o, Vector2 v, float force, SiltBody owner)
        {
            if (L.Count == 0) return; int k = Mathf.Clamp(L.Count / (force < .9f ? 34 : 11), 1, 9); var at = new Vector2[k]; var part = new List<int>[k]; for (int i = 0; i < k; i++) { int c = L[Random.Range(0, L.Count)]; at[i] = new Vector2(c % w, c / w); part[i] = new List<int>(); }
            foreach (int i in L) { int b = 0; float bd = float.MaxValue; for (int q = 0; q < k; q++) { float d = (new Vector2(i % w, i / w) - at[q]).sqrMagnitude + Random.value * 1.5f; if (d < bd) { bd = d; b = q; } } part[b].Add(i); }
            breaking = true;
            foreach (var p in part)
            {
                if (p.Count == 0) continue; Vector2 m = Middle(p), go = v + (m - o).normalized * Random.Range(.4f, 1f) * force + Vector2.up * Random.Range(0f, force * .4f);
                if (p.Count < 4 || !Shard.Room) { foreach (int i in p) Eject(i, go + Random.insideUnitCircle * .6f, owner, 0f); continue; }
                Shard.Make(this, p, go, .7f); float n = 0f; foreach (int i in p) { n += cost * .3f; if (n >= 1f) { n -= 1f; var q = SandWorld.Get().Spawn(World(i), go * .5f + Random.insideUnitCircle * 1.1f, 1f, GlassTone(i), owner); if (q != null) q.glass = true; } Set(i, false); } owed += n;
            }
            breaking = false;
        }

        internal void Splinter(SiltBody owner) { if (glassN == 0) return; var L = new List<int>(); for (int i = 0; i < have.Length; i++) if (have[i] && glass[i]) L.Add(i); Pieces(L, Middle(L), Vector2.zero, .8f, owner); }
        internal void Vitrify() { for (int i = 0; i < have.Length; i++) if (have[i] && !glass[i]) { glass[i] = true; glassN++; } for (int i = 0; i < have.Length; i++) Paint(i); }
        internal void Crush(Vector2 v, float k) { Melted(); breaking = true; for (int i = 0; i < have.Length; i++) if (have[i]) Eject(i, v + Random.insideUnitCircle * k, null, 0f); breaking = false; }
        internal void Melted() { for (int i = 0; i < glass.Length; i++) glass[i] = false; glassN = 0; }

        internal void Free() { if (tex != null) Object.Destroy(tex); tex = null; }
    }

    public class Plan
    {
        internal float bank;
        internal struct Slot { internal SandGrid g; internal int i; internal float key; }
        internal List<Slot> slots = new List<Slot>();
        internal int next, flying; internal bool dead;
        internal void Add(SandGrid g, int i, float key) { slots.Add(new Slot { g = g, i = i, key = key }); }
        internal void Sort() { slots.Sort((a, b) => a.key.CompareTo(b.key)); }
        internal bool Done { get { return next >= slots.Count; } }
    }

    public enum GrainState { Loose, Homing }

    public class Grain
    { internal SiltBody back;
        internal GrainState st; internal float amt, age; internal int wet, k; internal bool live, still, soft, glass, grit, soaked, fused; internal float hot; internal int sheet; internal bool far; internal float blood, up; internal int rope; internal SandTide ride;
        internal SiltBody owner;
        internal SiltBody river, from;
        internal Plan plan; internal int a, b;
        internal Transform eat;
        internal Vector2 p, v;
        internal Color32 color, shown;
        internal Heap heap;
        internal Rigidbody2D on; internal Vector2 onAt; internal Vector2 was; internal int same; internal Collider2D floor;
    }

    public class Heap { internal bool thin; internal int x, y; internal float amt, y0; internal readonly List<Grain> g = new List<Grain>(4); }

    public partial class SandWorld : MonoBehaviour
    {
        internal static SandWorld me;
        internal static readonly List<SiltBody> Men = new List<SiltBody>();
        internal readonly List<Grain> live = new List<Grain>();
        readonly Stack<Grain> spare = new Stack<Grain>();
        internal PhysicsMaterial2D mat;
        internal int sortLayer, sortOrder = 5; internal static int SolidMask;
        const int Max = 12000; const float Px = ModAPI.PixelSize; internal const float S = Px * 2f;
        const int Big = 12;
        int tick; bool moved = true;

        readonly Dictionary<long, Heap> heaps = new Dictionary<long, Heap>();
        readonly Dictionary<long, int> blocks = new Dictionary<long, int>();
        readonly List<long> blockList = new List<long>();
        readonly Stack<Heap> spareHeap = new Stack<Heap>();
        static readonly RaycastHit2D[] ray = new RaycastHit2D[32]; static readonly Collider2D[] near = new Collider2D[32];
        static readonly List<Grain> kicked = new List<Grain>();

        static byte[] lin;
        const int Hops = 160, Most = Max + Hops, Looks = 16; Mesh mesh; MeshRenderer mr; readonly Vector3[] vs = new Vector3[Most * 4]; readonly Color32[] cs = new Color32[Most * 4]; readonly Vector2[] uv = new Vector2[Most * 4]; readonly byte[] look = new byte[Most]; int drawn; static Texture2D grain;

        internal static SandWorld Get()
        {
            if (me == null)
            {
                var g = new GameObject("Silt sand"); g.layer = LayerMask.NameToLayer("Objects");
                me = g.AddComponent<SandWorld>();
                g.AddComponent<SiltKeys>(); Backstop.Ready();
            }
            return me;
        }

        void Awake()
        {
            mat = new PhysicsMaterial2D("sand") { friction = .72f, bounciness = 0f };
            SolidMask = LayerMask.GetMask("Bounds", "Objects");
            if (lin == null) { lin = new byte[256]; for (int i = 0; i < 256; i++) lin[i] = QualitySettings.activeColorSpace == ColorSpace.Linear ? (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.GammaToLinearSpace(i / 255f) * 255f), 0, 255) : (byte)i; }
            var probe = new GameObject("probe"); var look = probe.AddComponent<SpriteRenderer>().sharedMaterial;
            var m = new Material(look); m.mainTexture = Speckle(); Destroy(probe);
            mesh = new Mesh(); mesh.MarkDynamic();
            var tr = new int[Most * 6]; for (int i = 0; i < Most; i++) { this.look[i] = 255; Look(i, 0); }
            for (int i = 0; i < Most; i++) { int a = i * 4, b = i * 6; tr[b] = a; tr[b + 1] = a + 1; tr[b + 2] = a + 2; tr[b + 3] = a; tr[b + 4] = a + 2; tr[b + 5] = a + 3; }
            mesh.vertices = vs; mesh.uv = uv; mesh.colors32 = cs; mesh.triangles = tr;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(20000f, 20000f, 10f));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = m;
        }

        static Texture2D Speckle()
        {
            if (grain != null) return grain; grain = new Texture2D(Looks * 4, 4, TextureFormat.RGBA32, false); grain.filterMode = FilterMode.Point; grain.wrapMode = TextureWrapMode.Clamp; var px = new Color32[Looks * 16]; var r = new System.Random(7); byte[] tone = { 255, 255, 232, 214, 196, 178 };
            for (int k = 0; k < Looks; k++) for (int q = 0; q < 4; q++) { byte b = k == 0 ? (byte)255 : tone[r.Next(tone.Length)]; for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) px[(q / 2 * 2 + y) * Looks * 4 + k * 4 + q % 2 * 2 + x] = new Color32(b, b, b, 255); }
            grain.SetPixels32(px); grain.Apply(false, false); return grain;
        }
        bool Look(int i, int k)
        {
            if (look[i] == k) return false; look[i] = (byte)k; float a = (k * 4 + .5f) / (Looks * 4f), b = (k * 4 + 3.5f) / (Looks * 4f), c = .125f, d = .875f; int q = i * 4;
            uv[q] = new Vector2(a, c); uv[q + 1] = new Vector2(a, d); uv[q + 2] = new Vector2(b, d); uv[q + 3] = new Vector2(b, c); return true;
        }

        internal Grain Spawn(Vector2 p, Vector2 v, float amt, Color32 c, SiltBody owner)
        {
            if (live.Count >= Max) { if (owner != null) owner.reserve += amt; return null; }
            var g = spare.Count > 0 ? spare.Pop() : new Grain();
            g.back = null; g.live = true; g.still = false; g.st = GrainState.Loose; g.amt = amt; g.age = 0f; g.wet = 0; g.soft = g.glass = g.grit = g.soaked = g.fused = false; g.hot = 0f; g.owner = null; g.from = owner; g.river = null; g.plan = null; g.eat = null; g.far = false; g.ride = null; g.blood = Bloody(c);
            g.color = g.shown = c; g.p = p; g.v = v; g.heap = null; g.on = null; g.floor = null; g.k = Random.Range(0, 1024);
            live.Add(g); moved = true;
            return g;
        }

        static float Bloody(Color32 c) { return c.b > 60 || c.r < 40 ? c.r > c.g * 2.2f ? .4f : 0f : Mathf.Clamp01((c.r / (c.g + 1f) - 1.9f) / 3.4f); }
        internal void Stain(Vector2 p, float r, float k)
        {
            foreach (var g in live)
            {
                if (g.st != GrainState.Loose || g.grit || g.glass || g.fused || g.blood > .8f) continue; float d = (g.p - p).magnitude / r; if (d > 1f) continue; float q = k * (1f - d * d) * Random.Range(.2f, 1.2f); if (q < .12f || Random.value < d * .6f) continue;
                g.blood = Mathf.Max(g.blood, Mathf.Clamp01(q)); var c = g.color; g.color = g.shown = Color32.Lerp(c, new Color32((byte)(70 + c.r / 4), 8, 4, 255), Mathf.Min(.95f, q)); moved = true; if (g.heap != null) Fresh(g.heap.x);
            }
        }
        internal int Room { get { return Mathf.Clamp(Max - live.Count - 300, 0, 2600); } }
        internal void Remove(int k)
        {
            var g = live[k]; Wake(g); live[k] = live[live.Count - 1]; live.RemoveAt(live.Count - 1);
            if (g.plan != null) { g.plan.flying--; g.plan = null; }
            g.live = false; g.owner = null; g.river = null; g.eat = null; spare.Push(g); moved = true;
        }


        static long Key(int x, int y) { return ((long)x << 32) ^ (uint)y; }
        static int Down(float f) { return Mathf.FloorToInt(f); }
        Heap At(int x, int y) { Heap h; return heaps.TryGetValue(Key(x, y), out h) ? h : null; }
        static bool Full(Heap h, float amt) { return h != null && h.amt + amt > 4.01f; }

        void Lie(Grain g, int x, int y, float y0)
        {
            Heap h = At(x, y);
            if (h == null)
            {
                h = spareHeap.Count > 0 ? spareHeap.Pop() : new Heap(); h.x = x; h.y = y; h.amt = 0f; h.thin = false; h.y0 = y0; heaps[Key(x, y)] = h;
                long b = Key(Down(x / (float)Big), Down(y / (float)Big)); int n; blocks.TryGetValue(b, out n); blocks[b] = n + 1;
            }
            Fresh(x); int q = h.g.Count; h.g.Add(g); h.amt += g.amt; g.heap = h; if (q == 0) Changed(x); g.still = true; g.v = Vector2.zero; moved = true;
            g.p = g.amt > 1.5f ? new Vector2((x + .5f) * S, h.y0 + S * .5f) : new Vector2((x + .25f + (q & 1) * .5f) * S, h.y0 + S * (.25f + ((q >> 1) & 1) * .5f));
        }

        internal void Wake(Grain g)
        {
            if (!g.still) return; g.fused = false;
            g.still = false; g.on = null; g.floor = null; moved = true;
            var h = g.heap; g.heap = null; if (h == null) return;
            h.g.Remove(g); h.amt -= g.amt;
            int x = h.x, y = h.y; Fresh(x);
            if (h.g.Count == 0)
            {
                Changed(x); Bunker.Uncover(x);
                heaps.Remove(Key(x, y)); spareHeap.Push(h);
                long b = Key(Down(x / (float)Big), Down(y / (float)Big)); int n; if (blocks.TryGetValue(b, out n)) { if (n <= 1) blocks.Remove(b); else blocks[b] = n - 1; }
            }
            var a = At(x, y + 1); if (a == null) return;
            for (int i = a.g.Count - 1; i >= 0; i--) { if (i >= a.g.Count) continue; if (ReferenceEquals(a.g[i].floor, null)) Wake(a.g[i]); }
        }

        static bool First(Vector2 a, Vector2 b, Grain g, out RaycastHit2D hit)
        {
            int n = Physics2D.LinecastNonAlloc(a, b, ray, SolidMask);
            for (int i = 0; i < n; i++)
            {
                if (ray[i].collider.isTrigger || Surface(ray[i].collider) || ray[i].rigidbody != null && ray[i].rigidbody.bodyType == RigidbodyType2D.Kinematic && ray[i].collider.GetComponent<Beast>() != null) continue;
                var on = ray[i].rigidbody;
                if (ray[i].distance <= 0f)
                {
                    if (on != null && on.bodyType != RigidbodyType2D.Static) continue;
                    hit = ray[i]; hit.point = a; hit.normal = Vector2.up; return true;
                }
                if (on != null && (ray[i].collider.GetComponent<SiltLimb>() != null || ray[i].collider.GetComponent<SiltFist>() != null)) continue;
                hit = ray[i]; return true;
            }
            hit = default(RaycastHit2D); return false;
        }

        void Fall(Grain g, float dt)
        {
            g.v.y += Physics2D.gravity.y * dt;
            if (WaterField.Any && WaterField.Under(g.p)) { float f = WaterField.Flow(g.p.x); g.v.x += (f - g.v.x) * .12f; g.v.y = Mathf.Max(-1.1f, g.v.y * .84f); }
            Vector2 from = g.p, to = from + g.v * dt; RaycastHit2D h; bool lies = false;
            if (First(from, to, g, out h))
            {
                Vector2 n = h.normal; float into = g.v.x * n.x + g.v.y * n.y;
                Vector2 along = g.v - n * into; to = h.point + n * .008f;
                var rb = h.rigidbody;
                if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic && into < -3f) rb.AddForceAtPosition(n * into * .0022f * g.amt, h.point, ForceMode2D.Impulse);
                g.v = along * .55f - n * into * .12f;
                lies = n.y > .55f && g.v.sqrMagnitude < 1.4f;
            }
            if (g.river != null) { g.p = to; return; }
            Vector2 d = to - from; int steps = Mathf.Clamp(Mathf.CeilToInt(d.magnitude / (S * .8f)), 1, 24);
            for (int i = 1; i <= steps; i++)
            {
                Vector2 q = from + d * (i / (float)steps); int cx = Down(q.x / S), cy = Down(q.y / S);
                var c = At(cx, cy); if (!Full(c, g.amt)) continue;
                g.p = i > 1 ? from + d * ((i - 1) / (float)steps) : from; Top(g, cx, cy); return;
            }
            g.p = to; if (!lies || Clear1(g)) return;
            var body = h.rigidbody; g.floor = h.collider; g.on = body != null && body.bodyType != RigidbodyType2D.Static ? body : null; if (g.on != null) g.onAt = g.on.position;
            { int gx = Down(to.x / S), gy = Down(to.y / S); float gy0 = h.point.y; Bunker.Snap(gx, ref gy, ref gy0); var on1 = At(gx, gy); if (on1 != null && Full(on1, g.amt)) { Top(g, gx, gy); return; } Lie(g, gx, gy, gy0); }
        }

        void Top(Grain g, int x, int y)
        {
            Heap h = At(x, y); float y0 = h.y0; int up = 0;
            while (Full(h, g.amt) && up < 90) { y0 = h.y0 + S; y++; up++; h = At(x, y); }
            float side = Mathf.Abs(g.v.x) > .8f ? Mathf.Sign(g.v.x) : (g.k++ & 1) == 0 ? 1f : -1f;
            for (int t = 0; t < 2; t++, side = -side)
            {
                int nx = x + (int)side; if (At(nx, y) != null || Full(At(nx, y - 1), g.amt)) continue;
                Vector2 a = new Vector2((x + .5f) * S, y0 + S * .6f), to = new Vector2((nx + .5f) * S, y0 - S * .25f); RaycastHit2D w;
                if (First(a, to, g, out w)) continue;
                g.p = to; g.v = new Vector2(0f, -.8f); return;
            }
            Lie(g, x, y, y0);
        }

        void Press()
        {
            blockList.Clear(); foreach (var b in blocks) blockList.Add(b.Key);
            foreach (var key in blockList)
            {
                int bx = (int)(key >> 32), by = unchecked((int)(uint)(key & 0xffffffffL));
                Vector2 lo = new Vector2(bx * Big * S, by * Big * S), hi = lo + new Vector2(Big * S, (Big + 2f) * S);
                int n = Physics2D.OverlapAreaNonAlloc(lo, hi, near, SolidMask);
                for (int i = 0; i < n; i++)
                {
                    var c = near[i]; var rb = c.attachedRigidbody;
                    if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic || rb.constraints == RigidbodyConstraints2D.FreezeAll || c.isTrigger) continue;
                    bool his = false; foreach (var m in Men) if (m != null && (m.Mine(c) || m.Carries(rb))) { his = true; break; }
                    if (his) continue;
                    var bo = c.bounds; Vector2 v = rb.velocity; float sp = v.magnitude; kicked.Clear(); int tried = 0, hitN = 0, soft = 0; bool fast = sp > 1.5f;
                    int x0 = Mathf.Max(bx * Big, Down(bo.min.x / S)), x1 = Mathf.Min(bx * Big + Big - 1, Down(bo.max.x / S));
                    int y0 = Mathf.Max(by * Big, Down(bo.min.y / S) - (fast ? 3 : 0)), y1 = Mathf.Min(by * Big + Big - 1, Down(bo.max.y / S));
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            if (((x + y) & 1) != 0 && !fast) continue; if (y * S > bo.min.y - S && ((x + y) & 1) == 0) tried++;
                            var h = At(x, y); if (h == null) continue; if (fast) { Vector2 at = new Vector2((x + .5f) * S, h.y0 + S * .5f); if (!Soft(x, h.y0) && !packed.ContainsKey(x) && (c.OverlapPoint(at) || c.OverlapPoint(at + Vector2.up * S * 1.4f) || At(x, y + 1) == null && c.OverlapPoint(at + Vector2.up * S * 2.8f))) kicked.AddRange(h.g); if (((x + y) & 1) != 0) continue; } if ( !c.OverlapPoint(new Vector2((x + .5f) * S, h.y0 + S * .5f))) continue;
                            hitN++; if (Soft(x, h.y0)) soft++;
                        }
                    if (kicked.Count > 0) { float ch = Mathf.Clamp01((sp - 1f) * .2f), up1 = Mathf.Min(5.5f, .8f + sp * .55f); Vector2 fly = Vector2.ClampMagnitude(v, 9f); bool pane = false; foreach (var g in kicked) if (g.fused) pane = true; if (pane) { if (sp * Mathf.Clamp(rb.mass * 1.6f, .3f, 1.5f) > 6.5f) Smash(c.bounds.center - new Vector3(0f, c.bounds.extents.y, 0f), .22f + sp * .012f, v * .25f); } foreach (var g in kicked) if (g.still && !g.fused && Random.value < ch) { Wake(g); g.v = new Vector2(fly.x * Random.Range(.3f, .95f) + Random.Range(-.7f, .7f), Mathf.Max(0f, fly.y) * .4f + up1 * Random.Range(.15f, 1f)); } }
                    if (hitN == 0) continue;
                    float deep = Mathf.Min(1f, hitN * 1.4f / Mathf.Max(4f, tried));
                    if (soft > 0) { Drown(c, rb, v, deep); continue; }
                    if (deep > .75f && sp < 2.4f) { rb.velocity = v * .4f; rb.angularVelocity *= .4f; rb.AddForce(Physics2D.gravity * (-rb.mass * rb.gravityScale)); if (c.gameObject.name.Contains("Head")) { var hd = c.GetComponent<LimbBehaviour>(); if (hd != null && hd.Person != null) hd.Person.OxygenLevel = Mathf.Max(0f, hd.Person.OxygenLevel - .003f); } continue; }
                    rb.velocity = v * (1f - .16f * deep); rb.angularVelocity *= 1f - .2f * deep;
                    rb.AddForce(Physics2D.gravity * (-rb.mass * rb.gravityScale * .9f * deep));
                }
            }
        }


        static GameObject top1; internal static IEnumerable<GameObject> Tops { get { yield return top1; yield return top2; } } const int Deep = 3, Laid = 5;
        class Stretch { internal readonly List<EdgeCollider2D> e = new List<EdgeCollider2D>(); internal int due = -1, at = -99; }
        readonly Dictionary<int, Stretch> laid = new Dictionary<int, Stretch>(); readonly List<int> due = new List<int>();
        readonly List<Vector2> line = new List<Vector2>(); readonly List<int> lows = new List<int>(); bool wasQuick;
        internal static bool Surface(Collider2D c) { return !ReferenceEquals(top1, null) && c.gameObject == top1 || !ReferenceEquals(top2, null) && c.gameObject == top2 || SandBlock.Is(c); }

        void Changed(int x) { Mark(Down(x / (float)Big)); int m = x - Down(x / (float)Big) * Big; if (m < 3) Mark(Down(x / (float)Big) - 1); else if (m > Big - 3) Mark(Down(x / (float)Big) + 1); }
        void Mark(int b) { Stretch s; if (!laid.TryGetValue(b, out s)) laid[b] = s = new Stretch(); if (s.due < 0) { s.due = tick; due.Add(b); } }

        void Lay()
        {
            bool q = !ReferenceEquals(quickBy, null); if (q || wasQuick) { if (tick % 10 == 0 || !q) foreach (var b in laid) if ((b.Key + 1) * Big * S > ql - 1f && b.Key * Big * S < qr + 1f && b.Value.due < 0) { b.Value.due = tick; due.Add(b.Key); } } if (wasQuick && !q) NotFirm(); wasQuick = q;
            int done = 0; for (int i = 0; i < due.Count && done < Laid; i++)
            {
                int b = due[i]; var s = laid[b]; if (tick - s.at < 7) continue;
                due.RemoveAt(i--); s.due = -1; s.at = tick; done++; Run(b, s);
            }
        }

        bool Column(int x, int y, out float high, out float low)
        {
            high = low = 0f; int until; if (open.Count > 0 && open.TryGetValue(x, out until)) { if (until > tick) return false; open.Remove(x); } SandBlock pk; if (packed.Count > 0 && packed.TryGetValue(x, out pk) && pk != null && pk.Core(x)) return false; int n = 0, gap = 0; Heap a = null, b = null; for (int i = 0; i < 90 && gap < 2; i++) { var h = At(x, y + i); if (h == null) { if (n > 0) gap++; else if (i > Big) break; continue; } gap = 0; n++; if (a == null) a = h; b = h; }
            if (n < Deep || a == null || Soft(x, b.y0)) return false; var g = a.g[0]; if (!ReferenceEquals(g.on, null)) return false;
            low = a.y0; high = b.y0 - S * .6f; return true;
        }

        void Run(int bx, Stretch s)
        {
            lows.Clear(); foreach (var k in blocks) if ((int)(k.Key >> 32) == bx) lows.Add(unchecked((int)(uint)(k.Key & 0xffffffffL))); lows.Sort(); int used = 0;
            for (int i = 0; i < lows.Count; i++)
            {
                if (i > 0 && lows[i] == lows[i - 1] + 1) continue; int y = lows[i] * Big; line.Clear(); float pl = 0f;
                for (int x = bx * Big; x <= bx * Big + Big; x++)
                {
                    float h, l, ha, la, hb, lb; bool on = Column(x, y, out h, out l); float px = (x + .5f) * S;
                    if (!on) { if (line.Count > 0) { line.Add(new Vector2(px, pl)); Edge(s, ref used); } continue; }
                    bool a = Column(x - 1, y, out ha, out la), b = Column(x + 1, y, out hb, out lb); if (a && b) h = (ha + h * 2f + hb) * .25f;
                    if (!a && line.Count == 0) line.Add(new Vector2(px - S, l)); line.Add(new Vector2(px, h)); pl = l;
                }
                Edge(s, ref used);
            }
            for (int i = used; i < s.e.Count; i++) s.e[i].enabled = false;
        }

        void Edge(Stretch s, ref int used)
        {
            if (line.Count < 2) { line.Clear(); return; }
            if (top1 == null)
            {
                top1 = new GameObject("Silt sand top", typeof(Optout)); top1.layer = LayerMask.NameToLayer("Objects"); var p = top1.AddComponent<PlatformEffector2D>(); p.useOneWay = true; p.surfaceArc = 172f; p.useSideFriction = false; p.useSideBounce = false;
            }
            EdgeCollider2D e; if (used < s.e.Count) e = s.e[used]; else { e = top1.AddComponent<EdgeCollider2D>(); e.usedByEffector = true; e.sharedMaterial = mat; e.edgeRadius = .02f; s.e.Add(e); }
            used++; e.points = line.ToArray(); e.enabled = true; line.Clear();
        }


        internal void Fly(Grain g) { Wake(g); g.far = false; g.ride = null; g.river = null; g.st = GrainState.Homing; g.age = 0f; }

        internal bool Send(Grain g, Plan p)
        {
            int a = p.next; if (a >= p.slots.Count) return false; p.bank += g.amt;
            while (p.next < p.slots.Count && p.bank > 0f)
            {
                var s = p.slots[p.next]; p.next++;
                if (s.g.Held(s.i)) continue;
                p.bank -= s.g.cost;
            }
            if (p.next == a) { Fly(g); g.eat = p.slots[a].g.t; return true; }
            g.plan = p; g.a = a; g.b = p.next; p.flying++;
            Fly(g); return true;
        }

        internal void Release(Grain g)
        {
            if (g.plan != null) { g.plan.flying--; g.plan = null; }
            if (!ReferenceEquals(g.ride, null)) { g.ride.Off(g); g.ride = null; } g.eat = null; g.owner = null; g.st = GrainState.Loose; g.age = 0f; g.v *= .5f;
        }

        bool Cliff(Grain g)
        {
            var h = g.heap; if (h == null || g.fused || packed.ContainsKey(h.x) || !ReferenceEquals(g.floor, null) || At(h.x, h.y + 1) != null) return false;
            return Drop1(h.x - 1, h.y) || Drop1(h.x + 1, h.y);
        }
        static readonly Collider2D[] beside = new Collider2D[8];
        bool Drop1(int x, int y)
        {
            if (At(x, y - 1) != null || At(x, y) != null) return false;
            for (int k = 0; k < 2; k++) { int n = Physics2D.OverlapPointNonAlloc(new Vector2((x + .5f) * S, (y - k + .4f) * S), beside, SolidMask); for (int i = 0; i < n; i++) { if (beside[i].isTrigger || Surface(beside[i])) continue; var r = beside[i].attachedRigidbody; if (r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll) return false; } } return true;
        }

        internal void Stir(GameObject o)
        {
            foreach (var g in live) if (g.still && !ReferenceEquals(g.floor, null) && (g.floor == null || g.floor.gameObject == o) && !Holds(g)) Wake(g);
        }
        bool Holds(Grain g)
        {
            if (g.heap == null) return false; float x = (g.heap.x + .5f) * S, y = g.heap.y0;
            for (int k = 0; k < 6; k++)
            {
                int n = Physics2D.OverlapPointNonAlloc(new Vector2(x + (k % 3 == 0 ? 0f : k % 3 == 1 ? -S * .4f : S * .4f), y - (k < 3 ? .015f : .045f)), under, SolidMask);
                for (int i = 0; i < n; i++) { var c = under[i]; if (c.isTrigger || Surface(c)) continue; var r = c.attachedRigidbody; if (r != null && r.bodyType != RigidbodyType2D.Static) continue; g.floor = c; g.on = null; return true; }
            }
            return false;
        }
        static readonly Collider2D[] under = new Collider2D[16];

        static bool Gone(Grain g)
        {
            if (!ReferenceEquals(g.floor, null) && (g.floor == null || !g.floor.enabled)) return true;
            return !ReferenceEquals(g.on, null) && (g.on == null || !g.on.simulated || (g.on.position - g.onAt).sqrMagnitude > .0004f);
        }

        void FixedUpdate()
        {
            if (Clock.Halt) return;
            tick++; float dt = Time.fixedDeltaTime; Subside(); Slides(dt);
            for (int i = Men.Count - 1; i >= 0; i--) if (Men[i] == null) Men.RemoveAt(i);
            Spread(dt);
            for (int k = live.Count - 1; k >= 0; k--)
            {
                var g = live[k]; g.age += dt;
                if (g.st == GrainState.Homing) { moved = true; if (Home(g, dt)) Remove(k); continue; }
                if (!g.still) { moved = true; Fall(g, dt); }
                if (((k + tick) & 3) == 0 && g.wet == 0 && (g.soft || quickBy != null)) Ripple(g);
                if (g.still && ((k + tick) & 7) == 0 && g.same < 6 && Cliff(g)) { if ((g.p - g.was).sqrMagnitude < .006f) g.same++; else { g.same = 1; g.was = g.p; } if (g.same < 6) { float to = Drop1(g.heap.x - 1, g.heap.y) ? -1f : 1f; Wake(g); g.v = new Vector2(to * .75f, .1f); } }
                if (((k + tick) & 31) != 0) continue;
                if (g.grit && g.still && g.age > (live.Count > 3500 ? 12f : 45f) && Random.value < .1f) { Remove(k); continue; }
                if (g.glass && !g.fused && g.still && g.age > 14f && Random.value < .12f) { g.glass = false; g.color = g.shown = SandGrid.Tone(Random.Range(4, 10)); moved = true; }
                if (g.still) { if (Gone(g) && !Holds(g)) Wake(g); }
                if (g.p.y < -900f || Mathf.Abs(g.p.x) > 4000f || g.p.y > 4000f) { Remove(k); continue; }
                if (WaterField.Any && WaterField.Under(g.p)) { g.shown = new Color32((byte)(g.color.r * .6f), (byte)(g.color.g * .62f), (byte)(g.color.b * .62f), 255); if (!g.soaked) { g.soaked = true; moved = true; } }
                else if (g.soaked) { g.soaked = false; g.shown = g.color; moved = true; }
                if (WaterBehaviour.IsPointUnderWater(g.p))
                {
                    g.wet++; moved = true; g.v *= .4f;
                    g.shown = new Color32((byte)(g.color.r * .55f), (byte)(g.color.g * .55f), (byte)(g.color.b * .55f), (byte)Mathf.Max(60, 255 - g.wet * 40));
                    if (g.wet > 4) Remove(k);
                }
                else if (g.wet > 0) { g.wet = 0; g.shown = g.color; moved = true; }
            }
            Kiln(); if ((tick & 1) == 0 && blocks.Count > 0) Press();
            Lay();
        }

        bool Home(Grain g, float dt)
        {
            if (!ReferenceEquals(g.ride, null)) { if (g.ride == null || g.owner == null) { Release(g); return false; } if (!g.ride.Move(g, dt)) return false; g.ride.Off(g); Land(g); return true; }
            Vector2 to;
            if (g.plan != null)
            {
                if (g.plan.dead) { Release(g); return false; }
                var s = g.plan.slots[g.a];
                if (s.g.t == null) { Release(g); return false; }
                to = s.g.World(s.i);
            }
            else if (g.eat != null) to = g.eat.position;
            else { Release(g); return false; }
            Vector2 d = to - g.p; float m = d.magnitude; if (g.far && Mathf.Abs(d.x) > 1.2f) d.y += Mathf.Min(3.2f, Mathf.Abs(d.x) * .4f);
            float sp = Mathf.Clamp(3.5f + m * 3.5f + g.age * 5f, 3.5f, 26f);
            if (m < sp * dt + .02f || g.age > 3f && m < 1.5f) { Land(g); return true; }
            if (g.age > 6f) { if (g.plan != null) { Land(g); return true; } Release(g); return false; }
            if (!g.far && g.age < .7f && Mathf.Abs(d.x) > .35f && d.y > .1f) d.y *= .12f;
            g.v = Vector2.Lerp(g.v, d.normalized * sp, .2f + Mathf.Min(.6f, g.age * .5f));
            g.p += g.v * dt;
            return false;
        }

        void Land(Grain g)
        {
            if (g.plan == null) { if (g.owner != null) g.owner.reserve += g.amt; return; }
            float left = g.amt;
            for (int i = g.a; i < g.b; i++)
            {
                var s = g.plan.slots[i];
                if (s.g.Held(s.i)) continue;
                s.g.Set(s.i, true); left -= s.g.cost;
            }
            if (g.owner != null) g.owner.reserve += left;
        }

        void LateUpdate()
        {
            hops.Clear(); foreach (var m in Men) if (m != null) m.Hop(hops); if (hops.Count > 0 || hopped) moved = true; hopped = hops.Count > 0; if (Old) { LateOld(); return; } if (wasOld) { wasOld = false; bool any = false; for (int i = 0; i < Most; i++) any |= Look(i, 0); if (any) mesh.uv = uv; moved = true; Refresh(); } Dunes(); if (!moved || mesh == null) return;
            moved = false; mr.sortingLayerID = sortLayer; mr.sortingOrder = sortOrder + 2;
            float ahead = Mathf.Clamp(Time.time - Time.fixedTime, 0f, .03f); int n = 0, room = Most - hops.Count - live.Count;
            for (int i = 0; i < live.Count; i++)
            {
                var g = live[i]; if (g.still && g.heap != null && !g.heap.thin && !g.glass && !g.grit && g.wet == 0 && g.hot <= 0f) continue; if (g.still && (g.fused || g.hot > 0f)) { if (g.sheet != sheet || g.heap == null || g.heap.thin) Pane(ref n, g); continue; } float x = g.p.x, y = g.p.y; bool big = g.amt > 1.5f && !g.glass; if (!g.still) { x += g.v.x * ahead; y += g.v.y * ahead; }
                if (g.river != null && Under(x, y)) continue; var c = g.shown; if (!ReferenceEquals(g.ride, null) && (g.up >= 0f || Under(x, y))) continue;
                if (!big || room < 4) { Speck1(ref n, x, y, big ? Px * .9f : Px * .5f, c); continue; }
                float go = Mathf.Min(1f, Mathf.Abs(g.v.x) + Mathf.Abs(g.v.y)) * .35f + .75f; for (int q = 0; q < 4; q++) { float u = Noise(g.k + q * 7, q + 3), w = Noise(q + 11, g.k * 3 + q); float m = .84f + .3f * Noise(g.k, q + 40); Speck1(ref n, x + ((q & 1) - .5f + (u - .5f) * .9f) * S * .5f * go, y + ((q >> 1) - .5f + (w - .5f) * .9f) * S * .5f * go, Px * (.4f + .14f * u), new Color32((byte)Mathf.Min(255f, c.r * m), (byte)Mathf.Min(255f, c.g * m), (byte)Mathf.Min(255f, c.b * m), c.a)); } room -= 3;
            }
            for (int h = 0; h < hops.Count && n < Most; h++) Speck1(ref n, hops[h].p.x, hops[h].p.y, Px * .5f, hops[h].c);
            for (int i = n * 4; i < drawn * 4; i++) vs[i] = Vector3.zero;
            drawn = n; mesh.vertices = vs; mesh.colors32 = cs;
        }


        internal static bool Old; bool wasOld;
        void Refresh() { foreach (var b in blocks) fresh.Add((int)(b.Key >> 32)); easing = true; if (duneR != null) duneR.enabled = crestR.enabled = true; }
        void LateOld()
        {
            if (!wasOld) { wasOld = moved = true; if (duneR != null) duneR.enabled = crestR.enabled = false; } if (!moved || mesh == null) return; moved = false; mr.sortingLayerID = sortLayer; mr.sortingOrder = sortOrder; bool relook = false; float ahead = Mathf.Clamp(Time.time - Time.fixedTime, 0f, .03f); int n = 0;
            for (int i = 0; i < live.Count && n < Most; i++)
            {
                var g = live[i]; if (g.still && (g.fused || g.hot > 0f)) { if (Look(n, 0)) relook = true; Pane(ref n, g); continue; } float x = g.p.x, y = g.p.y; if (!g.still) { x += g.v.x * ahead; y += g.v.y * ahead; } if (g.river != null && Under(x, y)) continue; if (!ReferenceEquals(g.ride, null) && g.up >= 0f) continue;
                bool big = g.amt > 1.5f && !g.glass && g.river == null; if (Look(n, big ? 1 + g.k % (Looks - 1) : 0)) relook = true; var c = g.shown; if (big) c = new Color32((byte)Mathf.Min(255f, c.r * 1.12f), (byte)Mathf.Min(255f, c.g * 1.12f), (byte)Mathf.Min(255f, c.b * 1.12f), c.a); Speck1(ref n, x, y, g.amt > 1.5f ? Px : g.river != null ? Px * .9f : Px * .5f, c);
            }
            for (int h = 0; h < hops.Count && n < Most; h++) { if (Look(n, 0)) relook = true; Speck1(ref n, hops[h].p.x, hops[h].p.y, Px * .5f, hops[h].c); }
            for (int i = n * 4; i < drawn * 4; i++) vs[i] = Vector3.zero; drawn = n; if (relook) mesh.uv = uv; mesh.vertices = vs; mesh.colors32 = cs;
        }

        void Speck1(ref int n, float x, float y, float r, Color32 c) { if (n >= Most) return; int a = n++ * 4; vs[a] = new Vector3(x - r, y - r, 0f); vs[a + 1] = new Vector3(x - r, y + r, 0f); vs[a + 2] = new Vector3(x + r, y + r, 0f); vs[a + 3] = new Vector3(x + r, y - r, 0f); cs[a] = cs[a + 1] = cs[a + 2] = cs[a + 3] = new Color32(lin[c.r], lin[c.g], lin[c.b], c.a); }
        internal struct Speck { internal Vector2 p; internal Color32 c; } readonly List<Speck> hops = new List<Speck>(); bool hopped;

        internal void Pack(SandGrid g, SiltBody who)
        {
            for (int k = live.Count - 1; k >= 0; k--)
            {
                var q = live[k]; if (q.st != GrainState.Loose) continue;
                Vector2 c = g.ToCell(q.p); if (c.x < -3f || c.y < -3f || c.x > g.w + 3f || c.y > g.h + 3f) continue;
                who.reserve += q.amt; Remove(k);
            }
        }

        internal void Within(SandGrid g, SiltBody who, float[] bed = null) { for (int k = live.Count - 1; k >= 0; k--) { var q = live[k]; if (q.st != GrainState.Loose || q.river != null || q.grit || q.glass || q.age < 3f && !q.still || q.age < 1f) continue; Vector2 c = g.ToCell(q.p); int x = Mathf.FloorToInt(c.x), y = Mathf.FloorToInt(c.y); if (x < 0 || y < 0 || x >= g.w || y >= g.h || !g.have[y * g.w + x] || bed != null && x < bed.Length && q.p.y < bed[x] + S * 1.5f) continue; who.reserve += q.amt; who.crumbs += q.amt; Remove(k); } }
        static readonly List<Grain> found = new List<Grain>();
        internal List<Grain> Highest(Vector2 p, float far)
        {
            rank.Clear(); foreach (var g in live) { if (g.st != GrainState.Loose || g.wet > 0 || g.soaked || g.glass || g.grit || g.river != null || Mathf.Abs(g.p.x - p.x) > far || Mathf.Abs(g.p.y - p.y) > Mathf.Max(2.2f, far * .8f) || g.heap != null && packed.Count > 0 && packed.ContainsKey(g.heap.x)) continue; rank.Add(new Rank { g = g, k = g.p.y * -4.5f + Mathf.Abs(g.p.x - p.x) * .22f + (g.k & 31) * .008f }); }
            rank.Sort((a, b) => a.k.CompareTo(b.k)); var L = new List<Grain>(rank.Count); foreach (var q in rank) L.Add(q.g); return L;
        }
        internal float Level(float x, float floor, HashSet<Grain> but) { int cx = Down(x / S), y = Down(floor / S), n = 0; for (int i = -1; i < 60; i++) { var h = At(cx, y + i); if (h == null) { if (i > 0) break; continue; } bool stays = but == null; if (!stays) foreach (var g in h.g) if (!but.Contains(g)) { stays = true; break; } if (stays) n++; } return n * S; }
        static readonly List<Grain> joined = new List<Grain>();
        internal List<Grain> Joined(Vector2 p, float far, bool walls = false)
        {
            joined.Clear(); foreach (var g in live) { if (g.st != GrainState.Loose || g.wet > 0 || g.soaked || g.glass || g.grit || g.river != null || Mathf.Abs(g.p.x - p.x) > far) continue; bool wall = Packed1(g); if (wall ? !walls || !packed[g.heap.x].Spare(p) : Mathf.Abs(g.p.y - p.y) > 1.7f) continue; joined.Add(g); }
            joined.Sort((a, b) => Mathf.Abs(a.p.x - p.x).CompareTo(Mathf.Abs(b.p.x - p.x))); found.Clear(); float l = p.x - .5f, r = p.x + .5f;
            foreach (var g in joined) { if (g.p.x < l - .8f || g.p.x > r + .8f) continue; if (g.p.x < l) l = g.p.x; else if (g.p.x > r) r = g.p.x; found.Add(g); } return found;
        }
        readonly Dictionary<int, float> tops = new Dictionary<int, float>(); struct Rank { internal Grain g; internal float k; } readonly List<Rank> rank = new List<Rank>();
        internal void Layers(List<Grain> L, Vector2 p, float feet)
        {
            tops.Clear(); rank.Clear(); foreach (var g in L) if (g.heap != null) { float y; if (!tops.TryGetValue(g.heap.x, out y) || g.p.y > y) tops[g.heap.x] = g.p.y; }
            foreach (var g in L) { float x = Mathf.Abs(g.p.x - p.x), k = x * .55f + (g.k & 31) * .006f; if (g.heap != null) { k += (tops[g.heap.x] - g.p.y) * 4.5f; if (x < feet) k += 40f - x; if (Packed1(g)) k += 4f; } rank.Add(new Rank { g = g, k = k }); }
            rank.Sort((a, b) => a.k.CompareTo(b.k)); L.Clear(); foreach (var q in rank) L.Add(q.g);
        }
        bool Packed1(Grain g) { SandBlock b; return g.heap != null && packed.Count > 0 && packed.TryGetValue(g.heap.x, out b) && b != null; }
        internal List<Grain> Afar(Vector2 p, float r)
        {
            var L = new List<Grain>(); foreach (var g in live) { if (g.st != GrainState.Loose || !g.still || g.wet > 0 || g.glass || g.grit || g.river != null || g.owner != null || Mathf.Abs(g.p.x - p.x) > r || Mathf.Abs(g.p.y - p.y) > 9f || Packed1(g) && !packed[g.heap.x].Spare(p)) continue; L.Add(g); }
            Layers(L, p, .3f); return L;
        }
        internal List<Grain> Near(Vector2 p, float r, bool walls = false)
        {
            found.Clear();
            foreach (var g in live)
            {
                if (g.st != GrainState.Loose || g.wet > 0 || g.glass || g.grit || Packed1(g) && (!walls || !packed[g.heap.x].Spare(p))) continue;
                if ((g.p - p).sqrMagnitude < r * r) found.Add(g);
            }
            found.Sort((x, y) => (x.p - p).sqrMagnitude.CompareTo((y.p - p).sqrMagnitude));
            return new List<Grain>(found);
        }


        readonly Dictionary<int, int> open = new Dictionary<int, int>();
        internal float Over(float x, float floor) { return floor + Bed(x, floor) * S; }
        internal void Open(float x, float r)
        {
            for (int c = Down((x - r) / S); c <= Down((x + r) / S); c++) open[c] = tick + 14;
            for (int b = Down((x - r) / S / Big); b <= Down((x + r) / S / Big); b++) { Stretch s; if (!laid.TryGetValue(b, out s)) continue; bool was = false; foreach (var e in s.e) if (e.enabled) { was = true; e.enabled = false; } if (was) s.at = -99; Mark(b); }
        }
        internal void Splash(float x, float floor, float r, float hard) { Bulge(x, floor, r, Mathf.Min(6.5f, 1.6f + hard * .55f), 0f, 1f); foreach (var g in kicked) if (!g.still) g.v = new Vector2((g.p.x - x) / r * hard * .3f + Random.Range(-.7f, .7f), g.v.y * Random.Range(.5f, 1.15f)); }

        internal void Carry(float x, float floor, float v) { int cx = Down(x / S), y = Down(floor / S); if (packed.ContainsKey(cx)) return; Heap t = null; for (int i = -1; i < 60; i++) { var h = At(cx, y + i); if (h != null) t = h; else if (i > 0) break; } if (t == null || t.g.Count == 0) return; var g = t.g[t.g.Count - 1]; if (g.river != null || g.fused) return; Wake(g); g.v = new Vector2(v, Random.Range(.3f, .9f)); }


        internal readonly Dictionary<int, SandBlock> packed = new Dictionary<int, SandBlock>();
        internal static int Cell(float x) { return Down(x / S); }
        internal int Tall(int x, float floor, out float top) { int y = Down(floor / S), n = 0; top = floor; for (int i = -1; i < 110; i++) { var h = At(x, y + i); if (h != null) { n++; top = h.y0 + S; } else if (i > 0) break; } return n; }
        internal void Stack(int x, float floor, Collider2D under, Grain g)
        {
            int y = Down(floor / S), last = -99; float y0 = floor; Heap t = null; for (int i = -1; i < 110; i++) { var h = At(x, y + i); if (h != null) { last = y + i; t = h; y0 = h.y0 + S; } else if (i > 0) break; }
            Wake(g); g.river = null; g.age = 0f; if (t != null && t.amt < 1.9f && !Full(t, g.amt)) { Lie(g, x, last, t.y0); return; } if (last == -99) { last = y - 1; g.floor = under; g.on = null; } Lie(g, x, last + 1, y0);
        }
        internal Grain Lid(int x, float floor) { int y = Down(floor / S); Heap t = null; for (int i = -1; i < 110; i++) { var h = At(x, y + i); if (h != null) t = h; else if (i > 0) break; } return t == null || t.g.Count == 0 ? null : t.g[t.g.Count - 1]; }
        internal bool Off(int x, float floor, float side, float edge)
        {
            int y = Down(floor / S); Heap t = null; for (int i = -1; i < 110; i++) { var h = At(x, y + i); if (h != null) t = h; else if (i > 0) break; } if (t == null) return false;
            for (int i = t.g.Count - 1; i >= 0; i--) { if (i >= t.g.Count) continue; var g = t.g[i]; Wake(g); g.p = new Vector2(edge, g.p.y); g.v = new Vector2(side * Random.Range(.4f, 1.8f), Random.Range(0f, .8f)); } return true;
        }
        internal bool Under(float x, float y) { int cx = Down(x / S), cy = Down(y / S); return (At(cx, cy) != null || At(cx, cy - 1) != null) && (At(cx, cy + 1) != null || At(cx, cy + 2) != null); }
        internal bool Here(int x, int y) { return At(x, y) != null; }
        internal float Much(int x, int y) { var h = At(x, y); return h == null ? 0f : h.amt; }
        internal void Touched(int x) { Changed(x); }
        internal void Loosen(int x, int y, Vector2 v) { var h = At(x, y); if (h == null) return; for (int i = h.g.Count - 1; i >= 0; i--) { if (i >= h.g.Count) continue; var g = h.g[i]; Wake(g); g.v = v * Random.Range(.4f, 1.2f) + Random.insideUnitCircle * .8f; } }

        static readonly List<Grain> skim = new List<Grain>(); static readonly List<float> how = new List<float>();
        internal List<Grain> Skim(Vector2 at, float inner)
        {
            var L = new List<Grain>(); how.Clear(); skim.Clear();
            foreach (var g in live) { if (!g.still || g.heap == null || g.glass || g.grit || g.wet > 0 || g.river != null) continue; float d = Mathf.Abs(g.p.x - at.x); if (d < inner || d > inner + 3.4f || Mathf.Abs(g.p.y - at.y) > 3.5f || At(g.heap.x, g.heap.y + 1) != null || packed.ContainsKey(g.heap.x) || Random.value < .5f) continue; L.Add(g); }
            float x = at.x; L.Sort((a, b) => (Mathf.Abs(a.p.x - x) + (a.k & 63) * .06f).CompareTo(Mathf.Abs(b.p.x - x) + (b.k & 63) * .06f)); return L;
        }

        internal int Bed(float x, float floor)
        {
            int cx = Down(x / S), y = Down(floor / S), n = 0;
            for (int i = -1; i < 60; i++) { if (At(cx, y + i) != null) n++; else if (i > 0) break; }
            return n;
        }

        internal void Struck(Vector2 p, Vector2 n, float dmg)
        {
            float r = .1f + Mathf.Clamp(dmg * .0013f, 0f, .24f); int R = Mathf.CeilToInt(r / S); int cx = Down(p.x / S), cy = Down(p.y / S), left = 70; if (n.y < -.2f) n = -n; if (Fused(p)) Smash(p, .2f + dmg * .002f, n * 1.5f); kicked.Clear();
            for (int y = cy + R + 2; y >= cy - R; y--) for (int x = cx - R; x <= cx + R; x++) { float dx = (x - cx) * S, dy = (y - cy) * S; if (dx * dx + (dy < 0f ? dy * dy * 1.7f : dy * dy * .4f) > r * r) continue; var h = At(x, y); if (h == null || packed.ContainsKey(x)) continue; kicked.AddRange(h.g); }
            foreach (var g in kicked) { if (left-- <= 0) break; if (!g.still) continue; float dx = g.p.x - p.x, k = 1f - Mathf.Abs(dx) / (r + S); Wake(g); g.v = n * (Random.Range(1.4f, 4.6f) * (.5f + k)) + new Vector2(dx / r * Random.Range(.6f, 2.2f) + Random.Range(-.5f, .5f), Random.Range(.2f, 1.4f)); }
        }

        internal void Bulge(float x, float floor, float r, float up, float along, float chance)
        {
            int cy = Down(floor / S); kicked.Clear();
            for (int cx = Down((x - r) / S); cx <= Down((x + r) / S); cx++)
            {
                int top = -9; for (int i = -1; i < 60; i++) { if (At(cx, cy + i) != null) top = cy + i; else if (i > 0) break; }
                if (top == -9 || Random.value > chance) continue; float k = 1f - Mathf.Abs((cx + .5f) * S - x) / (r + S); 
                foreach (var g in At(cx, top).g) { g.v.y = up * k; kicked.Add(g); }
                var h = At(cx, top - 1); if (h != null && chance >= 1f) foreach (var g in h.g) { g.v.y = up * k * .7f; kicked.Add(g); }
            }
            foreach (var g in kicked) { float v = g.v.y; Wake(g); g.v = new Vector2(along + Random.Range(-.5f, .5f), v * Random.Range(.6f, 1.1f)); }
        }

        internal float TakeIn(SiltBody b, int most)
        {
            float n = 0f; for (int k = live.Count - 1; k >= 0 && most > 0; k--) if (live[k].river == b) { n += live[k].amt; b.reserve += live[k].amt; Remove(k); most--; }
            return n;
        }

        internal float Take(Vector2 p, float r, float need)
        {
            float n = 0f; foreach (var g in Near(p, r)) { if (n >= need) break; if (g.river != null) continue; n += g.amt; int k = live.IndexOf(g); if (k >= 0) Remove(k); } return n;
        }

        internal static Color32 Linear(Color32 c) { Get(); return new Color32(lin[c.r], lin[c.g], lin[c.b], c.a); }
        internal static Mesh Quads(GameObject go, int n, int layer, int order)
        {
            var probe = new GameObject("probe"); var m = new Material(probe.AddComponent<SpriteRenderer>().sharedMaterial); m.mainTexture = Texture2D.whiteTexture; Destroy(probe);
            var q = new Mesh(); q.MarkDynamic(); var uv = new Vector2[n * 4]; var tr = new int[n * 6]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(.5f, .5f);
            for (int i = 0; i < n; i++) { int a = i * 4, b = i * 6; tr[b] = a; tr[b + 1] = a + 1; tr[b + 2] = a + 2; tr[b + 3] = a; tr[b + 4] = a + 2; tr[b + 5] = a + 3; }
            q.vertices = new Vector3[n * 4]; q.uv = uv; q.triangles = tr; q.bounds = new Bounds(Vector3.zero, new Vector3(20000f, 20000f, 10f)); go.AddComponent<MeshFilter>().sharedMesh = q; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingLayerID = layer; r.sortingOrder = order; return q;
        }

        internal void Fill(float x0, float x1, System.Func<float, float> floor, System.Func<float, float> top)
        {
            for (int x = Down(x0 / S); x <= Down(x1 / S) && live.Count < Max - 1500; x++)
            {
                float u = (x + .5f) * S, f = Mathf.Max(floor(u - S * .4f), floor(u + S * .4f)); int y = Down(f / S), n = Mathf.FloorToInt((top(u) - f) / S); var under = Physics2D.OverlapPoint(new Vector2(u, f - .05f), SolidMask);
                for (int i = 0; i < n; i++) { var g = Spawn(new Vector2(u, f + (i + .5f) * S), Vector2.zero, 4f, SandGrid.Tone(Random.Range(3, 11)), null); if (g == null) return; if (i == 0) g.floor = under; Lie(g, x, y + i, f + i * S); }
            }
        }

        internal void Gone1(int k) { Remove(k); }

        internal void Sweep(Vector2 p, float r) { for (int k = live.Count - 1; k >= 0; k--) if (live[k].st == GrainState.Loose && (live[k].p - p).sqrMagnitude < r * r) Remove(k); }

        internal SiltBody quickBy; internal float ql, qr; float qy, qt, goL, goR;
        const float Patch = 2.3f; float qm;
        internal void Soften(SiltBody b, float x, float floor) { quickBy = b; ql = x - .33f; qr = x + .33f; goL = x - 1f; goR = x + 1f; qm = x; qy = floor; qt = 12f; soft1 = 0f; brim.Clear(); }
        internal void Widen(float to, float dt)
        {
            qt = 12f; if (qr > goR - .1f) goR = Mathf.Min(qm + Patch, qr + (to > qr - .2f ? 1.5f : .8f) * dt + .1f); if (ql < goL + .1f) goL = Mathf.Max(qm - Patch, ql - (to < ql + .2f ? 1.5f : .8f) * dt - .1f);
        }
        bool Sandy(float x) { int c = Down(x / S); var h = Roof(c); return h != null && At(c, h.y - 1) != null; }
        float soft1;
        void Spread(float dt)
        {
            if (ReferenceEquals(quickBy, null)) return; qt -= dt; if (quickBy == null || qt <= 0f) { quickBy = null; return; } if (tick % 5 == 0) brim.Clear(); soft1 = Mathf.Min(1f, soft1 + dt * 1.3f);
            if (qr < goR) { if (Sandy(qr + S) || Sandy(qr + S * 4f)) qr = Mathf.Min(goR, qr + 2.4f * dt); else goR = qr; } if (ql > goL) { if (Sandy(ql - S) || Sandy(ql - S * 4f)) ql = Mathf.Max(goL, ql - 2.4f * dt); else goL = ql; }
            Sinking(); if (tick % 2 != 0) return;
            for (int x = Down(ql / S) + 1; x < Down(qr / S); x++)
            {
                if (Softness(x) < .3f || Random.value < .45f) continue; Heap a = Roof(x); if (a == null || a.g.Count == 0 || packed.ContainsKey(x)) continue; float to = 0f, least = a.y0 - S * 1.5f;
                for (int k = 7; k > 0; k -= 3) for (int s = -1; s < 2; s += 2) { var h = Roof(x + s * k); float y = h == null ? Rock(x + s * k, a.y0) : h.y0; if (y < least) { least = y; to = s * k; } }
                if (to == 0f) continue; var g = a.g[a.g.Count - 1]; Wake(g); g.v = new Vector2(Mathf.Sign(to) * Random.Range(.7f, 1.9f), Random.Range(.3f, .8f));
            }
            if (Random.value < .1f + (qr - ql) * .03f) { float x = Random.Range(ql + .1f, qr - .1f); var h = Roof(Down(x / S)); if (h != null && h.g.Count > 0) { var g = h.g[h.g.Count - 1]; Wake(g); g.v = new Vector2(Random.Range(-.3f, .3f), Random.Range(.6f, 1.5f)); } }
        }
        float Rock(int x, float y) { int n = Physics2D.OverlapPointNonAlloc(new Vector2((x + .5f) * S, y + S * .5f), beside, SolidMask); for (int i = 0; i < n; i++) if (!beside[i].isTrigger && !Surface(beside[i])) return y + 1f; return y - S * 2f; }
        Heap Roof(int x) { int y = Down(qy / S); Heap top = null; for (int i = -14; i < 60; i++) { var h = At(x, y + i); if (h != null) top = h; else if (top != null) break; else if (i > 26) break; } return top; }
        float Softness(int x) { float k = Mathf.Clamp01(Mathf.Min((x + .5f) * S - ql, qr - (x + .5f) * S) / .28f); return k * k * (3f - 2f * k) * soft1; }
        readonly Dictionary<int, float> brim = new Dictionary<int, float>();
        float Wet(int x, float y)
        {
            if (ReferenceEquals(quickBy, null) || y < qy - 1f || y > qy + 3f) return 0f; float k; if (!brim.TryGetValue(x, out k)) brim[x] = k = Softness(x); return k;
        }
        bool Soft(int x, float y) { return Wet(x, y) > .35f; }
        void Ripple(Grain g)
        {
            float q = g.still && g.st == GrainState.Loose ? Mathf.Clamp01(Wet(Down(g.p.x / S), g.p.y) * (.75f + (g.k & 31) * .016f)) : 0f; bool on = q > .02f; if (!on && !g.soft) return; g.soft = on; moved = true;
            float band = Mathf.Sin(g.p.y * 24f + Mathf.Sin(g.p.x * 2.6f + tick * .02f) * 1.7f + g.p.x * 1.1f), k = 1f - q * (.2f + (band > .7f ? .13f : band * .04f)); g.shown = new Color32((byte)(g.color.r * k), (byte)(g.color.g * k * (1f - q * .07f)), (byte)(g.color.b * k * (1f - q * .16f)), 255);
        }
        static GameObject top2; readonly List<EdgeCollider2D> firm = new List<EdgeCollider2D>(); int firmN; static readonly HashSet<Collider2D> sunk = new HashSet<Collider2D>(); static readonly Collider2D[] wide = new Collider2D[256];
        void Sinking()
        {
            if ((tick & 1) == 0)
            {
                int n = Physics2D.OverlapAreaNonAlloc(new Vector2(ql - 1f, qy - 1f), new Vector2(qr + 1f, qy + 5f), wide, SolidMask);
                for (int i = 0; i < n; i++) { var c = wide[i]; var r = c.attachedRigidbody; if (r == null || r.bodyType == RigidbodyType2D.Static || Surface(c) || sunk.Contains(c)) continue; bool his = false; foreach (var m in Men) if (m != null && m.Mine(c)) his = true; if (his) continue; sunk.Add(c); foreach (var e in firm) if (e != null) Physics2D.IgnoreCollision(c, e, true); }
            }
            if (tick % 8 != 0) return; firmN = 0; line.Clear();
            for (int x = Down(ql / S) - 1; x <= Down(qr / S) + 1; x++) { var h = Soft(x, qy) && !packed.ContainsKey(x) ? Roof(x) : null; if (h == null) { Firm(); continue; } Heap a = Roof(x - 1), b = Roof(x + 1); float y = ((a ?? h).y0 + h.y0 * 2f + (b ?? h).y0) * .25f; line.Add(new Vector2((x + .5f) * S, y - S * .6f)); if (line.Count > 40) { var last = line[line.Count - 1]; Firm(); line.Add(last); } }
            Firm(); for (int i = firmN; i < firm.Count; i++) firm[i].enabled = false;
        }
        void Firm()
        {
            if (line.Count < 2) { line.Clear(); return; }
            if (top2 == null) { top2 = new GameObject("Silt firm top", typeof(Optout)); top2.layer = LayerMask.NameToLayer("Objects"); var p = top2.AddComponent<PlatformEffector2D>(); p.useOneWay = true; p.surfaceArc = 172f; p.useSideFriction = false; p.useSideBounce = false; firm.Clear(); sunk.Clear(); }
            EdgeCollider2D q; if (firmN < firm.Count) q = firm[firmN]; else { q = top2.AddComponent<EdgeCollider2D>(); q.enabled = false; q.usedByEffector = true; q.sharedMaterial = mat; q.edgeRadius = .02f; firm.Add(q); sunk.RemoveWhere(c => c == null); foreach (var c in sunk) Physics2D.IgnoreCollision(c, q, true); }
            firmN++; q.points = line.ToArray(); q.enabled = true; line.Clear();
        }
        void NotFirm() { foreach (var e in firm) if (e != null) e.enabled = false; firmN = 0; }
        void Drown(Collider2D c, Rigidbody2D rb, Vector2 v, float deep)
        {
            float hold = Mathf.Min(.45f, .2f + deep * .3f); rb.velocity = new Vector2(v.x * (1f - hold), v.y > 0f ? v.y * (1f - hold) : v.y * .9f); rb.angularVelocity *= 1f - hold;
            var l = c.GetComponent<LimbBehaviour>();
            if (l == null || l.Person == null) { rb.AddForce(Physics2D.gravity * (rb.mass * .8f)); return; }
            foreach (var o in l.Person.Limbs) if (o != null && o.PhysicalBehaviour.rigidbody.simulated) { var r = o.PhysicalBehaviour.rigidbody; r.AddForce(Physics2D.gravity * (r.mass * .5f)); }
            if (c.gameObject.name.Contains("Head")) l.Person.OxygenLevel = Mathf.Max(0f, l.Person.OxygenLevel - .006f);
        }

        internal void Clear()
        {
            for (int k = live.Count - 1; k >= 0; k--) if (live[k].st == GrainState.Loose) Remove(k);
        }

        void OnDestroy() { if (me == this) me = null; if (top1 != null) Destroy(top1); if (top2 != null) Destroy(top2); if (mesh != null) Destroy(mesh); if (dune != null) Destroy(dune); if (crest != null) Destroy(crest); }
    }
}
