
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Finisher : MonoBehaviour
    {
        internal const int Dust = 0, Below = 1, Full = 2, Applause = 3, Time1 = 4, Nail = 5;
        internal static readonly string[] Names = { "Dust to dust", "From below", "Full", "Applause", "Out of time", "Nail" };
        const float U = .0109f, Px = ModAPI.PixelSize, B = Px / U; const int W = 360, H = 196;
        internal SiltBody body; internal PersonBehaviour prey; internal int kind; int t; float acc, tx, gy, mx, s, big = 1f; bool over, hid, still; LimbBehaviour chest, head;
        Texture2D tex; SpriteRenderer sr; readonly Color32[] px = new Color32[W * H]; static readonly Color32 None = new Color32(0, 0, 0, 0); static readonly Color32[] tone = new Color32[12]; bool drew;
        readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>(); readonly Dictionary<LimbBehaviour, Vector3> size = new Dictionary<LimbBehaviour, Vector3>(); readonly List<Rigidbody2D> frozen = new List<Rigidbody2D>(); readonly List<float> depth = new List<float>();
        static readonly float[][] Paces =
        {
            new[] { 0f, .7f, 14f, .75f, 60f, .55f, 97f, .38f, 104f, .7f, 112f, .9f },
            new[] { 0f, .9f, 30f, .7f, 58f, 1f, 64f, 1.1f, 72f, .4f, 78f, .16f, 80f, 1.2f, 83f, .6f, 104f, .6f, 134f, .9f },
            new[] { 0f, .8f, 24f, .6f, 70f, .6f, 92f, .32f, 100f, .14f, 102f, 1f },
            new[] { 0f, .75f, 24f, .55f, 33f, .32f, 37f, 1.2f, 40f, .5f, 52f, .5f, 59f, 1.1f, 62f, .4f, 72f, .22f, 77f, 1.3f, 80f, .3f, 90f, .65f, 104f, .6f, 122f, .9f },
            new[] { 0f, .8f, 14f, .65f, 48f, .6f, 112f, .5f, 128f, .26f, 135f, .4f, 136f, 1f },
            new[] { 0f, .8f, 16f, .65f, 40f, .45f, 46f, .28f, 51f, 1.2f, 54f, .5f, 70f, .45f, 75f, 1.2f, 78f, .4f, 88f, .4f, 93f, .13f, 97f, 1.4f, 100f, .3f, 116f, .7f, 126f, .9f },
        };
        float stop, gx1, gy1, gk; int gripT = -1; void Freeze(int n) { stop = Mathf.Max(stop, n); }
        internal bool AsSand { get { return kind == Below || kind == Full || kind == Time1; } }

        internal static Finisher Make(SiltBody b, PersonBehaviour who, int kind)
        { Statue.Release(who);
            LimbBehaviour c = null, h = null; foreach (var l in who.Limbs) { if (l == null || l.PhysicalBehaviour.isDisintegrated) continue; string n = l.gameObject.name; if (n.Contains("UpperBody")) c = l; if (n.Contains("Head")) h = l; } if (c == null) return null;
            Vector2 at; if (!SiltBody.Floor(c.transform.position, out at)) return null;
            var go = new GameObject("Silt finisher", typeof(Optout)); go.layer = LayerMask.NameToLayer("Debris"); var f = go.AddComponent<Finisher>(); f.body = b; f.prey = who; f.kind = kind; f.chest = c; f.head = h; f.tx = at.x; f.gy = at.y; f.mx = b.Centre.x; f.s = at.x >= f.mx ? 1f : -1f;
            for (int i = 0; i < 12; i++) tone[i] = SandGrid.Tone(i);
            f.sr = Pix.Picture(go, W, H, out f.tex); var r = b.limbs[0].skin; f.sr.sortingLayerID = r.sortingLayerID; f.sr.sortingOrder = r.sortingOrder + 30; go.transform.localScale = new Vector3(Px, Px, 1f); go.transform.position = new Vector3(at.x, at.y + H * .5f * Px, 0f); f.tex.SetPixels32(f.px); f.tex.Apply(false, false);
            foreach (var l in who.Limbs) if (l != null) f.size[l] = l.transform.localScale; return f;
        }


        Vector2 At(float x, float y) { return new Vector2(tx + x * U, gy + y * U); }
        bool Has(LimbBehaviour l) { return l != null && !l.PhysicalBehaviour.isDisintegrated; }
        void Grip(float x, float y, float k)
        {
            gx1 = x; gy1 = y; gk = k; gripT = t; if (!Has(chest)) return; Vector2 d = At(x, y) - (Vector2)chest.transform.position;
            foreach (var l in prey.Limbs) { if (!Has(l)) continue; var r = l.PhysicalBehaviour.rigidbody; if (r.bodyType != RigidbodyType2D.Dynamic) continue; float e = l == chest ? k : k * .3f; Vector2 v = r.velocity * (1f - e) + d * (12f * e); if (v.sqrMagnitude > 400f) v = v.normalized * 20f; r.velocity = v - Physics2D.gravity * (.02f * e); r.angularVelocity *= 1f - e * .5f; }
        }
        void Hurt(LimbBehaviour l, float part, bool cut) { if (!Has(l)) return; Vector2 p = (Vector2)l.transform.position + Random.insideUnitCircle * .1f; l.Damage(l.InitialHealth * part); l.SkinMaterialHandler.AddDamagePoint(cut ? DamageType.Stab : DamageType.Blunt, p, 40f); if (cut) l.CirculationBehaviour.Cut(p, Random.insideUnitCircle); }
        LimbBehaviour Any() { return prey.Limbs[Random.Range(0, prey.Limbs.Length)]; }
        void Bang(float k) { if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(k, At(0f, 60f)); }
        void Fling(float x, float y, int n, float up, float wide) { for (int i = 0; i < n && body.reserve >= 2f; i++) { body.reserve -= 2f; for (int q = 0; q < 2; q++) SandWorld.Get().Spawn(At(x + Random.Range(-wide, wide) * 6f, y), new Vector2(Random.Range(-wide, wide) * .3f, Random.Range(.3f, 1f) * up), 1f, SandGrid.Tone(Random.Range(2, 11)), null); } }
        void Hide(bool on)
        {
            if (on == hid) return; hid = on;
            if (on) { foreach (var l in prey.Limbs) if (l != null) foreach (var r in l.GetComponentsInChildren<SpriteRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); } } else { foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); }
        }
        void Swell(float k) { big = k; foreach (var q in size) if (Has(q.Key)) q.Key.transform.localScale = q.Value * k; }
        void Crush(LimbBehaviour l) { if (Has(l)) l.Crush(); }
        static bool Named(LimbBehaviour l, string a) { return l != null && l.gameObject.name.Contains(a); }
        void Kill() { foreach (var l in prey.Limbs) if (Has(l) && (l == chest || l == head)) l.Damage(l.InitialHealth * 3f); }
        void Throw(float x, float up) { foreach (var l in prey.Limbs) if (Has(l)) l.PhysicalBehaviour.rigidbody.velocity = new Vector2(Random.Range(-x, x), Random.Range(.3f, 1f) * up); }

        static float Ease(float a) { a = Mathf.Clamp01(a); return a * a * (3f - 2f * a); }
        static float Hash(int a, int b) { unchecked { int n = a * 374761393 + b * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 1023) / 1023f; } }


        delegate float Shade(float x, float y);
        void Paint(float cx, float cy, float ang, float half, float tall, Shade f, float grown)
        {
            drew = true; float co = Mathf.Cos(ang), si = Mathf.Sin(ang), R = Mathf.Sqrt(half * half + tall * tall); int x0 = Mathf.Max(0, (int)((cx - R) / B + W * .5f)), x1 = Mathf.Min(W - 1, (int)((cx + R) / B + W * .5f)), y0 = Mathf.Max(0, (int)((cy - R) / B)), y1 = Mathf.Min(H - 1, (int)((cy + R) / B));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float wx = (x + .5f - W * .5f) * B - cx, wy = (y + .5f) * B - cy, lx = wx * co + wy * si, ly = -wx * si + wy * co; if (lx < -half || lx > half || ly < -tall || ly > tall) continue;
                    int hx = Mathf.FloorToInt(lx / B), hy = Mathf.FloorToInt(ly / B); if (Hash(hy + 99, hx) > grown) continue; float q = f(lx, ly); if (q < 0f) continue; px[y * W + x] = tone[Mathf.Clamp((int)(q + (Hash(hx, hy) - .5f) * 3.2f), 0, 11)];
                }
        }
        static float Cap(float x, float y, float x0, float y0, float x1, float y1, float r0, float r1) { float dx = x1 - x0, dy = y1 - y0, u = Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / Mathf.Max(.01f, dx * dx + dy * dy)), ex = x - x0 - dx * u, ey = y - y0 - dy * u, r = r0 + (r1 - r0) * u, d = Mathf.Sqrt(ex * ex + ey * ey) / r; return d > 1f ? -1f : 7.4f + (-ex * .55f + ey * .75f) / r * 3.6f - d * d * 1.8f; }

        static float Worm(float x, float y, bool open, int t)
        {
            float a = Mathf.Abs(x); if (y < 115f) { float r = 68f + 4f * Mathf.Sin(y * .19f); if (a > r) return -1f; float k = 6.6f - x / r * 3.4f - a / r * 1.4f; return (y + 400f) % 34f < 6f ? k - 3.4f : k; }
            float h = y - 115f;
            if (open) { float lean = 60f + h * .42f, inner = 34f + h * .42f; if (h > 96f - Mathf.Abs(a - 78f) * .4f) return -1f; if (a > lean + 8f) return -1f; if (a > inner) { float tooth = (h + a * .3f) % 22f; return a < inner + 12f && tooth < 12f - (a - inner) * .6f ? 11f : 6.2f - x / 90f * 3f; } return h < 30f ? 1.2f : -1f; }
            float hook = 78f + 16f * Mathf.Sin(Mathf.Clamp01(h / 88f) * Mathf.PI) - h * .1f; if (a > hook - 15f && a < hook + 13f - h * .3f && h < 88f) return 5.6f - x / 90f * 3f + (a < hook - 9f ? 2f : 0f);
            if (a > 70f) return -1f; float saw = Mathf.Abs((x + 210f) % 28f - 14f) / 14f; if (h < 14f) return 3.4f - x / 70f * 2f; float lower = 24f + saw * 34f, upper = 70f - (1f - saw) * 10f + saw * 14f; if (h < lower - 2.5f) return 9.6f - x / 70f * 1.6f; if (h < lower + 2.5f) return .4f; return h < upper ? 8f - x / 70f * 2.4f - (h - lower) * .04f : -1f;
        }
        static float Slab(float x, float y)
        {
            float best = -1f; if (Mathf.Abs(x + 6f) < 22f && y < 20f && y > -134f) best = 6.8f - (x + 6f) / 22f * 2.6f;
            float k = Cap(x, y, 2f, -70f, 24f, -6f, 13f, 9f); if (k >= 0f) best = k + .6f;
            for (int i = 0; i < 4; i++) { float q = Cap(x, y, -20f + i * 9f, 10f, -16f + i * 7.4f, 112f - Mathf.Abs(i - 1.4f) * 12f, 11f, 8f); if (q >= 0f) best = q - (3 - i) * .8f; } return best;
        }
        static float Ham(float x, float y)
        {
            if (x > 60f && x < 128f && Mathf.Abs(y) < 58f) { float k = 7.4f + y / 58f * 2.6f - (x < 68f || x > 120f ? 2f : 0f); return Mathf.Abs(Mathf.Abs(y) - 44f) < 3.5f ? k - 3f : k; } if (x > -96f && x <= 60f && Mathf.Abs(y) < 11f + 2f * Mathf.Sin(x * .3f)) return 6f + y / 11f * 2.6f; return -1f;
        }
        const float GW = 86f, GH = 226f;
        static float GlassWide(float y) { float u = Mathf.Abs(y) / GH; return u > 1f ? 0f : 9f + (GW - 9f) * Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(Mathf.Min(1f, u * 1.12f) * 2.35f))); }

        void Plain(int x, int y, Color32 c, float k) { if (x < 0 || y < 0 || x >= W || y >= H) return; int i = y * W + x; var o = px[i]; float a = k + o.a / 255f * (1f - k); if (a < .01f) return; float m = k / a; px[i] = new Color32((byte)(o.r + (c.r - o.r) * m), (byte)(o.g + (c.g - o.g) * m), (byte)(o.b + (c.b - o.b) * m), (byte)(a * 255f)); drew = true; }


        void Step()
        {
            t++; for (int i = 0; i < px.Length; i++) px[i] = None; drew = false;
            foreach (var l in prey.Limbs) if (Has(l) && l.Person.Consciousness > 0f) { l.Person.AddPain(.02f); break; }
            if (kind == Dust) DoDust(); else if (kind == Below) DoBelow(); else if (kind == Full) DoFull(); else if (kind == Applause) DoApplause(); else if (kind == Time1) DoTime(); else DoNail();
        }

        void DoDust()
        {
            if (t == 2 || t == 66) Foley.Play("wind", 1f, t == 2 ? 1f : 1.12f); float k = Mathf.Clamp01(t / 14f) * Mathf.Clamp01((106f - t) / 10f); if (t < 104) Grip(s * Mathf.Min(24f, t * .3f), 150f - Ease((t - 60f) / 40f) * 60f, .3f);
            for (int z = 0; z < 600; z++) { float h = Hash(z, 3), v = 15f + h * 17f, x = (h * 7919f + t * v) % 940f - 470f; if (Hash(z, 9) > k) continue; float y = 6f + Mathf.Pow(Hash(z, 5), 1.15f) * 265f + Mathf.Sin(t * .12f + z) * 9f; if (Mathf.Abs(x - (mx - tx) / U * s) < 12f) continue; int X = (int)(x * s / B + W * .5f), Y = (int)(y / B), len = 2 + (int)(v * .3f); for (int i = 0; i < len; i++) Plain(X - (int)s * i, Y, tone[2 + z % 10], .85f); }
            for (int y = 0; y < 130; y++) for (int x = 0; x < W; x++) Plain(x, y, new Color32(185, 143, 82, 255), .13f * k * Mathf.Clamp01((130 - y) / 30f) * Mathf.Clamp01(Mathf.Min(x, W - 1 - x) / 24f));
            if (t > 16 && t < 98)
            {
                float e = (t - 16f) / 80f; foreach (var l in prey.Limbs) if (Has(l)) l.SkinMaterialHandler.AcidProgress = Mathf.Max(l.SkinMaterialHandler.AcidProgress, Mathf.Clamp01(e * 1.25f - Hash(l.GetHashCode(), 4) * .22f));
                if (t % 8 == 0) { Hurt(Any(), .12f, t % 16 == 0); Bang(.3f + e * .4f); Foley.Play("crackle", .5f + e * .3f, .8f); if (e > .5f && t % 16 == 0) Foley.Play("tear", .4f, .9f, prey); }
            }
            if (t == 104) { Foley.Play("bone", .9f, .85f, prey); Foley.Play("soft", .8f, .8f); foreach (var l in prey.Limbs) if (Has(l)) { l.SkinMaterialHandler.AcidProgress = 1f; l.Damage(l.InitialHealth * 2f); if (Random.value < .6f) l.BreakBone(); } Kill(); Throw(1.2f, 1f); Fling(s * 20f, 10f, 30, 1.4f, 9f); }
            if (t > 112) End();
        }

        void DoBelow()
        {
            if (t < 30) return; if (t == 30) Foley.Play("drone", 1f, .9f); if (t < 60 && t % 6 == 0) Foley.Play("tap-stone", .3f + (t - 30) * .015f, .6f); float x0 = (mx - tx) / U;
            if (t < 60) { float x = x0 * (1f - (t - 30f) / 30f); if (t % 2 == 0) Fling(x, 3f, 3, 4.2f, 4f); if (t % 4 == 0) Bang(.4f + (t - 30) * .03f); return; }
            if (t == 61) { Foley.Play("boom", 1f); Foley.Play("stone", 1f, .7f); Bang(3.4f); Fling(0f, 4f, 60, 11f, 10f); }
            float up = t < 73 ? Ease((t - 60f) / 12f) : t < 104 ? 1f : 1f - Ease((t - 104f) / 24f), y = up * 410f - 215f; bool shut = t >= 80, chew = shut && t < 104; float sway = chew ? Mathf.Sin(t * 1.1f) * 7f : Mathf.Sin(t * .2f) * 4f;
            if (t < 133) Paint(sway, y + (chew ? Mathf.Sin(t * 1.5f) * 6f : 0f), Mathf.Sin(t * .3f) * .03f, 112f, 214f, (a, b) => Worm(a, b, !shut, t), 1f);
            if (t < 130) Grip(sway, Mathf.Max(70f, y + 170f), t < 74 ? .5f : .8f);
            if (t == 80) { Foley.Play("bone", 1f, .8f, prey); Foley.Play("tear", 1f, .85f, prey); Foley.Play("boom", .8f); Freeze(12); Bang(2.6f); Hide(true); foreach (var l in prey.Limbs) Hurt(l, .25f, true); }
            if (chew && (t == 84 || t == 90 || t == 94 || t == 101)) { Foley.Play(t % 4 == 0 ? "tear" : "bone", .8f, .85f, prey); Bang(1.2f); Hurt(Any(), .4f, true); Blood(sway, y + 190f); } if (t > 106 && t < 128 && t % 2 == 0) Fling(0f, 3f, 2, 5f, 10f);
            if (t != 134) return; Foley.Play("soft", 1f, .8f); Foley.Play("tap-stone", .9f, .7f); Hide(false); Bang(2f); Fling(0f, 6f, 40, 8f, 8f);
            foreach (var l in prey.Limbs) { bool off = l == head || Named(l, "LowerArm") || Named(l, "UpperArmFront") || Named(l, "LowerLeg") || Named(l, "Foot"); if (off && Random.value < .8f) Crush(l); else Hurt(l, .8f, true); } Kill(); Throw(4.5f, 7f); End();
        }
        void Blood(float x, float y) { for (int i = 0; i < 7; i++) { var g = SandWorld.Get().Spawn(At(x + Random.Range(-40f, 40f), y), new Vector2(Random.Range(-3f, 3f), Random.Range(0f, 3f)), 1f, new Color32((byte)Random.Range(90, 150), 12, 8, 255), null); if (g != null) body.reserve -= 1f; } }

        void DoFull()
        {
            if (t < 14) return; if (t % 9 == 0 && t < 98) Foley.Play("crackle", .4f + t * .005f, .7f); if (t == 44 || t == 71 || t == 88 || t == 97) Foley.Play("bone", .4f + t * .004f, .9f, prey); if (t == 101) Freeze(6); if (t < 100) Grip(0f, 150f + Mathf.Min(24f, (t - 14f) * .4f), .45f); float e = Mathf.Clamp01((t - 24f) / 74f); if (t < 100) Swell(1f + .48f * Mathf.Pow(e, 1.2f));
            if (t > 40 && t < 100 && t % 3 == 0) { var l = Any(); if (Has(l)) { Vector2 p = l.transform.position; l.SkinMaterialHandler.AddDamagePoint(DamageType.Stab, p + Random.insideUnitCircle * .1f, 14f); l.Damage(l.InitialHealth * .05f); body.Spray(p, Random.insideUnitCircle.normalized, 2, 1f, 4f, .5f); Bang(.2f + e * .7f); } }
            if (t != 102) return; Swell(1f); Bang(4f); Foley.Play("tear", 1f, .8f, prey); Foley.Play("bone", 1f, .8f, prey); Foley.Play("boom", 1f); Foley.Play("flesh", 1f, .8f); foreach (var l in prey.Limbs) if (l != chest) { if (Random.value < .85f || l == head) Crush(l); else Hurt(l, 2f, true); } Kill(); Throw(6f, 7f); Fling(0f, 130f, 80, 8f, 9f); End();
        }
        internal bool Feeding { get { return kind == Full && t < 100; } } internal Vector2 Mouth { get { return Has(head) ? (Vector2)head.transform.position : At(0f, 180f); } }

        static readonly int[] Claps = { 38, 60, 78 };
        void DoApplause()
        {
            float up = Ease(t / 22f), dn = t > 104 ? Mathf.Clamp01((t - 104f) / 16f) : 0f, e = 200f; if (t >= 24) e = 200f + 30f * Ease((t - 24f) / 8f);
            for (int i = 0; i < 3; i++) { int f = Claps[i], nx = i < 2 ? Claps[i + 1] : 999; if (t >= f - 4 && t <= f) e = (i == 0 ? 230f : 150f) * (1f - Mathf.Pow((t - f + 4f) / 4f, 2f)); else if (t > f && t < f + 4) e = 0f; else if (t >= f + 4 && t < nx - 4) e = i == 2 ? 0f : 150f * Ease((t - f - 4f) / 8f); }
            float rub = t > 82 && t < 102 ? Mathf.Sin(t * 1.1f) * 16f : 0f, y = 134f - (1f - up) * 300f - dn * 300f; if (t > 104) e = 60f * dn;
            Paint(-34f - e, y + rub, e / 260f * .16f, 60f, 134f, Slab, 1f); Paint(34f + e, y - rub, -e / 260f * .16f, 60f, 134f, (a, b) => Slab(-a, b), 1f);
            if (t < 22 && t % 3 == 0) { Bang(.7f); Fling(-200f, 3f, 3, 4f, 5f); Fling(200f, 3f, 3, 4f, 5f); } if (t < 104) Grip(0f, 150f, e < 20f ? .8f : .35f);
            foreach (int f in Claps) if (t == f - 3) Foley.Play("whoosh", f == 78 ? 1f : .6f, .6f); foreach (int f in Claps) if (t == f) { bool big1 = f == 78; Foley.Play("stone", big1 ? 1f : .7f, big1 ? .65f : .8f); Foley.Play("flesh", big1 ? 1f : .8f, .85f); Foley.Play("boom", big1 ? 1f : .6f); if (f > 40) Foley.Play("bone", 1f, big1 ? .8f : .95f, prey); Freeze(big1 ? 18 : 6); Bang(2.4f + (f - 38) * .03f); Fling(0f, 110f, 14, 7f, 3f); Blood(0f, 150f); foreach (var l in prey.Limbs) { Hurt(l, .22f, Random.value < .5f); if (Has(l) && Random.value < .4f) l.BreakBone(); } }
            if (rub != 0f && t % 5 == 0) { Foley.Play(t % 10 == 0 ? "bone" : "tap-stone", .6f, .75f, prey); Bang(.7f); Hurt(Any(), .25f, true); Blood(0f, 120f); }
            if (t == 104) { foreach (var l in prey.Limbs) if (Has(l)) { if (l != chest) l.BreakBone(); if (Random.value < .2f && l != chest) Crush(l); } Kill(); } if (t > 122) End();
        }

        internal bool Pouring { get { return kind == Time1 && t < 96; } } internal Vector2 Neck { get { return At(Random.Range(-40f, 40f), GH * 2f - 20f); } }
        void DoTime()
        {
            if (t < 14) return; if (t == 16) Foley.Play("creak", .8f, .7f); if (t > 24 && t < 116 && t % 8 == 0) Foley.Play("crackle", .55f, 1.1f); const float cy = GH; float k = Mathf.Clamp01((t - 14f) / 14f), f = Mathf.Clamp01((t - 48f) / 70f), top = Mathf.Clamp01((t - 24f) / 44f) * (1f - f); if (t < 136) Grip(0f, 126f, .5f); int crack = t < 122 ? 0 : t < 129 ? 1 : 2;
            if (t < 136) for (int y = 0; y < H; y++)
                {
                    float gyy = (y + .5f) * B - cy, w = GlassWide(gyy); if (w <= 0f) continue; int X0 = (int)(-w / B + W * .5f), X1 = (int)(w / B + W * .5f); drew = true;
                    for (int x = X0; x <= X1; x++)
                    {
                        float gx = (x + .5f - W * .5f) * B; float level = gyy > 0f ? GH * .86f * Mathf.Sqrt(top) - 24f * Mathf.Min(1f, f * 5f) * (1f - Mathf.Abs(gx) / GW) : -GH + GH * .97f * Mathf.Pow(f, .8f) + 26f * (1f - f) * (1f - Mathf.Abs(gx) / GW * 1.6f);
                        bool sand = gyy > 0f ? top > .01f && gyy < level : f > 0f && gyy < level; if (!sand && gyy < 6f && f > 0f && f < 1f && Mathf.Abs(gx) < 4f && Hash(x, y - t * 3) < .75f) sand = true;
                        if (sand) Plain(x, y, tone[Mathf.Clamp((int)(6f - gx / GW * 3f + (Hash(x, y) - .5f) * 3f), 0, 11)], k); else Plain(x, y, new Color32(150, 190, 196, 255), .12f * k);
                        if (x - X0 < 2 || X1 - x < 2 || y < 2 || y > (int)(GH * 2f / B) - 3) Plain(x, y, new Color32(208, 234, 236, 255), .85f * k); else if (gx < -w * .55f && gx > -w * .72f && Mathf.Abs(Mathf.Abs(gyy) - GH * .55f) < GH * .26f) Plain(x, y, new Color32(235, 250, 250, 255), .3f * k);
                        if (crack > 0) { float c = Mathf.Abs((gx + gyy * .6f + Hash(y / 5, 2) * 30f) % 64f); if (c < 1.8f * crack) Plain(x, y, new Color32(240, 252, 252, 255), .8f); }
                    }
                }
            foreach (int q in new[] { 58, 67, 74, 92, 111 }) if (t == q) { Foley.Play("tap-glass", q < 80 ? .9f : q < 100 ? .55f : .3f, .6f); Bang(q < 80 ? .7f : .3f); if (Has(head)) foreach (var l in prey.Limbs) if (Named(l, "LowerArm") && Has(l)) l.PhysicalBehaviour.rigidbody.velocity += new Vector2(-s * 6f, 1.5f); }
            if (f > .6f) prey.OxygenLevel = Mathf.Max(0f, prey.OxygenLevel - .02f); if (t == 122 || t == 129) { Foley.Play("creak", 1f, .8f); Foley.Play("tap-glass", .8f, 1.2f); Bang(.8f); } if (t != 136) return;
            Foley.Play("glass", 1f, .7f); Foley.Play("glass", .8f, 1f); Foley.Play("boom", .8f); Bang(3.4f); var w1 = SandWorld.Get(); for (int i = 0; i < 130; i++) { float a = Hash(i, 2) * 2f - 1f, b = Hash(i, 3) * 2f - 1f; var g = w1.Spawn(At(a * GW, cy + b * GH), new Vector2(a * Random.Range(1.5f, 6f), b * 2f + Random.Range(0f, 3f)), 1f, i % 5 == 0 ? new Color32(228, 244, 240, 220) : new Color32(158, 200, 190, 190), null); if (g != null) { g.glass = true; body.reserve -= 1f; } }
            foreach (var l in prey.Limbs) if (Random.value < .5f) Hurt(l, .5f, true); Kill(); prey.OxygenLevel = 0f; End();
        }

        static readonly int[] Hits = { 52, 76, 98 }; static readonly float[] D = { 0f, 46f, 94f, 140f };
        float Sunk { get { float y = 0f; for (int i = 0; i < 3; i++) if (t >= Hits[i]) y = D[i] + (D[i + 1] - D[i]) * Mathf.Min(1f, (t - Hits[i]) / 2f); return y; } }
        void DoNail()
        {
            const float R = 208f; float hx = -s * R, hy = 190f, sq = Sunk, k; if (t < 46) k = -.5f - .5f * Ease((t - 16f) / 28f); else { k = -1f; for (int i = 0; i < 3; i++) { int f = Hits[i], nx = i < 2 ? Hits[i + 1] : 999; float h = 1.57f + new[] { .12f, .34f, .58f }[i]; if (t >= f - 6 && t <= f) k = -1f + (h + 1f) * Mathf.Pow((t - f + 6f) / 6f, 2f); else if (t > f && t <= f + 6) k = h; else if (t > f + 6 && t < nx - 6) k = i == 2 ? h : h - (h + 1f) * Ease((t - f - 6f) / 12f); } }
            float a = Mathf.PI * .5f - s * k, grow = Mathf.Clamp01(t / 26f); if (t < 120) Paint(hx + Mathf.Cos(a) * (R - 96f), hy + Mathf.Sin(a) * (R - 96f), a, 130f, 60f, Ham, grow); else if (t == 120) Fling(0f, 90f, 40, 2f, 8f);
            if (t < 50) { Grip(0f, 150f, .4f); return; }
            if (!still) { still = true; foreach (var l in prey.Limbs) if (Has(l)) { var r = l.PhysicalBehaviour.rigidbody; if (r.bodyType != RigidbodyType2D.Dynamic) continue; r.velocity = Vector2.zero; r.angularVelocity = 0f; r.bodyType = RigidbodyType2D.Kinematic; frozen.Add(r); depth.Add(r.position.y); } }
            for (int i = 0; i < frozen.Count; i++) { var r = frozen[i]; if (r == null) continue; float to = depth[i] - sq * U; r.velocity = new Vector2(0f, (to - r.position.y) * 40f); r.angularVelocity = 0f; if (r.position.y < gy - .04f) foreach (var q in r.gameObject.GetComponentsInChildren<SpriteRenderer>()) if (q.enabled) { q.enabled = false; hidden.Add(q); } }
            foreach (int f in Hits) if (t == f - 4) Foley.Play("whoosh", f == 98 ? 1f : .7f, .55f); foreach (int f in Hits) if (t == f) { bool big1 = f == 98; Foley.Play("stone", big1 ? 1f : .8f, big1 ? .6f : .8f); Foley.Play("boom", big1 ? 1f : .7f); Foley.Play("bone", 1f, big1 ? .8f : .95f, prey); if (big1) Foley.Play("flesh", 1f, .8f); Freeze(big1 ? 20 : 8); Bang(big1 ? 4.4f : 2.6f); Fling(0f, 4f, 22, 6f, 7f); Blood(0f, 200f - sq); Hurt(head, .5f, true); Hurt(chest, .15f, false); }
            if (t != 116) return; Foley.Play("tear", .8f, .85f, prey); Free(); foreach (var l in prey.Limbs) { if (!Has(l)) continue; if (l.transform.position.y < gy + .02f || l == head && Random.value < .7f) Crush(l); else if (l != chest) l.BreakBone(); } hidden.Clear(); Kill(); if (Has(chest)) chest.PhysicalBehaviour.rigidbody.velocity = new Vector2(0f, 1f);
        }
        void Free() { foreach (var r in frozen) if (r != null) { r.bodyType = RigidbodyType2D.Dynamic; r.velocity = Vector2.zero; } frozen.Clear(); }

        void FixedUpdate()
        {
            if (Clock.Halt) return;
            if (over) return; if (body == null || body.finisher != this) { Destroy(gameObject); return; } if (prey == null || chest == null || !Has(chest)) { End(); return; }
            float n = Time.fixedDeltaTime * 60f; bool went = false; if (stop > 0f) stop -= n; else { acc += n * Stage.Speed(Paces[kind], t + acc); while (acc >= 1f && !over && stop <= 0f) { acc -= 1f; went = true; Step(); if (kind == Nail && t > 126) End(); } } if (over) return;
            if (!went) { if (gripT == t) Grip(gx1, gy1, gk); foreach (var r in frozen) if (r != null) r.velocity = Vector2.zero; return; } sr.enabled = drew; if (drew) { tex.SetPixels32(px); tex.Apply(false, false); }
        }

        internal void End()
        {
            if (over) return; over = true; if (body != null && body.finisher == this) body.Finished(At(0f, kind == Full ? 120f : kind == Time1 ? 80f : 10f), kind == Time1 ? .9f : .45f, kind == Time1 ? 1.5f : .5f); Tidy(); Destroy(gameObject);
        }
        void Tidy() { if (prey == null) return; Free(); if (hid) Hide(false); else { foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); } if (big != 1f) Swell(1f); }
        void OnDestroy() { if (!over) Tidy(); if (tex != null) Destroy(tex); }
    }
}
