
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SiltMod
{
    public class Stage : MonoBehaviour
    {
        const float U = .0109f, K = 1.11f; const int Parts = 10; static readonly string[] Key1 = { "body", "head", "a1", "a2", "b1", "b2", "l1", "l2", "r1", "r2", "x", "y" };
        static readonly Dictionary<string, string> Poses = new Dictionary<string, string>
        {
            { "REST", "body=.03 head=0 a1=-.3 a2=-.62 b1=.16 b2=-.14 l1=-.15 l2=.1 r1=.07 r2=.13" }, { "FIST", "body=.3 head=-.1 b1=-1.45 b2=-1.55 a1=.7 a2=-.5 l1=-.55 l2=.05 r1=.55 r2=.75" }, { "WIND", "body=-.22 head=.1 b1=1.15 b2=-.55 a1=-1.1 a2=-1.4 l1=-.25 l2=.2 r1=.3 r2=.5" }, { "POINT", "body=.02 b1=-1.55 b2=-1.6 a1=.1 a2=-.2" }, { "SKY", "body=-.12 head=-.3 b1=-2.85 b2=-3 a1=.3 a2=.1" }, { "OPEN", "body=-.1 head=-.2 a1=-2 a2=-2.4 b1=-1.7 b2=-2.1" },
            { "REEL", "body=-.38 head=-.5 a1=-1.1 a2=-1.5 b1=-.9 b2=-1.3 l1=-.3 l2=.2 r1=.1 r2=.5" }, { "LIMP", "body=.12 head=.5 a1=.05 a2=-.1 b1=-.05 b2=-.15 l1=.05 l2=.35 r1=-.05 r2=.3" }, { "ARCH", "body=-.3 head=-.7 a1=.5 a2=.2 b1=.6 b2=.3 l1=.1 l2=.35 r1=-.05 r2=.25" }, { "KNEEL", "body=.3 head=.45 l1=-1.3 l2=.35 r1=.1 r2=1.6" }, { "LIE", "body=-1.5 head=-1.5 a1=-1.9 a2=-2.1 b1=-1.2 b2=-1.4 l1=-1.5 l2=-1.45 r1=-1.62 r2=-1.5 y=88" },
        };
        internal static void Name(string n, string s) { Poses[n] = s; }
        class Mark { internal int t; internal float[] p; internal bool snap, leap; }
        class Beat { internal int t; internal System.Action<int> go; internal int i; }
        class Edge { internal LimbBehaviour a, b; internal Vector2 pa, pb; }
        class Body { internal PersonBehaviour q; internal readonly List<Mark> keys = new List<Mark>(); internal readonly Dictionary<LimbBehaviour, List<KeyValuePair<LimbBehaviour, Edge>>> tree = new Dictionary<LimbBehaviour, List<KeyValuePair<LimbBehaviour, Edge>>>(); internal LimbBehaviour root; internal float f, tall, x0, sink; internal readonly float[] now = new float[12]; internal readonly Dictionary<Rigidbody2D, RigidbodyType2D> was = new Dictionary<Rigidbody2D, RigidbodyType2D>(); }
        internal Gifted d; internal PersonBehaviour t; internal float s, gap = 80f; internal int len = 178; internal System.Action end; internal System.Action<int> paint; Body A, B; readonly List<Beat> beats = new List<Beat>(); readonly List<int[]> runs = new List<int[]>(); float acc, tx, gy, walked, ft, pre, stop; float[] pace = { 0f, .7f }; int at = -1; bool over, going; readonly List<Collider2D[]> apart = new List<Collider2D[]>();
        internal int Tick { get { return at; } }

        internal static Stage Make(Gifted d, PersonBehaviour t, System.Action<Stage> script)
        {
            Statue.Release(t); var c = Pitch.Trunk(t); Vector2 f; if (!SiltBody.Floor(c.transform.position, out f)) { d.Say("There is nothing under them"); return null; } var go = new GameObject("Finisher", typeof(Optout)); var g = go.AddComponent<Stage>(); g.d = d; g.t = t; g.tx = c.transform.position.x; g.gy = f.y; g.s = g.tx >= d.Middle.x ? 1f : -1f; g.A = Read(d.who); g.B = Read(t); if (g.A == null || g.B == null) { Destroy(go); return null; } g.A.x0 = (d.Middle.x - g.tx) / (U * K); g.Add(g.A, "0 REST x=0 y=0"); g.Add(g.B, "0 REST x=0 y=0"); script(g); g.A.f = g.s; g.B.f = -g.s; g.Turn1(g.A); g.Turn1(g.B); Hold(g.A); Hold(g.B);
            foreach (var a in d.who.Limbs) foreach (var b in t.Limbs) if (a != null && b != null && a.Collider != null && b.Collider != null) { Physics2D.IgnoreCollision(a.Collider, b.Collider, true); g.apart.Add(new[] { a.Collider, b.Collider }); } g.pre = Mathf.Clamp((int)(Mathf.Abs(-g.s * g.gap - g.A.x0) / 9f), 0, 90); return g;
        }
        static Body Read(PersonBehaviour q)
        {
            var b = new Body { q = q, root = Pitch.Trunk(q) }; if (b.root == null) return null; foreach (var l in q.Limbs) if (l != null && !l.PhysicalBehaviour.isDisintegrated && l.gameObject.activeSelf) b.tree[l] = new List<KeyValuePair<LimbBehaviour, Edge>>();
            foreach (var l in q.Limbs) { if (l == null || l.Joint == null || l.Joint.connectedBody == null || !b.tree.ContainsKey(l)) continue; var u = l.Joint.connectedBody.GetComponent<LimbBehaviour>(); if (u == null || !b.tree.ContainsKey(u)) continue; var e = new Edge { a = l, b = u, pa = l.Joint.anchor, pb = l.Joint.connectedAnchor }; b.tree[l].Add(new KeyValuePair<LimbBehaviour, Edge>(u, e)); b.tree[u].Add(new KeyValuePair<LimbBehaviour, Edge>(l, e)); }
            var P = new Dictionary<LimbBehaviour, Vector3>(); b.f = 1f; Lay(b, Vector2.zero, new float[12], P); float lo = 0f; foreach (var k in P) lo = Mathf.Min(lo, k.Value.y - Thick(k.Key)); b.tall = Mathf.Max(.5f, -lo); return b;
        }
        static float Thick(LimbBehaviour l) { string n = l.gameObject.name; var sp = l.SkinMaterialHandler.renderer.sprite; float h = sp != null ? sp.rect.height / sp.pixelsPerUnit * .5f * Mathf.Abs(l.transform.lossyScale.y) : .1f; return n.Contains("Foot") ? h : .07f; }
        static int Angle(string n) { bool f = n.Contains("Front"); return n.Contains("Head") ? 1 : n.Contains("Body") ? 0 : n.Contains("UpperArm") ? f ? 4 : 2 : n.Contains("LowerArm") ? f ? 5 : 3 : n.Contains("UpperLeg") ? f ? 8 : 6 : f ? 9 : 7; }
        static Vector2 Spin(Vector2 v, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        static void Lay(Body b, Vector2 mid, float[] p, Dictionary<LimbBehaviour, Vector3> P)
        {
            P.Clear(); var todo = new Queue<LimbBehaviour>(); float ar = -p[0] * b.f; P[b.root] = new Vector3(mid.x, mid.y, ar); todo.Enqueue(b.root); while (todo.Count > 0) { var u = todo.Dequeue(); var at = P[u]; foreach (var k in b.tree[u]) { var l = k.Key; if (P.ContainsKey(l)) continue; float a = -p[Angle(l.gameObject.name)] * b.f; bool child = k.Value.a == l; Vector2 pu = child ? k.Value.pb : k.Value.pa, pl = child ? k.Value.pa : k.Value.pb; Vector2 su = u.transform.lossyScale, sl = l.transform.lossyScale; Vector2 j = new Vector2(at.x, at.y) + Spin(Vector2.Scale(pu, su), at.z), o = j - Spin(Vector2.Scale(pl, sl), a); P[l] = new Vector3(o.x, o.y, a); todo.Enqueue(l); } }
        }
        void Turn1(Body b) { var t = b.q.transform; if (t.localScale.x < 0f == b.f < 0f) return; Vector3 c = b.root.transform.position, z = t.localScale; z.x = -z.x; t.localScale = z; t.position += new Vector3((c - b.root.transform.position).x, 0f, 0f); foreach (var l in b.q.Limbs) if (l != null) l.gameObject.SendMessage("OnFlip", c, SendMessageOptions.DontRequireReceiver); b.q.gameObject.SendMessage("OnFlip", c, SendMessageOptions.DontRequireReceiver); }
        static void Hold(Body b) { foreach (var l in b.tree.Keys) { var r = l.PhysicalBehaviour.rigidbody; b.was[r] = r.bodyType; r.bodyType = RigidbodyType2D.Kinematic; r.velocity = Vector2.zero; r.angularVelocity = 0f; } }
        static void Let(Body b) { foreach (var k in b.was) if (k.Key != null) { k.Key.bodyType = RigidbodyType2D.Dynamic; k.Key.velocity = Vector2.zero; k.Key.angularVelocity = 0f; } b.was.Clear(); }


        static float Num(string v) { return float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture); }
        void Set(float[] p, string words) { foreach (var w in words.Split(' ')) { if (w.Length == 0 || w == "!" || w == "^") continue; int e = w.IndexOf('='); if (e < 0) { string q; if (Poses.TryGetValue(w, out q)) Set(p, q); continue; } string k = w.Substring(0, e), v = w.Substring(e + 1); int i = System.Array.IndexOf(Key1, k); if (i < 0) continue; if (k == "x" && v[0] == 'T') p[i] = v.Length > 1 ? Num(v.Substring(1)) * s : 0f; else p[i] = Num(v); } }
        void Add(Body b, string line) { int e = line.IndexOf(' '); string h = e < 0 ? line : line.Substring(0, e), rest = e < 0 ? "" : line.Substring(e + 1); var p = b.keys.Count > 0 ? (float[])b.keys[b.keys.Count - 1].p.Clone() : new float[12]; if (rest.Length > 0) Set(p, rest); b.keys.Add(new Mark { t = (int)Num(h), p = p, snap = rest.EndsWith("!"), leap = rest.EndsWith("^") }); }
        internal void Me(params string[] lines) { Add(A, "0 REST x=T-" + gap.ToString(CultureInfo.InvariantCulture)); A.keys.RemoveAt(0); foreach (var l in lines) Add(A, l); }
        internal void It(params string[] lines) { foreach (var l in lines) Add(B, l); }
        internal void When(int t, System.Action f) { beats.Add(new Beat { t = t, go = i => f() }); }
        internal void Every(int a, int b, int n, System.Action<int> f) { for (int k = a, i = 0; k <= b; k += n, i++) beats.Add(new Beat { t = k, go = f, i = i }); }
        internal void Pace(params float[] p) { pace = p; }
        internal void Freeze(int n) { stop = Mathf.Max(stop, n); }
        internal static float Speed(float[] p, float t) { if (t <= p[0]) return p[1]; for (int i = 2; i < p.Length; i += 2) if (t < p[i]) return Mathf.Lerp(p[i - 1], p[i + 1], (t - p[i - 2]) / Mathf.Max(.01f, p[i] - p[i - 2])); return p[p.Length - 1]; }
        internal void Run(int a, int b) { runs.Add(new[] { a, b }); }


        internal LimbBehaviour Part(bool me, string n) { foreach (var l in (me ? A : B).tree.Keys) if (l != null && l.gameObject.name == n && !l.PhysicalBehaviour.isDisintegrated) return l; return null; }
        internal LimbBehaviour Head { get { return Part(false, "Head"); } } internal LimbBehaviour Chest { get { return Part(false, "UpperBody"); } }
        internal Vector2 At(float x, float y) { return new Vector2(tx + x * s * U * K, gy + y * U * K); }
        internal Vector2 HeadAt { get { var h = Head; return h != null ? (Vector2)h.transform.position : ItAt; } } internal Vector2 ItAt { get { return B.root != null ? (Vector2)B.root.transform.position : At(0f, 110f); } } internal Vector2 HandAt(int a) { var h = d.hand[a]; return h != null ? Gifted.Tip(h) : d.Middle; }
        internal LimbBehaviour Any() { var L = new List<LimbBehaviour>(); foreach (var l in B.tree.Keys) if (l != null && !l.PhysicalBehaviour.isDisintegrated) L.Add(l); return L.Count > 0 ? L[Random.Range(0, L.Count)] : null; }
        internal IEnumerable<LimbBehaviour> Them { get { foreach (var l in new List<LimbBehaviour>(B.tree.Keys)) if (l != null && !l.PhysicalBehaviour.isDisintegrated) yield return l; } }
        internal void Hurt(LimbBehaviour l, float n, bool cut) { if (l == null) return; Vector2 p = (Vector2)l.transform.position + Random.insideUnitCircle * .08f; Gifted.Hurt(l, n, p, cut); }
        internal void Bang(float k) { Fx.Shake(k, ItAt); Foley.Play("boom", Mathf.Clamp(k / 14f, .5f, 1f)); Foley.Play("flesh", .9f, .9f); }
        internal void Kill() { foreach (var l in Them) if (l == Head || l == Chest) l.Damage(l.InitialHealth * 3f); }

        void Put(Body b, float[] p)
        {
            var P = new Dictionary<LimbBehaviour, Vector3>(); float bend = Mathf.Max(0f, p[7] - p[6] - .5f) * 13f, u = b.tall / 110f; Vector2 mid = new Vector2(tx + p[10] * U * K, gy + (110f - bend - p[11]) * u); Lay(b, mid, p, P); float lo = 1e9f; foreach (var k in P) if (k.Key != null) lo = Mathf.Min(lo, k.Value.y - Thick(k.Key)); float up = Mathf.Max(0f, gy - lo); if (p[11] >= 0f && p[11] < 30f && lo > gy) up = gy - lo;
            foreach (var k in P) { var l = k.Key; if (l == null || l.PhysicalBehaviour.isDisintegrated) continue; Vector2 q = new Vector2(k.Value.x, k.Value.y + up); float a = k.Value.z * Mathf.Rad2Deg; if (l.gameObject.name.Contains("Foot") && q.y - gy < .22f && Mathf.Abs(p[0]) < 1f) a = Mathf.LerpAngle(a, 0f, .8f); l.transform.position = new Vector3(q.x, q.y, l.transform.position.z); l.transform.rotation = Quaternion.Euler(0f, 0f, a); var r = l.PhysicalBehaviour.rigidbody; r.position = q; r.rotation = a; r.velocity = Vector2.zero; r.angularVelocity = 0f; }
        }
        static float Ease(float k) { return k < .5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f; }
        static void Stride(float ph, float e, float[] p, bool arms)
        {
            for (int i = 0; i < 2; i++) { float q = ph + i * Mathf.PI, t = -(.3f + .95f * Mathf.Sin(q)) * e, k = .18f + 1.75f * Mathf.Max(0f, Mathf.Cos(q)) * e; p[6 + i * 2] = t; p[7 + i * 2] = t + k; if (!arms) continue; float a = (-.05f + .95f * Mathf.Sin(q + Mathf.PI)) * e; p[2 + i * 2] = a; p[3 + i * 2] = a - 1.45f * e; } if (arms) { p[0] = .1f + .3f * e; p[1] = .04f + .1f * e; }
        }
        void Perform(Body b, bool me)
        {
            int i = 0; while (i < b.keys.Count - 1 && b.keys[i + 1].t <= ft) i++; var x = b.keys[i]; var y = i < b.keys.Count - 1 ? b.keys[i + 1] : x; float k = x == y ? 1f : Mathf.Clamp01((ft - x.t) / Mathf.Max(1f, y.t - x.t)); k = y.snap ? k * k * k : y.leap ? 1f - (1f - k) * (1f - k) * (1f - k) : Ease(k); for (int j = 0; j < 12; j++) b.now[j] = x.p[j] + (y.p[j] - x.p[j]) * k; b.now[0] += Mathf.Sin(ft * .09f) * .012f; if (!me && stop > 0) b.now[10] += ((int)stop % 2 == 0 ? 1f : -1f) * Mathf.Min(2.4f, stop * .3f); if (me) foreach (var r in runs) if (ft >= r[0] && ft < r[1]) Stride(ft * .62f, 1f, b.now, r[0] < 100); Put(b, b.now);
        }
        void Step()
        {
            if (at < 0) at = 44; at++; ft = at; Perform(B, false); Perform(A, true); foreach (var b in beats) if (b.t == at) b.go(b.i); if (paint != null) paint(at); if (at >= len) Finish(true);
        }
        void Near(float n)
        {
            pre -= n; float x = -s * gap; A.x0 = Mathf.MoveTowards(A.x0, x, 9f * n); walked += .3f * n; System.Array.Copy(A.keys[0].p, A.now, 12); Stride(walked, .8f, A.now, true); A.now[10] = A.x0; Put(A, A.now); System.Array.Copy(B.keys[0].p, B.now, 12); Put(B, B.now);
        }
        void FixedUpdate()
        {
            if (over) return; if (t == null || d == null || d.who == null || B.root == null || A.root == null || A.root.PhysicalBehaviour.isDisintegrated) { Finish(false); return; } if (Clock.On) return; if (!going) { going = true; SandWord.Say(d.Now(0), d.head != null ? d.head.transform : d.chest.transform, d.Like, .5f); } float n = Mathf.Min(4f, Time.fixedDeltaTime * 60f); if (pre > 0f) { Near(n * .75f); return; }
            if (stop > 0) { stop -= n; Perform(B, false); return; } acc += n * Speed(pace, at < 0 ? 44f : at + acc); while (acc >= 1f && !over && stop <= 0f) { acc -= 1f; Step(); } if (over || stop > 0 || at < 0) return; ft = at + Mathf.Min(acc, 1f); Perform(B, false); Perform(A, true);
        }
        void Finish(bool well) { if (over) return; over = true; Let(A); Let(B); if (well && end != null) end(); foreach (var q in apart) if (q[0] != null && q[1] != null) q[0].gameObject.AddComponent<Apart>().Begin(q[0], q[1]); apart.Clear(); if (d != null) d.act = null; Destroy(gameObject); }
        void OnDestroy() { if (over) return; over = true; if (A != null) Let(A); if (B != null) Let(B); foreach (var q in apart) if (q[0] != null && q[1] != null) Physics2D.IgnoreCollision(q[0], q[1], false); if (d != null) d.act = null; }
    }
    public class Apart : MonoBehaviour { Collider2D a, b; float t; internal void Begin(Collider2D x, Collider2D y) { a = x; b = y; } void FixedUpdate() { t += Time.fixedDeltaTime; if (a == null || b == null) { Destroy(this); return; } if (t > .4f && (t > 5f || !a.bounds.Intersects(b.bounds))) { Physics2D.IgnoreCollision(a, b, false); Destroy(this); } } }
}
