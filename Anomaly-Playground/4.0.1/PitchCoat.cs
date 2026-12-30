
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class Pitch
    {
        class Coat
        {
            internal LimbBehaviour l; internal int j, w, h, n, all, near1; internal GameObject go; internal Texture2D tex; internal SpriteRenderer sr; internal float ppu; internal Vector2 pivot; internal float[] when, rnd; internal bool[] on, rim; internal int[] off; internal Color32[] px; internal bool dirty = true; internal float turn = 999f; internal int alone;
            internal Vector2 Local(int i) { return new Vector2((i % w + .5f - pivot.x) / ppu, (i / w + .5f - pivot.y) / ppu); }
            internal Vector2 World(int i) { return go.transform.TransformPoint(Local(i)); }
            internal void Drop() { if (tex != null) Destroy(tex); if (go != null) Destroy(go); }
        }
        Coat[] coats;

        Coat Paint1(int j)
        {
            var l = L[j]; var s = l.SkinMaterialHandler.renderer; var sp1 = s.sprite; float w0 = 5f, h0 = 14f, pp = 35f; Vector2 pv = new Vector2(2.5f, 7f); if (sp1 != null) { pp = sp1.pixelsPerUnit; w0 = sp1.rect.width; h0 = sp1.rect.height; pv = sp1.pivot; } float k = 1f; if (pp > 60f) k = 35f / pp;
            var c = new Coat { l = l, j = j, w = Mathf.Max(3, Mathf.RoundToInt(w0 * k)) + 2, h = Mathf.Max(3, Mathf.RoundToInt(h0 * k)) + 2, ppu = pp * k, pivot = pv * k + Vector2.one }; int n = c.w * c.h; c.when = new float[n]; c.rnd = new float[n]; c.on = new bool[n]; c.rim = new bool[n]; c.off = new int[n]; c.px = new Color32[n];
            c.go = new GameObject("Pitch coat", typeof(SpriteRenderer), typeof(Optout)); c.go.layer = l.gameObject.layer; c.go.transform.SetParent(l.transform, false); c.tex = new Texture2D(c.w, c.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; c.sr = c.go.GetComponent<SpriteRenderer>(); c.sr.sprite = Sprite.Create(c.tex, new Rect(0, 0, c.w, c.h), new Vector2(c.pivot.x / c.w, c.pivot.y / c.h), c.ppu, 0, SpriteMeshType.FullRect); c.sr.sortingLayerID = s.sortingLayerID; c.sr.sortingOrder = s.sortingOrder + 1;
            float before = 0f; var way = road[j]; for (int q = 0; q < way.Length - 1; q++) before += way[q].l; Vector2 from = way[way.Length - 1].a;
            for (int i = 0; i < n; i++) { int X = i % c.w, Y = i / c.w; c.rim[i] = X == 0 || Y == 0 || X == c.w - 1 || Y == c.h - 1; c.rnd[i] = Random.value; if (!c.rim[i]) c.all++; float lane = 7f * Mathf.Sin(X * .9f + Y * .16f + j * 2.3f) + 4f * Mathf.Sin(X * 1.9f - Y * .33f + j); c.when[i] = 20f + ((before + (c.Local(i) - from).magnitude) / U + lane) * 1.95f + (c.rnd[i] * c.rnd[i] - .3f) * 30f; } return c;
        }
        void Dressed() { coats = new Coat[L.Count]; for (int j = 0; j < L.Count; j++) { coats[j] = Paint1(j); whole[j] = coats[j].all; } }
        void Strip(bool melt) { if (coats == null) return; foreach (var c in coats) if (c != null) { if (melt && c.go != null) c.go.AddComponent<Runoff>().Begin(c.tex, c.px, c.w, c.h); else c.Drop(); } coats = null; }

        bool Bare(Coat c, int i)
        {
            float u = (i % c.w + .5f) / c.w * 2f - 1f, v = (i / c.w + .5f) / c.h; if (mk > 0f && c.l == head && v > .1f && mk * 1.5f > (1f - u) * .2f + (1f - v) * .35f + c.rnd[i] * .22f + .05f) return true; if (su > 0f) { var q = F[c.j]; var ce = F[L.IndexOf(chest)]; Vector2 at1 = Put(q, c.Local(i).x, c.Local(i).y); float d = Mathf.Sqrt((at1.x - ce.x) * (at1.x - ce.x) + (at1.y - ce.y) * (at1.y - ce.y)); if (su * 1.35f > (1f - Mathf.Clamp01(d / (1.7f * Size))) * .9f + c.rnd[i] * .22f + .02f) return true; } return false;
        }
        void Coats(float e)
        {
            if (coats == null) return; int on = 0, all = 0; for (int j = 0; j < coats.Length; j++)
            {
                var c = coats[j]; if (c == null || c.go == null || c.l == null) { cover[j] = 0; continue; } all += c.all; bool away = !flesh.Joined(c.l), dry = false; int n = 0; if (away) { if (Hauled(c.l)) c.alone = 0; else if (++c.alone > 45) dry = true; } else c.alone = 0;
                for (int i = 0; i < c.on.Length; i++)
                {
                    bool w; if (c.rim[i]) continue; if (Bare(c, i)) w = false; else if (c.on[i]) { w = !dry || Random.value > .045f; if (!w && Random.value < .3f && c.go.activeInHierarchy) Drip(c.World(i)); } else if (away || c.off[i] > tick || e < c.when[i]) w = false; else if (c.off[i] == 0 && c.when[i] > e - 3f) w = true; else { int X = i % c.w, Y = i / c.w; bool by = c.n < 3 || X > 1 && c.on[i - 1] || X < c.w - 2 && c.on[i + 1] || Y > 1 && c.on[i - c.w] || Y < c.h - 2 && c.on[i + c.w]; w = by && Random.value < .16f; }
                    if (w != c.on[i]) { c.on[i] = w; c.dirty = true; if (w) c.off[i] = 1; } if (w) n++;
                }
                c.n = n; cover[j] = away ? 0 : n; if (!away) on += n; float k = 1f; string t = kinds[j]; if (hk > 0f) k = 1f + hk * (t == "chest" ? .62f : t == "uparm" ? .72f : t == "arm" ? .95f : t == "head" ? .1f : .36f); c.go.transform.localScale = new Vector3(k, t == "arm" ? 1f + hk * .1f : 1f, 1f); if (c.n > 0 || c.dirty) Shade(c, e);
            }
            cov = all > 0 ? on / (float)all : 0f;
        }
        void Shade(Coat c, float e)
        {
            float a = c.l.transform.eulerAngles.z; bool lights = c.l == head; if (!c.dirty && Mathf.Abs(Mathf.DeltaAngle(a, c.turn)) < 12f && (tick + c.j * 3) % (lights ? 4 : 9) != 0) return; c.dirty = false; c.turn = a;
            float r = a * Mathf.Deg2Rad; Vector2 u = new Vector2(Mathf.Sin(r) * Mathf.Sign(c.l.transform.lossyScale.x), Mathf.Cos(r) * Mathf.Sign(c.l.transform.lossyScale.y)); int ux = Mathf.Abs(u.x) > .42f ? (int)Mathf.Sign(u.x) : 0, uy = Mathf.Abs(u.y) > .42f ? (int)Mathf.Sign(u.y) : 0; int W = c.w, H = c.h;
            System.Func<int, int, bool> at = (X, Y) => X >= 0 && Y >= 0 && X < W && Y < H && c.on[Y * W + X];
            for (int i = 0; i < c.on.Length; i++) if (c.rim[i]) { int X = i % W, Y = i / W, ix = Mathf.Clamp(X, 1, W - 2), iy = Mathf.Clamp(Y, 1, H - 2); bool corner = ix != X && iy != Y; c.on[i] = !corner && c.on[iy * W + ix] && !Bare(c, i) && Mathf.Sin((X + Y) * .42f + tick * .03f + c.j * 1.7f) + .7f * Mathf.Sin((X - Y) * .27f - tick * .021f + c.j) > -.35f; }
            for (int i = 0; i < c.on.Length; i++)
            {
                if (!c.on[i]) { c.px[i] = none; continue; } int X = i % W, Y = i / W; bool top = !at(X + ux, Y + uy), low = !at(X - ux, Y - uy), under = !top && !at(X + ux * 2, Y + uy * 2); float s = Mathf.Sin((ux != 0 ? Y : X) * .55f + c.j * 2.1f + tick * .012f), g = Mathf.Sin(X * .8f + Y * .35f + c.j) + Mathf.Sin(Y * .5f - X * .4f + tick * .01f + c.j * 3f);
                c.px[i] = top ? s > .72f ? sp : s > -.4f ? hi : md : low ? lo : under ? s > .5f ? hi : md : g > 1.5f ? hi : g < -.7f ? lo : md; if (e < c.when[i] + 16f && c.when[i] > 0f && !top) c.px[i] = Hash(i, tick / 6) > .5f ? hi : md;
            }
            if (lights && c.n > c.all * .6f && mk < .25f && su < .15f) for (int k = 0; k < 5; k++) { if ((tick + k * 37) % 170 < 7) continue; float b = k * 1.26f + tick * .011f + seed; int X = Mathf.RoundToInt(W * (.58f + .24f * Mathf.Cos(b + k))), Y = Mathf.RoundToInt(H * (.52f + .22f * Mathf.Sin(b * 1.3f + k * 2f))); if (at(X, Y)) { c.px[Y * W + X] = new Color32(255, 214, 138, 255); if (at(X - 1, Y)) c.px[Y * W + X - 1] = new Color32(120, 82, 30, 255); } }
            c.tex.SetPixels32(c.px); c.tex.Apply(false, false);
        }
        bool Hauled(LimbBehaviour l) { for (int n = 0; n < 6 && l != null; n++) { Reel r; if (reels.TryGetValue(l, out r)) { var o = flesh.Above(l); return o != null && ((Vector2)o.transform.position - (Vector2)l.transform.position).magnitude < Reach * Mathf.Sqrt(Size) * 1.15f; } if (flesh.Lost(l)) return false; l = flesh.Above(l); } return false; }
        int drip; void Drip(Vector2 p) { for (int k = 0; k < 40; k++) { drip = (drip + 1) % N; if (st[drip] != 0) continue; x[drip] = p.x; y[drip] = p.y; Off(drip, Rnd(-.5f, .5f), Rnd(-1f, .2f), tick + 24); return; } }
        int Chip(Vector2 p, float r, float a, float b, int most)
        {
            if (coats == null) return 0; int n = 0, k = 0; foreach (var c in coats) { if (c == null || c.go == null || c.n == 0 || ((Vector2)c.go.transform.position - p).sqrMagnitude > 1f) continue; for (int i = 0; i < c.on.Length && n < most; i++) { if (!c.on[i] || c.rim[i]) continue; Vector2 w = c.World(i); if ((w - p).sqrMagnitude > r * r * (.6f + c.rnd[i] * .6f)) continue; c.on[i] = false; c.off[i] = tick + (int)Rnd(35f, 110f); c.when[i] = 0f; c.dirty = true; n++; while (k < N && st[k] != 0) k++; if (k < N && Random.value < .6f) { x[k] = w.x; y[k] = w.y; Off(k, a * Rnd(.2f, 1f) + Rnd(-2.6f, 2.6f), b * Rnd(.2f, 1f) + Rnd(0f, 3f), tick + (int)Rnd(30f, 80f)); k++; } } } return n;
        }
        void Fresh(LimbBehaviour l) { int j = L.IndexOf(l); if (j < 0 || coats == null || coats[j] == null) return; var c = coats[j]; Vector2 h = flesh.Hinge(l); float e = tick - t0; for (int i = 0; i < c.on.Length; i++) { c.on[i] = false; c.off[i] = 0; c.when[i] = e + 6f + (c.Local(i) - h).magnitude / U * 1.6f + c.rnd[i] * 24f; } c.dirty = true; if (l.Collider != null) { if (arms != null) foreach (var a in arms) if (a.tip != null) foreach (var q in a.tip.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(q, l.Collider, true); foreach (var b in steel) if (b != null) Physics2D.IgnoreCollision(b.GetComponent<Collider2D>(), l.Collider, true); } if (c.go != null) { var s = c.l.SkinMaterialHandler.renderer; c.sr.enabled = true; c.sr.sortingOrder = s.sortingOrder + 1; } }


        class Reel { internal float o, strain; internal int wait; internal float[] sag; } readonly Dictionary<LimbBehaviour, Reel> reels = new Dictionary<LimbBehaviour, Reel>(); internal static float Reach = 3.4f, Stretch = .68f, Grip = 5f; internal static bool Wall = true; bool renew;
        static PhysicalBehaviour InHand { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; return c != null && c.CurrentTool != null && Input.GetMouseButton(0) ? c.CurrentTool.ActiveSingleSelected : null; } }
        void Reels()
        {
            var drag = InHand; float K = Size, far = Reach * Mathf.Sqrt(K); foreach (var l in L)
            {
                if (l == null) continue; if (su > .4f || !flesh.Torn(l)) { reels.Remove(l); continue; } var over = flesh.Above(l); if (over == null || !Clad(over)) continue; Reel r; if (!reels.TryGetValue(l, out r)) { r = new Reel { sag = new float[4], wait = tick + 14 }; for (int i = 0; i < 4; i++) r.sag[i] = (i - 1.5f) * 9f + Rnd(-5f, 5f); reels[l] = r; }
                Vector2 a = over.transform.TransformPoint(flesh.HingeAbove(l)), b = l.transform.TransformPoint(flesh.Hinge(l)), d = a - b; float len = d.magnitude; if (r.wait > tick || len > far && r.o <= 0f) { r.o = Mathf.Max(0f, r.o - .08f); if (r.o > 0f) Threads(a, b, r, K); continue; } r.o = Mathf.Min(1f, r.o + 1f / (5f + len / U * .07f)); if (len > far * 1.06f) { Snap1(a, b, r); continue; } Threads(a, b, r, K); if (r.o < 1f) continue;
                bool held = false; foreach (var q in flesh.With(l)) if (drag != null && q.PhysicalBehaviour == drag) held = true; r.strain = Mathf.Max(0f, r.strain + (held && len > .9f ? len * .012f : -.03f)); if (r.strain > 1f) { Snap1(a, b, r); continue; }
                if (len < .15f && !held) { flesh.Rejoin(l); reels.Remove(l); Shake(2f, a); int j = L.IndexOf(l); if (j >= 0 && coats != null && coats[j] != null) coats[j].dirty = true; return; }
                Vector2 u = d / Mathf.Max(.001f, len); float pull = Mathf.Min(1f, .35f + len) * 24f / 60f * (1f + .35f * Mathf.Sin(tick * .22f)); foreach (var q in flesh.With(l)) { var o = q.PhysicalBehaviour.rigidbody; float f = q == l ? 1f : .5f; o.velocity = (o.velocity + u * pull * f) * .965f - G * (o.gravityScale * .75f * f); if (len < .5f) o.velocity = Vector2.Lerp(o.velocity, u * 2.4f + over.PhysicalBehaviour.rigidbody.velocity, .12f); }
                over.PhysicalBehaviour.rigidbody.velocity -= u * pull * .12f;
            }
            if (renew && tick % 30 == 0) { if (!flesh.Renew(Clad)) { bool busy = false; foreach (var l in L) if (l != null && flesh.Growing(l)) busy = true; if (!busy) renew = false; } else { mass = Mathf.Max(.3f, mass - .05f); foreach (var l in L) if (l != null && flesh.Growing(l) && !fresh.Contains(l)) { fresh.Add(l); Fresh(l); } } } if (!renew) fresh.Clear();
        }
        readonly HashSet<LimbBehaviour> fresh = new HashSet<LimbBehaviour>();
        void Threads(Vector2 a, Vector2 b, Reel r, float K) { Vector2 end = Vector2.Lerp(a, b, r.o); float slack = 1f - Mathf.Clamp01(r.strain), l = (end - a).magnitude; for (int i = 0; i < 4; i++) { Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * ((i - 1.5f) * 4.5f * U); Rope(a + n, end + n, (2f - r.strain * .5f) * K, 1.4f, (r.sag[i] * slack + (i - 1.5f) * 5f * (1.2f - slack)) * Mathf.Min(1f, l * 1.4f), 1.5f + 3f * slack); } if (r.o >= 1f) { ex.Add(new Ball { x = b.x, y = b.y, r = 7f * K * U }); ex.Add(new Ball { x = a.x, y = a.y, r = 7f * K * U }); } }
        void Snap1(Vector2 a, Vector2 b, Reel r) { r.o = 0f; r.strain = 0f; r.wait = tick + 55; int k = 0; for (int i = 0; i < 26; i++) { while (k < N && st[k] != 0) k++; if (k >= N) break; Vector2 p = Vector2.Lerp(a, b, Random.value); x[k] = p.x; y[k] = p.y; Off(k, Rnd(-2f, 2f), Rnd(-1f, 2f), tick + 40); } }
        internal bool Missing { get { foreach (var l in L) if (l != null && flesh.Lost(l)) return true; return false; } }


        class Glue { internal Collider2D c; internal Vector2 there, here, up; internal bool on, fast; internal GameObject pin; internal SpringJoint2D j; internal void Off() { on = false; if (pin != null) Destroy(pin); pin = null; j = null; } } Glue[] glue; int slick;
        static readonly Collider2D[] by = new Collider2D[24];
        void Unglue(int n) { slick = Mathf.Max(slick, tick + n); if (glue != null) foreach (var g in glue) if (g.on) g.Off(); }
        void Sticky(float K)
        {
            if (glue == null || glue.Length != L.Count) { if (glue != null) foreach (var g in glue) g.Off(); glue = new Glue[L.Count]; for (int i = 0; i < glue.Length; i++) glue[i] = new Glue(); }
            for (int j = 0; j < L.Count; j++)
            {
                var l = L[j]; var g = glue[j]; if (l == null || coats == null || coats[j] == null || coats[j].n < coats[j].all * .4f || !l.gameObject.activeSelf || slick > tick) { if (g.on) g.Off(); continue; } var t = l.transform; var c = coats[j]; var rl = l.PhysicalBehaviour.rigidbody;
                if ((tick + j) % 5 == 0 && (!g.on || !g.fast || Loose1(g)))
                {
                    float hw = (c.w - 2) * .5f / c.ppu; Vector2 mid = new Vector2((c.w * .5f - c.pivot.x) / c.ppu, (c.h * .5f - c.pivot.y) / c.ppu); float bd = 1e9f; Collider2D best = null; Vector2 at = Vector2.zero, from = Vector2.zero, own = Vector2.zero;
                    for (int e = 0; e < 2; e++)
                    {
                        Vector2 here = mid + new Vector2(0f, (e == 0 ? -.36f : .3f) * (c.h - 2) / c.ppu), p = t.TransformPoint(here); float R1 = hw * Mathf.Abs(t.lossyScale.x) + .05f; if (kinds[j] == "leg") R1 += .03f; int n = Physics2D.OverlapCircleNonAlloc(p, R1, by, SandWorld.SolidMask);
                        for (int i = 0; i < n; i++) { var q = by[i]; if (q.isTrigger || q.attachedRigidbody != null && (q.attachedRigidbody.mass < .02f || q.attachedRigidbody == rb || q.attachedRigidbody.bodyType == RigidbodyType2D.Kinematic) || SandWorld.Surface(q) || q.GetComponent<PitchTip>() != null || q.GetComponent<PitchBlade>() != null) continue; var o = q.GetComponent<LimbBehaviour>(); if (o != null && o.Person == host) continue; Vector2 z = q.ClosestPoint(p); float d = (z - p).magnitude; if (d <= R1 && d < bd) { bd = d; best = q; at = z; from = p; own = here; } }
                    }
                    if (best != null)
                    {
                        g.Off(); g.on = true; g.c = best; g.up = (from - at).sqrMagnitude > 1e-6f ? (from - at).normalized : Vector2.up; g.here = own; g.there = best.transform.InverseTransformPoint(at);
                        g.fast = Still(best) && g.up.y < .6f; if (g.fast && rl.velocity.magnitude < 9f) { g.pin = new GameObject("Pitch hold", typeof(Rigidbody2D), typeof(Optout)); g.pin.transform.position = at; var pr = g.pin.GetComponent<Rigidbody2D>(); pr.bodyType = RigidbodyType2D.Static; var s = g.j = g.pin.AddComponent<SpringJoint2D>(); s.autoConfigureDistance = false; s.autoConfigureConnectedAnchor = false; s.connectedBody = rl; s.anchor = Vector2.zero; s.connectedAnchor = t.InverseTransformPoint(Vector2.Lerp(at, from, .85f)); s.distance = .01f; s.frequency = Grip; s.dampingRatio = .75f; s.enableCollision = true; }
                    }
                }
                if (!g.on) continue; if (g.c == null || !g.c.enabled) { g.Off(); continue; }
                Vector2 b = g.c.transform.TransformPoint(g.there), a = t.TransformPoint(g.here), dl = b - a; float len = dl.magnitude, most = Stretch * K; if (len > most + .1f) { g.Off(); int k = 0; for (int i = 0; i < 6; i++) { while (k < N && st[k] != 0) k++; if (k < N) { Vector2 p = Vector2.Lerp(a, b, Random.value); x[k] = p.x; y[k] = p.y; Off(k, Rnd(-.6f, .6f), Rnd(-1f, .4f), tick + 30); } } continue; }
                Vector2 along = new Vector2(g.up.y, -g.up.x); if (along.x < 0f) along = -along; Rope(b - along * (7f * K * U) + g.up * (2f * U), b + along * (9f * K * U) + g.up * (2f * U), 3.4f * K, 2.6f * K); if (len > .06f * K) Rope(a, b, 3.4f * K, 2.4f, 0f, 1f);
                if (g.fast) continue; rl.velocity += dl / Mathf.Max(.01f, len) * (Mathf.Min(1f, len * 8f) * 6f / 60f); var r = g.c.attachedRigidbody; if (r != null && r.bodyType == RigidbodyType2D.Dynamic && r.constraints != RigidbodyConstraints2D.FreezeAll) { r.velocity = Vector2.Lerp(r.velocity, rl.velocity, .12f * Mathf.Min(1f, .5f / r.mass)) - dl / Mathf.Max(.01f, len) * (Mathf.Min(1f, len * 8f) * 16f / 60f) * Mathf.Min(1f, .4f / r.mass) - G * (r.gravityScale * .8f * Mathf.Min(1f, .4f / r.mass)); }
            }
        }
        static bool Loose1(Glue g) { if (g.c == null || !g.c.enabled) return true; Vector2 b = g.c.transform.TransformPoint(g.there); return (g.c.ClosestPoint(b) - b).sqrMagnitude > .004f; }


        internal static PhysicalProperties Keen(float tip, Vector2 way)
        {
            var a = ModAPI.FindSpawnable("Sword"); var like = a != null && a.Prefab != null ? a.Prefab.GetComponent<PhysicalBehaviour>() : null; var from = like != null && like.Properties != null ? like.Properties : ModAPI.FindPhysicalProperties("Metal"); var p = Instantiate(from); p.Sharp = true; p.SharpAxes = new[] { new SharpAxis(way, -.02f, tip, true, false) }; p.SharpForceThresholdMultiplier = .15f; p.LodgeStrengthMultiplier = .1f; p.Conducting = false; p.SparksOnSlide = false; p.Flammability = .3f; return p;
        }
        internal static bool Lodged(PhysicalBehaviour p) { if (p != null && p.penetrations != null) foreach (var q in p.penetrations) if (q != null && q.Active) return true; return false; }
        internal static void Unlodge(PhysicalBehaviour p) { if (p == null || p.penetrations == null) return; foreach (var q in p.penetrations.ToArray()) if (q != null && q.Active) p.gameObject.SendMessage("DestroyStabJoint", q, SendMessageOptions.DontRequireReceiver); }
        internal static Sprite edge; internal static Sprite Edge()
        {
            if (edge != null) return edge; const int w = 7, h = 26; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var q = new Color32[w * h]; for (int y = 0; y < h; y++) { float k = y / (float)(h - 1), half = Mathf.Lerp(.2f, 3.1f, Mathf.Pow(k, .6f)) * (y > h - 4 ? .8f : 1f), mid = 3f + Mathf.Sin(k * 2.2f) * .7f - .5f; for (int x1 = 0; x1 < w; x1++) { float d = x1 - mid; if (Mathf.Abs(d) > half) continue; q[y * w + x1] = d > half - 1f ? sp : d > half - 2f ? hi : d < -half + 1f ? lo : md; } } t.SetPixels32(q); t.Apply(false, false); return edge = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.45f, .92f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect);
        }
        readonly PitchBlade[] steel = new PitchBlade[2];
        void Blades() { for (int s = 0; s < 2; s++) { var h = s == 0 ? handA : handB; bool want = blade[s] && h != null && !flesh.Lost(h) && su < .4f; if (want && steel[s] == null) steel[s] = PitchBlade.Make(this, h, sr); else if (!want && steel[s] != null) { steel[s].Away(); steel[s] = null; } } }
        internal IEnumerable<Collider2D> Own() { foreach (var l in L) if (l != null && l.Collider != null) yield return l.Collider; }
    }

    public class Runoff : MonoBehaviour
    {
        Texture2D tex; Color32[] px; int w, h; float t; internal void Begin(Texture2D a, Color32[] b, int c, int d) { tex = a; px = b; w = c; h = d; }
        void FixedUpdate() { t += Time.fixedDeltaTime; bool any = false; for (int i = 0; i < px.Length; i++) { if (px[i].a == 0) continue; if (Random.value < .04f + t * .35f * (.3f + i / w / (float)h)) px[i] = new Color32(0, 0, 0, 0); else any = true; } tex.SetPixels32(px); tex.Apply(false, false); if (!any || t > 2f) Destroy(gameObject); }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }

    public class PitchBlade : MonoBehaviour
    {
        Pitch it; internal LimbBehaviour arm; internal Rigidbody2D rb; FixedJoint2D j; internal const float Long = .62f;
        internal static PitchBlade Make(Pitch p, LimbBehaviour h, SpriteRenderer like)
        {
            var go = new GameObject("Pitch blade", typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects"); var b = go.AddComponent<PitchBlade>(); b.it = p; b.arm = h; var s = go.GetComponent<SpriteRenderer>(); s.sprite = Pitch.Edge(); s.sortingLayerID = like.sortingLayerID; s.sortingOrder = like.sortingOrder - 1; float k = Mathf.Abs(h.transform.lossyScale.y); go.transform.localScale = new Vector3(Mathf.Sign(h.transform.lossyScale.x) * k, k, 1f); go.transform.rotation = h.transform.rotation; go.transform.position = p.Hand(h);
            var rb = b.rb = go.AddComponent<Rigidbody2D>(); rb.useAutoMass = false; rb.mass = .12f; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; var c = go.AddComponent<BoxCollider2D>(); c.size = new Vector2(.06f, Long); c.offset = new Vector2(0f, -Long * .5f); foreach (var o in p.Own()) Physics2D.IgnoreCollision(c, o, true);
            var ph = go.AddComponent<PhysicalBehaviour>(); ph.Properties = Pitch.Keen(Long, Vector2.down); ph.SpawnSpawnParticles = false; ph.LooseEndSize = .16f; ph.MaximumStabVictims = 4; ph.StabCausesWound = true; ph.Deletable = false; ph.PlaySliderSound = false; go.AddComponent<AudioSourceTimeScaleBehaviour>();
            b.j = go.AddComponent<FixedJoint2D>(); b.j.connectedBody = h.PhysicalBehaviour.rigidbody; b.j.enableCollision = false; b.j.autoConfigureConnectedAnchor = false; b.j.anchor = Vector2.zero; b.j.connectedAnchor = h.transform.InverseTransformPoint(p.Hand(h)); return b;
        }
        internal bool keep; int stuck, off; PhysicalBehaviour ph1; PhysicalBehaviour Ph { get { if (ph1 == null) ph1 = GetComponent<PhysicalBehaviour>(); return ph1; } } internal bool Stuck { get { return Pitch.Lodged(Ph); } }
        internal void Free() { Pitch.Unlodge(Ph); GetComponent<Collider2D>().enabled = false; off = 14; stuck = 0; }
        internal void Away() { Pitch.Unlodge(Ph); Destroy(gameObject); }
        void Use(ActivationPropagation a) { if (it != null && it.host != null) PitchKeys.Begin(it, it.SlotOf(arm)); }
        void FixedUpdate() { if (it == null || arm == null) { Destroy(gameObject); return; } if (off > 0 && --off == 0) { var c = GetComponent<Collider2D>(); c.enabled = true; foreach (var o in it.Own()) Physics2D.IgnoreCollision(c, o, true); } if (Stuck && !keep) { if (++stuck > 34) Free(); } else stuck = 0; }
    }

    public class PitchTip : MonoBehaviour
    {
        internal Pitch it; internal int i; internal Rigidbody2D rb; internal PhysicalBehaviour ph; CircleCollider2D hand; BoxCollider2D spike; PhysicalProperties dull, keen; internal bool sharp; bool started; internal const float Long = .4f;
        internal static PitchTip Make(Pitch p, int i, Vector2 at, SpriteRenderer like)
        {
            var go = new GameObject("Pitch hand", typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects"); go.transform.position = at; var t = go.AddComponent<PitchTip>(); t.it = p; t.i = i; var s = go.GetComponent<SpriteRenderer>(); s.sprite = Ball(); s.sortingLayerID = like.sortingLayerID; s.sortingOrder = like.sortingOrder - 1;
            t.rb = go.AddComponent<Rigidbody2D>(); t.rb.useAutoMass = false; t.rb.mass = .14f; t.rb.gravityScale = 0f; t.rb.drag = 1f; t.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; t.hand = go.AddComponent<CircleCollider2D>(); t.hand.radius = .085f; t.spike = go.AddComponent<BoxCollider2D>(); t.spike.size = new Vector2(.05f, Long); t.spike.offset = new Vector2(0f, Long * .5f); t.spike.enabled = false; foreach (var o in p.Own()) { Physics2D.IgnoreCollision(t.hand, o, true); Physics2D.IgnoreCollision(t.spike, o, true); }
            s.enabled = false; t.dull = Quiet.Stone(); t.ph = go.AddComponent<PhysicalBehaviour>(); t.ph.DisplayBloodDecals = false; t.ph.Properties = t.dull; t.ph.SpawnSpawnParticles = false; t.ph.PlaySliderSound = false; t.ph.Deletable = false; t.ph.OverrideImpactSounds = new AudioClip[0]; t.ph.OverrideShotSounds = new AudioClip[0]; t.ph.LooseEndSize = .14f; t.ph.MaximumStabVictims = 2; t.ph.StabCausesWound = true; go.AddComponent<AudioSourceTimeScaleBehaviour>(); t.started = true; return t;
        }
        static Sprite ball; static Sprite Ball() { if (ball != null) return ball; const int n = 7; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var q = new Color32[n * n]; for (int i = 0; i < q.Length; i++) { float x = i % n - 3f, y = i / n - 3f; if (x * x + y * y < 11f) q[i] = y > 1.5f ? new Color32(33, 34, 43, 255) : new Color32(8, 8, 11, 255); } t.SetPixels32(q); t.Apply(false, false); return ball = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect); }
        internal void Point(bool on) { if (off > 0 && --off == 0 && sharp) spike.enabled = true; if (on == sharp || !started) return; if (!on) Pitch.Unlodge(ph); off = 0; sharp = on; if (keen == null) keen = Pitch.Keen(Long, Vector2.up); hand.enabled = !on; spike.enabled = on; hand.isTrigger = false; ph.Properties = on ? keen : dull; ph.ResetColliderArray(); }
        internal bool Stuck { get { return Pitch.Lodged(ph); } } int off; internal void Free() { Pitch.Unlodge(ph); if (sharp && off == 0) { spike.enabled = false; off = 9; } }
        GameObject line; EdgeCollider2D body; readonly Vector2[] way = new Vector2[9];
        internal void Along(Vector2 a, Vector2 m, Vector2 b, bool on)
        {
            if (line == null) { line = new GameObject("Pitch arm", typeof(Rigidbody2D), typeof(Optout)); line.layer = gameObject.layer; var r = line.GetComponent<Rigidbody2D>(); r.bodyType = RigidbodyType2D.Kinematic; body = line.AddComponent<EdgeCollider2D>(); body.edgeRadius = .035f; body.enabled = false; }
            if (body.enabled != on) { body.enabled = on; if (on) { foreach (var o in it.Own()) Physics2D.IgnoreCollision(body, o, true); foreach (var o in FindObjectsOfType<PitchTip>()) if (o.it == it) { Physics2D.IgnoreCollision(body, o.hand, true); Physics2D.IgnoreCollision(body, o.spike, true); } } } if (!on) return;
            for (int k = 0; k < way.Length; k++) { float t = .3f + .66f * k / (way.Length - 1), u = 1f - t; way[k] = a * (u * u) + m * (2f * u * t) + b * (t * t); } body.points = way;
        }
        void OnDestroy() { if (line != null) Destroy(line); }
        internal void Plain(bool on) { if (ph.HasOutline == !on) return; ph.HasOutline = !on; if (on) ph.ShowOutline = false; }
        DistanceJoint2D leash; internal void Leash(Vector2 from, float max) { if (leash == null) { leash = gameObject.AddComponent<DistanceJoint2D>(); leash.autoConfigureConnectedAnchor = false; leash.autoConfigureDistance = false; leash.maxDistanceOnly = true; leash.anchor = Vector2.zero; } leash.connectedAnchor = from; leash.distance = max; }
        internal void Holding(bool on) { if (!sharp && hand.isTrigger != on) hand.isTrigger = on; }
        internal bool Dragged { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; return c != null && c.CurrentTool != null && c.CurrentTool.ActiveSingleSelected == ph && Input.GetMouseButton(0); } }
        void Use(ActivationPropagation a) { if (it != null) it.Grasp(i); }
        void OnCollisionEnter2D(Collision2D c) { if (sharp && c.relativeVelocity.magnitude > 7f && Bunker.me != null && (c.rigidbody == null || c.rigidbody.bodyType == RigidbodyType2D.Static) && c.contactCount > 0) { var q = c.GetContact(0); Bunker.me.Bite(q.point, .1f, q.normal, 2); } }
        void FixedUpdate() { if (it == null || it.host == null) Destroy(gameObject); }
    }
}
