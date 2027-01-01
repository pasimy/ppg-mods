
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class SandTide : MonoBehaviour
    {
        const float Step = .11f, U = .0109f, Reach = 60f; const int Ropes = 5, Marks = 24, MostQ = 7000;
        internal static bool OnlySeen; float eyeL = -1e9f, eyeR = 1e9f, eyeB = -1e9f, eyeT = 1e9f;
        void Eye() { eyeL = eyeB = -1e9f; eyeR = eyeT = 1e9f; var c = OnlySeen ? Camera.main : null; if (c == null) return; float h = c.orthographicSize, w1 = h * Screen.width / Mathf.Max(1f, Screen.height); Vector2 p = c.transform.position; eyeL = p.x - w1; eyeR = p.x + w1; eyeB = p.y - h; eyeT = p.y + h; }
        bool Seen(float x, float y) { return x > eyeL && x < eyeR && y > eyeB && y < eyeT; }
        internal SiltBody body; internal bool near, asked; internal float e, fx; SandWorld w; readonly Dictionary<int, float> flat1 = new Dictionary<int, float>(); int lo1, hi1; bool shutL, shutR; int tick, dry, lastAsk, scan; bool seen; List<int> sandy = new List<int>(), sandy1 = new List<int>(); readonly int[] many = new int[2], many1 = new int[2]; readonly float[] edge = new float[2]; readonly float[] seep = new float[2]; float rise, drain; int last1, got1; bool full1; readonly float[] headAt = new float[2]; float R, turn, roll, ph, cx, cy, gy, k = 1f, inflow; bool over, said; readonly HashSet<Grain> riding = new HashSet<Grain>(); static readonly List<Grain> gone = new List<Grain>();
        Mesh back, front; MeshRenderer backR, frontR; readonly Vector3[] vb = new Vector3[MostQ * 4], vf = new Vector3[MostQ * 4]; readonly Color32[] cb = new Color32[MostQ * 4], cf = new Color32[MostQ * 4]; int nb, nf, wasB, wasF;
        static readonly Collider2D[] found = new Collider2D[256]; readonly HashSet<Transform> pushed = new HashSet<Transform>();

        internal static SandTide Make(SiltBody b, bool near)
        {
            var g = new GameObject("Silt tide", typeof(Optout)); var t = g.AddComponent<SandTide>(); t.body = b; t.near = near; t.w = SandWorld.Get(); t.ph = Random.value * 6f; var c = b.TideAt; t.cx = c.x; t.gy = c.y; t.cy = b.TideTop; t.k = b.size; t.R = .5f; t.Anew();
            var r = b.limbs[0].skin; int lo = int.MaxValue, hi = int.MinValue; foreach (var l in b.limbs) if (l.skin.sortingLayerID == r.sortingLayerID) { lo = Mathf.Min(lo, l.skin.sortingOrder); hi = Mathf.Max(hi, l.skin.sortingOrder); }
            var a = new GameObject("Silt ropes behind", typeof(Optout)); a.transform.SetParent(g.transform, false); t.back = SandWorld.Quads(a, MostQ, r.sortingLayerID, lo - 2); t.backR = a.GetComponent<MeshRenderer>(); var f = new GameObject("Silt ropes in front", typeof(Optout)); f.transform.SetParent(g.transform, false); t.front = SandWorld.Quads(f, MostQ, r.sortingLayerID, hi + 3); t.frontR = f.GetComponent<MeshRenderer>(); var q = new GameObject("Silt seep", typeof(Optout)); q.transform.SetParent(g.transform, false); t.floor1 = SandWorld.Quads(q, MostF, r.sortingLayerID, lo - 1); t.floorR = q.GetComponent<MeshRenderer>(); return t;
        }
        internal void Ask() { asked = true; lastAsk = tick; }
        internal bool Spent { get { return dry > 45; } }
        internal bool Fed { get { return got1 > 0; } }


        static int Col(float x) { return Mathf.FloorToInt(x / Step); }
        void Out(int s)
        {
            float d = s == 0 ? -1f : 1f; for (int n = 0; n < 9; n++)
            {
                if (s == 0 ? shutL : shutR) return; int c = s == 0 ? lo1 - 1 : hi1 + 1; float x = (c + .5f) * Step, from = flat1[s == 0 ? lo1 : hi1]; if (Mathf.Abs(x - cx) > Reach) { if (s == 0) shutL = true; else shutR = true; return; } Vector2 at; float up = .9f; bool shut = false; if (w.Blocked(x, from + .55f)) { up = 1.9f; shut = w.Blocked(x, from + 1.5f); }
                if (shut || !SiltBody.Floor(new Vector2(x, from + up), out at) || at.y < from - 14f) { if (s == 0) shutL = true; else shutR = true; return; } flat1[c] = at.y; if (s == 0) lo1 = c; else hi1 = c;
            }
        }
        void Anew() { flat1.Clear(); lo1 = hi1 = Col(cx); flat1[lo1] = gy; shutL = shutR = false; scan = lo1; sandy1.Clear(); many1[0] = many1[1] = 0; seen = false; for (int i = 0; i < 12; i++) { Out(0); Out(1); } }
        float Far(int s) { return Mathf.Min(R, s == 0 ? cx - lo1 * Step : (hi1 + 1) * Step - cx); }
        bool Floor1(float x, out float y) { int c = Col(x); if (flat1.TryGetValue(c, out y)) return true; y = flat1[Mathf.Clamp(c, lo1, hi1)]; return false; }
        float Low(int c, float y) { float o; if (flat1.TryGetValue(c - 1, out o) && o < y && y - o < 5f) y = o; if (flat1.TryGetValue(c + 1, out o) && o < y && y - o < 5f) y = o; return y; }
        float Lies(float x) { float y, a, b; Floor1(x, out y); float u = x / Step - .5f; int i = Mathf.FloorToInt(u); if (flat1.TryGetValue(i, out a) && flat1.TryGetValue(i + 1, out b) && Mathf.Abs(a - b) < .3f) return a + (b - a) * (u - i); return y; }
        void Look()
        {
            for (int n = 0; n < 130; n++)
            {
                if (scan > hi1) { var t = sandy; sandy = sandy1; sandy1 = t; sandy1.Clear(); many[0] = many1[0]; many[1] = many1[1]; many1[0] = many1[1] = 0; scan = lo1; seen = shutL && shutR; edge[0] = edge[1] = 0f; foreach (int c in sandy) { float x = (c + .5f) * Step; int s = x < cx ? 0 : 1; edge[s] = Mathf.Max(edge[s], Mathf.Abs(x - cx)); } return; }
                float y; if (flat1.TryGetValue(scan, out y)) { float x = (scan + .5f) * Step; if (Seen(x, OnlySeen ? w.Over(x, y) : y) && w.Any(scan * Step, (scan + 1) * Step, Low(scan, y), y)) { sandy1.Add(scan); many1[x < cx ? 0 : 1]++; } } scan++;
            }
        }
        float Crest(float d, int s) { return .5f + .5f * Mathf.Sin(d * (s == 0 ? 2.6f : 2.26f) + roll * 6.9f + (s == 0 ? -1.4f : 1.4f) + Mathf.Sin(d * .47f + s) * 1.5f); }

        void FixedUpdate()
        {
            if (Clock.Halt) return; tick++; float dt = Time.fixedDeltaTime; if (body == null || body.limbs == null || w == null) { End(); return; }
            if (tick - lastAsk > 3) asked = false; bool on = asked && body.TideOk && !over && !Spent; Vector2 c = body.TideAt; cx = c.x; { float y; bool here = Floor1(cx, out y); gy = Mathf.Abs(c.y - gy) > 1.4f ? c.y : Mathf.Lerp(gy, c.y, .3f); if (!here || on && c.y < y - .6f) Anew(); }
            k = body.size; cy = Mathf.Lerp(cy, body.TideTop, .6f); e = on ? Mathf.Min(1f, e + dt * (near ? 1.5f : e < .25f ? .5f : .8f)) : e - dt * 1.5f; if (on) R = Mathf.Min(Reach, R + dt * (2.2f + e * 9f + R * .35f)); turn += dt * 3.1f; roll += dt; if (e <= 0f) { End(); return; }
            if (!on && !over) { over = true; Drop(); } Climb(on);
            Eye(); Out(0); Out(1); Look(); for (int s = 0; s < 2; s++) seep[s] = Mathf.MoveTowards(seep[s], over || seen && many[s] == 0 ? 0f : 1f, dt * (over ? 2.4f : 1.3f)); Heads(dt); float E = e * e * (3f - 2f * e); int took = 0; if (on) { took = Take(E); Bunker.calling = 30; } Roll(E); if (on) SandHush.Flow(.35f + .65f * E);
            { float to = Mathf.Clamp01(inflow * 14f); if (rise > .2f && drain <= 0f && !over) to = Mathf.Max(to, .5f * rise); fx = Mathf.Lerp(fx, to, to > fx ? .05f : .08f); } inflow *= .93f; got1 += took; if (took > 0 || riding.Count > 0) dry = 0; else if (on && seen && (sandy.Count == 0 || R >= Mathf.Max(cx - lo1 * Step, (hi1 + 1) * Step - cx) - .2f)) dry++;
            if (on) { Dust(E); if (tick % 2 == 0) Drag(E); if (tick % 6 == 0) Fx.Shake((near ? .5f : 1.3f) * E * (.5f + fx), new Vector2(cx, gy)); }
        }
        void Climb(bool on)
        {
            bool up = false, run1 = false; foreach (var g in riding) { if (g.up >= 0f) up = true; else run1 = true; if (up && run1) break; }
            last1 = on && got1 > 0 && seen && sandy.Count == 0 && !run1 ? last1 + 1 : 0; float dt = Time.fixedDeltaTime;
            if (last1 > 10 && rise >= 1f || drain > 0f && last1 > 0) { drain = Mathf.Min(up ? .85f : 1f, drain + dt * 1.25f); if (drain >= 1f) { drain = 0f; rise = 0f; full1 = false; } return; } if (drain > 0f) drain = Mathf.Max(0f, drain - dt * 2f);
            float to = over ? 0f : up || full1 ? 1f : Mathf.Max(seep[0], seep[1]) > .25f && last1 == 0 ? .2f : 0f;
            if (to == 1f && !full1) { full1 = true; Fx.Shake(near ? 1.5f : 3f, new Vector2(cx, gy)); Fx.Sound(38f, 96f, .9f, .5f, .3f); for (int i = 0; i < 9; i++) Fx.Haze(new Vector2(cx + Random.Range(-.6f, .6f) * k, gy + Random.Range(.03f, .2f)), new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(.1f, .7f)), Random.Range(.3f, .6f), new Color(.56f, .45f, .31f, .14f), 1.3f); }
            rise = Mathf.MoveTowards(rise, to, dt * (to < rise ? over ? 2.8f : .7f : to < 1f ? .2f : .3f + .95f * rise));
            if (on && !full1 && last1 == 0) for (int i = 0; i < 2; i++) { float d = Random.Range(.05f, .95f) * k, x = cx + (Random.value < .5f ? -d : d); if (Random.value < .35f + e) Fx.Dot(new Vector2(x, Lies(x) + .02f), new Vector2((cx - x) * Random.Range(.3f, 1.3f), Random.Range(.5f, 1.5f + 1.2f * e)), SandGrid.Tone(Random.Range(4, 11)), Random.Range(.16f, .34f), .9f, Random.Range(.5f, 1f)); }
        }
        float There(float p) { float a = rise >= 1f ? 1f : Mathf.Clamp01((rise * 1.18f - p) / .18f), b = drain <= 0f ? 1f : Mathf.Clamp01((p - drain * 1.18f + .18f) / .18f); return a * b; }
        int Take(float E)
        {
            int want = Mathf.CeilToInt(E * 7f * Mathf.Clamp(k * .8f, 1f, 2.4f)), got = 0; if (riding.Count > 1500 + (int)(300f * Mathf.Clamp(k - 1f, 0f, 2f))) return 1; if (sandy.Count == 0) return 0; float rim = 1.15f * k;
            for (int n = 0; n < 90 && got < want; n++)
            {
                float x = (sandy[Random.Range(0, sandy.Count)] + Random.value) * Step, d = Mathf.Abs(x - cx), y; int s = x < cx ? 0 : 1; if (d > R) continue; if (d > rim && Crest(d, s) < .35f + Random.value * .4f) continue;
                if (!Floor1(x, out y) || OnlySeen && !Seen(x, w.Over(x, y))) continue; var g = w.TopOf(x, Low(Col(x), y), y, new Vector2(cx, gy)); if (g == null) continue; if (d < .3f * k && Random.value < .8f) continue;
                g.owner = body; g.eat = body.TideTo; if (g.eat == null) { g.owner = null; return got; } w.Fly(g); g.ride = this; g.up = -1f; g.v = new Vector2(s == 0 ? .5f : -.5f, .2f); g.rope = Random.Range(0, Ropes); riding.Add(g); got++;
            }
            return got;
        }
        void Roll(float E)
        {
            float top = Mathf.Min(1.5f, Mathf.Sqrt(k)); foreach (int q in sandy) for (int i = 0; i < 2; i++)
            {
                float x = (q + .25f + i * .5f) * Step, d = Mathf.Abs(x - cx), y; int s = x < cx ? 0 : 1; if (d > R || d < .25f || !Floor1(x, out y)) continue; float deep = w.Over(x, y) - y; if (deep < .1f) continue; float c = Crest(d, s), out1 = Mathf.Min(1f, (R - d) / 1.6f) * Mathf.Min(1f, d / (.7f * k)); w.Wave(x, E * out1 * Mathf.Min(deep * .4f, (.15f * c * c + .025f) * top), E * out1 * (s == 0 ? 1f : -1f));
            }
        }


        internal bool Move(Grain g, float dt)
        {
            if (body == null) { Loose1(g); return false; } int s = g.p.x < cx ? 0 : 1; float d = Mathf.Abs(g.p.x - cx), h = Plate.Hash(g.k, 5);
            if (g.up < 0f)
            {
                if (g.age > 16f) { Loose1(g); return false; } float rim = (.85f + .45f * h) * k; if (d <= rim) { g.up = 0f; g.from = body; return false; }
                float v = (2.2f + 5.2f * Mathf.Max(e, .25f)) * (.72f + .34f * Crest(d, s) + .12f * h) * (1f + Mathf.Min(1.6f, d * .05f)), y, x = g.p.x + (s == 0 ? v : -v) * dt; Floor1(x, out y); float under = Lies(x) + .014f; y = Mathf.Max(under, w.Over(x, y) + (h - .55f) * .07f + .02f); g.v = new Vector2(s == 0 ? v : -v, 0f);
                if (Mathf.Abs(y - g.p.y) > .5f) { g.v = new Vector2(0f, y > g.p.y ? v : -v); g.p = new Vector2(g.p.x + (x - g.p.x) * .05f, Mathf.MoveTowards(g.p.y, y, v * dt * 1.2f)); return false; }
                g.p = new Vector2(x, Mathf.Max(under, Mathf.Lerp(g.p.y, y, .45f))); return false;
            }
            g.up += dt * (1.25f + .5f * h); if (rise < 1f) g.up = Mathf.Min(g.up, rise * (.8f + .2f * h)); float z; g.p = Vector2.Lerp(g.p, Path(g.rope, Mathf.Min(1f, g.up), out z), .75f); if (g.up < 1f) return false; inflow += .02f * g.amt; return true;
        }
        internal void Off(Grain g) { riding.Remove(g); }
        void Loose1(Grain g) { riding.Remove(g); g.ride = null; w.Release(g); g.p.y = Mathf.Max(g.p.y, Lies(g.p.x) + .02f); w.Clear1(g); }
        void Drop() { gone.Clear(); gone.AddRange(riding); foreach (var g in gone) { bool up = g.up >= 0f; if (!g.live || g.ride != this) continue; Loose1(g); if (up) g.v = new Vector2((g.p.x - cx) * 1.4f + Random.Range(-1f, 1f), Random.Range(-.4f, 1.6f)); else g.v *= .5f; } riding.Clear(); if (e > .45f && rise > .5f && drain < .5f) { Fx.Shake(near ? 3f : 6f, new Vector2(cx, gy)); Fx.Sound(130f, 34f, .8f, .8f, .35f); for (int i = 0; i < 12; i++) Fx.Haze(new Vector2(cx + Random.Range(-.7f, .7f) * k, gy + Random.Range(.05f, .4f)), new Vector2(Random.Range(-3.2f, 3.2f), Random.Range(0f, .5f)), Random.Range(.35f, .75f), new Color(.56f, .45f, .31f, .16f), 1.4f); } }
        void End() { gone.Clear(); gone.AddRange(riding); foreach (var g in gone) if (g.live && g.ride == this) Loose1(g); riding.Clear(); Destroy(gameObject); }
        void OnDestroy() { if (w != null && riding.Count > 0) { gone.Clear(); gone.AddRange(riding); foreach (var g in gone) if (g.live && g.ride == this) { g.ride = null; w.Release(g); w.Clear1(g); } } if (back != null) Destroy(back); if (front != null) Destroy(front); if (floor1 != null) Destroy(floor1); if (veil != null) Destroy(veil.gameObject); }


        void Drag(float E)
        {
            pushed.Clear(); float r = Mathf.Min(R, 11f); int n = Physics2D.OverlapAreaNonAlloc(new Vector2(cx - r, gy - 3f), new Vector2(cx + r, gy + 2.5f), found, ~0);
            for (int i = 0; i < n; i++)
            {
                var c = found[i]; var b = c.attachedRigidbody; if (b == null || c.isTrigger || b.bodyType != RigidbodyType2D.Dynamic || SandWorld.Surface(c) || body.Own(c)) continue; if (b.constraints == RigidbodyConstraints2D.FreezeAll) continue; Vector2 p = b.position; float d = Mathf.Abs(p.x - cx), y; if (d < .75f * k || !Floor1(p.x, out y)) continue; float top = w.Over(p.x, y); if (top - y < .08f || c.bounds.min.y > top + .1f) continue;
                float to = (p.x < cx ? 1f : -1f) * (1.2f + 1.9f * E * Crest(d, p.x < cx ? 0 : 1)), have = b.velocity.x; if ((to - have) * to <= 0f) continue; b.velocity = new Vector2(have + (to - have) * .16f * E, b.velocity.y);
            }
        }
        void Dust(float E)
        {
            for (int i = 0; i < 3 && sandy.Count > 0; i++)
            {
                float x = (sandy[Random.Range(0, sandy.Count)] + Random.value) * Step, d = Mathf.Abs(x - cx), y; int s = x < cx ? 0 : 1; if (d < 1f || d > R || !Floor1(x, out y)) continue; float t = w.Over(x, y), to = s == 0 ? 1f : -1f, c = Crest(d, s); if (t - y < .08f) continue; { float wall; if (Floor1(x + to * .7f, out wall) && wall > t + .1f) continue; }
                if (Random.value < E * .8f && c > .55f) Fx.Dot(new Vector2(x, t + w.Lift(x)), new Vector2(to * Random.Range(1.6f, 4.6f), Random.Range(.2f, 1.7f) * c), SandGrid.Tone(Random.Range(5, 12)), Random.Range(.35f, .7f), .6f, Random.Range(.5f, 1f)); if (i == 0 && tick % 4 == 0 && d < 14f) Fx.Haze(new Vector2(x, t + Random.Range(0f, .2f)), new Vector2(to * Random.Range(1f, 2.6f), Random.Range(.02f, .22f)), Random.Range(.4f, .95f), new Color(.56f, .45f, .31f, .13f * E), 2f);
            }
            for (int s = 0; s < 2; s++) { float d = Head(s), x = cx + (s == 0 ? -d : d), y; if (d < .3f || d >= Far(s) - .1f || seep[s] < .3f || tick % 2 != s || !Floor1(x, out y)) continue; Fx.Dot(new Vector2(x, y + .03f), new Vector2((s == 0 ? -1f : 1f) * Random.Range(.4f, 2.2f), Random.Range(.3f, 1.1f)), SandGrid.Tone(Random.Range(4, 11)), Random.Range(.12f, .24f), .8f, Random.Range(.5f, 1f)); }
        }


        float Head(int s) { return headAt[s]; }
        void Heads(float dt) { for (int s = 0; s < 2; s++) { float to = Head1(s); headAt[s] = Mathf.MoveTowards(headAt[s], to, dt * (to > headAt[s] ? 30f : 8f + headAt[s] * 1.5f)); } }
        float Head1(int s) { float d = Mathf.Min(R, Far(s)); if (seen && many[s] > 0) d = Mathf.Min(d, edge[s] + .1f); return d * Mathf.Min(1f, seep[s] * 1.4f); }
        Mesh floor1; MeshRenderer floorR; const int MostF = 9000; readonly Vector3[] ve = new Vector3[MostF * 4]; readonly Color32[] ce = new Color32[MostF * 4]; int ne, wasE;
        void Dab(float x, float y, float h, Color32 c, float a) { if (ne >= MostF) return; c.a = (byte)(255f * Mathf.Clamp01(a)); int o = ne++ * 4; ve[o] = new Vector3(x - h, y - h, 0f); ve[o + 1] = new Vector3(x - h, y + h, 0f); ve[o + 2] = new Vector3(x + h, y + h, 0f); ve[o + 3] = new Vector3(x + h, y - h, 0f); ce[o] = ce[o + 1] = ce[o + 2] = ce[o + 3] = c; }
        static float Hash1(int a, int b) { return Plate.Hash(a, b); }
        void Hang(float x, float lo, float hi, float thick, float run) { float px = ModAPI.PixelSize; int n = Mathf.Max(2, Mathf.RoundToInt((1.6f + 1.6f * fx) * thick)); hi = Mathf.Min(hi, lo + 14f); for (float v = lo - px; v < hi; v += px) { int j = Mathf.FloorToInt(v / px) - (int)run; for (int q = 0; q < n; q++) if (q < n - 1 || Hash1(j, 77) > .4f) Dab(x + (q - n * .5f + .5f) * px, v, px * .5f, tones[Mathf.Clamp((int)(2f + Hash1(j, q + 60) * 7.5f), 0, 11)], .95f); } }
        void Seep()
        {
            ne = 0; float px = ModAPI.PixelSize, half = px * .5f, thick = Mathf.Clamp(Mathf.Sqrt(k), 1f, 2.2f), l = -1e9f, r = 1e9f; var cam = Camera.main; if (cam != null) { float hw = cam.orthographicSize * Screen.width / Mathf.Max(1f, Screen.height) + .5f; l = cam.transform.position.x - hw; r = cam.transform.position.x + hw; }
            for (int s = 0; s < 2; s++)
            {
                float A = Mathf.Min(1f, seep[s] * 1.6f), head = Head(s), to = s == 0 ? -1f : 1f; if (A < .02f || head < .05f) continue; float lastY = 0f, sandY = 0f; bool any = false, sand1 = false; int c0 = Mathf.FloorToInt((s == 0 ? Mathf.Max(l, cx - head) : Mathf.Max(l, cx)) / px), c1 = Mathf.CeilToInt((s == 0 ? Mathf.Min(r, cx) : Mathf.Min(r, cx + head)) / px);
                for (int c = c0; c <= c1; c++)
                {
                    float x = (c + .5f) * px, d = (x - cx) * to, y, y2; if (d < 0f || d > head) { any = false; continue; } if (!Floor1(x, out y)) { any = false; continue; } Floor1(x + Step * .5f, out y2); { float m, u = x / Step - .5f; int i = Mathf.FloorToInt(u); float a0, b0; if (flat1.TryGetValue(i, out a0) && flat1.TryGetValue(i + 1, out b0) && Mathf.Abs(a0 - b0) < .3f) { m = u - i; y = a0 + (b0 - a0) * m; } }
                    float top = w.Over(x, y); if (top - y > .07f) { if (any && lastY > top + px * 3f) Hang(x - px, top, lastY, thick, turn * 14f); any = false; sand1 = true; sandY = top; continue; } if (sand1 && y > sandY + px * 3f) Hang(x, sandY, y, thick, turn * 14f); sand1 = false;
                    float tip = Mathf.Clamp01((head - d) / 1.3f), run = turn * (fx > .05f ? 1f : -1.1f), swellA = .5f + .5f * Mathf.Sin(d * 5.2f + run * 3.4f + Mathf.Sin(d * 1.7f) * 1.6f), body1 = (1.1f + 1.5f * fx + (.7f + 1.6f * fx) * swellA * swellA) * thick * (.35f + .65f * tip) * (1f + .9f * Mathf.Clamp01(1f - d / (1.1f * k))); int n = Mathf.Clamp(Mathf.RoundToInt(body1 * A + Hash1(c, 3) * .9f - .3f), 0, 9);
                    int flow = Mathf.FloorToInt(run * 14f * (s == 0 ? -1f : 1f)); for (int q = 0; q < n; q++) { float h = Hash1(c + flow, q * 7 + s); int t = Mathf.Clamp((int)(2f + h * 5.5f + (q == n - 1 ? 3.4f : 0f) - (q == 0 ? 1.4f : 0f)), 0, 11); Dab(x, y + (q + .5f) * px, half, tones[t], q == n - 1 && Hash1(c + flow, 40) < .3f ? .55f : .97f); }
                    if (any && Mathf.Abs(y - lastY) > px * 2.5f) { float lo = Mathf.Min(y, lastY), hi = Mathf.Max(y, lastY); for (float v = lo; v < hi && v < lo + 14f; v += px) for (int q = 0; q < Mathf.Max(1, n - 1); q++) { int j = Mathf.FloorToInt(v / px) + (int)(run * 14f); Dab(x + (y < lastY ? 0f : -1f) * q * px * to, v, half, tones[Mathf.Clamp((int)(2f + Hash1(j, q + 60) * 7f), 0, 11)], .95f); } } lastY = y; any = true;
                    if (Hash1(c, 21) > .955f && tip > .1f)
                    {
                        int len = (int)((3f + Hash1(c, 22) * 9f) * thick * Mathf.Clamp01((head - d) / 2.2f)); float vx = x, side1 = Hash1(c, 23) < .5f ? -1f : 1f; for (int q = 1; q <= len; q++) { if (Hash1(c + q * 13, 24) < .42f) vx += side1 * px; if (Hash1(c + q * 5, 25) < .12f) side1 = -side1; float fade = 1f - q / (len + 1f); float beat = .75f + .25f * Mathf.Sin(q * .9f + run * 5f + c); Dab(vx, y - (q - .5f) * px, half, tones[Mathf.Clamp((int)(1f + 5f * fade + Hash1(c, q) * 2.5f), 0, 11)], A * beat * (.25f + .7f * fade)); }
                    }
                }
            }
            Send(floor1, ve, ce, ne, ref wasE);
        }


        Vector2 Path(int s, float p, out float z)
        {
            float q = Mathf.Pow(p, .72f), r0 = 118f * U * k * (1f + .22f * Mathf.Sin(s * 2.4f + ph)) * (s == 4 ? .62f : 1f), r = r0 * (1f - q) + 10f * U * k * q, a = ph + s * 6.2832f / Ropes + p * 6.2832f * ((s & 1) == 1 ? 1.25f : 1.05f) - turn * (1f + .5f * p); float x = Mathf.Clamp(cx + Mathf.Cos(a) * r, Mathf.Min(cx, lo1 * Step + .08f), Mathf.Max(cx, (hi1 + 1) * Step - .08f)), y, mid; Floor1(x, out y); y = w.Over(x, y); Floor1(cx, out mid); mid = Mathf.Max(gy, mid); y += (mid - y) * Mathf.Min(1f, p * 3f); z = Mathf.Sin(a); float up = Mathf.Max(.3f * k, cy - mid);
            return new Vector2(x, y + up * Mathf.Pow(p, 1.3f) * (1f + .1f * Mathf.Sin(s * 3f + turn * .6f)) + z * r * .13f * (1f - p) * (z < 0f ? 1f : .4f) + .05f * (1f - p));
        }
        void Band(bool f, Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1, Color32 c, float alpha) { c.a = (byte)(255f * Mathf.Clamp01(alpha)); if (f) { if (nf >= MostQ) return; int o = nf++ * 4; vf[o] = a0; vf[o + 1] = a1; vf[o + 2] = b1; vf[o + 3] = b0; cf[o] = cf[o + 1] = cf[o + 2] = cf[o + 3] = c; } else { if (nb >= MostQ) return; int o = nb++ * 4; vb[o] = a0; vb[o + 1] = a1; vb[o + 2] = b1; vb[o + 3] = b0; cb[o] = cb[o + 1] = cb[o + 2] = cb[o + 3] = c; } }
        void Quad(bool f, Vector2 a, Vector2 b, float h, Color32 c, float alpha)
        {
            Vector2 d = b - a; float l = d.magnitude; if (l < .0001f) return; Vector2 n = new Vector2(-d.y, d.x) / l * h; c.a = (byte)(255f * Mathf.Clamp01(alpha)); if (f) { if (nf >= MostQ) return; int o = nf++ * 4; vf[o] = a - n; vf[o + 1] = a + n; vf[o + 2] = b + n; vf[o + 3] = b - n; cf[o] = cf[o + 1] = cf[o + 2] = cf[o + 3] = c; } else { if (nb >= MostQ) return; int o = nb++ * 4; vb[o] = a - n; vb[o + 1] = a + n; vb[o + 2] = b + n; vb[o + 3] = b - n; cb[o] = cb[o + 1] = cb[o + 2] = cb[o + 3] = c; }
        }
        readonly Vector2[] at = new Vector2[Marks + 1], nor = new Vector2[Marks + 1]; readonly float[] side = new float[Marks + 1], low = new float[Marks + 1]; static Color32[] tones;
        void LateUpdate()
        {
            if (body == null) return; if (!over) { cx = body.TideX; cy = Mathf.Lerp(cy, body.TideTop, .5f); } if (tones == null) { tones = new Color32[12]; for (int i = 0; i < 12; i++) tones[i] = SandWorld.Linear(SandGrid.Tone(i)); } nb = nf = 0; float A = rise <= .01f ? 0f : Mathf.Min(1f, .45f + fx * 1.2f) * Mathf.Min(1f, rise * 12f), px = ModAPI.PixelSize * .5f, big = Mathf.Sqrt(k); if (A > .02f)
                for (int s = 0; s < Ropes; s++)
                {
                    for (int i = 0; i <= Marks; i++) { at[i] = Path(s, i / (float)Marks, out side[i]); float y; Floor1(at[i].x, out y); low[i] = w.Over(at[i].x, y); } float kk = k <= 1f ? k : Mathf.Pow(k, .8f), thin = (s == 4 ? .6f : 1f) * (.45f + .55f * A) * kk * U; int lanes = Mathf.Clamp(Mathf.RoundToInt(3f + kk * 2.2f), 4, 12); for (int i = 0; i <= Marks; i++) { Vector2 d = at[Mathf.Min(Marks, i + 1)] - at[Mathf.Max(0, i - 1)]; float l = d.magnitude; nor[i] = l < .0001f ? Vector2.up : new Vector2(-d.y, d.x) / l; }
                    for (int i = 0; i < Marks; i++)
                    {
                        float p0 = i / (float)Marks, p1 = (i + 1f) / Marks, th = There((i + .5f) / Marks); if (th <= .02f) continue; bool f = side[i] + side[i + 1] > 0f; float w0 = Wide(p0) * thin * (.3f + .7f * th) * Mathf.Min(1f, .2f + p0 * 6f), w1 = Wide(p1) * thin * (.3f + .7f * th) * Mathf.Min(1f, .2f + p1 * 6f), al = A * Mathf.Min(1f, th * 1.6f) * Mathf.Min(1f, (1f - p0) * 6f) * Mathf.Min(1f, .25f + p0 * 7f); float up1 = nor[i].y < 0f ? -1f : 1f;
                        for (int q = 0; q < lanes; q++)
                        {
                            float e0 = q / (float)lanes - .5f, e1 = (q + 1.12f) / lanes - .5f, mid = (e0 + e1) * .5f * up1; float run = Plate.Hash(i * 3 + q * 41 + Mathf.FloorToInt(turn * 5f + q * .37f) * 7, s + 21); int t = Mathf.Clamp((int)(4.2f + mid * 7f + (run - .5f) * 3.2f + (f ? 1f : -2.2f)), 0, 10);
                            Vector2 a0 = at[i] + nor[i] * (w0 * e0), a1 = at[i] + nor[i] * (w0 * e1), b0 = at[i + 1] + nor[i + 1] * (w1 * e0), b1 = at[i + 1] + nor[i + 1] * (w1 * e1); a0.y = Mathf.Max(a0.y, low[i]); a1.y = Mathf.Max(a1.y, low[i]); b0.y = Mathf.Max(b0.y, low[i + 1]); b1.y = Mathf.Max(b1.y, low[i + 1]); float edge1 = Mathf.Min(1f, 1.25f - Mathf.Abs(mid) * 1.5f); Band(f, a0, a1, b0, b1, tones[t], al * edge1);
                        }
                    }
                    int n = (int)((s == 4 ? 220 : 380) * Mathf.Clamp(k * .8f, 1f, 3f)); for (int i = 0; i < n; i++)
                    {
                        float h = Plate.Hash(i, s + 9), p = Plate.Hash(i, s) + turn * (.13f + .13f * h); p -= Mathf.Floor(p); float th = There(p); if (th < 1f && Plate.Hash(i, s + 11) > th * 1.15f) continue; float f1 = p * Marks; int j = Mathf.Min(Marks - 1, (int)f1); float u = f1 - j, wd = Wide(p) * thin * (.4f + .6f * th), e1 = Plate.Hash(i, s + 3) - .5f, wild = Plate.Hash(i, s + 5); wild *= wild; wild *= wild; wild *= wild; float off = (e1 + (e1 < 0f ? -1.4f : 1.4f) * wild) * wd * 1.05f + Mathf.Sin(p * 23f + i + turn * 1.7f) * wd * .07f; bool f = side[j] > 0f; Vector2 d = at[j + 1] - at[j]; float l = d.magnitude; if (l < .0001f) continue; d /= l; Vector2 m = new Vector2(-d.y, d.x), o = at[j] + (at[j + 1] - at[j]) * u + m * off; o.y = Mathf.Max(o.y, low[j] + px); float lit = off / Mathf.Max(.001f, wd) * (m.y < 0f ? -1f : 1f); int t = Mathf.Clamp((int)(6f + lit * 8f + (f ? 1f : -2.5f) + (Plate.Hash(i, 4) - .5f) * 4f), 0, 11);
                        { Vector2 o2 = o - d * (2f + 5f * Plate.Hash(i, 7)) * px * big; o2.y = Mathf.Max(o2.y, low[j] + px); Quad(f, o, o2, px * (Plate.Hash(i, 8) > .7f ? .95f : .6f) * Mathf.Min(1.6f, big), tones[t], A * .95f * Mathf.Min(1f, (1f - p) * 7f)); }
                    }
                }
            Send(back, vb, cb, nb, ref wasB); Send(front, vf, cf, nf, ref wasF); Seep(); Film();
        }
        static float Wide(float p) { return 6f + 30f * Mathf.Pow(1f - p, .8f) * Mathf.Min(1f, p * 9f + .25f); }
        static void Send(Mesh m, Vector3[] v, Color32[] c, int n, ref int was) { for (int i = n * 4; i < was * 4; i++) v[i] = Vector3.zero; if (n == 0 && was == 0) return; was = n; m.vertices = v; m.colors32 = c; }


        SpriteRenderer veil; static Sprite dim;
        static Sprite Dim() { if (dim != null) return dim; const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[N * N]; for (int i = 0; i < p.Length; i++) { float x = (i % N + .5f) / N * 2f - 1f, y = (i / N + .5f) / N * 2f - 1f, d = Mathf.Clamp01((Mathf.Sqrt(x * x + y * y) - .42f) / .8f); p[i] = new Color32(255, 255, 255, (byte)(255f * d * d * (3f - 2f * d) * .95f)); } t.SetPixels32(p); t.Apply(false, false); return dim = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), N, 0, SpriteMeshType.FullRect); }
        SpriteRenderer Pane(string n, Sprite s, int order) { var g = new GameObject(n, typeof(SpriteRenderer), typeof(Optout)); var r = g.GetComponent<SpriteRenderer>(); r.sprite = s; r.sortingLayerID = Fx.Layer; SettingsMenu.Front(r); r.sortingOrder = order; return r; }
        void Film()
        {
            var c = Camera.main; if (c == null) return; float E = Mathf.Clamp01(e); E = E * E * (3f - 2f * E); if (veil == null) { veil = Pane("Silt dusk", Dim(), 29000); }
            float hh = c.orthographicSize, hw = hh * Screen.width / Mathf.Max(1f, Screen.height); Vector3 at1 = c.transform.position; at1.z = 0f; veil.transform.position = at1; veil.transform.localScale = new Vector3(hw * 2.06f, hh * 2.06f, 1f); veil.color = new Color(.05f, .03f, .01f, (near ? .4f : .5f) * E);
        }
    }

    public partial class SandWorld
    {
        internal bool Blocked(float x, float y) { return Stone1(x, y); }
        internal bool Any(float x0, float x1, float floor, float high) { int y = Down((floor + S * .3f) / S), n = Down((high - floor) / S) + 2; for (int x = Down(x0 / S); x <= Down((x1 - .001f) / S); x++) for (int i = -1; i < n; i++) if (At(x, y + i) != null) return true; return false; }
        internal bool Clear1(Grain g)
        {
            if (!Stone1(g.p.x, g.p.y)) return false; for (int i = 1; i < 60; i++) { if (!Stone1(g.p.x, g.p.y + i * S * .5f)) { g.p.y += i * S * .5f + .01f; g.v = new Vector2(g.v.x * .3f, 0f); return true; } if (i < 12) for (int s = -1; s < 2; s += 2) if (!Stone1(g.p.x + s * i * S * .5f, g.p.y)) { g.p.x += s * (i * S * .5f + .01f); g.v = new Vector2(s * .2f, 0f); return true; } } return false;
        }
        internal Grain TopOf(float x, float floor, float high, Vector2 to)
        {
            int cx = Down(x / S), cy = Down((floor + S * .3f) / S), miss = -Down((high - floor) / S); Heap top = null; for (int i = -1; i < 110 && miss < 3; i++) { var h = At(cx, cy + i); if (h == null) { miss++; continue; } miss = 0; top = h; }
            if (top == null || top.g.Count == 0) return null; var g = top.g[top.g.Count - 1]; if (!g.still || g.st != GrainState.Loose || g.wet > 0 || g.glass || g.grit || g.fused || g.hot > 0f || g.owner != null || g.river != null || Packed1(g) && !packed[g.heap.x].Spare(to)) return null; return g;
        }
        class Slip { internal float k, to, off; } readonly Dictionary<int, Slip> slides = new Dictionary<int, Slip>(); readonly List<int> slid = new List<int>();
        internal void Wave(float x, float h, float dir) { int c = Down(x / S); float was; swell.TryGetValue(c, out was); swell[c] = was + (h - was) * .5f; Slip s; if (!slides.TryGetValue(c, out s)) slides[c] = s = new Slip(); s.to = dir; }
        internal float Lift(float x) { float h; return swell.TryGetValue(Down(x / S), out h) ? h : 0f; }
        void Slides(float dt) { if (slides.Count == 0) return; run += dt; slid.Clear(); slid.AddRange(slides.Keys); foreach (int c in slid) { var s = slides[c]; s.k = Mathf.MoveTowards(s.k, s.to, dt * 2.2f); s.to = 0f; if (s.k == 0f) slides.Remove(c); } easing = true; }
        float run;
        void Glide(int x, Strip q, float lx, float xm, float rx, float tl, float tr, float over, float tall)
        {
            Slip s; if (!slides.TryGetValue(x, out s)) return; float a = Mathf.Abs(s.k), d = s.k < 0f ? -1f : 1f; for (int b = 0; b < 2; b++)
            {
                float deep = Mathf.Min(tall * .8f, b == 0 ? .3f : .15f), off = -d * run * (b == 0 ? 1.1f : 2.3f) / Tile; off -= Mathf.Floor(off); Color32 hi = Shade(over * .8f, 0f, q.damp), lo = Shade(over + deep, 0f, q.damp); hi.a = (byte)(255f * Mathf.Min(1f, a * 1.4f)); lo.a = 0; Pour1(lx, xm, tl - deep, q.s - deep, tl, q.s, hi, lo, off); Pour1(xm, rx, q.s - deep, tr - deep, q.s, tr, hi, lo, off);
            }
            float slope = (tr - tl) / S * d; float k1 = Mathf.Clamp(slope * 1.5f, -1f, 1f) * a, h = Mathf.Min(tall * .8f, .16f); Line1(lx, rx, tl - h, tl, tr - h, tr, k1 > 0f ? Lin(255, 232, 178, .16f * k1) : Lin(30, 16, 5, -.3f * k1));
        }
        void Pour1(float x0, float x1, float b0, float b1, float t0, float t1, Color32 hi, Color32 lo, float off)
        {
            if (dn >= Wide1) return; int a = dn++ * 4; dv[a] = new Vector3(x0, b0, 0f); dv[a + 1] = new Vector3(x0, t0, 0f); dv[a + 2] = new Vector3(x1, t1, 0f); dv[a + 3] = new Vector3(x1, b1, 0f); for (int i = 0; i < 4; i++) du[a + i] = new Vector2(dv[a + i].x / Tile + off, dv[a + i].y / Tile); dc[a] = dc[a + 3] = lo; dc[a + 1] = dc[a + 2] = hi;
        }
    }
}
