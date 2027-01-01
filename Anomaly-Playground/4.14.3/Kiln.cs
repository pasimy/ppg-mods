
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class SandWorld
    {
        readonly List<Grain> hots = new List<Grain>(); bool guns; internal int expect; internal void Expect() { expect = tick + 14; } static readonly RaycastHit2D[] rays = new RaycastHit2D[24]; float lookAt = -9f;
        LaserBehaviour[] lasers = new LaserBehaviour[0]; FlamethrowerBehaviour[] flames = new FlamethrowerBehaviour[0]; EnergySwordBehaviour[] blades = new EnergySwordBehaviour[0];
        class Bolt { internal Component b; internal Vector2 at, dir; } readonly List<Bolt> bolts = new List<Bolt>(); readonly HashSet<Component> known = new HashSet<Component>();
        class Late { internal Vector2 p, d; internal float t, r, amt; } readonly List<Late> lates = new List<Late>();

        void Kiln()
        {
            float dt = Time.fixedDeltaTime; for (int i = hots.Count - 1; i >= 0; i--) { var g = hots[i]; if (g.live) { g.hot = Mathf.Max(0f, g.hot - dt * .26f); moved = true; } if (!g.live || g.hot <= 0f || !g.still) { if (g.live && !g.still) g.hot = 0f; hots[i] = hots[hots.Count - 1]; hots.RemoveAt(hots.Count - 1); } }
            for (int i = lates.Count - 1; i >= 0; i--) { var q = lates[i]; if ((q.t -= dt) > 0f) continue; lates.RemoveAt(i); Vector2 p; if (Aim(q.p, q.d, 60f, null, out p)) Melt(p, q.d, q.r, q.amt); }
            if (heaps.Count == 0) return;
            if (Time.time > lookAt) { lookAt = Time.time + 1f; lasers = FindObjectsOfType<LaserBehaviour>(); flames = FindObjectsOfType<FlamethrowerBehaviour>(); blades = FindObjectsOfType<EnergySwordBehaviour>(); guns = Clock.On; foreach (var c in FindObjectsOfType<CanShoot>()) if (!(c is FirearmBehaviour)) { guns = true; if (c.GetComponent<Beamed>() == null) c.gameObject.AddComponent<Beamed>().gun = c; } if (bolts.Count > 0) guns = true; foreach (var c in FindObjectsOfType<GenericScifiWeapon40Behaviour>()) if (c.GetComponent<Beamed>() == null) c.gameObject.AddComponent<Beamed>().gun = c; }
            Vector2 at;
            if (tick % 3 == 0)
            {
                foreach (var l in lasers) { if (l == null || !l.Activated || !l.enabled || l.PhysicalBehaviour == null) continue; float c = l.PhysicalBehaviour.Charge; if (c <= 2f) continue; Vector2 d = l.BarrelDirection; if (Aim(l.BarrelPosition, d, l.Range > 1f ? l.Range : 60f, l.transform.root, out at)) Melt(at, d, .09f, Mathf.Min(.6f, .13f + c * .012f)); }
                foreach (var f in flames)
                {
                    if (f == null || !f.enabled || f.Muzzle == null || f.Effect != FlamethrowerBehaviour.SprayEffect.Ignite) continue; var ph = f.GetComponent<PhysicalBehaviour>(); if (ph == null || !ph.IsBeingUsedContinuously() || ph.Wetness > .5f) continue; Vector2 p = f.Muzzle.position, d = f.Muzzle.right; if (Vector2.Dot(d, p - (Vector2)f.transform.position) < 0f) d = -d;
                    for (int k = 0; k < 5; k++) { float a = ((k + Random.value) / 5f - .5f) * Mathf.Clamp(f.Angle, 14f, 50f) * Mathf.Deg2Rad, co = Mathf.Cos(a), si = Mathf.Sin(a); Vector2 q = new Vector2(d.x * co - d.y * si, d.x * si + d.y * co); if (Aim(p, q, Mathf.Clamp(f.Range, 3f, 12f), f.transform.root, out at)) Melt(at, q, .2f, .15f, 3); }
                }
                foreach (var s in blades) if (s != null && s.Activated && s.BladeCollider != null) Blade(s.BladeCollider);
            }
            if (tick % 6 == 0 && Global.main != null)
                foreach (var p in Global.main.PhysicalObjectsInWorld)
                {
                    if (p == null || !p.OnFire && p.Temperature < 450f) continue; var r = p.GetComponent<Renderer>(); if (r == null) continue; var b = r.bounds; if (b.size.x > 6f) continue; float amt = p.OnFire ? .3f : Mathf.Min(.7f, p.Temperature * .0004f);
                    int x0 = Down(b.min.x / S), x1 = Down(b.max.x / S), y0 = Down((b.min.y - .07f) / S), y1 = Mathf.Min(y0 + 4, Down(b.max.y / S)); for (int x = x0; x <= x1; x++) for (int y = y1; y >= y0 - 2; y--) { var h = At(x, y); if (h == null || h.g.Count > 0 && h.g[0].fused && h.g[0].hot > .7f && y > y0 - 2) continue; if (Random.value < .75f) Bake(h, amt * Random.Range(.5f, 1.1f)); break; }
                }
            if (guns && (tick % 15 == 0 || expect > tick && (tick & 1) == 0)) Bolts();
        }

        void Bolts()
        {
            foreach (var b in FindObjectsOfType<BlasterboltBehaviour>()) Bolt1(b); foreach (var b in FindObjectsOfType<BaseBoltBehaviour>()) Bolt1(b); foreach (var b in FindObjectsOfType<IonBoltBehaviour>()) Bolt1(b);
            for (int i = bolts.Count - 1; i >= 0; i--) { var q = bolts[i]; if (q.b != null) continue; bolts.RemoveAt(i); known.Remove(q.b); Melt(q.at, q.dir, .17f, 1.5f); }
        }
        void Bolt1(Component b) { if (b == null || !known.Add(b)) return; Vector2 p; if (Aim(b.transform.position, b.transform.right, 60f, null, out p)) bolts.Add(new Bolt { b = b, at = p, dir = b.transform.right }); }

        internal bool Aim(Vector2 from, Vector2 d, float far, Transform not, out Vector2 at)
        {
            at = from; int n = Physics2D.RaycastNonAlloc(from, d, rays, far, SolidMask); float best = float.MaxValue; for (int i = 0; i < n; i++) { var c = rays[i].collider; if (c.isTrigger || rays[i].distance >= best || not != null && c.transform.root == not) continue; best = rays[i].distance; at = rays[i].point; } if (best == float.MaxValue) best = far;
            for (float q = 0f; q < best + S; q += S * .7f) { Vector2 p = from + d * q; if (At(Down(p.x / S), Down(p.y / S)) != null) { at = p; return true; } }
            int cx = Down(at.x / S), cy = Down(at.y / S); for (int y = -2; y < 3; y++) for (int x = -2; x < 3; x++) if (At(cx + x, cy + y) != null) return true; return false;
        }
        internal void Shine(Vector2 from, Vector2 d, float r, float amt, float wait) { lates.Add(new Late { p = from, d = d, r = r, amt = amt, t = wait }); }

        internal void Melt(Vector2 p, Vector2 d, float r, float amt, int deep = 7)
        {
            if (d.y > -.3f) d = new Vector2(d.x * .5f, -1f); d = d.normalized; int R = Mathf.CeilToInt(r / S);
            for (int k = 0; k < deep; k++, p += d * S)
            {
                int cx = Down(p.x / S), cy = Down(p.y / S), all1 = 0, done = 0; for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) { if ((x * x + y * y) * S * S > r * r) continue; var h = At(cx + x, cy + y); if (h == null || h.g.Count == 0) continue; all1++; if (h.g[0].fused) done++; }
                if (all1 == 0 || done > all1 * .8f) continue;
                for (int y = -R - 1; y <= R + 1; y++) for (int x = -R - 1; x <= R + 1; x++) { float q = (x * x + y * y) * S * S / (r * r); if (q > 1.4f) continue; var h = At(cx + x, cy + y); if (h != null) Bake(h, amt * Mathf.Max(.3f, 1f - q * .55f) * Random.Range(.7f, 1.2f)); } return;
            }
        }
        void Bake(Heap h, float amt)
        {
            foreach (var g in h.g) { if (g.grit || g.river != null || g.wet > 0 || g.soaked) continue; if (g.hot <= 0f) hots.Add(g); g.hot = Mathf.Min(1.25f, g.hot + (g.fused ? amt * .4f : amt)); if (g.hot >= 1f && !g.fused) { g.fused = g.glass = true; g.same = 9; Fresh(h.x); } moved = true; }
        }
        void Blade(Collider2D c) { var b = c.bounds; for (int x = Down(b.min.x / S); x <= Down(b.max.x / S); x++) for (int y = Down(b.min.y / S); y <= Down(b.max.y / S); y++) { var h = At(x, y); if (h != null && c.OverlapPoint(new Vector2((x + .5f) * S, h.y0 + S * .5f))) Bake(h, .3f * Random.Range(.6f, 1.3f)); } }

        internal bool Fused(Vector2 p) { int cx = Down(p.x / S), cy = Down(p.y / S); for (int y = 1; y > -3; y--) for (int x = -1; x < 2; x++) { var h = At(cx + x, cy + y); if (h != null && h.g.Count > 0 && h.g[0].fused) return true; } return false; }
        readonly List<Heap> pane1 = new List<Heap>();
        internal void Smash(Vector2 p, float r, Vector2 v)
        {
            pane1.Clear(); int R = Mathf.CeilToInt(r / S), cx = Down(p.x / S), cy = Down(p.y / S), x0 = 9999, y0 = 9999, x1 = -9999, y1 = -9999; for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) { if ((x * x + y * y) * S * S > r * r * Random.Range(.75f, 1.15f)) continue; var h = At(cx + x, cy + y); if (h == null || h.g.Count == 0 || !h.g[0].fused || pane1.Count > 160) continue; pane1.Add(h); x0 = Mathf.Min(x0, h.x); x1 = Mathf.Max(x1, h.x); y0 = Mathf.Min(y0, h.y); y1 = Mathf.Max(y1, h.y); }
            if (pane1.Count == 0) return; int w = (x1 - x0 + 1) * 2, t1 = (y1 - y0 + 1) * 2; var go = new GameObject("Broken pane", typeof(Optout)); go.transform.position = new Vector3((x0 + x1 + 1) * .5f * S, (y0 + y1 + 1) * .5f * S, 0f); var gr = new SandGrid(w, t1, new Vector2(w * .5f, t1 * .5f), 1f / Px, go.transform); gr.sr = null;
            foreach (var h in pane1) for (int k = 0; k < 4; k++) { int j = ((h.y - y0) * 2 + (k >> 1)) * w + (h.x - x0) * 2 + (k & 1); gr.solid[j] = true; gr.col[j] = h.g[0].color; gr.total++; }
            gr.Fill(); gr.Vitrify(); var gone = new List<Grain>(); foreach (var h in pane1) gone.AddRange(h.g); foreach (var g in gone) { Wake(g); int k = live.IndexOf(g); if (k >= 0) Remove(k); } gr.Burst(v + Vector2.up * .8f, 1.5f); gr.Free(); Destroy(go); Foley.Play("glass", .8f, Random.Range(.85f, 1.2f));
        }

        void Pane(ref int n, Grain g)
        {
            var h = g.heap; Color32 c = g.color; if (g.fused && h != null)
            {
                int z = ((h.x + h.y * 2) % 9 + 9) % 9; c = z == 0 ? new Color32(168, 204, 188, 215) : z < 4 ? new Color32(74, 106, 94, 225) : new Color32(94, 130, 116, 215);
            }
            float k = Mathf.Clamp01(g.hot); if (k > .04f) { Color32 m = k > .7f ? new Color32(255, 240, 176, 255) : k > .35f ? new Color32(255, 170, 58, 255) : new Color32(196, 66, 26, 255); c = Color32.Lerp(c, m, Mathf.Min(1f, k * 1.7f)); }
            Speck1(ref n, g.p.x, g.p.y, g.amt > 1.5f ? Px : Px * .5f, c);
        }

        internal int sheet;
        void Sheets()
        {
            sheet++; foreach (var c in strips) foreach (var q in c.Value) { q.mask = 0; q.hotTo = 0f; }
            foreach (var g in live)
            {
                if (!g.still || g.heap == null || !g.fused && g.hot <= 0f) continue; List<Strip> L; if (!strips.TryGetValue(g.heap.x, out L)) continue; float y = g.heap.y0 + S * .3f; foreach (var q in L) { if (y < q.lo || y > q.hi + S) continue; int k = Mathf.Max(0, Mathf.CeilToInt((q.hi - g.heap.y0) / S - .001f) - 1); if (k > 14) break; if (g.fused) q.mask |= 1 << k; float a = g.hot * (1f - k * .05f); if (a > q.hotTo) q.hotTo = a; if (g.hot > .12f) q.hotLow = Mathf.Max(q.hotLow, (k + 1) * S); if (!g.fused) g.sheet = sheet; break; }
            }
            foreach (var c in strips) foreach (var q in c.Value) { q.run = 0; for (int k = 0; k < 15 && q.mask >> k != 0; k++) { int n = 0; while (k + n < 15 && (q.mask >> (k + n) & 1) != 0) n++; if (n > q.run && (q.run < 2 || n > q.run + 2)) { q.run = n; q.skip = k; } k += n; } if (q.run > 0) { if (q.gl < .002f) q.off = q.skip * S; else Slide(ref q.off, q.skip * S, .2f); } Slide(ref q.gl, q.run * S, .16f); Slide(ref q.hot, q.hotTo, .3f); if (q.hot < .02f) q.hotLow = 0f; }
            foreach (var g in live) { if (!g.fused || !g.still || g.heap == null) continue; List<Strip> L; if (!strips.TryGetValue(g.heap.x, out L)) continue; foreach (var q in L) { float y = g.heap.y0 + S * .3f; if (y < q.lo || y > q.hi + S) continue; int k = Mathf.Max(0, Mathf.CeilToInt((q.hi - g.heap.y0) / S - .001f) - 1); if (k >= q.skip && k < q.skip + q.run) g.sheet = sheet; break; } }
        }
        void Slide(ref float a, float to, float k) { if (Mathf.Abs(to - a) < .004f) a = to; else { a += (to - a) * k; easing = true; } }
        static Color32 Heat(float k, float a) { k = Mathf.Clamp01(k); Color c = k < .45f ? Color.Lerp(new Color(.42f, .07f, .03f), new Color(1f, .4f, .09f), k / .45f) : Color.Lerp(new Color(1f, .4f, .09f), new Color(1f, .9f, .6f), (k - .45f) / .55f); return Lin((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), a); }
        void Quad1(float x0, float x1, float a0, float a1, float b0, float b1, Color32 al, Color32 ah, Color32 bl, Color32 bh) { if (ln >= Lines) return; int a = ln++ * 4; lv[a] = new Vector3(x0, a0, 0f); lv[a + 1] = new Vector3(x0, a1, 0f); lv[a + 2] = new Vector3(x1, b1, 0f); lv[a + 3] = new Vector3(x1, b0, 0f); lc[a] = al; lc[a + 1] = ah; lc[a + 2] = bh; lc[a + 3] = bl; }
        static float Lie(Strip q, Strip n) { return n != null && n.gl > .002f && Mathf.Abs(n.hi - n.off - q.hi + q.off) < S * 4f ? n.hi - n.off : q.hi - q.off; }
        static float Top1(Strip q) { if (q.off < .002f) return q.s; Strip l = q.l, r = q.r; return Mathf.Min(q.s, ((q.hi - q.off) * 2f + Lie(q, l) * 2f + Lie(q, r) * 2f + Lie(q, l != null ? l.l : null) + Lie(q, r != null ? r.r : null)) / 8f); }
        static float Thick(Strip q) { return q == null ? 0f : (q.gl * 2f + (q.l != null && q.l.gl > 0f ? q.l.gl : q.gl) + (q.r != null && q.r.gl > 0f ? q.r.gl : q.gl)) * .25f; }
        void Sheet(int x, Strip q, float lx, float xm, float rx, float tl, float tr, bool jl, bool jr)
        {
            float m = q.s; if (q.gl > .002f)
            {
                float tl0 = tl, tr0 = tr, dim = q.off > S * .6f ? .45f : 1f; if (q.off > .002f || jl && q.l.gl > .002f && q.l.off > .002f || jr && q.r.gl > .002f && q.r.off > .002f) { m = Top1(q); tl = jl && q.l.gl > .002f ? (m + Top1(q.l)) * .5f : Mathf.Min(tl, m); tr = jr && q.r.gl > .002f ? (m + Top1(q.r)) * .5f : Mathf.Min(tr, m); }
                float g = Thick(q), gl = jl ? (g + Thick(q.l)) * .5f : g * .55f, gr = jr ? (g + Thick(q.r)) * .5f : g * .55f; if (jl && q.l.gl <= .002f) gl = 0f; if (jr && q.r.gl <= .002f) gr = 0f; float w = Px * 1.1f; Color32 up = Lin(178, 208, 196, .84f), mid = Lin(112, 146, 134, .78f), low = Lin(66, 90, 80, .74f);
                for (int i = 0; i < 2; i++)
                {
                    float x0 = i == 0 ? lx : xm, x1 = i == 0 ? xm : rx, a = i == 0 ? tl : m, b = i == 0 ? m : tr, da = i == 0 ? gl : g, db = i == 0 ? g : gr;
                    Quad1(x0, x1, a - da * .4f, a, b - db * .4f, b, mid, up, mid, up); Quad1(x0, x1, a - da, a - da * .4f, b - db, b - db * .4f, low, mid, low, mid); Line1(x0, x1, a - da - Px * .5f, a - da + Px * .25f, b - db - Px * .5f, b - db + Px * .25f, Lin(20, 30, 24, .7f)); Line1(x0, x1, a - da + Px * .25f, a - da + Px * .85f, b - db + Px * .25f, b - db + Px * .85f, Lin(134, 178, 160, .5f));
                    Color32 e = Lin(232, 246, 240, .9f * dim), f = Lin(206, 236, 222, 0f), f1 = Lin(206, 236, 222, .55f); float ta = Mathf.Min(w * .9f, da), tb = Mathf.Min(w * .9f, db); Line1(x0, x1, a - ta * .7f, a, b - tb * .7f, b, e); Quad1(x0, x1, a - Mathf.Min(da, w * 2.6f), a - ta * .7f, b - Mathf.Min(db, w * 2.6f), b - tb * .7f, f, f1, f, f1);
                }
                int z = (x % 13 + 13) % 13; if (z < 6 && Noise(Down(x / 13f), 71) > .3f) { float a = g * (.12f + z * .13f), b = g * (.12f + (z + 1) * .13f), t = Px * (z == 2 || z == 3 ? 1.1f : .7f); Line1(lx, rx, m - a - t, m - a, m - b - t, m - b, Lin(226, 246, 236, .42f)); } if (Noise(x, 31) > .84f && g > S * 1.4f) { float y = m - g * (.35f + Noise(x, 5) * .45f), t = Px * .45f; Line1(xm - t, xm + t, y - t, y + t, y - t, y + t, Lin(214, 238, 226, .5f)); }
                tl = tl0; tr = tr0; m = q.s;
            }
            if (q.hot > .03f)
            {
                float hl = jl ? (q.hot + q.l.hot) * .5f : q.hot * .5f, hr = jr ? (q.hot + q.r.hot) * .5f : q.hot * .5f, d = q.hotLow + S * 2f, dl = jl ? (d + Mathf.Max(q.l.hotLow, S) + S * 2f) * .5f : d * .7f, dr = jr ? (d + Mathf.Max(q.r.hotLow, S) + S * 2f) * .5f : d * .7f;
                Color32 zero = Heat(.15f, 0f); for (int i = 0; i < 2; i++) { float x0 = i == 0 ? lx : xm, x1 = i == 0 ? xm : rx, a = i == 0 ? tl : m, b = i == 0 ? m : tr, da = i == 0 ? dl : d, db = i == 0 ? d : dr, ha = i == 0 ? hl : q.hot, hb = i == 0 ? q.hot : hr; Color32 ma = Heat(ha * .6f, Mathf.Min(.75f, ha * .9f)), mb = Heat(hb * .6f, Mathf.Min(.75f, hb * .9f)); Quad1(x0, x1, a - da * .45f, a, b - db * .45f, b, ma, Heat(ha, Mathf.Min(.95f, ha * 1.5f)), mb, Heat(hb, Mathf.Min(.95f, hb * 1.5f))); Quad1(x0, x1, a - da, a - da * .45f, b - db, b - db * .45f, zero, ma, zero, mb); Quad1(x0, x1, a, a + S * 2.5f * ha, b, b + S * 2.5f * hb, Heat(.4f, ha * .3f), zero, Heat(.4f, hb * .3f), zero); }
            }
        }
        bool Glass1(int x, int y) { var h = At(x, y); return h != null && h.g.Count > 0 && h.g[0].fused; }
    }

    public class Beamed : MonoBehaviour
    {
        internal MonoBehaviour gun; float next;
        void Use(ActivationPropagation a) { Fire(); } void UseContinuous(ActivationPropagation a) { if (gun is BlasterBehaviour && SandWorld.me != null) SandWorld.me.Expect(); }
        void Fire()
        {
            if (gun == null || !gun.enabled || Clock.On || SandWorld.me == null) return; SandWorld.me.Expect(); if (Time.time < next) return; next = Time.time + .09f; Vector2 p, d; float r = .16f, wait = 0f; var a = gun as BeamCannonBehaviour; var b = gun as RayCannonBehaviour; var c = gun as GenericScifiWeapon40Behaviour;
            if (a != null) { p = a.BarrelPosition; d = a.BarrelDirection; r = .26f; } else if (b != null) { p = b.BarrelPosition; d = b.BarrelDirection; r = .3f; wait = b.RayDelay + .05f; } else if (c != null) { p = c.BarrelPosition; d = c.BarrelDirection; r = .12f; } else if (gun.gameObject.GetComponent("BeamRepeaterBehaviour") != null && gun is CanShoot) { p = ((CanShoot)gun).BarrelPosition; d = gun.transform.right; if (Vector2.Dot(d, p - (Vector2)gun.transform.position) < 0f) d = -d; r = .1f; } else return;
            SandWorld.me.Shine(p, d, r, 2f, wait);
        }
    }
}
