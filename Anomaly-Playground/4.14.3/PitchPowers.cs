
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class Pitch
    {
        static readonly string[] Slots1 = { "Head", "Front arm", "Back arm", "Chest", "Feet" };
        static readonly string[] ArmN = { "Lash: pull", "Heavy fist", "Blade", "Lash: push", "Lash: latch" }, ArmA = { "Shoots out and drags them in by the place it hits. Hold to keep hold of them. On a wall or anything heavy, hold and he pulls himself there", "A fist of slime the size of a man", "The arm grows a real edge. Use it again to thrust: hold to leave it in, let go to pull it out. Swap away to put it back", "Shoots out and shoves them away. Hold to keep pushing. On a wall or the floor it throws him the other way", "Shoots out and stays on, no pulling and no pushing. It stretches, and springs back. Off a ceiling he swings and bounces on it. Use it again to let go" };
        static readonly string[][] Powers = { new[] { "Mask", "Bite", "Ragdoll" }, ArmN, ArmN, new[] { "Hands", "Sharpen", "Regrow", "Grow huge", "Spikes", "Go inside", "Let go" }, new[] { "Leap", "Drag" } };
        static readonly string[][] About1 = {
            new[] { "Peels back off his face, or closes over it again", "Pulls somebody in and bites their head off. Point at them", "Finisher. By the head, from side to side, into the floor. Point at them" }, ArmA, ArmA,
            new[] { "Four more, out of his back. Hold and lead them. While you lead them, press the other of F and H to grab or let go. Tap to throw. Or drag one yourself, F on it to grab", "Those hands turn to points. Hold Hands to lead them: each one stabs at the mouse", "Grows back every part he is missing, wherever the old one is", "All muscle. Use it again to go back", "Spikes out of all of him at once", "Sinks into him until there is nothing to see. Use any power and it comes out again", "Slides off him and goes looking for somebody else" },
            new[] { "Jumps at the mouse", "Takes somebody by the feet and pulls them over. Point at them" } };
        public bool Here { get { return this != null && !dead && host != null; } } public string Title { get { return "Pitch"; } } public string Count { get { return Mathf.RoundToInt(mass * 100f) + "% slime"; } } public string[] Parts { get { return Slots1; } } public string[][] Names { get { return Powers; } } public string[][] Notes { get { return About1; } } public bool Dark { get { return true; } }
        internal readonly int[] pick = new int[5]; public int Picked(int s) { return pick[s]; } public SpriteRenderer Like { get { return sr; } } public void Fire(int s) { PitchKeys.Begin(this, s, true); }
        public long Stamp { get { long n = Mathf.RoundToInt(mass * 100f); for (int s = 0; s < 5; s++) { n = n * 7 + pick[s]; for (int k = 0; k < Powers[s].Length; k++) n = n * 2 + (IsOn(s, k) ? 1 : 0); } return n; } }
        public bool IsOn(int s, int k)
        {
            if (s == 0) return k == 0 ? mask : cur != null && cur.kind == (k == 1 ? 0 : 2); if (s == 1 || s == 2) { if (k == 4) { var h = s == 1 ? handA : handB; foreach (var q in quick) if (q.kind == 0 && q.h == h && q.rope != null) return true; return false; } return k == 2 && blade[s - 1]; } if (s == 3) return k == 0 ? arms != null && !back1 : k == 1 ? sharp : k == 2 ? renew : k == 3 ? hulk : k == 5 ? suit : false; return k == 1 && cur != null && cur.kind == 1;
        }
        public void Choose(int s, int k) { pick[s] = k; if ((s == 1 || s == 2) && k != 2) blade[s - 1] = false; }
        internal int SlotOf(LimbBehaviour l) { string n = l.gameObject.name; return n.Contains("Head") ? 0 : n.Contains("Arm") ? (n.Contains("Front") ? 1 : 2) : n.Contains("Leg") || n.Contains("Foot") ? 4 : 3; }
        internal LimbBehaviour LimbOf(int s) { return s == 0 ? head : s == 1 ? handA : s == 2 ? handB : s == 3 ? chest : footA != null ? footA : footB; }
        static readonly int[] Next = { 3, 2, 0, 4, 1 };
        internal void Swap(int s) { Choose(s, s == 1 || s == 2 ? Next[pick[s]] : (pick[s] + 1) % Powers[s].Length); var l = LimbOf(s); if (l != null) SandWord.Say(Powers[s][pick[s]], l.transform, sr, .12f); }
        internal bool Wants(int s) { return s == 0 && pick[0] > 0 || s == 4 && pick[4] == 1; }

        internal bool Press(int s)
        {
            if (host == null) return false; if (tick - t0 < tot) { Say("Not until it has all of him"); return false; } int k = pick[s]; Vector2 m = Aimed.At(host, LimbOf(s), Face, Mouse, 2.6f); float K = Size; if (suit && !(s == 3 && k == 5)) suit = false;
            if (s == 0) { if (k == 0) mask = !mask; return false; }
            if (s == 1 || s == 2)
            {
                var h = s == 1 ? handA : handB; if (h == null || flesh.Lost(h)) { Say("That arm is not there yet"); return false; } Vector2 p = Hand(h), d = (m - p).sqrMagnitude > .01f ? (m - p).normalized : new Vector2(Face, 0f);
                if (k == 0 || k > 2) { bool was = false; for (int i = quick.Count - 1; i >= 0; i--) if (quick[i].kind == 0 && quick[i].h == h) { if (quick[i].mode == 2 && quick[i].rope != null) was = true; End(quick[i]); quick.RemoveAt(i); } if (was) return false; quick.Add(new Quick { kind = 0, mode = k == 0 ? 0 : k - 2, h = h, p = p, v = d * 52f * V, end = m, life = 100, held = true }); return k != 4; } else if (k == 1) quick.Add(new Quick { kind = 1, h = h, v = new Vector2(Mathf.Abs(m.x - Middle.x) < .2f ? Face : Mathf.Sign(m.x - Middle.x), 0f), life = 19, end = m }); else if (!blade[s - 1]) { blade[s - 1] = true; SandWord.Say("Blade on", h.transform, sr, .12f); } else { quick.RemoveAll(q => q.kind == 2 && q.h == h); Unglue(20); quick.Add(new Quick { kind = 2, h = h, v = d, life = 16, held = true }); return true; } return false;
            }
            if (s == 3)
            {
                if (k == 0) { if (arms == null || back1) { Out(); lead1 = true; } else lead1 = false; return true; }
                if (k == 1) { if (arms == null || back1) Out(); sharp = !sharp; foreach (var a in arms) Drop(a); Say(sharp ? "All points now. Swap to Hands and hold to stab with them" : "Hands again"); return false; }
                if (k == 2) { if (!Missing) { Say("He has everything"); return false; } renew = true; return false; } if (k == 3) { hulk = !hulk; if (hulk) suit = false; return false; } if (k == 4) { var q = new Quick { kind = 3, life = 24, S = new Vector4[22], hit = new HashSet<PersonBehaviour>() }; for (int i = 0; i < 22; i++) { float a = Rnd(0f, Tau); q.S[i] = new Vector4(Mathf.Cos(a) * .7f, Rnd(-80f, 60f) * K, a, Rnd(80f, 140f) * K); } quick.Add(q); Shake(6f, Middle); return false; }
                if (k == 5) { suit = !suit; if (suit) hulk = false; Say(suit ? "It goes in. Nobody would know" : "It comes back out over him"); return false; } Leave(new Vector2(Face * 7f, 7f) * V * .7f); return false;
            }
            if (k == 0) { Unglue(40); Vector2 p = Middle; Vector2 v = new Vector2(Mathf.Clamp((m.x - p.x) / U * .045f, -19f, 19f), Mathf.Clamp(12f + Mathf.Max(0f, (m.y - p.y) / U) * .018f, 12f, 21f)) * V * .8f; foreach (var l in L) if (l != null) l.PhysicalBehaviour.rigidbody.velocity = v; Knock(p - new Vector2(0f, 90f * K * U), 30f * U, 0f, 1f, 50, .02f); }
            return false;
        }

        class Act { internal int kind, t, open, done, n; internal PersonBehaviour q; internal float s, x; } Act cur;
        internal void Go(int s, PersonBehaviour q)
        {
            if (host == null || q == null || q == host || cur != null) return; if (tick - t0 < tot) { Say("Not until it has all of him"); return; } var c = Trunk(q); if (c == null) return; float far = ((Vector2)c.transform.position - Middle).magnitude; if (far > 11f) { Say("Too far for it to reach"); return; }
            if (s == 0 && pick[0] == 1) { if (Head1(q) == null) { Say("Point at somebody with a head"); return; } mask = false; } if (s == 0 && pick[0] == 2 && far > 5f) { Say("Get closer first"); return; } cur = new Act { kind = s == 4 ? 1 : pick[0] == 1 ? 0 : 2, q = q, s = Mathf.Sign(c.transform.position.x - Middle.x), x = Middle.x };
        }
        static LimbBehaviour Part1(PersonBehaviour q, string n) { foreach (var l in q.Limbs) if (l != null && l.gameObject.activeSelf && !l.PhysicalBehaviour.isDisintegrated && l.gameObject.name.Contains(n)) return l; return null; }
        internal static LimbBehaviour Trunk(PersonBehaviour q) { var l = Part1(q, "MiddleBody"); if (l == null) l = Part1(q, "UpperBody"); if (l == null) foreach (var o in q.Limbs) if (o != null && o.gameObject.activeSelf && !o.PhysicalBehaviour.isDisintegrated) return o; return l; }
        static LimbBehaviour Head1(PersonBehaviour q) { return Part1(q, "Head"); }
        static void All1(PersonBehaviour q, System.Action<Rigidbody2D, LimbBehaviour> f) { foreach (var l in q.Limbs) if (l != null && l.PhysicalBehaviour.rigidbody.simulated) f(l.PhysicalBehaviour.rigidbody, l); }
        static Vector2 G { get { return Physics2D.gravity / 60f; } }

        void Doing()
        {
            var B = cur; if (B == null) return; B.t++; Unglue(10); var q = B.q; var c = q != null ? Trunk(q) : null; if (c == null && B.done == 0) { cur = null; return; } float K = Size; Vector2 P = chest.transform.position;
            if (B.kind == 0)
            {
                Vector2 H = head.transform.position; if (B.done > 0) { if (B.t > B.done + 34) { cur = null; return; } Maw(H, H + new Vector2(Face * 17f * K, -4f) * U, .1f + .09f * Mathf.Abs(Mathf.Sin(B.t * .45f))); return; } var Q = Head1(q); if (Q == null || B.t > (B.open > 0 ? B.open + 90 : 150)) { cur = null; return; }
                Vector2 b0 = c.transform.position, to = H + new Vector2(B.s * 30f * K, -4f * K) * U, d = to - (Vector2)Q.transform.position; float reach = Mathf.Min(1f, B.t / 9f); foreach (int s in Two) Rope(P + new Vector2(0f, 6f * K * U), Vector2.Lerp(P, b0 + new Vector2(0f, s * 18f * U), reach), 6f * K, 4f, -14f, 3f); if (B.t < 9) return;
                All1(q, (r, l) => { r.velocity = r.velocity * .74f + Vector2.ClampMagnitude(d / U * .05f, 8f) * V - G * r.gravityScale * .8f; }); q.AddPain(.1f); if (d.magnitude > 170f * K * U && B.t % 50 == 10) foreach (var l in L) if (l != null) l.PhysicalBehaviour.rigidbody.velocity = new Vector2(Mathf.Clamp(-d.x * 3f, -9f, 9f), 4.6f);
                if (B.open == 0 && d.magnitude < 42f * K * U) B.open = B.t; if (B.open == 0) return; int z = B.t - B.open; if (z == 2) Foley.Play("tear", .4f, .6f, q); float op = z < 40 ? Mathf.Min(1f, z / 26f) : Mathf.Max(0f, 1f - (z - 40) / 3f); Maw(H, Q.transform.position, op);
                if (z >= 43) { Foley.Play("bone", 1f, .8f, q); Foley.Play("tear", 1f, .85f, q); Foley.Play("flesh", .9f, .8f); B.done = B.t; Vector2 at = Q.transform.position; Shake(16f, at); Q.CirculationBehaviour.Cut(at, Vector2.up); Q.Crush(); var u = Part1(q, "UpperBody"); if (u != null) { u.CirculationBehaviour.BleedingRate += 25f; for (int i = 0; i < 4; i++) u.CirculationBehaviour.Cut((Vector2)u.transform.position + new Vector2(Rnd(-.05f, .05f), .13f), new Vector2(Rnd(-.4f, .4f), 1f)); } All1(q, (r, l) => { r.velocity = new Vector2(B.s * 2f, .6f); }); mass = 1f; Say("A head shorter"); }
                return;
            }
            if (B.kind == 1)
            {
                var foot = Part1(q, "Foot"); if (foot == null) foot = Part1(q, "Leg"); if (foot == null) foot = c; var mine = footA != null ? footA : footB != null ? footB : chest; if (B.t > 190) { cur = null; return; } Vector2 a = mine.transform.position, f1 = foot.transform.position; float dx = f1.x - a.x, g = Mathf.Min(1f, B.t / (6f + Mathf.Abs(dx) / U * .03f)), y0; float s1 = Mathf.Sign(dx); int n = Mathf.Max(3, (int)(Mathf.Abs(dx * g) / (26f * U))); Vector2 last = a;
                for (int i = 1; i <= n; i++) { Vector2 b = new Vector2(a.x + dx * g * i / n, a.y); if (Floor(new Vector2(b.x, Mathf.Max(a.y, f1.y) + .1f), out y0)) b.y = y0 + (3f + Mathf.Abs(Mathf.Sin(i * 1.3f + tick * .2f)) * 5f) * U; Rope(last, b, 5f, 5f); Rope(last + new Vector2(0f, 4f * U), b + new Vector2(0f, 4f * U), 3.5f, 3.5f); last = b; } if (g < 1f) return;
                Rope(last, f1, 6f, 5f, 0f, 2f); for (int i = 0; i < 4; i++) ex.Add(new Ball { x = f1.x + Mathf.Sin(tick * .2f + i * 1.6f) * 8f * U, y = f1.y + (12f - i * 8f) * U, r = 13f * U }); if (B.n == 0) { B.n = 1; All1(q, (r, l) => { bool up1 = l.gameObject.name.Contains("Body") || l.gameObject.name.Contains("Head"); r.velocity = new Vector2(up1 ? s1 * 5f : -s1 * 9f, 3f) * V; }); q.ShockLevel += .3f; }
                All1(q, (r, l) => { bool leg = l.gameObject.name.Contains("Leg") || l.gameObject.name.Contains("Foot"); r.velocity = new Vector2(r.velocity.x * (leg ? .9f : .95f) - s1 * (leg ? 1.7f : .6f) * V, r.velocity.y); }); if (Mathf.Abs(((Vector2)c.transform.position).x - P.x) < 70f * K * U) { Beast.Ouch(c, 8f, c.transform.position, false); cur = null; } return;
            }
            var h = handA != null && !flesh.Lost(handA) ? handA : handB != null && !flesh.Lost(handB) ? handB : chest; Vector2 from = h == chest ? P : Hand(h); var hold = Head1(q); if (hold == null) hold = c; float k = Mathf.Clamp01(B.t / 8f); Rope(from, Vector2.Lerp(from, hold.transform.position, k), 8f, k >= 1f ? 11f : 4f, -10f, 3f); if (B.t < 8) return; float gy; if (!Floor(new Vector2(B.x, P.y), out gy)) gy = P.y - 1.2f;
            int t = B.t - 8; Vector2 goal; if (t < 18) goal = new Vector2(B.x + B.s * .5f, gy + 2.3f); else { int beat = 0, in1 = t - 18; while (beat < Beats.Length && in1 >= Beats[beat]) { in1 -= Beats[beat]; beat++; } int beatL = beat < Beats.Length ? Beats[beat] : 15, up1 = beatL - 9; float side = beat % 2 == 0 ? B.s : -B.s; goal = new Vector2(B.x + side * 1.65f, in1 < up1 ? gy + 2.2f : gy + .1f); if (in1 == up1) Foley.Play("whoosh", .5f + beat * .1f, .75f); if (in1 == up1 + 6) { bool big1 = beat == Beats.Length - 1; Foley.Play("flesh", .8f + beat * .05f, 1f - beat * .04f); Foley.Play("tap-stone", .7f, .8f); if (beat > 0) Foley.Play("bone", .9f, .95f, q); if (big1) { Foley.Play("boom", 1f); Foley.Play("stone", 1f, .7f); } Shake(big1 ? 34f : 14f + beat * 3f, c.transform.position); foreach (var l in q.Limbs) if (l != null && l.gameObject.activeSelf && Random.value < .55f) { Beast.Ouch(l, Rnd(6f, 14f), l.transform.position, false); if (Random.value < .22f) l.BreakBone(); } foreach (var l in L) if (l != null && Random.value < .4f) l.PhysicalBehaviour.rigidbody.velocity *= .5f; if (Bunker.me != null && hk > .5f) Bunker.me.Bite(new Vector2(c.transform.position.x, gy), .16f, Vector2.up, 3); } if (beat >= Beats.Length) { All1(q, (r, l) => { r.velocity = new Vector2(-B.s * 8f, 4f); }); cur = null; return; } }
            Vector2 e = goal - (Vector2)c.transform.position; All1(q, (r, l) => { r.velocity = Vector2.Lerp(r.velocity, Vector2.ClampMagnitude(e * 13f, 15f), .5f) - G * r.gravityScale * .8f; });
        }
        static readonly int[] Beats = { 24, 21, 17, 26, 44 };
        static readonly int[] Two = { -1, 1 };
        void Maw(Vector2 h, Vector2 q, float o)
        {
            float K = Size; Vector2 d = q - h; float D = Mathf.Max(16f * K, d.magnitude / U), a = Mathf.Atan2(d.y, d.x), c = Mathf.Cos(a), s1 = Mathf.Sin(a); System.Func<float, float, Vector2> at = (u, v) => h + new Vector2(c * u - s1 * v, s1 * u + c * v) * U;
            foreach (int s in Two) { Vector2 p0 = at(-4f * K, s * 7f * K); for (int i = 1; i <= 9; i++) { float t = i / 9f, u = (D + 19f * K) * t, v = s * (7f + (26f * o + 5f) * Mathf.Sin(Mathf.Min(1f, t * 1.16f) * Mathf.PI * .74f) * (1f - .35f * t * (1f - o))) * K; Vector2 p1 = at(u, v); Rope(p0, p1, (9f - 4f * t) * K, (9f - 4.4f * t) * K); if (i > 2 && i % 2 == 1) Rope(p1, at(u + 3f * K, v - s * (9f + o * 6f) * K), 2.6f * K, .6f); p0 = p1; } }
        }

        class Quick { internal int kind, t, life, n; internal LimbBehaviour h; internal Vector2 p, v, end; internal Vector4[] S; internal HashSet<PersonBehaviour> hit = new HashSet<PersonBehaviour>(); internal Rigidbody2D got; internal PersonBehaviour who; internal bool held, stuck, caught, back; internal int mode; internal TargetJoint2D j; internal DistanceJoint2D rope; internal Vector2 to; internal float rest, heavy; internal Transform on; internal Vector2 there; internal HashSet<Rigidbody2D> things = new HashSet<Rigidbody2D>(); } readonly List<Quick> quick = new List<Quick>(); readonly bool[] blade = new bool[2];
        static void End(Quick q) { if (q.j != null) Destroy(q.j); if (q.rope != null) Destroy(q.rope); q.j = null; q.rope = null; }
        bool Other(Collider2D c, out Rigidbody2D r, out LimbBehaviour l) { r = c.attachedRigidbody; l = null; if (r == null || c.isTrigger || r == rb || r.bodyType != RigidbodyType2D.Dynamic || r.constraints == RigidbodyConstraints2D.FreezeAll || r.mass < .02f) return false; l = c.GetComponent<LimbBehaviour>(); return l == null || l.Person != host; }
        void Quicks()
        {
            float K = Size; Vector2 P = Middle; for (int z = quick.Count - 1; z >= 0; z--)
            {
                var q = quick[z]; q.t++; if (q.t > q.life || q.kind < 3 && (q.h == null || flesh.Lost(q.h))) { End(q); quick.RemoveAt(z); continue; } Rigidbody2D r; LimbBehaviour l; Vector2 a = q.h != null ? Hand(q.h) : P;
                if (q.kind == 0)
                {
                    float Far = 11f * Mathf.Sqrt(K); if (q.on == null && q.stuck || q.got == null && q.caught || q.got != null && (!q.got.simulated || q.who != null && !q.got.gameObject.activeSelf)) { q.life = q.t; continue; }
                    if (!q.stuck && !q.caught && !q.back)
                    {
                        Vector2 was = q.p; q.p += q.v / 60f; q.v.y -= .06f; if ((q.p - a).magnitude > Far) { q.back = true; q.life = q.t + 16; }
                        int nw = Physics2D.LinecastNonAlloc(was, q.p, ray, SandWorld.SolidMask); float bd = 1e9f; Collider2D bc = null; Vector2 at = q.p; for (int i = 0; i < nw; i++) { var c = ray[i].collider; if (ray[i].distance < bd && (Still(c) || Other(c, out r, out l) && c.GetComponent<PitchTip>() == null && c.GetComponent<PitchBlade>() == null)) { bd = ray[i].distance; bc = c; at = ray[i].point; } }
                        if (bc == null) { int n = Physics2D.OverlapCircleNonAlloc(q.p, .1f, near, SandWorld.SolidMask); for (int i = 0; i < n && bc == null; i++) if (Other(near[i], out r, out l) && near[i].GetComponent<PitchTip>() == null && near[i].GetComponent<PitchBlade>() == null) { bc = near[i]; at = bc.ClosestPoint(q.p); } }
                        if (bc != null)
                        {
                            Vector2 u = q.v.normalized; q.p = at; q.n = q.t; q.back = false; bool fixed1 = Still(bc); r = bc.attachedRigidbody; l = bc.GetComponent<LimbBehaviour>(); if (fixed1 || l == null && r.mass > 3f && q.mode < 2) { q.stuck = true; q.on = bc.transform; q.there = q.on.InverseTransformPoint(at); Shake(2f, at); q.life = q.t + 12; }
                            else { q.caught = true; q.got = r; q.who = l != null ? l.Person : null; q.there = r.transform.InverseTransformPoint(at + u * .03f); q.to = at; if (l != null) Beast.Ouch(l, q.mode == 0 ? 8f : q.mode == 1 ? 11f : 2f, at, q.mode == 0); if (q.mode == 1) { r.velocity += u * 6f * Mathf.Min(1f, 1f / r.mass); Shake(4f, at); } if (q.mode < 2) q.j = Hook(r, q.there, at); q.life = q.t + (q.mode == 1 ? 24 : 60); }
                            if (q.mode == 2) { var hr = q.h.PhysicalBehaviour.rigidbody; q.rope = hr.gameObject.AddComponent<DistanceJoint2D>(); q.rope.autoConfigureConnectedAnchor = false; q.rope.autoConfigureDistance = false; q.rope.maxDistanceOnly = true; q.rope.enableCollision = true; q.rope.anchor = q.h.transform.InverseTransformPoint(a); var br = fixed1 ? bc.attachedRigidbody : r; q.rope.connectedBody = br; q.rope.connectedAnchor = br != null ? (Vector2)br.transform.InverseTransformPoint(at) : at; q.rest = Mathf.Max(.3f, (at - a).magnitude + .04f); q.rope.distance = q.rest * (1f + .75f * Give) + .05f + .3f * Give; }
                        }
                    }
                    else if (q.back) q.p += (a - q.p) * .24f;
                    else
                    {
                        q.p = q.stuck ? (Vector2)q.on.TransformPoint(q.there) : (Vector2)q.got.transform.TransformPoint(q.there); Vector2 d = q.p - a; float far = d.magnitude; Vector2 u = d / Mathf.Max(.01f, far); if (far > Far * 2f) { q.life = q.t; continue; }
                        if (q.mode == 2) { q.life = q.t + 10; if (q.rope == null) { q.life = q.t; continue; } if (q.stuck && d.y > .4f) Unglue(4); }
                        else if (q.stuck)
                        {
                            int on1 = q.t - q.n; bool act1 = q.mode == 0 ? q.held && on1 < 500 : on1 < 9 || q.held && on1 < 34; q.life = act1 ? q.t + 12 : Mathf.Min(q.life, q.t + 10); if (act1 && (q.mode == 1 || far > .5f)) Unglue(4); if (act1) { Vector2 v = q.mode == 0 ? u * Mathf.Min(12f, far * 7f) : -u * 13f; foreach (var o in L) if (o != null && !flesh.Lost(o)) { var w = o.PhysicalBehaviour.rigidbody; w.velocity = Vector2.Lerp(w.velocity, v, o == q.h ? .4f : .2f) - G * (w.gravityScale * .85f); } }
                        }
                        else if (q.mode == 0)
                        {
                            Vector2 end = a + u * .3f; q.to = Vector2.MoveTowards(q.to, end, 15f / 60f); if ((q.to - q.p).magnitude > 1f) q.to = q.p + (q.to - q.p).normalized; if (q.j != null) q.j.target = q.to; if (q.held && q.t - q.n < 900) q.life = q.t + 12; else if (far < .55f) q.life = q.t;
                        }
                        else
                        {
                            Vector2 dir = q.v.normalized, end = a + dir * Far; q.to = Vector2.MoveTowards(q.to, end, 17f / 60f); if ((q.to - q.p).magnitude > 1f) q.to = q.p + (q.to - q.p).normalized; if (q.j != null) q.j.target = q.to; if (q.held && q.t - q.n < 300) q.life = q.t + 12; if (far > Far * .97f && !q.held) q.life = q.t;
                        }
                    }
                    bool tight = q.stuck || q.caught; float len1 = (q.p - a).magnitude, slack = q.rope != null ? Mathf.Max(0f, q.rest - len1) : 0f, slim = q.rope != null ? Mathf.Clamp(Mathf.Sqrt(q.rest / Mathf.Max(.1f, len1)), .55f, 1f) : 1f; Rope(a, q.p, (q.mode == 1 ? 7f : 6f) * K * slim, (q.mode == 1 && tight ? 5f : 2.4f) * slim, Mathf.Min(90f, slack / U * .5f), tight ? 1.5f : 7f); if (tight) { ex.Add(new Ball { x = q.p.x, y = q.p.y, r = 9f * U }); ex.Add(new Ball { x = q.p.x + .04f, y = q.p.y - .03f, r = 6f * U }); ex.Add(new Ball { x = q.p.x - .05f, y = q.p.y + .02f, r = 6f * U }); } else Rope(q.p, q.p + (q.p - a).normalized * 9f * U, 4.5f, 1.2f);
                }
                else if (q.kind == 1)
                {
                    float s = q.v.x, u = q.t < 8 ? q.t / 8f : 1f, go = q.t < 8 ? 0f : Mathf.Min(1f, (q.t - 7) / 4f), sz = (10f + 20f * u) * K * (q.t > 14 ? 1f - (q.t - 14) / 7f : 1f); Vector2 to = (q.end - P).normalized; Vector2 c = Vector2.Lerp(a, P, .35f) + new Vector2(-s * 16f * (1f - go) * u, 10f * u) * U * K + to * (go * 86f * K * U); Rope(P, c, 9f * K, sz * .55f, 0f, 0f); for (int i = 0; i < 7; i++) { float b = i / 7f * Tau; ex.Add(new Ball { x = c.x + Mathf.Cos(b) * sz * .5f * U, y = c.y + Mathf.Sin(b) * sz * .5f * U, r = sz * .95f * U }); }
                    if (q.t >= 9 && q.t < 14) { int n = Physics2D.OverlapCircleNonAlloc(c, sz * U, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) if (Other(near[i], out r, out l)) { if (l != null && l.Person != null) { if (!q.hit.Add(l.Person)) continue; Beast.Ouch(l, 26f, c, false); if (Random.value < .5f) l.BreakBone(); All1(l.Person, (o, m) => { o.velocity = to * Rnd(9f, 12f) * Mathf.Sqrt(K) + Vector2.up * 2.2f; }); Shake(12f, c); } else if (q.things.Add(r)) { r.velocity += to * 13f * Mathf.Min(1f, 2.5f * K / r.mass); Shake(8f, c); } } if (q.t == 11 && Bunker.me != null && Solid(c + to * sz * U)) { Bunker.me.Bite(c + to * sz * U, .22f * K, -to, 4); Shake(9f, c); } }
                }
                else if (q.kind == 2)
                {
                    Vector2 d = q.v; float turn = Mathf.DeltaAngle(q.h.transform.eulerAngles.z - 90f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); var hr = q.h.PhysicalBehaviour.rigidbody; var ua = flesh.Above(q.h); var st1 = steel[q.h == handA ? 0 : 1]; if (st1 != null) st1.keep = q.held && q.t < 600;
                    if (q.t < 13) hr.angularVelocity = Mathf.Clamp(turn * 22f, -1500f, 1500f); if (q.t < 5) hr.velocity = Vector2.Lerp(hr.velocity, -d * 3f, .4f); else if (q.t < 13) { hr.velocity = Vector2.Lerp(hr.velocity, d * 15f * Mathf.Sqrt(K), .6f); if (ua != null) ua.PhysicalBehaviour.rigidbody.velocity = Vector2.Lerp(ua.PhysicalBehaviour.rigidbody.velocity, d * 8f, .4f); }
                    else if (q.held && q.t < 600 && st1 != null && st1.Stuck) q.life = q.t + 10; else if (q.n == 0) { q.n = q.t; q.life = q.t + 9; if (st1 != null) { st1.keep = false; st1.Free(); } } else { hr.velocity = Vector2.Lerp(hr.velocity, -d * 7f, .4f); }
                }
                else
                {
                    float k = q.t < 5 ? q.t / 5f : q.t > 16 ? Mathf.Max(0f, 1f - (q.t - 16) / 8f) : 1f; foreach (var w in q.S) { Vector2 o = P + new Vector2(w.x * 10f * K, w.y) * U, tip = o + new Vector2(Mathf.Cos(w.z), Mathf.Sin(w.z)) * w.w * k * U; Rope(o, tip, 6f * K, .8f); if (q.t > 6) continue; int n = Physics2D.LinecastNonAlloc(o, tip, ray, SandWorld.SolidMask); for (int i = 0; i < n; i++) if (Other(ray[i].collider, out r, out l) && q.things.Add(r)) { r.velocity += (tip - o).normalized * 5f * Mathf.Min(1f, 1f / r.mass); if (l != null) Beast.Ouch(l, 18f, ray[i].point, true); } }
                }
            }
            Blades();
        }

        class Arm { internal int i, cd; internal Vector2 p, v; internal Rigidbody2D b; internal LimbBehaviour l; internal bool pin, home; internal TargetJoint2D j; internal Vector2 at, tgt, rest; internal PitchTip tip; internal int jab; internal Vector2 dir; } Arm[] arms; bool back1, lead1; internal bool leading;
        void Out() { arms = new Arm[4]; for (int i = 0; i < 4; i++) { Vector2 p = Middle + new Vector2(-Face * (8f + i * 3f), 18f + i * 4f) * U; arms[i] = new Arm { i = i, p = p, tip = PitchTip.Make(this, i, p, sr) }; } for (int i = 0; i < 4; i++) for (int k = i + 1; k < 4; k++) foreach (var a in arms[i].tip.GetComponents<Collider2D>()) foreach (var b in arms[k].tip.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(a, b, true); back1 = false; }
        static void Drop(Arm a) { if (a.j != null) Destroy(a.j); a.j = null; a.b = null; a.l = null; }
        void In() { if (arms != null) foreach (var a in arms) { Drop(a); if (a.tip != null) Destroy(a.tip.gameObject); } arms = null; back1 = false; }
        internal void Grasp(int i) { if (arms == null || i >= arms.Length || sharp) return; var a = arms[i]; if (a.b != null) { Drop(a); a.cd = tick + 40; return; } a.cd = 0; Seize(a, .3f); }
        internal void GraspAll() { if (arms == null || sharp) return; bool any = false; foreach (var a in arms) if (a.b != null) any = true; foreach (var a in arms) { if (any) Drop(a); else Seize(a, .3f); } }
        bool Seize(Arm A, float r1)
        {
            int n = Physics2D.OverlapCircleNonAlloc(A.p, r1, near, SandWorld.SolidMask); Rigidbody2D r, br = null; LimbBehaviour l, bl = null; Vector2 bp = Vector2.zero; float bd = 1e9f; for (int i = 0; i < n; i++) { if (!Other(near[i], out r, out l) || near[i].GetComponent<PitchTip>() != null || near[i].GetComponent<PitchBlade>() != null) continue; Vector2 q = near[i].ClosestPoint(A.p); float d = (q - A.p).magnitude; if (d < bd) { bd = d; br = r; bl = l; bp = Vector2.Lerp(q, near[i].bounds.center, .15f); } }
            if (br == null) return false; Drop(A); A.b = br; A.l = bl; A.pin = false; A.at = br.transform.InverseTransformPoint(bp); A.tgt = bp; A.rest = bp - root1; A.j = Hook(br, A.at, bp); if (bl != null && bl.Person != null) bl.Person.AddPain(.2f); Fx.Sound(260f, 90f, .08f, .6f, .3f); return true;
        }
        Vector2 root1;
        static TargetJoint2D Hook(Rigidbody2D r, Vector2 at, Vector2 to) { var j = r.gameObject.AddComponent<TargetJoint2D>(); j.autoConfigureTarget = false; j.anchor = at; j.target = to; j.frequency = 7f; j.dampingRatio = 1f; j.maxForce = Heft(r); return j; }
        internal static float Give = 1f;
        static float Mass(Rigidbody2D r) { var l = r.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null) return r.mass; float m = 0f; foreach (var o in l.Person.Limbs) if (o != null && o.PhysicalBehaviour != null && o.PhysicalBehaviour.rigidbody != null && o.PhysicalBehaviour.rigidbody.simulated && Flesh.Of(l.Person).Joined(o)) m += o.PhysicalBehaviour.rigidbody.mass; return Mathf.Max(.05f, m); }
        void Springy(Quick q)
        {
            if (q.rope == null || q.h == null || q.stuck && q.on == null || q.caught && q.got == null) return; Vector2 a = q.h.transform.TransformPoint(q.rope.anchor), e = q.stuck ? (Vector2)q.on.TransformPoint(q.there) : (Vector2)q.got.transform.TransformPoint(q.there), u = e - a; float far = u.magnitude; u /= Mathf.Max(.01f, far); float x = far - q.rest; if (Give < .02f || x <= 0f) return; var h = q.h.PhysicalBehaviour.rigidbody; if (tick % 15 == 0 || q.heavy <= 0f) { q.heavy = Mass(h); if (q.got != null) q.heavy = Mathf.Min(q.heavy, Mass(q.got)); } float g = Mathf.Max(3f, Physics2D.gravity.magnitude), hang = (.16f * q.rest + .12f) * Give, k = q.heavy * g / hang, damp = .3f * Mathf.Sqrt(k * q.heavy); Vector2 v = h.GetPointVelocity(a) - (q.got != null ? q.got.GetPointVelocity(e) : Vector2.zero);
            float f = Mathf.Clamp(k * x + damp * -Vector2.Dot(v, u), 0f, q.heavy * g * 7f) * Time.fixedDeltaTime; h.AddForceAtPosition(u * f, a, ForceMode2D.Impulse); if (q.got != null) q.got.AddForceAtPosition(-u * f, e, ForceMode2D.Impulse);
        }
        static float Heft(Rigidbody2D r) { var l = r.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null) return Mathf.Min(170f, r.mass * 60f + 4f); float m = 0f; foreach (var o in l.Person.Limbs) if (o != null && o.PhysicalBehaviour != null && o.PhysicalBehaviour.rigidbody != null && o.PhysicalBehaviour.rigidbody.simulated) m += o.PhysicalBehaviour.rigidbody.mass; return m * 48f + 4f; }
        void LetAll() { In(); foreach (var q in quick) End(q); quick.Clear(); }
        internal void Released(float held)
        {
            foreach (var q in quick) q.held = false; if (!leading) return; leading = false; if (arms == null || held > .24f || lead1) { lead1 = false; return; } bool any = false; var sent = new HashSet<object>(); foreach (var a in arms) { if (a.b == null) continue; any = true; var b = a.b; var w = a.l != null ? a.l.Person : null; Drop(a); a.cd = tick + 30; if (!sent.Add(w != null ? (object)w : b)) continue; Vector2 v = (Mouse - b.position).normalized * (w != null ? 27f : Mathf.Max(12f, 34f - b.mass * 2f)) * V * .8f; if (w != null) All1(w, (o, l) => { o.velocity = v; }); else b.velocity = v; } if (!any) { back1 = true; sharp = false; }
        }
        void Hands()
        {
            if (arms == null) return; float K = Size, f = Face; Vector2 r1 = (Vector2)chest.transform.position + new Vector2(-f * 10f, 6f) * K * U, lead0 = Aimed.At(host, chest, f, Mouse, 1.7f), to = lead0 - r1; root1 = r1; float max = 430f * Mathf.Sqrt(K) * U, aim = Mathf.Atan2(to.y, to.x), D0 = Mathf.Min(max, to.magnitude); Vector2 ua = new Vector2(Mathf.Cos(aim), Mathf.Sin(aim)), side = new Vector2(-ua.y, ua.x), c0 = r1 + ua * D0; bool has = false; foreach (var a in arms) if (a.b != null) has = true; sk += ((sharp ? 1f : 0f) - sk) * .14f; int left = 0;
            foreach (var A in arms)
            {
                if (A.tip == null) { if (!back1) { A.tip = PitchTip.Make(this, A.i, A.p, sr); } else { A.home = true; continue; } } var body = A.tip.rb; A.p = body.position; bool drag = A.tip.Dragged; A.tip.Point(sharp && !back1); A.tip.Holding(A.b != null || back1);
                float o = A.i - 1.5f; if (A.b != null && (!A.b.simulated || A.l != null && A.l.PhysicalBehaviour.isDisintegrated)) Drop(A); if (A.b == null && A.j != null) Drop(A); Vector2 X;
                if (back1) X = r1; else if (leading) { X = c0 + side * o * (has || sharp ? 15f : 24f + 8f * Mathf.Sin(tick * .09f + A.i * 2f)) * U; if (sharp) X += ua * Mathf.Sin(tick * .42f + A.i * 1.7f) * 20f * U; }
                else { float a = Mathf.PI * .5f - o * .62f + f * .25f - Mathf.Sin(tick * .03f + A.i * 1.6f) * .22f, l = (A.b != null ? 120f : 88f + 14f * Mathf.Sin(tick * .041f + A.i * 2.2f)) * K * U; X = r1 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l; if (A.b != null) X = r1 + new Vector2(f * 128f * K + o * 8f, 46f * K - Mathf.Sin(tick * .04f + A.i) * 6f) * U; }
                Vector2 e = X - A.p; if (A.b != null) A.v = (A.v + e * .05f * Mathf.Min(1f, 3f / A.b.mass)) * .78f; else A.v = (A.v + e * (leading ? .13f : .05f)) * .68f; if (A.v.magnitude > 46f * U) A.v = A.v.normalized * 46f * U; float fast = A.v.magnitude / U;
                Vector2 look = A.p - r1; bool own1 = false; if (drag || !sharp || !leading || back1) { if (A.jab > 0) { A.jab = 0; A.tip.Free(); } }
                else
                {
                    look = lead0 - A.p; if (look.sqrMagnitude < .01f) look = ua; if (A.jab == 0) { X = c0 - ua * (58f + 10f * Mathf.Sin(tick * .1f + A.i)) * U + side * o * 30f * U; if (A.cd <= tick && (X - A.p).magnitude < .4f) { A.jab = 1; A.dir = (lead0 + Random.insideUnitCircle * .07f - A.p).normalized; } else { own1 = true; body.velocity = Vector2.ClampMagnitude(X - A.p, 1.4f) * 9f; } }
                    if (A.jab > 0) { own1 = true; A.jab++; look = A.dir; if (A.jab < 5) body.velocity = -A.dir * 2.4f; else if (A.jab < 14) { body.rotation = Mathf.Atan2(A.dir.y, A.dir.x) * Mathf.Rad2Deg - 90f; body.velocity = A.dir * 17f; if (A.tip.Stuck) { A.jab = 14; Shake(3f, A.p); } else if (Vector2.Dot(A.p - Mouse, A.dir) > .12f) A.jab = 26; } else if (A.jab == 14 && !A.tip.Stuck) A.jab = 26; else if (A.jab < 26) { if (A.jab == 25) A.tip.Free(); } else if (A.jab < 36) { A.tip.Free(); body.velocity = -A.dir * 9f; } else { A.jab = 0; A.cd = tick + (int)Rnd(3f, 16f); } }
                }
                A.tip.Leash(r1, max); A.tip.Plain(drag || A.b != null || back1); if (drag) { Vector2 far = A.p - r1; if (far.magnitude > max) { Vector2 u1 = far.normalized; body.position = A.p = r1 + u1 * max; float o1 = Vector2.Dot(body.velocity, u1); if (o1 > 0f) body.velocity -= u1 * o1; } if (sharp && body.velocity.magnitude > 2f) look = body.velocity; } else if (!own1) body.velocity = A.v * 60f;
                float ta = Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg - 90f; body.angularVelocity = Mathf.Clamp(Mathf.DeltaAngle(body.rotation, ta) * (sharp ? 26f : 14f), -1400f, 1400f);
                if (A.b != null)
                {
                    if (A.j == null) A.j = Hook(A.b, A.at, A.tgt); int with = 0; foreach (var q in arms) if (q.b != null && (q.b == A.b || A.l != null && q.l != null && q.l.Person == A.l.Person)) with++; Vector2 bp = A.b.transform.TransformPoint(A.at), T = drag ? Mouse : leading ? c0 + side * o * 12f * U : r1 + A.rest; T = r1 + Vector2.ClampMagnitude(T - r1, max);
                    A.tgt = Vector2.MoveTowards(A.tgt, T, (drag || leading ? 22f : 9f) / 60f); if ((A.tgt - bp).magnitude > .8f) A.tgt = bp + (A.tgt - bp).normalized * .8f; if (drag || leading) A.rest = A.tgt - r1; A.j.target = A.tgt; if (tick % 20 == A.i) A.j.maxForce = Heft(A.b) / Mathf.Max(1f, with * .7f);
                    body.velocity = Vector2.ClampMagnitude((bp - body.position) * 50f, 40f); if ((bp - body.position).magnitude > .35f) body.position = bp; A.tip.Leash(bp, .02f); A.p = bp; A.v = Vector2.zero; if ((bp - r1).magnitude > max * 1.7f) Drop(A);
                }
                if (back1 && (A.p - r1).magnitude < 20f * U) A.home = true; if (!A.home) left++;
                Vector2 mid = (r1 + A.p) * .5f + side * o * 30f * U * (leading ? 1f : 0f) + new Vector2(leading ? 0f : (o < 0f ? -18f : 18f) * K, 46f * K * Mathf.Min(1f, (A.p - r1).magnitude / (160f * U))) * U; int N1 = Mathf.Max(16, (int)((A.p - r1).magnitude / (4.4f * U))); float r0 = 6.4f * Mathf.Sqrt(K); for (int i = 0; i <= N1; i++) { float t = i / (float)N1, u = 1f - t; Vector2 q = (r1 - new Vector2(0f, A.i * 5f * K * U)) * (u * u) + mid * (2f * u * t) + A.p * (t * t); ex.Add(new Ball { x = q.x, y = q.y, r = (r0 + (3.2f - r0) * t) * (1.9f - .5f * sk * t) * U }); }
                A.tip.Along(r1, mid, A.p, !back1 && A.b == null && !sharp); Vector2 g = (A.p - mid).normalized; if (sharp) g = A.tip.transform.up; if (sk > .3f) Rope(A.p - g * 8f * U, A.p + g * 34f * sk * K * U, 5.4f * K, .8f); if (sk < .7f && !A.home) ex.Add(new Ball { x = A.p.x, y = A.p.y, r = 6.6f * Mathf.Sqrt(K) * (1f - sk) * 1.5f * U }); if (sk < .7f && !A.home) foreach (float z in Fing) { float a = Mathf.Atan2(g.y, g.x) + (A.b != null ? .35f : 1f) * z + Mathf.Sin(tick * .1f + z * 3f + A.i) * .14f, l = (A.b != null ? 15f : 12f) * K * (1f - sk); Rope(A.p, A.p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l * U, 3.2f * K, 1.4f); }
            }
            if (back1 && left == 0) In();
        }
        static readonly float[] Fing = { -.75f, 0f, .75f };

        void Powers1() { Hands(); if (host != null) Doing(); if (host != null) Quicks(); }
    }

    public class PitchKeys : MonoBehaviour
    {
        static PitchKeys me; internal static Pitch last; static Pitch hold; static int slot; static float at; static bool latch; static Pitch aim; static int aimSlot; static float aimAt; AimMark mark;
        internal static void Ready() { if (me == null) me = new GameObject("Pitch keys").AddComponent<PitchKeys>(); }
        static bool Down(int i) { return InputSystem.Has(SiltKeys.All[i].Id) ? InputSystem.Down(SiltKeys.All[i].Id) : Input.GetKeyDown(SiltKeys.All[i].Key); }
        static bool Held { get { return (InputSystem.Has(SiltKeys.All[0].Id) ? InputSystem.Held(SiltKeys.All[0].Id) : Input.GetKey(SiltKeys.All[0].Key)) || InputSystem.Has("activateDirect") && InputSystem.Held("activateDirect"); } }

        internal static void Begin(Pitch p, int s, bool menu = false)
        {
            if (p == null || hold != null && !latch) return; if (hold != null) Stop(); last = p; GlutKeys.last = null; GiftKeys.last = null; if (p.host == null) { hold = p; slot = -1; at = Time.unscaledTime; latch = menu; return; } if (s < 0) return;
            if (p.Wants(s)) { var q = menu ? null : Near(p); if (q != null) p.Go(s, q); else { aim = p; aimSlot = s; aimAt = Time.unscaledTime; } return; } if (p.Press(s)) { hold = p; slot = s; at = Time.unscaledTime; latch = menu; p.leading = s == 3; }
        }
        static void Stop() { var p = hold; hold = null; if (p == null) return; if (slot < 0) p.led = false; else p.Released(latch ? 9f : Time.unscaledTime - at); }
        static PersonBehaviour Near(Pitch p)
        {
            if (Global.main == null) return null; Vector2 m = Global.main.MousePosition; PersonBehaviour b = null; float d = .45f; foreach (var c in Physics2D.OverlapCircleAll(m, .45f, SandWorld.SolidMask)) { var l = c.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null || l.Person == p.host || l.PhysicalBehaviour.isDisintegrated) continue; float e = ((Vector2)c.bounds.center - m).magnitude; if (e < d) { d = e; b = l.Person; } } return b;
        }
        static Pitch Over(PhysicalBehaviour u, out int s) { s = -1; if (u == null) return null; var k = u.GetComponent<PitchSkin>(); if (k != null && k.it != null) { s = k.it.SlotOf(k.limb); return k.it; } var t = u.GetComponent<PitchTip>(); if (t != null && t.it != null) { s = 3; return t.it; } var b = u.GetComponent<PitchBlade>(); if (b != null) { var q = b.arm != null ? b.arm.GetComponent<PitchSkin>() : null; if (q != null) { s = q.it.SlotOf(b.arm); return q.it; } } return u.GetComponent<Pitch>(); }

        void Update()
        {
            if (mark != null && aim == null) { Destroy(mark.gameObject); mark = null; } if (Global.main == null || Pitch.All.Count == 0) { hold = null; aim = null; return; } if (PowerMenu.Open || Global.ActiveUiBlock || Global.main.GetPausedMenu()) { if (hold != null) Stop(); if (PowerMenu.Open && last != null && SandWorld.Men.Count == 0 && Down(2)) PowerMenu.Toggle(null); return; }
            Vector2 m = Global.main.MousePosition; var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null; int s; var over = Over(u, out s); bool silt = u != null && (u.GetComponent<SiltLimb>() != null || u.GetComponent<SiltHandle>() != null || u.GetComponent<SandShape>() != null); var p = over != null ? over : silt || GlutKeys.Over || GiftKeys.Over ? null : last;
            if (aim != null) { var q = Near(aim); if (mark == null && aim.Like != null) mark = AimMark.Make(aim.Like); if (mark != null) mark.At(m, q != null); if (aim.host == null || Input.GetMouseButtonDown(1) && Time.unscaledTime - aimAt > .15f || Time.unscaledTime - aimAt > 15f) { aim = null; return; } if (Input.GetMouseButtonDown(0) && Time.unscaledTime - aimAt > .08f && q != null) { aim.Go(aimSlot, q); aim = null; } }
            if (hold != null) { if (slot == 3 && Time.unscaledTime - at > .08f && (Down(0) && !latch || InputSystem.Has("activateDirect") && InputSystem.Down("activateDirect"))) hold.GraspAll(); if (latch ? Time.unscaledTime - at > .2f && (Down(0) || Input.GetMouseButtonDown(0)) : !Held && Time.unscaledTime - at > .04f) Stop(); return; }
            if (p == null) return; if (over == null && p.host != null) s = 1; if (Down(2) && over != null && GlutPilot.me == null) { if (p.host != null) { last = p; PowerMenu.Toggle(p, s); } else p.Say("Pitch has no powers till he has hold of somebody"); return; }
            if (Down(1) && over != null && p.host != null && s >= 0 && GlutPilot.me == null) { last = p; PowerWheel.Show(p, s, u.transform); } if (Down(0)) { if (aim != null) aim = null; else Begin(p, s); }
        }
        void FixedUpdate() { if (hold != null && slot < 0 && Global.main != null) { if (hold.host != null) { hold = null; return; } hold.Lead(Global.main.MousePosition); } }
    }
}
