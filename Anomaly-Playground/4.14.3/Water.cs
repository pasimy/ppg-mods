
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class WaterField : MonoBehaviour
    {
        static WaterField me; internal static bool Any { get { return me != null && me.lo <= me.hi; } }
        internal const float S = SandWorld.S; const int N = 2600, Mid = N / 2, Drops = 900, Quads = N * 3 + Drops; const float None = -9999f, Shut = 9999f;
        readonly float[] w = new float[N], rock = new float[N], sand = new float[N], run = new float[N], foam = new float[N], murk = new float[N], ease = new float[N], roof = new float[N], drift = new float[N]; int asked; readonly bool[] known = new bool[N]; readonly Collider2D[] on = new Collider2D[N]; int lo = N, hi = -1, tick; float acc;
        struct Drop { internal Vector2 p, v; internal float a; } readonly Drop[] drops = new Drop[Drops]; int nd;
        internal static float Lift = 0f, Thick = 0f; internal static int Layer, Order = 40; static bool set;
        Mesh mesh; readonly Vector3[] vs = new Vector3[Quads * 4]; readonly Color32[] cs = new Color32[Quads * 4]; int drawn;
        static readonly RaycastHit2D[] ray = new RaycastHit2D[96]; static readonly Collider2D[] near = new Collider2D[600]; static readonly HashSet<PhysicalBehaviour> wet = new HashSet<PhysicalBehaviour>(); static readonly Dictionary<PhysicalBehaviour, float> into = new Dictionary<PhysicalBehaviour, float>();

        internal static WaterField Get()
        {
            if (me == null) { var g = new GameObject("Bunker water"); me = g.AddComponent<WaterField>(); if (!set) { Layer = SandWorld.Get().sortLayer; Order = SandWorld.Get().sortOrder + 30; } me.mesh = SandWorld.Quads(g, Quads, Layer, Order); for (int i = 0; i < N; i++) me.rock[i] = None; }
            return me;
        }
        internal static void Look(int layer, int order) { Layer = layer; Order = order; set = true; }
        static int At(float x) { return Mathf.FloorToInt(x / S) + Mid; }
        static float X(int i) { return (i - Mid + .5f) * S; }
        float Seen(int i) { float t = Top(i); return roof[i] != 0f && t > roof[i] ? Mathf.Max(Bed(i), roof[i]) : t; }
        float Bed(int i) { return rock[i] + sand[i]; }
        float Top(int i) { return rock[i] + sand[i] + w[i]; }
        internal static bool Under(Vector2 p) { if (!Any) return false; int i = At(p.x); return i > 0 && i < N && me.w[i] > .03f && p.y < me.Seen(i) && p.y > me.rock[i] - .05f; }
        internal static float In(PhysicalBehaviour p) { float f; return Any && p != null && into.TryGetValue(p, out f) ? f : 0f; }
        internal static float Surface(float x) { if (!Any) return None; int i = At(x); return i > 0 && i < N && me.w[i] > .05f ? me.Seen(i) : None; }
        internal static float Flow(float x) { if (!Any) return 0f; int i = At(x); return i > 0 && i < N && me.w[i] > .05f ? me.Speed(i) : 0f; }
        float Speed(int i) { return Mathf.Clamp((run[i] + run[i - 1]) * .5f * 120f / Mathf.Max(.12f, w[i]) * S, -7f, 7f); }


        bool Inside(Vector2 o, out Collider2D c) { asked++; int m = Physics2D.OverlapPointNonAlloc(o, near, SandWorld.SolidMask); for (int k = 0; k < m; k++) if (Holds(near[k])) { c = near[k]; return true; } c = null; return false; }
        void Probe(int i, float from, float to = 9999f)
        {
            to = Mathf.Max(to, from - 24f); Vector2 o = new Vector2(X(i), from); float best = float.MaxValue, y = None; Collider2D c, shut = null; roof[i] = 0f; bool solid1 = Inside(o, out c); if (solid1) shut = c;
            if (to < from - .1f && (solid1 || Physics2D.LinecastNonAlloc(o, new Vector2(o.x, to + .12f), ray, SandWorld.SolidMask) > 0))
            {
                float open = solid1 ? None : from, wide = 0f, at = None; for (float h = from - S; h > to - S; h -= S) { bool f = h > to && !Inside(new Vector2(o.x, h), out c); if (f && open < None + 1f) open = h; if (!f && open > None + 1f) { if (open - h > wide + .02f) { wide = open - h; at = open; } open = None; } }
                if (at > None + 1f) { solid1 = false; if (at < from - .01f) { o.y = at; roof[i] = at + S * .5f; } }
            }
            if (solid1) { best = 0f; y = Shut; c = shut; } else c = null;
            int n = best <= 0f ? 0 : Physics2D.RaycastNonAlloc(o, Vector2.down, ray, 26f, SandWorld.SolidMask);
            for (int k = 0; k < n; k++)
            {
                var h = ray[k]; if (h.collider.isTrigger || h.distance >= best || SandWorld.Surface(h.collider)) continue; var r = h.rigidbody; if (r != null && r.bodyType != RigidbodyType2D.Static && r.constraints != RigidbodyConstraints2D.FreezeAll) continue;
                best = h.distance; y = h.distance <= 0f ? Shut : h.point.y; c = h.collider;
            }
            if (y > Shut - 1f && w[i] > 0f && rock[i] < Shut - 1f) { float q = w[i] * .5f; w[i] = 0f; if (i > 1) w[i - 1] += q; if (i < N - 2) w[i + 1] += q; }
            if (y < None + 1f && w[i] > .02f && rock[i] > None + 1f && rock[i] < Shut - 1f && n >= ray.Length) return;
            float bed = y > None + 1f && y < Shut - 1f ? SandWorld.Get().Bed(X(i), y) * S : 0f, more = bed - sand[i]; bool same = Mathf.Abs(rock[i] - y) < .02f;
            if (same && more != 0f && w[i] > .12f && w[i] - more > .05f) { int n0 = Mathf.Max(2, i - 24), n1 = Mathf.Min(N - 3, i + 24), m = 0; for (int k = n0; k <= n1; k++) if (w[k] > .12f) m++; float part = more / m; w[i] -= more; for (int k = n0; k <= n1; k++) if (k == i || w[k] > .12f) w[k] = Mathf.Max(0f, w[k] + part); }
            rock[i] = y; on[i] = c; known[i] = true; sand[i] = bed;
        }
        static bool Holds(Collider2D c) { if (c.isTrigger || SandWorld.Surface(c)) return false; var r = c.attachedRigidbody; return r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll; }
        void Look()
        {
            asked = 0;
            for (int i = Mathf.Max(2, lo - 1); i <= Mathf.Min(N - 3, hi + 1); i++)
            {
                bool here = w[i] > .001f; if (!here && w[i - 1] <= .001f && w[i + 1] <= .001f) { known[i] = false; run[i] = 0f; continue; }
                if (known[i] && (i + tick) % 16 != 0 || asked > 5000) continue; float from = None;
                if (here && rock[i] > None + 1f && rock[i] < Shut - 1f) from = Top(i); if (w[i - 1] > .001f && known[i - 1]) from = Mathf.Max(from, Top(i - 1)); if (w[i + 1] > .001f && known[i + 1]) from = Mathf.Max(from, Top(i + 1)); if (from < None + 1f) continue; float to = 9999f; if (here && rock[i] > None + 1f && rock[i] < Shut - 1f) to = Bed(i); for (int k = -1; k < 2; k += 2) if (w[i + k] > .001f && known[i + k] && rock[i + k] > None + 1f && rock[i + k] < Shut - 1f) to = Mathf.Min(to, Bed(i + k)); Probe(i, from + .05f, to);
            }
        }
        internal static void Stir(float x, float r) { if (!Any) return; for (int i = Mathf.Max(1, At(x - r)); i <= Mathf.Min(N - 2, At(x + r)); i++) if (me.w[i] > .001f || me.w[i - 1] > .001f || me.w[i + 1] > .001f) me.known[i] = false; }


        internal static void Fill(float x0, float x1, float level)
        {
            var f = Get(); for (int i = At(x0); i <= At(x1); i++) { if (i < 2 || i > N - 3) continue; f.Probe(i, level); if (f.rock[i] < None + 1f || f.rock[i] > Shut - 1f) continue; f.w[i] = Mathf.Max(0f, level - f.Bed(i)); f.Range(i); }
        }
        internal static void Drain() { if (me == null) return; for (int i = 0; i < N; i++) { me.w[i] = me.run[i] = me.sand[i] = me.foam[i] = me.murk[i] = me.roof[i] = me.drift[i] = 0f; me.rock[i] = None; me.known[i] = false; me.on[i] = null; } me.lo = N; me.hi = -1; me.nd = 0; }
        void Range(int i) { if (w[i] <= 0f) return; if (i < lo) lo = i; if (i > hi) hi = i; }
        internal void Add(float x, float y, float a)
        {
            int i = At(x); if (i < 2 || i > N - 3) return; if (w[i] <= .001f || !known[i]) { Probe(i, y + .08f); if (rock[i] < None + 1f || rock[i] > Shut - 1f) return; } else if (y < rock[i] - .5f || rock[i] < None + 1f) return;
            w[i] += a; foam[i] = Mathf.Min(1f, foam[i] + .25f); Range(i);
        }
        internal static void Spray(Vector2 p, Vector2 v, float a) { var f = Get(); if (f.nd >= Drops) { if (a > 0f) f.Add(p.x, p.y, a); return; } f.drops[f.nd++] = new Drop { p = p, v = v, a = a }; }
        internal static void Sweep(Vector2 p, float r) { if (!Any) return; for (int i = At(p.x - r); i <= At(p.x + r); i++) if (i > 0 && i < N && me.w[i] > 0f && p.y > me.Bed(i) - .3f && p.y < me.Top(i) + r) me.w[i] = Mathf.Max(0f, me.w[i] * .93f - .01f); }
        internal static float Total { get { if (me == null) return 0f; float n = 0f; for (int i = me.lo; i <= me.hi; i++) n += me.w[i] * S; for (int i = 0; i < me.nd; i++) n += me.drops[i].a * S; return n; } }


        void Step()
        {
            for (int it = 0; it < 2; it++)
            {
                int a = Mathf.Max(2, lo - 1), b = Mathf.Min(N - 3, hi + 1);
                for (int i = a; i < b; i++)
                {
                    float p = w[i], q = w[i + 1]; if (p < .0001f && q < .0001f) { run[i] = 0f; continue; } if (!known[i] || !known[i + 1]) { run[i] = 0f; continue; }
                    float e = Mathf.Clamp(Top(i) - Top(i + 1), -30f, 30f), f = (run[i] + e * .11f) * (p + q < .28f ? .86f : .991f); if (i > 2 && p > .055f && q > .055f) f += .09f * (run[i - 1] - 2f * run[i] + run[i + 1]); run[i] = Mathf.Clamp(f, -q * .42f, p * .42f);
                }
                for (int i = a; i < b; i++)
                {
                    float f = run[i]; drift[i] += (f - drift[i]) * .012f; if (f == 0f) continue; w[i] -= f; w[i + 1] += f; int u = f > 0f ? i : i + 1, v = f > 0f ? i + 1 : i; float m = Mathf.Abs(f); murk[v] += (murk[u] - murk[v]) * Mathf.Min(.5f, m / (w[v] + .02f)); if (m > .02f) foam[v] = Mathf.Min(1f, foam[v] + m * 1.2f);
                    if (w[i] > .0005f) Range(i); if (w[i + 1] > .0005f) Range(i + 1);
                    if (m > .0042f && drift[i] * f > 0f && Mathf.Abs(drift[i]) > Mathf.Max(.0042f, w[u] * .03f) && sand[u] > S * .5f && Random.value < Mathf.Min(.3f, m * 9f)) { SandWorld.Get().Carry(X(u), rock[u], (f > 0f ? 1f : -1f) * Mathf.Min(3f, .5f + m * 60f)); murk[u] = Mathf.Min(1f, murk[u] + .05f); }
                    if (m > .004f && Top(u) - Top(v) > .3f && Random.value < Mathf.Min(.8f, m * 30f) && nd < Drops - 60) drops[nd++] = new Drop { p = new Vector2(X(v), Top(u) - Random.value * Mathf.Min(.3f, w[u])), v = new Vector2(Mathf.Sign(f) * Random.Range(.3f, 1.6f), Random.Range(-1f, .3f)), a = 0f };
                }
            }
            for (int i = Mathf.Max(1, lo); i <= hi; i++) { if (w[i] < 0f) w[i] = 0f; if (rock[i] < None + 1f && known[i]) w[i] = 0f; if (w[i] > 0f && w[i] < .013f) w[i] = Mathf.Max(0f, w[i] - .00013f); foam[i] *= .985f; murk[i] *= .9965f; if (i > 1 && w[i] > .04f && w[i - 1] > .04f) { float q = (murk[i] - murk[i - 1]) * .24f; murk[i] -= q; murk[i - 1] += q; } }
            while (lo <= hi && w[lo] <= .0004f) { w[lo] = 0f; lo++; } while (hi >= lo && w[hi] <= .0004f) { w[hi] = 0f; hi--; } if (lo > hi) { lo = N; hi = -1; }
        }

        void Fly(float dt)
        {
            for (int k = nd - 1; k >= 0; k--)
            {
                var d = drops[k]; Vector2 was = d.p; d.v.y += Physics2D.gravity.y * dt; d.p += d.v * dt; bool done = false; int i = At(d.p.x);
                if (i > 1 && i < N - 2 && w[i] > .02f && d.p.y <= Seen(i) && was.y > rock[i] - .1f) { if (d.a > 0f) { w[i] += d.a; } foam[i] = Mathf.Min(1f, foam[i] + .2f); run[i] += Random.Range(-.0006f, .0006f); done = true; }
                else
                {
                    int n = Physics2D.LinecastNonAlloc(was, d.p, ray, SandWorld.SolidMask);
                    for (int q = 0; q < n; q++)
                    {
                        var h = ray[q]; if (h.collider.isTrigger) continue; var r = h.rigidbody; if (r != null && r.bodyType != RigidbodyType2D.Static && r.constraints != RigidbodyConstraints2D.FreezeAll) { var ph = d.a > 0f && Random.value < .2f ? h.collider.GetComponent<PhysicalBehaviour>() : null; if (ph != null) { if (ph.OnFire && Random.value < .3f) ph.Extinguish(); ph.Wetness = Mathf.Min(1f, ph.Wetness + .1f); } continue; }
                        if (h.distance > 0f && h.normal.y < .4f) { d.p = h.point + h.normal * .02f; d.v = new Vector2(d.v.x * -.2f, d.v.y * .8f); break; }
                        if (d.a > 0f) Add(h.point.x + h.normal.x * .02f, h.point.y, d.a); done = true; break;
                    }
                }
                if (d.p.y < -900f) done = true; if (done) drops[k] = drops[--nd]; else drops[k] = d;
            }
        }


        readonly List<PhysicalBehaviour> left = new List<PhysicalBehaviour>();
        void Hold(float dt)
        {
            wet.Clear(); int a = lo;
            while (a <= hi)
            {
                if (w[a] < .05f) { a++; continue; } int b = a; float y0 = Bed(a), y1 = Top(a); while (b < hi && b - a < 30 && w[b + 1] >= .05f) { b++; y0 = Mathf.Min(y0, Bed(b)); y1 = Mathf.Max(y1, Top(b)); }
                int n = Physics2D.OverlapAreaNonAlloc(new Vector2(X(a) - S * .5f, y0), new Vector2(X(b) + S * .5f, y1), near, SandWorld.SolidMask); for (int k = 0; k < n; k++) { var r = near[k].attachedRigidbody; if (r == null || near[k].isTrigger || r.bodyType != RigidbodyType2D.Dynamic || r.constraints == RigidbodyConstraints2D.FreezeAll || r.mass < .01f) continue; var p = near[k].GetComponent<PhysicalBehaviour>(); if (p != null) wet.Add(p); } a = b + 1;
            }
            if (into.Count > 0) { left.Clear(); foreach (var q in into) if (q.Key == null || !wet.Contains(q.Key)) left.Add(q.Key); foreach (var q in left) { into.Remove(q); if (q != null) q.IsUnderWater = false; } }
            foreach (var p in wet)
            {
                var r = p.rigidbody; if (r == null) continue; var L = p.LocalColliderGridPoints; int m = L != null ? L.Length : 0, step = Mathf.Max(1, m / 8), n = 0, inIt = 0; float flow = 0f, top = None; Vector2 sum = Vector2.zero;
                if (m == 0) { n = 1; Vector2 q = p.transform.position; int i = At(q.x); if (i > 0 && i < N && w[i] > .03f && q.y < Seen(i) && q.y > Bed(i) - .2f) { inIt = 1; sum = q; flow = Speed(i); top = Seen(i); } }
                else for (int k = 0; k < m; k += step) { n++; Vector2 q = p.transform.TransformPoint(L[k]); int i = At(q.x); if (i < 1 || i >= N || w[i] <= .03f || q.y >= Seen(i) || q.y < Bed(i) - .3f) continue; inIt++; sum += q; flow += Speed(i); top = Mathf.Max(top, Seen(i)); }
                float was; into.TryGetValue(p, out was); if (inIt == 0) { if (was > 0f) { into.Remove(p); p.IsUnderWater = false; } continue; }
                float f = inIt / (float)n; flow /= inIt; Vector2 at = sum / inIt, v = r.velocity; into[p] = f;
                if (was <= 0f && v.y < -2f) { int i = At(at.x); float hard = Mathf.Min(1f, r.mass * 1.4f) * Mathf.Min(14f, -v.y), wide = Mathf.Min(6f, 2f + r.mass * 3f); for (int k = -3; k < 4; k++) if (i + k > 1 && i + k < N - 2 && w[i + k] > .05f) { run[i + k] += (k < 0 ? -1f : 1f) * hard * .0011f; foam[i + k] = 1f; } for (int k = 0; k < hard * 2.2f && nd < Drops - 40; k++) { int q = i + Random.Range(-3, 4); if (q < 2 || q > N - 3 || w[q] < .04f) continue; float part = Mathf.Min(.004f, w[q] * .1f); w[q] -= part; Spray(new Vector2(X(q), Top(q) + .03f), new Vector2(Random.Range(-1f, 1f) * wide * .3f, Random.Range(.25f, 1f) * hard * .5f), part); } }
                float up = Lift > 0f && p.Properties != null ? Mathf.Clamp(Lift * p.Properties.Buoyancy * p.BuoyancyModifier, 0f, 40f) : 10.4f; r.AddForceAtPosition(new Vector2(0f, up * r.mass * f), at);
                float thick = 1f - Mathf.Clamp01(f * dt * 3.2f); r.velocity = new Vector2(flow + (v.x - flow) * thick, v.y * thick) + (r.velocity - v); r.angularVelocity *= 1f - f * dt * 3f;
                p.CurrentWaterSurfaceLevel = top; if (p.OnFire) p.Extinguish(); if (f > .4f) p.Wetness = 1f; p.Temperature = Mathf.Lerp(p.Temperature, 18f, dt * .6f);
            }
        }
        System.Collections.IEnumerator Start() { var q = new WaitForFixedUpdate(); while (true) { yield return q; foreach (var p in wet) { float f; if (p != null && into.TryGetValue(p, out f) && f > .45f) p.IsUnderWater = true; } } }

        void FixedUpdate()
        {
            if (Clock.Halt) return;
            tick++; float dt = Time.fixedDeltaTime; if (nd > 0) Fly(dt); if (lo > hi) { if (into.Count > 0) { foreach (var q in into) if (q.Key != null) q.Key.IsUnderWater = false; into.Clear(); } wet.Clear(); return; }
            Look(); acc = Mathf.Min(4f, acc + dt * 60f); while (acc >= 1f) { acc -= 1f; Step(); } if (lo <= hi) Hold(dt); if (tick % 500 == 0) { var gone = new List<PhysicalBehaviour>(); foreach (var q in into) if (q.Key == null) gone.Add(q.Key); foreach (var q in gone) into.Remove(q); }
        }


        static Color32 Mix(Color32 a, Color32 b, float t) { return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t)); }
        static Color32 L(byte r, byte g, byte b, byte a) { var c = SandWorld.Linear(new Color32(r, g, b, 255)); c.a = a; return c; }
        Color32 shallow, deep, line, white, mud; bool inked;
        int Quad(int k, float x0, float x1, float y0, float y1, Color32 lowC, Color32 topC) { int a = k * 4; vs[a] = new Vector3(x0, y0, 0f); vs[a + 1] = new Vector3(x0, y1, 0f); vs[a + 2] = new Vector3(x1, y1, 0f); vs[a + 3] = new Vector3(x1, y0, 0f); cs[a] = cs[a + 3] = lowC; cs[a + 1] = cs[a + 2] = topC; return k + 1; }
        void LateUpdate()
        {
            if (mesh == null) return; if (!inked) { inked = true; shallow = L(70, 116, 122, 118); deep = L(14, 34, 40, 214); line = L(176, 212, 214, 190); white = L(222, 236, 236, 225); mud = L(92, 74, 48, 215); }
            int k = 0; float px = ModAPI.PixelSize;
            for (int i = lo; i <= hi && k < Quads - Drops - 4; i++)
            {
                if (w[i] < .012f || !known[i] || rock[i] < None + 1f || rock[i] > Shut - 1f) continue; float b = Bed(i), t = Seen(i); ease[i] = Mathf.Abs(ease[i] - t) > .4f ? t : ease[i] + (t - ease[i]) * .5f; t = Mathf.Max(b + px * .5f, Mathf.Round(ease[i] / px * 2f) * px * .5f);
                float x = X(i), d = Mathf.Clamp01((t - b) / 1.6f), m = murk[i] * .75f; Color32 hiC = Mix(shallow, mud, m * .6f), loC = Mix(Mix(shallow, deep, d), mud, m * .7f); k = Quad(k, x - S * .5f, x + S * .5f, b, t, loC, hiC);
                k = Quad(k, x - S * .5f, x + S * .5f, t - px * (foam[i] > .35f ? 1.4f : .55f), t, line, foam[i] > .35f ? Mix(line, white, foam[i]) : line);
                if (i < hi && w[i + 1] > .012f && known[i + 1]) { float o = Seen(i + 1); float m2 = Mathf.Abs(run[i]); if (m2 > .003f && Mathf.Abs(o - t) > .25f) { float top = Mathf.Max(o, t), low = Mathf.Min(o, t); k = Quad(k, x + S * .15f, x + S * (.4f + Mathf.Min(1f, m2 * 30f)), low, top, white, line); } }
            }
            for (int q = 0; q < nd && k < Quads; q++) { var d = drops[q]; float r = px * (d.a > .006f ? .75f : .45f), l = Mathf.Clamp(-d.v.y * .012f, 0f, .09f); k = Quad(k, d.p.x - r, d.p.x + r, d.p.y - r, d.p.y + r + l, line, white); }
            for (int i = k * 4; i < drawn * 4; i++) vs[i] = Vector3.zero; if (k == 0 && drawn == 0) return; drawn = k; mesh.vertices = vs; mesh.colors32 = cs;
        }
        void OnDestroy() { if (me == this) me = null; if (mesh != null) Destroy(mesh); }
    }

    public class WaterTool : ToolBehaviour
    {
        Vector2 was;
        public override bool UsesEmptyDrag { get { return true; } }
        public override void OnToolChosen() { }
        public override void OnToolUnchosen() { }
        public override void OnSelect() { if (Global.main != null) was = Global.main.MousePosition; }
        public override void OnHold() { }
        public override void OnDeselect() { }
        public override void OnFixedHold()
        {
            if (SiltPourTool.Blocked) return; Vector2 m = Global.main.MousePosition; for (int i = 0; i < 9; i++) WaterField.Spray(Vector2.Lerp(was, m, (i + 1) / 9f) + Random.insideUnitCircle * .08f, new Vector2(Random.Range(-.5f, .5f), Random.Range(-2.4f, -.8f)), .022f); was = m;
        }
    }
}
