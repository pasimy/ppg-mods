
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class Pitch : MonoBehaviour, IPowers
    {
        internal const float U = .0109f, V = U * 60f; const int N = 640; const float Tau = 6.2832f; internal static readonly List<Pitch> All = new List<Pitch>();
        readonly float[] x = new float[N], y = new float[N], vx = new float[N], vy = new float[N], ax = new float[N], ay = new float[N], an = new float[N], ar = new float[N], hu = new float[N], hv = new float[N], hd = new float[N], gt = new float[N], ln = new float[N]; readonly byte[] st = new byte[N], hp = new byte[N]; readonly bool[] behind = new bool[N]; readonly int[] ft = new int[N];
        struct Ball { internal float x, y, r; } readonly List<Ball> ex = new List<Ball>(1600);
        internal float mass = 1f; int tick, t0, rest, ctl; float acc, seed, lq = 1f, pud, sx, sy, tot; internal Rigidbody2D rb; Collider2D shell; PhysicalBehaviour ph; bool dead;
        static readonly Collider2D[] near = new Collider2D[64]; static readonly RaycastHit2D[] ray = new RaycastHit2D[16];
        internal PersonBehaviour host; Flesh flesh; readonly List<LimbBehaviour> L = new List<LimbBehaviour>(); readonly List<int> up = new List<int>(); int[] cover, whole; float cov, thin; LimbBehaviour head, chest, middle, hips, handA, handB, footA, footB; bool wasDead, said, done;
        struct Leg { internal int j; internal Vector2 a, b; internal float l; } Leg[][] road;
        struct Frame { internal float x, y, c, s, sx, sy, vx, vy; internal bool on; } Frame[] F;
        internal bool mask, hulk, suit, sharp; float mk, hk, su, sk; readonly Dictionary<PersonBehaviour, int> no = new Dictionary<PersonBehaviour, int>();

        static float Rnd(float a, float b) { return Random.Range(a, b); }
        static float Hash(int i, int k) { unchecked { int n = i * 374761393 + k * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 4095) / 4095f; } }
        static float SS(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
        internal static bool Floor(Vector2 p, out float y, bool firm = false) { Vector2 at; bool ok = SiltBody.Floor(p, out at, true, firm); y = at.y; return ok; }
        static bool Solid(Vector2 p) { int n = Physics2D.OverlapCircleNonAlloc(p, .02f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) if (Still(near[i])) return true; return false; }
        static bool Still(Collider2D c) { var r = c.attachedRigidbody; return !c.isTrigger && !SandWorld.Surface(c) && (r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll); }
        static bool Blocked(Vector2 a, Vector2 b) { int n = Physics2D.LinecastNonAlloc(a, b, ray, SandWorld.SolidMask); for (int i = 0; i < n; i++) if (Still(ray[i].collider)) return true; return false; }
        static void Shake(float k, Vector2 at) { if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(k * .12f, at); }
        static Vector2 Mouse { get { return Global.main != null ? (Vector2)Global.main.MousePosition : Vector2.zero; } }

        internal static void Dress(GameObject go)
        {
            if (go.GetComponent<Pitch>() != null) return; foreach (var c in go.GetComponents<Collider2D>()) { c.enabled = false; Object.Destroy(c); } var sr = go.GetComponent<SpriteRenderer>(); if (sr != null) sr.enabled = false; Blank.Clean(go); go.name = "Pitch"; go.AddComponent<Pitch>().Begin();
        }
        void Begin()
        {
            ph = GetComponent<PhysicalBehaviour>(); rb = GetComponent<Rigidbody2D>(); var c = gameObject.AddComponent<CircleCollider2D>(); c.radius = 17f * U / Mathf.Max(.01f, Mathf.Abs(transform.lossyScale.x)); c.sharedMaterial = new PhysicsMaterial2D("pitch") { friction = .9f, bounciness = .02f }; shell = c;
            if (ph != null) { ph.Properties = Instantiate(Quiet.Stone()); ph.Properties.Flammability = .5f; ph.SpawnSpawnParticles = false; ph.PlaySliderSound = false; ph.OverrideShotSounds = new AudioClip[0]; ph.OverrideImpactSounds = new AudioClip[0]; ph.ResetColliderArray(); Options(ph, 3); } rb.useAutoMass = false; rb.mass = .35f; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            seed = Random.value * 1000f; Vector2 p = transform.position; for (int i = 0; i < N; i++) { float a = i * 2.39996f, q = Mathf.Sqrt((i + .5f) / N); ax[i] = Mathf.Cos(a) * q; ay[i] = Mathf.Sin(a) * q; an[i] = a % Tau; ar[i] = q; x[i] = p.x + ax[i] * .2f; y[i] = p.y + ay[i] * .2f; st[i] = 3; }
            rest = 40; All.Add(this); PitchKeys.Ready(); Flesh.Watch(); SandWorld.Get(); Canvas(); for (int i = 0; i < T.Length; i++) T[i] = new Feeler { at = p, cd = i * 2, ph = i * 1.7f };
        }
        void Options(PhysicalBehaviour q, int slot)
        {
            if (q == null || q.ContextMenuOptions == null) return; var B = q.ContextMenuOptions.Buttons; if (q.GetComponent<Asked>() != null) return; q.gameObject.AddComponent<Asked>();
            B.Add(new ContextMenuButton("pitchPowers", "Pitch powers", "Choose what each part of him does", new UnityEngine.Events.UnityAction[] { () => { var t = On(q); if (t != null && t.host != null) PowerMenu.Toggle(t, slot); else ModAPI.Notify("It has to be wearing somebody"); } }));
            B.Add(new ContextMenuButton("pitchWall", () => Wall ? "Stop climbing the back wall" : "Climb the back wall", "Whether it can hold on to the wall behind", new UnityEngine.Events.UnityAction[] { () => { Wall = !Wall; } }));
            B.Add(new ContextMenuButton("pitchLeave", "Make it let go", "It slides off him", new UnityEngine.Events.UnityAction[] { () => { var t = On(q); if (t != null && t.host != null) t.Leave(new Vector2(3f * t.Face, 3.5f)); } }));
        }
        public class Asked : MonoBehaviour { }
        static Pitch On(PhysicalBehaviour q) { var k = q != null ? q.GetComponent<PitchSkin>() : null; return k != null ? k.it : q != null ? q.GetComponent<Pitch>() : null; }
        internal void Say(string s) { ModAPI.Notify(s); }
        float Face { get { return host != null ? Mathf.Sign(host.transform.lossyScale.x) : 1f; } }
        internal Vector2 Middle { get { return host != null && middle != null ? (Vector2)chest.transform.position : rb != null ? rb.position : (Vector2)transform.position; } }


        int C = 320, small; const float Px = ModAPI.PixelSize; float[] f = new float[320 * 320]; Color32[] px = new Color32[320 * 320]; Texture2D tex; SpriteRenderer sr; GameObject pic; int X0 = 320, X1 = -1, Y0 = 320, Y1 = -1, wx0, wx1 = -1, wy0, wy1 = -1;
        static readonly Color32 lo = new Color32(3, 3, 4, 255), md = new Color32(11, 11, 14, 255), hi = new Color32(33, 34, 43, 255), sp = new Color32(188, 197, 214, 255), none = new Color32(0, 0, 0, 0);
        void Canvas()
        {
            pic = new GameObject("Pitch slime", typeof(SpriteRenderer), typeof(Optout)); tex = new Texture2D(C, C, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(px); tex.Apply(false, false); sr = pic.GetComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(tex, new Rect(0, 0, C, C), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); Sort();
        }
        void Room(Vector2 slip, ref float ox, ref float oy)
        {
            float a = ox + C * .5f - 60f, b = ox + C * .5f + 60f, c = oy + C * .5f - 60f, d = oy + C * .5f + 60f; foreach (var e in ex) { float X = (e.x + slip.x) / Px, Y = (e.y + slip.y) / Px, r = e.r / Px + 4f; if (X - r < a) a = X - r; if (X + r > b) b = X + r; if (Y - r < c) c = Y - r; if (Y + r > d) d = Y + r; }
            float need = Mathf.Max(b - a, d - c); int want = need > 312f ? need > 504f ? 704 : 512 : 320; if (want < C) { if (++small < 90) want = C; } else small = 0;
            if (want != C) { ox += (C - want) / 2; oy += (C - want) / 2; C = want; small = 0; f = new float[C * C]; px = new Color32[C * C]; wx0 = wy0 = 0; wx1 = wy1 = -1; if (sr.sprite != null) Destroy(sr.sprite); Destroy(tex); tex = new Texture2D(C, C, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; sr.sprite = Sprite.Create(tex, new Rect(0, 0, C, C), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); }
            if (a < ox + 2f) ox = Mathf.Floor(a - 2f); else if (b > ox + C - 3f) ox = Mathf.Ceil(b - C + 3f); if (c < oy + 2f) oy = Mathf.Floor(c - 2f); else if (d > oy + C - 3f) oy = Mathf.Ceil(d - C + 3f);
        }
        void Sort()
        {
            var own = GetComponent<SpriteRenderer>(); if (own != null) { sr.sortingLayerID = own.sortingLayerID; sr.sortingOrder = own.sortingOrder + 1; }
            if (host != null) { int o = int.MinValue; foreach (var l in L) { var r = l.SkinMaterialHandler.renderer; if (r != null && SortingLayer.GetLayerValueFromID(r.sortingLayerID) * 100000 + r.sortingOrder > o) { o = SortingLayer.GetLayerValueFromID(r.sortingLayerID) * 100000 + r.sortingOrder; sr.sortingLayerID = r.sortingLayerID; sr.sortingOrder = r.sortingOrder + 2; } } }
        }
        void Blob(float wx, float wy, float wr, float ox, float oy)
        {
            float R = Mathf.Max(1.3f, wr / Px), cx = wx / Px - ox, cy = wy / Px - oy; int a = Mathf.Max(2, Mathf.CeilToInt(cx - R)), b = Mathf.Min(C - 3, Mathf.FloorToInt(cx + R)), c = Mathf.Max(2, Mathf.CeilToInt(cy - R)), d = Mathf.Min(C - 3, Mathf.FloorToInt(cy + R)); if (a > b || c > d) return; if (a < X0) X0 = a; if (b > X1) X1 = b; if (c < Y0) Y0 = c; if (d > Y1) Y1 = d; float q = 1f / (R * R);
            for (int Y = c; Y <= d; Y++) for (int X = a, j = Y * C + a; X <= b; X++, j++) { float u = X - cx, v = Y - cy, g = 1f - (u * u + v * v) * q; if (g > 0f) f[j] += g * g; }
        }
        SpriteRenderer edge1;
        void LateUpdate()
        {
            if (tex != null && !dead && host == null) Shape1.Hug(this, sr, ref edge1);
            if (tex == null || dead) return; Vector2 m = Middle, slip = host != null && F != null && chest != null ? (Vector2)chest.transform.position - at0 : Vector2.zero; float ox = Mathf.Floor(m.x / Px) - C / 2, oy = Mathf.Floor(m.y / Px) - C / 2; Room(slip, ref ox, ref oy); pic.transform.position = new Vector3((ox + C * .5f - .5f) * Px, (oy + C * .5f - .5f) * Px, 0f);
            for (int Y = wy0; Y <= wy1; Y++) System.Array.Clear(px, Y * C + wx0, wx1 - wx0 + 1); X0 = Y0 = C; X1 = Y1 = -1; float K = host != null ? Size : 1f, r1 = (host != null ? (5.6f + hk * .7f) * K : 8.5f) * U; foreach (var e in ex) Blob(e.x + slip.x, e.y + slip.y, e.r, ox, oy); for (int i = 0; i < N; i++) if (st[i] != 0 && !(behind[i] && su > .6f)) Blob(x[i], y[i], st[i] == 1 ? 4.6f * U : su > .5f ? r1 * .94f : r1, ox, oy);
            if (X1 >= X0) for (int Y = Y0; Y <= Y1; Y++) for (int X = X0, j = Y * C + X0; X <= X1; X++, j++)
                    {
                        float v = f[j]; if (v <= .4f) continue; float gx = f[j + 1] - f[j - 1] + f[j + 2] - f[j - 2], gy = f[j + C] - f[j - C] + f[j + C * 2] - f[j - C * 2], n = Mathf.Sqrt(gx * gx + gy * gy) + 1e-6f, h = Mathf.Min(1f, (v - .4f) / 2.2f), l = (gx * .5f - gy * .86f) / n * Mathf.Min(1f, n * .8f) * (1f - h * .62f);
                        px[j] = v < .53f || l < -.42f ? lo : l > .66f && h < .62f ? sp : l > .24f ? hi : md;
                    }
            bool lit = host == null; if (lit) { Vector2 p = host != null ? su > .5f ? (Vector2)chest.transform.position + new Vector2(-Face * 21f, 34f) * U * K : (Vector2)head.transform.position : rb.position; for (int i = 0; i < 6; i++) { if ((tick + i * 37) % 170 < 7) continue; float a = i * 1.05f + tick * .013f + seed, q = (host != null ? 7f * K : R * .55f / U) * U; int X = (int)((p.x + Mathf.Cos(a + i) * q * .8f + (host != null ? Face * 3f * K * U : 0f)) / Px - ox + .5f), Y = (int)((p.y + Mathf.Sin(a * 1.3f + i * 2) * q * .6f) / Px - oy + .5f); if (X > 1 && Y > 1 && X < C - 2 && Y < C - 2 && px[Y * C + X].a > 0) { px[Y * C + X] = new Color32(255, 214, 138, 255); if (px[Y * C + X - 1].a > 0) px[Y * C + X - 1] = new Color32(120, 82, 30, 255); if (px[Y * C + X + 1].a > 0) px[Y * C + X + 1] = new Color32(120, 82, 30, 255); } } }
            for (int Y = Y0; Y <= Y1; Y++) System.Array.Clear(f, Y * C + X0, X1 - X0 + 1); wx0 = X0; wx1 = X1; wy0 = Y0; wy1 = Y1; tex.SetPixels32(px); tex.Apply(false, false);
        }
        internal void Rope(Vector2 a, Vector2 b, float r0, float r1, float sag = 0f, float wob = 0f)
        {
            Vector2 d = b - a; float l = d.magnitude; if (l > 16f || ex.Count > 3000) return; int n = Mathf.Max(4, (int)(l / (4.2f * U))); Vector2 u = d / Mathf.Max(.001f, l); for (int i = 0; i <= n; i++) { float t = i / (float)n, s = Mathf.Sin(t * Mathf.PI), w = Mathf.Sin(t * 9f - tick * .22f + (a.x / U + seed) * .01f) * wob * s * U; ex.Add(new Ball { x = a.x + d.x * t - u.y * w, y = a.y + d.y * t + u.x * w - sag * s * U, r = (r0 + (r1 - r0) * t) * 1.9f * U }); }
        }


        float R { get { return (22f * Mathf.Sqrt(mass) + 4f) * U; } }
        void Off(int i, float a, float b, int until) { st[i] = 1; vx[i] = a * U; vy[i] = b * U; ft[i] = until; }
        internal int Knock(Vector2 p, float r, float a, float b, int most = 200, float loss = .18f)
        {
            if (host != null) { int c = Chip(p, r, a, b, most); mass -= c / 1000f * loss; return c; }
            int n = 0; for (int i = 0; i < N && n < most; i++) { if (st[i] != 3) continue; float dx = x[i] - p.x, dy = y[i] - p.y; if (dx * dx + dy * dy > r * r) continue; Off(i, a * Rnd(.2f, 1f) + Rnd(-2.6f, 2.6f), b * Rnd(.2f, 1f) + Rnd(0f, 3f), tick + (int)Rnd(30f, 80f)); n++; } mass -= n / (float)N * loss; return n;
        }
        internal void Hurt(float d, Vector2 p, Vector2 v) { if (dead || host != null) return; Knock(p, (8f + d * .7f) * U, v.x, v.y, 170, .18f); mass -= d * .003f; if (mass < .16f) Die(); }
        void Die() { if (dead) return; if (host != null) Leave(Vector2.zero); dead = true; Say("It dries up and is gone"); Destroy(gameObject); }

        void Goo1()
        {
            Vector2 p = host != null ? Middle : rb.position; int act = Mathf.Min(N, (int)(N * Mathf.Min(1f, mass))); float K = host != null ? Size : 1f, face = Face, e0 = tick - t0, gy0; bool low = false; float vx0 = 0f, vy0 = 0f;
            if (host == null) { if (Floor(p, out gy0)) low = p.y - gy0 < R + 26f * U; Vector2 v = rb.velocity / V; sx += (v.x - sx) * .12f; sy += (v.y - sy) * .12f; vx0 = sx; vy0 = sy; lq += ((low ? 1f : 0f) - lq) * .1f; foreach (var t in T) t.w += ((t.on == 1 || t.g != null ? 1f : 0f) - t.w) * .09f; if (tick % 4 == 0 || flo == null) Ground(p); }
            float sp0 = Mathf.Sqrt(vx0 * vx0 + vy0 * vy0), r0 = R / U; Vector2 heap = p; float left = 0f; if (host != null) { left = su > 0f ? 0f : Mathf.Clamp01(1f - cov * 1.12f) * (done ? 0f : 1f); act = (int)(act * left); int k0 = lead0; if (k0 >= 0 && F[k0].on) heap = Put(F[k0], touch.x, touch.y); }
            for (int i = 0; i < N; i++)
            {
                if (i >= act && st[i] != 1) { st[i] = 0; continue; } if (st[i] == 0) { st[i] = 3; Vector2 o0 = host != null && su <= 0f ? heap : p; x[i] = o0.x + Rnd(-.06f, .06f); y[i] = o0.y + Rnd(-.06f, .06f); vx[i] = vy[i] = 0f; }
                if (st[i] == 1)
                {
                    vy[i] -= .42f * U; x[i] += vx[i]; y[i] += vy[i]; float t = Under(x[i]); if (y[i] <= t && y[i] > t - 1f || ft[i] < tick - 160) { if (ft[i] < tick - 160) { st[i] = (byte)(i < act ? 3 : 0); continue; } y[i] = t; vy[i] = 0f; vx[i] *= .7f; if (ft[i] < tick) { float dx = p.x - x[i]; vx[i] = Mathf.Clamp(vx[i] + Mathf.Sign(dx) * 1.3f * U, -9f * U, 9f * U); if (Mathf.Abs(dx) < 40f * U || host != null && ft[i] < tick - 70) st[i] = (byte)(i < act ? 3 : 0); } } continue;
                }
                float X, Y, e = .24f, cx = 0f, cy = 0f; behind[i] = false;
                if (host != null)
                {
                    { float q = ar[i], a = an[i], w = (6f + 17f * Mathf.Sqrt(left)) * U; X = heap.x + Mathf.Cos(a) * q * w * (1.15f + .16f * Mathf.Sin(a * 3f + tick * .05f + seed)); Y = heap.y + Mathf.Sin(a) * q * w * .9f; float g = Under(X) + U; if (Y < g && Y > g - .5f) Y = g + i % 5 * .8f * U; e = .2f; if (lead0 >= 0) { cx = F[lead0].vx; cy = F[lead0].vy; } }
                }
                else
                {
                    float a = an[i], q = ar[i], lob = 1f + .26f * Mathf.Sin(a * 3f + tick * .035f + seed) + .17f * Mathf.Sin(a * 5f - tick * .05f + seed * 2f) + .12f * Mathf.Sin(a * 2f + tick * .02f), r1 = r0 * q * lob, s1 = Mathf.Min(.6f, sp0 * .045f);
                    X = p.x + (Mathf.Cos(a) * r1 * (1.05f + lq * (.27f + pud * 1.15f)) - vx0 * q * 1.5f * (Hash(i, 4) - .15f)) * U; Y = p.y + (Mathf.Sin(a) * r1 * ((1f - s1 * .3f) * (1f - lq) + lq * (.78f - pud * .52f)) - vy0 * q * 1.3f * (Hash(i, 4) - .2f) - lq * (5f + pud * 9f)) * U;
                    if (i % 5 < 2) { var t = T[i / 5 % T.Length]; if (t.w > .02f) { float u = Mathf.Pow(Hash(i, 3), 1.5f) * .9f, w1 = ((1f - u) * r0 * .5f + 1.5f) * U; X += (p.x + (t.at.x - p.x) * u + ax[i] * w1 - X) * t.w; Y += (p.y + (t.at.y - p.y) * u + ay[i] * w1 - Mathf.Sin(u * Mathf.PI) * 6f * U - Y) * t.w; } }
                    float g = Under(X) + U; if (Y < g && Y > g - .6f) Y = g + i % 6 * .9f * U; e = .13f + .08f * Hash(i, 6); cx = vx0 * U * .75f; cy = vy0 * U * .75f;
                }
                x[i] += (X - x[i]) * e + cx * .6f; y[i] += (Y - y[i]) * e + cy * .6f; if (float.IsNaN(x[i]) || float.IsNaN(y[i])) { x[i] = p.x; y[i] = p.y; }
            }
            if (host == null) cov = 0f;
        }
        float[] flo; float floX; const int FN = 41; void Ground(Vector2 p) { if (flo == null) flo = new float[FN]; floX = p.x - FN / 2 * .07f; for (int i = 0; i < FN; i++) { float g; flo[i] = Floor(new Vector2(floX + i * .07f, p.y + .1f), out g) ? g : -9999f; } }
        float Under(float X) { if (flo == null) return -9999f; int i = Mathf.RoundToInt((X - floX) / .07f); return i < 0 || i >= FN ? flo[i < 0 ? 0 : FN - 1] : flo[i]; }


        float Size { get { return flesh != null ? flesh.big * Mathf.Abs(host.transform.lossyScale.y) : 1f; } }
        Vector2 at0;
        void Frames()
        {
            if (chest != null) at0 = chest.transform.position;
            for (int j = 0; j < L.Count; j++)
            {
                var l = L[j]; var q = F[j]; if (l == null || flesh.Lost(l)) { q.on = false; q.vx = q.vy = 0f;
                    int k = up[j]; if (k >= 0 && l != null) { var o = F[k]; Vector2 b = flesh.HingeAbove(l), a = flesh.Hinge(l); q.c = o.c; q.s = o.s; q.sx = o.sx; q.sy = o.sy; Vector2 h = Put(o, b.x, b.y), m = new Vector2(a.x * q.sx * q.c - a.y * q.sy * q.s, a.x * q.sx * q.s + a.y * q.sy * q.c); q.x = h.x - m.x; q.y = h.y - m.y; } F[j] = q; continue; }
                var t = l.transform; Vector3 p = t.position, s = t.lossyScale; float r = t.eulerAngles.z * Mathf.Deg2Rad, nx = p.x, ny = p.y; Vector2 v = l.PhysicalBehaviour.rigidbody.velocity; q.vx = v.x / 60f; q.vy = v.y / 60f; q.x = nx; q.y = ny; q.c = Mathf.Cos(r); q.s = Mathf.Sin(r); q.sx = s.x; q.sy = Mathf.Sign(s.y) * Mathf.Abs(s.x); q.on = true; F[j] = q;
            }
        }
        static Vector2 Put(Frame q, float u, float v) { u *= q.sx; v *= q.sy; return new Vector2(q.x + u * q.c - v * q.s, q.y + u * q.s + v * q.c); }

        int lead0 = -1; Vector2 touch;
        Vector2 Way(int i, float s, float bow1, out int on)
        {
            int j = hp[i]; var W = road[j]; float got = s * U; int k = 0; for (; k < W.Length - 1; k++) { if (got <= W[k].l) break; got -= W[k].l; } var g = W[k]; Vector2 end = k == W.Length - 1 ? new Vector2(hu[i], hv[i]) : g.b; float l = Mathf.Max(.0001f, (end - g.a).magnitude), t = Mathf.Clamp01(got / l), b = bow1 * U * Mathf.Sin(Mathf.PI * Mathf.Clamp01(s / Mathf.Max(1f, ln[i]))); on = g.j; return Put(F[g.j], g.a.x + (end.x - g.a.x) * t + ax[i] * b, g.a.y + (end.y - g.a.y) * t + ay[i] * b);
        }
        string[] kinds; readonly List<int> lead = new List<int>();

        internal bool Can(PersonBehaviour z) { if (z == null || z.Limbs == null || z.GetComponent<SiltBody>() != null) return false; foreach (var q in All) if (q != null && q.host == z) return false; int n = 0; foreach (var l in z.Limbs) if (l != null && !l.PhysicalBehaviour.isDisintegrated && l.gameObject.activeSelf) n++; return n > 2; }

        internal void Take(PersonBehaviour d, LimbBehaviour first, Vector2 at)
        {
            if (!Can(d)) return; flesh = Flesh.Of(d); host = d; t0 = tick; L.Clear(); up.Clear(); foreach (var l in d.Limbs) if (l != null) L.Add(l); L.Sort((a, b) => (a.gameObject.name.Contains("Head") ? 0 : 1).CompareTo(b.gameObject.name.Contains("Head") ? 0 : 1)); int n = L.Count; F = new Frame[n]; cover = new int[n]; whole = new int[n]; kinds = new string[n]; head = chest = middle = hips = handA = handB = footA = footB = null; mask = hulk = suit = sharp = said = done = false; mk = hk = su = sk = thin = 0f; arms = null; cur = null;
            for (int j = 0; j < n; j++)
            {
                var l = L[j]; string s = l.gameObject.name; var a = flesh.Above(l); up.Add(a != null ? L.IndexOf(a) : -1); bool front = s.Contains("Front"); kinds[j] = s.Contains("Head") ? "head" : s.Contains("UpperBody") ? "chest" : s.Contains("UpperArm") ? "uparm" : s.Contains("LowerArm") ? "arm" : "leg"; if (s.Contains("Head")) head = l; else if (s.Contains("UpperBody")) chest = l; else if (s.Contains("MiddleBody")) middle = l; else if (s.Contains("LowerBody")) hips = l; else if (s.Contains("LowerArm")) { if (front) handA = l; else handB = l; } else if (s.Contains("Foot") || s.Contains("LowerLeg") && (front ? footA : footB) == null) { if (front) footA = l; else footB = l; }
                var skin = l.GetComponent<PitchSkin>(); if (skin == null) skin = l.gameObject.AddComponent<PitchSkin>(); skin.it = this; skin.limb = l; skin.Quieter(true); Options(l.PhysicalBehaviour, SlotOf(l));
            }
            if (chest == null) chest = middle != null ? middle : L[0]; if (middle == null) middle = chest; if (hips == null) hips = middle; if (head == null) head = chest; Frames(); int k0 = L.IndexOf(first); if (k0 < 0) k0 = 0;
            road = new Leg[n][]; Vector2 here = first.transform.InverseTransformPoint(at); for (int j = 0; j < n; j++) { var A = Chain(k0); var B = Chain(j); int m = -1; foreach (int q in A) if (B.Contains(q)) { m = q; break; } var way = new List<Leg>(); Vector2 from = here; if (m < 0) { way.Add(new Leg { j = j, a = flesh.Hinge(L[j]) }); road[j] = way.ToArray(); continue; } foreach (int q in A) { if (q == m) break; Vector2 b = flesh.Hinge(L[q]); way.Add(new Leg { j = q, a = from, b = b, l = (b - from).magnitude }); from = flesh.HingeAbove(L[q]); } var down = new List<int>(); foreach (int q in B) { if (q == m) break; down.Insert(0, q); } int o = m; foreach (int q in down) { Vector2 b = flesh.HingeAbove(L[q]); way.Add(new Leg { j = o, a = from, b = b, l = (b - from).magnitude }); from = flesh.Hinge(L[q]); o = q; } way.Add(new Leg { j = o, a = from }); road[j] = way.ToArray(); }
            float all = 0f; var area = new float[n]; var W = new Vector2[n]; var O = new Vector2[n]; for (int j = 0; j < n; j++) { var s = L[j].SkinMaterialHandler.renderer.sprite; if (s != null) { W[j] = new Vector2(s.rect.width, s.rect.height) / s.pixelsPerUnit; O[j] = (new Vector2(s.rect.width, s.rect.height) * .5f - s.pivot) / s.pixelsPerUnit; } else { W[j] = new Vector2(.2f, .4f); } area[j] = W[j].x * W[j].y; all += area[j]; }
            int c = 0; tot = 0f; for (int j = 0; j < n; j++) { int many = j == n - 1 ? N - c : Mathf.RoundToInt(area[j] / all * N); int cols = Mathf.Max(2, Mathf.RoundToInt(Mathf.Sqrt(many * W[j].x / Mathf.Max(.01f, W[j].y)))), rows = Mathf.Max(1, Mathf.CeilToInt(many / (float)cols)); for (int q = 0; q < many && c < N; q++, c++) { int cx = q % cols, cy = q / cols; hp[c] = (byte)j; hu[c] = O[j].x + W[j].x * 1.06f * ((cx + .5f) / cols - .5f); hv[c] = O[j].y + W[j].y * 1.02f * ((cy + .5f) / rows - .5f); whole[j]++; } }
            for (int i = 0; i < N; i++) { int j = hp[i]; float l = 0f; var way = road[j]; for (int q = 0; q < way.Length - 1; q++) l += way[q].l; l = (l + (new Vector2(hu[i], hv[i]) - way[way.Length - 1].a).magnitude) / U; float g = .76f + .24f * Mathf.Sqrt(Hash(i, (int)seed)); gt[i] = g; ln[i] = l; hd[i] = 20f + l * 1.95f / g; tot = Mathf.Max(tot, hd[i]); if (st[i] == 1) st[i] = 3; }
            lead.Clear(); for (int j = 0; j < n; j++) { int b = -1; for (int i = 0; i < N; i++) if (hp[i] == j && (b < 0 || ln[i] > ln[b])) b = i; if (b >= 0) lead.Add(b); }
            lead0 = k0; touch = here; reels.Clear(); Unglue(1); glue = null; renew = false; fresh.Clear(); cov = 0f; Dressed(); foreach (var l in L) l.PhysicalBehaviour.rigidbody.velocity *= .35f; rb.simulated = false; shell.enabled = false; wasDead = !d.IsAlive(); Sort(); Shake(3f, at); Say(wasDead ? "It crawls into what is left of him" : "It is climbing up him"); ph.Selectable = false;
        }
        List<int> Chain(int j) { var R1 = new List<int>(); for (int n = 0; j >= 0 && n < 16; n++) { R1.Add(j); j = up[j]; } return R1; }

        internal void Leave(Vector2 v)
        {
            if (host == null) return; Vector2 p = Middle; if (flesh != null) flesh.Scale(1f); Strip(true); reels.Clear(); Unglue(1); glue = null; blade[0] = blade[1] = false; for (int k = 0; k < 2; k++) if (steel[k] != null) { steel[k].Away(); steel[k] = null; } foreach (var l in L) if (l != null) { var s = l.GetComponent<PitchSkin>(); if (s != null) { s.Quieter(false); Destroy(s); } } LetAll(); no[host] = tick + 420; bool alive = host.IsAlive(); host = null; flesh = null; mask = hulk = suit = sharp = false; mk = hk = su = 0f; arms = null; cur = null; blade[0] = blade[1] = false;
            transform.position = p + new Vector2(Mathf.Sign(v.x) * .3f, .1f); rb.position = transform.position; rb.rotation = 0f; rb.simulated = true; shell.enabled = true; rb.velocity = v; rest = tick + 170; tg = null; ph.Selectable = true; Sort(); for (int i = 0; i < N; i++) if (st[i] == 3 && Random.value < .2f) Off(i, Rnd(-3f, 3f), Rnd(0f, 4f), tick + 50);
        }

        internal bool Clad(LimbBehaviour l) { if (cover == null || su > .4f) return false; if (l == head && mk > .4f) return false; if (flesh.Lost(l)) return false; if (flesh.Growing(l)) return true; int j = L.IndexOf(l); return j >= 0 && cover[j] >= whole[j] * .45f; }

        void Worn()
        {
            float e = tick - t0; mass = Mathf.Min(1f, mass + .0016f); Creep(e); bool all = e > tot;
            if (cov > .35f) { host.Consciousness = 1f; host.ShockLevel = 0f; host.PainLevel = Mathf.Max(0f, host.PainLevel - .02f); if (su < .4f) host.OxygenLevel = Mathf.Min(1f, host.OxygenLevel + .01f); if (hk > 0f) foreach (var l in L) if (l != null) l.Numbness = 0f; }
            if (all && cov > .55f && su < .4f && !host.IsAlive() && head != null && flesh.Joined(head)) { flesh.Wake(); if (host.IsAlive() && !wasDead || wasDead) { wasDead = false; Say("He gets up. It is not him doing it"); } }
            if (e > tot * .45f) { if (su < .4f) { flesh.Mend(1f / 60f, renew ? 1.5f : 1f, Clad); Reels(); } else flesh.Mend(1f / 60f, .4f, l => true); }
            thin = e > tot + 90f ? Mathf.Max(0f, thin + (cov < .42f && su < .1f ? 1f : -.6f)) : 0f; if (thin > 150f) { Say("Shot to ribbons. It lets go of him"); Leave(new Vector2(Rnd(-3f, 3f), 4f)); return; } if (mass < .24f) { Say("It cannot take any more. It lets go of him"); Leave(new Vector2(-Face * 5f, 5f)); return; }
            foreach (var l in L) if (l != null && l.PhysicalBehaviour.OnFire) { mass -= .0022f; if (tick % 3 == 0) Chip((Vector2)l.transform.position + Random.insideUnitCircle * .2f, 7f * U, Rnd(-3f, 3f), 4f, 6); }
            if (su < .4f) for (int j = 0; j < L.Count; j++) { int o = up[j]; if (o < 0 || L[j] == null || flesh.Lost(L[j]) || cover[j] < whole[j] * .5f || cover[o] < whole[o] * .5f) continue; Vector2 h = Put(F[o], flesh.HingeAbove(L[j]).x, flesh.HingeAbove(L[j]).y); ex.Add(new Ball { x = h.x, y = h.y, r = (kinds[j] == "arm" ? 4.4f : 5.4f) * Size * (1f + hk * .4f) * U }); }
            if (!all) return; if (!done) { done = true; Shake(7f, Middle); Knock(Middle, 60f * U, Rnd(-3f, 3f), 3f, 40, 0f); Say("It has all of him now. His limbs have new powers"); }
            float K = Size, face = Face; Vector2 P = chest.transform.position, back = P + new Vector2(-face * 9f, 6f) * K * U;
            if (arms == null && su < .05f) for (int i = 0; i < 4; i++) { float a = Mathf.PI * .5f + face * (.5f + i * .34f) + Mathf.Sin(tick * .05f + i * 1.9f) * .4f, l = (16f + 13f * Mathf.Sin(tick * .037f + i * 2.3f)) * K * (1f + hk * .7f); if (l > 6f) Rope(back - new Vector2(0f, i * 7f * K * U), back + new Vector2(Mathf.Cos(a) * l, Mathf.Sin(a) * l - i * 7f * K) * U, 4.2f * K, .9f, 0f, 2f); }
            if (su < .4f) Sticky(K); if (hk > .6f) for (int s = 0; s < 2; s++) { var l = s == 0 ? footA : footB; if (l == null || flesh.Lost(l)) continue; Vector2 a = l.transform.position; float g; if (!Floor(a, out g)) continue; bool dn = a.y - g < 16f * K * U; if (dn && !stepped[s] && Mathf.Abs(l.PhysicalBehaviour.rigidbody.velocity.x) > .5f) Shake(4f, a); stepped[s] = dn; }
            if (tick % 26 == 0 && su < .1f) { var l = Random.value < .5f ? handA : handB; if (l != null && !flesh.Lost(l)) { Vector2 h = Hand(l); int k = 0, m = 0; while (k < N && m < 3) { if (st[k] == 0) { x[k] = h.x + Rnd(-.02f, .02f); y[k] = h.y; Off(k, Rnd(-.4f, .4f), Rnd(-1f, 0f), tick + 20); m++; } k++; } } }
            if (hulk && suit) suit = false; float s1 = suit ? 1f : 0f; if (su != s1) { su = Mathf.Clamp01(su + (suit ? .013f : -.017f)); if (suit && (arms != null || blade[0] || blade[1])) { In(); blade[0] = blade[1] = sharp = false; } if (su > .1f && su < .75f) for (int i = 0; i < 3; i++) { var l = L[(tick / 9 + i * 5) % L.Count]; if (l != null && l != chest && flesh.Joined(l)) Rope(Vector2.Lerp(l.transform.position, P, SS(su * 1.2f)), P, 1.6f * K, 3f * K, 0f, 3f); } }
            float m1 = mask ? 1f : 0f; if (mk != m1) { mk = Mathf.Clamp01(mk + (mask ? .019f : -.019f)); if (head != null && mk > .1f && mk < .92f) { var q = F[L.IndexOf(head)]; for (int i = 0; i < 6; i++) { float y0 = 15f - 26f * mk - i * 2.4f; Rope(Put(q, (11f - i * 4.6f) * U, (y0 + 9f * (1f - mk) * (i % 2)) * U), Put(q, (9f - i * 4.2f) * U, -17f * U), 1.6f * K, 2.6f * K, 0f, 1.4f); } } }
            float h1 = hulk ? 1f : 0f; if (hk != h1) { hk = Mathf.Clamp01(hk + (hulk ? .014f : -.022f)); if (tick % 3 == 0 || hk == h1) flesh.Scale(1f + .42f * SS(hk)); if (hulk) { Shake(3f + hk * 3f, P); if (tick % 4 == 0) Knock(P + new Vector2(Rnd(-30f, 30f), Rnd(-90f, 30f)) * K * U, 8f * U, Rnd(-4f, 4f), 4f, 4, 0f); if (hk == 1f) { Shake(22f, P); foreach (var z in People()) { if (z == host || z.Limbs[0] == null) continue; float dx = z.Limbs[0].transform.position.x - P.x; if (Mathf.Abs(dx) < 2.8f) foreach (var l in z.Limbs) if (l != null) l.PhysicalBehaviour.rigidbody.velocity += new Vector2(Mathf.Sign(dx) * 4.4f, 1.6f); } } } }
            if (hk > .6f) for (int i = 0; i < 5; i++) { var q = F[L.IndexOf(chest)]; float v = (16f - i * 11f) * U; Rope(Put(q, -11f * U, v), Put(q, -(24f + 8f * Mathf.Sin(tick * .06f + i)) * U, v + (13f - i * 2f) * U), 4.6f * K, .7f); }
            Powers1();
        }
        readonly bool[] stepped = new bool[2];
        internal Vector2 Hand(LimbBehaviour l) { var s = l.SkinMaterialHandler.renderer.sprite; float h = s != null ? s.rect.height / s.pixelsPerUnit * .5f : .22f; return l.transform.TransformPoint(new Vector2(0f, -h * .85f)); }

        void Creep(float e)
        {
            if (e > tot) return; float at = Mathf.Max(0f, (e - 20f) / 1.95f), K = Size; foreach (int i in lead) { float l = ln[i]; if (at >= l || at < 8f) continue; float a = Mathf.Min(l, at + 15f + 9f * Mathf.Sin(tick * .045f + i)); int z; Vector2 p0 = Way(i, Mathf.Max(0f, at - 16f), 3f, out z); for (int q = 1; q <= 4; q++) { float t = q / 4f; Vector2 p1 = Way(i, at - 16f + (a - at + 16f) * t, 3f, out z); if ((p1 - p0).magnitude < 40f * K * U) Rope(p0, p1, (5f - 3f * (q - 1) / 4f) * K, (5f - 3.6f * t) * K); p0 = p1; } }
            if (wasDead) return; bool face = whole[0] > 0 && cover[0] > whole[0] * .72f; if (!face) { if (tick % 40 == 0) { var l = Random.value < .5f ? handA : handB; if (l != null && l.HasJoint) l.PhysicalBehaviour.rigidbody.AddForce(((Vector2)chest.transform.position - (Vector2)l.transform.position).normalized * .5f + Random.insideUnitCircle * .3f, ForceMode2D.Impulse); host.AddPain(.05f); } } else if (!said) { said = true; Shake(4f, head.transform.position); Say("It goes over his face"); }
        }


        void FixedUpdate()
        {
            if (Clock.Halt) return;
            if (dead || tex == null) return; if (host != null && (host.Limbs == null || L.Count == 0 || L[0] == null && L[L.Count - 1] == null)) { host = null; Destroy(gameObject); dead = true; return; } if (host == null && L.Count > 0 && flesh != null) { dead = true; Destroy(gameObject); return; }
            acc = Mathf.Min(3f, acc + Time.fixedDeltaTime * 60f); while (acc >= 1f && !dead) { acc -= 1f; tick++; ex.Clear(); if (host != null) { Frames(); if (tick % 4 == 0 || flo == null) Ground(Middle - new Vector2(0f, .3f)); Worn(); if (host != null) Coats(tick - t0); if (host != null) { transform.position = Middle; } } else { mass = Mathf.Min(1f, mass + .0007f); if (tick == 3 && ph != null) { ph.ResetColliderArray(); ph.BakeColliderGridPoints(); } Loose(); } if (!dead) Goo1(); } if (!dead && host != null) foreach (var q in quick) if (q.rope != null) Springy(q);
        }
        void OnDestroy() { All.Remove(this); LetAll(); if (host != null && flesh != null) { flesh.Scale(1f); foreach (var l in L) if (l != null) { var s = l.GetComponent<PitchSkin>(); if (s != null) { s.Quieter(false); Destroy(s); } } } if (glue != null) foreach (var g in glue) g.Off(); Strip(false); if (tex != null) Destroy(tex); if (pic != null) Destroy(pic); }


        class Feeler { internal Vector2 at, to; internal int on, cd; internal float ph, w; internal LimbBehaviour g; } readonly Feeler[] T = new Feeler[11]; PersonBehaviour tg; int look, tc, pt, gc, wt; float pd; Vector2 want; bool idle; internal bool led; Vector2 ledTo;
        static PersonBehaviour[] folk = new PersonBehaviour[0]; static float folkAt = -9f; internal static PersonBehaviour[] People() { if (Time.time - folkAt > .4f) { folkAt = Time.time; folk = FindObjectsOfType<PersonBehaviour>(); } var L1 = new List<PersonBehaviour>(); foreach (var p in folk) if (p != null && p.Limbs != null && p.Limbs.Length > 0) L1.Add(p); return L1.ToArray(); }
        static LimbBehaviour Nearest(PersonBehaviour z, Vector2 p, out float d, out Vector2 at) { LimbBehaviour b = null; d = 1e9f; at = p; foreach (var l in z.Limbs) { if (l == null || l.Collider == null || !l.gameObject.activeSelf || l.PhysicalBehaviour.isDisintegrated) continue; Vector2 c = l.Collider.ClosestPoint(p); float q = (c - p).magnitude; if (q < d) { d = q; b = l; at = c; } } return b; }
        internal bool Dragged { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; return c != null && c.CurrentTool != null && c.CurrentTool.ActiveSingleSelected == ph && Input.GetMouseButton(0); } }
        internal void Lead(Vector2 m) { led = true; ledTo = m; ctl = tick + 4; }

        void Loose()
        {
            Vector2 p = rb.position; bool held = Dragged, go = ctl > tick; float r = R; rb.angularVelocity *= .8f; if (ph.OnFire && tick % 4 == 0) Hurt(3f, p, new Vector2(Rnd(-3f, 3f), 3f)); if (dead) return;
            if ((rest < tick || go) && !held) foreach (var z in People()) { int until; if (!Can(z) || no.TryGetValue(z, out until) && until > tick && !go) continue; float d; Vector2 at; if ((z.Limbs[0] != null && ((Vector2)z.Limbs[0].transform.position - p).sqrMagnitude > 9f)) continue; var l = Nearest(z, p, out d, out at); if (l != null && d < 17f * U + .06f) { Take(z, l, at); return; } }
            bool any = false, slow = false; Vector2 goal = p; LimbBehaviour tp = null; if (go) { any = true; goal = ledTo; tg = null; }
            else if (!held && rest < tick)
            {
                if (tg != null && !Can(tg)) tg = null; if (look <= tick) { look = tick + 10; PersonBehaviour best = null; float bd = 1250f; foreach (var z in People()) { int until; if (!Can(z) || no.TryGetValue(z, out until) && until > tick) continue; var o1 = z.Limbs[0]; foreach (var q in z.Limbs) if (q != null && q.gameObject.name.Contains("MiddleBody")) o1 = q; if (o1 == null) continue; Vector2 o = o1.transform.position; float dx = Mathf.Abs(o.x - p.x) / U, dy = Mathf.Abs(o.y - p.y) / U, q1 = Mathf.Sqrt(dx * dx + dy * dy * 1.56f) + (z.IsAlive() ? 0f : 170f) + (dy > 300f ? 200f : 0f) + (Blocked(p, o) ? 260f : 0f) - (z == tg ? 70f : 0f); if (q1 < bd) { bd = q1; best = z; } } if (best != tg && (tg == null || tc <= tick)) { tc = tick + 110; tg = best; pd = 1e9f; pt = tick; } }
                if (tg != null) { float d; Vector2 at; tp = Nearest(tg, p, out d, out at); if (tp != null) { any = true; goal = at; if (d < pd - 10f * U) { pd = d; pt = tick; } if (d > pd + 260f * U) { pd = d; pt = tick - 60; } if (tick - pt > 200) { no[tg] = tick + 360; tg = null; look = 0; wt = 0; any = false; tp = null; } } }
                if (!any) { if (wt <= tick) { wt = tick + (int)Rnd(130f, 330f); float g; want = p + new Vector2(Rnd(-4.5f, 4.5f), 0f); if (Random.value < .3f) want.y += Rnd(1.6f, 4.5f); else if (Floor(want + Vector2.up * .3f, out g)) want.y = g + .15f; idle = Random.value < .34f; } if (!idle) { any = true; slow = true; goal = want; if (Mathf.Abs(want.x - p.x) < .37f && Mathf.Abs(want.y - p.y) < .65f) wt = 0; } }
            }
            Vector2 to = goal - p; float D = any ? Mathf.Max(1f, to.magnitude / U) : 1f; Vector2 dir = any ? to.normalized : Vector2.zero; float ga = Mathf.Atan2(dir.y, dir.x); int gr = 0, lat = 0; Vector2 pull = Vector2.zero; pud = Mathf.Clamp01(pud + (any || held ? -.05f : .012f));
            foreach (var t in T)
            {
                if (t.g != null)
                {
                    var o = t.g; bool ok = o != null && !o.PhysicalBehaviour.isDisintegrated && o.Person == tg && tg != null && !held && !go; Vector2 op = ok ? (Vector2)o.transform.position : p; float l1 = (op - p).magnitude / U; if (!ok || l1 > 300f) { t.g = null; t.on = 0; t.cd = tick + 14; continue; } t.at += (op - t.at) * .36f; if ((op - t.at).magnitude < 15f * U) t.on = 1; float pl = 1.2f + .8f * Mathf.Sin(tick * .2f + t.ph); pull += (op - p) / Mathf.Max(.01f, l1 * U) * pl; lat++; foreach (var z in o.Person.Limbs) if (z != null) { var zr = z.PhysicalBehaviour.rigidbody; zr.velocity = new Vector2(zr.velocity.x * .985f - (op.x - p.x) / Mathf.Max(.01f, l1 * U) * .05f * V, zr.velocity.y); } Rope(p, t.at, 6.4f, 3.2f, t.on > 0 ? 0f : -10f, t.on > 0 ? 2f : 6f); continue;
                }
                Vector2 q = t.at - p; float len = q.magnitude / U; bool beh = any && D > 34f && Vector2.Dot(q, dir) < -12f * U; if (t.on == 1 && (len > 196f || beh && Random.value < .2f || held || len < 16f && any && D > 60f && Random.value < .2f || !any && Random.value < .006f)) { t.on = 0; t.cd = tick + (int)Rnd(2f, 9f); }
                if (t.on == 0 && t.cd < tick && !held)
                {
                    float a = any && D > 30f ? ga + Rnd(-1.05f, 1.05f) : Rnd(-Mathf.PI + .1f, -.1f), l = (any ? Rnd(90f, 186f) : Rnd(34f, 80f)) * U; Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); int n = Physics2D.RaycastNonAlloc(p, u, ray, l, SandWorld.SolidMask); float best = 1e9f; Vector2 hit = p; for (int k = 0; k < n; k++) if ((Still(ray[k].collider) || SandWorld.Surface(ray[k].collider)) && ray[k].distance < best && ray[k].distance > .03f) { best = ray[k].distance; hit = ray[k].point; }
                    bool got = best < 1e8f; if (!got && any && Wall && Bunker.me != null && Random.value < (goal.y > p.y + .43f ? .6f : .16f)) { got = true; hit = p + u * l; } if (got) { t.to = hit; t.on = 2; } else t.cd = tick + 2;
                }
                if (t.on == 2) { t.at += (t.to - t.at) * .34f; if ((t.to - t.at).magnitude < 6f * U) { t.on = 1; t.at = t.to; } } else if (t.on == 0) { float a = t.ph * 2f + tick * .025f, l = held ? r * 1.5f + 16f * U * Mathf.Sin(tick * .13f + t.ph) : r * .9f; t.at += (p + new Vector2(Mathf.Cos(a) * l, Mathf.Sin(a) * l * (held ? 1f : .6f) - (held ? 14f * U : 0f)) - t.at) * .25f; }
                if (t.on == 1) { gr++; Vector2 q2 = t.at - p; pull += q2.normalized * Mathf.Max(0f, Mathf.Sin(tick * .17f + t.ph * 2f)) * .9f; ex.Add(new Ball { x = t.at.x - 4f * U, y = t.at.y, r = 6.5f * U }); ex.Add(new Ball { x = t.at.x + 4f * U, y = t.at.y, r = 6.5f * U }); ex.Add(new Ball { x = t.at.x, y = t.at.y, r = 8f * U }); }
                Rope(p, t.at, t.on == 1 ? 6f : 4.6f, t.on == 1 ? 2.6f : 1.3f, t.on == 1 ? 7f : 0f, t.on == 1 ? 1.5f : 4f);
            }
            if (tp != null && gc <= tick && (goal - p).magnitude < 215f * U && lat < 4 && !Blocked(p, tp.transform.position)) foreach (var t in T) if (t.g == null && t.on != 1) { t.g = Random.value < .6f ? tp : tg.Limbs[Random.Range(0, tg.Limbs.Length)]; if (t.g == null || t.g.PhysicalBehaviour.isDisintegrated) t.g = tp; t.on = 0; gc = tick + 8; break; }
            if (held) return; float mx = go ? 12f : slow ? 3.2f : lat > 0 ? 9.5f : 7.2f; Vector2 v = rb.velocity / V;
            if (any && (gr > 0 || lat > 0)) { v = v * .9f + pull * .44f + dir * Mathf.Min(1f, D * .02f) * .5f; float lift = Mathf.Min(.94f, (gr + lat * 1.6f) * .3f) * (goal.y > p.y - .33f ? 1f : .2f); if (v.magnitude > mx) v = v.normalized * mx; rb.velocity = v * V - Physics2D.gravity * (rb.gravityScale * lift / 60f); } else if (!any) rb.velocity = new Vector2(rb.velocity.x * .9f, rb.velocity.y);
            if (go && gr < 1 && lat == 0) { float g; if (Floor(p, out g) && p.y - g < .33f) rb.velocity = new Vector2((v.x * .8f + Mathf.Sign(dir.x) * 1.4f) * V, rb.velocity.y); }
        }

        void Shot(global::Shot s) { Hurt(6f + s.damage * .06f, s.point, -s.normal * 5f); }
        void Stabbed(Stabbing s) { Hurt(5f, s.point, Vector2.zero); }
        void OnFragmentHit(float q) { Hurt(8f + q * 2f, (Vector2)transform.position + Random.insideUnitCircle * .2f, Random.insideUnitCircle * 9f); }
        void Use(ActivationPropagation a) { PitchKeys.Begin(this, -1); }
    }

    public class PitchSkin : MonoBehaviour
    {
        void OnPreFlip() { PowerMenu.Turned(transform); }
        internal Pitch it; internal LimbBehaviour limb; float shot = 1f, hit = 1f, pain = 1f; bool soft;
        internal void Quieter(bool on) { if (limb == null || on == soft) return; soft = on; if (on) { shot = limb.ShotDamageMultiplier; hit = limb.ImpactDamageMultiplier; pain = limb.ImpactPainMultiplier; limb.ShotDamageMultiplier *= .4f; limb.ImpactDamageMultiplier *= .15f; limb.ImpactPainMultiplier = 0f; } else { limb.ShotDamageMultiplier = shot; limb.ImpactDamageMultiplier = hit; limb.ImpactPainMultiplier = pain; } }
        void Shot(global::Shot s) { if (it != null) it.Knock(s.point, (8f + Mathf.Min(16f, s.damage * .1f)) * Pitch.U, -s.normal.x * 4f, 2f, 90); }
        void ExitShot(global::Shot s) { if (it != null) it.Knock(s.point, (9f + Mathf.Min(18f, s.damage * .12f)) * Pitch.U, s.normal.x * 7f, 2f, 90); }
        void Stabbed(Stabbing s) { if (it != null) it.Knock(s.point, 8f * Pitch.U, 0f, 1f, 40); }
        void OnFragmentHit(float f) { if (it != null) it.Knock(transform.position, (12f + f * 3f) * Pitch.U, Random.Range(-6f, 6f), 5f, 60); }
        void OnCollisionEnter2D(Collision2D c) { if (it != null && c.relativeVelocity.magnitude > 9f) it.Knock(transform.position, 10f * Pitch.U, c.relativeVelocity.x * .3f, 2f, 40, .05f); }
        void Use(ActivationPropagation a) { if (it == null) return; if (limb != null && limb.GripBehaviour != null && limb.GripBehaviour.isHolding) return; var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null; var q = u != null ? u.GetComponent<PitchSkin>() : null; if (q != null && q != this && q.it == it) return; int s = it.SlotOf(limb); if (s >= 0) PitchKeys.Begin(it, s); }
    }
}
