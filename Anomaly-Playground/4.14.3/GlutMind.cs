
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class Glut
    {
        internal class Trait { internal string name, note, from; internal Color32 lo, hi; internal int cd; internal float a, b; internal Trait(string n, string f, string d, int c, float r0, float r1, Color32 l, Color32 h) { name = n; from = f; note = d; cd = c; a = r0; b = r1; lo = l; hi = h; } }
        static Color32 C3(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        internal static readonly Dictionary<string, Trait> Kinds = new Dictionary<string, Trait>
        {
            { "spear", new Trait("Blood spears", "people", "From people. Spears of blood that go straight through, and bring some back", 170, 60, 520, C3(70, 0, 8), C3(214, 30, 30)) },
            { "volt", new Trait("Discharge", "machines", "From androids and generators. Lightning into everybody near", 260, 0, 340, C3(40, 66, 104), C3(170, 214, 255)) },
            { "fire", new Trait("Burning fuel", "fuel", "From fuel and barrels. Spits burning lumps", 210, 120, 560, C3(120, 20, 14), C3(240, 150, 60)) },
            { "bomb", new Trait("Live lump", "explosives", "From explosives. Spits a lump that sticks, and then goes off", 230, 190, 640, C3(110, 30, 14), C3(255, 190, 60)) },
            { "glass", new Trait("Spit glass", "glass", "From glass. A mouthful of shards", 150, 60, 620, C3(60, 120, 98), C3(204, 255, 230)) },
            { "sand", new Trait("Spit sand", "Silt", "From Silt. A long blast of sand", 220, 0, 330, C3(120, 92, 52), C3(232, 204, 146)) },
            { "stone", new Trait("Throw slabs", "stone", "From stone and brick. It grows slabs that take the hits, and can throw them", 150, 90, 560, C3(78, 74, 68), C3(164, 156, 142)) },
            { "acid", new Trait("Spit acid", "acid", "From acid and poison. Eats through skin and flesh", 200, 60, 520, C3(120, 108, 30), C3(226, 220, 90)) },
            { "mender", new Trait("Close wounds", "medicine", "From healing syringes. Grows itself back", 600, 0, 0, C3(96, 112, 70), C3(200, 226, 160)) },
            { "rage", new Trait("Tantrum", "adrenaline", "From adrenaline. Fast, and everything swings", 420, 0, 300, C3(150, 20, 10), C3(255, 150, 90)) },
            { "hooks", new Trait("Black hooks", "Pitch", "From Pitch. Hooks people from across the room and yanks them in", 240, 120, 560, C3(10, 10, 14), C3(74, 78, 100)) },
            { "heavy", new Trait("Body slam", "heavy things", "From very heavy things. Jumps and lands on the floor with all of it", 300, 0, 220, C3(60, 64, 70), C3(206, 214, 222)) },
        };
        internal readonly Dictionary<string, int> lv = new Dictionary<string, int>(); internal readonly List<string> tr = new List<string>(); readonly Dictionary<string, int> tc = new Dictionary<string, int>();
        int Level(string k) { int n; return lv.TryGetValue(k, out n) ? n : 0; } bool Ready(string k) { int n; return !tc.TryGetValue(k, out n) || n <= tick; }
        internal void Learn(string k)
        {
            if (!Kinds.ContainsKey(k)) return; int n = Level(k); lv[k] = Mathf.Min(8, n + 1); if (n == 0) { tr.Add(k); tc[k] = tick + 30; Say("It has taken something from " + Kinds[k].from + ": " + Kinds[k].name); } show = tick + (n > 0 ? 34 : 70); if (k == "stone") plT = 0; Tell();
        }

        struct Mouth { internal Vector2 p, at, d, to; internal float a; } Mouth Maw2(Vector2 to) { var m = new Mouth { p = Pos, to = to }; Vector2 d = to - m.p; m.a = Mathf.Atan2(d.y, d.x); m.d = new Vector2(Mathf.Cos(m.a), Mathf.Sin(m.a)); m.at = m.p + m.d * R * .9f; return m; }
        string blast; int blastT; Vector2 blastD;
        internal bool Use1(string k, Vector2 to)
        {
            if (dead || !tr.Contains(k) || !Ready(k)) return false; int L = Level(k); var z = Kinds[k]; var m = Maw2(to); tc[k] = tick + (int)(z.cd * (1f - .09f * (L - 1))); neck = .5f; mt = 1f; aim = m.a; show = tick + 24;
            if (k == "spear") for (int i = 0; i < 1 + L; i++) { float a = m.a + (i - L * .5f) * .09f; Gob.Make(this, "spear", m.at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 24f, 60); }
            else if (k == "glass") { int n = 2 + L * 2; for (int i = 0; i < n; i++) { float a = m.a + (i - (n - 1) * .5f) * .05f + Rnd(-.03f, .03f); Gob.Make(this, "glass", m.at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rnd(22f, 27f), 70); } }
            else if (k == "fire") { int n = Mathf.Min(6, L); for (int i = 0; i < n; i++) Lob("burn", m, (i - (n - 1) * .5f) * .14f, 15f + i); }
            else if (k == "bomb") for (int i = 0; i < 1 + L / 2; i++) Lob("bomb", m, (i - L / 2 * .5f) * .16f, 17f);
            else if (k == "acid") for (int i = 0; i < 1 + L; i++) Lob("acid", m, Rnd(-.14f, .14f), Rnd(14f, 20f));
            else if (k == "sand") { blast = k; blastT = tick + 26 + L * 14; blastD = to; }
            else if (k == "mender") heal = tick + 90 + L * 70;
            else if (k == "rage") { fast = tick + 80 + L * 40; flail = tick + 50 + L * 34; Shake(12f, m.p); }
            else if (k == "heavy") { slam = tick + 140; rb.velocity = new Vector2(m.d.x * 6f, 13f) * V; foreach (var t in T) if (t.it == null) { t.on = 0; t.cd = tick + 60; } }
            else if (k == "volt") { int n = 0; foreach (var q in Pitch.People()) { var c = Pitch.Trunk(q); if (c == null || n > L || ((Vector2)c.transform.position - m.p).magnitude > (300f + L * 45f) * U) continue; n++; sparks.Add(new Spark { a = m.p, on = c.transform, t = tick + 14 }); c.PhysicalBehaviour.Charge = 25f + 12f * L; Beast.Ouch(c, 6f + 3f * L, c.transform.position, false); q.SeizureTime = Mathf.Max(q.SeizureTime, 1.5f); foreach (var l in q.Limbs) if (l != null && l.PhysicalBehaviour.rigidbody.simulated) l.PhysicalBehaviour.rigidbody.velocity += Random.insideUnitCircle * 4f; } for (int i = n; i < 5; i++) sparks.Add(new Spark { a = m.p, b = m.p + new Vector2(Rnd(-200f, 200f), Rnd(-120f, 160f)) * U, t = tick + 9 }); Shake(9f, m.p); }
            else if (k == "stone") { if (slabs == 0) { tc[k] = tick + 30; if (led || mineT > tick) Say("The slabs are still growing back"); return false; } for (int i = 0; i < slabs; i++) { float a = m.a + (i - (slabs - 1) * .5f) * .13f; Rock(m.p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (R + .22f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rnd(20f, 26f) * V + Vector2.up * 1.6f); } slabs = 0; plT = tick; Shake(9f, m.p); }
            else if (k == "hooks") { int n = 0; foreach (var q in Pitch.People()) { var c = Pitch.Trunk(q); if (c == null || n > L || ((Vector2)c.transform.position - to).magnitude > (150f + L * 50f) * U || ((Vector2)c.transform.position - m.p).magnitude > 620f * U) continue; var h = Take(c.PhysicalBehaviour.rigidbody, true); if (h == null) break; n++; Vector2 v = (m.p - (Vector2)c.transform.position).normalized * 15f * V + Vector2.up * 2.4f; foreach (var l in q.Limbs) if (l != null && l.PhysicalBehaviour.rigidbody.simulated) l.PhysicalBehaviour.rigidbody.velocity = v; } if (n == 0) { tc[k] = tick + 20; if (led || mineT > tick) Say(Hands >= Arms1 ? "It has its arms full" : "Point at somebody"); return false; } }
            return true;
        }
        void Lob(string w, Mouth m, float off, float v) { float d = (m.to - m.at).magnitude / U, t = Mathf.Clamp(d / v, 10f, 60f), a = m.a + off, s = Mathf.Min(v, d / t); Gob.Make(this, w, m.at, new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s + .14f * t), 260); }
        void Rock(Vector2 at, Vector2 v) { var a = ModAPI.FindSpawnable("Brick"); if (a == null || a.Prefab == null) return; var go = Instantiate(a.Prefab, at, Quaternion.Euler(0f, 0f, Rnd(0f, 360f))); go.name = "Slab"; var r = go.GetComponent<Rigidbody2D>(); if (r != null) { r.velocity = v; r.angularVelocity = Rnd(-500f, 500f); } foreach (var c in go.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(c, shell, true); }


        Vector2 Long(Held h) { var s = h.o.GetComponent<SpriteRenderer>(); if (s == null || s.sprite == null) return new Vector2(0f, .3f); float w = s.sprite.rect.width / s.sprite.pixelsPerUnit, t = s.sprite.rect.height / s.sprite.pixelsPerUnit; return w > t ? new Vector2(w * .5f, 0f) : new Vector2(0f, t * .5f); }
        Vector2 Front(Held h) { var q = h.ph.Properties; if (h.kind == "blade" && q != null && q.SharpAxes != null && q.SharpAxes.Length > 0) { var a = q.SharpAxes[0]; return a.Axis.normalized * ((a.LooseUpperLimit ? a.UpperLimit : a.LowerLimit) < 0f ? -1f : 1f); } return Long(h).normalized; }
        Vector2 Grip1(Held h) { if (h.kind == "gun") return Vector2.zero; return -Front(h) * Long(h).magnitude * .8f; }
        void Sent(string kind, Vector2 to) { int n = 0; foreach (var h in hs) if (h.part && h.kind == kind && h.st == 0 && h.cd <= tick) { h.st = 1; h.t = -n * 3; h.to = to + (n > 0 ? Random.insideUnitCircle * .2f : Vector2.zero); n++; } }
        int fireT;
        void Parts1()
        {
            int all = Parts2, n = -1; Vector2 p = Pos; bool auto = !led && mineT <= tick, eager = auto && hunt && plan != "lurk" && plan != null; LimbBehaviour foe = null; if (auto && tick % 5 == 0 || eager) foe = Foe(p, R + 320f * U);
            foreach (var h in hs.ToArray())
            {
                if (!h.part || h.o == null) continue; n++; var o = h.o; var t = h.o.transform; float u = all > 1 ? n / (all - 1f) - .5f : 0f, b = Mathf.PI * .5f - Mathf.Sign(face) * .5f - u * Mathf.Min(3.6f, .5f + all * .36f) + Mathf.Sin(tick * .027f + h.k) * .16f, l = R + (62f + 14f * Mathf.Sin(tick * .04f + h.k) + n % 2 * 26f) * U; Vector2 home = p + new Vector2(Mathf.Cos(b), Mathf.Sin(b) * .9f) * l, at = o.position, T1 = tg1; Vector2 front; float want, turn;
                if (h.kind == "gun")
                {
                    var g = o.GetComponent<FirearmBehaviour>(); front = g != null ? g.BarrelDirection : (Vector2)t.right * Mathf.Sign(t.lossyScale.x); Vector2 d = T1 - at; want = Mathf.Atan2(d.y, d.x); turn = Wrap(want - Mathf.Atan2(front.y, front.x)); o.angularVelocity = Mathf.Clamp(turn * Mathf.Rad2Deg * 12f, -900f, 900f); o.velocity = Vector2.ClampMagnitude(home - at, .8f) * 11f;
                    bool go = fireT > tick || eager && foe != null && plan != "stalk"; if (go && h.cd <= tick && Mathf.Abs(turn) < .2f && Vector2.Dot((at - p).normalized, d.normalized) > -.3f && d.magnitude > .4f) { h.cd = tick + (int)(auto ? Rnd(28f, 70f) : Rnd(8f, 16f)); o.gameObject.SendMessage("Use", new ActivationPropagation(), SendMessageOptions.DontRequireReceiver); o.velocity -= d.normalized * 3f; } continue;
                }
                front = t.TransformDirection(Front(h)); if (eager && foe != null && h.st == 0 && h.cd <= tick) { h.st = 1; h.t = 0; h.to = foe.transform.position; }
                Vector2 dir = (h.st > 0 ? h.to : T1) - at; if (dir.sqrMagnitude < .01f) dir = at - p; want = Mathf.Atan2(dir.y, dir.x);
                if (h.st == 0) { o.velocity = Vector2.ClampMagnitude(home - at, .8f) * 10f; if (h.kind == "blade" && Pitch.Lodged(h.ph) && ++h.gc > 0 && tick % 20 == 0) Pitch.Unlodge(h.ph); }
                else
                {
                    h.t++; Vector2 aim1 = h.to - p; float far = Mathf.Min(aim1.magnitude, R + 330f * U); Vector2 X = p + aim1.normalized * far, line = aim1.normalized;
                    if (h.t < 0) o.velocity = Vector2.ClampMagnitude(home - at, .8f) * 10f;
                    else if (h.kind == "blade") { want = Mathf.Atan2(X.y - at.y, X.x - at.x); if (h.t < 9) o.velocity = Vector2.ClampMagnitude(p + line * (R + 40f * U) - at, 1f) * 8f; else if (h.t < 24) { Vector2 e = X - at; if (h.t == 9) h.k = Mathf.Atan2(e.y, e.x); want = h.k; Vector2 e1 = new Vector2(Mathf.Cos(h.k), Mathf.Sin(h.k)); o.velocity = e1 * 18f; if (Pitch.Lodged(h.ph) || Vector2.Dot(e, e1) < -.1f) h.t = 24; } else if (h.t < 36) { if (!Pitch.Lodged(h.ph)) h.t = 36; } else { if (h.t == 36) Pitch.Unlodge(h.ph); o.velocity = Vector2.ClampMagnitude(home - at, .8f) * 12f; if (h.t > 48) { h.st = 0; h.cd = tick + (int)(auto ? Rnd(26f, 90f) : 4f); } } }
                    else { float s = X.x < p.x ? -1f : 1f, a1 = Mathf.Atan2(line.y, line.x), a; if (h.t < 14) { a = a1 + s * 2.4f * h.t / 14f; o.velocity = Vector2.ClampMagnitude(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (R + .75f) - at, 1f) * 12f; } else if (h.t < 23) { float q = (h.t - 14) / 9f; a = a1 + s * 2.4f * (1f - q * q); float r = R + .75f + Mathf.Max(0f, far - R - .75f) * q; o.velocity = Vector2.ClampMagnitude(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r - at, .5f) * 50f; if (h.t == 21 && Bunker.me != null && o.mass > .8f) { Vector2 z; if (Hits(at, at + o.velocity.normalized * .35f, out z)) { Bunker.me.Bite(z, .16f, -line, 3); Shake(8f, z); } } } else { o.velocity = Vector2.ClampMagnitude(home - at, .8f) * 8f; if (h.t > 44) { h.st = 0; h.cd = tick + (int)(auto ? Rnd(60f, 140f) : 10f); } } want = Mathf.Atan2(at.y - p.y, at.x - p.x); }
                }
                turn = Wrap(want - Mathf.Atan2(front.y, front.x)); o.angularVelocity = Mathf.Clamp(turn * Mathf.Rad2Deg * 22f, -1500f, 1500f);
            }
            int mp = Mathf.Min(12, Level("stone") * 2); if (slabs < mp && tick - plT > Mathf.Max(60, 260 - Level("stone") * 24)) { slabs++; plT = tick; } if (slabs > mp) slabs = mp;
        }
        LimbBehaviour Foe(Vector2 at, float far) { LimbBehaviour b = null; foreach (var q in Pitch.People()) { if (!q.IsAlive() || Has(null, q) != null) continue; var c = Pitch.Trunk(q); if (c == null) continue; float d = ((Vector2)c.transform.position - at).magnitude; if (d < far) { far = d; b = c; } } return b; }

        struct Spark { internal Vector2 a, b; internal Transform on; internal int t; } readonly List<Spark> sparks = new List<Spark>();
        void Sparks()
        {
            for (int i = sparks.Count - 1; i >= 0; i--) { var s = sparks[i]; if (s.t < tick || s.on == null && !ReferenceEquals(s.on, null)) { sparks.RemoveAt(i); continue; } Vector2 a = Pos, b = s.on != null ? (Vector2)s.on.position : s.b, d = b - a; int n = Mathf.Clamp((int)(d.magnitude / Px / 5f), 3, 40); Vector2 u = new Vector2(-d.y, d.x).normalized, last = a; for (int q = 1; q <= n; q++) { Vector2 c = a + d * (q / (float)n) + (q < n ? u * Rnd(-.09f, .09f) : Vector2.zero); int m = 1 + (int)((c - last).magnitude / Px); for (int z = 0; z <= m; z++) { Vector2 e = Vector2.Lerp(last, c, z / (float)m); Disc(e + new Vector2(0f, Px), .5f, C3(110, 160, 230)); Disc(e, .5f, C3(226, 240, 255)); } last = c; } }
        }
        readonly Dictionary<Rigidbody2D, int> struck = new Dictionary<Rigidbody2D, int>();
        void Smack(Vector2 at, float r, Vector2 v, float d) { int n = Physics2D.OverlapCircleNonAlloc(at, r, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var o = near[i].attachedRigidbody; if (o == null || o == rb || o.bodyType != RigidbodyType2D.Dynamic || o.constraints == RigidbodyConstraints2D.FreezeAll) continue; var l = near[i].GetComponent<LimbBehaviour>(); if (Has(o, l != null ? l.Person : null) != null) continue; int w; if (struck.TryGetValue(o, out w) && w > tick) continue; struck[o] = tick + 12; o.velocity += v * Mathf.Min(1f, 1f / Mathf.Max(.3f, o.mass)); if (l != null) Beast.Ouch(l, d, at, false); } }
        void Things()
        {
            Vector2 p = Pos; if (struck.Count > 200) struck.Clear();
            if (flail > tick) { int i = 0; foreach (var t in T) { if (t.i >= nT || t.it != null || i > 9) continue; if (i % 3 == 2 && t.on == 1) { i++; continue; } float a = t.a + tick * (.42f + i % 3 * .06f) * (i % 2 == 1 ? 1f : -1f), l = R + (70f + 70f * Mathf.Abs(Mathf.Sin(tick * .11f + i)) + mass * 24f) * U; t.on = 3; t.wh = tick; t.cd = tick + 3; t.at = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l; float g = Under(t.at.x); if (t.at.y < g && t.at.y > g - 1f) t.at.y = g + .03f; Smack(t.at, 14f * U, new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (i % 2 == 1 ? 1f : -1f) * 5f + Vector2.up * 1.6f, 8f); i++; } }
            foreach (var t in T) if (t.on == 3 && t.wh < tick - 7) t.on = 0;
            if (blast != null) { if (blastT < tick) blast = null; else { if (led || mineT > tick) blastD = Mouse; else blastD = tg1; var m = Maw2(blastD); aim = m.a; neck = .6f; mt = 1f; var w = SandWorld.Get(); if (w.live.Count < 4400) for (int i = 0; i < 3; i++) { float a = m.a + Rnd(-.2f, .2f); w.Spawn(m.at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rnd(8f, 13f), 2f, SandGrid.Tone(Random.Range(3, 11)), null); } int n = Physics2D.OverlapCircleNonAlloc(m.at + m.d * 1.6f, 1.7f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var o = near[i].attachedRigidbody; if (o == null || o == rb || o.bodyType != RigidbodyType2D.Dynamic || o.mass < .03f) continue; Vector2 d = o.position - m.at; if (Vector2.Dot(d.normalized, m.d) < .9f) continue; o.velocity += m.d * .7f * Mathf.Min(1f, .5f / o.mass); var l = near[i].GetComponent<LimbBehaviour>(); if (l != null && tick % 9 == 0) Beast.Ouch(l, 2.5f, l.transform.position, false); } } }
            if (lv.ContainsKey("volt") && tick % 37 == 0) sparks.Add(new Spark { a = p, b = p + Random.insideUnitCircle * R * 1.4f, t = tick + 4 });
        }


        internal bool led; internal Vector2 ledTo; int mineT; internal bool hunt = true; Vector2 tg1; float lost; Vector2 threat;
        internal void Lead(Vector2 m) { led = true; ledTo = m; mineT = tick + 200; }
        internal bool ridden; internal Vector2 steer; int crack;
        internal void Quiet1() { plan = null; foreach (var h in hs) { h.reel = false; h.ammo = false; } cur = null; led = false; }
        internal void Loosen() { steer = Vector2.zero; cur = null; mineT = tick + 30; plan = null; }
        internal float Wait(string k, int cd) { int n; return tc.TryGetValue(k, out n) && n > tick ? Mathf.Clamp01((n - tick) / (float)cd) : 0f; }
        internal void Act(int s, int k, Vector2 m) { int a = slot, b = item; slot = s; item = k; Do(m); slot = a; item = b; }
        internal void Eaten1(int i, Vector2 m) { if (i >= tr.Count) return; string k = tr[i]; if (!Use1(k, m) && !Ready(k) && k != "stone" && k != "hooks") Say(Kinds[k].name + ": not ready yet"); }
        internal void Arms3(Vector2 m) { bool any = false; foreach (var h in hs) if (h.part) any = true; if (!any) { Say("Eat a gun, a blade or something heavy first"); return; } fireT = tick + 30; Sent("blade", m); Sent("club", m); }
        internal void Hand1(Vector2 m)
        {
            Vector2 p = Pos; if ((m - p).magnitude < 470f * U * Far + R) { var o = Under1(m, .5f); if (o != null) { var l = o.GetComponent<LimbBehaviour>(); var had = Has(o, l != null ? l.Person : null); if (had != null && had.part) return; cur = had != null ? had : Take(o, false); if (cur == null) Say("It has its arms full. " + Arms1 + " things at once, more when it grows"); else { cur.reel = false; cur.ammo = false; } return; } }
            if (crack > tick) return; crack = tick + 16; Vector2 d = m - p; foreach (var t in T) if (t.i < nT && t.it == null && t.on != 3) { t.on = 3; t.wh = tick; t.at = p + d.normalized * Mathf.Min(d.magnitude, 380f * U * Far + R); t.cd = tick + 14; Smack(t.at, 20f * U, d.normalized * 6f + Vector2.up * 1.3f, 9f); return; }
        }
        internal void Open1(Vector2 v) { if (cur == null) return; var h = cur; cur = null; if (v.magnitude > 3f) { Let(h, Vector2.ClampMagnitude(v * 1.5f, 22f) + Vector2.up * .7f); neck = .3f; } }
        internal void Feed1(Vector2 m, bool down, bool first)
        {
            if (!down) { foreach (var h in hs) h.reel = false; return; } bool busy = false; foreach (var h in hs) if (h.reel) busy = true; if (busy) return; var o = first ? Under1(m, .5f) : null; if (o == null) foreach (var h in hs) if (!h.part) { h.reel = true; if (cur == h) cur = null; return; } if (o == null) o = Under1(m, .5f); if (o == null || (o.position - Pos).magnitude > 470f * U * Far + R) o = Under1(Pos, R + 130f * U); if (o == null) return; var l = o.GetComponent<LimbBehaviour>(); var had = Has(o, l != null ? l.Person : null); if (had != null && had.part) return; var g = Take(o, true); if (g != null && cur == g) cur = null;
        }
        Way Told() { if (ridden) { Vector2 mm = Mouse; tg1 = mm; mineT = tick + 20; bool eat = false; foreach (var h in hs) if (h.reel) eat = true; if (!eat) aim += Wrap(Mathf.Atan2(mm.y - Pos.y, mm.x - Pos.x) - aim) * .18f; return new Way { d = steer.normalized, v = steer.sqrMagnitude > .01f ? 9.5f : 0f }; }
            Vector2 p = Pos, m = Mouse, d = m - p; tg1 = m; bool rl = false; foreach (var h in hs) if (h.reel) rl = true; if (!rl) aim += Wrap(Mathf.Atan2(d.y, d.x) - aim) * .18f; return new Way { d = d.normalized, v = led && d.magnitude > .3f ? 9.5f : 0f }; }
        Rigidbody2D Under1(Vector2 m, float r) { int n = Physics2D.OverlapCircleNonAlloc(m, r, near, SandWorld.SolidMask); Rigidbody2D b = null; float bd = 1e9f; for (int i = 0; i < n; i++) { var o = near[i].attachedRigidbody; if (o == null || !CanEat(o)) continue; float d = (near[i].ClosestPoint(m) - m).magnitude; if (d < bd) { bd = d; b = o; } } return b; }

        static readonly string[] Cols = { "Body", "Arms", "Mouth", "Eaten", "More eaten" }; string[][] names; string[][] notes; internal int slot = 2, item;
        static readonly string[] B1 = { "Be it", "Pounce", "Thrash", "Roar", "Hunt" }, B2 = { "Take control: walk it about, grab, throw and eat with the mouse. F on it does this too", "Throws itself at the mouse", "Every arm it has, all at once", "They hear it. Anybody near is thrown off their feet", "On: it goes after people by itself. Off: it waits to be told" }, A1 = { "Grab", "Throw", "Let go", "Stab", "Swing", "Open fire" }, A2 = { "Takes hold of whatever the mouse is on. It follows the mouse. Use it again to throw that. With nothing there it cracks like a whip", "Everything it is holding, at the mouse", "Puts everything down, and what it wears as well", "Every blade it has swallowed", "Everything heavy it has swallowed", "Every gun it has swallowed" }, M1 = { "Eat" }, M2 = { "Drags what the mouse is on into its mouth. What it eats is what it can do" };
        void Tell()
        {
            var a = new List<string>(); var b = new List<string>(); var c = new List<string>(); var d = new List<string>(); for (int i = 0; i < tr.Count; i++) { var z = Kinds[tr[i]]; (i < 8 ? a : c).Add(z.name); (i < 8 ? b : d).Add(z.note + (lv[tr[i]] > 1 ? ". Strength " + lv[tr[i]] : "")); } names = new[] { B1, A1, M1, a.ToArray(), c.ToArray() }; notes = new[] { B2, A2, M2, b.ToArray(), d.ToArray() }; if (item >= names[slot].Length) { slot = 2; item = 0; }
        }
        public bool Here { get { return this != null && !dead; } } public string Title { get { return "Glut"; } } public string Count { get { return Mathf.RoundToInt(mass / 3.4f * 100f) + "% grown"; } } public string[] Parts { get { return Cols; } } public string[][] Names { get { if (names == null) Tell(); return names; } } public string[][] Notes { get { if (names == null) Tell(); return notes; } } public int Picked(int s) { return s == slot ? item : -1; } public SpriteRenderer Like { get { return sr; } } public bool Dark { get { return true; } }
        public bool IsOn(int s, int k) { return s == 0 && k == 4 && hunt || s == 0 && k == 2 && flail > tick || s == 0 && k == 0 && ridden || s == 1 && k == 0 && cur != null; }
        public void Choose(int s, int k) { slot = s; item = k; } public long Stamp { get { return ((((Mathf.RoundToInt(mass * 30f) * 7L + slot) * 31 + item) * 2 + (hunt ? 1 : 0)) * 2 + (flail > tick ? 1 : 0)) * 2 + (cur != null ? 1 : 0) + tr.Count * 1000003L; } }
        public void Fire(int s) { if (Points) GlutKeys.Aim(this); else Do(Mouse); }
        internal bool Points { get { return !(slot == 0 && item != 1 || slot == 1 && item == 2 || slot > 2 && Trait1 == "mender"); } } string Trait1 { get { int i = (slot == 4 ? 8 : 0) + item; return i < tr.Count ? tr[i] : ""; } }
        internal float Tall { get { return R + .1f; } }
        internal void Swap() { if (names == null) Tell(); item++; for (int i = 0; i < 6 && item >= names[slot].Length; i++) { slot = (slot + 1) % 5; item = 0; } SandWord.Say(names[slot][item], transform, sr, R + .1f); }
        internal void Do(Vector2 m)
        {
            if (dead) return; mineT = tick + 200; tg1 = m; Vector2 p = Pos, d = m - p; float q = Mathf.Max(.01f, d.magnitude / U); Vector2 u = d.normalized;
            if (slot > 2) { string k = Trait1; if (k != "" && !Use1(k, m) && !Ready(k) && k != "stone" && k != "hooks") Say(Kinds[k].name + ": not ready yet"); return; }
            if (slot == 2) { var o = Under1(m, .28f); if (o == null) foreach (var h in hs) if (!h.part) { o = h.o; break; } if (o == null) o = Under1(p, R + 130f * U); if (o == null) { Say("Nothing there to eat"); return; } if (cur != null && cur.o == o) cur = null; if (Take(o, true) == null) Say("It has its arms full. " + Arms1 + " things at once, more when it grows"); return; }
            if (slot == 1)
            {
                if (item == 0) { if (cur != null) { var h = cur; Let(h, (m - h.o.position).normalized * (h.who != null ? 24f : 30f) * V * .8f); neck = .5f; return; } var o = Under1(m, .28f); if (o != null) { cur = Take(o, false); if (cur == null) Say("It has its arms full"); else { cur.reel = false; if (cur.part) cur = null; } return; } foreach (var t in T) if (t.i < nT && t.it == null && t.on != 3) { t.on = 3; t.wh = tick; t.at = p + u * Mathf.Min(d.magnitude, 380f * U + R); t.cd = tick + 14; Smack(t.at, 20f * U, u * 6f + Vector2.up * 1.3f, 9f); break; } return; }
                if (item == 1) { int n = 0; foreach (var h in hs.ToArray()) if (!h.part) { Let(h, (m - h.o.position).normalized * 27f * V * .85f + Vector2.up * 1.3f); n++; } if (n == 0) Say("It is not holding anything"); else { neck = .5f; Shake(8f, p); } return; }
                if (item == 2) { foreach (var h in hs.ToArray()) Let(h); return; } string w = item == 3 ? "blade" : item == 4 ? "club" : "gun"; bool any = false; foreach (var h in hs) if (h.part && h.kind == w) any = true; if (!any) { Say(w == "gun" ? "It has not eaten a gun" : w == "blade" ? "It has not eaten anything sharp" : "It has not eaten anything to swing"); return; } if (w == "gun") fireT = tick + 50; else Sent(w, m); return;
            }
            if (item == 0) { GlutPilot.Take(this); return; }
            if (item == 1 && Ready("pounce")) { tc["pounce"] = tick + 44; Lunge(u, Mathf.Min(23f, 9f + q * .03f)); }
            else if (item == 2 && Ready("flail")) { tc["flail"] = tick + 110; flail = tick + 54; Sent("blade", m); Sent("club", m); }
            else if (item == 3 && Ready("roar")) { tc["roar"] = tick + 240; mt = 1f; roar = tick + 50; neck = .4f; Shake(18f, p); foreach (var w in Pitch.People()) { var c = Pitch.Trunk(w); if (c == null) continue; float f = ((Vector2)c.transform.position - p).magnitude / U; if (f > 520f) continue; w.ShockLevel += .3f; foreach (var l in w.Limbs) if (l != null && l.PhysicalBehaviour.rigidbody.simulated) l.PhysicalBehaviour.rigidbody.velocity += new Vector2(Mathf.Sign(l.transform.position.x - p.x) * 7f, 3f) * V * (1f - f / 640f); } }
            else if (item == 4) { hunt = !hunt; plan = null; Say(hunt ? "It goes looking for people" : "It waits to be told"); }
        }
        void Lunge(Vector2 u, float v) { lunge = tick + 24; foreach (var t in T) if (t.it == null && Random.value < .75f) { t.on = 0; t.cd = tick + (int)Rnd(8f, 20f); } rb.velocity = u * v * V + Vector2.up * .7f; aim = Mathf.Atan2(u.y, u.x); neck = .9f; mt = 1f; }


        string plan; int sT, planE, think; PersonBehaviour prey; Rigidbody2D thing; string lastPlan; float nest; bool nested; static PhysicalBehaviour[] all1 = new PhysicalBehaviour[0]; static float allAt = -9f;
        static PhysicalBehaviour[] Loose() { if (Time.time - allAt > 1.5f) { allAt = Time.time; all1 = FindObjectsOfType<PhysicalBehaviour>(); } return all1; }
        void Plan(string k, int t) { lastPlan = plan; plan = k; sT = 0; planE = tick + t; }
        float Roof(float X) { Vector2 a = new Vector2(X, Pos.y), z; if (Inside && Hits(a, a + Vector2.up * 14f, out z)) return z.y - R - 26f * U; float g; return (Pitch.Floor(a, out g) ? g : a.y) + R + .35f; }
        static bool Looks(PersonBehaviour q, Vector2 at) { var c = Pitch.Trunk(q); if (c == null || q.Consciousness < .5f) return false; Vector2 o = c.transform.position; return Mathf.Sign(at.x - o.x) == Mathf.Sign(q.transform.lossyScale.x) && Mathf.Abs(at.x - o.x) < 6f && Mathf.Abs(at.y - o.y) < 3.6f; }
        Way Go(Vector2 to, float v) { Vector2 d = to - Pos; float q = d.magnitude / U; return new Way { d = d.normalized, v = q < 16f ? 0f : Mathf.Min(v, 1f + q * .05f) }; }
        Way Mind()
        {
            Vector2 p = Pos; float r = R; lost *= .99f; sT++; var men = new List<PersonBehaviour>(); foreach (var q in Pitch.People()) if (q.IsAlive() && Pitch.Trunk(q) != null) men.Add(q); System.Func<PersonBehaviour, Vector2> X = q => Pitch.Trunk(q).transform.position;
            if ((lost > 60f + mass * 30f || mass < .42f && mad > tick) && plan != "flee") { foreach (var h in hs.ToArray()) if (h.who != null && h.who.IsAlive()) Let(h, new Vector2(Mathf.Sign(threat.x - p.x) * 13f, 4f) * V); Plan("flee", 260); fast = Mathf.Max(fast, tick + 80); lost = 0f; }
            if (plan == "flee") { float s = Mathf.Sign(p.x - threat.x); if (s == 0f) s = 1f; foreach (var q in Loose()) if (q != null && q.GetComponent<Leftover>() != null && (q.rigidbody.position - p).magnitude < 3f) { Take(q.rigidbody, true); break; } if (tick > planE) plan = null; Tactics(null); float gx = p.x + s * 4.6f; return Go(new Vector2(gx, Roof(p.x)), 9f); }
            if (plan == "pile") { if (sT < 26) foreach (var q in men) { var c = Pitch.Trunk(q); if ((X(q) - p).magnitude < r + 2.6f && Hands < Arms1) Take(c.PhysicalBehaviour.rigidbody, false); } if (sT == 26 && Hands > 0) { flail = tick + 90; Shake(10f, p); } if (sT > 130 || sT > 30 && Hands == 0) plan = null; else if (sT < 118) return new Way(); }
            Held food = null; foreach (var h in hs) if (!h.part && !h.ammo) { food = h; if (plan != "pile" || flail < tick && sT > 60) h.reel = true; } if (food != null && food.o != null)
            {
                PersonBehaviour by = null; foreach (var q in men) if (Has(null, q) == null && (X(q) - p).magnitude < 3.9f) by = q; Way c = new Way(); if (by != null && Inside) c = Go(new Vector2(p.x + (Mathf.Sign(p.x - X(by).x)) * 2f, Roof(p.x)), 6f); float d = (food.o.position - p).magnitude; if (d > r + 200f * U || tick - bite > 70 && d > r + 26f * U) c = Go(food.o.position + Vector2.up * .26f, 5f); if (tick - Mathf.Max(bite, food.t0) > 230) { Let(food); plan = null; } return c;
            }
            foreach (var o in All) { if (o == this || o == null || o.dead) continue; float d = (o.Pos - p).magnitude; if (d > 11f) continue; tg1 = o.Pos; if (d < (r + o.R) * .8f && (mass > o.mass || mass == o.mass && GetInstanceID() > o.GetInstanceID())) { Eat(o.mass * .95f); foreach (var k in o.tr) for (int i = 0; i < o.lv[k]; i++) { int n = Level(k); lv[k] = Mathf.Min(8, n + 1); if (n == 0) tr.Add(k); } foreach (var h in o.hs.ToArray()) o.Let(h); Tell(); neck = .5f; ch = tick + 30; show = tick + 40; Shake(16f, p); Say("Now there is one, and it is bigger"); o.dead = true; Destroy(o.gameObject); break; } return Go(o.Pos, 6f); }
            foreach (var s in Pitch.All) { if (s == null) continue; Vector2 q = s.Middle; float d = (q - p).magnitude; if (d > 7.5f || s.host != null && Has(null, s.host) != null) continue; tg1 = q; plan = "fight"; planE = tick + 60; Tactics(s.host); if (d < r + 2.6f) { if (s.host == null) { if (s.rb != null) Take(s.rb, true); } else { var c = Pitch.Trunk(s.host); if (c != null) Take(c.PhysicalBehaviour.rigidbody, true); } } bool dart = tick % 130 > 60; return Go(dart ? q : q + (p - q).normalized * (r + 1.9f), dart ? 9f : 6.5f); }
            bool gone = plan != null && (plan == "gear" || plan == "corpse" ? thing == null || !CanEat(thing) : (plan == "stalk" || plan == "strike" || plan == "crowd" || plan == "bombard") && (prey == null || !prey.IsAlive() || Pitch.Trunk(prey) == null)); if (plan == null || gone || tick > planE)
            {
                float best = 0f, pow = mass; foreach (var k in lv) pow += k.Value * .1f; string to = "lurk"; int len = 160; thing = null; prey = null; System.Func<string, float, bool> Try = (k, w) => { w *= (lastPlan == k || plan == k ? .4f : 1f) * Rnd(.6f, 1.4f); if (w <= best) return false; best = w; to = k; return true; };
                Rigidbody2D gear = null, meat = null; float gd = 17f, md = 15f; foreach (var q in Loose()) { if (q == null || q.rigidbody == null || q.GetComponent<LimbBehaviour>() != null) continue; float d = (q.rigidbody.position - p).magnitude; if (d > 17f || !CanEat(q.rigidbody) || Has(q.rigidbody, null) != null) continue; if (q.GetComponent<Leftover>() != null) { if (d < md) { md = d; meat = q.rigidbody; } continue; } if (d > gd || q.gameObject.name.StartsWith("Silt") || q.gameObject.name == "Slab" || q.gameObject.name == "Rubble") continue; string k = Kind(q); if (k == null || Level(k) > 4 || (k == "gun" || k == "blade" || k == "club") && Parts2 >= Mathf.Min(8, 2 + (int)(mass * 2.5f))) continue; d += Level(k) * 1.7f; if (d < gd) { gd = d; gear = q.rigidbody; } }
                foreach (var q in Pitch.People()) { if (q.IsAlive()) continue; var c = Pitch.Trunk(q); if (c == null) continue; float d = ((Vector2)c.transform.position - p).magnitude; if (d < md) { md = d; meat = c.PhysicalBehaviour.rigidbody; } }
                if (gear != null && Try("gear", pow < 1.5f ? 5f : 1.6f)) { thing = gear; len = 520; } if (meat != null && Try("corpse", mass < .8f ? 6f : 1.6f)) { thing = meat; len = 420; }
                PersonBehaviour one = null; float od = 1e9f; foreach (var q in men) { float d = (X(q) - p).magnitude + (Looks(q, p) ? 1.3f : 0f) + (q.Consciousness < .4f ? -2.6f : 0f); foreach (var z in men) if (z != q && (X(z) - X(q)).magnitude < 2.7f) d += 2.8f; if (d < od) { od = d; one = q; } } if (one != null && Try("stalk", 4f)) { prey = one; len = 900; } if (one != null) { int crowd = 0, junk = 0; foreach (var z in men) if ((X(z) - X(one)).magnitude < 2.7f) crowd++; foreach (var q in Loose()) if (Ammo(q) && (q.rigidbody.position - p).magnitude < 4.6f) junk++; if (crowd > 1 && Arms1 > 2 && Try("crowd", 3f + mass)) { prey = one; len = 620; } if (junk > 0 && Try("bombard", 3.4f)) { prey = one; len = 520; } } if (to == "gear" || to == "corpse" || to == "lurk") prey = null; if (prey != null && Ready("roar") && Random.value < .4f && (X(prey) - p).magnitude < 4.4f) { Act(0, 3, X(prey)); mineT = 0; } if (to != "gear" && to != "corpse") thing = null; Plan(to, len);
            }
            if (plan == "lurk" || plan == "fight") { if (!nested) { nested = true; nest = p.x + Rnd(-3.3f, 3.3f); } if (Random.value < .002f) nested = false; if (men.Count > 0 && Random.value < .02f) plan = null; if (plan == "fight") plan = null; tg1 = p + new Vector2(Mathf.Cos(aim), Mathf.Sin(aim)) * 2f; return Go(new Vector2(nest, Roof(nest)), 2.4f); }
            if (plan == "gear" || plan == "corpse") { Vector2 b = thing.position, d = b - p; tg1 = b; bool seen = false; foreach (var q in men) if (Looks(q, p) && (X(q) - p).magnitude < 5.6f) seen = true; if (d.magnitude < r + 210f * U && Clear(p, b - d.normalized * .12f)) { if (Take(thing, true) != null) plan = null; else plan = null; } return Go(new Vector2(b.x - Mathf.Sign(d.x) * r * .5f, seen && Inside && Mathf.Abs(d.x) > 1.7f ? Roof(p.x) : b.y + r * .9f), plan == "gear" ? 6f : 5f); }
            if (plan == "bombard")
            {
                var ta = prey != null ? Pitch.Trunk(prey) : null; if (ta == null) { foreach (var h in hs) h.ammo = false; plan = null; return new Way(); } Vector2 b = ta.transform.position; tg1 = b; Tactics(prey); int n = 0; Held one = null; foreach (var h in hs) if (h.ammo) { n++; if (one == null || h.t0 < one.t0) one = h; }
                if (n < Mathf.Min(3, Arms1)) { Rigidbody2D g = null; float gd = 5f; foreach (var q in Loose()) { if (!Ammo(q)) continue; float d = (q.rigidbody.position - p).magnitude; if (d < gd) { gd = d; g = q.rigidbody; } } if (g != null) { if (gd < r + 2.5f) { var h = Take(g, false); if (h != null) { h.ammo = true; h.t0 = tick; } } else if (n == 0) return Go(g.position + Vector2.up * .6f, 6.5f); } else if (n == 0) { plan = null; return new Way(); } }
                float L1 = (b - p).magnitude; if (one != null && L1 < 6.2f && cry < tick && tick - one.t0 > 30 && Clear(p, b + (p - b).normalized * .2f)) { cry = tick + (int)Rnd(26f, 60f); Vector2 a = one.o.position; float t = Mathf.Clamp((b - a).magnitude / 13f, .1f, .7f); one.ammo = false; Let(one, (b - a) / t - Physics2D.gravity * (.5f * t)); neck = .4f; } if (L1 > 5.4f) return Go(new Vector2(b.x, Inside ? Mathf.Min(Roof(p.x), b.y + 2.6f) : b.y + .5f), 6f); if (L1 < 2.4f) return Go(new Vector2(p.x - Mathf.Sign(b.x - p.x) * 2f, Inside ? Roof(p.x) : p.y), 5.5f); return new Way();
            }
            var tk = Pitch.Trunk(prey); if (tk == null) { plan = null; return new Way(); } Vector2 at = tk.transform.position, dd = at - p; float L = dd.magnitude, face1 = Mathf.Sign(prey.transform.lossyScale.x); bool clear = Clear(p, at + Vector2.up * .1f); tg1 = at + tk.PhysicalBehaviour.rigidbody.velocity * .1f; Tactics(prey);
            if (plan == "crowd") { if (L < r + 2f) { Plan("pile", 200); lunge = tick + 20; return new Way(); } if (L < 4.2f && clear) { Lunge(dd.normalized, 15f); return new Way(); } return Go(new Vector2(at.x, Inside ? Mathf.Min(Roof(p.x), at.y + 3f) : at.y + .6f), 6.5f); }
            if (plan == "strike")
            {
                aim += Wrap(Mathf.Atan2(dd.y, dd.x) - aim) * .25f; if (sT < 18) { neck = -.35f * Mathf.Min(1f, sT / 12f); return new Way(); } mt = 1f; if (sT == 18) { Lunge(dd.normalized, Mathf.Min(19f, 7f + L / U * .035f)); Shake(3f, p); } if (L < r + 190f * U) { var l = prey.Limbs[Random.Range(0, prey.Limbs.Length)]; Take((l != null && !l.PhysicalBehaviour.isDisintegrated && l.PhysicalBehaviour.rigidbody.simulated ? l : tk).PhysicalBehaviour.rigidbody, true); } if (sT > 70) plan = null; return new Way();
            }
            bool look = false; foreach (var q in men) if (Looks(q, p) && (X(q) - p).magnitude < 5.9f) look = true; bool cross = mad > tick || fast > tick; if (sT > 30 && L < 320f * U && clear && (!look || cross || L < 200f * U || sT > 300)) { Plan("strike", 120); return new Way(); }
            if (look && !cross && L > 210f * U && sT % 300 < 170) return Inside && p.y < Roof(p.x) - .8f ? Go(new Vector2(p.x, Roof(p.x)), 2f) : new Way();
            float gx1 = at.x - face1 * .55f; bool near1 = Mathf.Abs(p.x - gx1) < 1.6f; float gy = !Inside ? at.y + .5f : near1 ? at.y + 1.8f : Mathf.Min(Roof(p.x + Mathf.Sign(dd.x) * .6f), at.y + 4.8f); if (!clear && L < 4.6f && Inside) return Go(new Vector2(at.x, p.y < at.y ? at.y + 1f : Roof(p.x)), 5f); return Go(new Vector2(gx1, gy), cross ? 8.5f : 4.6f);
        }
        int cry; bool Ammo(PhysicalBehaviour q) { return q != null && q.rigidbody != null && q.GetComponent<LimbBehaviour>() == null && q.GetComponent<Leftover>() == null && q.GetComponent<Pitch>() == null && q.rigidbody.mass > .06f && q.rigidbody.mass < 6f && q.gameObject.name != "Slab" && CanEat(q.rigidbody) && Has(q.rigidbody, null) == null; }
        void Tactics(PersonBehaviour q) { if (tr.Count == 0 || think > tick) return; think = tick + (int)Rnd(34f, 80f); Vector2 p = Pos; float L = (tg1 - p).magnitude / U; bool clear = Clear(p, tg1 + (p - tg1).normalized * .15f); var can = new List<string>(); foreach (var k in tr) { if (!Ready(k)) continue; var z = Kinds[k]; if (k == "mender" ? mass < 1f : q != null && clear && L >= z.a && L <= z.b && (k != "stone" || slabs > 2)) can.Add(k); } if (can.Count > 0) Use1(can[Random.Range(0, can.Count)], tg1); }
    }

    public class Gob : MonoBehaviour
    {
        const float U = Pitch.U; Glut from; string kind; Vector2 v; int t; float acc; Transform on; Vector2 at; bool stuck; readonly HashSet<PersonBehaviour> seen = new HashSet<PersonBehaviour>(); static readonly RaycastHit2D[] ray = new RaycastHit2D[32]; static readonly Collider2D[] near = new Collider2D[64]; SpriteRenderer sr; static readonly Dictionary<string, Sprite> pics = new Dictionary<string, Sprite>();
        internal static void Make(Glut g, string k, Vector2 p, Vector2 v, int t) { var go = new GameObject("Glut " + k, typeof(SpriteRenderer), typeof(Optout)); go.transform.position = p; var b = go.AddComponent<Gob>(); b.from = g; b.kind = k; b.v = v; b.t = t; b.sr = go.GetComponent<SpriteRenderer>(); b.sr.sprite = Pic(k); b.sr.sortingLayerID = g.Like.sortingLayerID; b.sr.sortingOrder = g.Like.sortingOrder + 1; b.Turn(); }
        static Sprite Pic(string k)
        {
            Sprite s; if (pics.TryGetValue(k, out s) && s != null) return s; int w = k == "spear" ? 17 : k == "glass" ? 7 : 7, h = k == "spear" ? 3 : k == "glass" ? 3 : 7; var x = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var p = new Color32[w * h]; Color32 lo = k == "burn" ? new Color32(150, 40, 10, 255) : k == "acid" ? new Color32(110, 104, 24, 255) : k == "glass" ? new Color32(120, 190, 165, 255) : new Color32(80, 6, 8, 255), hi = k == "burn" ? new Color32(255, 196, 80, 255) : k == "acid" ? new Color32(226, 220, 90, 255) : k == "glass" ? new Color32(222, 255, 240, 255) : k == "bomb" ? new Color32(190, 58, 46, 255) : new Color32(214, 30, 30, 255);
            for (int i = 0; i < p.Length; i++) { int X = i % w, Y = i / w; bool f = k == "spear" ? Y == 1 || X > 3 && X < 13 : k == "glass" ? Y == 1 || X > 1 && X < 5 && Y < 2 : (X - 3) * (X - 3) + (Y - 3) * (Y - 3) < 11; if (f) p[i] = Y >= h / 2 && (k == "spear" || k == "glass" || X < 5) ? hi : lo; } if (k == "bomb") p[3 * w + 3] = new Color32(255, 230, 140, 255); x.SetPixels32(p); x.Apply(false, false); return pics[k] = Sprite.Create(x, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect);
        }
        void Turn() { transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg); }
        void FixedUpdate()
        {
            acc += Time.fixedDeltaTime * 60f; while (acc >= 1f) { acc -= 1f; if (--t <= 0) { if (kind == "bomb") Blow(); Destroy(gameObject); return; } if (stuck) { if (on != null) transform.position = on.TransformPoint(at); sr.color = t % Mathf.Max(4, t / 5) < 2 ? new Color(1f, .8f, .5f, 1f) : Color.white; continue; } if (!Fly()) return; }
        }
        bool Fly()
        {
            Vector2 a = transform.position; v.y -= kind == "spear" ? .16f : kind == "glass" ? .1f : .28f; Vector2 b = a + v * U; int n = Physics2D.LinecastNonAlloc(a, b, ray, SandWorld.SolidMask); for (int i = 0; i < n; i++)
            {
                var c = ray[i].collider; if (c.isTrigger || SandWorld.Surface(c)) continue; var r = c.attachedRigidbody; if (from != null && r == from.rb || r != null && r.mass < .015f) continue; Vector2 p = ray[i].point; var l = c.GetComponent<LimbBehaviour>(); bool still = r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll;
                if (kind == "spear" && !still) { if (l != null && l.Person != null) { if (!seen.Add(l.Person)) continue; Beast.Ouch(l, 24f, p, true); l.CirculationBehaviour.Cut(p, v.normalized); if (from != null) from.mass = Mathf.Min(3.4f, from.mass + .012f); } r.velocity += v.normalized * 3f * Mathf.Min(1f, .5f / r.mass); continue; }
                if (kind == "bomb") { stuck = true; t = 60; on = c.transform; at = on.InverseTransformPoint(p); transform.position = p; return true; } Hit(p, l, r, still); Destroy(gameObject); return false;
            }
            transform.position = b; Turn(); return b.y > -300f;
        }
        void Hit(Vector2 p, LimbBehaviour l, Rigidbody2D r, bool still)
        {
            if (kind == "glass") { if (l != null) Beast.Ouch(l, 11f, p, true); if (!still) r.velocity += v.normalized * 1.6f * Mathf.Min(1f, .4f / r.mass); return; } if (kind == "spear") return;
            int n = Physics2D.OverlapCircleNonAlloc(p, kind == "burn" ? .6f : .42f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var q = near[i].GetComponent<PhysicalBehaviour>(); if (q == null || from != null && q == from.ph) continue; var m = near[i].GetComponent<LimbBehaviour>(); if (kind == "burn") { q.Temperature = Mathf.Max(q.Temperature, 320f); q.Ignite(true); if (m != null) Beast.Ouch(m, 4f, p, false); } else if (m != null && m.GetComponent<SiltLimb>() == null) { m.SkinMaterialHandler.AcidProgress = Mathf.Min(1f, m.SkinMaterialHandler.AcidProgress + .34f); Beast.Ouch(m, 12f, near[i].ClosestPoint(p), true); } }
        }
        void Blow() { ExplosionCreator.CreateFragmentationExplosion(26, transform.position, 3.2f, 2.4f, true, false, .2f); if (Bunker.me != null) Bunker.me.Bite(transform.position, .5f, Vector2.up, 14); }
    }

    public class GlutKeys : MonoBehaviour
    {
        static GlutKeys me; internal static Glut last; static Glut hold, aim; static float at, aimAt; static bool onIt; AimMark mark;
        internal static void Ready() { if (me == null) me = new GameObject("Glut keys").AddComponent<GlutKeys>(); }
        static bool Down(int i) { return InputSystem.Has(SiltKeys.All[i].Id) ? InputSystem.Down(SiltKeys.All[i].Id) : Input.GetKeyDown(SiltKeys.All[i].Key); }
        static bool F { get { return InputSystem.Has("activateDirect") && InputSystem.Held("activateDirect"); } } static bool FDown { get { return InputSystem.Has("activateDirect") && InputSystem.Down("activateDirect"); } } static bool H { get { return InputSystem.Has(SiltKeys.All[0].Id) ? InputSystem.Held(SiltKeys.All[0].Id) : Input.GetKey(SiltKeys.All[0].Key); } }
        internal static void Touch(Glut g) { Begin(g, true); }
        static void Begin(Glut g, bool on) { if (hold != null || g == null) return; hold = last = g; PitchKeys.last = null; GiftKeys.last = null; at = Time.unscaledTime; onIt = on; }
        internal static void Aim(Glut g) { aim = g; aimAt = Time.unscaledTime; last = g; PitchKeys.last = null; GiftKeys.last = null; }
        internal static bool Over { get { var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null; return u != null && u.GetComponent<Glut>() != null; } }
        void Update()
        {
            if (mark != null && aim == null) { Destroy(mark.gameObject); mark = null; } if (Global.main == null || Glut.All.Count == 0) { hold = null; aim = null; last = null; return; } if (PowerMenu.Open || Global.ActiveUiBlock || Global.main.GetPausedMenu()) { if (PowerMenu.Open && last != null && SandWorld.Men.Count == 0 && Down(2)) PowerMenu.Toggle(null); if (hold != null) { hold.led = false; hold = null; } return; }
            Vector2 m = Global.main.MousePosition; var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null; var over = u != null ? u.GetComponent<Glut>() : null; bool other = u != null && (u.GetComponent<SiltLimb>() != null || u.GetComponent<SiltHandle>() != null || u.GetComponent<PitchSkin>() != null || u.GetComponent<Pitch>() != null || u.GetComponent<PitchTip>() != null || GiftKeys.Over);
            if (aim != null) { if (mark == null) mark = AimMark.Make(aim.Like); mark.At(m, true); if (!aim.Here || Input.GetMouseButtonDown(1) && Time.unscaledTime - aimAt > .15f || Time.unscaledTime - aimAt > 15f) aim = null; else if ((Input.GetMouseButtonDown(0) || Down(0)) && Time.unscaledTime - aimAt > .08f) { aim.Do(m); aim = null; return; } }
            if (hold != null)
            {
                if (!hold.Here) { hold = null; return; } if (Down(1)) { var g1 = hold; hold.led = false; hold = null; PowerWheel.Show(g1, -1, g1.transform, g1.Tall); return; } float t = Time.unscaledTime - at; if (hold.led && (FDown || Down(0))) hold.Do(m); if (!F && !H && t > .04f) { bool led = hold.led; hold.led = false; if (!led) { if (onIt && hold.Points) Aim(hold); else hold.Do(m); } hold = null; } return;
            }
            if (GlutPilot.me != null) return; var g = over != null ? over : other ? null : last; if (g == null || !g.Here) return; if (Down(2) && over != null) { last = g; PowerMenu.Toggle(g, g.slot); return; } if (Down(1) && (over != null || PitchKeys.last == null)) { last = g; PowerWheel.Show(g, -1, g.transform, g.Tall); return; } if (Down(0) && aim == null) Begin(g, over != null);
        }
        void FixedUpdate() { if (hold != null && Global.main != null && Time.unscaledTime - at > .2f) hold.Lead(Global.main.MousePosition); }
    }
}
