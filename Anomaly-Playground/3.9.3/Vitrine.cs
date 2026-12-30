
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Vitrine : Gifted
    {
        static readonly string[] Arm = { "Glass shards", "Glass storm", "Grow spike", "Punch" }, ArmN = { "A handful, thrown at the mouse. They stay in whatever they hit", "Hold. Glass circles him and cuts. Let go to throw it all", "Hold. Glass grows out of the nearest ground or wall to the mouse", "Hits toward the mouse" };
        static readonly string[][] N = { new[] { "Turn to glass", "Edge", "Bed of glass", "Shatterpoint" }, Arm, Arm, new[] { "Glass body", "Shard burst" }, new[] { "Glass spikes", "Kick" } };
        static readonly string[][] A = { new[] { "Whoever is in front of him, toward the mouse. One good hit breaks them", "Finisher. He has to be glass first, that is on his chest", "Finisher. A bed of spikes, and a throw", "Finisher. One finger is enough" }, ArmN, ArmN, new[] { "On or off. Bullets skip off him, up to a point", "Shards out of him in every direction" }, new[] { "A row of them out of the floor, toward the mouse", "Kicks toward the mouse" } };
        public override string Title { get { return "Vitrine"; } } public override string[][] Names { get { return N; } } public override string[][] Notes { get { return A; } }
        internal bool glass; Storm storm; GlassSpike spike; HandTool blade; static readonly Color Pale = new Color(.72f, .94f, .82f, 1f); internal override float Might { get { return glass ? 1.25f : 1f; } } internal override int Edge(int a) { return a == 0 && blade != null ? 1 : 0; }
        public override bool IsOn(int s, int k) { return s == 3 && k == 0 ? glass : (s == 1 || s == 2) && k == 1 && storm != null && GiftKeys.Busy(this, s); }
        internal override bool Wants(int s) { return s == 0 && pick[0] > 0; }
        protected override void Gone1() { if (storm != null) Destroy(storm.gameObject); if (blade != null) blade.Drop(); }
        internal override bool Press(int s, Vector2 m)
        {
            Vector2 p = Middle; if (s == 0) { var l = First(head.transform.position, m, 5f); if (l == null || l.Person == null) { Say("Nobody in front of him"); return false; } if (l.Person.GetComponent<SiltBody>() != null) { Say("Sand is halfway there already"); return false; } Fx.Line(head.transform.position, l.transform.position, Pale, .25f); Fx.Sound(3000f, 1700f, .5f, 0f, .3f); var g = l.Person.gameObject.GetComponent<Glazing>(); if (g == null) l.Person.gameObject.AddComponent<Glazing>().Begin(l); return false; }
            if (s == 3) { if (pick[3] == 0) { Glass(!glass); return false; } for (int i = 0; i < 20; i++) { float a = i / 20f * 6.2832f; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Dart.Throw(this, p + d * .35f, d * 19f); } Fx.Sound(2600f, 500f, .4f, .4f, .45f); Fx.Ring(p, 1.4f, Pale, .25f); return false; }
            if (s == 4) { if (pick[4] == 1) { Swing(4, m); return false; } float x = m.x >= p.x ? 1f : -1f; Vector2 f; for (int i = 0; i < 6; i++) if (SiltBody.Floor(new Vector2(p.x + x * (.65f + i * .46f), p.y), out f)) GlassSpike.Grow(this, f, new Vector2(x * Random.Range(.05f, .3f), 1f).normalized, Random.Range(.76f, 1.42f), i * .07f, 25f); Fx.Sound(1800f, 300f, .5f, .4f, .4f); return false; }
            int k = pick[s]; if (k == 3) { Swing(s, m); return false; } if (k == 0) { Reach(s - 1, m, 1f); Vector2 h = Tip(hand[s - 1]), d = (m - h).normalized; for (int i = 0; i < 9; i++) Dart.Throw(this, h + Random.insideUnitCircle * .09f + d * .1f, Turned(d, Random.Range(-.17f, .17f)) * Random.Range(17f, 21f)); chest.PhysicalBehaviour.rigidbody.velocity -= d * .8f; Fx.Sound(2600f, 900f, .2f, .5f, .4f); return false; }
            if (k == 1) { if (storm == null) storm = Storm.Make(this); storm.on = true; return true; } spike = null; return true;
        }
        internal static Vector2 Turned(Vector2 v, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        internal override void Holding(int s, Vector2 m, float t, float dt)
        {
            if (s != 1 && s != 2) return; Reach(s - 1, m, .35f); if (pick[s] == 1) { if (tick % 9 == 0) Fx.Sound(3000f + Random.Range(0, 6) * 300f, 2400f, .1f, .1f, .07f); return; } if (pick[s] != 2) return;
            if (spike != null) { spike.want = Mathf.Min(6.4f, spike.want + dt * 5.2f); if (tick % 8 == 0) { Fx.Shake(2f, m); Fx.Sound(900f, 1300f, .1f, .5f, .14f); } return; } if (t > .1f && back1 > 0) return; back1 = 1;
            Vector2 best = Vector2.zero, dir = Vector2.up; float b = 5f; foreach (var d in new[] { Vector2.down, Vector2.left, Vector2.right, Vector2.up }) { int n = Physics2D.RaycastNonAlloc(m, d, ray, b, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var c = ray[i].collider; if (c == null || c.isTrigger || ray[i].distance >= b) continue; var r = c.attachedRigidbody; if (r != null && r.bodyType != RigidbodyType2D.Static) continue; b = ray[i].distance; best = ray[i].point; dir = -d; } } if (b >= 5f) { Say("No ground there to grow from"); return; } if ((best - Middle).magnitude > 7f) { Say("Too far away"); return; }
            spike = GlassSpike.Grow(this, best, Turned(dir, Random.Range(-.08f, .08f)), .3f, 0f, 60f);
        }
        int back1; internal override void Release(int s, Vector2 m, float t) { back1 = 0; if (spike != null) { spike.want = Mathf.Max(spike.want, 1.4f); spike = null; } if (storm != null && storm.on) { storm.on = false; storm.Fling(m); } }
        void Glass(bool on)
        {
            glass = on; int i = 0; if (on) { foreach (var l in who.Limbs) if (Has(l)) { Plate.Put(l, "glass", true); Fx.Glow(l.transform.position, .3f, Pale, .2f + i++ * .03f); } Fx.Sound(1700f, 3600f, .5f, 0f, .3f); Say("Glass, and still moving"); } else { foreach (var l in who.Limbs) { var p = Plate.On(l); if (p != null) p.Off(); } if (blade != null) { blade.Drop(); blade = null; } Fx.Sound(900f, 300f, .5f, .1f, .3f); Say("Flesh again"); }
        }
        protected override void Step(float dt) { if (glass && tick % 25 == 0 && act == null) foreach (var l in who.Limbs) if (Has(l) && Plate.On(l) == null && !flesh.Growing(l)) Plate.Put(l, "glass", true); if (blade != null && !Has(hand[0])) { blade.Drop(); blade = null; } }

        internal override void Go(int s, PersonBehaviour q) { if (s != 0) return; if (pick[0] == 1) { if (!glass) { Say("He has to be glass first"); return; } Play(q, EdgeOf); } else if (pick[0] == 2) Play(q, Bed); else Play(q, Point1); }
        void EdgeOf(Stage o)
        {
            Stage.Name("PIN2", "body=.75 head=.3 l1=-1.35 l2=.7 r1=.1 r2=1.45 a1=-.9 a2=-1.1 x=T-4"); Stage.Name("STAB", "PIN2 b1=-.1 b2=-.14 body=.95 y=40"); Stage.Name("DRAW", "PIN2 b1=1.35 b2=-.12 body=.6 y=20"); int[] st = { 146, 156, 166, 176, 186 }; var me = new List<string> { "72 REST b1=-1.1 b2=-1.9", "96 REST b1=-1.1 b2=-1.9 a1=-.6 a2=-1.9", "104 REST b1=-1 b2=-1.7 a1=.5 a2=-.4 !", "116 KNEEL y=24 b1=.8 b2=-.3", "126 OPEN b1=-2.7 b2=-2.9 l1=-1.1 l2=.4 r1=.5 r2=1.3 y=-120 x=T-107", "138 PIN2 b1=1.35 b2=-.12 y=22 !" };
            foreach (int f in st) { me.Add((f - 4) + " DRAW"); me.Add(f + " STAB !"); me.Add((f + 2) + " STAB"); int F = f; o.When(f, () => { var l = F % 3 == 2 ? o.Head : o.Chest; o.Hurt(l, 16f, true); if (l != null) l.CirculationBehaviour.Cut(l.transform.position, Vector2.up); Fx.Shake(7f, o.ItAt); Fx.Sound(1500f, 200f, .12f, .8f, .45f); }); } me.Add("202 PIN2 b1=.6 b2=-.1 y=26"); o.gap = 210f; o.len = 204; o.Me(me.ToArray()); o.It("122", "134 REEL", "140 LIE x=T+34 !", "202 LIE x=T+34 head=-1.2");
            o.When(104, () => { if (blade != null) blade.Drop(); blade = HandTool.Make(this, hand[0], "glass", 1); Fx.Sound(3800f, 900f, .25f, .4f, .45f); Fx.Burst(o.HandAt(0), 14, Plate.Kinds["glass"].chip, 3f, .5f); }); o.When(138, () => { Fx.Shake(10f, o.ItAt); Fx.Sound(400f, 40f, .25f, .8f, .5f); }); o.end = () => { o.Hurt(o.Chest, 30f, true); o.Kill(); Say("That arm is a blade now. Punch with it"); };
        }
        void Bed(Stage o)
        {
            o.gap = 120f; o.len = 172; o.Me("64 POINT x=T-70", "78 x=T-40 a1=-1.4 a2=-1.6 b1=-1.4 b2=-1.6", "100 a1=-2.4 a2=-2.6 b1=-2.4 b2=-2.6 body=-.15", "112 FIST x=T-30 a1=-1.4 a2=-1.5 !", "170 REST x=T-40"); o.It("76", "100 ARCH y=-96 x=T-10", "116 LIE y=-110 x=T+90", "126 LIE y=48 x=T+150 !", "170 LIE y=52 x=T+150 head=-1.9 a1=-.4 a2=.1 b1=-.5 b2=.1 l1=-1.1 l2=-.4 r1=-1.2 r2=-.5");
            o.When(86, () => { for (int i = 0; i < 7; i++) GlassSpike.Grow(this, o.At(150f + (i - 3) * 29f, 0f), new Vector2((i - 3) * .04f, 1f).normalized, (66f + i * 37 % 30) * .0121f, 0f, 40f, true); Fx.Sound(1800f, 3400f, .4f, .1f, .35f); Fx.Shake(5f, o.At(150f, 0f)); }); o.When(126, () => { o.Bang(12f); Fx.Sound(2600f, 300f, .3f, .7f, .5f); foreach (var l in new List<LimbBehaviour>(o.Them)) if (Random.value < .7f) { o.Hurt(l, 18f, true); l.CirculationBehaviour.Cut(l.transform.position, Vector2.up); } }); o.end = () => { o.Hurt(o.Chest, 40f, true); o.Kill(); };
        }
        void Point1(Stage o)
        {
            o.gap = 92f; o.Me("80 POINT", "140 POINT b2=-1.75", "152 POINT b2=-1.4 !", "176 REST head=.1"); o.It("92", "108 REEL head=-.2", "176 REEL head=-.2"); var L = new List<LimbBehaviour>(); o.Every(92, 122, 2, i => { if (i == 0) L.AddRange(o.Them); if (i < L.Count && L[i] != null) { Plate.Put(L[i], "glass", false); Fx.Glow(L[i].transform.position, .5f, Pale, .2f); Fx.Sound(1800f + i * 160f, 1700f + i * 160f, .12f, 0f, .16f); } }); o.When(152, () => Fx.Sound(3800f, 3600f, .4f, 0f, .4f));
            o.end = () => { foreach (var l in new List<LimbBehaviour>(o.Them)) { var p = Plate.On(l); if (p != null) p.Shatter(new Vector2(o.s * 2f, 1f)); } Fx.Shake(12f, o.ItAt); };
        }
    }

    public class Glazing : MonoBehaviour { PersonBehaviour q; readonly List<LimbBehaviour> L = new List<LimbBehaviour>(); int t; internal void Begin(LimbBehaviour from) { q = from.Person; Vector2 p = from.transform.position; foreach (var l in q.Limbs) if (l != null && l.gameObject.activeSelf && !l.PhysicalBehaviour.isDisintegrated) L.Add(l); L.Sort((a, b) => ((Vector2)a.transform.position - p).sqrMagnitude.CompareTo(((Vector2)b.transform.position - p).sqrMagnitude)); } void FixedUpdate() { if (Clock.On) return; if (t++ % 4 != 0) return; int i = t / 4; if (i >= L.Count) { Destroy(this); return; } if (L[i] == null) return; Plate.Put(L[i], "glass", false); Fx.Glow(L[i].transform.position, .4f, new Color(.72f, .94f, .82f, 1f), .2f); } }

    public class Dart : MonoBehaviour
    {
        internal static bool Hard(Collider2D c) { var l = c.GetComponent<LimbBehaviour>(); if (l != null) { var q = Plate.On(l); return q != null ? q.mat == "metal" || q.mat == "stone" : l.IsAndroid; } var p = c.GetComponent<PhysicalBehaviour>(); if (p == null || p.Properties == null) return false; string s = p.Properties.name.ToLowerInvariant(); return s.Contains("metal") || s.Contains("steel") || Alloy.Of(p) == "metal"; }
        int off; static Sprite pic; static readonly RaycastHit2D[] ray = new RaycastHit2D[40]; static readonly List<Dart> all = new List<Dart>(); Gifted by; Vector2 v; float t; bool stuck;
        static Sprite Pic { get { if (pic == null) { var a = new[] { "..bba...", "abbbbbba", "..aab..." }; var x = new Texture2D(8, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var c = new Color32[24]; for (int i = 0; i < 24; i++) { char k = a[2 - i / 8][i % 8]; c[i] = k == 'a' ? new Color32(120, 196, 160, 235) : k == 'b' ? new Color32(216, 255, 236, 255) : new Color32(0, 0, 0, 0); } x.SetPixels32(c); x.Apply(false, false); pic = Sprite.Create(x, new Rect(0, 0, 8, 3), new Vector2(.7f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect); } return pic; } }
        internal static void Throw(Gifted by, Vector2 p, Vector2 v) { while (all.Count > 110) { var o = all[0]; all.RemoveAt(0); if (o != null) Destroy(o.gameObject); } var go = new GameObject("Glass sliver", typeof(SpriteRenderer), typeof(Optout)); go.transform.position = p; var d = go.AddComponent<Dart>(); d.by = by; d.v = v; var s = go.GetComponent<SpriteRenderer>(); s.sprite = Pic; s.sortingLayerID = Fx.Layer; s.sortingOrder = 23000; d.Turn(); all.Add(d); }
        void Turn() { transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg); }
        void FixedUpdate()
        {
            if (Clock.On && !Clock.By(by)) return; float dt = Time.fixedDeltaTime; t += dt; if (stuck) { if (t > 22f || transform.parent == null && t > 9f) Gone(); return; } if (t > 4f) { Gone(); return; } v += Physics2D.gravity * dt * .5f; Vector2 a = transform.position, b = a + v * dt; int n = Physics2D.LinecastNonAlloc(a, b, ray, SandWorld.SolidMask); RaycastHit2D h = default(RaycastHit2D); float bd = 1e9f; for (int i = 0; i < n; i++) { var c = ray[i].collider; if (c == null || c.isTrigger || by != null && by.Own(c) || ray[i].distance >= bd) continue; var r = c.attachedRigidbody; if (r != null && r.mass < .05f) continue; bd = ray[i].distance; h = ray[i]; }
            if (bd > 1e8f) { transform.position = b; Turn(); return; } var l = h.collider.GetComponent<LimbBehaviour>(); var q = h.collider.attachedRigidbody;
            if (Hard(h.collider)) { Vector2 nn = h.normal.sqrMagnitude > .01f ? h.normal : -v.normalized; if (q != null) Clock.Push(q, v.normalized * Mathf.Min(.5f, .05f / Mathf.Max(.05f, q.mass))); if (l != null) Gifted.Hurt(l, .6f, h.point, false); Fx.Burst(h.point, 3, Plate.Kinds["glass"].chip, 2.6f, .5f); if (Random.value < .3f) Fx.Sound(3800f, 2400f, .07f, .1f, .16f); if (++off > 1 || Random.value < .55f) { Gone(); return; } v = Vitrine.Turned(Vector2.Reflect(v, nn) * Random.Range(.25f, .42f), Random.Range(-.5f, .5f)); transform.position = h.point + nn * .04f; Turn(); return; }
            stuck = true; t = 0f; transform.position = h.point + v.normalized * .05f; if (q != null) { Clock.Push(q, v.normalized * Mathf.Min(1.2f, .14f / Mathf.Max(.05f, q.mass))); transform.SetParent(h.collider.transform, true); } if (l != null) { var p = Plate.On(l); Gifted.Hurt(l, 7f, h.point, true); if (p != null) Gone(); if (l.PhysicalBehaviour.isDisintegrated) Gone(); } else { Fx.Burst(h.point, 2, Plate.Kinds["glass"].chip, 1.6f, .5f); if (Random.value < .5f) Gone(); }
        }
        void Gone() { Fx.Burst(transform.position, 3, Plate.Kinds["glass"].chip, 1.4f, .6f); Destroy(gameObject); } void OnDestroy() { all.Remove(this); }
    }

    public class Storm : MonoBehaviour
    {
        const int S = 120; class Bit { internal Vector2 p, v; internal float a, r; internal int c, z; } readonly List<Bit> L = new List<Bit>(); internal bool on; Vitrine by; Texture2D tex; readonly Color32[] px = new Color32[S * S]; SpriteRenderer sr; int tick; static readonly Color32[] Col = { new Color32(214, 255, 236, 255), new Color32(140, 206, 172, 255), new Color32(92, 150, 124, 255), new Color32(238, 255, 247, 255) }; static readonly Collider2D[] near = new Collider2D[90];
        internal static Storm Make(Vitrine v) { var go = new GameObject("Glass storm", typeof(SpriteRenderer), typeof(Optout)); var s = go.AddComponent<Storm>(); s.by = v; s.tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; s.sr = go.GetComponent<SpriteRenderer>(); s.sr.sprite = Sprite.Create(s.tex, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect); s.sr.sortingLayerID = Fx.Layer; s.sr.sortingOrder = 24500; return s; }
        void Add(Vector2 p) { if (L.Count < 210) L.Add(new Bit { p = p, v = Random.insideUnitCircle, a = Random.Range(0f, 6.28f), r = Random.Range(.55f, 1.15f), c = Random.Range(0, 4), z = Random.value < .3f ? 2 : 1 }); }
        internal void Fling(Vector2 m) { int n = 0; foreach (var b in L) { Vector2 d = (m - b.p).normalized; if (n++ % 6 == 0) Dart.Throw(by, b.p, Vitrine.Turned(d, Random.Range(-.06f, .06f)) * Random.Range(15f, 21f)); else Fx.Dot(b.p, d * Random.Range(10f, 18f), Col[b.c], .35f, .3f, b.z); } L.Clear(); Fx.Sound(4200f, 900f, .4f, .8f, .5f); Fx.Shake(6f, by.Middle); }
        void FixedUpdate()
        {
            if (by == null || !by.Here) { Destroy(gameObject); return; } if (Clock.On && !Clock.By(by)) return; if (!on) { if (tex != null && drew) { System.Array.Clear(px, 0, px.Length); tex.SetPixels32(px); tex.Apply(false, false); drew = false; } return; } tick++; Vector2 q = by.Middle; if (tick % 2 == 0 && L.Count < 60) Add(Gifted.Tip(by.hand[0] != null ? by.hand[0] : by.chest));
            if (tick % 3 == 0 && L.Count < 200) foreach (var g in GlassBit.All) if (g != null && ((Vector2)g.transform.position - q).magnitude < 6f) { Vector2 p = g.transform.position; for (int i = 0; i < 14; i++) Add(p + Random.insideUnitCircle * .1f); g.Eat(); break; }
            foreach (var b in L) { b.a += .1f + .024f * Mathf.Sin(b.r * 70f); Vector2 to = q + new Vector2(Mathf.Cos(b.a), Mathf.Sin(b.a) * .92f) * b.r; b.v = (b.v + (to - b.p) * 3.4f) * .82f; b.p += b.v * .02f + (to - b.p) * .09f; }
            if (tick % 4 == 0 && L.Count > 10) { int n = Physics2D.OverlapCircleNonAlloc(q, 1.15f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { if (by.Own(near[i])) continue; var l = near[i].GetComponent<LimbBehaviour>(); if (l == null || Random.value > L.Count / 420f || ((Vector2)l.transform.position - q).magnitude < .4f) continue; Gifted.Hurt(l, 4f, near[i].ClosestPoint(q) + Random.insideUnitCircle * .05f, true); } }
            Draw(q);
        }
        bool drew; void Draw(Vector2 q) { System.Array.Clear(px, 0, px.Length); drew = true; float u = ModAPI.PixelSize; foreach (var b in L) { int X = (int)((b.p.x - q.x) / u + S / 2), Y = (int)((b.p.y - q.y) / u + S / 2); for (int j = 0; j < b.z; j++) for (int i = 0; i < b.z; i++) if (X + i >= 0 && Y + j >= 0 && X + i < S && Y + j < S) px[(Y + j) * S + X + i] = Col[(b.c + (int)(b.a * 2f)) & 3]; } tex.SetPixels32(px); tex.Apply(false, false); transform.position = q; }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }

    public class GlassSpike : MonoBehaviour
    {
        static readonly List<GlassSpike> all = new List<GlassSpike>(); internal float want; float len, wait, life, wide, t, hp = 22f; Vector2 root, dir; Gifted by; bool safe, over; Texture2D tex; SpriteRenderer sr; PolygonCollider2D box; int W, H, drawn = -1; static readonly Collider2D[] near = new Collider2D[60];
        internal static GlassSpike Grow(Gifted by, Vector2 p, Vector2 d, float want, float wait, float life, bool safe = false) { while (all.Count > 30) { var o = all[0]; all.RemoveAt(0); if (o != null) Destroy(o.gameObject); } var go = new GameObject("Glass spike", typeof(SpriteRenderer)); go.layer = LayerMask.NameToLayer("Objects"); var g = go.AddComponent<GlassSpike>(); g.by = by; g.root = p; g.dir = d; g.want = want; g.wait = wait; g.life = life; g.safe = safe; go.transform.position = p - d * .06f; go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f); var r = go.AddComponent<Rigidbody2D>(); r.bodyType = RigidbodyType2D.Static; r.position = go.transform.position; g.box = go.AddComponent<PolygonCollider2D>(); g.box.enabled = false; g.sr = go.GetComponent<SpriteRenderer>(); g.sr.sortingLayerID = Fx.Layer; g.sr.sortingOrder = -40; all.Add(g); return g; }
        void Draw()
        {
            int h = Mathf.Max(3, (int)(len / ModAPI.PixelSize)); if (h == drawn) return; drawn = h; wide = Mathf.Clamp(.13f + len * .07f, .16f, .5f); int w = Mathf.Max(5, (int)(wide / ModAPI.PixelSize)) | 1; if (tex == null || h > H || w > W) { if (tex != null) Destroy(tex); H = Mathf.Min(256, h + 40); W = Mathf.Max(w + 4, 9) | 1; tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; sr.sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, 0f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect); }
            var px = new Color32[W * H]; int m = W / 2, seed = GetInstanceID() & 63; for (int y = 0; y < h && y < H; y++) { float k = 1f - y / (float)h, b = w * .5f * Mathf.Pow(k, .85f) + (Plate.Hash(y / 6, seed) - .5f) * k * 1.6f; for (int x = -m; x <= m; x++) { if (Mathf.Abs(x) > b) continue; float e = x / Mathf.Max(.5f, b); bool rim = Mathf.Abs(x) + 1 > b; Color32 c = rim ? new Color32(206, 246, 226, 245) : e < -.1f ? new Color32(120, 184, 154, 205) : e < .25f ? new Color32(226, 255, 242, 235) : new Color32(84, 142, 118, 205); if (!rim && (x + y + seed) % 11 == 0) c = new Color32(238, 255, 247, 240); if (blood > 0f && y * ModAPI.PixelSize < blood && y * ModAPI.PixelSize > blood - .5f - .3f * Plate.Hash(x + seed, 3) && Plate.Hash(x + seed, y) > .22f) c = Color32.Lerp(c, new Color32(104, 14, 10, 255), .8f); px[y * W + x + m] = c; } } tex.SetPixels32(px); tex.Apply(false, false);
        }
        void FixedUpdate()
        {
            if (over) return; if (Clock.On && !Clock.By(by)) return; float dt = Time.fixedDeltaTime; if (wait > 0f) { wait -= dt; return; } t += dt; if (t > life) { Shatter(); return; } Hold(); if (redo) { redo = false; drawn = -1; Draw(); } bool grew = len < want - .01f; if (grew) { float was = len; len = Mathf.Min(want, len + dt * (safe ? 14f : 9f)); Draw(); if (was < .05f) { Fx.Burst(root, 6, Plate.Kinds["stone"].chip, 2.4f, .6f); } if (!safe) Pierce(); if (len >= want - .01f || box.enabled == false && len > .4f) Fit(); }
        }
        void Fit() { float h = len, w = wide * .5f; box.SetPath(0, new[] { new Vector2(-w * .8f, 0f), new Vector2(w * .8f, 0f), new Vector2(w * .2f, h * .8f), new Vector2(0f, h * .96f), new Vector2(-w * .2f, h * .8f) }); box.enabled = true; foreach (var q in stuck) if (q.l != null) foreach (var c in Cols(q.l)) if (c != null) Physics2D.IgnoreCollision(c, box, true); if (by != null && by.Here) foreach (var l in by.who.Limbs) if (l != null && l.Collider != null && box.bounds.Intersects(l.Collider.bounds)) Physics2D.IgnoreCollision(l.Collider, box, true); }
        class Stuck { internal LimbBehaviour l; internal SliderJoint2D j; internal float at; } readonly List<Stuck> stuck = new List<Stuck>(); readonly Dictionary<LimbBehaviour, float> freed = new Dictionary<LimbBehaviour, float>(); float blood; bool redo;
        static Collider2D[] Cols(LimbBehaviour l) { var a = l.PhysicalBehaviour.colliders; return a != null && a.Length > 0 ? a : new[] { l.Collider }; }
        bool Has(LimbBehaviour l) { foreach (var q in stuck) if (q.l == l) return true; return false; }
        void Pierce()
        {
            for (float q = Mathf.Max(0f, len - .35f); q <= len; q += .12f) { int n = Physics2D.OverlapCircleNonAlloc(root + dir * q, .07f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var c = near[i]; var r = c.attachedRigidbody; if (r == null || c.isTrigger || by != null && by.Own(c) || r.bodyType != RigidbodyType2D.Dynamic) continue; var l = c.GetComponent<LimbBehaviour>(); if (l == null) { Clock.Push(r, dir * Mathf.Min(3f, .6f / Mathf.Max(.1f, r.mass))); continue; } if (l.Person != null) Impale(l, root + dir * q, 26f); } }
        }
        bool Impale(LimbBehaviour l, Vector2 at, float n)
        {
            float f; if (over || Has(l) || stuck.Count > 7 || l.PhysicalBehaviour.isDisintegrated || freed.TryGetValue(l, out f) && f > Time.time) return false; int k = 0; foreach (var q in stuck) if (q.l != null && q.l.Person == l.Person) k++; if (k > 3) return false; var plate = Plate.On(l); if (l.IsAndroid || plate != null && plate.mat != "volt" || l.GetComponent<SiltLimb>() != null) { freed[l] = Time.time + .5f; Gifted.Hurt(l, n * .7f, at, true); if (plate != null && plate.mat != "glass") { hp -= 8f; if (hp <= 0f) Shatter(); } return false; }
            foreach (var c in Cols(l)) if (c != null) Physics2D.IgnoreCollision(c, box, true);
            Gifted.Hurt(l, n, at, true); l.CirculationBehaviour.Cut(at, dir); l.CirculationBehaviour.Cut(at, -dir); if (l.Person != null) { l.Person.AddPain(1f); if (k == 0) l.Person.ShockLevel = Mathf.Min(1f, l.Person.ShockLevel + .25f); } if (l.PhysicalBehaviour.isDisintegrated || !l.gameObject.activeSelf) return true;
            var rb = l.PhysicalBehaviour.rigidbody; float y = Mathf.Clamp(Vector2.Dot((Vector2)l.transform.position - root, dir), .05f, Mathf.Max(want, len)); float grip = rb.mass * 12f; if (k == 0 && l.Person != null) { float all1 = 0f; foreach (var o in l.Person.Limbs) if (o != null && o.PhysicalBehaviour != null && o.PhysicalBehaviour.rigidbody != null) all1 += o.PhysicalBehaviour.rigidbody.mass; grip = all1 * 8.5f; } var j = gameObject.AddComponent<SliderJoint2D>(); j.connectedBody = rb; j.enableCollision = false; j.autoConfigureConnectedAnchor = false; j.autoConfigureAngle = false; j.angle = 90f; j.anchor = transform.InverseTransformPoint(root + dir * y); j.connectedAnchor = l.transform.InverseTransformPoint(root + dir * y); j.useMotor = true; j.motor = new JointMotor2D { motorSpeed = 0f, maxMotorTorque = grip };
            stuck.Add(new Stuck { l = l, j = j, at = y }); blood = Mathf.Max(blood, y + .16f); redo = true; Fx.Sound(900f, 120f, .14f, .8f, .5f); Fx.Shake(5f, at); Fx.Burst(at, 8, Red, 2.4f, .7f); return true;
        }
        static readonly Color32[] Red = { new Color32(110, 16, 12, 255), new Color32(72, 10, 8, 255) };
        void Hold()
        {
            for (int i = stuck.Count - 1; i >= 0; i--)
            {
                var q = stuck[i]; bool gone = q.l == null || q.j == null || q.l.PhysicalBehaviour.isDisintegrated || !q.l.gameObject.activeSelf; float y = gone ? 0f : Vector2.Dot((Vector2)q.l.transform.TransformPoint(q.j.connectedAnchor) - root, dir); if (!gone && y < len + .04f) { if (y < .04f && q.j.useMotor) { var m = q.j.motor; m.maxMotorTorque = 400f; q.j.motor = m; } continue; }
                if (q.j != null) Destroy(q.j); stuck.RemoveAt(i); if (q.l == null || gone) continue; freed[q.l] = Time.time + .5f; q.l.CirculationBehaviour.Cut(q.l.transform.position, dir); back.Add(q.l);
            }
            for (int i = back.Count - 1; i >= 0; i--) { var l = back[i]; float f; if (l == null) { back.RemoveAt(i); continue; } if (freed.TryGetValue(l, out f) && f > Time.time || l.Collider != null && box.enabled && box.bounds.Intersects(l.Collider.bounds) && t < life - .1f) continue; if (!Has(l) && l.Collider != null) foreach (var c in Cols(l)) if (c != null) Physics2D.IgnoreCollision(c, box, false); back.RemoveAt(i); }
        }
        readonly List<LimbBehaviour> back = new List<LimbBehaviour>(); static readonly ContactPoint2D[] hits = new ContactPoint2D[4];
        void Shot(global::Shot s) { hp -= s.damage * .3f + 6f; if (hp <= 0f) Shatter(); else Fx.Burst(s.point, 5, Plate.Kinds["glass"].chip, 2.4f, .6f); } void OnFragmentHit(float f) { Shatter(); } void Break(Vector2 v) { Shatter(); }
        void OnCollisionEnter2D(Collision2D c)
        {
            if (over || c.rigidbody == null) return; int n = c.GetContacts(hits); Vector2 at = n > 0 ? hits[0].point : c.rigidbody.position, v = c.relativeVelocity; float y = Vector2.Dot(at - root, dir), into = Mathf.Abs(Vector2.Dot(v, dir)), side = (v - dir * Vector2.Dot(v, dir)).magnitude; var l = c.collider.GetComponent<LimbBehaviour>();
            if (l != null && l.Person != null && y > len * .5f && into > .9f && into > side * .6f) { if (Impale(l, at, Mathf.Clamp(14f + into * 3f, 16f, 40f))) return; }
            if (l == null && v.magnitude * Mathf.Min(1.5f, c.rigidbody.mass) > 7f) Shatter(); else if (l != null && v.magnitude > 13f) Shatter();
        }
        void OnCollisionStay2D(Collision2D c) { if (over || c.collider == null || ((int)(t * 50f) & 7) != 0) return; var l = c.collider.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null || c.rigidbody == null) return; int n = c.GetContacts(hits); if (n == 0 || Vector2.Dot(hits[0].point - root, dir) < len * .8f || Vector2.Dot(l.PhysicalBehaviour.rigidbody.velocity, dir) > .3f) return; Impale(l, hits[0].point, 14f); }
        internal void Shatter() { if (over) return; over = true; int n = Mathf.Clamp((int)(len * 5f), 3, 16); for (int i = 0; i < n; i++) { float q = (i + .5f) / n; int w = Random.Range(3, 7), h = Random.Range(4, 9); var o = new Color32[w * h]; for (int k = 0; k < o.Length; k++) { int x = k % w, y = k / w; if (x > (h - y) * w / (float)h) continue; o[k] = x == 0 || y == 0 ? new Color32(226, 255, 242, 250) : new Color32(120, 184, 154, 215); } if (i % 2 == 0) GlassBit.Make(o, w, h, 1f / ModAPI.PixelSize, root + dir * (q * len) + Random.insideUnitCircle * .05f, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), Vector3.one, sr, Random.insideUnitCircle * 2f); else Fx.Burst(root + dir * (q * len), 6, Plate.Kinds["glass"].chip, 2f, .9f); } Fx.Sound(3800f, 800f, .3f, .75f, .45f); Destroy(gameObject); }
        void OnDestroy() { all.Remove(this); if (tex != null) Destroy(tex); }
    }

    public class HandTool : MonoBehaviour
    {
        internal int kind; Gifted by; LimbBehaviour arm; Texture2D tex; SpriteRenderer sr; Vector2 last; bool had; readonly Dictionary<PersonBehaviour, float> next = new Dictionary<PersonBehaviour, float>(); static readonly Collider2D[] near = new Collider2D[40]; float far;
        internal static HandTool Make(Gifted g, LimbBehaviour arm, string mat, int kind)
        {
            var go = new GameObject("Hand shaped", typeof(SpriteRenderer), typeof(Optout)); go.transform.SetParent(arm.transform, false); var h = go.AddComponent<HandTool>(); h.by = g; h.arm = arm; h.kind = kind; int W = kind == 1 ? 6 : 11, H = kind == 1 ? 17 : 10; var st = Plate.Kinds[mat]; var px = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float d = 1f - y / (float)(H - 1), t; if (kind == 1) { float b = W * .5f * (d < .62f ? 1f : (1f - d) / .38f), e = Mathf.Abs(x + .5f - W * .5f - (d > .8f ? .6f : 0f)); if (e > b) continue; t = x < W / 2 ? .5f : .9f; if (e + 1f > b) t = x < W / 2 ? .22f : 1f; } else { if ((x == 0 || x == W - 1) && (y == 0 || y == H - 1)) continue; t = .5f + (Plate.Hash(x, y) - .5f) * .3f + (y > H - 3 ? .2f : 0f) - (x == 0 || y == 0 || x == W - 1 ? .24f : 0f); } var c = Color32.Lerp(st.lo, st.hi, Mathf.Clamp01(t)); c.a = 255; px[y * W + x] = c; }
            h.tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; h.tex.SetPixels32(px); h.tex.Apply(false, false); var r = arm.SkinMaterialHandler.renderer; h.sr = go.GetComponent<SpriteRenderer>(); h.sr.sprite = Sprite.Create(h.tex, new Rect(0, 0, W, H), new Vector2(.5f, 1f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect); h.sr.sortingLayerID = r.sortingLayerID; h.sr.sortingOrder = r.sortingOrder + 2; float down = r.sprite != null ? r.sprite.rect.height / r.sprite.pixelsPerUnit * .5f : .22f; go.transform.localPosition = new Vector3(0f, -down * (kind == 1 ? .72f : .6f), 0f); h.far = H * ModAPI.PixelSize * .8f; return h;
        }
        internal void Drop() { if (this != null) { if (tex != null) Destroy(tex); Destroy(gameObject); } }
        void FixedUpdate()
        {
            if (by == null || arm == null) { Drop(); return; } Vector2 p = transform.TransformPoint(new Vector2(0f, -far)), v = had ? (p - last) / Time.fixedDeltaTime : Vector2.zero; last = p; had = true; if (v.magnitude < (kind == 1 ? 3f : 5f) || v.magnitude > 60f || by.act != null) return; for (int s = 0; s < 3; s++) { int n = Physics2D.OverlapCircleNonAlloc(Vector2.Lerp(transform.position, p, s * .5f), kind == 1 ? .06f : .15f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var l = near[i].GetComponent<LimbBehaviour>(); if (l == null || by.Own(near[i]) || l.Person == null) continue; float w; if (next.TryGetValue(l.Person, out w) && w > Time.time) continue; next[l.Person] = Time.time + .35f; float d = Mathf.Min(kind == 1 ? 22f : 30f, v.magnitude * 1.8f); Vector2 at = near[i].ClosestPoint(p); Gifted.Hurt(l, d, at, kind == 1); if (kind == 1) l.CirculationBehaviour.Cut(at, v.normalized); Clock.Push(l.PhysicalBehaviour.rigidbody, v * (kind == 1 ? .1f : .35f)); Fx.Sound(kind == 1 ? 1200f : 300f, 90f, .12f, .8f, .35f); } }
        }
    }
}
