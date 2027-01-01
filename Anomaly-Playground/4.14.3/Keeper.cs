
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Keeper : Gifted
    {
        static readonly string[] Arm = { "Age to dust", "Rewind one", "Punch" }, ArmN = { "Hold on somebody or something. It rots, and then it is dust", "Hold on somebody or something. Only that goes back", "Hits toward the mouse. In stopped time the hits add up" };
        static readonly string[][] N = { new[] { "Stop time", "Chin check", "1000 years" }, Arm, Arm, new[] { "Rewind all" }, new[] { "Skip ahead", "Walk", "Kick" } };
        static readonly string[][] A = { new[] { "Only he moves. Six seconds, or what Settings says. Again to stop", "Finisher. The same uppercut, over and over", "Finisher. All of their life at once" }, ArmN, ArmN, new[] { "Hold. Everything goes back, up to nine seconds. Lost limbs too" }, new[] { "He is suddenly over there, toward the mouse", "Hold and he walks to the mouse. It works in stopped time", "Kicks toward the mouse" } };
        public override string Title { get { return "Keeper"; } } public override string[][] Names { get { return N; } } public override string[][] Notes { get { return A; } } public override string Count { get { return Clock.By(this) ? "Stopped " + Clock.Left.ToString("0.0") : base.Count; } }
        static readonly Color Violet = new Color(.8f, .62f, 1f, 1f); int back; HashSet<PhysicalBehaviour> only; PhysicalBehaviour one; LimbBehaviour oldL; PhysicalBehaviour oldP; readonly Dictionary<PhysicalBehaviour, float> age = new Dictionary<PhysicalBehaviour, float>(); readonly Dictionary<PhysicalBehaviour, Color> hue = new Dictionary<PhysicalBehaviour, Color>();
        protected override void Born() { Tape.Ready(); }
        protected override void Gone1() { if (Clock.By(this)) Clock.Toggle(this); if (only != null || back > 0) Tape.Winding = false; }
        public override bool IsOn(int s, int k) { return s == 0 && k == 0 ? Clock.By(this) : s == 3 && GiftKeys.Busy(this, 3); }
        internal override bool Wants(int s) { return s == 0 && pick[0] > 0; }
        internal override bool Press(int s, Vector2 m)
        {
            if (s == 0) { Clock.Toggle(this); return false; } if (s == 3) { if (Clock.On) Clock.Toggle(this); back = 0; Tape.Winding = true; Fx.Sound(200f, 700f, .7f, .2f, .35f); return true; }
            if (s == 4) { if (pick[4] == 2) { Swing(4, m); return false; } if (pick[4] == 1) return true; Skip(m); return false; } if (pick[s] == 2) { Swing(s, m); return false; } oldL = null; oldP = null; one = null; only = null; back = 0; if (pick[s] == 1 && Clock.On) { Say("Not while time is stopped"); return false; } return true;
        }
        internal override void Release(int s, Vector2 m, float t) { if (s == 3 || only != null) { if (s == 3) Tape.Forget(back); Tape.Winding = false; Fx.Sound(700f, 260f, .25f, .1f, .25f); } only = null; back = 0; if (s == 4) who.DesiredWalkingDirection = 0f; }
        internal override void Holding(int s, Vector2 m, float t, float dt)
        {
            if (s == 3) { if (Tape.Show(back + 1, null)) back++; if (tick % 9 == 0) Fx.Ring(Middle, 3f, new Color(.8f, .62f, 1f, .5f), .35f, true); if (tick % 25 == 0) Fx.Sound(120f, 300f, .18f, .1f, .16f); return; }
            if (s == 4) { float x = Mouse.x - Middle.x; if (Mathf.Abs(x) < .2f) { who.DesiredWalkingDirection = 0f; return; } who.DesiredWalkingDirection = Mathf.Sign(x) * Face * 2f; float v = Mathf.Sign(x) * Mathf.Min(1.9f, Mathf.Abs(x) * 1.5f + .3f); foreach (var l in new[] { chest, mid, low }) if (Has(l)) { var r = l.PhysicalBehaviour.rigidbody; r.velocity = new Vector2(Mathf.Lerp(r.velocity.x, v, .22f), r.velocity.y); } return; }
            if (s > 2) return; Reach(s - 1, m); Vector2 h = Tip(hand[s - 1]);
            if (pick[s] == 1)
            {
                if (only == null) { var l = First(h, m, 5f); one = l != null ? l.PhysicalBehaviour : ThingAt(m, .4f); if (one == null) return; only = new HashSet<PhysicalBehaviour>(); if (l != null && l.Person != null) { foreach (var o in l.Person.Limbs) if (o != null) only.Add(o.PhysicalBehaviour); } else foreach (var o in one.transform.root.GetComponentsInChildren<PhysicalBehaviour>()) only.Add(o); Tape.Winding = true; }
                if (Tape.Show(back + 1, only)) back++; if (one != null) { if (tick % 2 == 0) Fx.Line(h, one.transform.position, new Color(.8f, .62f, 1f, .7f), .06f); if (tick % 6 == 0) Fx.Glow(one.transform.position, .7f, Violet, .3f); } return;
            }
            if (oldL == null && oldP == null) { oldL = First(h, m, 3.4f); if (oldL == null) { oldP = ThingAt(m, .35f); if (oldP != null && ((Vector2)oldP.transform.position - h).magnitude > 3.6f) oldP = null; } else oldP = oldL.PhysicalBehaviour; if (oldP == null) return; }
            if (oldP == null || oldP.isDisintegrated) { oldL = null; oldP = null; return; } float a; age.TryGetValue(oldP, out a); a += dt * .66f; age[oldP] = a; Vector2 q = oldP.transform.position; if (tick % 2 == 0) Fx.Line(h, q, new Color(.8f, .62f, 1f, .6f), .05f); if (tick % 3 == 0) Fx.Dot(q + Random.insideUnitCircle * .18f, Random.insideUnitCircle * .4f, new Color(.54f, .49f, .42f, 1f), .9f, .12f, 2f); if (tick % 12 == 0) Fx.Sound(200f, 120f, .18f, .7f, .1f);
            if (oldL != null) { oldL.SkinMaterialHandler.RottenProgress = Mathf.Max(oldL.SkinMaterialHandler.RottenProgress, a); if (tick % 10 == 0) { oldL.Health -= oldL.InitialHealth * .05f; if (oldL.Person != null) oldL.Person.AddPain(.12f); } var pl = Plate.On(oldL); if (pl != null && a > .5f) pl.Off(); } else { var r = oldP.GetComponent<SpriteRenderer>(); if (r != null) { if (!hue.ContainsKey(oldP)) hue[oldP] = r.color; r.color = Color.Lerp(hue[oldP], new Color(.46f, .4f, .33f, 1f), a); } }
            if (a >= 1f) { Dust(oldP, oldL); age.Remove(oldP); hue.Remove(oldP); oldL = null; oldP = null; }
        }
        static void Dust(PhysicalBehaviour p, LimbBehaviour l) { Vector2 q = p.transform.position; for (int i = 0; i < 34; i++) Fx.Dot(q + Random.insideUnitCircle * .2f, Random.insideUnitCircle * .9f, i % 2 == 0 ? new Color(.54f, .49f, .42f, 1f) : new Color(.37f, .34f, .29f, 1f), Random.Range(.8f, 1.8f), .2f, i % 3 == 0 ? 2f : 1f); Fx.Sound(500f, 90f, .3f, .9f, .3f); if (l != null) Remove(l); else if (p.Deletable) p.Disintegrate(); }
        void Skip(Vector2 m)
        {
            Vector2 p = Middle; float s = m.x >= p.x ? 1f : -1f, far = Mathf.Clamp(Mathf.Abs(m.x - p.x), .6f, 3.6f); int n = Physics2D.RaycastNonAlloc(p, new Vector2(s, 0f), ray, far + .3f, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var c = ray[i].collider; if (c == null || c.isTrigger || Own(c)) continue; var r = c.attachedRigidbody; if (r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll && r.GetComponent<LimbBehaviour>() == null) far = Mathf.Min(far, ray[i].distance - .35f); } if (far < .2f) { Say("Something is in the way"); return; }
            Vector2 a, b, d = new Vector2(s * far, 0f); if (SiltBody.Floor(p, out a) && SiltBody.Floor(p + d, out b)) d.y = Mathf.Clamp(b.y - a.y, -4f, 2f); for (int i = 0; i < 4; i++) Ghost(d * (i / 4f), .2f + i * .09f);
            foreach (var l in who.Limbs) { if (l == null || !l.gameObject.activeSelf || !flesh.Joined(l)) continue; Move(l.PhysicalBehaviour, d); var g = l.GripBehaviour; if (g != null && g.isHolding && g.CurrentlyHolding != null) Move(g.CurrentlyHolding, d); } Fx.Sound(200f, 1400f, .14f, .05f, .35f); Fx.Glow(p + d, 1f, Violet, .3f);
        }
        static void Move(PhysicalBehaviour p, Vector2 d) { p.transform.position += (Vector3)d; p.rigidbody.position = p.transform.position; }
        void Ghost(Vector2 d, float life) { foreach (var l in who.Limbs) { if (l == null || !l.gameObject.activeSelf) continue; var r = l.SkinMaterialHandler.renderer; var g = new GameObject("After image", typeof(SpriteRenderer), typeof(Optout)); g.transform.position = l.transform.position + (Vector3)d; g.transform.rotation = l.transform.rotation; g.transform.localScale = l.transform.lossyScale; var q = g.GetComponent<SpriteRenderer>(); q.sprite = r.sprite; q.sortingLayerID = r.sortingLayerID; q.sortingOrder = r.sortingOrder - 5; q.color = new Color(.72f, .56f, 1f, .5f); g.AddComponent<Fade>().life = life; } }

        internal override void Go(int s, PersonBehaviour q) { if (s == 0) { if (pick[0] == 1) Play(q, Chin); else Play(q, Years); } }
        static void Chin(Stage o)
        {
            Stage.Name("LOW", "body=.42 head=.1 l1=-.95 l2=.8 r1=-.1 r2=1.1 b1=.6 b2=-1 a1=-.9 a2=-2 y=22"); Stage.Name("HIGH", "body=-.18 head=-.35 l1=-.1 l2=.05 r1=.25 r2=.45 b1=-2.75 b2=-3.05 a1=.3 a2=-.8 y=-20"); Stage.Name("DRAG", "body=.28 head=.5 a1=-2.7 a2=-2.9 b1=-2.5 b2=-2.8 l1=-.5 l2=.5 r1=-.2 r2=.6 y=8 x=T"); Stage.Name("UPGO", "ARCH body=-.55 head=-1.15 a1=.6 a2=.2 b1=.9 b2=.5 l1=.35 l2=.7 r1=.1 r2=.5 x=T+30");
            o.gap = 56f; o.len = 300; int[] F = { 88, 142, 196, 254 }, Q = { 5, 7, 7, 22 };
            o.Pace(44f, .7f, 74f, .6f, 85f, .35f, 87f, 1.2f, 91f, .75f, 108f, .45f, 116f, .7f, 134f, 1f, 139f, .35f, 141f, 1.2f, 145f, .75f, 162f, .5f, 170f, .8f, 188f, 1.1f, 193f, .35f, 195f, 1.2f, 199f, .75f, 216f, .4f, 224f, .7f, 242f, .5f, 251f, .13f, 253f, 1.3f, 256f, .2f, 268f, .3f, 280f, .9f, 288f, 1.2f, 291f, .7f, 300f, .8f); var me = new List<string> { "74 LOW", "84 LOW" }; var it = new List<string> { "84" };
            for (int i = 0; i < 4; i++)
            {
                int f = F[i], k = i; bool last = i == 3; int a = last ? 0 : f + 22; if (f - 3 > 84) me.Add((f - 3) + " LOW"); me.Add(f + " HIGH !"); it.Add((f - 1) + (i > 0 ? " DRAG" : " head=.1")); it.Add((f + 2) + " REEL body=-.3 head=-1.2 y=-26 x=T+6 !");
                if (!last) { me.Add((a + 3) + " HIGH"); me.Add((F[i + 1] - 12) + " LOW"); it.Add(a + " UPGO y=-" + (96 + i * 13) + " ^"); it.Add((a + 3) + " UPGO y=-" + (96 + i * 13)); it.Add((F[i + 1] - 7) + " DRAG"); o.When(a + 3, () => { Foley.Play("back", .8f, .8f); Fx.Ring(o.ItAt, 1.8f, new Color(.8f, .62f, 1f, .8f), .3f, true); }); o.Every(a + 4, F[i + 1] - 3, 3, q => { foreach (var l in o.Them) if (Random.value < .4f) Fx.Dot(l.transform.position, Vector2.zero, new Color(.72f, .56f, 1f, .7f), .25f, 0f, 3f); }); } else { me.Add((f + 30) + " HIGH"); it.Add((f + 17) + " ARCH y=-190 x=T+46 ^"); it.Add((f + 34) + " LIE y=88 x=T+92 !"); }
                o.When(f, () => { o.Hurt(o.Head, 5f + k * 3f, false); Fx.Shake(6f + k * 3f, o.HeadAt); Foley.Play("flesh", .8f + k * .07f, 1.05f - k * .06f); if (k > 1) Foley.Play("bone", 1f, 1f - k * .05f, o.t); if (k == 3) Foley.Play("boom", 1f); o.Freeze(Q[k]); Fx.Burst(o.HeadAt, 6 + k * 3, new[] { new Color32(255, 241, 207, 255) }, 3f, .4f); });
            }
            me.Add("299 REST"); it.Add("299 LIE x=T+98"); o.Me(me.ToArray()); o.It(it.ToArray()); o.When(288, () => { Fx.Shake(10f, o.ItAt); Foley.Play("flesh", 1f, .8f); Foley.Play("boom", .8f); }); o.end = () => { for (int i = 0; i < 3; i++) o.Hurt(o.Head, 9f, false); o.t.Consciousness = 0f; };
        }
        static void Years(Stage o)
        {
            o.Pace(44f, .7f, 80f, .6f, 88f, .45f, 170f, .4f, 178f, .25f); o.gap = 120f; o.Me("80 POINT", "120 POINT b2=-1.9", "176 POINT head=.15"); o.It("86", "120 LIMP body=.3", "176 KNEEL y=18"); o.When(82, () => { Fx.Ring(o.ItAt, 2.6f, Violet, .35f, true); Foley.Play("drone", 1f, .8f); }); o.Every(88, 170, 4, i => { foreach (var l in o.Them) l.SkinMaterialHandler.RottenProgress = Mathf.Max(l.SkinMaterialHandler.RottenProgress, Mathf.Min(.97f, i * .05f)); var q = o.Any(); if (q != null) for (int k = 0; k < 3; k++) Fx.Dot((Vector2)q.transform.position + Random.insideUnitCircle * .15f, Random.insideUnitCircle * .5f, new Color(.54f, .49f, .42f, 1f), 1f, .1f, 2f); if (i % 3 != 1) Foley.Play("crackle", .25f + i * .02f, 1f - i * .012f); if (i == 8 || i == 15) Foley.Play("bone", .5f, .7f, o.t); });
            o.end = () => { var L = new List<LimbBehaviour>(o.Them); foreach (var l in L) if (!l.gameObject.name.Contains("Body")) Dust(l.PhysicalBehaviour, l); Foley.Play("crackle", 1f, .6f); o.Kill(); };
        }
    }
    public class Fade : MonoBehaviour { internal float life = .3f; float t; SpriteRenderer r; void Update() { if (r == null) r = GetComponent<SpriteRenderer>(); t += Time.deltaTime; if (t > life) { Destroy(gameObject); return; } var c = r.color; c.a = .5f * (1f - t / life); r.color = c; } }
}
