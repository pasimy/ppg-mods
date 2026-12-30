
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Mender : Gifted
    {
        static readonly string[] Arm = { "Restore", "Restart heart", "Punch" }, ArmN = { "Hold, and put that hand on somebody. A cut off limb grows a person", "Somebody dead, near that hand. They need a head first", "Hits toward the mouse" };
        static readonly string[][] N = { new[] { "Wake", "Again", "Bedside", "Undone" }, Arm, Arm, new[] { "Heal herself" }, new[] { "Healing floor", "Kick" } };
        static readonly string[][] A = { new[] { "Everybody knocked out nearby gets up", "Finisher. Shoots them, heals them, and shoots them again", "Finisher. She only wants to help. It is a needle", "Finisher. Healing, run backwards" }, ArmN, ArmN, new[] { "Hold. Wounds, bones, blood, and whatever she has lost" }, new[] { "On or off. Whoever stands near her slowly heals, and so does she", "Kicks toward the mouse" } };
        public override string Title { get { return "Mender"; } } public override string[][] Names { get { return N; } } public override string[][] Notes { get { return A; } }
        internal bool floor; PersonBehaviour on; static readonly Color Green = new Color(.84f, .94f, .7f, 1f);
        public override bool IsOn(int s, int k) { return s == 4 && k == 0 ? floor : s == 3 ? GiftKeys.Busy(this, 3) : false; }
        internal override bool Wants(int s) { return s == 0 && pick[0] > 0; }
        internal override bool Press(int s, Vector2 m)
        {
            if (s == 0) { int n = 0; Fx.Ring(Middle, 4.7f, Green, .4f); Fx.Sound(500f, 900f, .4f, 0f, .3f); var seen = new HashSet<PersonBehaviour>(); int c = Physics2D.OverlapCircleNonAlloc(Middle, 4.7f, near, SandWorld.SolidMask); for (int i = 0; i < c; i++) { var l = near[i].GetComponent<LimbBehaviour>(); if (l == null || l.Person == null || !seen.Add(l.Person) || !l.Person.IsAlive()) continue; var q = l.Person; if (q.Consciousness < .8f || q.ShockLevel > .3f) n++; q.Consciousness = 1f; q.ShockLevel = 0f; q.PainLevel = 0f; q.SeizureTime = 0f; q.OxygenLevel = 1f; } Say(n > 0 ? n + (n == 1 ? " person" : " people") + " woken" : "They are all awake"); return false; }
            if (s == 1 || s == 2) { if (pick[s] == 0) { on = null; return true; } if (pick[s] == 2) { Swing(s, m); return false; } Restart(s, m); return false; }
            if (s == 3) return true; if (pick[4] == 1) { Swing(4, m); return false; } floor = !floor; Fx.Sound(floor ? 200f : 500f, floor ? 500f : 180f, .5f, 0f, .3f); return false;
        }
        void Restart(int s, Vector2 m)
        {
            Reach(s - 1, m, .9f); var l = LimbAt(m, .5f, 2.4f, Middle); if (l == null) l = LimbAt(Tip(hand[s - 1]), .8f, 3f, Middle); if (l == null || l.Person == null) { Say("Put that hand on somebody"); return; } var q = l.Person; if (q.IsAlive()) { Say("That heart is still going"); return; } var f = Flesh.Of(q); LimbBehaviour h = null; foreach (var o in q.Limbs) if (o != null && o.gameObject.name.Contains("Head")) h = o; if (h == null || !f.Joined(h) || f.Growing(h)) { Say("They need a head first"); return; }
            f.Wake(); foreach (var o in q.Limbs) if (o != null && f.Joined(o)) { o.Health = Mathf.Max(o.Health, o.InitialHealth * .4f); var b = o.GetOriginalBloodType(); if (b != null) { float d = .6f - o.CirculationBehaviour.GetAmount(b); if (d > 0f) o.CirculationBehaviour.AddLiquid(b, d); } o.PhysicalBehaviour.rigidbody.velocity += Vector2.up * 1.6f; } Fx.Glow(l.transform.position, 2f, Green, .45f); Fx.Sound(60f, 40f, .3f, 0f, .8f); Fx.Shake(5f, l.transform.position); Say("Alive again");
        }
        internal override void Holding(int s, Vector2 m, float t, float dt)
        {
            if (s == 3) { Mend(who, dt, 2f); if (tick % 7 == 0) Mote(Middle, .5f); return; } if (s > 2) return; Reach(s - 1, m); Vector2 h = Tip(hand[s - 1]);
            if (on != null) { bool by = false; foreach (var l in on.Limbs) if (l != null && ((Vector2)l.transform.position - h).magnitude < 1.4f) by = true; if (!by) on = null; }
            if (on == null)
            {
                foreach (var q in FindObjectsOfType<Leftover>()) if (((Vector2)q.transform.position - h).magnitude < .5f) { RegenSerum.Grow(q); Glow1(h); return; } var l = LimbAt(m, .35f, 2.4f, Middle); if (l == null || ((Vector2)l.transform.position - h).magnitude > 1.3f) l = LimbAt(h, .5f, 9f, h); if (l == null || l.Person == null) { if (tick % 60 == 0) Say("Put that hand on somebody"); return; } if (l.Person.GetComponent<Sprout>() != null) return; if (l.Person.GetComponent<SiltBody>() != null) { if (tick % 60 == 0) Say("There is nothing to heal, only sand"); return; } var f = Flesh.Of(l.Person); if (!f.Joined(l)) { RegenSerum.Grow(l); Glow1(h); return; } on = l.Person;
            }
            var p = Plate.On(LimbAt(h, .5f, 9f, h)); if (p != null && !p.his && p.mat == "glass") { foreach (var o in on.Limbs) { var z = Plate.On(o); if (z != null && !z.his) z.Off(); } } Mend(on, dt, 2f); Line1(h); if (tick % 60 == 0 && !on.IsAlive() && Flesh.Of(on).Whole) Say("Whole, but the heart has stopped");
        }
        void Glow1(Vector2 h) { Fx.Glow(h, .8f, Green, .4f); } void Line1(Vector2 h) { if (tick % 5 == 0) Fx.Glow(h, .35f, Green, .25f); if (tick % 6 == 0) Mote(h, .3f); if (tick % 40 == 0) Fx.Sound(420f, 520f, .3f, 0f, .12f); }
        static void Mote(Vector2 p, float r) { Fx.Dot(p + Random.insideUnitCircle * r, new Vector2(Random.Range(-.15f, .15f), Random.Range(.2f, .6f)), Green, 1f, -.02f); }
        internal static void Mend(PersonBehaviour q, float dt, float speed) { if (q == null || q.GetComponent<SiltBody>() != null) return; var f = Flesh.Of(q); f.Mend(dt, speed, l => true); if (!f.Whole && Random.value < dt * 3f) f.Renew(l => true); q.PainLevel = Mathf.Max(0f, q.PainLevel - dt * .5f); q.ShockLevel = Mathf.Max(0f, q.ShockLevel - dt * .3f); }
        readonly List<PersonBehaviour> stood = new List<PersonBehaviour>();
        protected override void Step(float dt)
        {
            if (!floor) return; if (!who.IsAlive()) { floor = false; return; } Vector2 f; if (!SiltBody.Floor(Middle, out f)) return; if (tick % 12 == 0) { stood.Clear(); int c = Physics2D.OverlapCircleNonAlloc(f + Vector2.up * .6f, 2.4f, near, SandWorld.SolidMask); for (int i = 0; i < c; i++) { var l = near[i].GetComponent<LimbBehaviour>(); if (l != null && l.Person != null && !stood.Contains(l.Person) && l.Person.GetComponent<Sprout>() == null) stood.Add(l.Person); } }
            foreach (var q in stood) if (q != null) Mend(q, dt, .6f); if (tick % 4 == 0) { float x = Random.Range(-2.4f, 2.4f); Fx.Dot(f + new Vector2(x, .03f), new Vector2(0f, Random.Range(.2f, .7f)), Green, 1.1f, 0f); } if (tick % 45 == 0) Fx.Line(f + new Vector2(-2.4f, .03f), f + new Vector2(2.4f, .03f), new Color(.7f, .9f, .5f, .16f), 1.1f, 1f);
        }

        internal override void Go(int s, PersonBehaviour q) { if (s == 0) { if (pick[0] == 1) Play(q, Again); else if (pick[0] == 2) Play(q, Bedside); else Play(q, Undone); } }
        static void Again(Stage o)
        {
            Stage.Name("PIN", "body=.62 head=.55 l1=-1.35 l2=.75 r1=.15 r2=1.5 a1=-.5 a2=.05 b1=-.78 b2=-.95 y=38 x=T-16"); Stage.Name("HEAL", "PIN a1=-.85 a2=-1.05 b1=.3 b2=-.5"); Stage.Name("DOWN", "LIE x=T+8"); Stage.Name("BEG", "DOWN b1=-2.3 b2=-3 a1=-2.4 a2=-3.1"); Stage.Name("HITS", "DOWN head=-1.15 b1=-1.3 b2=-1.2 a1=-1.8 a2=-1.7");
            o.Pace(44f, .8f, 70f, 1f, 80f, 1.1f, 83f, .5f, 104f, .5f, 114f, .35f, 117f, .3f, 118f, 1f, 122f, .4f, 136f, .7f, 160f, .6f, 165f, .3f, 166f, 1f, 170f, .4f, 184f, .7f, 203f, .4f, 208f, .13f, 210f, 1f, 213f, .22f, 222f, .4f, 234f, .7f); o.gap = 190f; o.len = 234; o.Run(52, 72); o.Me("52 REST", "70 x=T-52", "78 PIN y=4 b1=-1.6 b2=-1.7 !", "86 PIN", "116 PIN", "120 PIN b2=-1.35 b1=-.9 !", "128 PIN", "134 HEAL", "154 HEAL", "161 PIN", "164 PIN", "168 PIN b2=-1.35 b1=-.9 !", "176 PIN", "182 HEAL", "202 HEAL", "207 PIN", "208 PIN", "212 PIN b2=-1.35 b1=-.9 !", "220 PIN", "232 PIN head=.2 body=.5"); o.It("74", "81 DOWN !", "104 BEG", "118 BEG", "121 HITS !", "136 DOWN head=-1.5", "160 BEG head=-1.45", "166 BEG", "169 HITS !", "184 DOWN head=-1.5", "208 BEG head=-1.45", "210 BEG", "213 HITS !", "232 DOWN head=-1.1 b1=-1.4 b2=-1.3");
            o.When(80, () => { Fx.Shake(9f, o.ItAt); Foley.Play("flesh", .9f, .85f); Foley.Play("soft", .8f); o.Freeze(8); }); var gun = Prop.Give(o, o.d.hand[0], Prop.Gun, 82); foreach (int f in new[] { 118, 166, 210 }) { int F = f; o.When(f, () => { Vector2 h = o.HeadAt, g = o.HandAt(0); Fx.Glow(g + (h - g).normalized * .25f, .7f, new Color(1f, .8f, .5f, 1f), .08f); Foley.Play("shot", .9f); Foley.Play("flesh", .5f, 1.1f); o.Freeze(F == 210 ? 12 : 4); Fx.Shake(9f, h); var z = o.Head; if (z == null) return; z.SkinMaterialHandler.AddDamagePoint(DamageType.Bullet, h + Random.insideUnitCircle * .08f, 60f); z.CirculationBehaviour.Cut(h, h - g); z.Health = Mathf.Max(z.Health * .5f, z.InitialHealth * .1f); }); if (F < 200) o.Every(F + 18, F + 38, 1, i => { var z = o.Head; if (z != null) Flesh.Of(o.t).Mend(1f / 60f, 9f, l => l == z); if (i % 5 == 0) Fx.Glow(o.HeadAt, .6f, Green, .2f); }); }
            o.end = () => { o.Hurt(o.Head, 60f, true); o.Kill(); };
        }
        static void Bedside(Stage o)
        {
            o.Pace(44f, .7f, 60f, .8f, 78f, .55f, 92f, .35f, 97f, 1f, 100f, .3f, 132f, .4f, 146f, .6f, 170f, .6f); o.gap = 150f; o.len = 170; o.Run(46, 58); o.Me("60 x=T-82", "74 a1=-1.4 a2=-1.5", "92 b1=-1.1 b2=-2.4", "98 b1=-1.55 b2=-1.7 body=.15 !", "132 b1=-1.5 b2=-1.65", "146 a1=-.4 a2=-.6 b1=-.4 b2=-1.6", "168 REST x=T-98"); o.It("70", "80 head=.12", "99 head=-.35 body=-.12 !", "134 head=.25 body=.05", "168 LIMP head=.7");
            Prop.Give(o, o.d.hand[0], Prop.Needle, 78, 150); o.When(76, () => Fx.Glow(o.ItAt, 1.1f, Green, .4f)); o.When(98, () => { Foley.Play("stab", .8f, 1.1f); o.Freeze(6); o.Hurt(o.Chest, 3f, true); }); o.When(136, () => Fx.Glow(o.ItAt, 1.4f, new Color(.5f, .35f, .7f, 1f), .5f)); o.end = () => { if (o.t.GetComponent<Poisoned>() == null) o.t.gameObject.AddComponent<Poisoned>(); };
        }
        static void Undone(Stage o)
        {
            o.Pace(44f, .7f, 84f, .5f, 110f, .45f, 150f, .4f, 166f, .5f, 172f, .14f, 178f, .3f); o.gap = 60f; o.Me("80 POINT b1=-1.7", "150 POINT b1=-1.8 head=.2", "172 OPEN"); o.It("84", "110 ARCH y=-34", "172 ARCH y=-52"); o.When(84, () => { Fx.Glow(o.ItAt, 1.6f, Green, .8f); Foley.Play("drone", .9f, 1.1f); }); foreach (int b in new[] { 108, 121, 130, 141, 147, 152, 160, 163, 166 }) o.When(b, () => { var l = o.Any(); if (l == null) return; o.Hurt(l, 7f, true); Foley.Play("tear", .55f, 1f, o.t); Fx.Shake(2f, l.transform.position); for (int k = 0; k < 4; k++) { Vector2 p = l.transform.position, h = o.HandAt(0); Fx.Dot(p, (h - p).normalized * 3f + Random.insideUnitCircle, new Color(.5f, .06f, .04f, 1f), .5f, 0f); } });
            o.end = () => { Foley.Play("tear", 1f, .8f, o.t); Foley.Play("bone", 1f, .8f, o.t); Foley.Play("boom", .8f); foreach (var l in new List<LimbBehaviour>(o.Them)) if (l.Joint != null) { l.Slice(); l.PhysicalBehaviour.rigidbody.velocity = new Vector2(Random.Range(-2f, 2f), Random.Range(1.5f, 4f)); } o.Kill(); Fx.Shake(9f, o.ItAt); };
        }
    }

    public class Poisoned : MonoBehaviour
    {
        PersonBehaviour q; int t; void FixedUpdate() { if (q == null) q = GetComponent<PersonBehaviour>(); if (q == null || Clock.On) return; t++; if (t > 60 && t < 330) { q.SeizureTime = Mathf.Max(q.SeizureTime, .2f); q.PainLevel = Mathf.Max(q.PainLevel, .6f); q.OxygenLevel = Mathf.Max(0f, q.OxygenLevel - .004f); } foreach (var l in q.Limbs) if (l != null && t > 60 && l.gameObject.activeSelf) l.Health -= l.InitialHealth * .0035f; if (t > 420 || !q.IsAlive()) { if (t > 60) q.Consciousness = 0f; Destroy(this); } }
    }

    public class Prop : MonoBehaviour
    {
        internal static readonly string[] Gun = { "..aaaaaaaaaa", "..abbbbbbbba", "..aaaaaaaaaa", "..cca.......", "..cca.......", "..cc........" }, Needle = { ".....dddddd....", "a..aapppppp....", "a..aapppppp-----", "a..aapppppp....", ".....dddddd...." }; Stage s; int from, to; SpriteRenderer sr; Texture2D tex; LimbBehaviour h; bool aims;
        internal static Prop Give(Stage s, LimbBehaviour hand, string[] art, int from, int to = 9999)
        {
            var go = new GameObject("Prop", typeof(SpriteRenderer), typeof(Optout)); var p = go.AddComponent<Prop>(); p.s = s; p.h = hand; p.from = from; p.to = to; p.aims = art == Gun; int H = art.Length, W = 0; foreach (var a in art) W = Mathf.Max(W, a.Length); p.tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var c = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { char k = x < art[y].Length ? art[y][x] : '.'; c[(H - 1 - y) * W + x] = k == 'a' ? new Color32(38, 40, 44, 255) : k == 'b' ? new Color32(84, 88, 94, 255) : k == 'c' ? new Color32(52, 40, 32, 255) : k == 'd' ? new Color32(190, 200, 200, 255) : k == 'p' ? new Color32(122, 90, 168, 255) : k == '-' ? new Color32(216, 220, 220, 255) : new Color32(0, 0, 0, 0); }
            p.tex.SetPixels32(c); p.tex.Apply(false, false); p.sr = go.GetComponent<SpriteRenderer>(); p.sr.sprite = Sprite.Create(p.tex, new Rect(0, 0, W, H), new Vector2(.22f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect); p.sr.sortingLayerID = Fx.Layer; p.sr.sortingOrder = 24000; p.sr.enabled = false; return p;
        }
        void LateUpdate() { if (s == null || h == null || s.Tick > to) { Destroy(gameObject); return; } sr.enabled = s.Tick >= from; Vector2 e = h.transform.position, p = Gifted.Tip(h), d = p - e; if (aims) d = s.HeadAt - p; transform.position = p; transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); transform.localScale = new Vector3(1f, d.x < 0f ? -1f : 1f, 1f); }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }
}
