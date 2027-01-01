
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public partial class SiltBody
    {
        internal void Unhand() { if (carrying) Drop(Vector2.zero); coreV = Vector2.zero; }
        internal void Restart() { t = 0f; laidDown = home1 = false; hasSafe = false; }
        internal static bool CoreBreaks = true, CoreGrows, CoreFights = true; internal CoreMind mind; internal CoreMind Thinker { get { if (mind == null) mind = new CoreMind(this); return mind; } }
        internal bool Locked { get { return mind != null && (mind.jar != null || mind.Out || mind.dead); } }
        internal string Why { get { return mind.dead ? "There is nothing left to get up" : mind.jar != null ? "He is shut in the jar" : "The core is knocked out"; } }

        internal class CoreMind
        {
            const int W = 64, H = 40; const float Sq = .16f; const int Up = 3; readonly SiltBody b; internal bool on = true, dead, buried; internal float hp = 100f, outT, fear, trap, wet, cold; internal SiltJar jar; internal int stage;
            internal bool Out { get { return outT > 0f; } } internal bool Scared { get { return fear > 0f; } } internal bool Leaping { get { return leapT > 0f; } } internal bool Charging { get { return ramming; } }
            readonly bool[] full = new bool[W * H], next = new bool[W * H], pool = new bool[W * H], pool1 = new bool[W * H]; readonly byte[] seen = new byte[W * H]; readonly int[] from = new int[W * H], cost = new int[W * H], line = new int[W * H]; int scan = -1, tick, due, sweep, hits; Vector2 org, orgNext, threat, was; PersonBehaviour foe; bool ready, shut, stuck, ramming, freeSet; float leapDir, leapY, leapT, rush, rest, blowT; int rounds; float ramT, throwT, calm; int start = -1; Vector2 aim; bool has;
            static readonly Collider2D[] near = new Collider2D[24]; static readonly RaycastHit2D[] ray = new RaycastHit2D[24]; readonly Dictionary<Collider2D, int> knocks = new Dictionary<Collider2D, int>(); struct Clump { internal float at; internal Vector2 p; internal PersonBehaviour who; } readonly List<Clump> thrown = new List<Clump>();
            internal SiltBody Of { get { return b; } } internal bool asked;
            internal CoreMind(SiltBody body) { b = body; Ears(); all.Add(this); }


            internal static bool Firm(Collider2D c)
            {
                if (c == null || c.isTrigger || SandWorld.Surface(c)) return false; var r = c.attachedRigidbody; if (r == null || r.bodyType != RigidbodyType2D.Dynamic || r.constraints == RigidbodyConstraints2D.FreezeAll) return true;
                if (r.mass < .09f || c.GetComponent<LimbBehaviour>() != null || r.GetComponent<PhysicalBehaviour>() == null) return false; if (r.GetComponent<Glut>() != null || r.GetComponent<Pitch>() != null || r.GetComponent<SiltHandle>() != null || r.GetComponent<Beast>() != null || r.GetComponent<SiltFist>() != null || r.GetComponent<PitchTip>() != null) return false;
                var z = c.bounds.size; return Mathf.Max(z.x, z.y) > .28f;
            }
            static bool Full(Vector2 p, float r) { int n = Physics2D.OverlapCircleNonAlloc(p, r, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) if (Firm(near[i])) return true; return false; }
            internal bool Ground(Vector2 p, out Vector2 f) { float up = .5f; int n = Physics2D.RaycastNonAlloc(p, Vector2.up, ray, .55f, SandWorld.SolidMask); for (int i = 0; i < n; i++) if (ray[i].distance > 0f && Firm(ray[i].collider)) up = Mathf.Min(up, ray[i].distance - .02f); return Floor(p + Vector2.up * (up - .5f), out f); }


            void Look()
            {
                if (scan < 0) { if (tick < due) return; scan = 0; orgNext = b.heap - new Vector2(W * .5f * Sq, H * .42f * Sq); }
                for (int n = 0; n < 220 && scan < W * H; n++, scan++) { Vector2 q = orgNext + new Vector2((scan % W + .5f) * Sq, (scan / W + .5f) * Sq); next[scan] = Full(q, .075f); pool1[scan] = !next[scan] && Under1(q); }
                if (scan < W * H) return; System.Array.Copy(next, full, W * H); System.Array.Copy(pool1, pool, W * H); org = orgNext; scan = -1; ready = true; due = tick + (stage == 4 ? 70 : fear > 0f || trap > 0f ? 18 : 45); Think1();
            }
            int At(Vector2 p) { int x = Mathf.FloorToInt((p.x - org.x) / Sq), y = Mathf.FloorToInt((p.y - org.y) / Sq); return x < 0 || y < 0 || x >= W || y >= H ? -1 : y * W + x; }
            int Open(int i) { if (!full[i]) return i; int x = i % W; for (int k = 0; k < 4; k++) { int j = i + k * W; if (j >= W * H) break; if (!full[j]) return j; float f = b.heap.x - Mid(i).x; int a = f < 0f ? -1 : 1; if (x + a >= 0 && x + a < W && !full[j + a]) return j + a; if (x - a >= 0 && x - a < W && !full[j - a]) return j - a; } return i; }
            internal bool Ashore { get { return ready && has && goal >= 0 && Mathf.Abs(goalAt.x - b.heap.x) < .25f; } }
            Vector2 Mid(int i) { return org + new Vector2((i % W + .5f) * Sq, (i / W + .5f) * Sq); }
            int Fall(int i) { while (i >= W && !full[i - W] && !pool[i]) i -= W; if (pool[i]) while (i + W < W * H && pool[i + W]) i += W; return i; }
            void Think1()
            {
                System.Array.Clear(seen, 0, seen.Length); start = At(b.heap); if (start < 0) { ready = false; return; } start = Open(start); if (full[start]) { ready = false; return; }
                int head = 0, tail = 0; line[tail++] = start; seen[start] = 1; shut = true;
                while (head < tail) { int i = line[head++], x = i % W, y = i / W; if (x == 0 || y == 0 || x == W - 1 || y == H - 1) { shut = false; continue; } for (int d = 0; d < 4; d++) { int j = d == 0 ? i - 1 : d == 1 ? i + 1 : d == 2 ? i - W : i + W; if (seen[j] != 0 || full[j]) continue; seen[j] = 1; line[tail++] = j; } }
                int s = Fall(start); head = tail = 0; line[tail++] = s; seen[s] |= 2; from[s] = -1; cost[s] = 0;
                while (head < tail)
                {
                    int i = line[head++], x = i % W, y = i / W; for (int d = -1; d < 2; d += 2)
                    {
                        if (x + d < 0 || x + d >= W) continue; for (int k = 0; k <= Up; k++) { if (y + k >= H) break; if (k > 0 && full[i + k * W]) break; int j = i + k * W + d; if (full[j]) continue; j = Fall(j); if ((seen[j] & 2) != 0) break; seen[j] |= 2; from[j] = i; cost[j] = cost[i] + 1 + k + (pool[j] ? 25 : 0); line[tail++] = j; break; }
                    }
                }
                Choose();
            }
            float Bed(Vector2 p) { return SandWorld.Get().Bed(p.x, p.y - Sq * .5f) * SandWorld.S; }


            float wantX, wantSand; internal void Wants(float x, float sand) { wantX = x; wantSand = sand; }
            void Choose()
            {
                bool had = has && goal >= 0; Vector2 hadAt = had ? goalAt : Vector2.zero; int spare = -1, spareCost = 99999; has = false; bool scared = fear > 0f; int best = -1; float most = -1e9f; bool gets = false; int l = -1, r = -1; float reach = 0f;
                for (int i = 0; i < W * H; i++)
                {
                    if ((seen[i] & 2) == 0) continue; Vector2 p = Mid(i); if (l < 0 || i % W < l % W) l = i; if (r < 0 || i % W > r % W) r = i; float bed = Bed(p), k; bool edge = i % W < 2 || i % W > W - 3; reach = Mathf.Max(reach, bed); if (pool[i] && (scared || !edge)) continue;
                    if (scared) k = Mathf.Min(6f, (p - threat).magnitude) + (bed > SandWorld.S * 5f ? 5f : bed > SandWorld.S * 2.5f ? 2f : 0f) - cost[i] * .035f; else k = -Mathf.Abs(p.x - wantX) - cost[i] * .004f + (wantSand < 40f && edge ? .3f : 0f) + (b.afloat > 0f && wantSand < 40f && (p.x - b.heap.x) * b.coreV.x > 0f ? 1.5f : 0f); if (scared && had && (p - hadAt).sqrMagnitude < .12f) k += 1.6f; if (bed > SandWorld.S * 1.5f && cost[i] < spareCost && Mathf.Abs(p.x - wantX) > .7f) { spareCost = cost[i]; spare = i; }
                    if (k > most) { most = k; best = i; }
                }
                if (best < 0) best = Fall(start); gets = scared || Mathf.Abs(Mid(best).x - wantX) < .7f || (best % W < 2 || best % W > W - 3); stuck = !gets && !b.home1; if (stuck && spare >= 0) best = spare;
                bool was1 = trap > 0f; if (shut || stuck && !scared && !pool[start] && b.afloat <= 0f) { if (trap <= 0f) { trap = .01f; stage = 1; hits = rounds = 0; rest = 5f; knocks.Clear(); } } else { if (was1 && stage > 0) { bool bolt = stage > 1; trap = 0f; stage = 0; ramming = false; if (bolt && on && !Out) { rush = 4f; Fx.Ring(b.heap, .7f, new Color(1f, .7f, .3f, .6f), .35f); } } trap = 0f; stage = 0; }
                if (trap > 0f && stage == 1) { sweep ^= 1; best = sweep == 0 ? l : r; } goal = best; has = goal >= 0; if (has) goalAt = Mid(goal); hideAt = scared && has && Bed(Mid(goal)) > SandWorld.S * 2.5f;
            }
            int goal = -1; bool hideAt; Vector2 goalAt;
            bool Step(out float dir, out float hop)
            {
                dir = hop = 0f; if (!has || goal < 0) return false; int here = At(b.heap); if (here < 0) return false; here = Open(here); for (int k = 0; k < 3 && (full[here] || (seen[here] & 2) == 0) && here >= W; k++) { if (full[here] && here + W < W * H) here += W; else here = Fall(here); } int i = goal, last = goal, guard = 0; while (i >= 0 && guard++ < 400) { if (i == here || i % W == here % W && Mathf.Abs(i / W - here / W) <= 1) break; last = i; i = from[i]; }
                if (i < 0 || guard >= 400) { due = Mathf.Min(due, tick + 4); dir = Mathf.Sign(Mid(goal).x - b.heap.x); return Mathf.Abs(Mid(goal).x - b.heap.x) > .1f; } if (last == i) return false; dir = Mathf.Sign(last % W - i % W); int up = last / W - here / W; if (up > 0) hop = up * Sq; return true;
            }


            internal bool Held(float dt)
            {
                tick++; if (outT > 0f) outT -= dt; if (dead) { Gather(dt); return true; } if (jar != null) { b.stay = true; jar.Keep(this, dt); if (tick % 10 == 0) Feel(); return true; }
                if (b.Moving) { was = b.heap; freeSet = true; ready = false; scan = -1; trap = 0f; stage = 0; ramming = false; if (tick % 5 == 0) Feel(); return false; }
                Pushed(dt); if (tick % 5 == 0) Feel(); if (dead) return true; if (leapT > 0f) { leapT -= dt; if (b.coreV.y < -.2f && b.heap.y < leapY - .05f || leapT < .8f && b.laidDown) leapT = 0f; else b.coreV.x = b.heap.y > leapY ? leapDir * 1.8f : 0f; } Land(); return false;
            }
            void Pushed(float dt)
            {
                if (!Full(b.heap, .035f)) { was = b.heap; freeSet = true; return; } float crush = 0f; Vector2 pushed = b.heap; int n = Physics2D.OverlapCircleNonAlloc(b.heap, .06f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (r == null || r.bodyType != RigidbodyType2D.Dynamic || !Firm(near[i])) continue; Vector2 v = r.GetPointVelocity(b.heap); crush = r.mass * v.magnitude; b.heap += v * dt; b.coreV = Vector2.Lerp(b.coreV, v, .5f); break; }
                if (!Full(b.heap, .035f)) return; Vector2 to = b.heap; float best = 1e9f; for (int k = 1; k < 10; k++) { for (int a = 0; a < 8; a++) { Vector2 p = b.heap + new Vector2(Mathf.Cos(a * .7854f), Mathf.Sin(a * .7854f)) * (k < 4 ? k * .02f : (k - 3) * .06f + .02f); if (Full(p, .035f)) continue; float d = freeSet ? (p - was).sqrMagnitude : k; if (d < best) { best = d; to = p; } } if (best < 1e8f) break; } if (crush > 9f && (to - b.heap).magnitude > .16f || crush > 9f && best > 1e8f) { b.heap = to; Hurt(Mathf.Min(45f, crush * .9f), pushed + Vector2.up, null, false); return; } b.heap = to;
            }
            internal void Drive(float dt)
            {
                if (rush > 0f) rush -= dt; if (fear > 0f) { fear -= dt; if (fear <= 0f) { foe = null; due = Mathf.Min(due, tick + 5); } } if (!on || Out) { buried = false; return; } bool busy = fear > 0f || trap > 0f || !b.home1 || b.afloat > 0f; if (busy || scan >= 0) Look(); if (!ready) { if (!busy) return; float o = wantX - b.heap.x; if (Mathf.Abs(o) > .1f) b.coreV.x = Mathf.MoveTowards(b.coreV.x, Mathf.Clamp(o * 1.6f, -1.1f, 1.1f), .3f); return; }
                if (trap > 0f) { trap += dt; if (trap > 19f + rest) { trap = 4f; rounds++; rest = Mathf.Min(14f, rest + 3f); } int now = trap < 4f ? 1 : trap < 14f ? 2 : trap < 19f ? 3 : 4; if (now != stage) { stage = now; ramming = false; ramT = 0f; blowT = 1.1f; } }
                if (fear > 0f && CoreFights) Throw(dt);
                if (stage == 2) { Ram(dt); return; } if (stage == 3) { Blow(dt); return; } if (stage == 4) { b.coreV.x *= .8f; return; }
                float dir, hop; if (!busy || leapT > .5f) return; if (!Step(out dir, out hop)) { b.coreV.x *= .7f; buried = hideAt && fear > 0f; if (fear <= 0f && trap <= 0f && Mathf.Abs(wantX - b.heap.x) < .5f) { float o = wantX - b.heap.x; b.coreV.x += Mathf.Clamp(o * 1.6f, -1f, 1f) * .15f; } return; }
                buried = false; float top = fear > 0f ? 4.6f : rush > 0f ? 4f : trap > 0f ? 2f : 1.5f; top = Mathf.Min(top, .5f + Mathf.Abs(Mid(goal).x - b.heap.x) * 5f); if (hop > 0f) { b.coreV.y = Mathf.Sqrt(19.6f * (hop + (b.afloat > 0f ? .34f : .2f))); b.coreV.x = 0f; leapDir = dir; leapY = b.heap.y + hop - .04f; leapT = 1f; Kick(3); return; } b.coreV.x = Mathf.MoveTowards(b.coreV.x, dir * top, fear > 0f ? .75f : .4f); if (fear > 0f && tick % 5 == 0) Kick(1);
            }
            void Kick(int n) { for (int i = 0; i < n; i++) Fx.Dot(b.heap + new Vector2(Random.Range(-.05f, .05f), -.05f), new Vector2(-b.coreV.x * .25f + Random.Range(-.5f, .5f), Random.Range(.3f, 1.2f)), SandGrid.Tone(Random.Range(4, 11)), .3f, .8f, Random.Range(.6f, 1f)); }


            void Ram(float dt)
            {
                ramT -= dt; if (ramming) { if (Mathf.Abs(b.coreV.x) < 1f && ramT < 1.1f) ramming = false; return; } if (ramT > 0f) { b.coreV.x = Mathf.MoveTowards(b.coreV.x, -aim.x * 1.4f, .3f); return; }
                Vector2 d1; if (Side(out d1) == null) { ramT = 1f; b.coreV.x *= .8f; return; }
                aim = d1; ramming = true; ramT = 1.5f; b.coreV = new Vector2(d1.x * 7.5f, .9f); Kick(4);
            }
            Collider2D Side(out Vector2 d1)
            {
                float best = -1f; Collider2D pick = null; d1 = Vector2.right; for (int s = -1; s < 2; s += 2) { int n = Physics2D.RaycastNonAlloc(b.heap, Vector2.right * s, ray, 6f, SandWorld.SolidMask); float dist = 99f; Collider2D c = null; for (int i = 0; i < n; i++) if (ray[i].distance > 0f && ray[i].distance < dist && Firm(ray[i].collider)) { dist = ray[i].distance; c = ray[i].collider; } if (c == null) continue; int kn; knocks.TryGetValue(c, out kn); float k = Weak(c) + kn * .4f + Random.value * .5f + (dist > .5f ? .3f : 0f) + (wantSand > 40f && (wantX - b.heap.x) * s > 0f ? shut ? .3f : 2.5f : 0f); if (k > best) { best = k; d1 = Vector2.right * s; pick = c; } }
                return pick;
            }
            static float Weak(Collider2D c) { var d = c.GetComponentInParent<DestroyableBehaviour>(); if (d != null) return 3f; var r = c.attachedRigidbody; return r != null && r.bodyType == RigidbodyType2D.Dynamic && r.constraints != RigidbodyConstraints2D.FreezeAll ? 2f - Mathf.Min(1f, r.mass * .02f) : 0f; }
            internal void Thud(Collider2D c, Vector2 at, float into)
            {
                if (into > -3f || c == null || !ramming) return; ramming = false; ramT = .55f + Random.value * .35f; hits++; Fx.Shake(1.2f, at); for (int i = 0; i < 7; i++) Fx.Dot(at, new Vector2(-aim.x * Random.Range(.4f, 2.4f), Random.Range(-.4f, 1.6f)), SandGrid.Tone(Random.Range(3, 10)), .35f, 1f, Random.Range(.6f, 1.2f)); Foley.Play(c.GetComponentInParent<DestroyableBehaviour>() != null ? "tap-wood" : "tap-stone", .7f, Random.Range(.8f, 1.1f)); Knock(c, at, 1);
            }
            void Knock(Collider2D c, Vector2 at, int by)
            {
                var r = c.attachedRigidbody; if (r != null && r.bodyType == RigidbodyType2D.Dynamic) r.AddForceAtPosition(aim * Mathf.Min(2.6f, r.mass * 2.2f), at, ForceMode2D.Impulse); int n; knocks.TryGetValue(c, out n); n += by; knocks[c] = n; var d = c.GetComponentInParent<DestroyableBehaviour>(); if (d == null) return; var p = d.GetComponent<PhysicalBehaviour>(); bool brittle = p != null && p.Properties != null && p.Properties.Brittleness > .5f; if (n >= (brittle ? 3 : 5)) { knocks.Remove(c); due = tick + 3; Foley.Play(brittle ? "glass" : "wood", 1f, 1f); d.Break(aim * 6f); }
            }
            void Blow(float dt)
            {
                b.coreV.x *= .8f; if (tick % 5 == 0 || blowT <= dt) { mine.Clear(); foreach (var g in SandWorld.Get().Near(b.heap, 2.4f)) { if (mine.Count >= 60) break; if (g.river == null && g.owner == null && !g.fused && Clear(g.p + Vector2.up * .06f, b.heap)) mine.Add(g); } }
                if (mine.Count < 12) { Call1(); return; } var w = SandWorld.Get(); blowT -= dt; Vector2 c = b.heap + Vector2.up * .16f;
                if (blowT > 0f) { if (blowT < .7f) foreach (var g in mine) { if (g.river != null || g.owner != null || !g.live) continue; w.Wake(g); Vector2 d = c - g.p; g.v = Vector2.Lerp(g.v, d * 7f + new Vector2(-d.y, d.x) * 3f, .35f); } return; }
                blowT = 1.5f; Vector2 to; var wall = Side(out to); if (wall == null) return; int n = 0; foreach (var g in mine) { if (g.river != null || g.owner != null || !g.live || (g.p - c).sqrMagnitude > .8f) continue; w.Wake(g); g.v = to * Random.Range(8f, 12f) + Vector2.up * Random.Range(-.4f, 1.6f); n++; }
                mine.Clear(); if (n < 8) return; aim = to; int q = Physics2D.RaycastNonAlloc(b.heap, to, ray, 6f, SandWorld.SolidMask); Vector2 at = b.heap + to; for (int i = 0; i < q; i++) if (ray[i].collider == wall) { at = ray[i].point; break; }
                Foley.Play("whoosh", .8f, .9f); Foley.Play("soft", .8f, .8f); Fx.Shake(1.4f, at); hits++; Knock(wall, at, 2);
            }
            readonly List<Grain> mine = new List<Grain>();
            void Call1()
            {
                b.coreV.x *= .8f; if (tick % 3 != 0) return; var w = SandWorld.Get(); int n = 0; foreach (var g in w.Near(b.heap, 5f)) { if (n > 2) break; if (g.river != null || g.owner != null || (g.p - b.heap).sqrMagnitude < .2f || !Clear(g.p + Vector2.up * .06f, b.heap)) continue; w.Wake(g); Vector2 d = b.heap - g.p; g.v = d.normalized * Mathf.Min(7f, 2f + d.magnitude * 2f) + Vector2.up * 1.6f; n++; } if (n > 0 && tick % 9 == 0) SandHush.Flow(.3f);
            }
            static bool Clear(Vector2 a, Vector2 c) { int n = Physics2D.LinecastNonAlloc(a, c, ray, SandWorld.SolidMask); for (int i = 0; i < n; i++) if (Firm(ray[i].collider)) return false; return true; }
            internal bool MayRise { get { if (Out || dead || jar != null) return false; if (asked) return true; if (!on) return false; if (!b.home1 && (!ready || shut || stuck)) return false; if (trap <= 0f) return true; Vector2 f; if (!Ground(b.heap, out f)) return true; float s = Mathf.Max(1f, b.size); for (int k = 0; k < 5; k++) for (int q = -1; q < 2; q++) if (Full(new Vector2(f.x + q * .16f * s, f.y + (.25f + k * .34f) * s), .1f)) return false; return true; } }


            internal bool Covered { get { Vector2 f; if (!Ground(b.heap, out f)) return false; float over = SandWorld.Get().Over(b.heap.x, f.y); return over - b.heap.y > SandWorld.S * 1.6f; } }
            internal bool Lying { get { return b.mode == Mode.Heap && !dead; } }
            internal void Fright(Vector2 at, float how, PersonBehaviour who) { if (!Lying || jar != null) return; threat = at; if (who != null) foe = who; bool fresh = fear <= 0f; fear = Mathf.Max(fear, how); if (fresh) { due = tick; scan = -1; if (throwT <= 0f) throwT = .5f; } }
            internal void Hurt(float n, Vector2 by, PersonBehaviour who, bool cover = true)
            {
                if (!Lying || jar != null || n <= 0f) return; Fright(by, 6f, who); if (!CoreBreaks || cover && Covered) return; hp -= n; b.coreV += (b.heap - by).normalized * Mathf.Min(3f, n * .08f); for (int i = 0; i < 6 + (int)Mathf.Min(12f, n * .3f); i++) Fx.Dot(b.heap, Random.insideUnitCircle * Random.Range(1f, 4f) + Vector2.up, i % 3 == 0 ? new Color(1f, .66f, .28f) : (Color)new Color32(72, 48, 27, 255), Random.Range(.25f, .6f), 1f, Random.Range(.7f, 1.4f)); if (n > 2f) Foley.Play("tap-stone", .9f, Random.Range(1f, 1.3f)); if (hp <= 0f) Die();
            }
            internal void Stun(float t) { if (dead) return; if (outT <= 0f) { Fx.Ring(b.heap, .5f, new Color(.5f, .7f, 1f, .6f), .3f); Fx.Sound(300f, 60f, .4f, .3f, .3f); } outT = Mathf.Max(outT, t); fear = 0f; ramming = false; buried = false; }
            void Feel()
            {
                if (jar != null) return; Vector2 p = b.heap; bool under = Under1(p), chill = false; if (tick % 10 == 0 || tick % 5 == 0) { int n = Physics2D.OverlapCircleNonAlloc(p, 1.7f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++)
                    {
                        var o = near[i].GetComponent<PhysicalBehaviour>(); if (o == null || near[i].GetComponent<SiltLimb>() != null || near[i].GetComponent<SiltHandle>() != null) continue; float d = ((Vector2)near[i].ClosestPoint(p) - p).magnitude; bool hot = o.OnFire || o.Temperature > 450f; if (hot) { Fright(near[i].bounds.center, 2.5f, null); if (d < .28f) Hurt(o.Temperature > 900f ? 5f : 2.6f, near[i].bounds.center, null); if (dead) return; }
                        if (d < .2f && o.Charge > 1f) { if (outT <= 0f) Hurt(6f, near[i].bounds.center, null, false); if (dead) return; Stun(4f); } if (d < .2f && o.Temperature < -25f) chill = true;
                        var r = near[i].attachedRigidbody; if (r != null && d < .1f && r.bodyType == RigidbodyType2D.Dynamic && r.mass > .15f && r.velocity.magnitude > 5f && near[i].GetComponent<LimbBehaviour>() == null) { Hurt(Mathf.Min(40f, r.mass * r.velocity.magnitude * 1.4f), r.position, null); if (dead) return; }
                    } }
                if (PhysicalBehaviour.AmbientTemperature < -25f) chill = true; wet = under ? wet + .1f : Mathf.Max(0f, wet - .05f); cold = chill ? cold + .1f : Mathf.Max(0f, cold - .1f); if (cold > .8f) Stun(8f);
            }


            void Throw(float dt)
            {
                throwT -= dt; if (throwT > 0f || foe == null || foe.Limbs == null || foe.Limbs.Length == 0 || foe.Limbs[0] == null || !foe.IsAlive()) return; Vector2 to = foe.Limbs[0].transform.position; float far = (to - b.heap).magnitude; { int much = 0; foreach (var g in SandWorld.Get().Near(b.heap, 1.4f)) if (++much > 70) break; if (much <= 70) { throwT = 1f; return; } }
                if (far > 9f || far < .3f || !Clear(b.heap + Vector2.up * .15f, to)) { throwT = .4f; return; }
                var w = SandWorld.Get(); int n = 0; float T = Mathf.Max(.12f, far / 11f); foreach (var g in w.Near(b.heap, 1.4f)) { if (n >= 18) break; if (g.river != null || g.owner != null || g.fused) continue; w.Wake(g); g.p = b.heap + Random.insideUnitCircle * .07f + Vector2.up * .12f; Vector2 d = to - g.p; g.v = new Vector2(d.x / T, d.y / T + 4.9f * T) * Random.Range(.92f, 1.06f) + Random.insideUnitCircle * .5f; n++; } if (n < 6) { throwT = .8f; return; }
                throwT = 1.3f; thrown.Add(new Clump { at = Time.time + T, p = to, who = foe }); Foley.Play("whoosh", .7f, 1.2f); Kick(5);
            }
            void Land()
            {
                for (int i = thrown.Count - 1; i >= 0; i--)
                {
                    var c = thrown[i]; if (Time.time < c.at) continue; thrown.RemoveAt(i); if (c.who == null || c.who.Limbs == null) continue; LimbBehaviour h = null; foreach (var l in c.who.Limbs) if (l != null && ((Vector2)l.transform.position - c.p).magnitude < .55f) { h = l; break; } if (h == null) continue;
                    Vector2 d = (c.p - b.heap).normalized; foreach (var l in c.who.Limbs) { if (l == null) continue; var r = l.PhysicalBehaviour.rigidbody; if (l == h || ((Vector2)l.transform.position - c.p).magnitude < .5f) r.velocity += d * 2.6f; if (l.GripBehaviour != null && l.GripBehaviour.isHolding && Random.value < .3f) l.GripBehaviour.DropObject(); } c.who.AddPain(.12f); c.who.ShockLevel = Mathf.Min(1f, c.who.ShockLevel + .06f); Foley.Play("soft", .8f, 1.1f);
                }
            }


            readonly List<CorePiece> bits = new List<CorePiece>(); float backT;
            void Die()
            {
                if (dead) return; dead = true; hp = 0f; fear = outT = trap = 0f; stage = 0; buried = false; var w = SandWorld.Get(); Vector2 p = b.heap; Fx.Shake(5f, p); Fx.Sound(520f, 40f, .8f, .6f, .5f); Foley.Play("glass", 1f, .7f); Foley.Play("stone", 1f, .8f); for (int i = 0; i < 40; i++) Fx.Dot(p, Random.insideUnitCircle * Random.Range(1f, 7f) + Vector2.up * 1.5f, i % 2 == 0 ? new Color(1f, .7f, .32f) : (Color)new Color32(58, 40, 23, 255), Random.Range(.4f, 1f), 1f, Random.Range(.8f, 1.8f)); for (int i = 0; i < 5; i++) Fx.Haze(p + Random.insideUnitCircle * .2f, Random.insideUnitCircle * .6f + Vector2.up * .3f, Random.Range(.3f, .6f), new Color(.6f, .46f, .3f, .2f), 1.6f);
                int room = w.Room; for (int i = 0; i < room && b.reserve >= 4f; i++) { b.reserve -= 4f; w.Spawn(p + Random.insideUnitCircle * .15f, Random.insideUnitCircle * 2.4f + Vector2.up, 4f, SandGrid.Tone(Random.Range(3, 10)), null); } foreach (var g in w.live) { if (g.from == b) g.from = null; if (g.river == b) g.river = null; if (g.owner == b) w.Release(g); }
                b.stay = true; b.poor = false; if (CoreGrows) { backT = 20f; for (int i = 0; i < 5; i++) bits.Add(CorePiece.Make(p, i, b.limbs[0].skin)); ModAPI.Notify("The core is broken. Clear away the pieces, or it grows back"); } else { ModAPI.Notify("The core is destroyed"); Gone(); }
            }
            void Gone() { all.Remove(this); if (b.person != null) Destroy(b.person.gameObject); }
            void Gather(float dt)
            {
                int n = 0; Vector2 mid = Vector2.zero; foreach (var q in bits) if (q != null) { n++; mid += (Vector2)q.transform.position; } if (n == 0) { Gone(); return; } mid /= n; b.heap = mid; b.coreV = Vector2.zero; backT -= dt; if (backT > 1.6f) return; bool near1 = true; foreach (var q in bits) if (q != null) { q.Pull(mid, backT); if (((Vector2)q.transform.position - mid).magnitude > .12f) near1 = false; }
                if (backT > 0f || !near1 && backT > -2f) return; foreach (var q in bits) if (q != null) Destroy(q.gameObject); bits.Clear(); dead = false; hp = 25f + 7f * n; b.stay = false; b.t = 0f; Fx.Ring(mid, 1f, new Color(1f, .7f, .32f, .8f), .5f, true); Fx.Sound(60f, 240f, .6f, .3f, .35f);
            }
            internal void Mend(float dt) { if (hp < 100f) hp = Mathf.Min(100f, hp + 2f * dt); asked = false; fear = trap = outT = wet = cold = 0f; stage = 0; buried = ramming = false; ready = false; scan = -1; }


            static readonly List<CoreMind> all = new List<CoreMind>(); static bool hears; static List<string> flashes; static readonly HashSet<int> heard = new HashSet<int>(); static int lastLook;
            static void Ears() { if (hears) return; hears = true; ModAPI.OnGunShot += Bang; }
            static void Bang(object o, FirearmBehaviour f)
            {
                if (f == null) return; for (int i = all.Count - 1; i >= 0; i--)
                {
                    var m = all[i]; if (m.b == null || m.b.person == null) { all.RemoveAt(i); continue; } if (!m.Lying || m.jar != null) continue; Vector2 a = f.BarrelPosition, d = f.BarrelDirection, to = m.b.heap - a; float l = Vector2.Dot(to, d), off = Mathf.Abs(to.x * d.y - to.y * d.x); if (l < 0f || l > 60f || off > 1.3f) continue; PersonBehaviour who = null; { float near1 = 1.6f; foreach (var p in FindObjectsOfType<PersonBehaviour>()) { if (p == null || p == m.b.person || p.Limbs == null || !p.IsAlive()) continue; foreach (var q in p.Limbs) if (q != null && ((Vector2)q.transform.position - a).magnitude < near1) { near1 = ((Vector2)q.transform.position - a).magnitude; who = p; } } }
                    bool stop = false; int n = Physics2D.RaycastNonAlloc(a, d, ray, l, SandWorld.SolidMask); for (int k = 0; k < n; k++) if (ray[k].distance > .05f && ray[k].distance < l - .1f && ray[k].collider.transform.root != f.transform.root && (Firm(ray[k].collider) || ray[k].collider.GetComponent<LimbBehaviour>() != null)) stop = true; if (off < .115f * Mathf.Clamp(m.b.size, 1f, 1.5f) && !stop) m.Hurt(Mathf.Clamp((f.Cartridge != null ? f.Cartridge.Damage : 30f) * .3f, 5f, 45f), a, who); else m.Fright(a, 5f, who);
                }
            }
            internal static void Listen()
            {
                if (Time.frameCount - lastLook < 5) return; lastLook = Time.frameCount; bool any = false; foreach (var m in all) if (m.b != null && m.Lying && m.jar == null) any = true; if (!any) return;
                if (flashes == null) { flashes = new List<string>(); foreach (ExplosionCreator.EffectSize e in System.Enum.GetValues(typeof(ExplosionCreator.EffectSize))) { var p = ExplosionCreator.GetEffectPrefabForSize(e); flashes.Add(p != null ? p.name + "(Clone)" : ""); } } if (heard.Count > 300) heard.Clear();
                foreach (var p in FindObjectsOfType<ParticleSystem>()) { var t = p.transform; int k = -1; for (int up = 0; t != null && up < 4 && k < 0; up++) { k = flashes.IndexOf(t.gameObject.name); if (k < 0) t = t.parent; } if (k < 0 || t == null || !heard.Add(t.gameObject.GetInstanceID())) continue; Boom(t.position, k); }
            }
            internal static void Boom(Vector2 at, int k) { float r = k == 0 ? 2.4f : k == 1 ? 1.8f : 4.2f; for (int i = all.Count - 1; i >= 0; i--) { var m = all[i]; if (m.b == null || !m.Lying) continue; float d = (m.b.heap - at).magnitude; if (d > 9f) continue; if (d < r && (d < .7f || Clear(at, m.b.heap))) { float n = 135f * (1f - d / r); m.Hurt(m.Covered ? n * .35f : n, at, null, false); } else m.Fright(at, 4f, null); } }
        }
    }

    public class CorePiece : MonoBehaviour
    {
        Rigidbody2D rb; SpriteRenderer sr; Texture2D tex; float ph; static readonly string[] Bits = { "bdf", "dfg", ".eb", "cfb", "ge.", "bec", "fgd", "db.", ".cf" };
        internal static CorePiece Make(Vector2 p, int i, SpriteRenderer like)
        {
            var g = new GameObject("Core piece"); g.layer = LayerMask.NameToLayer("Objects"); g.transform.position = p; var c = g.AddComponent<CorePiece>(); c.sr = Pix.Picture(g, 3, 3, out c.tex); var px = new Color32[9]; for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) { char k = Bits[(i * 2 + y) % Bits.Length][x]; px[y * 3 + x] = k == '.' ? new Color32(0, 0, 0, 0) : k == 'g' ? new Color32(255, 190, 104, 255) : k == 'f' ? new Color32(214, 120, 44, 255) : k == 'e' ? new Color32(110, 66, 32, 255) : new Color32((byte)(40 + (k - 'b') * 12), (byte)(27 + (k - 'b') * 8), 17, 255); } c.tex.SetPixels32(px); c.tex.Apply(false, false); c.sr.sortingLayerID = like.sortingLayerID; c.sr.sortingOrder = SandWorld.Get().sortOrder + 5;
            g.transform.localScale = Vector3.one * ModAPI.PixelSize; c.rb = g.AddComponent<Rigidbody2D>(); c.rb.useAutoMass = false; c.rb.mass = .019f; var q = g.AddComponent<CircleCollider2D>(); q.radius = 1.4f; var h = g.AddComponent<PhysicalBehaviour>(); h.Properties = Quiet.Stone(); h.SpawnSpawnParticles = false; h.PlaySliderSound = false; h.Deletable = true; g.AddComponent<AudioSourceTimeScaleBehaviour>(); c.rb.velocity = Random.insideUnitCircle * 3.4f + Vector2.up * 2.2f; c.ph = i; return c;
        }
        internal void Pull(Vector2 to, float left) { rb.velocity = Vector2.Lerp(rb.velocity, (to - rb.position) * 5f + Vector2.up * .3f, .3f); }
        void Update() { float k = .7f + .3f * Mathf.Sin(Time.time * 3f + ph); sr.color = new Color(1f, .72f + .28f * k, .6f + .4f * k, 1f); }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }
}
