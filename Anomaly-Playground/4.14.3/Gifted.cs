
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public abstract class Gifted : MonoBehaviour, IPowers
    {
        internal static readonly List<Gifted> All = new List<Gifted>(); internal PersonBehaviour who; internal Flesh flesh; internal LimbBehaviour head, chest, mid, low; internal readonly LimbBehaviour[] hand = new LimbBehaviour[2], upper = new LimbBehaviour[2], foot = new LimbBehaviour[2], shin = new LimbBehaviour[2], thigh = new LimbBehaviour[2]; internal int tick; internal readonly int[] pick = new int[5]; internal Stage act; protected readonly RaycastHit2D[] ray = new RaycastHit2D[64]; protected readonly Collider2D[] near = new Collider2D[160];
        static readonly string[] Slots1 = { "Head", "Front arm", "Back arm", "Chest", "Legs" };
        public abstract string Title { get; } public abstract string[][] Names { get; } public abstract string[][] Notes { get; } public virtual string Count { get { return who.IsAlive() ? "" : "Dead"; } } public string[] Parts { get { return Slots1; } } public bool Here { get { return this != null && who != null && who.Limbs != null && chest != null; } } public int Picked(int s) { return pick[s]; } public virtual bool IsOn(int s, int k) { return false; } public void Choose(int s, int k) { pick[s] = k; } public void Fire(int s) { GiftKeys.Begin(this, s, true); } public bool Dark { get { return true; } }
        public SpriteRenderer Like { get { return chest.SkinMaterialHandler.renderer; } } public long Stamp { get { long n = GetInstanceID(); for (int s = 0; s < 5; s++) { n = n * 11 + pick[s]; for (int k = 0; k < Names[s].Length; k++) n = n * 2 + (IsOn(s, k) ? 1 : 0); } return n * 3 + Count.GetHashCode() % 977; } }

        internal static void Give<T>(GameObject go, string skin, byte r, byte g, byte b) where T : Gifted
        {
            var p = go.GetComponent<PersonBehaviour>(); if (p == null || go.GetComponent<Gifted>() != null) return; p.SetBodyTextures(ModAPI.LoadTexture(skin), null, null, 1f); go.AddComponent<T>().Setup(p);
        }
        internal void Setup(PersonBehaviour p)
        {
            who = p; foreach (var l in p.Limbs)
            {
                if (l == null) continue; string n = l.gameObject.name; int k = n.Contains("Front") ? 0 : 1; if (n.Contains("Head")) head = l; else if (n.Contains("UpperBody")) chest = l; else if (n.Contains("MiddleBody")) mid = l; else if (n.Contains("LowerBody")) low = l; else if (n.Contains("LowerArm")) hand[k] = l; else if (n.Contains("UpperArm")) upper[k] = l; else if (n.Contains("Foot")) foot[k] = l; else if (n.Contains("LowerLeg")) shin[k] = l; else if (n.Contains("UpperLeg")) thigh[k] = l; var g = l.gameObject.AddComponent<GiftLimb>(); g.it = this; g.l = l;
            }
            if (chest != null) Fx.Layer = chest.SkinMaterialHandler.renderer.sortingLayerID; flesh = Flesh.Of(p); All.Add(this); GiftKeys.Ready(); Born();
        }
        protected virtual void Born() { } protected virtual void Step(float dt) { } internal virtual void Touched(LimbBehaviour mine, Collision2D c) { } void OnDestroy() { All.Remove(this); if (act != null) Destroy(act.gameObject); Gone1(); } protected virtual void Gone1() { }


        internal bool Has(LimbBehaviour l) { return l != null && !flesh.Lost(l) && !l.PhysicalBehaviour.isDisintegrated && l.gameObject.activeSelf; }
        internal Vector2 Middle { get { return chest != null ? (Vector2)chest.transform.position : Vector2.zero; } } internal float Face { get { return who.transform.localScale.x < 0f ? -1f : 1f; } } internal static Vector2 Mouse { get { return Global.main != null ? (Vector2)Global.main.MousePosition : Vector2.zero; } }
        internal bool Awake1 { get { return who != null && who.IsAlive() && who.Consciousness > .25f; } }
        internal static Vector2 Tip(LimbBehaviour l) { var s = l.SkinMaterialHandler.renderer.sprite; float h = s != null ? s.rect.height / s.pixelsPerUnit * .5f : .22f; return l.transform.TransformPoint(new Vector2(0f, -h * .85f)); }
        internal int SlotOf(LimbBehaviour l) { string n = l.gameObject.name; return n.Contains("Head") ? 0 : n.Contains("Arm") ? (n.Contains("Front") ? 1 : 2) : n.Contains("Leg") || n.Contains("Foot") ? 4 : 3; }
        internal LimbBehaviour LimbOf(int s) { return s == 0 ? head : s == 1 ? hand[0] : s == 2 ? hand[1] : s == 3 ? chest : foot[0] != null ? foot[0] : foot[1]; }
        internal bool Own(Collider2D c) { var l = c.GetComponent<LimbBehaviour>(); if (l != null) return l.Person == who; var r = c.attachedRigidbody; if (r == null) return false; foreach (var h in hand) if (h != null && h.GripBehaviour != null && h.GripBehaviour.isHolding && h.GripBehaviour.CurrentlyHolding != null && h.GripBehaviour.CurrentlyHolding.rigidbody == r) return true; return false; }
        internal void Say(string s) { SandWord.Say(s, Has(head) ? head.transform : chest.transform, Like, .45f); }
        internal string Now(int s) { return Names[s][pick[s]]; }
        internal void Swap(int s) { Choose(s, (pick[s] + 1) % Names[s].Length); var l = LimbOf(s); if (l != null) SandWord.Say(Now(s), l.transform, Like, .12f); }
        internal LimbBehaviour First(Vector2 from, Vector2 m, float range)
        {
            var o = LimbAt(m, .4f, range, from); if (o != null) return o; Vector2 d = (m - from).normalized; int n = Physics2D.RaycastNonAlloc(from, d, ray, range, SandWorld.SolidMask); float b = 1e9f; for (int i = 0; i < n; i++) { var c = ray[i].collider; if (c == null || c.isTrigger || Own(c) || ray[i].distance > b) continue; var r = c.attachedRigidbody; if (r != null && r.mass < .03f) continue; b = ray[i].distance; o = c.GetComponent<LimbBehaviour>(); } return o;
        }
        internal LimbBehaviour LimbAt(Vector2 m, float r, float range, Vector2 from) { LimbBehaviour o = null; float b = 1e9f; int n = Physics2D.OverlapCircleNonAlloc(m, r, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var l = near[i].GetComponent<LimbBehaviour>(); if (l == null || l.Person == who || l.PhysicalBehaviour.isDisintegrated) continue; float d = (near[i].ClosestPoint(m) - m).magnitude; if (d < b && ((Vector2)l.transform.position - from).magnitude < range) { b = d; o = l; } } return o; }
        internal PhysicalBehaviour ThingAt(Vector2 m, float r) { PhysicalBehaviour o = null; float b = 1e9f; int n = Physics2D.OverlapCircleNonAlloc(m, r, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { if (Own(near[i])) continue; var p = near[i].GetComponent<PhysicalBehaviour>(); if (p == null || p.rigidbody == null || p.rigidbody.mass < .015f) continue; float d = (near[i].ClosestPoint(m) - m).magnitude; if (d < b) { b = d; o = p; } } return o; }
        internal Vector2 Aim(int s, Vector2 m, bool force = false) { return Aimed.At(who, LimbOf(s), Face, m, s == 4 ? 2.8f : 1.6f, force); }
        internal static LimbBehaviour Trunk(PersonBehaviour q) { return Pitch.Trunk(q); }
        internal void Reach(int a, Vector2 m, float k = .5f)
        {
            var h = hand[a]; var u = upper[a]; if (!Has(h) || !Has(u)) return; Vector2 s = u.transform.position, to = s + Vector2.ClampMagnitude(m - s, .82f), p = Tip(h), v = Vector2.ClampMagnitude((to - p) * 13f, 11f); var r = h.PhysicalBehaviour.rigidbody; Vector2 up1 = Physics2D.gravity * -.02f; r.velocity = Vector2.Lerp(r.velocity, v, k) + up1 * k; var q = u.PhysicalBehaviour.rigidbody; q.velocity = Vector2.Lerp(q.velocity, v * .5f, k * .5f) + up1 * k * .5f;
        }


        internal virtual float Might { get { return 1f; } } internal virtual int Edge(int a) { return 0; }
        class Blow { internal LimbBehaviour l; internal Vector2 to; internal float t; internal int arm; internal bool kick; internal HashSet<Rigidbody2D> hit = new HashSet<Rigidbody2D>(); } readonly List<Blow> blows = new List<Blow>();
        internal void Swing(int slot, Vector2 m)
        {
            bool kick = slot == 4; int a = slot == 2 ? 1 : 0; var l = kick ? Has(foot[0]) ? foot[0] : foot[1] : hand[a]; if (!Has(l)) { Say("Not without that"); return; } foreach (var b in blows) if (b.l == l) return; Vector2 p = l.transform.position, d = (m - p).sqrMagnitude > .02f ? (m - p).normalized : new Vector2(Face, 0f);
            blows.Add(new Blow { l = l, to = p + d * (kick ? 1.4f : 1.5f), kick = kick, arm = a }); Fx.Sound(500f, 160f, .12f, .9f, .16f); foreach (var q in new[] { chest, mid }) if (Has(q)) q.PhysicalBehaviour.rigidbody.velocity += new Vector2(d.x * .9f, 0f);
        }
        void Blows(float dt)
        {
            for (int i = blows.Count - 1; i >= 0; i--)
            {
                var b = blows[i]; b.t += dt; if (b.t > .24f || !Has(b.l)) { blows.RemoveAt(i); continue; } var r = b.l.PhysicalBehaviour.rigidbody; Vector2 p = Tip(b.l), d = (b.to - (Vector2)b.l.transform.position).normalized; if (b.t < .15f) r.velocity = Vector2.Lerp(r.velocity, d * 15f, .65f); int e = b.kick ? 0 : Edge(b.arm); if (e > 0) p += (p - (Vector2)b.l.transform.position).normalized * (e == 1 ? .28f : .12f);
                int n = Physics2D.OverlapCircleNonAlloc(p, e == 2 ? .22f : e == 1 ? .2f : .15f, near, SandWorld.SolidMask); for (int j = 0; j < n; j++) { var c = near[j]; var q = c.attachedRigidbody; if (q == null || c.isTrigger || Own(c) || q.mass < .03f || !b.hit.Add(q)) continue; var z = c.GetComponent<LimbBehaviour>(); if (z != null) { bool had = false; foreach (var o in b.hit) if (o != q) { var y = o.GetComponent<LimbBehaviour>(); if (y != null && y.Person == z.Person) had = true; } if (had) continue; } Hit(q, z, c.ClosestPoint(p), d, (b.kick ? 17f : 13f) * Might, e); }
            }
        }
        internal virtual void Hit(Rigidbody2D r, LimbBehaviour z, Vector2 at, Vector2 d, float n, int edge)
        {
            Vector2 v = d * Mathf.Min(16f, 2.4f + n * .19f) + Vector2.up * Mathf.Min(3f, n * .04f); float m = Mathf.Min(1f, .7f / Mathf.Max(.1f, r.mass)); Clock.Push(r, v * m); if (z != null && z.Person != null) foreach (var o in z.Person.Limbs) if (o != null && o != z && o.PhysicalBehaviour.rigidbody.simulated) Clock.Push(o.PhysicalBehaviour.rigidbody, v * .55f);
            if (z != null) { if (edge == 1) { Hurt(z, n * 1.7f, at, true); z.CirculationBehaviour.Cut(at, d); } else { Hurt(z, n, at, false); if (n * (edge == 2 ? 1.6f : 1f) > 24f && Random.value < .5f) z.BreakBone(); } } else { var p = r.GetComponent<PhysicalBehaviour>(); if (p != null && n > 20f) p.gameObject.SendMessage("Break", d * n, SendMessageOptions.DontRequireReceiver); } Fx.Sound(edge == 1 ? 900f : 380f, 70f, .12f, .8f, .4f); Fx.Shake(Mathf.Min(12f, n * .35f), at);
        }
        internal static void Hurt(LimbBehaviour l, float n, Vector2 at, bool cut) { if (l == null || l.PhysicalBehaviour.isDisintegrated) return; var s = l.GetComponent<SiltLimb>(); if (s != null) { for (int i = 0; i < n * 3f; i++) { int k = Random.Range(0, s.grid.have.Length); if (s.grid.have[k]) s.grid.Eject(k, Random.insideUnitCircle * 2f, s.body, 0f); } return; } var p = Plate.On(l); if (p != null && p.mat != "volt") { p.Knock(n, at, false); n *= p.of.take; if (n < 2f || p == null || l.PhysicalBehaviour.isDisintegrated) return; } Beast.Ouch(l, n, at, cut); }
        internal static void Remove(LimbBehaviour l)
        {
            var p = l.Person; if (p == null) return; var f = Flesh.Of(p); var rb = l.PhysicalBehaviour.rigidbody; foreach (var o in p.Limbs) if (o != null && o != l && o.Joint != null && o.Joint.connectedBody == rb) { f.Untie(o); o.IsDismembered = true; } string n = l.gameObject.name; if (l.NodeBehaviour != null) l.NodeBehaviour.DisconnectFromEverything(); l.Health = 0f; f.Vanish(l); if (!n.Contains("Head") && !n.Contains("UpperBody") && !n.Contains("MiddleBody")) { p.AddPain(.8f); return; } p.Consciousness = 0f; foreach (var o in p.Limbs) if (o != null && (o.gameObject.name.Contains("Head") || o.gameObject.name.Contains("Body"))) o.Health = 0f;
        }


        internal virtual bool Wants(int s) { return false; } internal virtual void Go(int s, PersonBehaviour q) { }
        internal abstract bool Press(int s, Vector2 m); internal virtual void Holding(int s, Vector2 m, float t, float dt) { } internal virtual void Release(int s, Vector2 m, float t) { }
        internal bool Can(int s) { if (act != null) return false; if (!Awake1) { Say(who.IsAlive() ? "Out cold" : "Dead"); return false; } if (!Has(LimbOf(s))) { Say("Not without that"); return false; } return true; }
        protected void Play(PersonBehaviour q, System.Action<Stage> script) { if (act != null || q == null || q == who) return; if (q.GetComponent<SiltBody>() != null) { Say("Not on sand"); return; } var t = Trunk(q); if (t == null) return; if (((Vector2)t.transform.position - Middle).magnitude > 11f) { Say("Too far away"); return; } if (Clock.On) Clock.Toggle(this); act = Stage.Make(this, q, script); }
        void FixedUpdate() { if (who == null || chest == null) return; tick++; float dt = Time.fixedDeltaTime; if (act == null) Blows(dt); else blows.Clear(); Step(dt); }
    }

    public static class Aimed
    {
        internal static bool Off(PersonBehaviour who, Vector2 m) { foreach (var l in who.Limbs) { if (l == null || l.Collider == null || !l.gameObject.activeSelf) continue; var b = l.Collider.bounds; if (m.x > b.min.x - .14f && m.x < b.max.x + .14f && m.y > b.min.y - .14f && m.y < b.max.y + .14f) return false; } return true; }
        internal static Vector2 Way(LimbBehaviour l, float face) { string n = l.gameObject.name; Vector2 d = -l.transform.up * Mathf.Sign(l.transform.lossyScale.y); return !n.Contains("Arm") ? new Vector2(face, 0f) : d; }
        internal static Vector2 At(PersonBehaviour who, LimbBehaviour l, float face, Vector2 m, float far, bool force = false) { if (l == null || !force && Off(who, m)) return m; string n = l.gameObject.name; Vector2 from = n.Contains("Arm") ? Gifted.Tip(l) : (Vector2)l.transform.position; return from + Way(l, face) * far; }
    }

    public class GiftLimb : MonoBehaviour
    {
        void OnPreFlip() { PowerMenu.Turned(transform); }
        internal Gifted it; internal LimbBehaviour l;
        void Use(ActivationPropagation a) { if (it == null || GetComponent<PitchSkin>() != null || l.GripBehaviour != null && l.GripBehaviour.isHolding) return; GiftKeys.Begin(it, it.SlotOf(l)); }
        void OnCollisionEnter2D(Collision2D c) { if (it != null) it.Touched(l, c); }
    }

    public class GiftKeys : MonoBehaviour
    {
        static GiftKeys me; internal static Gifted last; static Gifted hold, aim; static int slot, aimSlot; static float at, aimAt; static bool latch; AimMark mark;
        internal static void Ready() { if (me == null) me = new GameObject("Anomaly keys").AddComponent<GiftKeys>(); }
        static bool Down(int i) { return InputSystem.Has(SiltKeys.All[i].Id) ? InputSystem.Down(SiltKeys.All[i].Id) : Input.GetKeyDown(SiltKeys.All[i].Key); }
        static bool Held { get { return (InputSystem.Has(SiltKeys.All[0].Id) ? InputSystem.Held(SiltKeys.All[0].Id) : Input.GetKey(SiltKeys.All[0].Key)) || InputSystem.Has("activateDirect") && InputSystem.Held("activateDirect"); } }
        internal static bool Busy(Gifted g, int s) { return hold == g && slot == s; }
        internal static void Begin(Gifted g, int s, bool menu = false)
        {
            if (g == null || s < 0 || hold != null && !latch) return; if (hold != null) Stop(); last = g; PitchKeys.last = null; GlutKeys.last = null; if (!g.Can(s)) return; Vector2 m = g.Aim(s, Gifted.Mouse, menu);
            if (g.Wants(s)) { var q = menu ? null : Near(g); if (q != null) g.Go(s, q); else { aim = g; aimSlot = s; aimAt = Time.unscaledTime; } return; } if (g.Press(s, m)) { hold = g; slot = s; at = Time.unscaledTime; latch = menu; }
        }
        static void Stop() { var g = hold; hold = null; if (g != null && g.Here) g.Release(slot, g.Aim(slot, Gifted.Mouse), latch ? 9f : Time.unscaledTime - at); }
        static PersonBehaviour Near(Gifted g) { var l = g.LimbAt(Gifted.Mouse, .45f, 99f, g.Middle); return l != null ? l.Person : null; }
        internal static Gifted Under(PhysicalBehaviour u, out int s) { s = -1; if (u == null) return null; var k = u.GetComponent<GiftLimb>(); if (k == null || k.it == null || u.GetComponent<PitchSkin>() != null) return null; s = k.it.SlotOf(k.l); return k.it; }
        internal static bool Over { get { int s; return SelectionController.Main != null && Under(SelectionController.Main.CurrentlyUnderMouse, out s) != null; } }
        void Update()
        {
            if (mark != null && aim == null) { Destroy(mark.gameObject); mark = null; } if (Global.main == null || Gifted.All.Count == 0) { hold = null; aim = null; last = null; return; } if (PowerMenu.Open || Global.ActiveUiBlock || Global.main.GetPausedMenu()) { if (hold != null) Stop(); if (PowerMenu.Open && last != null && Down(2)) PowerMenu.Toggle(null); return; }
            Vector2 m = Gifted.Mouse; var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null; int s; var over = Under(u, out s);
            if (aim != null) { var q = Near(aim); if (mark == null) mark = AimMark.Make(aim.Like); mark.At(m, q != null); if (!aim.Here || Input.GetMouseButtonDown(1) && Time.unscaledTime - aimAt > .15f || Time.unscaledTime - aimAt > 15f) aim = null; else if (Input.GetMouseButtonDown(0) && Time.unscaledTime - aimAt > .08f && q != null) { var g = aim; aim = null; if (g.Can(aimSlot)) g.Go(aimSlot, q); } }
            if (hold != null) { if (!hold.Here || !hold.Awake1 || hold.act != null) { Stop(); return; } if (latch ? Time.unscaledTime - at > .2f && (Down(0) || Input.GetMouseButtonDown(0)) : !Held && Time.unscaledTime - at > .04f) Stop(); return; }
            bool other = u != null && over == null && (u.GetComponent<SiltLimb>() != null || u.GetComponent<SiltHandle>() != null || u.GetComponent<PitchSkin>() != null || u.GetComponent<Pitch>() != null || u.GetComponent<PitchTip>() != null || u.GetComponent<Glut>() != null); var him = over != null ? over : other ? null : last; if (him == null || !him.Here) return; if (over == null) s = 1;
            if (Down(2) && over != null && GlutPilot.me == null) { last = him; PitchKeys.last = null; GlutKeys.last = null; PowerMenu.Toggle(him, s); return; } if (Down(1) && over != null && s >= 0 && GlutPilot.me == null) { last = him; PowerWheel.Show(him, s, u.transform); } if (Down(0)) { if (aim != null) aim = null; else Begin(him, s); }
        }
        void FixedUpdate() { if (hold != null && hold.Here && hold.act == null && Global.main != null) hold.Holding(slot, hold.Aim(slot, Gifted.Mouse), Time.unscaledTime - at, Time.fixedDeltaTime); }
    }
}
