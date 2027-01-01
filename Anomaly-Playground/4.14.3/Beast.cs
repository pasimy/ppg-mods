
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Beast : MonoBehaviour
    {
        internal const int Serpent = 0, Scorpion = 1, Vulture = 2, Paw = 3, Ball = 4;
        float Px = ModAPI.PixelSize; float U = .0109f, B; int N = 190; internal float big = 1f;
        struct Cap { internal float x0, y0, x1, y1, r0, r1, dk; }
        internal SiltBody body; internal int kind; internal Vector2 aim; internal float grown;
        float x, y, vx, vy, f = 1f, a, up, ph, st, tx, ty, acc; int t, tick; bool tipped, over; float face = 1f, look;
        readonly List<Cap> C = new List<Cap>(); readonly List<Vector2> P = new List<Vector2>(), eyes = new List<Vector2>();
        struct Foot { internal float x, y, a, b; internal int t; } Foot[] feet;
        PersonBehaviour prey; LimbBehaviour target;
        readonly Dictionary<Rigidbody2D, int> struck = new Dictionary<Rigidbody2D, int>();
        const int HU = 20, HV = 10, HK = 48; readonly int[] holes = new int[HU * HV * HK];
        Texture2D tex; SpriteRenderer sr; Color32[] px; static readonly Color32 None = new Color32(0, 0, 0, 0);
        Rigidbody2D rb; readonly CircleCollider2D[] solid = new CircleCollider2D[6]; Vector2 prev;
        static readonly Collider2D[] near = new Collider2D[40];
        static readonly Color32[] tone = new Color32[12];

        Vector2 W(float x, float y) { return new Vector2(x * U, -y * U); }
        internal Vector2 Middle { get { return W(x, y); } }

        internal static Beast Make(SiltBody b, int kind, Vector2 at, float big)
        {
            var go = new GameObject("Silt beast", typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects");
            var q = go.AddComponent<Beast>(); q.body = b; q.kind = kind; q.big = big; q.U = .0109f * big; float Px = q.Px = ModAPI.PixelSize * Mathf.Max(1f, big / 1.5f); q.B = Px / q.U; int N = q.N = Mathf.CeilToInt(190 * big * ModAPI.PixelSize / Px / 2f) * 2; q.px = new Color32[N * N]; q.lid = new float[N]; q.x = at.x / q.U; q.y = -at.y / q.U - 20f; q.aim = at; q.f = q.face = Global.main != null && Global.main.MousePosition.x < at.x ? -1f : 1f;
            for (int i = 0; i < 12; i++) tone[i] = SandGrid.Tone(i);
            q.tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            q.sr = go.GetComponent<SpriteRenderer>(); q.sr.sprite = Sprite.Create(q.tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect);
            var r = b.limbs[0].skin; q.sr.sortingLayerID = r.sortingLayerID; q.sr.sortingOrder = r.sortingOrder + 3;
            go.transform.position = q.prev = q.Middle;
            q.rb = go.AddComponent<Rigidbody2D>(); q.rb.bodyType = RigidbodyType2D.Kinematic; q.rb.useAutoMass = false; q.rb.mass = 8f * big * big;
            for (int i = 0; i < 6; i++) { var c = go.AddComponent<CircleCollider2D>(); c.radius = .05f; c.sharedMaterial = SandWorld.Get().mat; c.enabled = i == 0; q.solid[i] = c; }
            var p = go.AddComponent<PhysicalBehaviour>(); p.Properties = Quiet.Stone(); p.SpawnSpawnParticles = false; p.PlaySliderSound = false; p.OverrideShotSounds = new AudioClip[0]; p.OverrideImpactSounds = new AudioClip[0];
            go.AddComponent<AudioSourceTimeScaleBehaviour>();
            return q;
        }


        float Ground(float X) { Vector2 at; return SiltBody.Floor(W(X, Mathf.Min(y, y + 20f)), out at, true) && at.y > W(X, y).y - 40f ? -at.y / U : y + 4000f; }
        float Rock(float X) { Vector2 at; return SiltBody.Floor(W(X, y), out at) && at.y > W(X, y).y - 40f ? -at.y / U : y + 4000f; }
        bool sunk; float[] lid; bool lids;
        bool Wall(float X, float Y)
        {
            int n = Physics2D.OverlapCircleNonAlloc(W(X, Y), .04f, near, SandWorld.SolidMask);
            for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (!near[i].isTrigger && !SandWorld.Surface(near[i]) && (r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll)) return true; }
            return false;
        }
        bool Ready(Rigidbody2D r, int wait) { int q; if (struck.TryGetValue(r, out q) && q > tick) return false; struck[r] = tick + wait; return true; }
        static readonly List<Collider2D> got = new List<Collider2D>();
        List<Collider2D> Near(float X, float Y, float R)
        {
            got.Clear(); int n = Physics2D.OverlapCircleNonAlloc(W(X, Y), R * U, near, SandWorld.SolidMask);
            for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (r == null || near[i].isTrigger || r.bodyType != RigidbodyType2D.Dynamic || r.constraints == RigidbodyConstraints2D.FreezeAll || r.mass < .02f || body.Mine(near[i])) continue; got.Add(near[i]); }
            return got;
        }
        static PersonBehaviour Who(Collider2D c) { var l = c.GetComponent<LimbBehaviour>(); return l != null && l.Person != null && l.Person.GetComponent<SiltBody>() == null && !l.PhysicalBehaviour.isDisintegrated ? l.Person : null; }
        static void Shove(Rigidbody2D r, float X, float Y) { r.velocity += new Vector2(X, -Y) * .65f * Mathf.Min(1f, 3f / Mathf.Max(.1f, r.mass)); }
        internal static void Ouch(LimbBehaviour l, float d, Vector2 at, bool stab)
        {
            if (l == null || l.PhysicalBehaviour.isDisintegrated) return;
            l.Damage(l.InitialHealth * d * .012f); l.SkinMaterialHandler.AddDamagePoint(stab ? DamageType.Stab : DamageType.Blunt, at, Mathf.Min(60f, d * 2.4f));
            if (stab || d > 8f) l.CirculationBehaviour.Cut(at, Random.insideUnitCircle); if (l.Person != null) l.Person.AddPain(d * .05f);
        }
        static void Shake(float k, Vector2 at) { if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(k * .12f, at); }

        void Take(PersonBehaviour p) { prey = p; foreach (var l in p.Limbs) if (l != null && l.Collider != null) foreach (var c in solid) Physics2D.IgnoreCollision(c, l.Collider, true); }
        void Hold(float X, float Y, float pw)
        {
            if (prey == null || prey.Limbs[0] == null) { prey = null; return; }
            var m = prey.Limbs[0]; foreach (var l in prey.Limbs) if (l != null && l.gameObject.name.Contains("UpperBody")) m = l;
            if (m.PhysicalBehaviour.isDisintegrated) { prey = null; return; }
            Vector2 at = W(X, Y), v = new Vector2(vx, -vy) * .65f; if (((Vector2)m.transform.position - at).sqrMagnitude > 9f) { prey = null; return; }
            if (sunk) SandWorld.Get().Open(at.x, .5f);
            foreach (var l in prey.Limbs)
            {
                if (l == null || !l.PhysicalBehaviour.rigidbody.simulated) continue; var r = l.PhysicalBehaviour.rigidbody; float e = l == m ? pw : .12f;
                r.velocity = r.velocity * (1f - e) + (v + (at - (Vector2)m.transform.position) * 14f) * e - Physics2D.gravity * (e * .02f);
            }
        }
        void Grab(float X, float Y, float R, float dmg)
        {
            foreach (var c in Near(X, Y, R))
            {
                var r = c.attachedRigidbody; if (!Ready(r, 24)) continue; var p = Who(c);
                if (p != null) { Take(p); Ouch(c.GetComponent<LimbBehaviour>(), dmg, W(X, Y), false); Shake(8f, W(X, Y)); return; }
                Shove(r, vx * 1.1f, vy * .8f - 3f);
            }
        }


        static float Clamp(float v, float a, float b) { return Mathf.Clamp(v, a, b); }
        static float SS(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        void Bone(float x0, float y0, float x1, float y1, float r0, float r1, float dk) { C.Add(new Cap { x0 = x0, y0 = y0, x1 = x1, y1 = y1, r0 = r0, r1 = r1, dk = dk }); }
        static Vector2 Elbow(float x0, float y0, float x1, float y1, float l, float s) { float dx = x1 - x0, dy = y1 - y0, q = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy)), h = Mathf.Sqrt(Mathf.Max(0f, l * l - q * q / 4f)); return new Vector2((x0 + x1) / 2f - dy / q * h * s, (y0 + y1) / 2f + dx / q * h * s); }

        void Feet(float[] H, float L, float lift)
        {
            if (feet == null) { feet = new Foot[H.Length]; for (int i = 0; i < H.Length; i++) feet[i] = new Foot { x = H[i], y = Ground(H[i]) }; }
            for (int i = 0; i < feet.Length; i++)
            {
                var q = feet[i];
                if (q.t > 0) { q.t--; float u = 1f - q.t / 7f; q.x = q.a + (q.b - q.a) * u; q.y = Reach(q.x) - Mathf.Sin(u * 3.14f) * lift; }
                else { q.y = Reach(q.x); int o = i ^ 1; if (Mathf.Abs(q.x - H[i]) > L && !(o < feet.Length && feet[o].t > 0)) { q.t = 7; q.a = q.x; q.b = H[i] + Mathf.Sign(H[i] - q.x) * L * .75f; } }
                feet[i] = q;
            }
        }
        float Reach(float X) { return Mathf.Min(Ground(X), Ground(x) + 60f); }

        void Walk(float mx, float ac)
        {
            float dx = aim.x / U - x; vx += ((Mathf.Abs(dx) > 40f ? Clamp(dx * .05f, -mx, mx) : 0f) - vx) * ac; float X = x + vx;
            if (Ground(x) - Ground(X + Mathf.Sign(vx) * 20f) > 70f || Wall(X + Mathf.Sign(vx) * 30f, y - 10f)) { vx *= -.2f; X = x; }
            x = X; if (Mathf.Abs(dx) > 30f) f += ((dx > 0f ? 1f : -1f) - f) * .16f;
        }
        bool Falling(float g, float high) { if (g - y < high + 60f) return false; vy = Mathf.Min(14f, vy + .45f); y += vy; return true; }

        void Step()
        {
            t++; tick++; C.Clear(); eyes.Clear();
            if (kind == Ball) Roll(); else if (kind == Serpent) Snake(); else if (kind == Scorpion) Scorp(); else if (kind == Vulture) Bird(); else Hand();
        }

        void Roll()
        {
            const float R = 38f; float s1 = aim.x / U - x; vx = Clamp(vx + Clamp(s1 * .004f, -.7f, .7f), -17f, 17f) * (Mathf.Abs(s1) < 30f ? .94f : .995f);
            float X = x + vx, g = Ground(X) - R, step = Ground(x) - Ground(X); if (step > 26f && Mathf.Abs(vx) > 1f || Wall(X + Mathf.Sign(vx) * R, y)) { vx *= -.35f; X = x; g = Ground(X) - R; }
            a += (X - x) / R; x = X; vy += .8f; y += vy; if (y > g) { if (vy > 7f) Shake(8f, Middle); y = g; vy = 0f; }
            Bone(x, y, x + .01f, y, R, R, 0f);
            if (Mathf.Abs(vx) > 3f && tick % 3 == 0) body.Spray(W(x - Mathf.Sign(vx) * R * .6f, y + R - 3f), new Vector2(-Mathf.Sign(vx), .6f).normalized, 1, .5f, 2.4f, .3f);
            if (t < 14 || Mathf.Abs(vx) < 3f) return;
            foreach (var c in Near(x, y, R + 6f))
            {
                var r = c.attachedRigidbody; if (!Ready(r, 12)) continue; float v = Mathf.Abs(vx); var p = Who(c);
                if (p != null)
                {
                    var l = c.GetComponent<LimbBehaviour>(); Ouch(l, v * 1.7f, c.transform.position, false); if (v > 11f && Random.value < .3f) l.BreakBone();
                    foreach (var o in p.Limbs) if (o != null) { var q = o.PhysicalBehaviour.rigidbody; q.velocity = new Vector2(q.velocity.x * .4f + vx * .45f, Mathf.Max(q.velocity.y, 1.5f)); }
                }
                else Shove(r, vx * .9f, -3f);
                vx *= .95f; Shake(v * .5f, c.transform.position); Hole(c.transform.position, 14f, 26);
            }
        }

        void Snake()
        {
            float mx = aim.x / U, my = -aim.y / U, dx = mx - x, dy = my - y, n = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy)), v = Mathf.Min(17f, n * .12f), wv = Mathf.Sin(tick * .2f) * 2.4f;
            vx += (dx / n * v - dy / n * wv - vx) * .14f; vy += (dy / n * v + dx / n * wv - vy) * .14f; float X = x + vx, Y = y + vy;
            if (Wall(X, Y)) { vx *= -.4f; vy *= -.4f; X = x; Y = y; }
            float rock = Rock(X), bed = SandWorld.Get().Bed(X * U, -rock * U) * SandWorld.S / U, gy = rock - bed, low1 = bed > 30f ? gy + Mathf.Min(70f, bed - 14f) : gy - 16f; if (Y > low1) { Y = low1; vy = Mathf.Min(0f, vy); }
            bool now = Y > gy; if (now != sunk) { sunk = now; SandWorld.Get().Splash(X * U, -rock * U, .3f, 5f + Mathf.Sqrt(vx * vx + vy * vy) * .3f); Shake(5f, W(X, gy)); } if (now) { SandWorld.Get().Open(X * U, .5f); if (tick % 4 == 0) SandWorld.Get().Bulge(X * U, -rock * U, .28f, .9f + Mathf.Abs(vx) * .05f, vx * .02f, .5f); }
            x = X; y = Y; P.Insert(0, new Vector2(X, Y));
            float l = 0f; int q = 1; for (; q < P.Count && l < 250f; q++) l += (P[q] - P[q - 1]).magnitude; if (P.Count > Mathf.Max(8, q + 2)) P.RemoveRange(Mathf.Max(8, q + 2), P.Count - Mathf.Max(8, q + 2)); if (P.Count > 200) P.RemoveRange(200, P.Count - 200);
            float low = gy - 14f; if (!sunk) for (int i = 6; i < P.Count; i++) { var p = P[i]; if (p.y < low) { p.y = Mathf.Min(low, p.y + .012f * i); P[i] = p; } }
            { Vector2 d = new Vector2(vx, vy); for (int i = 1; i < P.Count; i++) if ((P[0] - P[i]).sqrMagnitude > 1300f) { d = P[0] - P[i]; break; } if (vx * vx + vy * vy > 9f) d = new Vector2(vx, vy); if (d.sqrMagnitude > 1f) { float w = Mathf.Atan2(d.y, d.x), k = w - look; while (k > Mathf.PI) k -= Mathf.PI * 2f; while (k < -Mathf.PI) k += Mathf.PI * 2f; look += k * .22f; } }
            float h = look, jaw = prey != null ? .2f : .5f + .4f * Mathf.Sin(tick * .13f), cx = Mathf.Cos(h), sy = Mathf.Sin(h);
            float len = 0f; int from = P.Count - 1; const int Bones = 22;
            for (int i = 1; i < P.Count; i++) len += (P[i] - P[i - 1]).magnitude;
            var pts = new List<Vector2>(); { float want = 0f, at = 0f; int i = 0; for (int k = 0; k <= Bones; k++, want += len / Bones) { while (i < P.Count - 2 && at + (P[i + 1] - P[i]).magnitude < want) { at += (P[i + 1] - P[i]).magnitude; i++; } pts.Add(i + 1 < P.Count ? Vector2.Lerp(P[i], P[i + 1], (want - at) / Mathf.Max(.01f, (P[i + 1] - P[i]).magnitude)) : P[from]); } }
            for (int k = Bones - 1; k >= 0; k--) { float a0 = k / (float)Bones, a1 = (k + 1f) / Bones; Bone(pts[k].x, pts[k].y, pts[k + 1].x, pts[k + 1].y, 21f * (1f - Mathf.Pow(a0, 1.7f) * .86f), 21f * (1f - Mathf.Pow(a1, 1.7f) * .86f), k % 2 == 0 ? .3f : -.7f); }
            foreach (int s in Two) { float b = h + s * jaw * .62f, jx = x + cx * 5f - sy * s * 8f, jy = y + sy * 5f + cx * s * 8f; Bone(jx, jy, jx + Mathf.Cos(b) * 42f, jy + Mathf.Sin(b) * 42f, 13f, 4f, s < 0 ? 1f : -.6f); eyes.Add(new Vector2(x - cx * 2f - sy * s * 10f, y - sy * 2f + cx * s * 10f)); }
            if (prey != null)
            {
                Hold(x + cx * 24f, y + sy * 24f, .34f); if (prey != null && tick % 24 == 0) Ouch(prey.Limbs[Random.Range(0, prey.Limbs.Length)], 4f, W(x + cx * 24f, y + sy * 24f), true);
            }
            else if (t > 16 && Mathf.Sqrt(vx * vx + vy * vy) > 3f) Grab(x + cx * 16f, y + sy * 16f, 30f, 12f);
        }
        static readonly int[] Two = { -1, 1 };

        void Scorp()
        {
            Walk(8.5f, .1f); float s1 = f < 0f ? -1f : 1f, g0 = Ground(x), rise = Mathf.Min(1f, t / 40f); if (!Falling(g0, 36f)) { y += (g0 - 36f * rise + Mathf.Sin(tick * .2f) * 1.4f * Mathf.Min(1f, Mathf.Abs(vx) * .4f) - y) * .3f; vy = 0f; }
            var H = new float[6]; float[] o = { -22, -12, 2, 12, 26, 36 }; for (int i = 0; i < 6; i++) H[i] = x + (o[i] + (o[i] > 7 ? 16f : o[i] < -7 ? -22f : 0f)) * f + vx * 3f;
            Feet(H, 20f, 13f); foreach (int i in new[] { 1, 3, 5 }) Leg(i, -3f);
            Bone(x - 34f * f, y - 3f, x - 8f * f, y, 12f, 17f, 0f); Bone(x - 10f * f, y - 1f, x + 22f * f, y, 17.5f, 16f, 0f); Bone(x + 18f * f, y, x + 40f * f, y + 3f, 15f, 9f, 1f);
            st--;
            if (t > 45 && st < -26f)
            {
                LimbBehaviour best = null; float bd = 150f * U; foreach (var c in Near(x + 66f * s1, y - 10f, 150f)) { if (Who(c) == null) continue; string nm = c.gameObject.name; if (!nm.Contains("Body") && !nm.Contains("Head")) continue; float d = Vector2.Distance(c.transform.position, W(x + 66f * s1, y - 10f)); if (d < bd) { bd = d; best = c.GetComponent<LimbBehaviour>(); } }
                if (best != null) { st = 11f; target = best; }
            }
            float ix = x + (24f + 7f * Mathf.Sin(tick * .05f)) * f, iy = y - (98f + 6f * Mathf.Sin(tick * .07f)) * rise, ex = ix, ey = iy;
            if (st > 0f && target != null && !target.PhysicalBehaviour.isDisintegrated)
            {
                Vector2 p = (Vector2)target.transform.position / U; p.y = -p.y; float e = st > 5f ? SS((11f - st) / 5f) : SS(st / 5f); ex += (p.x - ex) * e; ey += (p.y - ey) * e;
                if (st == 5f) { Vector2 w = target.transform.position; Ouch(target, 34f, w, true); target.Person.AddPain(1.4f); Shove(target.PhysicalBehaviour.rigidbody, s1 * 7f, -4f); Shake(9f, w); }
            }
            if (!tipped) { tipped = true; tx = ex; ty = ey; } tx += (ex - tx) * .6f; ty += (ey - ty) * .6f;
            Vector2 b0 = new Vector2(x - 32f * f, y - 5f), c1 = new Vector2(x - (88f + Mathf.Max(0f, st) * 2f) * f, y - 36f), c2 = new Vector2(x - 46f * f, y - 138f * rise), last = b0;
            for (int i = 1; i <= 7; i++) { float q = i / 7f, u = 1f - q; Vector2 p = b0 * (u * u * u) + c1 * (3f * u * u * q) + c2 * (3f * u * q * q) + new Vector2(tx, ty) * (q * q * q); int j = i - 1; Bone(last.x, last.y, p.x, p.y, 10f - j * .7f, j == 6 ? 2f : 8.6f - j * .7f, j % 2 == 1 ? .9f : -.5f); last = p; }
            float open = .55f + .3f * Mathf.Sin(tick * .11f);
            for (int k = 1; k >= 0; k--)
            {
                float sx1 = x + 30f * f, sy1 = y + 4f, cx = x + (66f + k * 10f) * f, cy = y + (k == 1 ? -27f : 6f) + 4f * Mathf.Sin(tick * .09f + k * 2f), a0 = f > 0f ? 0f : Mathf.PI, dk = k == 1 ? -2.6f : .6f; Bone(sx1, sy1, cx, cy, 6f, 9.5f, dk);
                foreach (int s in Two) { float a2 = a0 + s * (open + (s < 0 ? .1f : 0f)); Bone(cx, cy, cx + Mathf.Cos(a2) * 29f, cy + Mathf.Sin(a2) * 29f, 9f, 1.8f, dk); }
                if (t > 40) foreach (var c in Near(cx + 18f * f, cy, 17f)) { var r = c.attachedRigidbody; if (!Ready(r, 17)) continue; if (Who(c) != null) Ouch(c.GetComponent<LimbBehaviour>(), 7f, W(cx + 18f * f, cy), true); Shove(r, vx * .7f + s1 * 3f, -2.6f); }
            }
            foreach (int i in new[] { 0, 2, 4 }) Leg(i, 0f); eyes.Add(new Vector2(x + 35f * f, y - 6f)); eyes.Add(new Vector2(x + 29f * f, y - 10f));
        }
        void Leg(int i, float dk) { float r1 = x + (-16f + (i >> 1) * 15f) * f; var F = feet[i]; Vector2 e = Elbow(r1, y + 4f, F.x, F.y, 30f, F.x > r1 ? -1f : 1f); Bone(r1, y + 4f, e.x, e.y, 6f, 4.4f, dk); Bone(e.x, e.y, F.x, F.y, 4.4f, 1.8f, dk); }

        void Bird()
        {
            float dx = aim.x / U - x, dy = -aim.y / U - y, n = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy)), v = Mathf.Min(15f, n * .07f); vx += (dx / n * v - vx) * .07f; vy += (dy / n * v - vy) * .08f;
            float X = x + vx, Y = Mathf.Min(y + vy, Ground(x) - 34f); if (Wall(X, Y - 10f) || Wall(X, Y - 40f)) { vx *= -.4f; vy = Mathf.Abs(vy) * .5f; X = x; Y = Mathf.Min(y + 1f, Ground(x) - 34f); } x = X; y = Y;
            if (Mathf.Abs(vx) > 2.4f) face = Mathf.Sign(vx); f += (face - f) * .14f; float lift = Clamp(-vy * .05f + .35f + (prey != null ? .35f : 0f), .12f, 1f); ph += .1f + lift * .22f; float w = Mathf.Sin(ph), yy = Y - w * 4f, an = Clamp(vy * .03f, -.5f, .6f), ca = Mathf.Cos(an), sa = Mathf.Sin(an);
            System.Func<float, float, Vector2> Q = (u, h) => new Vector2(x + (u * ca - h * sa) * f, yy + (u * sa + h * ca));
            Wing(Q, w, 1f, -3f); float nod = Mathf.Sin(ph + 1f) * 2f, gr = prey != null ? 26f : 20f;
            Line(Q(-20, 3), Q(16, -3), 10f, 14.5f, 0f); Line(Q(14, -6), Q(30, -17 + nod), 8.6f, 6f, -.4f); Line(Q(29, -18 + nod), Q(37, -18 + nod), 7.6f, 6f, 1.4f); Line(Q(40, -17 + nod), Q(51, -10 + nod), 4f, 1f, 2.4f); Line(Q(-20, 3), Q(-50, 9), 9f, 6f, -1f);
            Line(Q(-3, 12), Q(prey != null ? -5 : -12, gr), 3.6f, 2.6f, -1.4f); Line(Q(5, 12), Q(prey != null ? 6 : -4, gr), 3.6f, 2.6f, 0f); Wing(Q, w, 0f, .6f); eyes.Add(Q(35, -20 + nod));
            if (prey != null) Hold(x + 4f * f, yy + gr + 36f, .4f); else if (t > 26 && Mathf.Sqrt(vx * vx + vy * vy) > 2.4f) Grab(x, yy + 24f, 26f, 9f);
        }
        void Line(Vector2 p, Vector2 q, float r0, float r1, float dk) { Bone(p.x, p.y, q.x, q.y, r0, r1, dk); }
        void Wing(System.Func<float, float, Vector2> Q, float w, float o, float dk)
        {
            float w9 = w * .8f + .34f; Vector2 s = Q(2, -8), el = Q(-8 + o * 16, -10 - w9 * 46), tp = Q(-34 + o * 22, -10 - w9 * 104 + (1 - Mathf.Abs(w9)) * 10); Line(s, el, 13f, 11f, dk); Line(el, tp, 11f, 6f, dk);
            for (int i = 0; i < 5; i++) { float q = i / 4f, u = i < 2 ? q * 2f + .2f : q * 2f - 1f; Vector2 b = i < 2 ? s + (el - s) * u : el + (tp - el) * u; Line(b, b + new Vector2(-(44 - i * 2) * f, 16f + w9 * (6 + i * 3)), 9f, 2f, dk - (i % 2 == 1 ? 1.2f : .3f)); }
        }

        void Hand()
        {
            bool has = prey != null; up = Mathf.Clamp01(up + (has ? .06f : -.05f)); if (!has) Walk(10f, .11f); else { vx *= .8f; f += ((aim.x / U > x ? 1f : -1f) - f) * .1f; }
            float g1 = Ground(x), e = SS(up), rise = Mathf.Min(1f, t / 34f), bob = Mathf.Sin(tick * .33f) * 2f * Mathf.Min(1f, Mathf.Abs(vx) * .3f); if (!Falling(g1, 100f)) { y = g1 - (38f + 58f * e) * rise + bob * (1f - e); if (!has) vy = 0f; }
            System.Func<float, float, float> L = (p, q) => p + (q - p) * e;
            float hx = L(x - 58f * f, x - 4f * f), hy = L(y + 12f, g1 - 13f), wx = L(x - 40f * f, x - 2f * f), wy = L(y + 4f, g1 - 34f), kx = L(x + 10f * f, x + 2f * f), ky = L(y - 6f, g1 - 86f); Bone(hx, hy, wx, wy, 14f, 15f, -1f); Bone(wx, wy, kx, ky, 20f, 23f, 0f);
            var H = new float[4]; for (int i = 0; i < 4; i++) H[i] = x + (38f + i * 9f) * f + vx * 3f; Feet(H, 19f, 15f); Vector2 V = new Vector2(x + 4f * f, g1 - 132f); float sq = has ? .5f + .5f * Mathf.Sin(tick * .07f) : 0f; float[] D = { -2.4f, -1.2f, 0f, 1.2f };
            for (int i = 0; i < 4; i++)
            {
                var F = feet[i]; Vector2 R = new Vector2(L(kx + (4f + i * 1.5f) * f, kx + (i - 1.5f) * 13f), L(ky + (-9f + i * 5f), ky - 9f)), k = Elbow(R.x, R.y, F.x, F.y, 31f, f > 0f ? -1f : 1f);
                Vector2 M = new Vector2(L(k.x, kx + (i - 1.5f) * 25f), L(Mathf.Min(k.y, ky + 8f), g1 - 134f)), T = new Vector2(L(F.x, V.x + (i - 1.5f) * (15f - 7f * sq)), L(F.y, V.y - (34f - 12f * sq))); Line(R, M, 9.4f, 8f, D[i]); Line(M, T, 8f, 5.4f, D[i]);
            }
            Vector2 th = new Vector2(L(wx + 22f * f, x + 24f * f), L(wy + 8f, g1 - 66f)), t1 = new Vector2(L(x + 4f * f, x + 42f * f), L(g1 - 10f, g1 - 104f)), t2 = new Vector2(L(x + 24f * f, V.x + (12f - 8f * sq) * f), L(g1 - 3f, V.y + 8f)); Line(th, t1, 9f, 8f, 1f); Line(t1, t2, 8f, 5.6f, 1.4f);
            if (has)
            {
                float ox = vx, oy = vy; vx = vy = 0f; Hold(V.x, V.y + 14f, .5f); vx = ox; vy = oy;
                if (prey != null && up > .9f && tick % 14 == 0) { var l = prey.Limbs[Random.Range(0, prey.Limbs.Length)]; Shake(4f, Middle); if (l != null) { Ouch(l, 9f, l.transform.position, false); if (Random.value < .22f) l.BreakBone(); } }
            }
            else if (t > 24) Grab(x + 44f * f, y - 2f, 34f, 8f);
        }


        static float Hash(int a, int b, int c) { unchecked { int n = a * 374761393 + b * 668265263 + c * 1274126177; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 1023) / 1023f; } }

        void Draw(Vector2 mid)
        {
            for (int i = 0; i < px.Length; i++) px[i] = None; float ox = mid.x / U - N * .5f * B, oy = -mid.y / U + N * .5f * B;
            for (int k = 0; k < C.Count; k++)
            {
                var c = C[k]; float R = Mathf.Max(c.r0, c.r1), dx = c.x1 - c.x0, dy = c.y1 - c.y0, l = Mathf.Max(.01f, Mathf.Sqrt(dx * dx + dy * dy)), ux = dx / l, uy = dy / l, co = Mathf.Cos(a), si = Mathf.Sin(a);
                int X0 = Mathf.Max(0, (int)((Mathf.Min(c.x0, c.x1) - R - ox) / B)), X1 = Mathf.Min(N - 1, (int)((Mathf.Max(c.x0, c.x1) + R - ox) / B) + 1), Y0 = Mathf.Max(0, (int)((oy - Mathf.Max(c.y0, c.y1) - R) / B)), Y1 = Mathf.Min(N - 1, (int)((oy - Mathf.Min(c.y0, c.y1) + R) / B) + 1);
                for (int Y = Y0; Y <= Y1; Y++) for (int X = X0; X <= X1; X++)
                    {
                        float bx = ox + (X + .5f) * B - c.x0, by = oy - (Y + .5f) * B - c.y0, al = bx * ux + by * uy, ac = by * ux - bx * uy, u = Mathf.Clamp01(al / l), r = c.r0 + (c.r1 - c.r0) * u, out1 = al < 0f ? al : al > l ? al - l : 0f, d2 = ac * ac + out1 * out1;
                        if (d2 > r * r) continue; int cu, cv; float lx = ac, lit;
                        if (kind == Ball) { cu = Mathf.FloorToInt((bx * co + by * si) / B); cv = Mathf.FloorToInt((by * co - bx * si) / B); lit = (bx * -.6f + by * -.8f) / r * 4.4f; }
                        else { cu = Mathf.FloorToInt(al / B); cv = Mathf.FloorToInt(ac / B); float o = lx / r; lit = (-uy * -.55f + ux * -.83f) * o * 4.2f - Mathf.Abs(o) * o * o * 2.2f; }
                        float h = Hash(cu, cv, kind == Ball ? 0 : k); if (Hash(cv, cu, k + 7) > grown * 1.02f) continue; if (holes[Cell(k, cu, cv)] > tick) continue;
                        float rim = d2 > (r - 2.7f) * (r - 2.7f) ? 1.7f : 0f; px[Y * N + X] = tone[Mathf.Clamp((int)(6.4f + c.dk + lit - rim + (h - .5f) * 3.4f), 0, 11)];
                    }
            }
            if (t > 26) foreach (var e in eyes) { int X = (int)((e.x - ox) / B), Y = (int)((oy - e.y) / B); for (int j = -1; j < 2; j++) for (int i = -1; i < 2; i++) if (X + i >= 0 && X + i < N && Y + j >= 0 && Y + j < N) px[(Y + j) * N + X + i] = new Color32(28, 15, 5, 255); if (X >= 0 && X < N && Y >= 0 && Y < N) px[Y * N + X] = new Color32(255, 223, 154, 255); }
            Bury(mid); tex.SetPixels32(px); tex.Apply(false, false);
        }
        void Bury(Vector2 mid)
        {
            if (kind != Serpent) return; if (tick % 6 == 0 || !lids) { lids = true; for (int X = 0; X < N; X += 2) { float wx = mid.x + (X - N * .5f + 1f) * Px; Vector2 at; int b = 0; lid[X] = lid[X + 1] = -9999f; if (SiltBody.Floor(new Vector2(wx, mid.y), out at) && (b = SandWorld.Get().Bed(wx, at.y)) > 3) lid[X] = lid[X + 1] = at.y + b * SandWorld.S - .07f; } }
            for (int X = 0; X < N; X++) { if (lid[X] < -999f) continue; int to = Mathf.Min(N, (int)((lid[X] - mid.y) / Px + N * .5f)); for (int Y = 0; Y < to; Y++) px[Y * N + X] = None; }
        }
        static int Cell(int k, int u, int v) { return Mathf.Min(k, HK - 1) * HU * HV + (((u >> 1) + 400) % HU) * HV + ((v >> 1) + 400) % HV; }

        internal void Hole(Vector2 at, float R, int time)
        {
            float hx = at.x / U, hy = -at.y / U; int n = 0; float co = Mathf.Cos(a), si = Mathf.Sin(a);
            for (int k = 0; k < C.Count; k++)
            {
                var c = C[k]; float dx = c.x1 - c.x0, dy = c.y1 - c.y0, l = Mathf.Max(.01f, Mathf.Sqrt(dx * dx + dy * dy)); dx /= l; dy /= l;
                for (float q = -R; q <= R; q += B) for (float w = -R; w <= R; w += B)
                    {
                        if (q * q + w * w > R * R) continue; float bx = hx + q - c.x0, by = hy + w - c.y0, al = bx * dx + by * dy, ac = by * dx - bx * dy; if (al < -c.r0 || al > l + c.r1 || Mathf.Abs(ac) > Mathf.Max(c.r0, c.r1)) continue;
                        int cu = kind == Ball ? Mathf.FloorToInt((bx * co + by * si) / B) : Mathf.FloorToInt(al / B), cv = kind == Ball ? Mathf.FloorToInt((by * co - bx * si) / B) : Mathf.FloorToInt(ac / B); holes[Cell(k, cu, cv)] = tick + time + Random.Range(0, 30); n++;
                    }
            }
            body.Spray(at, Random.insideUnitCircle.normalized, Mathf.Min(14, 2 + n / 6), 1f, 5f, .6f);
        }
        void Shot(global::Shot s) { Hole(s.point, 9f + Mathf.Min(24f, s.damage * .16f), 50); }
        void ExitShot(global::Shot s) { Hole(s.point, 9f + Mathf.Min(24f, s.damage * .16f), 50); }
        void OnFragmentHit(float q) { Hole((Vector2)transform.position + Random.insideUnitCircle * .5f, 16f + q * 3f, 70); }
        void OnCollisionEnter2D(Collision2D c) { if (c.rigidbody != null && c.rigidbody.mass > .02f && c.relativeVelocity.magnitude > 9f) Hole(c.rigidbody.position, 14f, 40); }

        void FixedUpdate()
        {
            if (Clock.Halt) return;
            if (over) return; if (body == null || body.beast != this) { Destroy(gameObject); return; }
            float dt = Time.fixedDeltaTime; acc += dt * 60f; while (acc >= 1f) { acc -= 1f; Step(); } if (C.Count == 0) return;
            Vector2 mid = Middle; rb.position = prev; rb.velocity = (mid - prev) / dt; rb.angularVelocity = 0f; prev = mid;
            int[] at = kind == Serpent ? new[] { C.Count - 3, C.Count - 7, C.Count - 11, C.Count - 15, C.Count - 19 } : kind == Scorpion ? new[] { 6, 7, 8, 12, 15 } : kind == Vulture ? new[] { 7, 9 } : kind == Paw ? new[] { 1, 0 } : new[] { 0 };
            for (int i = 0; i < 6; i++)
            {
                bool on = i < at.Length && at[i] >= 0 && at[i] < C.Count && grown > .4f; if (solid[i].enabled != on) solid[i].enabled = on; if (!on) continue;
                var c = C[at[i]]; solid[i].radius = Mathf.Max(.04f, (c.r0 + c.r1) * .47f * U); solid[i].offset = W((c.x0 + c.x1) * .5f, (c.y0 + c.y1) * .5f) - mid;
            }
            Draw(mid);
        }

        internal void End()
        {
            if (over) return; over = true; if (body.beast == this) body.beast = null;
            if (prey != null && !sunk)
            {
                Vector2 v = new Vector2(vx, -vy) * .65f; if (kind == Paw && Global.main != null) v = ((Vector2)Global.main.MousePosition - (Vector2)prey.Limbs[0].transform.position).normalized * 13f; else if (v.magnitude < 7f && kind != Vulture) v = v.normalized * 9f;
                foreach (var l in prey.Limbs) if (l != null) l.PhysicalBehaviour.rigidbody.velocity = v + Vector2.up * (kind == Vulture ? 0f : 1.6f);
            }
            foreach (var c in solid) if (c != null) c.enabled = false; Vector2 mid = prev; body.heap = mid;
            var at = new List<int>(); for (int i = 0; i < px.Length; i++) if (px[i].a != 0) at.Add(i); int n = Mathf.Min(SandWorld.Get().Room, Mathf.FloorToInt(body.reserve / 4f)); var w = SandWorld.Get();
            for (int k = 0; k < n && at.Count > 0; k++) { int i = at[(int)((k + Random.value) / n * at.Count) % at.Count]; Vector2 j = Random.insideUnitCircle * Px * 1.5f; body.reserve -= 4f; w.Spawn(mid + j + new Vector2((i % N - N * .5f + .5f) * Px, (i / N - N * .5f + .5f) * Px), new Vector2(vx, -vy) * .2f + Random.insideUnitCircle * .6f, 4f, px[i], body); }
            Destroy(gameObject);
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }
}
