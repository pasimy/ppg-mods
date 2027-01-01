
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Statue : MonoBehaviour
    {
        class Knot { internal LimbBehaviour l, up; internal FixedJoint2D j; } readonly List<Knot> knots = new List<Knot>(); readonly List<LimbBehaviour> stiff = new List<LimbBehaviour>(); PersonBehaviour who; LimbBehaviour mid; float stood; bool standing, over; int tick; static readonly RaycastHit2D[] ray = new RaycastHit2D[24];
        internal static void Set(PersonBehaviour q) { if (q == null || q.GetComponent<SiltBody>() != null) return; var s = q.GetComponent<Statue>(); if (s == null) s = q.gameObject.AddComponent<Statue>(); s.who = q; s.Begin(); }
        internal static void Release(PersonBehaviour q) { var s = q != null ? q.GetComponent<Statue>() : null; if (s != null) s.End(); }
        static bool Glass(LimbBehaviour l) { if (l == null || !l.gameObject.activeSelf || l.PhysicalBehaviour.isDisintegrated) return false; var p = Plate.On(l); return p != null && p.mat == "glass" && !p.Tough; }
        void Begin()
        {
            foreach (var l in who.Limbs)
            {
                if (!Glass(l)) continue; if (!stiff.Contains(l)) stiff.Add(l); l.Frozen = true; string n = l.gameObject.name; if (n.Contains("MiddleBody") || mid == null && n.Contains("Body")) mid = l; if (l.Joint == null || l.Joint.connectedBody == null) continue; var up = l.Joint.connectedBody.GetComponent<LimbBehaviour>(); if (!Glass(up)) continue; bool had = false; foreach (var k in knots) if (k.l == l) had = true; if (had) continue;
                var j = l.gameObject.AddComponent<FixedJoint2D>(); j.connectedBody = l.Joint.connectedBody; j.autoConfigureConnectedAnchor = true; j.enableCollision = false; j.frequency = 0f; knots.Add(new Knot { l = l, up = up, j = j });
            }
            if (mid != null) { stood = mid.transform.eulerAngles.z; Vector2 f; float low = float.MaxValue; foreach (var l in stiff) low = Mathf.Min(low, l.transform.position.y); standing = Mathf.Abs(Mathf.DeltaAngle(0f, stood)) < 32f && Foot(out f); }
        }
        bool Foot(out Vector2 at)
        {
            at = Vector2.zero; int n = 0; foreach (var l in stiff) if (Glass(l) && l.gameObject.name.Contains("Foot")) { at += (Vector2)l.transform.position; n++; } if (n == 0) return false; at /= n; int c = Physics2D.RaycastNonAlloc(at, Vector2.down, ray, .34f, SandWorld.SolidMask); for (int i = 0; i < c; i++) { var o = ray[i].collider; if (o == null || o.isTrigger) continue; var z = o.GetComponent<LimbBehaviour>(); if (z != null && z.Person == who) continue; return true; } return false;
        }
        bool Held { get { var t = Global.main != null && Global.main.ToolControllerBehaviour != null ? Global.main.ToolControllerBehaviour.CurrentTool : null; var a = t != null && Input.GetMouseButton(0) ? t.ActiveSingleSelected : null; return a != null && a.transform.root == who.transform.root; } }
        void FixedUpdate()
        {
            if (over) return; if (who == null) { Destroy(this); return; } if (Clock.Halt) return; tick++;
            for (int i = knots.Count - 1; i >= 0; i--) { var k = knots[i]; if (Glass(k.l) && Glass(k.up) && k.l.Joint != null) continue; if (k.j != null) Destroy(k.j); knots.RemoveAt(i); }
            for (int i = stiff.Count - 1; i >= 0; i--) { var l = stiff[i]; if (Glass(l)) { if (!l.Frozen) l.Frozen = true; continue; } if (l != null) l.Frozen = false; stiff.RemoveAt(i); } if (stiff.Count == 0) { End(); return; }
            Vector2 at; if (!standing || !Glass(mid)) return; float lean = Mathf.DeltaAngle(stood, mid.transform.eulerAngles.z); if (Mathf.Abs(lean) > 13f) { standing = false; return; } if (Held || !Foot(out at)) return; float turn = -lean * 3f;
            foreach (var l in stiff) { var r = l.PhysicalBehaviour.rigidbody; if (!r.simulated || !Tied(l)) continue; Vector2 d = r.worldCenterOfMass - at; Vector2 go = new Vector2(-d.y, d.x) * (turn * Mathf.Deg2Rad); r.velocity = new Vector2(Mathf.Lerp(r.velocity.x, go.x, .16f), r.velocity.y > .4f ? r.velocity.y : Mathf.Lerp(r.velocity.y, Mathf.Min(go.y, r.velocity.y), .16f)); r.angularVelocity = Mathf.Lerp(r.angularVelocity, turn, .16f); }
        }
        bool Tied(LimbBehaviour l) { for (int i = 0; i < 12; i++) { if (l == mid) return true; Knot a = null; foreach (var k in knots) if (k.l == l) { a = k; break; } if (a == null) { foreach (var k in knots) if (k.l == mid && k.up == l) return true; return false; } l = a.up; } return false; }
        void End() { if (over) return; over = true; foreach (var k in knots) if (k.j != null) Destroy(k.j); foreach (var l in stiff) if (l != null) l.Frozen = false; Destroy(this); }
        void OnDestroy() { if (!over) End(); }
    }

    public class HeldShot : MonoBehaviour
    {
        static readonly List<HeldShot> all = new List<HeldShot>(); static readonly Dictionary<BallisticsEmitter, uint> stilled = new Dictionary<BallisticsEmitter, uint>(); static bool listening; static readonly Sprite[] pics = new Sprite[3]; static readonly RaycastHit2D[] ray = new RaycastHit2D[24];
        BallisticsEmitter by; MonoBehaviour gun; Vector2 dir, from; float go, far, wait; bool off; SpriteRenderer sr, tail;
        internal static void Listen(bool on) { if (on == listening) return; listening = on; if (on) ModAPI.OnGunShot += Fired; else ModAPI.OnGunShot -= Fired; }
        static void Fired(object o, FirearmBehaviour f)
        {
            if (!Clock.On || f == null || f.BallisticsEmitter == null) return; Still(f.BallisticsEmitter); int n = Mathf.Clamp(f.BulletsPerShot, 1, 14); Vector2 p = f.BarrelPosition, d = f.BarrelDirection;
            for (int i = 0; i < n; i++) Make(f.BallisticsEmitter, f, p, (d + Random.insideUnitCircle * f.InitialInaccuracy).normalized);
        }
        internal static void Still(BallisticsEmitter e) { if (e == null || stilled.ContainsKey(e)) return; stilled[e] = e.MaxBallisticsIterations; e.MaxBallisticsIterations = 0; }
        internal static void Make(BallisticsEmitter e, MonoBehaviour gun, Vector2 p, Vector2 d)
        {
            for (int i = all.Count - 1; i >= 0; i--) if (all[i] == null) all.RemoveAt(i); if (all.Count > 160) { Destroy(all[0].gameObject); all.RemoveAt(0); }
            var ct = e != null ? e.Cartridge : null; if (ct == null && gun is FirearmBehaviour) ct = ((FirearmBehaviour)gun).Cartridge; var body1 = gun != null ? gun.GetComponent<Renderer>() : null; float long1 = body1 != null ? Mathf.Max(body1.bounds.size.x, body1.bounds.size.y) : 0f, dmg = ct != null ? ct.Damage : 40f;
            int big = gun is MachineGunBehaviour || dmg > 170f || long1 > 2.1f ? 2 : dmg > 75f || long1 > 1.25f ? 1 : 0; var pic = pics[big]; if (pic == null) pic = pics[big] = Round(big);
            var g = new GameObject("Held bullet", typeof(SpriteRenderer), typeof(Optout)); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); var h = g.AddComponent<HeldShot>(); h.by = e; h.gun = gun; h.dir = d; h.from = p; h.far = Random.Range(.9f, 1.75f); h.sr = g.GetComponent<SpriteRenderer>(); h.sr.sprite = pic; h.kind = big; h.sr.sortingLayerID = Fx.Layer; h.sr.sortingOrder = 25500;
            var z = new GameObject("trail", typeof(SpriteRenderer), typeof(Optout)); z.transform.SetParent(g.transform, false); h.tail = z.GetComponent<SpriteRenderer>(); h.tail.sprite = pic; h.tail.sortingLayerID = Fx.Layer; h.tail.sortingOrder = 25499; h.tail.color = new Color(1f, .95f, .8f, .28f);
            int n = Physics2D.RaycastNonAlloc(p, d, ray, h.far + .2f, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var c = ray[i].collider; if (c == null || c.isTrigger || c.transform.root == gun.transform.root) continue; h.far = Mathf.Min(h.far, Mathf.Max(.04f, ray[i].distance - .1f)); } all.Add(h); h.Place();
        }
        static Sprite Round(int k)
        {
            string[] a = k == 0 ? new[] { "abcde" } : k == 1 ? new[] { "aabbccd.", "bbccddee", "aaabbccd" } : new[] { "aaabbbbccc...", "abbbbcccccdd.", "bbccccddddeef", "abbbbcccccdd.", "aaaaabbbbb..." }; int h = a.Length, w = a[0].Length; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var p = new Color32[w * h];
            Color32[] tone = { new Color32(108, 68, 30, 255), new Color32(156, 104, 46, 255), new Color32(202, 152, 74, 255), new Color32(236, 196, 110, 255), new Color32(255, 230, 160, 255), new Color32(255, 246, 214, 255) }; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (a[y][x] != '.') p[(h - 1 - y) * w + x] = tone[a[y][x] - 'a'];
            t.SetPixels32(p); t.Apply(false, false); return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(1f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect);
        }
        int kind;
        void Place() { transform.position = from + dir * go; float l = Mathf.Min(go, kind == 2 ? 1.3f : .8f) / ((kind == 0 ? 5f : kind == 1 ? 8f : 13f) * ModAPI.PixelSize); tail.transform.localScale = new Vector3(Mathf.Max(.01f, l), .5f, 1f); }
        void Update()
        {
            if (!off) { if (go < far) { go = Mathf.MoveTowards(go, far, Mathf.Max(.25f, (far - go) * 13f) * Time.deltaTime); Place(); } return; }
            wait -= Time.deltaTime; if (wait > 0f) return; if (gun != null && by != null) { Backstop.Open(); by.Emit(transform.position, dir); } all.Remove(this); Destroy(gameObject);
        }
        internal static void Go() { Listen(false); foreach (var k in stilled) if (k.Key != null) k.Key.MaxBallisticsIterations = k.Value; stilled.Clear(); foreach (var h in all) if (h != null) { h.off = true; h.wait = Random.Range(0f, .05f); } }
    }
}
