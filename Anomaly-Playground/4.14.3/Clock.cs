
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Clock : MonoBehaviour
    {
        class Rec { internal Vector2 v, hit; internal float w, spin; internal RigidbodyConstraints2D c; internal bool loose; internal Struck s; }
        static Clock me; internal static bool On { get { return me != null; } } internal static bool Halt { get { return me != null || Tape.Winding; } } Gifted by; float left; int tick; readonly Dictionary<Rigidbody2D, Rec> held = new Dictionary<Rigidbody2D, Rec>(); readonly HashSet<Rigidbody2D> free = new HashSet<Rigidbody2D>(); readonly HashSet<PhysicalBehaviour> known = new HashSet<PhysicalBehaviour>(); readonly Dictionary<Rigidbody2D, Vector2> born = new Dictionary<Rigidbody2D, Vector2>(); readonly Dictionary<Rigidbody2D, int> seen = new Dictionary<Rigidbody2D, int>(); readonly List<ParticleSystem> smoke = new List<ParticleSystem>(); SpriteRenderer veil; Texture2D tex; PhysicalBehaviour drag;
        internal static float Long = 6f;
        internal static void Toggle(Gifted g) { if (me != null) { me.Go(); return; } var go = new GameObject("Time stopped", typeof(Optout)); me = go.AddComponent<Clock>(); me.by = g; me.left = Long; me.Begin(); }
        internal static bool By(Gifted g) { return me != null && me.by == g; }
        internal static float Left { get { return me != null ? me.left : 0f; } }
        internal static void Push(Rigidbody2D r, Vector2 dv) { Rec q; if (r == null) return; if (me != null && me.held.TryGetValue(r, out q) && !q.loose) { q.hit = Vector2.ClampMagnitude(q.hit + dv, 60f); } else r.velocity += dv; }
        internal static bool Held(Rigidbody2D r) { Rec q; return me != null && r != null && me.held.TryGetValue(r, out q) && !q.loose; }
        internal static void Struck1(Rigidbody2D r, Vector2 dv, Vector2 at) { Rec q; if (me == null || !me.held.TryGetValue(r, out q) || q.loose) return; Push(r, dv); Vector2 a = at - r.worldCenterOfMass; q.spin = Mathf.Clamp(q.spin + (a.x * dv.y - a.y * dv.x) * 160f, -900f, 900f); Fx.Ring(at, .35f, new Color(.78f, .62f, 1f, .8f), .3f); }
        void Burst()
        {
            var S = new Dictionary<PersonBehaviour, Vector3>(); foreach (var k in held) { if (k.Key == null || k.Value.loose) continue; var l = k.Key.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null) continue; Vector3 a; S.TryGetValue(l.Person, out a); float m = k.Key.mass; S[l.Person] = new Vector3(a.x + k.Value.hit.x * m, a.y + k.Value.hit.y * m, a.z + m); }
            foreach (var k in held)
            {
                var q = k.Value; if (k.Key == null) continue; if (q.s != null) Destroy(q.s); if (q.loose) { Loose(k.Key, q); continue; } Vector2 add = q.hit; var l = k.Key.GetComponent<LimbBehaviour>(); Vector3 a; if (l != null && l.Person != null && S.TryGetValue(l.Person, out a) && a.z > 0f) { Vector2 all1 = new Vector2(a.x, a.y) / a.z; if (all1.magnitude > .25f) { all1 = all1.normalized * Mathf.Clamp(all1.magnitude * 1.9f, 3.5f, 17f) + Vector2.up * Mathf.Min(3f, all1.magnitude * .35f); add = Vector2.ClampMagnitude(add * .5f, 7f) + all1; } }
                q.v += Vector2.ClampMagnitude(add, 30f); q.w += q.spin; Loose(k.Key, q); if (q.hit.magnitude > 2f) Fx.Ring(k.Key.position, .5f, new Color(.85f, .7f, 1f, .8f), .25f);
            }
            foreach (var k in S) { float m = new Vector2(k.Value.x, k.Value.y).magnitude / Mathf.Max(.01f, k.Value.z); if (m < 1.2f || k.Key == null) continue; k.Key.ShockLevel = Mathf.Min(1f, k.Key.ShockLevel + .12f * m); if (m > 4f) k.Key.Consciousness *= .4f; Fx.Shake(Mathf.Min(14f, m * 2f), by != null ? by.Middle : Vector2.zero); Fx.Sound(300f, 50f, .2f, .8f, .5f); }
        }
        void Begin()
        {
            Vector2 p = by.Middle; Fx.Ring(p, 9f, new Color(.78f, .62f, 1f, .9f), .55f); Fx.Glow(p, 4f, new Color(.7f, .5f, 1f, 1f), .5f); Fx.Sound(900f, 40f, 1.1f, .12f, .6f); tex = new Texture2D(1, 1, TextureFormat.RGBA32, false); tex.SetPixels32(new[] { new Color32(255, 255, 255, 255) }); tex.Apply(false, false);
            veil = new GameObject("Veil", typeof(SpriteRenderer), typeof(Optout)).GetComponent<SpriteRenderer>(); veil.transform.SetParent(transform, false); veil.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f); veil.sortingLayerID = Fx.Layer; veil.sortingOrder = 25000; veil.color = new Color(.16f, .1f, .28f, 0f);
            HeldShot.Listen(true); Mine(); Freeze(true); Stilled.Begin(by.who); foreach (var s in FindObjectsOfType<ParticleSystem>()) if (s != null && s.isPlaying && !Frost.Mine(s)) { s.Pause(); smoke.Add(s); var d = s.GetComponentInParent<ReturnToPoolAfterTime>(); if (d != null && d.enabled) { d.enabled = false; asleep.Add(d); } }
        }
        void Mine() { free.Clear(); foreach (var l in by.who.Limbs) { if (l == null) continue; free.Add(l.PhysicalBehaviour.rigidbody); var g = l.GripBehaviour; if (g != null && g.isHolding && g.CurrentlyHolding != null) foreach (var r in g.CurrentlyHolding.transform.root.GetComponentsInChildren<Rigidbody2D>()) free.Add(r); } }
        void Freeze(bool all)
        {
            foreach (var p in Global.main.PhysicalObjectsInWorld)
            {
                if (p == null || p.rigidbody == null) continue; if (known.Add(p) && !all) Stilled.Look(p); var r = p.rigidbody; Rec q; if (free.Contains(r)) { if (held.TryGetValue(r, out q)) { if (q.s != null) Destroy(q.s); Loose(r, q); held.Remove(r); } continue; } if (held.TryGetValue(r, out q)) { if (q.loose && !Dragged(p)) { q.loose = false; q.v = r.velocity; q.w = r.angularVelocity; Stop(r); } continue; }
                if (r.bodyType != RigidbodyType2D.Dynamic || r.constraints == RigidbodyConstraints2D.FreezeAll) continue; int n; if (!all) { if (!seen.TryGetValue(r, out n)) { seen[r] = tick; born[r] = r.position; continue; } if (tick - n < 9 && (r.position - born[r]).sqrMagnitude < 1f) continue; }
                var k = new Rec { v = r.velocity, w = r.angularVelocity, c = r.constraints }; k.s = r.gameObject.AddComponent<Struck>(); k.s.r = r; held[r] = k; Stop(r);
            }
        }
        readonly List<Behaviour> asleep = new List<Behaviour>(); readonly HashSet<Object> once = new HashSet<Object>();
        class Tail { internal TrailRenderer t; internal float time; } readonly List<Tail> tails = new List<Tail>();
        class Glide { internal Behaviour b; internal Vector2 from, dir; internal float go, far; } readonly List<Glide> glides = new List<Glide>();
        internal static void Down(Behaviour b, bool fresh) { if (me != null) me.Sleep(b, fresh); }
        void Sleep(Behaviour b, bool fresh)
        {
            if (b == null || !b.enabled || !once.Add(b)) return; b.enabled = false; asleep.Add(b); var d = b.GetComponent<DeleteAfterTime>(); if (d != null && d.enabled) { d.enabled = false; asleep.Add(d); }
            bool streak = false; foreach (var t in b.GetComponentsInChildren<TrailRenderer>()) { if (t == null || t.time > 900f) continue; streak = true; tails.Add(new Tail { t = t, time = t.time }); t.time = 1000f; } if (!fresh) return;
            Vector2 p = b.transform.position, v = b.transform.right; float far = streak ? Random.Range(1.7f, 2.9f) : Random.Range(1f, 1.7f); int n = Physics2D.RaycastNonAlloc(p, v, ray, far + .3f, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var c = ray[i].collider; if (c.isTrigger || c.transform.root == b.transform.root || ray[i].distance < .02f) continue; var rb = c.attachedRigidbody; if (rb != null && free.Contains(rb)) continue; far = Mathf.Min(far, Mathf.Max(.05f, ray[i].distance - .15f)); } glides.Add(new Glide { b = b, from = p, dir = v, far = far });
        }
        static readonly RaycastHit2D[] ray = new RaycastHit2D[24];
        void Update()
        {
            if (me != this) return; for (int i = glides.Count - 1; i >= 0; i--) { var g = glides[i]; if (g.b == null || g.b.enabled) { glides.RemoveAt(i); continue; } g.go = Mathf.MoveTowards(g.go, g.far, Mathf.Max(.25f, (g.far - g.go) * 13f) * Time.deltaTime); Vector2 p = g.from + g.dir * g.go; g.b.transform.position = new Vector3(p.x, p.y, g.b.transform.position.z); if (g.go >= g.far) glides.RemoveAt(i); }
        }
        int lookTill = -1, turn, hint;
        internal static void Expect(int kind, bool now) { if (me == null) return; me.lookTill = me.tick + 14; me.hint = kind; if (now && kind >= 0) me.Find(kind); }
        void Find(int k)
        {
            bool f = tick > 1; switch (k)
            {
                case 0: foreach (var b in FindObjectsOfType<BlasterboltBehaviour>()) Sleep(b, f); break; case 1: foreach (var b in FindObjectsOfType<BaseBoltBehaviour>()) Sleep(b, f); break; case 2: foreach (var b in FindObjectsOfType<IonBoltBehaviour>()) Sleep(b, f); break;
                case 3: foreach (var b in FindObjectsOfType<GenericScifiProjectileBehaviour>()) Sleep(b, f); break; case 4: foreach (var b in FindObjectsOfType<LaunchedRocketBehaviour>()) Sleep(b, f); break; case 5: foreach (var b in FindObjectsOfType<MachineGunProjectileBehaviour>()) Sleep(b, f); break; case 6: foreach (var b in FindObjectsOfType<JavelinMissileBehaviour>()) Sleep(b, f); break;
                case 7: foreach (var g in FindObjectsOfType<GorseProjectileBehaviour>()) { var r = g.Rigidbody2D; if (r == null || held.ContainsKey(r) || free.Contains(r) || r.bodyType != RigidbodyType2D.Dynamic || once.Add(g)) continue; held[r] = new Rec { v = r.velocity, w = r.angularVelocity, c = r.constraints }; Stop(r); } break;
                default: foreach (var s in FindObjectsOfType<ParticleSystem>()) { if (s == null || !s.isPlaying || smoke.Contains(s) || once.Add(s) || s.transform.parent != null && s.GetComponentInParent<FlamethrowerBehaviour>() != null || Frost.Mine(s)) continue; s.Pause(); smoke.Add(s); } break;
            }
        }
        void Rest() { if (tick < lookTill) { if (hint >= 0) Find(hint); if (tick % 3 == 0) Find(tick / 3 % 7); if (tick % 4 == 0) Find(8); } else if (tick % 8 == 0) { Find(turn); turn = (turn + 1) % 9; } }
        void Again() { glides.Clear(); foreach (var b in asleep) if (b != null) b.enabled = true; asleep.Clear(); foreach (var q in tails) if (q.t != null) q.t.time = q.time; tails.Clear(); }
        static void Stop(Rigidbody2D r) { r.velocity = Vector2.zero; r.angularVelocity = 0f; r.constraints = RigidbodyConstraints2D.FreezeAll; }
        static void Loose(Rigidbody2D r, Rec q) { if (r == null) return; r.constraints = q.c; if (!q.loose) { r.velocity = q.v; r.angularVelocity = q.w; } }
        bool Dragged(PhysicalBehaviour p) { return drag != null && (p == drag || p.transform.root == drag.transform.root && p.GetComponent<LimbBehaviour>() != null && drag.GetComponent<LimbBehaviour>() != null); }
        void FixedUpdate()
        {
            if (me != this) return; tick++; left -= Time.fixedDeltaTime; if (left <= 0f || by == null || !by.Awake1) { Go(); return; } if (tick % 5 == 0) Mine();
            var t = Global.main.ToolControllerBehaviour != null ? Global.main.ToolControllerBehaviour.CurrentTool : null; drag = t != null && Input.GetMouseButton(0) ? t.ActiveSingleSelected : null; if (drag != null) foreach (var q in held) if (!q.Value.loose && q.Key != null) { var p = q.Key.GetComponent<PhysicalBehaviour>(); if (p != null && Dragged(p)) { q.Value.loose = true; q.Key.constraints = q.Value.c; } }
            Freeze(false); Rest(); Stilled.Keep(tick); Frost.Keep(); if (tick % 50 == 0) Fx.Sound(1100f, 1000f, .05f, 0f, .12f);
        }
        void LateUpdate() { var c = Camera.main; if (c == null) return; veil.transform.position = new Vector3(c.transform.position.x, c.transform.position.y, 0f); float s = c.orthographicSize * 6f; veil.transform.localScale = new Vector3(s, s, 1f); var k = veil.color; k.a = Mathf.MoveTowards(k.a, left < .4f ? 0f : .3f, Time.unscaledDeltaTime * 1.2f); veil.color = k; }
        void Go() { if (me != this) return; me = null; Fx.Sound(60f, 700f, .5f, .1f, .5f); Burst(); Again(); Stilled.Go(); Frost.Go(); HeldShot.Go(); HeldBeam.Go(); foreach (var s in smoke) if (s != null) s.Play(); Destroy(gameObject); }
        void OnDestroy() { if (me == this) { me = null; Burst(); Again(); Stilled.Go(); Frost.Go(); HeldShot.Go(); HeldBeam.Go(); } if (tex != null) Destroy(tex); }
    }

    public class Struck : MonoBehaviour
    {
        internal Rigidbody2D r; float next; static readonly ContactPoint2D[] p = new ContactPoint2D[2];
        void OnCollisionEnter2D(Collision2D c)
        {
            var o = c.rigidbody; if (o == null || r == null || o.bodyType != RigidbodyType2D.Dynamic || Time.time < next || Clock.Held(o)) return; Vector2 v = c.relativeVelocity, to = r.worldCenterOfMass - o.worldCenterOfMass; if (Vector2.Dot(v, to) < 0f) v = -v; if (v.magnitude < 1.6f) return; next = Time.time + .1f;
            var l = o.GetComponent<LimbBehaviour>(); float m = o.mass * (l != null ? 2.2f : 1f); Vector2 at = c.GetContacts(p) > 0 ? p[0].point : o.position; Clock.Struck1(r, Vector2.ClampMagnitude(v * m / Mathf.Max(.05f, r.mass), 16f), at);
        }
        void Shot(global::Shot s) { if (r != null) Clock.Struck1(r, s.normal.normalized * -Mathf.Min(9f, 1f + s.damage * .05f) * Mathf.Min(1f, .3f / Mathf.Max(.05f, r.mass)), s.point); }
    }

    public class Tape : MonoBehaviour
    {
        class Wound { internal Vector4[] a, b; internal float[] t; internal int n; internal float acid, rot, burn, key; }
        struct Snap { internal PhysicalBehaviour p; internal Rigidbody2D r; internal LimbBehaviour l; internal Vector2 at, v; internal float a, w, hp, blood, bleed; internal bool on, broken; internal Wound wd; }
        struct Mind { internal PersonBehaviour q; internal float con, shock, pain, air; internal bool live; }
        class Frame { internal Snap[] s = new Snap[64]; internal int n, m; internal Mind[] q = new Mind[8]; }
        const int Max = 230; static Tape me; readonly List<Frame> f = new List<Frame>(); readonly Stack<Frame> spare = new Stack<Frame>(); readonly Dictionary<LimbBehaviour, Wound> last = new Dictionary<LimbBehaviour, Wound>(); int tick; internal static bool Winding; static readonly List<PersonBehaviour> folk = new List<PersonBehaviour>();
        internal static void Ready() { if (me == null) me = new GameObject("Anomaly tape", typeof(Optout)).AddComponent<Tape>(); }
        internal static int Count { get { return me != null ? me.f.Count : 0; } }
        void OnDestroy() { if (me == this) { me = null; Winding = false; } }
        void FixedUpdate()
        {
            tick++; bool any = false; foreach (var g in Gifted.All) if (g is Keeper) any = true; if (!any) { f.Clear(); last.Clear(); return; } if (Winding || Clock.On || tick % 2 != 0) return; if (tick % 40 == 0) Stilled.Watch();
            Frame n = f.Count >= Max ? f[0] : spare.Count > 0 ? spare.Pop() : new Frame(); if (f.Count >= Max) f.RemoveAt(0); n.n = n.m = 0; folk.Clear();
            foreach (var p in Global.main.PhysicalObjectsInWorld)
            {
                if (p == null || p.rigidbody == null) continue; if (n.n == n.s.Length) System.Array.Resize(ref n.s, n.n * 2); var l = p.GetComponent<LimbBehaviour>(); var z = new Snap { p = p, r = p.rigidbody, l = l, at = p.transform.position, a = p.transform.eulerAngles.z, v = p.rigidbody.velocity, w = p.rigidbody.angularVelocity };
                if (l != null && l.Person != null && l.GetComponent<SiltLimb>() == null) { if (!folk.Contains(l.Person)) folk.Add(l.Person); z.on = !p.isDisintegrated && l.gameObject.activeSelf && Flesh.Of(l.Person).Joined(l); z.hp = l.Health; z.broken = l.Broken; z.bleed = l.CirculationBehaviour.BleedingRate; var q = l.GetOriginalBloodType(); z.blood = q != null ? l.CirculationBehaviour.GetAmount(q) : 0f; z.wd = Of(l); } n.s[n.n++] = z;
            }
            foreach (var q in folk) { if (n.m == n.q.Length) System.Array.Resize(ref n.q, n.m * 2); n.q[n.m++] = new Mind { q = q, con = q.Consciousness, shock = q.ShockLevel, pain = q.PainLevel, air = q.OxygenLevel, live = q.IsAlive() }; } f.Add(n);
        }
        Wound Of(LimbBehaviour l)
        {
            var h = l.SkinMaterialHandler; float key = h.currentDamagePointCount * 7.13f + h.AcidProgress * 31f + h.RottenProgress * 57f + l.PhysicalBehaviour.BurnProgress * 93f; if (h.bulletHolePoints != null) foreach (var q in h.bulletHolePoints) key += q.x * 1.7f + q.y * 2.3f + q.z; Wound w; if (last.TryGetValue(l, out w) && Mathf.Abs(w.key - key) < .004f) return w;
            w = new Wound { key = key, n = h.currentDamagePointCount, acid = h.AcidProgress, rot = h.RottenProgress, burn = l.PhysicalBehaviour.BurnProgress, a = h.damagePoints != null ? (Vector4[])h.damagePoints.Clone() : null, b = h.bulletHolePoints != null ? (Vector4[])h.bulletHolePoints.Clone() : null, t = h.damagePointTimeStamps != null ? (float[])h.damagePointTimeStamps.Clone() : null }; last[l] = w; return w;
        }
        internal static bool Show(int back, HashSet<PhysicalBehaviour> only)
        {
            if (me == null) return false; int i = me.f.Count - 1 - back; if (i < 0) return false; var n = me.f[i]; for (int pass = 0; pass < 9; pass++) { bool did = false; for (int k = 0; k < n.n; k++) { var z = n.s[k]; if (!z.on || z.l == null || only != null && !only.Contains(z.p)) continue; if (Flesh.Of(z.l.Person).Refit(z.l)) did = true; } if (!did) break; }
            for (int k = 0; k < n.n; k++)
            {
                var z = n.s[k]; if (z.p == null || z.r == null || z.p.isDisintegrated || only != null && !only.Contains(z.p) || z.r.bodyType == RigidbodyType2D.Static) continue; var t = z.p.transform; t.position = new Vector3(z.at.x, z.at.y, t.position.z); t.rotation = Quaternion.Euler(0f, 0f, z.a); z.r.position = z.at; z.r.rotation = z.a; z.r.velocity = z.v; z.r.angularVelocity = z.w; if (z.l == null || z.wd == null) continue;
                var l = z.l; l.Health = Mathf.Max(l.Health, z.hp); if (!z.broken && l.Broken) l.HealBone(); var c = l.CirculationBehaviour; if (z.bleed < c.BleedingRate) { c.HealBleeding(); c.BleedingRate = z.bleed; } var q = l.GetOriginalBloodType(); if (q != null) { float d = z.blood - c.GetAmount(q); if (d > .005f) c.AddLiquid(q, d); } Wound w; if (me.last.TryGetValue(l, out w) && w == z.wd) continue; me.last[l] = z.wd; var h = l.SkinMaterialHandler; w = z.wd;
                if (w.a != null && h.damagePoints != null) System.Array.Copy(w.a, h.damagePoints, Mathf.Min(w.a.Length, h.damagePoints.Length)); if (w.b != null && h.bulletHolePoints != null) System.Array.Copy(w.b, h.bulletHolePoints, Mathf.Min(w.b.Length, h.bulletHolePoints.Length)); if (w.t != null && h.damagePointTimeStamps != null) System.Array.Copy(w.t, h.damagePointTimeStamps, Mathf.Min(w.t.Length, h.damagePointTimeStamps.Length)); h.currentDamagePointCount = w.n; h.AcidProgress = w.acid; h.RottenProgress = w.rot; l.PhysicalBehaviour.BurnProgress = w.burn; if (w.burn < .01f) l.PhysicalBehaviour.Extinguish(); h.Sync();
            }
            for (int k = 0; k < n.m; k++) { var q = n.q[k]; if (q.q == null || only != null && (q.q.Limbs.Length == 0 || q.q.Limbs[0] == null || !only.Contains(q.q.Limbs[0].PhysicalBehaviour))) continue; if (q.live && !q.q.IsAlive()) Flesh.Of(q.q).Wake(); q.q.Consciousness = Mathf.Max(q.q.Consciousness, q.con); q.q.ShockLevel = Mathf.Min(q.q.ShockLevel, q.shock); q.q.PainLevel = Mathf.Min(q.q.PainLevel, q.pain); q.q.OxygenLevel = Mathf.Max(q.q.OxygenLevel, q.air); } return true;
        }
        internal static void Forget(int back) { if (me == null) return; for (int i = 0; i < back && me.f.Count > 0; i++) { me.spare.Push(me.f[me.f.Count - 1]); me.f.RemoveAt(me.f.Count - 1); } me.last.Clear(); }
    }
}
