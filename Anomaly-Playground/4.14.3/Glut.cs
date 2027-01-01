
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class Glut : MonoBehaviour, IPowers
    {
        void OnPreFlip() { PowerMenu.Turned(transform); }
        const float U = Pitch.U, V = Pitch.V, Tau = 6.2832f; const int N = 460, Most = 32; internal static readonly List<Glut> All = new List<Glut>();
        readonly float[] x = new float[N], y = new float[N], vx = new float[N], vy = new float[N], ax = new float[N], ay = new float[N], an = new float[N], ar = new float[N]; readonly byte[] st = new byte[N]; readonly int[] ft = new int[N];
        internal class Tendon { internal int i, on, cd, t0, wh, hit; internal Vector2 at, to; internal float a, w; internal bool solid; internal Held it; internal Rigidbody2D q; internal Vector2[] P, O; }
        internal class Held { internal Rigidbody2D o; internal LimbBehaviour l; internal PersonBehaviour who; internal PhysicalBehaviour ph; internal bool reel, part, ammo; internal int t0, gc, chew, cd, st, t; internal string kind; internal Vector2 to; internal float k; internal List<Collider2D> free = new List<Collider2D>(); }
        class Back { internal List<Collider2D> c; internal int at; }
        internal float mass = .8f; internal int tick; float acc, seed, sx, sy, lq = 1f, neck, mt, mw, aim, face = 1f, rad; int ch, roar, bite, mad, show, nT, grips, slam, fast, flail, hard, heal, plT; float plh = 34f; int slabs; bool dead; int dying; internal Rigidbody2D rb; CircleCollider2D shell; internal PhysicalBehaviour ph;
        readonly Tendon[] T = new Tendon[Most]; readonly List<Held> hs = new List<Held>(); readonly List<Back> back = new List<Back>(); Held cur; readonly Dictionary<LimbBehaviour, int> bites = new Dictionary<LimbBehaviour, int>(); readonly Dictionary<PersonBehaviour, int> eaten = new Dictionary<PersonBehaviour, int>();
        static readonly Collider2D[] near = new Collider2D[96]; static readonly RaycastHit2D[] ray = new RaycastHit2D[48];

        static float Rnd(float a, float b) { return Random.Range(a, b); }
        static float Hash(int i, int k) { unchecked { int n = i * 374761393 + k * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 4095) / 4095f; } }
        static bool Still(Collider2D c) { var r = c.attachedRigidbody; return !c.isTrigger && !SandWorld.Surface(c) && (r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll); }
        static bool Hits(Vector2 a, Vector2 b, out Vector2 at) { int n = Physics2D.LinecastNonAlloc(a, b, ray, SandWorld.SolidMask); float best = 1e9f; at = b; for (int i = 0; i < n; i++) if (Still(ray[i].collider) && ray[i].distance < best) { best = ray[i].distance; at = ray[i].point; } return best < 1e8f; }
        static bool Clear(Vector2 a, Vector2 b) { Vector2 z; return !Hits(a, b, out z); }
        static Vector2 G { get { return Physics2D.gravity / 60f; } }
        static Vector2 Mouse { get { return Global.main != null ? (Vector2)Global.main.MousePosition : Vector2.zero; } }
        static void Shake(float k, Vector2 at) { if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(k * .12f, at); }
        internal void Say(string s) { ModAPI.Notify(s); }
        internal float R { get { return (30f * Mathf.Sqrt(mass) + 5f) * U; } }
        internal Vector2 Pos { get { return rb.position; } }

        internal static void Dress(GameObject go)
        {
            if (go.GetComponent<Glut>() != null) return; foreach (var c in go.GetComponents<Collider2D>()) { c.enabled = false; Object.Destroy(c); } var sr = go.GetComponent<SpriteRenderer>(); if (sr != null) sr.enabled = false; Blank.Clean(go); go.name = "Glut"; go.AddComponent<Glut>().Begin();
        }
        void Begin()
        {
            ph = GetComponent<PhysicalBehaviour>(); rb = GetComponent<Rigidbody2D>(); shell = gameObject.AddComponent<CircleCollider2D>(); shell.sharedMaterial = new PhysicsMaterial2D("glut") { friction = .8f, bounciness = 0f }; Fit();
            if (ph != null) { var p = ModAPI.FindPhysicalProperties("Human"); ph.Properties = p != null ? p : Quiet.Stone(); ph.SpawnSpawnParticles = false; ph.PlaySliderSound = false; ph.ResetColliderArray(); if (ph.ContextMenuOptions != null) { ph.ContextMenuOptions.Buttons.Add(new ContextMenuButton("glutBe", "Take control", "Be Glut", new UnityEngine.Events.UnityAction[] { () => GlutPilot.Take(this) })); ph.ContextMenuOptions.Buttons.Add(new ContextMenuButton("glutPowers", "Glut powers", "What it can do, and what it has eaten", new UnityEngine.Events.UnityAction[] { () => PowerMenu.Toggle(this, 2) })); ph.ContextMenuOptions.Buttons.Add(new ContextMenuButton("glutWall", () => Wall ? "Stop climbing the back wall" : "Climb the back wall", "Whether it can hold on to the wall behind", new UnityEngine.Events.UnityAction[] { () => { Wall = !Wall; } })); ph.ContextMenuOptions.Buttons.Add(new ContextMenuButton("glutHunt", () => hunt ? "Stop hunting" : "Hunt", "Whether it goes after people by itself", new UnityEngine.Events.UnityAction[] { () => { hunt = !hunt; plan = null; } })); } }
            rb.useAutoMass = false; rb.mass = 2f; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; seed = Random.value * 90f; Vector2 q = transform.position; for (int i = 0; i < N; i++) { float a = i * 2.39996f, d = Mathf.Sqrt((i + .5f) / N); ax[i] = Mathf.Cos(a) * d; ay[i] = Mathf.Sin(a) * d; an[i] = a % Tau; ar[i] = d; x[i] = q.x + ax[i] * .25f; y[i] = q.y + ay[i] * .25f; st[i] = 3; }
            for (int i = 0; i < Most; i++) T[i] = new Tendon { i = i, at = q, cd = i * 2, a = i * 2.39996f }; hunt = Hunts; All.Add(this); GlutKeys.Ready(); SandWorld.Get(); Canvas();
        }
        void Fit() { float r = R * .8f; if (Mathf.Abs(r - rad) < 1.2f * U) return; rad = r; shell.radius = r / Mathf.Max(.01f, Mathf.Abs(transform.lossyScale.x)); if (rb != null) rb.mass = 1.4f + mass; }


        void Off(int i, float a, float b, int until) { st[i] = 1; vx[i] = a * U; vy[i] = b * U; ft[i] = until; }
        int Knock(Vector2 p, float r, float a, float b, int most) { int n = 0; for (int i = 0; i < N && n < most; i++) { if (st[i] != 3) continue; float dx = x[i] - p.x, dy = y[i] - p.y; if (dx * dx + dy * dy > r * r) continue; Off(i, a * Rnd(.2f, 1f) + Rnd(-2.6f, 2.6f), b * Rnd(.2f, 1f) + Rnd(0f, 3f), tick + (int)Rnd(30f, 80f)); n++; } return n; }
        internal void Hurt(float d, Vector2 p, Vector2 v, bool burn = false)
        {
            if (dead || d < .3f) return; if (slabs > 0 && d > 2f && !burn) { plh -= d; plT = tick; if (plh <= 0f) { slabs--; plh = 34f; Shake(3f, p); Chips(p, new Color32(125, 119, 109, 255), 9); } return; }
            if (hard > tick) d *= .12f; Knock(p, (8f + d * .7f) * U, v.x, v.y, 90); mass -= d * .0032f * (burn ? 2f : 1f); mad = tick + 200; lost += d; threat = p - v * 3f * U; Chips(p, new Color32(110, 14, 10, 255), 3); if (mass < .26f) Die();
        }
        void Die()
        {
            if (dead) return; dead = true; dying = tick + 90; foreach (var h in hs.ToArray()) Let(h); for (int i = 0; i < N; i++) if (st[i] != 0) Off(i, Rnd(-6f, 6f), Rnd(0f, 8f), tick + 400); Shake(14f, Pos); Say("It comes apart"); shell.enabled = false; rb.simulated = false; ph.Selectable = false;
        }
        void Chips(Vector2 p, Color32 c, int n) { for (int i = 0; i < n; i++) bits.Add(new Bit { p = p + Random.insideUnitCircle * .08f, v = new Vector2(Rnd(-5f, 5f), Rnd(0f, 6f)) * U, c = c, t = tick + (int)Rnd(24f, 50f) }); }
        struct Bit { internal Vector2 p, v; internal Color32 c; internal int t; } readonly List<Bit> bits = new List<Bit>();

        void Goo1()
        {
            Vector2 p = Pos; int act = Mathf.Min(N, (int)(N * Mathf.Min(1f, .35f + mass / 2.4f))); float g0; bool low = Pitch.Floor(p, out g0) && p.y - g0 < R + 26f * U; Vector2 v = rb.velocity / V; sx += (v.x - sx) * .12f; sy += (v.y - sy) * .12f; lq += ((low ? 1f : 0f) - lq) * .1f; if (tick % 4 == 0 || flo == null) Ground(p);
            float sp0 = Mathf.Sqrt(sx * sx + sy * sy), r0 = R / U, va = Mathf.Atan2(sy, sx), s1 = Mathf.Min(.16f, sp0 * .014f), cv = Mathf.Cos(va), sv = Mathf.Sin(va), ca = Mathf.Cos(aim), sa = Mathf.Sin(aim);
            for (int i = 0; i < N; i++)
            {
                if (st[i] == 1) { vy[i] -= .42f * U; x[i] += vx[i]; y[i] += vy[i]; float t = Under(x[i]); if (y[i] <= t && y[i] > t - 1f) { y[i] = t; vy[i] = 0f; vx[i] *= .7f; if (ft[i] < tick) { float dx = p.x - x[i]; vx[i] = Mathf.Clamp(vx[i] + Mathf.Sign(dx) * 1.3f * U, -9f * U, 9f * U); if (Mathf.Abs(dx) < 40f * U) st[i] = 3; } } if (!dead && ft[i] < tick - 120) st[i] = 3; continue; }
                if (dead) continue; if (i >= act) { st[i] = 0; continue; } if (st[i] == 0) { st[i] = 3; x[i] = p.x + Rnd(-.06f, .06f); y[i] = p.y + Rnd(-.06f, .06f); }
                float a = an[i], q = ar[i] * (1f + .035f * Mathf.Sin(tick * (plan == "strike" ? .2f : .055f))), lob = 1f + .06f * Mathf.Sin(a * 3f + tick * .021f + seed) + .045f * Mathf.Sin(a * 5f - tick * .034f + seed * 2f) + .03f * Mathf.Sin(a * 2f + tick * .015f) + (Jaws ? 0f : mw * (.07f * Mathf.Sin(a * 4f + tick * .24f) + .05f * Mathf.Sin(a * 7f - tick * .31f))), r1 = r0 * q * lob, u = Mathf.Cos(a - va), w = Mathf.Sin(a - va), lun = Mathf.Cos(a - aim); lun = lun > 0f ? neck * lun * lun * lun * r0 * .4f : 0f; float drag = Hash(i, 4) - .1f;
                float X = p.x + ((cv * u * (1f + s1) - sv * w * (1f - s1 * .55f)) * r1 * (1f + lq * .09f) - sx * q * .5f * drag + ca * lun) * U, Y = p.y + ((sv * u * (1f + s1) + cv * w * (1f - s1 * .55f)) * r1 * (1f - lq * .1f) - sy * q * .5f * drag - lq * 3f + sa * lun) * U, gr = Under(X) + U; if (Y < gr && Y > gr - .6f) Y = gr + i % 5 * .8f * U; float e = .15f + .1f * Hash(i, 6);
                x[i] += (X - x[i]) * e + sx * U * .85f; y[i] += (Y - y[i]) * e + sy * U * .85f; if (float.IsNaN(x[i]) || float.IsNaN(y[i])) { x[i] = p.x; y[i] = p.y; }
            }
            for (int i = bits.Count - 1; i >= 0; i--) { var b = bits[i]; b.v.y -= .42f * U; b.p += b.v; if (b.t < tick) bits.RemoveAt(i); else bits[i] = b; }
        }
        float[] flo; float floX; const int FN = 41; void Ground(Vector2 p) { if (flo == null) flo = new float[FN]; floX = p.x - FN / 2 * .07f; for (int i = 0; i < FN; i++) { float g; flo[i] = Pitch.Floor(new Vector2(floX + i * .07f, p.y + .1f), out g, true) ? g : -9999f; } }
        float Under(float X) { if (flo == null) return -9999f; int i = Mathf.RoundToInt((X - floX) / .07f); return flo[Mathf.Clamp(i, 0, FN - 1)]; }


        internal static float Far = 1f; internal static bool Wall = true; internal static bool Hunts = true, Jaws;
        struct Way { internal Vector2 d; internal float v; }
        bool Inside { get { return Bunker.me != null; } }
        bool Anchor(float a0, float wide, float reach, bool air, out Vector2 at, out bool solid)
        {
            Vector2 p = Pos; float best = -9f; at = p; solid = false; for (int i = 0; i < 6; i++) { float a = a0 + Rnd(-wide, wide); Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), z; bool hit = Hits(p + u * (R * .3f), p + u * reach, out z); if (!hit) { if (!air) continue; z = p + u * (reach * Rnd(.45f, .95f)); } float l = (z - p).magnitude, v = (hit ? 1.1f : .3f) + Mathf.Cos(a - a0) * .8f - Mathf.Abs(l / reach - .62f) * .5f + Rnd(0f, .3f); if (v > best) { best = v; at = z; solid = hit; } } return best > -8f;
        }
        void Move(Way C)
        {
            Vector2 p = Pos; int n = nT = Mathf.Min(Most, 15 + (int)(mass * 7f)); float reach = (170f * U + R * 1.3f) * Far, ga = Mathf.Atan2(C.d.y, C.d.x); bool quick = fast > tick, mv = C.v > 0f, air = Wall && (Inside || led || ridden); int gr = 0; Vector2 pull = Vector2.zero;
            foreach (var t in T)
            {
                if (t.i >= n) { t.on = 0; t.it = null; t.P = null; continue; } if (t.it != null) continue; Vector2 d = t.at - p; float L = Mathf.Max(.001f, d.magnitude);
                if (t.on == 1) { float al = mv ? Vector2.Dot(d, C.d) / L : 0f; if (L > reach + 30f * U || mv && al < -.25f && Random.value < (quick ? .3f : .14f) || !mv && Random.value < .0025f) { t.on = 0; t.cd = tick + (int)Rnd(1f, quick ? 4f : 9f); } else { gr++; if (mv && al > 0f) pull += d / L * al; } }
                if (t.on == 0 && t.cd < tick) { Vector2 q; bool s; if (Anchor(mv ? ga : t.a + Mathf.Sin(tick * .01f + t.i) * .4f, mv ? 1.25f : .6f, reach, air, out q, out s)) { t.to = q; t.solid = s; t.on = 2; t.t0 = tick; } else t.cd = tick + 12; }
                if (t.on == 2) { t.at += (t.to - t.at) * (quick ? .5f : .3f); if ((t.to - t.at).magnitude < 6f * U) { t.on = 1; t.at = t.to; t.hit = tick; } else if (tick - t.t0 > 30) t.on = 0; }
                else if (t.on == 0) { float a = t.a + tick * .02f * (t.i % 2 == 1 ? 1f : -1f); t.at += (p + new Vector2(Mathf.Cos(a) * R * 1.6f, Mathf.Sin(a) * R * 1.4f - 10f * U) - t.at) * .16f; }
            }
            grips = gr; if (Dragged) return; Vector2 v = rb.velocity / V; float sup = Mathf.Min(1f, gr / 3f); if (gr > 0) { float k = Mathf.Max(3, gr), pw = C.v * (quick ? 2.1f : 1f); Vector2 f = mv ? (pull / k * .2f + C.d * .05f) * pw * sup : Vector2.zero; v = v * .9f + f; if (!mv) { v *= .9f; v.y += Mathf.Sin(tick * .05f + seed) * .012f; } float mx = pw * 1.25f + 1f; if (v.magnitude > mx && lunge < tick) v = v.normalized * mx; rb.velocity = v * V - G * (rb.gravityScale * sup); } rb.angularVelocity *= .85f;
        }
        int lunge;
        internal bool Dragged { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; return c != null && c.CurrentTool != null && c.CurrentTool.ActiveSingleSelected == ph && Input.GetMouseButton(0); } }
        static Rigidbody2D InHand { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; var q = c != null && c.CurrentTool != null && Input.GetMouseButton(0) ? c.CurrentTool.ActiveSingleSelected : null; return q != null ? q.rigidbody : null; } }


        internal int Arms1 { get { return Mathf.Min(9, 2 + (int)(mass * 2.3f)); } } int Hands { get { int n = 0; foreach (var h in hs) if (!h.part) n++; return n; } } int Parts2 { get { return hs.Count - Hands; } }
        bool CanEat(Rigidbody2D o) { if (o == null || o == rb || !o.simulated || o.bodyType != RigidbodyType2D.Dynamic || o.constraints == RigidbodyConstraints2D.FreezeAll || o.mass < .015f || o.mass > 9f + mass * 9f) return false; var q = o.GetComponent<PhysicalBehaviour>(); return q != null && !q.isDisintegrated && o.GetComponent<Glut>() == null && o.GetComponent<PitchTip>() == null && o.GetComponent<PitchBlade>() == null; }
        Held Has(Rigidbody2D o, PersonBehaviour w) { foreach (var h in hs) if (h.o == o || w != null && h.who == w) return h; return null; }
        Held Take(Rigidbody2D o, bool reel) 
        {
            if (!CanEat(o)) return null; var l = o.GetComponent<LimbBehaviour>(); var w = l != null ? l.Person : null; var old = Has(o, w); if (old != null) { if (reel && !old.part) old.reel = true; return old; } if (Hands >= Arms1) return null;
            var h = new Held { o = o, l = l, who = w, ph = o.GetComponent<PhysicalBehaviour>(), reel = reel, t0 = tick, k = Rnd(0f, 6.28f) }; hs.Add(h); Pass(h); return h;
        }
        void Pass(Held h) { if (h.who != null) { foreach (var q in h.who.Limbs) if (q != null) foreach (var c in q.GetComponents<Collider2D>()) h.free.Add(c); } else foreach (var c in h.o.GetComponents<Collider2D>()) h.free.Add(c); foreach (var c in h.free) Physics2D.IgnoreCollision(c, shell, true); }
        void Let(Held h, Vector2? v = null)
        {
            hs.Remove(h); if (cur == h) cur = null; back.Add(new Back { c = h.free, at = tick + 40 }); foreach (var t in T) if (t.it == h) { t.it = null; t.on = 0; t.cd = tick + 5; } if (v == null || h.o == null) return; if (h.who != null) { foreach (var q in h.who.Limbs) if (q != null && q.PhysicalBehaviour.rigidbody.simulated && ((Vector2)q.transform.position - h.o.position).magnitude < 2.4f) q.PhysicalBehaviour.rigidbody.velocity = v.Value; } else h.o.velocity = v.Value;
        }
        void Carry(Vector2? hold)
        {
            Vector2 p = Pos; var mine = InHand; foreach (var h in hs.ToArray()) if (h.o == null || h.ph == null || !h.o.simulated && h.who == null || h.who != null && !Alive1(h) || (h.o.position - p).magnitude > 680f * U || mine != null && (mine == h.o || h.who != null && mine.GetComponent<LimbBehaviour>() != null && mine.GetComponent<LimbBehaviour>().Person == h.who)) Let(h);
            for (int i = back.Count - 1; i >= 0; i--) if (back[i].at < tick) { foreach (var c in back[i].c) { bool still = false; foreach (var h in hs) if (h.free.Contains(c)) still = true; if (c != null && !still) Physics2D.IgnoreCollision(c, shell, false); } back.RemoveAt(i); }
            int L9 = Hands, ix = -1; bool rl = false; int feet = 0; for (int i = 0; i < nT; i++) if (T[i].it == null) feet++;
            foreach (var h in hs.ToArray())
            {
                if (!hs.Contains(h)) continue; if (!h.part) ix++; var o = h.o; Vector2 at = o.position; int want = h.part ? 1 : h.who != null || o.mass > 2f ? 3 : 2, have = 0, on = 0; foreach (var t in T) if (t.it == h) have++;
                if (have < want && feet > 5 && h.gc <= tick) { Tendon b = null; float bd = 1e9f; for (int i = 0; i < nT; i++) { var t = T[i]; if (t.it != null) continue; float d = (t.at - at).magnitude + (t.on == 1 ? 9f : 0f); if (d < bd) { bd = d; b = t; } } if (b != null) { b.it = h; b.on = 0; b.q = o; if (h.who != null && have > 0) { var q = h.who.Limbs[Random.Range(0, h.who.Limbs.Length)]; if (q != null && q.PhysicalBehaviour.rigidbody.simulated && !q.PhysicalBehaviour.isDisintegrated) b.q = q.PhysicalBehaviour.rigidbody; } h.gc = tick + 3; feet--; } }
                foreach (var t in T) if (t.it == h) { if (t.q == null || !t.q.simulated || (t.q.position - at).magnitude > 2.2f) t.q = o; Vector2 g = h.part ? (Vector2)o.transform.TransformPoint(Grip1(h)) : t.q.position, d = g - t.at; float l = d.magnitude; if (t.on != 1) { t.at += d / Mathf.Max(.001f, l) * Mathf.Min(l, 46f * U); if (l < 20f * U) { t.on = 1; t.hit = tick; if (h.who != null) h.who.AddPain(.1f); } } else t.at = g; if (t.on == 1) on++; } if (on == 0 || h.part) continue;
                float len = Mathf.Max(.001f, (at - p).magnitude), m = h.who != null ? 5f : o.mass * 2f, k = Mathf.Clamp(on / (float)want, .3f, 1f) * Mathf.Min(1f, (9f + mass * 9f) / Mathf.Max(6f, m)); bool reel = h.reel && !rl; if (h.reel) rl = true; Vector2 X; bool c1 = cur == h && hold.HasValue;
                if (c1 && !reel) { X = p + Vector2.ClampMagnitude(hold.Value - p, 330f * U + R); } else if (reel) { X = p + new Vector2(Mathf.Cos(aim), Mathf.Sin(aim)) * R * .7f; aim += Wrap(Mathf.Atan2(at.y - p.y, at.x - p.x) - aim) * .2f; }
                else if (flail > tick) { float a = tick * .3f + ix / (float)L9 * Tau; X = p + new Vector2(Mathf.Cos(a) * (R + 150f * U), Mathf.Sin(a) * (R + 130f * U)); } else { float a = -Mathf.PI * .5f + (ix - (L9 - 1) * .5f) * Mathf.Min(.85f, 3.6f / L9); X = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (R + 86f * U); X.y = Mathf.Max(X.y, Under(X.x) + 34f * U); }
                Vector2 e = X - at; float q1 = Mathf.Max(.001f, e.magnitude), v = Mathf.Min(reel ? 15f : flail > tick ? 26f : c1 ? 24f : 12f, q1 / U * .17f) * k; Vector2 goal = e / q1 * v * V;
                if (h.who != null) { foreach (var z in h.who.Limbs) if (z != null && z.PhysicalBehaviour.rigidbody.simulated && ((Vector2)z.transform.position - at).magnitude < 2.4f) { var r = z.PhysicalBehaviour.rigidbody; float f = (r == o ? .3f : .09f) * (.5f + k * .5f); r.velocity = Vector2.Lerp(r.velocity, goal, f) - G * (r.gravityScale * .8f); } h.who.Consciousness = Mathf.Max(h.who.Consciousness, .3f); } else o.velocity = Vector2.Lerp(o.velocity, goal, .3f * (.5f + k * .5f)) - G * (o.gravityScale * Mathf.Min(1f, k * 1.1f));
                if (flail > tick && !reel && tick % 4 == 0) { int n = Physics2D.OverlapCircleNonAlloc(at, 22f * U, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; var l2 = near[i].GetComponent<LimbBehaviour>(); if (l2 == null || r == rb || Has(r, l2.Person) != null) continue; Beast.Ouch(l2, 9f, at, false); r.velocity += e / q1 * 7f; if (h.l != null) Beast.Ouch(h.l, 6f, at, false); } }
                if (reel) { mt = Mathf.Max(mt, Mathf.Clamp01(1.6f - len / (R + 130f * U))); if (len < R + 34f * U && bite <= tick) { bite = tick + (h.who != null ? Mathf.Max(5, 9 - (int)(mass * 1.4f)) : 11); Gobble(h); } }
            }
        }
        static float Wrap(float a) { return Mathf.DeltaAngle(0f, a * Mathf.Rad2Deg) * Mathf.Deg2Rad; }
        bool Alive1(Held h) { if (h.l != null && !h.l.PhysicalBehaviour.isDisintegrated && h.o.simulated) return true; return Next(h); }
        bool Next(Held h)
        {
            LimbBehaviour b = null; float bd = 1e9f; Vector2 p = Pos; if (h.who == null || h.who.Limbs == null) return false; foreach (var q in h.who.Limbs) { if (q == null || q.PhysicalBehaviour.isDisintegrated || !q.gameObject.activeSelf || !q.PhysicalBehaviour.rigidbody.simulated) continue; float d = ((Vector2)q.transform.position - p).magnitude + (Trunk(q) ? 1.2f : 0f) + Rnd(0f, .5f); if (d < bd && d < 4f) { bd = d; b = q; } } if (b == null) return false; h.l = b; h.o = b.PhysicalBehaviour.rigidbody; h.ph = b.PhysicalBehaviour; h.t0 = tick; foreach (var t in T) if (t.it == h) { t.q = h.o; t.on = 0; } return true;
        }
        static bool Trunk(LimbBehaviour l) { return l.gameObject.name.Contains("Body"); }


        void Eat(float v) { mass = Mathf.Min(3.4f, mass + v * (mass > 2.2f ? .5f : 1f)); }
        void Gobble(Held h)
        {
            Vector2 at = h.o.position, p = Pos; ch = tick + 9; neck = .35f; Shake(5f, p);
            if (h.who != null)
            {
                var l = h.l; var skin = l.GetComponent<PitchSkin>(); if (skin != null && skin.it != null) { var s = skin.it; s.Knock(at, 46f * U, Rnd(-6f, 6f), 3f, 120, 0f); s.mass -= .075f; Hurt(9f, at, Vector2.zero); if (s.mass < .34f) { Say("It is torn off him"); s.Leave((at - p).normalized * 3f + Vector2.up * 2f); Learn("hooks"); } return; }
                var silt = l.GetComponent<SiltLimb>(); int n; eaten.TryGetValue(h.who, out n); eaten[h.who] = ++n; if (silt != null) { for (int i = 0; i < 46; i++) { int k = Random.Range(0, silt.grid.have.Length); if (silt.grid.have[k]) silt.grid.Eject(k, (p - at).normalized * 1.4f + Random.insideUnitCircle, silt.body, 0f); } if (n == 3) Learn("sand"); if (n > 7) { Eat(.12f); Let(h); } return; }
                if (n == 3) Learn(l.SpeciesIdentity == "Android" ? "volt" : "spear"); int b; bites.TryGetValue(l, out b); bites[l] = ++b; bool body = Trunk(l); Chips(at, new Color32(140, 14, 10, 255), 7); h.who.AddPain(1f); Beast.Ouch(l, 22f, at + Random.insideUnitCircle * .08f, true); for (int i = 0; i < 2; i++) l.CirculationBehaviour.Cut(at + Random.insideUnitCircle * .08f, Random.insideUnitCircle); l.CirculationBehaviour.BleedingRate += 6f; Eat(.012f);
                if (!body && b == 1 && l.HasJoint) l.Slice(); else if (b >= (body ? 3 : 2)) { l.Crush(); bites.Remove(l); Eat(.03f); if (!Next(h)) { Eat(.05f); Let(h); } } return;
            }
            var loose = h.o.GetComponent<Pitch>(); if (loose != null) { loose.Hurt(26f, at, (at - p).normalized * 6f); Hurt(4f, at, Vector2.zero); Eat(.03f); if (loose.mass < .3f) Learn("hooks"); return; }
            bool meat = h.o.GetComponent<Leftover>() != null; string kind = meat ? null : Kind(h.ph); h.kind = kind; if ((kind == "gun" || kind == "blade" || kind == "club") && Parts2 < Mathf.Min(8, 2 + (int)(mass * 2.5f))) { h.part = true; h.reel = false; Eat(.02f); show = tick + 40; Say(kind == "gun" ? "It has swallowed the wrong end of a gun" : kind == "blade" ? "It has a blade on one arm now" : "It has something to swing"); Tell(); return; }
            h.chew++; Chips(at, meat ? new Color32(122, 29, 21, 255) : new Color32(120, 116, 108, 255), 8); if (h.chew < (h.o.mass > 1f ? 3 : 2)) return; Eat(meat ? .05f : .02f); var go = h.ph.gameObject; Let(h); if (!meat && kind != null) Learn(kind); Destroy(go);
        }
        static string Kind(PhysicalBehaviour q)
        {
            var go = q.gameObject; string n = go.name.ToLowerInvariant(), m = q.Properties != null ? q.Properties.name.ToLowerInvariant() : ""; if (go.GetComponent<FirearmBehaviour>() != null || go.GetComponent("MachineGunBehaviour") != null || go.GetComponent("ProjectileLauncherBehaviour") != null) return "gun";
            var s = go.GetComponent<SyringeBehaviour>(); if (s != null) { string id = s.GetLiquidID(); id = id != null ? id.ToUpperInvariant() : ""; return id.Contains("ADREN") || id.Contains("STRENGTH") ? "rage" : id.Contains("LIFE") || id.Contains("MEND") || id.Contains("REGEN") || id.Contains("PINK") ? "mender" : "acid"; }
            if (go.GetComponent("ExplosiveBehaviour") != null || n.Contains("grenade") || n.Contains("dynamite") || n.Contains("bomb") || n.Contains("mine") || n.Contains("c-4")) return "bomb"; if (go.GetComponent("GeneratorBehaviour") != null || go.GetComponent("TeslaCoilBehaviour") != null || n.Contains("battery") || n.Contains("generator") || n.Contains("tesla") || n.Contains("electr")) return "volt"; if (go.GetComponent("FlamethrowerBehaviour") != null || n.Contains("barrel") || n.Contains("fuel") || n.Contains("gas") || n.Contains("propane") || n.Contains("torch")) return "fire";
            if (q.Properties != null && q.Properties.Sharp || go.GetComponent<EnergySwordBehaviour>() != null) return "blade"; if (n.Contains("glass") || m.Contains("glass") || m.Contains("bottle")) return "glass"; if (n.Contains("acid")) return "acid"; if (m.Contains("concrete") || m.Contains("rock") || m.Contains("brick") || m.Contains("stone") || m.Contains("ceramic")) return "stone"; if (q.rigidbody.mass > 5f) return "heavy"; return q.rigidbody.mass > .2f ? "club" : null;
        }


        void FixedUpdate()
        {
            if (Clock.Halt) return;
            if (tex == null) return; acc = Mathf.Min(3f, acc + Time.fixedDeltaTime * 60f); while (acc >= 1f) { acc -= 1f; tick++; if (dead) { if (tick > dying) { Destroy(gameObject); return; } Goo1(); continue; } if (tick == 3) { ph.ResetColliderArray(); ph.BakeColliderGridPoints(); } Step(); }
        }
        void Step()
        {
            Vector2 p = Pos; Fit(); if (ph.OnFire && tick % 4 == 0) { if (lv.ContainsKey("fire")) ph.Extinguish(); else Hurt(3f, p + Random.insideUnitCircle * R, new Vector2(Rnd(-3f, 3f), 3f), true); if (dead) return; } if (mass < .8f) mass += .0004f; if (heal > tick) mass = Mathf.Min(1.8f, mass + .004f); if (lv.ContainsKey("mender") && mass < 1.2f) mass += .0006f;
            neck *= .93f; mt *= .94f; Held rl = null; foreach (var h in hs) if (h.reel) { rl = h; break; } float hun = rl != null ? (rl.o != null && (rl.o.position - p).magnitude < R + 120f * U ? 1f : .3f) : 0f, chew = ch > tick ? .15f + .5f * Mathf.Abs(Mathf.Sin((ch - tick) * .45f)) : 0f; mw += ((roar > tick ? 1f : chew > 0f ? chew : Mathf.Max(mt, hun)) - mw) * .22f;
            bool told = led || ridden || mineT > tick; Way C = Dragged ? new Way() : told ? Told() : hunt ? Mind() : new Way(); if (dead) return; if (!told && rl == null && C.v > 0f && plan != "strike") aim += Wrap(Mathf.Atan2(C.d.y, C.d.x) - aim) * .05f; face += ((Mathf.Cos(aim) >= 0f ? 1f : -1f) - face) * .1f;
            if (slam > tick) { C.v = 0f; if (rb.velocity.y < 1.2f) rb.velocity = new Vector2(rb.velocity.x * .98f, rb.velocity.y - 1.5f * V); float g; if (rb.velocity.y < -2.6f && Pitch.Floor(p, out g) && p.y - g < R + 16f * U) Land(new Vector2(p.x, g)); }
            Move(C); Carry(told ? Mouse : (Vector2?)null); if (dead) return; Parts1(); Things(); foreach (var t in T) if (t.i < nT) Line(t); Goo1();
        }
        void Land(Vector2 g)
        {
            slam = 0; foreach (var t in T) t.cd = tick + 6; Shake(26f, g); if (Bunker.me != null) Bunker.me.Bite(g, .32f + R * .4f, Vector2.up, 8); int n = Physics2D.OverlapCircleNonAlloc(g, 300f * U, near, SandWorld.SolidMask); var seen = new HashSet<Rigidbody2D>(); for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (r == null || r == rb || r.bodyType != RigidbodyType2D.Dynamic || !seen.Add(r)) continue; float d = (r.position - g).magnitude / U; r.velocity += new Vector2(Mathf.Sign(r.position.x - g.x) * 9f * (1f - d / 420f), 9f * (1f - d / 460f)) * V * .8f * Mathf.Min(1f, 2f / r.mass); var l = near[i].GetComponent<LimbBehaviour>(); if (l != null && d < 130f) { Beast.Ouch(l, 24f, l.transform.position, false); if (Random.value < .4f) l.BreakBone(); } }
        }
        void Line(Tendon t)
        {
            Vector2 p = Pos; const int K = 9; float a = Mathf.Atan2(t.at.y - p.y, t.at.x - p.x) + Mathf.Sin(t.i * 2.4f) * .5f; Vector2 b = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R * .45f; if (t.P == null || (t.P[K - 1] - t.at).magnitude > 260f * U) { t.P = new Vector2[K]; t.O = new Vector2[K]; for (int i = 0; i < K; i++) t.P[i] = t.O[i] = Vector2.Lerp(b, t.at, i / (K - 1f)); }
            float D = Mathf.Max(.001f, (t.at - b).magnitude); bool tight = t.on == 1; float L = t.on == 3 ? D * 1.06f : D * (tight ? 1.01f : 1.13f) + (t.on != 0 ? 0f : 14f * U), sg = L / (K - 1); t.w += ((tight ? 1f : 0f) - t.w) * .16f;
            for (int i = 1; i < K - 1; i++) { Vector2 v = (t.P[i] - t.O[i]) * .86f; v.y -= .24f * U; t.O[i] = t.P[i]; t.P[i] += Vector2.ClampMagnitude(v, 26f * U); } t.P[0] = b; t.P[K - 1] = t.at; for (int z = 0; z < 3; z++) for (int i = 1; i < K; i++) { Vector2 d = t.P[i] - t.P[i - 1]; float l = Mathf.Max(.0001f, d.magnitude); Vector2 e = d * ((l - sg) / l * .5f); if (i > 1) t.P[i - 1] += e; if (i < K - 1) t.P[i] -= e; }
        }
        void OnDestroy() { All.Remove(this); if (tex != null) Destroy(tex); if (pic != null) Destroy(pic); }

        void Shot(global::Shot s) { Hurt(6f + s.damage * .06f, s.point, -s.normal * 5f); }
        void Stabbed(Stabbing s) { Hurt(5f, s.point, Vector2.zero); }
        void OnFragmentHit(float q) { Hurt(8f + q * 2f, Pos + Random.insideUnitCircle * .2f, Random.insideUnitCircle * 9f); }
        void Use(ActivationPropagation a) { if (GlutPilot.me == null) GlutPilot.Take(this); }


        const int CN = 320; const float Px = ModAPI.PixelSize; readonly float[] f = new float[CN * CN]; readonly Color32[] px = new Color32[CN * CN]; Texture2D tex; SpriteRenderer sr; GameObject pic; int X0, X1, Y0, Y1, wx0, wx1 = -1, wy0, wy1 = -1; float ox, oy;
        static readonly Color32[] Ton = { new Color32(24, 4, 6, 255), new Color32(56, 9, 11, 255), new Color32(90, 17, 16, 255), new Color32(124, 31, 25, 255), new Color32(158, 56, 43, 255), new Color32(190, 98, 78, 255) };
        void Canvas()
        {
            pic = new GameObject("Glut flesh", typeof(SpriteRenderer), typeof(Optout)); tex = new Texture2D(CN, CN, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(px); tex.Apply(false, false); sr = pic.GetComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(tex, new Rect(0, 0, CN, CN), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); var own = GetComponent<SpriteRenderer>(); if (own != null) { sr.sortingLayerID = own.sortingLayerID; sr.sortingOrder = own.sortingOrder + 40; }
        }
        void Dot(int X, int Y, Color32 c) { if (X < 2 || Y < 2 || X > CN - 3 || Y > CN - 3) return; px[Y * CN + X] = c; if (X < X0) X0 = X; if (X > X1) X1 = X; if (Y < Y0) Y0 = Y; if (Y > Y1) Y1 = Y; }
        Vector3[] spine = new Vector3[200]; void Disc(Vector2 w, float r, Color32 c) { Disc1(w.x / Px - ox, w.y / Px - oy, r, c); }
        void Disc1(float cx, float cy, float r, Color32 c) { if (r < .8f) { Dot((int)(cx + .5f), (int)(cy + .5f), c); return; } int a = Mathf.CeilToInt(cx - r), b = Mathf.FloorToInt(cx + r), d = Mathf.CeilToInt(cy - r), e = Mathf.FloorToInt(cy + r); for (int Y = d; Y <= e; Y++) for (int X = a; X <= b; X++) if ((X - cx) * (X - cx) + (Y - cy) * (Y - cy) <= r * r) Dot(X, Y, c); }
        static readonly Color32 te0 = new Color32(29, 4, 5, 255), te1 = new Color32(84, 16, 12, 255), te2 = new Color32(126, 42, 32, 255), te3 = new Color32(161, 74, 57, 255), te4 = new Color32(214, 176, 146, 255);
        void DrawLine(Tendon t)
        {
            var P = t.P; if (P == null) return; float g = t.w, w0 = ((t.it != null ? 6f : 4.8f) + mass * 1.1f - g * 1.3f) * U / Px * .62f, w1 = ((t.it != null ? 2.4f : t.on == 3 ? 2.8f : 1.5f) + mass * .15f) * U / Px * .62f; int K = P.Length, n = 0; for (int i = 1; i < K; i++) n += 1 + (int)((P[i] - P[i - 1]).magnitude / Px * .95f); n = Mathf.Clamp(n, 8, 170); if (spine.Length < n + 1) spine = new Vector3[n + 40];
            for (int i = 0; i <= n; i++) { float s = i / (float)n * (K - 1); int k = Mathf.Min(K - 2, (int)s); float u = s - k; Vector2 A = P[Mathf.Max(0, k - 1)], B = P[k], C = P[k + 1], D = P[Mathf.Min(K - 1, k + 2)]; float a = u * u, b = a * u, c0 = .5f * (2f * u * 0f - u + 2f * a - b), c1 = .5f * (2f - 5f * a + 3f * b), c2 = .5f * (u + 4f * a - 3f * b), c3 = .5f * (b - a); spine[i] = new Vector3((A.x * c0 + B.x * c1 + C.x * c2 + D.x * c3) / Px - ox, (A.y * c0 + B.y * c1 + C.y * c2 + D.y * c3) / Px - oy, Mathf.Max(.5f, w0 * Mathf.Pow(1f - i / (float)n, 1.25f) + w1)); }
            for (int i = 0; i <= n; i++) Disc1(spine[i].x, spine[i].y, spine[i].z + .8f, te0); for (int i = 0; i <= n; i++) Disc1(spine[i].x, spine[i].y, spine[i].z, g > .5f ? te2 : te1);
            for (int i = 0; i <= n; i++) { float r = spine[i].z; if (r <= .7f && i % 3 == 0) continue; float tw = Mathf.Sin(i / (float)n * (K - 1) * 1.25f + t.i * 1.7f) * r * .4f; Disc1(spine[i].x - tw * .4f, spine[i].y + r * .35f + tw * .3f, r > 1.6f ? .9f : .5f, g > .6f && (i + t.i * 3) % 13 < 3 ? te4 : g > .5f ? te3 : te2); }
            if (t.on == 1 && (t.it == null || !t.it.part)) { Vector2 B = P[K - 1]; float a = Mathf.Atan2(B.y - P[K - 2].y, B.x - P[K - 2].x), e = Mathf.Min(1f, (tick - t.hit) / 8f); for (int i = 0; i < 5; i++) { float q = a + 1.57f * (i - 2) / 2f + (Hash(t.i, i) - .5f) * .5f, l = (5f + Hash(t.i, i + 9) * 8f) * e * U; Disc(B + new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * l * .5f, .5f, te1); Disc(B + new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * l, .5f, te0); } }
        }
        int drawn = -1; Vector2 drawnAt; SpriteRenderer edge1;
        void LateUpdate()
        {
            if (tex == null) return; Vector2 p = Pos, slip = (Vector2)transform.position - p; if (!dead) Shape1.Hug(this, sr, ref edge1); if (edge1 != null && edge1.enabled == ridden) edge1.enabled = !ridden; if (drawn == tick) { pic.transform.position = new Vector3((ox + CN * .5f - .5f) * Px + slip.x + p.x - drawnAt.x, (oy + CN * .5f - .5f) * Px + slip.y + p.y - drawnAt.y, 0f); return; } drawn = tick; drawnAt = p; ox = Mathf.Floor(p.x / Px) - CN / 2; oy = Mathf.Floor(p.y / Px) - CN / 2; pic.transform.position = new Vector3((ox + CN * .5f - .5f) * Px + slip.x, (oy + CN * .5f - .5f) * Px + slip.y, 0f);
            for (int Y = wy0; Y <= wy1; Y++) System.Array.Clear(px, Y * CN + wx0, wx1 - wx0 + 1); X0 = Y0 = CN; X1 = Y1 = -1; if (!dead) { foreach (var t in T) if (t.i < nT && t.it == null) DrawLine(t); Growths(); } Flesh1(p); if (!dead) { Slabs1(p); Maw1(p); foreach (var t in T) if (t.i < nT && t.it != null) DrawLine(t); Sparks(); }
            foreach (var b in bits) Dot((int)(b.p.x / Px - ox + .5f), (int)(b.p.y / Px - oy + .5f), b.c); wx0 = X0; wx1 = X1; wy0 = Y0; wy1 = Y1; if (X1 < X0) { wx0 = 0; wx1 = -1; wy0 = 0; wy1 = -1; } tex.SetPixels32(px); tex.Apply(false, false);
        }
        void Flesh1(Vector2 p)
        {
            int a0 = CN, a1 = -1, b0 = CN, b1 = -1; float rr = 10.5f * U / Px, q = 1f / (rr * rr); for (int i = 0; i < N; i++) { if (st[i] == 0) continue; float R1 = st[i] == 1 ? 1.6f : rr, q1 = st[i] == 1 ? 1f / 2.56f : q, cx = x[i] / Px - ox, cy = y[i] / Px - oy; int a = Mathf.Max(3, Mathf.CeilToInt(cx - R1)), b = Mathf.Min(CN - 4, Mathf.FloorToInt(cx + R1)), c = Mathf.Max(3, Mathf.CeilToInt(cy - R1)), d = Mathf.Min(CN - 4, Mathf.FloorToInt(cy + R1)); if (a > b || c > d) continue; if (a < a0) a0 = a; if (b > a1) a1 = b; if (c < b0) b0 = c; if (d > b1) b1 = d; for (int Y = c; Y <= d; Y++) for (int X = a, j = Y * CN + a; X <= b; X++, j++) { float u = X - cx, v = Y - cy, g = 1f - (u * u + v * v) * q1; if (g > 0f) f[j] += g * g; } }
            if (!dead)
            {
                float mx = 0f, my = 0f; int c0 = 0; for (int i = 0; i < N; i++) if (st[i] == 3) { mx += x[i]; my += y[i]; c0++; }
                if (c0 > 0)
                {
                    mid = new Vector2(mx / c0, my / c0); float cx = mid.x / Px - ox, cy = mid.y / Px - oy, rc = R / Px, sp = Mathf.Sqrt(sx * sx + sy * sy), s1 = Mathf.Min(.16f, sp * .014f), cv = sp > .01f ? sx / sp : 1f, sv = sp > .01f ? sy / sp : 0f; int a = Mathf.Max(3, (int)(cx - rc * 1.4f)), b = Mathf.Min(CN - 4, (int)(cx + rc * 1.4f)), c = Mathf.Max(3, (int)(cy - rc * 1.4f)), d = Mathf.Min(CN - 4, (int)(cy + rc * 1.4f));
                    if (a <= b && c <= d) { a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, b); b0 = Mathf.Min(b0, c); b1 = Mathf.Max(b1, d); for (int X = a; X <= b; X++) { float low = (Under((X + ox) * Px) / Px) - oy; for (int Y = c; Y <= d; Y++) { if (Y < low) continue; float u = X - cx, v = Y - cy, e = (u * cv + v * sv) / (1f + s1), w = (v * cv - u * sv) / (1f - s1 * .55f), an1 = Mathf.Atan2(v, u), r1 = rc * (1f + .05f * Mathf.Sin(an1 * 3f + tick * .021f + seed) + .035f * Mathf.Sin(an1 * 5f - tick * .034f)), g = 1f - (e * e + w * w) / (r1 * r1); if (g > 0f) f[Y * CN + X] += .35f + 2.6f * g; } } }
                }
            }
            if (a1 < a0) return; float k = Px / U; bool hd = hard > tick, sh = show > tick; int many = 0; foreach (var w in tr) many += Mathf.Min(5, 1 + lv[w]);
            for (int Y = b0; Y <= b1; Y++) for (int X = a0, j = Y * CN + a0; X <= a1; X++, j++)
                {
                    float v = f[j]; if (v <= .4f) continue; float gx = f[j + 1] - f[j - 1] + f[j + 2] - f[j - 2], gy = f[j + CN] - f[j - CN] + f[j + CN * 2] - f[j - CN * 2], n = Mathf.Sqrt(gx * gx + gy * gy) + 1e-6f, h = Mathf.Min(1f, (v - .4f) / 2.6f), l = (gx * .5f - gy * .86f) / n * Mathf.Min(1f, n * .8f) * (1f - h * .55f), u1 = (X + ox) * k - p.x / U, v1 = (Y + oy) * k - p.y / U;
                    float A = 1.3f * Mathf.Sin(u1 * .037f + seed) + 1.1f * Mathf.Cos(v1 * .043f - seed * 2f) + .3f * Mathf.Sin(tick * .012f), s = u1 * Mathf.Cos(A) + v1 * Mathf.Sin(A) + 2.6f * Mathf.Sin(u1 * .06f + v1 * .05f + seed), fb = Mathf.Sin(s * .55f), t = 2.1f + l * 2.6f + fb * .85f - (1f - h) * .35f; if (fb < -.86f) t -= .8f; Color32 c;
                    if (v < .52f) c = Ton[0]; else
                    {
                        c = Ton[Mathf.Clamp(Mathf.RoundToInt(t), 0, 5)]; float vn = Mathf.Sin(u1 * .12f + Mathf.Sin(v1 * .09f + seed) * 2.6f) + Mathf.Sin(v1 * .13f - Mathf.Sin(u1 * .07f - seed) * 2.2f); if (vn > 1.8f) c = t > 2.4f ? new Color32(122, 34, 64, 255) : new Color32(62, 14, 40, 255); else if (vn < -1.88f && t > 1.4f) c = t > 2.6f ? new Color32(240, 206, 160, 255) : new Color32(190, 140, 100, 255);
                        if (many > 0) { int cx = Mathf.FloorToInt((u1 + 3f * Mathf.Sin(v1 * .2f)) / 11f), cy = Mathf.FloorToInt((v1 + 3f * Mathf.Sin(u1 * .17f)) / 11f), hh = (int)(Hash(cx + 200, cy + (int)seed) * 46f); if (hh < many) { foreach (var w in tr) { hh -= Mathf.Min(5, 1 + lv[w]); if (hh < 0) { var z = Kinds[w]; c = Color32.Lerp(z.lo, z.hi, Mathf.Clamp01((t - .4f) / 3.6f)); break; } } } }
                        if (hd) { byte e = (byte)(60f + Mathf.Clamp01((t - .2f) / 4f) * 180f); c = new Color32(e, e, (byte)Mathf.Min(255, e + 6), 255); } if (l > .62f && h < .7f && fb > .1f) c = new Color32(232, 176, 156, 255); if (sh) c = new Color32((byte)Mathf.Min(255, c.r + 40), (byte)Mathf.Min(255, c.g + 26), (byte)Mathf.Min(255, c.b + 20), 255);
                    }
                    Dot(X, Y, c);
                }
            for (int Y = b0; Y <= b1; Y++) System.Array.Clear(f, Y * CN + a0, a1 - a0 + 1);
        }
        void Growths() { Vector2 p = Pos; for (int n = 0; n < tr.Count; n++) { var z = Kinds[tr[n]]; for (int i = 0; i < Mathf.Min(6, 1 + lv[tr[n]]); i++) { float a = n * .78f + i * 2.09f + seed + Mathf.Sin(tick * .02f + i) * .06f, l = R * (.8f + .08f * Mathf.Sin(tick * .021f + a * 3f)), s = (9f + Hash(n, i) * 9f) * Mathf.Sqrt(R / (30f * U)) * U; Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .92f); for (int q = 0; q < 6; q++) { float t = q / 5f; Disc(p + u * (l + s * t * 1.5f), Mathf.Max(.5f, (1f - t) * s / Px * .55f), t > .45f ? z.hi : z.lo); } } } }
        void Slabs1(Vector2 p) { for (int i = 0; i < slabs; i++) { float a = i * 2.39996f + seed, l = R * (.62f + .3f * Hash(i, 4)), s = (9f + Hash(i, 5) * 6f) * Mathf.Sqrt(R / (28f * U)) * U / Px * .62f; Vector2 q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .9f) * l + new Vector2(sx, sy) * U * .4f, w = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * s * .7f * Px; for (int z = -1; z < 2; z++) Disc(q + w * z, s + .9f, te0); for (int z = -1; z < 2; z++) { Disc(q + w * z, s, new Color32(76, 72, 66, 255)); Disc(q + w * z + new Vector2(-.4f, .9f) * Px, s * .65f, new Color32((byte)(130 + z * 10), (byte)(124 + z * 10), (byte)(114 + z * 10), 255)); } } }
        Vector2 mid; void Maw1(Vector2 p)
        {
            p = mid;
            float r = R / Px, m = Mathf.Clamp01(mw), ca = Mathf.Cos(aim), sa = Mathf.Sin(aim), nq = Mathf.Max(0f, neck); float cx = p.x / Px - ox + ca * r * (.42f + .62f * nq) + sx * .6f * U / Px, cy = p.y / Px - oy + sa * r * (.36f + .62f * nq) + sy * .6f * U / Px - 1f, w = r * (.62f + m * .1f), h = r * (.09f + m * .52f), s = ca >= 0f ? 1f : -1f, tilt = (s > 0f ? aim : aim > 0f ? aim - Mathf.PI : aim + Mathf.PI) * .8f; tilt = Wrap(tilt); float ct = Mathf.Cos(tilt), st1 = Mathf.Sin(tilt), W = w * 1.15f + 2f, tl = r * (.12f + m * .17f); int nn = 9;
            if (Jaws) for (int Y = (int)(cy - W); Y <= cy + W; Y++) for (int X = (int)(cx - W); X <= cx + W; X++)
                {
                    float dx = X - cx, dy = Y - cy, a = dx * ct + dy * st1, b = -dx * st1 + dy * ct, lipW = w * 1.14f, lipH = h + r * .12f, o = a * a / (lipW * lipW) + b * b / (lipH * lipH); if (o > 1f) continue; float e = 1f - a * a / (w * w); if (e <= 0f || Mathf.Abs(b) > h * Mathf.Sqrt(e) + .3f) { Dot(X, Y, o > .84f ? new Color32(58, 7, 8, 255) : b > 0f ? new Color32(150, 60, 48, 255) : new Color32(110, 34, 27, 255)); continue; }
                    float edge = h * Mathf.Sqrt(e), deep = edge - Mathf.Abs(b), u = (a / w * .5f + .5f) * nn + (b > 0f ? 0f : .5f), fr = Mathf.Abs(u - Mathf.Floor(u) - .5f) * 2f; float L = tl * (.6f + .7f * Hash((int)Mathf.Floor(u) + (b > 0f ? 20 : 40), (int)seed)) * (.5f + e * .6f); if (deep < L * (1f - fr) + .2f) { Dot(X, Y, fr < .35f && deep < L * .6f ? new Color32(232, 218, 184, 255) : new Color32(170, 148, 104, 255)); continue; }
                    float tongue = b / h + .55f - .14f * Mathf.Sin(a * .5f + tick * .14f); Dot(X, Y, m > .2f && tongue < 0f && Mathf.Abs(a) < w * .7f ? new Color32(132, 38, 36, 255) : m > .2f && tongue < .16f && Mathf.Abs(a) < w * .7f ? new Color32(84, 18, 18, 255) : new Color32(16, 3, 4, 255));
                }
            Vector2 look = tg1 - p; for (int i = 0; i < 10; i++) { float q = seed + i * 1.7f, l = r * (.36f + .4f * Hash(i, 3)), ex = p.x / Px - ox + Mathf.Cos(q) * l * .95f , ey = p.y / Px - oy + Mathf.Sin(q) * l * .8f + r * .08f; if (Jaws && (ex - cx) * (ex - cx) + (ey - cy) * (ey - cy) < w * w * 1.15f) continue; bool shut = (tick + i * 67) % 230 < 7; int X = (int)(ex + .5f), Y = (int)(ey + .5f), big = Hash(i, 4) > .55f && r > 13f ? 2 : 1; for (int b = -1; b <= big; b++) for (int a = -1; a <= big; a++) Dot(X + a, Y + b, new Color32(18, 3, 4, 255)); if (shut) continue; for (int b = 0; b < big; b++) for (int a = 0; a < big; a++) Dot(X + a, Y + b, new Color32(196, 172, 128, 255)); if (big > 1) Dot(X + (look.x > 0f ? 1 : 0), Y + (look.y > 0f ? 1 : 0), new Color32(11, 3, 3, 255)); else if ((tick / 40 + i) % 5 == 0) Dot(X, Y, new Color32(240, 226, 190, 255)); }
        }
    }

    public static class Blank
    {
        internal static void Clean(GameObject go)
        {
            var r = go.GetComponent<SpriteRenderer>(); if (r != null) { const int n = 24; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var q = new Color32[n * n]; for (int i = 0; i < q.Length; i++) { float x = i % n - 11.5f, y = i / n - 11.5f; if (x * x + y * y < 100f) q[i] = new Color32(20, 6, 7, 255); } t.SetPixels32(q); t.Apply(false, false); r.sprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect); }
            var p = go.GetComponent<PhysicalBehaviour>(); if (p != null) { p.SpawnSpawnParticles = false; p.OverrideImpactSounds = new AudioClip[0]; p.OverrideShotSounds = new AudioClip[0]; p.PlaySliderSound = false; }
        }
    }
}
