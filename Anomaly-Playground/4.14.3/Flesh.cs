
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Flesh : MonoBehaviour
    {
        class Part
        {
            internal LimbBehaviour l; internal int up = -1, deep; internal bool jointed, limits; internal Vector2 a, b; internal JointAngleLimits2D lim; internal ConnectedNodeBehaviour[] nodes; internal CirculationBehaviour source; internal CirculationBehaviour[] pushes;
            internal float regen, breakAt, turn; internal Vector3 scale; internal List<LimbBehaviour> linked; internal Renderer[] seen; internal Collider2D[] solid; internal float grow = 1f, skin = 1f;
        }
        PersonBehaviour who; readonly List<Part> P = new List<Part>(); internal float big = 1f; static GameObject plan; static bool looked;
        internal PersonBehaviour Who { get { return who; } }

        internal static Flesh Of(PersonBehaviour p) { var f = p.GetComponent<Flesh>(); if (f == null) { f = p.gameObject.AddComponent<Flesh>(); f.Learn(p); } return f; }
        internal static void Watch() { if (looked) return; looked = true; ModAPI.OnItemSpawned += (s, e) => { var p = e != null && e.Instance != null ? e.Instance.GetComponent<PersonBehaviour>() : null; if (p != null && p.GetComponent<SiltBody>() == null) p.gameObject.AddComponent<Later>(); }; }
        public class Later : MonoBehaviour { int n; void FixedUpdate() { if (++n < 4) return; var p = GetComponent<PersonBehaviour>(); if (p != null && GetComponent<SiltBody>() == null) Of(p); Destroy(this); } }

        static LimbBehaviour Same(string name)
        {
            if (plan == null) { var a = ModAPI.FindSpawnable("Human"); plan = a != null ? a.Prefab : null; } if (plan == null) return null; var q = plan.GetComponent<PersonBehaviour>(); if (q == null || q.Limbs == null) return null; foreach (var l in q.Limbs) if (l != null && l.gameObject.name == name) return l; return null;
        }
        void Learn(PersonBehaviour p)
        {
            who = p; foreach (var l in p.Limbs)
            {
                if (l == null) continue; var q = new Part { l = l, scale = l.transform.localScale, regen = l.RegenerationSpeed > 0f ? l.RegenerationSpeed : 1f, breakAt = l.BreakingThreshold > 0f ? l.BreakingThreshold : 6f, nodes = l.NodeBehaviour != null && l.NodeBehaviour.Connections != null ? (ConnectedNodeBehaviour[])l.NodeBehaviour.Connections.Clone() : new ConnectedNodeBehaviour[0], source = l.CirculationBehaviour.Source, pushes = l.CirculationBehaviour.PushesTo, linked = l.ConnectedLimbs != null ? new List<LimbBehaviour>(l.ConnectedLimbs) : new List<LimbBehaviour>() };
                var seen = new List<Renderer>(); if (l.SkinMaterialHandler != null && l.SkinMaterialHandler.renderer != null) seen.Add(l.SkinMaterialHandler.renderer); q.seen = seen.ToArray(); q.solid = l.GetComponents<Collider2D>(); P.Add(q);
            }
            for (int i = 0; i < P.Count; i++)
            {
                var q = P[i]; var j = q.l.Joint; var like = Same(q.l.gameObject.name); if (like != null && like.transform.parent != null) q.turn = like.transform.localEulerAngles.z;
                if (j != null && j.connectedBody != null) { q.jointed = true; q.a = j.anchor; q.b = j.connectedAnchor; q.limits = j.useLimits; q.lim = j.limits; if (q.l.Broken) { var o = q.l.OriginalJointLimits; q.lim.min = o.x; q.lim.max = o.y; } q.up = Find(j.connectedBody.GetComponent<LimbBehaviour>()); }
                else if (like != null && like.Joint != null && like.Joint.connectedBody != null) { q.jointed = true; q.a = like.Joint.anchor; q.b = like.Joint.connectedAnchor; q.limits = like.Joint.useLimits; q.lim = like.Joint.limits; string n = like.Joint.connectedBody.gameObject.name; for (int k = 0; k < P.Count; k++) if (P[k].l.gameObject.name == n) q.up = k; }
            }
            for (int i = 0; i < P.Count; i++) { var q = P[i]; if (q.up < 0) continue; Tie(q, P[q.up]); Tie(P[q.up], q); int d = 0; for (int k = i; P[k].up >= 0 && d < 12; k = P[k].up) d++; q.deep = d; }
        }
        static void Tie(Part a, Part b)
        {
            if (!a.linked.Contains(b.l)) a.linked.Add(b.l); var n = b.l.NodeBehaviour; if (n == null) return; foreach (var q in a.nodes) if (q == n) return; for (int i = 0; i < a.nodes.Length; i++) if (a.nodes[i] == null) { a.nodes[i] = n; return; } var L = new List<ConnectedNodeBehaviour>(a.nodes); L.Add(n); a.nodes = L.ToArray();
        }
        int Find(LimbBehaviour l) { for (int i = 0; i < P.Count; i++) if (ReferenceEquals(P[i].l, l)) return i; return -1; }


        bool[] main; int[] to, group; float lookAt = -1f; int pin = -1;
        static bool Gone(Part q) { return q.l == null || q.l.PhysicalBehaviour.isDisintegrated || !q.l.gameObject.activeSelf; }
        bool Tied(Part q) { return q.up >= 0 && !Gone(q) && !Gone(P[q.up]) && q.l.Joint != null; }
        void Look(bool now = false)
        {
            int n = P.Count; if (main == null || main.Length != n) { main = new bool[n]; to = new int[n]; group = new int[n]; now = true; } if (!now && lookAt == Time.time) return; lookAt = Time.time;
            for (int i = 0; i < n; i++) group[i] = Gone(P[i]) ? -1 : i; for (int z = 0; z < n; z++) { bool any = false; for (int i = 0; i < n; i++) if (Tied(P[i])) { int m = Mathf.Min(group[i], group[P[i].up]); if (group[i] != m || group[P[i].up] != m) { group[i] = group[P[i].up] = m; any = true; } } if (!any) break; }
            if (pin >= 0 && group[pin] >= 0) for (int i = 0; i < n; i++) if (group[i] == group[pin] && P[i].l.gameObject.name.Contains("UpperBody")) { pin = -1; break; }
            int best = -1; float most = 0f; if (pin >= 0 && group[pin] >= 0) best = group[pin]; else for (int g = 0; g < n; g++) { float v = 0f; for (int i = 0; i < n; i++) if (group[i] == g) { string s = P[i].l.gameObject.name; v += s.Contains("Head") ? 6f : s.Contains("UpperBody") ? 3f : s.Contains("MiddleBody") ? 2f : s.Contains("LowerBody") ? 1f : .1f; } if (v > most) { most = v; best = g; } }
            for (int i = 0; i < n; i++) { main[i] = best >= 0 && group[i] == best; to[i] = -1; } bool more = true; var got = (bool[])main.Clone(); while (more) { more = false; for (int i = 0; i < n; i++) { int u = P[i].up; if (u < 0) continue; if (got[u] && !got[i]) { got[i] = more = true; to[i] = u; } else if (got[i] && !got[u]) { got[u] = more = true; to[u] = i; } } }
        }
        bool In(Part q) { Look(); int i = P.IndexOf(q); return i >= 0 && main[i]; }
        internal void Pin(LimbBehaviour l) { pin = Find(l); Look(true); } internal void Unpin() { pin = -1; Look(true); }
        bool Live(int i, int k) { return P[i].up == k ? Tied(P[i]) : k >= 0 && P[k].up == i && Tied(P[k]); }
        internal bool Lost(LimbBehaviour l) { int i = Find(l); if (i < 0) return false; if (Gone(P[i])) return true; Look(); return !main[i] && (to[i] < 0 || !Live(i, to[i])); }
        internal bool Growing(LimbBehaviour l) { int i = Find(l); return i >= 0 && P[i].grow < 1f; }
        internal bool Whole { get { Look(); for (int i = 0; i < P.Count; i++) if (P[i].l != null && (!main[i] || P[i].grow < 1f)) return false; return true; } }
        internal bool Healed { get { if (!Whole) return false; foreach (var q in P) if (q.skin < 1f || q.l.SkinMaterialHandler.currentDamagePointCount > 0) return false; return true; } }
        internal bool Joined(LimbBehaviour l) { int i = Find(l); if (i < 0) return false; Look(); return main[i]; }
        internal LimbBehaviour Above(LimbBehaviour l) { int i = Find(l); if (i < 0) return null; Look(); int u = !main[i] && to[i] >= 0 ? to[i] : P[i].up; return u >= 0 ? P[u].l : null; }
        bool Back(int i) { Look(); return !main[i] && to[i] >= 0 && P[to[i]].up == i; }
        internal Vector2 Hinge(LimbBehaviour l) { int i = Find(l); return i < 0 ? Vector2.zero : Back(i) ? P[to[i]].b : P[i].a; }
        internal Vector2 HingeAbove(LimbBehaviour l) { int i = Find(l); return i < 0 ? Vector2.zero : Back(i) ? P[to[i]].a : P[i].b; }
        internal bool Torn(LimbBehaviour l) { int i = Find(l); if (i < 0) return false; Look(); return !main[i] && !Gone(P[i]) && to[i] >= 0 && main[to[i]] && P[to[i]].grow >= .95f; }
        internal bool Refit(LimbBehaviour l) { int i = Find(l); if (i < 0) return false; Look(true); if (main[i] || to[i] < 0 || !main[to[i]]) return false; bool gone = Gone(P[i]); Attach(i, 1f); if (gone) P[i].skin = 1f; Look(true); return true; }
        internal void Rejoin(LimbBehaviour l) { int i = Find(l); if (i >= 0 && Torn(l)) Attach(i, 1f); }
        float asked = -9f;
        internal bool Renew(System.Func<LimbBehaviour, bool> can)
        {
            Look(true); asked = Time.time; int next = -1; float bd = 1e9f; for (int i = 0; i < P.Count; i++) { if (P[i].l == null || main[i] || to[i] < 0 || !main[to[i]] || P[to[i]].grow < .95f || !can(P[to[i]].l)) continue; float d = P[i].deep + (Chain(P[i]) == 0 ? -20 : 0); if (d < bd) { bd = d; next = i; } } if (next < 0) return false; Attach(next, .1f); return true;
        }
        internal IEnumerable<LimbBehaviour> With(LimbBehaviour l) { int i = Find(l); if (i < 0) yield break; Look(); if (group[i] < 0) yield break; int g = group[i]; for (int k = 0; k < P.Count; k++) if (group[k] == g && P[k].l != null) yield return P[k].l; }

        internal void Mend(float dt, float speed, System.Func<LimbBehaviour, bool> can)
        {
            if (who == null) return; Look(); for (int i = 0; i < P.Count; i++) { var q = P[i]; if (q.l != null && main[i] && (q.grow < 1f || q.skin < 1f)) Grow(q, dt * speed); } Feed(dt);
            for (int i = 0; i < P.Count; i++) if (P[i].l != null && main[i] && can(P[i].l)) Close(P[i], dt * speed);
        }

        void Attach(int ni, float from)
        {
            Look(true); int mi = to[ni]; if (mi < 0) return; Part q = P[ni], u = P[mi]; bool down = q.up == mi; Part c = down ? q : u, top = down ? u : q; Vector2 aq = down ? c.a : c.b, au = down ? c.b : c.a;
            var l = q.l; var ph = l.PhysicalBehaviour; bool anew = from < 1f; var hung = new List<Part> { q }; if (!anew) { hung.Clear(); for (int i = 0; i < P.Count; i++) if (group[i] == group[ni]) hung.Add(P[i]); }
            if (anew && !Gone(q)) Shed(ni);
            l.enabled = true; if (anew && l.HasBrain) { who.Braindead = false; who.BrainDamaged = false; who.OxygenLevel = 1f; } if (Gone(q)) { l.gameObject.SetActive(true); ph.isDisintegrated = false; ph.rigidbody.simulated = true; foreach (var r in q.seen) if (r != null) r.enabled = true; foreach (var k in q.solid) if (k != null) k.enabled = true; }
            q.grow = from; if (anew) q.skin = 0f; Size(q);
            float s = Mathf.Sign(who.transform.lossyScale.x), ang = u.l.transform.eulerAngles.z + (q.turn - u.turn) * s; Vector2 was = l.transform.position; float wasA = l.transform.eulerAngles.z; var rb = ph.rigidbody; l.transform.rotation = Quaternion.Euler(0f, 0f, ang); Vector2 at = u.l.transform.TransformPoint(au), d = at - (Vector2)l.transform.TransformPoint(aq); l.transform.position = new Vector3(l.transform.position.x + d.x, l.transform.position.y + d.y, l.transform.position.z); rb.position = l.transform.position; rb.rotation = ang; rb.velocity = u.l.PhysicalBehaviour.rigidbody.velocity; rb.angularVelocity = 0f;
            foreach (var k in hung) if (k != q) { Vector2 e = (Vector2)k.l.transform.position - was; float t = (ang - wasA) * Mathf.Deg2Rad; Vector2 n = (Vector2)l.transform.position + new Vector2(e.x * Mathf.Cos(t) - e.y * Mathf.Sin(t), e.x * Mathf.Sin(t) + e.y * Mathf.Cos(t)); k.l.transform.position = new Vector3(n.x, n.y, k.l.transform.position.z); k.l.transform.rotation = Quaternion.Euler(0f, 0f, k.l.transform.eulerAngles.z + ang - wasA); k.l.PhysicalBehaviour.rigidbody.position = n; k.l.PhysicalBehaviour.rigidbody.velocity = rb.velocity; }
            var cl = c.l; if (cl.Joint != null) Destroy(cl.Joint); var j = cl.gameObject.AddComponent<HingeJoint2D>(); j.autoConfigureConnectedAnchor = false; j.connectedBody = top.l.PhysicalBehaviour.rigidbody; j.anchor = c.a; j.connectedAnchor = c.b; j.enableCollision = false; if (c.limits) { j.limits = c.lim; j.useLimits = true; } j.breakForce = 9000f; j.breakTorque = 9000f;
            cl.Joint = j; cl.HasJoint = true; cl.Broken = false; cl.IsDismembered = false; var mo = j.motor; mo.maxMotorTorque = cl.MotorStrength; mo.motorSpeed = 0f; j.motor = mo; j.useMotor = true; cl.BreakingThreshold = c.breakAt; cl.OriginalJointLimits = new Vector2(c.lim.min, c.lim.max); if (q.up < 0) l.HasJoint = false; l.IsDismembered = false; l.RegenerationSpeed = q.regen; l.BreakingThreshold = q.breakAt; l.Health = l.InitialHealth; l.Numbness = 0f;
            foreach (var g in new[] { l, u.l }) { var gs = g.GetComponent<GoreStringBehaviour>(); if (gs != null && gs.Joint != null) gs.DestroyJoint(); }
            Look(true); Nodes(q); Nodes(u); Link(l, u.l); Link(u.l, l);
            var ci = l.CirculationBehaviour; ci.IsDisconnected = false; if (anew) { l.InternalTemperature = l.BodyTemperature; ci.BloodFlow = 1f; } ci.Source = q.source != null ? q.source : u.l.CirculationBehaviour; if (q.pushes != null) ci.PushesTo = q.pushes; ci.HealBleeding(); ci.BleedingRate = 0f; ci.InternalBleedingIntensity = 0f; ci.IsPump = ci.WasInitiallyPumping; var uc = u.l.CirculationBehaviour; uc.HealBleeding(); uc.BleedingRate = 0f; uc.IsDisconnected = false; if (u.pushes != null) uc.PushesTo = u.pushes;
            var liquid = l.GetOriginalBloodType(); if (liquid != null) ci.AddLiquid(liquid, Mathf.Max(0f, 1f - ci.GetAmount(liquid)));
            if (anew) { l.SkinMaterialHandler.ClearAllDamage(); ph.BurnProgress = 0f; ph.Temperature = 37f; l.SkinMaterialHandler.AcidProgress = .97f; l.SkinMaterialHandler.RottenProgress = 0f; } else l.SkinMaterialHandler.AddDamagePoint(DamageType.Dismemberment, at, 18f);
            foreach (var o in who.Limbs) if (o != null && o != l && o.Collider != null && l.Collider != null) Physics2D.IgnoreCollision(o.Collider, l.Collider, true); ph.ResetColliderArray();
        }
        internal Leftover Drop(LimbBehaviour l) { int i = Find(l); Look(true); if (i < 0 || Gone(P[i]) || main[i]) return null; return Shed(i); }
        Leftover Shed(int ni)
        {
            var H = new List<int>(); for (int i = 0; i < P.Count; i++) if (group[i] == group[ni]) H.Add(i); var made = new Dictionary<int, Leftover>(); foreach (int i in H) made[i] = Leftover.Of(P[i].l, who);
            foreach (int i in H) { var h = P[i]; Leftover up; if (!Tied(h) || made[i] == null || !made.TryGetValue(h.up, out up) || up == null) continue; var j = made[i].gameObject.AddComponent<HingeJoint2D>(); j.autoConfigureConnectedAnchor = false; j.connectedBody = up.rb; j.anchor = h.a; j.connectedAnchor = h.b; j.enableCollision = false; if (h.limits) { j.limits = h.lim; j.useLimits = true; } made[i].up = up; }
            foreach (int i in H) foreach (int k in H) if (k > i && made[i] != null && made[k] != null) Physics2D.IgnoreCollision(made[i].GetComponent<Collider2D>(), made[k].GetComponent<Collider2D>(), true); foreach (int i in H) Away(P[i]); Look(true); return made[ni];
        }
        static void Away(Part h) { if (h.l.Joint != null) { Destroy(h.l.Joint); h.l.Joint = null; } h.l.HasJoint = false; h.l.IsDismembered = true; h.l.PhysicalBehaviour.isDisintegrated = true; h.l.PhysicalBehaviour.rigidbody.simulated = false; h.l.enabled = false; h.l.gameObject.SetActive(false); }
        internal void Vanish(LimbBehaviour l) { int i = Find(l); if (i >= 0) { Away(P[i]); lookAt = -1f; } }
        internal void Untie(LimbBehaviour l) { if (l.Joint != null) Destroy(l.Joint); l.Joint = null; l.HasJoint = false; lookAt = -1f; }
        float fed; void Feed(float dt)
        {
            Look(); for (int i = 0; i < P.Count; i++) if (P[i].l != null && (!main[i] && Time.time - asked < 1.2f || main[i] && (P[i].grow < 1f || P[i].skin < 1f))) fed = 4f; if (fed <= 0f) return; fed -= dt;
            for (int i = 0; i < P.Count; i++) { var q = P[i]; if (q.l == null || !main[i]) continue; var c = q.l.CirculationBehaviour; float a = c.GetAmountOfBlood(); if (a < .98f) { var b = q.l.GetOriginalBloodType(); if (b != null) c.AddLiquid(b, .98f - a); } if (c.BloodFlow < 1f) c.BloodFlow = 1f; c.IsPump = c.WasInitiallyPumping; q.l.Health = Mathf.Min(q.l.InitialHealth, Mathf.Max(q.l.InitialHealth * .3f, q.l.Health + q.l.InitialHealth * dt * .5f)); }
            who.OxygenLevel = Mathf.Min(1f, who.OxygenLevel + dt); who.ShockLevel = Mathf.Max(0f, who.ShockLevel - dt); if (!who.Braindead) who.Consciousness = Mathf.Min(1f, who.Consciousness + dt);
        }
        void Nodes(Part q) { var n = q.l.NodeBehaviour; if (n == null) return; if (n.Connections == null || n.Connections.Length != q.nodes.Length) n.Connections = new ConnectedNodeBehaviour[q.nodes.Length]; for (int i = 0; i < q.nodes.Length; i++) { var o = q.nodes[i]; n.Connections[i] = null; if (o == null) continue; Part t = null; foreach (var x in P) if (x.l != null && x.l.NodeBehaviour == o) t = x; if (t == null || Gone(t) || Gone(q)) continue; int a = P.IndexOf(q), b = P.IndexOf(t); if (t.up == a && t.l.Joint != null || q.up == b && q.l.Joint != null) n.Connections[i] = o; } }
        static void Link(LimbBehaviour a, LimbBehaviour b) { if (a.ConnectedLimbs != null && !a.ConnectedLimbs.Contains(b)) a.ConnectedLimbs.Add(b); }


        void Size(Part q) { float g = q.grow; q.l.transform.localScale = new Vector3(q.scale.x * big * (.5f + .5f * g), q.scale.y * big * g, q.scale.z); }
        void Hold(Part q) { var j = q.l.Joint; if (j == null || !q.jointed) return; j.autoConfigureConnectedAnchor = false; j.anchor = q.a; j.connectedAnchor = q.b; }
        static int Chain(Part q) { string n = q.l.gameObject.name; bool f = n.Contains("Front"); return n.Contains("Head") ? 1 : n.Contains("Arm") ? f ? 2 : 3 : n.Contains("Leg") || n.Contains("Foot") ? f ? 4 : 5 : 0; }
        bool Bones(Part q) { if (Time.time - asked > 1.2f) return true; int c = Chain(q); foreach (var o in P) if (o.l != null && Chain(o) == c && (!In(o) || o.grow < 1f)) return false; return true; }
        void Grow(Part q, float dt)
        {
            if (q.grow < 1f) { q.grow = Mathf.Min(1f, q.grow + dt * .24f); Size(q); Hold(q); foreach (var c in P) if (c.up >= 0 && P[c.up] == q) Hold(c); } else if (Bones(q)) q.skin = Mathf.Min(1f, q.skin + dt * .3f);
            float k = q.skin; var s = q.l.SkinMaterialHandler; s.AcidProgress = k <= 0f ? .97f : k < .4f ? Mathf.Lerp(.97f, .74f, k / .4f) : Mathf.Lerp(.74f, 0f, (k - .4f) / .6f); q.l.Health = q.l.InitialHealth;
        }
        internal void Scale(float k)
        {
            if (Mathf.Abs(k - big) < .0005f) return; float r = k / big, low = float.MaxValue; Vector2 f = transform.position; foreach (var q in P) if (In(q) && q.l.transform.position.y < low) { low = q.l.transform.position.y; f = q.l.transform.position; } f.y -= .05f * big; big = k;
            foreach (var q in P) { if (q.l == null) continue; Size(q); if (Gone(q) || !Joined(q.l)) continue; Vector2 p = f + ((Vector2)q.l.transform.position - f) * r; q.l.transform.position = new Vector3(p.x, p.y, q.l.transform.position.z); if (q.l.PhysicalBehaviour.rigidbody.simulated) q.l.PhysicalBehaviour.rigidbody.position = p; } foreach (var q in P) if (q.l != null) Hold(q);
        }


        void Close(Part q, float dt)
        {
            var l = q.l; var ph = l.PhysicalBehaviour; var s = l.SkinMaterialHandler; var c = l.CirculationBehaviour; if (c.BleedingRate > 0f || c.BleedingPointCount > 0) { c.BleedingRate = Mathf.Max(0f, c.BleedingRate - dt * 6f); if (c.BleedingRate <= 0f || Random.value < dt * 1.5f) c.HealBleeding(); } c.InternalBleedingIntensity = Mathf.Max(0f, c.InternalBleedingIntensity - dt * .5f);
            l.Health = Mathf.Min(l.InitialHealth, l.Health + l.InitialHealth * dt * .16f); l.Numbness = Mathf.Max(0f, l.Numbness - dt * .3f); if (l.Broken && Random.value < dt * .35f) l.HealBone(); if (l.LungsPunctured && Random.value < dt * .3f) l.LungsPunctured = false; if (ph.BurnProgress > 0f) ph.BurnProgress = Mathf.Max(0f, ph.BurnProgress - dt * .12f); if (s.RottenProgress > 0f) s.RottenProgress = Mathf.Max(0f, s.RottenProgress - dt * .15f); if (q.skin >= 1f && s.AcidProgress > 0f) s.AcidProgress = Mathf.Max(0f, s.AcidProgress - dt * .14f);
            var d = s.damagePoints; int n = Mathf.Min(s.currentDamagePointCount, d != null ? d.Length : 0); if (n == 0) return; float keep = Mathf.Pow(.5f, dt * .55f); int kept = 0; for (int i = 0; i < n; i++) { var p = d[i]; p.z = p.z * keep - dt * .035f; if (p.z <= .02f) continue; if (s.damagePointTimeStamps != null && i < s.damagePointTimeStamps.Length) s.damagePointTimeStamps[kept] = s.damagePointTimeStamps[i]; d[kept++] = p; } for (int i = kept; i < n; i++) d[i] = Vector4.zero; s.currentDamagePointCount = kept; if (kept == 0 && s.bulletHolePoints != null) for (int i = 0; i < s.bulletHolePoints.Length; i++) s.bulletHolePoints[i] = Vector4.zero; s.Sync();
            if (l.CirculationBehaviour.GetAmountOfBlood() < .9f) { var b = l.GetOriginalBloodType(); if (b != null) c.AddLiquid(b, dt * .2f); }
        }
        internal void Wake() { who.Braindead = false; who.BrainDamaged = false; who.OxygenLevel = 1f; who.ShockLevel = 0f; who.PainLevel = 0f; who.Consciousness = 1f; who.SeizureTime = 0f; foreach (var q in P) if (In(q)) { q.l.Health = Mathf.Max(q.l.Health, q.l.InitialHealth * .5f); q.l.CirculationBehaviour.IsPump = q.l.CirculationBehaviour.WasInitiallyPumping; q.l.CirculationBehaviour.BloodFlow = 1f; } }
    }

    public class Skin1
    {
        internal string name; internal Sprite sprite; internal Color color; internal Vector4[] holes; internal float[] times; internal int n; internal float acid, rot, burn; internal Vector3 at; internal Quaternion turn; internal Vector2 v; internal Texture flesh, bone; static readonly string[] Tex = { "_FleshTex", "_BoneTex" };
        internal static Skin1 Of(LimbBehaviour l)
        {
            var h = l.SkinMaterialHandler; var r = h.renderer; var m = r.sharedMaterial; var k = new Skin1 { name = l.gameObject.name, sprite = r.sprite, color = r.color, holes = h.damagePoints != null ? (Vector4[])h.damagePoints.Clone() : null, times = h.damagePointTimeStamps != null ? (float[])h.damagePointTimeStamps.Clone() : null, n = h.currentDamagePointCount, acid = h.AcidProgress, rot = h.RottenProgress, burn = l.PhysicalBehaviour.BurnProgress, at = l.transform.position, turn = l.transform.rotation, v = l.PhysicalBehaviour.rigidbody.velocity }; if (m != null) { if (m.HasProperty(Tex[0])) k.flesh = m.GetTexture(Tex[0]); if (m.HasProperty(Tex[1])) k.bone = m.GetTexture(Tex[1]); } return k;
        }
        internal void Paint(Material m) { if (m == null) return; if (holes != null) m.SetVectorArray("_DamagePoints", holes); m.SetInt("_DamagePointCount", n); if (times != null) m.SetFloatArray("_DamagePointTimeStamp", times); m.SetFloat("_AcidProgress", acid); m.SetFloat("_RottenProgress", rot); m.SetFloat("_BurnProgress", burn); }
        internal void Dress(LimbBehaviour l) { var r = l.SkinMaterialHandler.renderer; r.sprite = sprite; r.color = color; var m = r.material; if (flesh != null) m.SetTexture(Tex[0], flesh); if (bone != null) m.SetTexture(Tex[1], bone); }
        internal void Wound(LimbBehaviour l) { var h = l.SkinMaterialHandler; if (holes != null && h.damagePoints != null) System.Array.Copy(holes, h.damagePoints, Mathf.Min(holes.Length, h.damagePoints.Length)); if (times != null && h.damagePointTimeStamps != null) System.Array.Copy(times, h.damagePointTimeStamps, Mathf.Min(times.Length, h.damagePointTimeStamps.Length)); h.currentDamagePointCount = n; h.AcidProgress = acid; h.RottenProgress = rot; l.PhysicalBehaviour.BurnProgress = burn; h.Sync(); }
    }

    public class Leftover : MonoBehaviour
    {
        internal Rigidbody2D rb; Material mat; internal Skin1 skin; internal Leftover up; internal PersonBehaviour whose; internal string kind; internal bool taken; internal Vector3 size; internal List<Skin1> looks;
        internal static Leftover Of(LimbBehaviour l, PersonBehaviour who)
        {
            var r = l.SkinMaterialHandler != null ? l.SkinMaterialHandler.renderer : null; if (r == null || r.sprite == null) return null; var t = l.transform; var go = new GameObject("Torn " + l.gameObject.name, typeof(SpriteRenderer)); go.layer = LayerMask.NameToLayer("Objects"); go.transform.position = t.position; go.transform.rotation = t.rotation; go.transform.localScale = t.lossyScale;
            var o = go.AddComponent<Leftover>(); o.whose = who; o.kind = l.SpeciesIdentity; o.size = who.transform.localScale; o.skin = Skin1.Of(l); var s = go.GetComponent<SpriteRenderer>(); s.sprite = r.sprite; s.color = r.color; s.sortingLayerID = r.sortingLayerID; s.sortingOrder = r.sortingOrder; var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); s.SetPropertyBlock(b); if (r.sharedMaterial != null) { s.sharedMaterial = o.mat = new Material(r.sharedMaterial); o.skin.Paint(o.mat); }
            var was = l.PhysicalBehaviour.rigidbody; var rb = o.rb = go.AddComponent<Rigidbody2D>(); rb.useAutoMass = false; rb.mass = was.mass; rb.velocity = was.velocity; rb.angularVelocity = was.angularVelocity; var bx = l.Collider as BoxCollider2D; var c = go.AddComponent<BoxCollider2D>(); if (bx != null) { c.size = bx.size; c.offset = bx.offset; } else { var q = r.sprite; c.size = new Vector2(q.rect.width, q.rect.height) / q.pixelsPerUnit * .86f; c.offset = (new Vector2(q.rect.width, q.rect.height) * .5f - q.pivot) / q.pixelsPerUnit; } c.sharedMaterial = l.Collider != null ? l.Collider.sharedMaterial : null;
            var p = go.AddComponent<PhysicalBehaviour>(); p.Properties = l.PhysicalBehaviour.Properties; p.SpawnSpawnParticles = false; p.Deletable = true; p.Selectable = true; go.AddComponent<AudioSourceTimeScaleBehaviour>(); go.AddComponent<Meat>(); return o;
        }
        internal List<Leftover> Piece() { var L = new List<Leftover> { this }; for (int i = 0; i < L.Count; i++) foreach (var o in FindObjectsOfType<Leftover>()) if (!L.Contains(o) && (o.up == L[i] && o.GetComponent<HingeJoint2D>() != null || L[i].up == o && L[i].GetComponent<HingeJoint2D>() != null)) L.Add(o); return L; }
        internal Skin1 Now() { skin.at = transform.position; skin.turn = transform.rotation; skin.v = rb.velocity; return skin; }
        void Start() { if (looks == null) looks = Looks(whose); }
        internal static List<Skin1> Looks(PersonBehaviour w) { var L = new List<Skin1>(); if (w != null && w.Limbs != null) foreach (var l in w.Limbs) if (l != null && l.SkinMaterialHandler != null && l.SkinMaterialHandler.renderer != null) L.Add(Skin1.Of(l)); return L; }
        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
    public class Meat : BloodContainer { public override Vector2 Limits { get { return new Vector2(0f, 1.4f); } } }

    public class Sprout : MonoBehaviour
    {
        List<Skin1> piece = new List<Skin1>(), looks; List<Leftover> old; int n; PersonBehaviour who;
        internal static bool From(List<Leftover> old, List<Skin1> looks, string kind, Vector3 size)
        {
            var a = ModAPI.FindSpawnable(kind == "Android" || kind == "Gorse" ? kind : "Human"); if (a == null || a.Prefab == null || old.Count == 0) return false; var go = Instantiate(a.Prefab, old[0].transform.position, Quaternion.identity); go.name = kind == "Android" || kind == "Gorse" ? kind : "Human"; go.transform.localScale = size; var s = go.AddComponent<Sprout>(); s.old = old; s.looks = looks; s.Hide(); return true;
        }
        void Hide() { who = GetComponent<PersonBehaviour>(); if (who == null) return; foreach (var q in GetComponentsInChildren<PhysicalBehaviour>()) q.SpawnSpawnParticles = false; foreach (var l in GetComponentsInChildren<LimbBehaviour>()) { var r = l.GetComponent<SpriteRenderer>(); if (r != null) r.enabled = false; var b = l.GetComponent<Rigidbody2D>(); if (b != null) b.simulated = false; } }
        void FixedUpdate()
        {
            if (who == null || who.Limbs == null) { Destroy(this); return; } if (++n < 5) return; foreach (var o in old) if (o != null) piece.Add(o.Now()); if (old[0] == null || piece.Count == 0) { Destroy(gameObject); return; } var f = Flesh.Of(who); if (looks != null) foreach (var k in looks) foreach (var l in who.Limbs) if (l != null && l.gameObject.name == k.name) k.Dress(l); LimbBehaviour first = null; var kept = new List<LimbBehaviour>();
            foreach (var l in who.Limbs) { if (l == null) continue; Skin1 k = null; foreach (var q in piece) if (q.name == l.gameObject.name) k = q; if (k == null) continue; kept.Add(l); if (first == null || k == piece[0]) first = l; var r = l.SkinMaterialHandler.renderer; r.enabled = true; k.Dress(l); k.Wound(l); l.transform.position = k.at; l.transform.rotation = k.turn; var b = l.PhysicalBehaviour.rigidbody; b.simulated = true; b.position = k.at; b.rotation = k.turn.eulerAngles.z; b.velocity = k.v; b.angularVelocity = 0f; }
            if (first == null) { Destroy(gameObject); return; } foreach (var l in kept) { var u = l.Joint != null && l.Joint.connectedBody != null ? l.Joint.connectedBody.GetComponent<LimbBehaviour>() : null; if (l.Joint != null && !kept.Contains(u)) f.Untie(l); }
            foreach (var l in who.Limbs) if (l != null && !kept.Contains(l)) { foreach (var r in l.GetComponents<SpriteRenderer>()) r.enabled = true; f.Vanish(l); } f.Pin(first); var h = gameObject.AddComponent<Healing>(); h.once = true; foreach (var o in old) if (o != null) { o.GetComponent<SpriteRenderer>().enabled = false; o.GetComponent<Collider2D>().enabled = false; o.rb.simulated = false; Destroy(o.gameObject); } Destroy(this);
        }
    }
}
