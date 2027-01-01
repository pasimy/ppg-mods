
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class SandWorld
    {
        class Strip { internal float lo, hi, now, s, wide; internal bool openL, openR, wet; internal float damp; internal int mask, run, skip; internal float off, gl, hot, hotTo, hotLow; internal float bareL, bareR; internal Strip l, r; }
        readonly Dictionary<int, List<Strip>> strips = new Dictionary<int, List<Strip>>(); readonly HashSet<int> fresh = new HashSet<int>(); readonly List<int> freshNow = new List<int>(); readonly List<int> order1 = new List<int>(); readonly Dictionary<int, float> swell = new Dictionary<int, float>(); readonly List<int> swells = new List<int>();
        const int Wide1 = 9000, Lines = 14000; const float Tile = 72f * Px * .8f; Mesh dune, crest; MeshRenderer duneR, crestR; Vector3[] dv, lv; Vector2[] du; Color32[] dc, lc; int dn, ln, dWas, lWas; bool easing; float seenL = 1f, seenR = -1f; static Texture2D pattern;
        internal static Color32 Buried(float x, float y, float depth)
        {
            int a = Mathf.FloorToInt(x / Tile * 72f) % 72, b = Mathf.FloorToInt(y / Tile * 72f) % 72; if (a < 0) a += 72; if (b < 0) b += 72; var c = SandGrid.Tone(Mathf.Clamp((int)(6.6f + (Noise(a, b) - .5f) * 7f + Mathf.Sin(a * .0873f + Mathf.Sin(b * .1745f) * 2f) * 1.1f), 1, 11));
            float k = Mathf.Clamp01(depth / 1.35f); k = .02f + .52f * Mathf.Pow(k, .8f); return new Color32((byte)(c.r * (1f - k * .93f)), (byte)(c.g * (1f - k * .96f)), (byte)(c.b * (1f - k)), 255);
        }
        static float Noise(int a, int b) { unchecked { int n = (a * 73) ^ (b * 151); return ((uint)(n * -1640531535) >> 24) / 255f; } }

        static Texture2D Pattern()
        {
            if (pattern != null) return pattern; const int N = 72; pattern = new Texture2D(N, N, TextureFormat.RGBA32, true); pattern.filterMode = FilterMode.Point; pattern.wrapMode = TextureWrapMode.Repeat; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) px[y * N + x] = SandGrid.Tone(Mathf.Clamp((int)(6.6f + (Noise(x, y) - .5f) * 7f + Mathf.Sin(x * .0873f + Mathf.Sin(y * .1745f) * 2f) * 1.1f), 1, 11));
            pattern.SetPixels32(px); pattern.Apply(true, false); return pattern;
        }
        void Dress()
        {
            dv = new Vector3[Wide1 * 4]; du = new Vector2[Wide1 * 4]; dc = new Color32[Wide1 * 4]; lv = new Vector3[Lines * 4]; lc = new Color32[Lines * 4]; var a = new GameObject("Silt dunes", typeof(Optout)); a.transform.SetParent(transform, false); dune = Quads(a, Wide1, sortLayer, sortOrder); duneR = a.GetComponent<MeshRenderer>(); duneR.sharedMaterial.mainTexture = Pattern();
            var b = new GameObject("Silt dune tops", typeof(Optout)); b.transform.SetParent(transform, false); crest = Quads(b, Lines, sortLayer, sortOrder + 1); crestR = b.GetComponent<MeshRenderer>();
        }
        void Fresh(int x) { int b = Down(x / (float)Big); fresh.Add(b); int m = x - b * Big; if (m == 0) fresh.Add(b - 1); else if (m == Big - 1) fresh.Add(b + 1); }


        internal void Swell(float x, float r, float h) { for (int c = Down((x - r) / S); c <= Down((x + r) / S); c++) { float k = 1f - Mathf.Abs((c + .5f) * S - x) / r; if (k <= 0f) continue; k = k * k * (3f - 2f * k) * h; float was; swell.TryGetValue(c, out was); if (k > was) swell[c] = was + (k - was) * .5f; } }
        void Subside()
        {
            if (swell.Count == 0) return; swells.Clear(); swells.AddRange(swell.Keys); foreach (int c in swells) { float h = swell[c], a, b; swell.TryGetValue(c - 1, out a); swell.TryGetValue(c + 1, out b); h += ((a + b) * .5f - h) * .25f; h *= .95f; if (h < .004f) swell.Remove(c); else swell[c] = h; } easing = true;
        }


        bool Stone1(float x, float y) { int n = Physics2D.OverlapPointNonAlloc(new Vector2(x, y), beside, SolidMask); for (int i = 0; i < n; i++) { if (beside[i].isTrigger || Surface(beside[i])) continue; var r = beside[i].attachedRigidbody; if (r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll) return true; } return false; }
        float Beside(int x, float y, float lo, int side) { for (int k = 1; k < 3; k++) if (Stone1((x + .5f + side * k) * S, y)) return S * (k - .45f); return 0f; }
        void Columns(int bx)
        {
            order1.Clear(); foreach (var k in blocks) if ((int)(k.Key >> 32) == bx) order1.Add(unchecked((int)(uint)(k.Key & 0xffffffffL))); order1.Sort();
            for (int x = bx * Big; x < bx * Big + Big; x++)
            {
                List<Strip> was; strips.TryGetValue(x, out was); if (order1.Count == 0) { if (was != null) strips.Remove(x); continue; } List<Strip> L = null; Strip on = null; Heap top = null, first = null; int n = 0, last = 0;
                for (int i = 0; i < order1.Count; i++) for (int y = order1[i] * Big; y < order1[i] * Big + Big; y++)
                    {
                        var h = At(x, y); if (h == null) continue; if (on != null && y - last > 3) { End(L, on, top, first, n); on = null; }
                        if (on == null) { on = new Strip { lo = h.y0 }; first = h; n = 0; if (L == null) L = new List<Strip>(2); L.Add(on); } h.thin = false; top = h; last = y; n++;
                    }
                if (on != null) End(L, on, top, first, n); if (L == null || L.Count == 0) { if (was != null) strips.Remove(x); continue; }
                foreach (var q in L) { q.now = q.lo; float best = .4f; if (was != null) foreach (var o in was) { float d = Mathf.Abs(o.lo - q.lo); if (d < best && o.now > q.lo) { best = d; q.now = o.now; q.wet = o.wet; q.damp = o.damp; q.wide = o.wide; q.gl = o.gl; q.off = o.off; q.hot = o.hot; q.hotLow = o.hotLow; } } if (q.now > q.hi + .5f) q.now = q.hi; } strips[x] = L;
            }
        }
        void End(List<Strip> L, Strip q, Heap top, Heap first, int n) { q.hi = top.y0 + S * Mathf.Clamp(top.amt * .25f, .3f, 1f); if (n == 1 && top.amt < 1.9f) { top.thin = true; L.Remove(q); } }
        Strip Next(Strip q, int x) { List<Strip> L; if (!strips.TryGetValue(x, out L)) return null; Strip b = null; float best = 0f; foreach (var o in L) { float d = Mathf.Min(o.hi, q.hi) - Mathf.Max(o.lo, q.lo); if (d > best - S * 1.5f && (b == null || d > best)) { b = o; best = d; } } return b; }
        void Sides(int bx)
        {
            for (int x = bx * Big; x < bx * Big + Big; x++)
            {
                List<Strip> L; if (!strips.TryGetValue(x, out L)) continue; foreach (var q in L)
                {
                    q.l = Next(q, x - 1); q.r = Next(q, x + 1); float y = Mathf.Max(q.lo + S * .4f, q.hi - S * .6f); q.bareL = q.l != null ? 0f : Beside(x, y, q.lo, -1); q.bareR = q.r != null ? 0f : Beside(x, y, q.lo, 1); q.openL = q.l == null && q.bareL == 0f; q.openR = q.r == null && q.bareR == 0f; q.wet = WaterField.Any && WaterField.Under(new Vector2((x + .5f) * S, q.hi));
                }
            }
        }


        const float Cliff1 = S * 4.5f;
        static float Mean(Strip q, Strip a, Strip b, Strip aa, Strip bb) { float s = q.now * 3f, w = 3f; if (a != null && Mathf.Abs(a.now - q.now) < Cliff1) { s += a.now * 2f; w += 2f; if (aa != null && Mathf.Abs(aa.now - q.now) < Cliff1) { s += aa.now; w += 1f; } } if (b != null && Mathf.Abs(b.now - q.now) < Cliff1) { s += b.now * 2f; w += 2f; if (bb != null && Mathf.Abs(bb.now - q.now) < Cliff1) { s += bb.now; w += 1f; } } return s / w; }
        Color32 Shade(float depth, float soft, float wet)
        {
            float k = Mathf.Clamp01(depth / 1.35f); k = .02f + .52f * Mathf.Pow(k, .8f); float m = (1f - soft * .4f) * (1f - .38f * wet), r = (1f - k * .93f) * m, g = (1f - k * .96f) * m, b = (1f - k) * m; return new Color32(lin[(int)(255f * r)], lin[(int)(255f * g)], lin[(int)(255f * b)], 255);
        }
        void Line1(float x0, float x1, float a0, float a1, float b0, float b1, Color32 c) { if (ln >= Lines) return; int a = ln++ * 4; lv[a] = new Vector3(x0, a0, 0f); lv[a + 1] = new Vector3(x0, a1, 0f); lv[a + 2] = new Vector3(x1, b1, 0f); lv[a + 3] = new Vector3(x1, b0, 0f); lc[a] = lc[a + 1] = lc[a + 2] = lc[a + 3] = c; }
        static Color32 Lin(byte r, byte g, byte b, float a) { return new Color32(lin[r], lin[g], lin[b], (byte)(255f * Mathf.Clamp01(a))); }

        void Dunes()
        {
            if (dune == null) Dress(); bool soft = !ReferenceEquals(quickBy, null); bool look = false; { var cam = Camera.main; if (cam != null) { float hw = cam.orthographicSize * Screen.width / Mathf.Max(1f, Screen.height), at = cam.transform.position.x; if (at - hw < seenL || at + hw > seenR || seenR - seenL > hw * 5f + 20f) { seenL = at - hw * 1.3f - 3f; seenR = at + hw * 1.3f + 3f; look = true; } } else { seenL = -1e6f; seenR = 1e6f; } } if (fresh.Count == 0 && !easing && !soft && !softWas && hots.Count == 0 && !look) return; softWas = soft;
            if (fresh.Count > 0) { freshNow.Clear(); freshNow.AddRange(fresh); fresh.Clear(); foreach (int b in freshNow) Columns(b); foreach (int b in freshNow) { Sides(b); } foreach (int b in freshNow) { Rim((b + 1) * Big); Rim(b * Big - 1); } }
            easing = false; Sheets(); dn = ln = 0; float ease = 1f - Mathf.Exp(-Mathf.Min(.05f, Time.deltaTime) * 17f); duneR.sortingLayerID = crestR.sortingLayerID = sortLayer; duneR.sortingOrder = sortOrder; crestR.sortingOrder = sortOrder + 1;
            foreach (var c in strips) foreach (var q in c.Value) { float d = q.hi - q.now; if (packed.Count > 0 && packed.ContainsKey(c.Key)) { q.now = q.hi; continue; } if (Mathf.Abs(d) < .002f) q.now = q.hi; else { q.now += d * ease; easing = true; } }
            foreach (var c in strips) { float up; swell.TryGetValue(c.Key, out up); foreach (var q in c.Value) q.s = Mean(q, q.l, q.r, q.l != null ? q.l.l : null, q.r != null ? q.r.r : null) + (q.hi - q.lo > S * 2.5f ? up : 0f); }
            foreach (var c in strips) foreach (var q in c.Value) { float w = Mathf.Max(q.s, ((q.l != null ? q.l.wide : q.s) + (q.r != null ? q.r.wide : q.s)) * .5f - .004f); if (Mathf.Abs(w - q.wide) > .003f) { q.wide = w > q.wide ? w : Mathf.Lerp(q.wide, w, .3f); easing = true; } }
            foreach (var c in strips) foreach (var q in c.Value) { float w = 0f, n = 0f; Strip a = q; for (int i = 0; i < 4 && a != null; i++, a = a.l) { n++; if (a.wet) w++; } a = q.r; for (int i = 0; i < 3 && a != null; i++, a = a.r) { n++; if (a.wet) w++; } w /= n; if (Mathf.Abs(w - q.damp) > .01f) { q.damp += (w - q.damp) * .12f; easing = true; } else q.damp = w; }
            Color32 lit = Lin(240, 214, 160, .42f), glint = Lin(255, 238, 200, .2f);
            foreach (var c in strips)
            {
                int x = c.Key; float x0 = x * S, x1 = x0 + S, xm = x0 + S * .5f; if (x1 < seenL || x0 > seenR) continue; foreach (var q in c.Value)
                {
                    if (dn + 1 >= Wide1) break; bool jl = q.l != null && Mathf.Abs(q.l.s - q.s) < Cliff1, jr = q.r != null && Mathf.Abs(q.r.s - q.s) < Cliff1; float tall = q.s - q.lo;
                    float tl = jl ? (q.l.s + q.s) * .5f : q.openL ? q.lo + tall * (tall < S * 5f ? .12f : .93f) : q.s, tr = jr ? (q.r.s + q.s) * .5f : q.openR ? q.lo + tall * (tall < S * 5f ? .12f : .93f) : q.s;
                    float bl = q.l != null && Mathf.Abs(q.l.lo - q.lo) < S * 9f ? (q.l.lo + q.lo) * .5f : q.lo, br = q.r != null && Mathf.Abs(q.r.lo - q.lo) < S * 9f ? (q.r.lo + q.lo) * .5f : q.lo; { float t = Mathf.Abs(bl - br) * .3f; bl -= Px * .4f + t; br -= Px * .4f + t; } if (tl < bl) tl = bl; if (tr < br) tr = br;
                    float lx = x0 - q.bareL, rx = x1 + q.bareR, sf = soft ? Mathf.Clamp01(Wet(x, q.hi)) : 0f; float dl = jl ? (q.damp + q.l.damp) * .5f : q.damp, dr = jr ? (q.damp + q.r.damp) * .5f : q.damp, over = Mathf.Min(.7f, Mathf.Max(0f, q.wide - q.s)); Color32 hiC = Shade(over * .8f, sf, q.damp), loL = Shade(over + tl - bl, sf, dl), loR = Shade(over + tr - br, sf, dr), loM = Shade(over + tall, sf, q.damp);
                    Half(lx, xm, bl, (bl + br) * .5f, tl, q.s, loL, loM, hiC); Half(xm, rx, (bl + br) * .5f, br, q.s, tr, loM, loR, hiC); if (slides.Count > 0) Glide(x, q, lx, xm, rx, tl, tr, over, tall);
                    bool dark = q.damp > .5f; Color32 e = dark ? Lin(120, 130, 116, .34f) : lit; float th = Px * .75f; bool pane = q.gl > .002f && q.off < S * .6f; if (!pane) { Line1(lx, xm, tl - th, tl, q.s - th, q.s, e); Line1(xm, rx, q.s - th, q.s, tr - th, tr, e); }
                    float n = Noise(x, 17); if (n > .3f && !pane) { var t = SandGrid.Tone(3 + (x * 37 % 8 + 8) % 8); float z = Px * .8f, gx = x0 + n * (S - z), gy = Mathf.Lerp(tl, tr, n) - Px * .2f + n * Px * .55f; if (dark) t = new Color32((byte)(t.r * .6f), (byte)(t.g * .62f), (byte)(t.b * .62f), 255); Line1(gx, gx + z, gy, gy + z, gy, gy + z, Lin(t.r, t.g, t.b, 1f)); }
                    if (q.gl > .002f || q.hot > .03f) Sheet(x, q, lx, xm, rx, tl, tr, jl, jr);
                    if (sf > .04f)
                    {
                        float now1 = tick + (Time.time - Time.fixedTime) * 50f; for (int z = 0; z < 5; z++) { float w = Mathf.Sin(x * (.17f + z * .05f) - now1 * (.036f + z * .007f) * ((z & 1) == 1 ? 1f : -1f) + z * 2f), dy = (5f + z * z * 3.4f + w * (2.4f + z)) * .0109f; if (dy > tall) break; float y = q.s - dy, hh = (2.2f + z * .7f) * .0109f; Line1(x0, x1, y - hh, y, y - hh, y, w > .35f ? Lin(214, 180, 118, .2f * sf * (1f - z * .14f)) : Lin(24, 13, 4, .3f * sf * (1f - z * .12f))); }
                        glint.a = (byte)(255f * (.08f + .2f * Mathf.Max(0f, Mathf.Sin(x * .4f + now1 * .06f))) * sf); Line1(x0, x1, q.s - Px * .5f, q.s, q.s - Px * .5f, q.s, glint);
                    }
                }
            }
            reds.Clear(); foreach (var g in live) if (g.blood >= .05f && g.still && g.heap != null && !g.fused && g.hot <= .1f) { long k = Key(g.heap.x, g.heap.y); if (!reds.ContainsKey(k)) { float n = 0f, w = 0f; foreach (var q in g.heap.g) { n += q.blood * q.amt; w += q.amt; } reds[k] = new Red { h = g.heap, k = n / Mathf.Max(.1f, w), n = g.k }; } }
            foreach (var r in reds.Values)
            {
                if (ln > Lines - 40) break; int gx = r.h.x, gy = r.h.y; List<Strip> L; if (!strips.TryGetValue(gx, out L)) continue; Strip on = null; foreach (var q in L) if (r.h.y0 >= q.lo - S && r.h.y0 <= q.hi + S) { on = q; break; } if (on == null) continue;
                bool jl = on.l != null && Mathf.Abs(on.l.s - on.s) < Cliff1, jr = on.r != null && Mathf.Abs(on.r.s - on.s) < Cliff1; float tl = jl ? (on.l.s + on.s) * .5f : on.s, tr = jr ? (on.r.s + on.s) * .5f : on.s, x = gx * S, y = r.h.y0, hl = y + S, hr = y + S; if (At(gx, gy + 1) == null) { hl = tl; hr = tr; } hl = Mathf.Min(hl, tl); hr = Mathf.Min(hr, tr); if (hl <= y && hr <= y) continue; hl = Mathf.Max(hl, y); hr = Mathf.Max(hr, y);
                Quad1(x, x + S, y, hl, y, hr, Gore(gx, gy), Gore(gx, gy + 1), Gore(gx + 1, gy), Gore(gx + 1, gy + 1)); for (int k = 0; k < 2; k++) { float a = Noise(r.n + k * 29, gx + k * 5); if (a > r.k * .55f) continue; float z = Px * .8f, u = x + Noise(r.n, k + 3) * (S - z), v = y + Noise(k + 5, r.n) * (S - z); if (v + z < Mathf.Min(hl, hr)) Line1(u, u + z, v, v + z, v, v + z, Lin(44, 3, 2, .55f)); }
            }
            for (int i = dn * 4; i < dWas * 4; i++) dv[i] = Vector3.zero; dWas = dn; for (int i = ln * 4; i < lWas * 4; i++) lv[i] = Vector3.zero; lWas = ln;
            dune.vertices = dv; dune.uv = du; dune.colors32 = dc; crest.vertices = lv; crest.colors32 = lc;
        }
        bool softWas;
        void Rim(int x) { List<Strip> L; if (!strips.TryGetValue(x, out L)) return; foreach (var q in L) { q.l = Next(q, x - 1); q.r = Next(q, x + 1); } }
        struct Red { internal Heap h; internal float k; internal int n; } readonly Dictionary<long, Red> reds = new Dictionary<long, Red>();
        Color32 Gore(int x, int y) { float k = 0f, n = 0f; for (int j = -1; j < 1; j++) for (int i = -1; i < 1; i++) { if (At(x + i, y + j) == null) continue; n++; Red r; if (reds.TryGetValue(Key(x + i, y + j), out r)) k += r.k; } k = n > 0f ? Mathf.Clamp01(k / n) : 0f; return Lin((byte)(128f - 52f * k), 9, 5, Mathf.Min(.8f, k * 1.05f)); }
        void Half(float x0, float x1, float b0, float b1, float t0, float t1, Color32 c0, Color32 c1, Color32 hi)
        {
            if (dn >= Wide1) return; int a = dn++ * 4; dv[a] = new Vector3(x0, b0, 0f); dv[a + 1] = new Vector3(x0, t0, 0f); dv[a + 2] = new Vector3(x1, t1, 0f); dv[a + 3] = new Vector3(x1, b1, 0f); for (int i = 0; i < 4; i++) du[a + i] = new Vector2(dv[a + i].x / Tile, dv[a + i].y / Tile); dc[a] = c0; dc[a + 1] = dc[a + 2] = hi; dc[a + 3] = c1;
        }
    }

    public class SiltSeams : MonoBehaviour
    {
        const int Most = 420; SiltBody body; Mesh mesh; MeshRenderer mr; readonly Vector3[] v = new Vector3[Most * 4]; readonly Color32[] c = new Color32[Most * 4]; int was;
        internal static void Make(SiltBody b) { var g = new GameObject("Silt seams", typeof(Optout)); var s = g.AddComponent<SiltSeams>(); s.body = b; var r = b.limbs[0].skin; int top = int.MinValue; foreach (var l in b.limbs) if (l.skin.sortingLayerID == r.sortingLayerID) top = Mathf.Max(top, l.skin.sortingOrder); s.mesh = SandWorld.Quads(g, Most, r.sortingLayerID, top + 1); s.mr = g.GetComponent<MeshRenderer>(); }
        void LateUpdate()
        {
            if (body == null) { Destroy(gameObject); return; } int n = 0; float h = ModAPI.PixelSize * body.size * .62f; if (body.Solid)
                foreach (var l in body.limbs)
                {
                    if (l.parent == null || l.gone || l.parent.gone || !l.rb.simulated) continue; var g = l.grid; var p = l.parent.grid; Vector2 ax = l.transform.right * h, ay = l.transform.up * h;
                    foreach (var q in l.Seam) { if (!g.have[q.a] || !p.have[q.b] || g.glass[q.a] || p.glass[q.b]) continue; Vector2 a = g.World(q.a), b = p.World(q.b); float d = (b - a).magnitude; if (d > h * 11f) continue; int k = Mathf.Clamp(Mathf.RoundToInt(d / (h * 1.7f)), 1, 4); for (int i = 0; i < k && n < Most; i++, n++) { Vector2 m = Vector2.Lerp(a, b, (i + .5f) / k); int o = n * 4; v[o] = m - ax - ay; v[o + 1] = m - ax + ay; v[o + 2] = m + ax + ay; v[o + 3] = m + ax - ay; c[o] = c[o + 1] = c[o + 2] = c[o + 3] = SandWorld.Linear((i & 1) == 0 ? g.col[q.a] : p.col[q.b]); } }
                }
            for (int i = n * 4; i < was * 4; i++) v[i] = Vector3.zero; if (n == 0 && was == 0) return; was = n; mesh.vertices = v; mesh.colors32 = c;
        }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
