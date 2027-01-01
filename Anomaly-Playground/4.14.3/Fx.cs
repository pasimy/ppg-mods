
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Fx : MonoBehaviour
    {
        class Bit { internal GameObject go; internal SpriteRenderer r; internal Vector2 v; internal float g, life, all, a, s0, s1; internal bool on; }
        static Fx me; static Sprite dot, soft, ring; internal static int Layer; readonly List<Bit> bits = new List<Bit>(); int at; AudioSource voice; static readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
        static Fx Me { get { if (me == null) { me = new GameObject("Anomaly effects", typeof(Optout)).AddComponent<Fx>(); me.voice = me.gameObject.AddComponent<AudioSource>(); me.voice.playOnAwake = false; me.voice.spatialBlend = 0f; Art1(); } return me; } }
        static Sprite Make(int n, System.Func<float, float, float> f) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var p = new Color32[n * n]; for (int i = 0; i < p.Length; i++) { float x = (i % n + .5f) / n * 2f - 1f, y = (i / n + .5f) / n * 2f - 1f; p[i] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(f(x, y)))); } t.SetPixels32(p); t.Apply(false, false); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n, 0, SpriteMeshType.FullRect); }
        static void Art1() { if (dot != null) return; dot = Make(1, (x, y) => 1f); soft = Make(24, (x, y) => { float d = Mathf.Sqrt(x * x + y * y); return d > 1f ? 0f : Mathf.Floor((1f - d) * 6f) / 6f; }); ring = Make(96, (x, y) => { float d = Mathf.Sqrt(x * x + y * y); return d > 1f || d < .955f ? 0f : 1f; }); }
        Bit Next()
        {
            for (int k = 0; k < bits.Count; k++) { at = (at + 1) % bits.Count; if (!bits[at].on) return bits[at]; } if (bits.Count >= 460) { at = (at + 1) % bits.Count; return bits[at]; }
            var b = new Bit { go = new GameObject("bit", typeof(SpriteRenderer), typeof(Optout)) }; b.go.transform.SetParent(transform, false); b.r = b.go.GetComponent<SpriteRenderer>(); bits.Add(b); return b;
        }
        static Bit Put(Sprite s, Vector2 p, Color c, float life, float s0, float s1, int order) { var b = Me.Next(); b.on = true; b.go.SetActive(true); b.r.sprite = s; b.r.sortingLayerID = Layer; b.r.sortingOrder = order; b.r.color = c; b.a = c.a; b.life = b.all = life; b.s0 = s0; b.s1 = s1; b.v = Vector2.zero; b.g = 0f; b.go.transform.position = p; b.go.transform.rotation = Quaternion.identity; b.go.transform.localScale = new Vector3(s0, s0, 1f); return b; }
        internal static void Dot(Vector2 p, Vector2 v, Color c, float life, float g = 1f, float px = 1f) { var b = Put(dot, p, c, life, px * ModAPI.PixelSize, px * ModAPI.PixelSize, 26000); b.v = v; b.g = g; }
        internal static void Glow(Vector2 p, float r, Color c, float life) { c.a *= .4f; Put(soft, p, c, life, r * 2f, r * 1.6f, 25990); }
        internal static void Haze(Vector2 p, Vector2 v, float r, Color c, float life) { var b = Put(soft, p, c, life, r * 1.5f, r * 2.6f, 25980); b.v = v; }
        internal static void Ring(Vector2 p, float r, Color c, float life, bool inward = false) { Put(ring, p, c, life, inward ? r * 2f : .1f, inward ? .1f : r * 2f, 25995); }
        internal static void Line(Vector2 a, Vector2 b, Color c, float life, float px = 1f) { var q = Put(dot, (a + b) * .5f, c, life, 1f, 1f, 25994); Vector2 d = b - a; q.go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); q.go.transform.localScale = new Vector3(d.magnitude, px * ModAPI.PixelSize, 1f); q.s0 = q.s1 = -1f; }
        internal static void Burst(Vector2 p, int n, Color32[] cols, float v, float life, float spread = .1f) { for (int i = 0; i < n; i++) Dot(p + Random.insideUnitCircle * spread, Random.insideUnitCircle * v + Vector2.up * v * .3f, cols[Random.Range(0, cols.Length)], life * Random.Range(.5f, 1.2f), 1f, Random.value < .3f ? 2f : 1f); }
        internal static void Shake(float k, Vector2 at) { if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(k * .12f, at); }
        internal static void Sound(float f0, float f1, float len, float hiss, float vol)
        {
            int key = Mathf.RoundToInt(f0) * 7919 + Mathf.RoundToInt(f1) * 31 + Mathf.RoundToInt(len * 100f) * 101 + Mathf.RoundToInt(hiss * 10f); AudioClip c; if (!clips.TryGetValue(key, out c) || c == null)
            {
                const int rate = 22050; int n = Mathf.Max(64, (int)(rate * len)); var d = new float[n]; float ph = 0f, z = 0f; var rnd = new System.Random(key); for (int i = 0; i < n; i++) { float q = i / (float)n, f = f0 * Mathf.Pow(f1 / f0, q); ph += f / rate * 6.2832f; z += ((float)rnd.NextDouble() * 2f - 1f - z) * Mathf.Clamp(f / 5000f, .05f, .9f); d[i] = (Mathf.Sin(ph) * (1f - hiss) + z * 1.8f * hiss) * Mathf.Min(1f, i / 90f) * Mathf.Pow(1f - q, 1.6f) * .8f; }
                c = AudioClip.Create("Anomaly sound", n, 1, rate, false); c.SetData(d, 0); clips[key] = c;
            }
            Me.voice.PlayOneShot(c, vol);
        }
        void Update()
        {
            float dt = Time.deltaTime; foreach (var b in bits)
            {
                if (!b.on) continue; b.life -= dt; if (b.life <= 0f || b.go == null) { b.on = false; if (b.go != null) b.go.SetActive(false); continue; } float k = b.life / b.all; var c = b.r.color; c.a = b.a * Mathf.Min(1f, k * 1.8f); b.r.color = c; if (b.s0 >= 0f) { float s = Mathf.Lerp(b.s1, b.s0, k); b.go.transform.localScale = new Vector3(s, s, 1f); }
                if (b.v != Vector2.zero || b.g != 0f) { b.v += Physics2D.gravity * (b.g * dt); b.go.transform.position += (Vector3)(b.v * dt); }
            }
        }
    }

    public class Plate : MonoBehaviour
    {
        internal class Stuff { internal string name, like; internal float take, mass, might; internal Color32 lo, hi; internal Color32[] chip; internal float clear = 1f; }
        static Color32 C(byte r, byte g, byte b) { return new Color32(r, g, b, 255); }
        internal static readonly Dictionary<string, Stuff> Kinds = new Dictionary<string, Stuff>
        {
            { "wood", new Stuff { name = "Wood", like = "Wood", take = .6f, mass = .85f, might = 1.2f, lo = C(50, 32, 17), hi = C(176, 128, 76), chip = new[] { C(122, 90, 54), C(90, 64, 38), C(160, 122, 74) } } },
            { "stone", new Stuff { name = "Concrete", like = "Concrete", take = .26f, mass = 2.3f, might = 1.9f, lo = C(42, 40, 37), hi = C(182, 174, 160), chip = new[] { C(138, 130, 120), C(95, 89, 82), C(165, 156, 144) } } },
            { "metal", new Stuff { name = "Metal", like = "Metal", take = .1f, mass = 3f, might = 2.4f, lo = C(24, 27, 32), hi = C(232, 240, 248), chip = new[] { C(255, 226, 160), C(255, 180, 90), C(200, 210, 220) } } },
            { "glass", new Stuff { name = "Glass", like = "Glass", take = .3f, mass = 1.2f, might = 1.25f, lo = C(52, 104, 86), hi = C(226, 255, 242), chip = new[] { C(201, 245, 221), C(127, 212, 168), C(240, 255, 248) }, clear = .72f } },
            { "ember", new Stuff { name = "Burning coal", like = "Concrete", take = .7f, mass = 1f, might = 1.35f, lo = C(26, 10, 6), hi = C(255, 140, 52), chip = new[] { C(255, 138, 60), C(255, 206, 138), C(58, 28, 16) } } },
            { "volt", new Stuff { name = "Current", like = null, take = .8f, mass = 1f, might = 1.3f, lo = C(30, 50, 110), hi = C(214, 232, 255), chip = new[] { C(207, 224, 255), C(127, 178, 255) } } },
            { "sand", new Stuff { name = "Sand", like = null, take = .3f, mass = 1.15f, might = 1.15f, lo = C(84, 60, 32), hi = C(226, 194, 134), chip = new[] { C(201, 164, 104), C(169, 133, 76), C(224, 196, 140) } } },
            { "slime", new Stuff { name = "Slime", like = null, take = .55f, mass = 1f, might = 1.2f, lo = C(8, 8, 12), hi = C(74, 78, 98), chip = new[] { C(20, 20, 26), C(42, 44, 54), C(91, 96, 114) } } },
        };
        internal LimbBehaviour l; internal string mat; internal Stuff of; internal PersonBehaviour who; internal bool his; internal Texture2D tex; internal SpriteRenderer sr; internal Color32[] px; internal int w, h; internal float ppu; internal Vector2 pivot; Color32[] skin; float[] grain; bool dead; int tick, wounds; float cracked, shot0, hit0, break0, mass0; PhysicalProperties props0; float born; bool over;

        internal static Plate On(LimbBehaviour l) { return l != null ? l.GetComponent<Plate>() : null; }
        internal static Plate Put(LimbBehaviour l, string mat, bool his)
        {
            if (l == null || l.PhysicalBehaviour.isDisintegrated || !l.gameObject.activeSelf || l.GetComponent<SiltLimb>() != null) return null; var p = On(l); if (p != null) { if (p.mat == mat) return p; p.Off(); } p = l.gameObject.AddComponent<Plate>(); p.l = l; p.mat = mat; p.of = Kinds[mat]; p.who = l.Person; p.his = his; p.Begin(); return p;
        }
        static readonly Dictionary<Texture, Color32[]> sheets = new Dictionary<Texture, Color32[]>();
        static Color32[] Sheet(Texture2D t) { Color32[] c; if (sheets.TryGetValue(t, out c)) return c; try { c = t.GetPixels32(); } catch (System.Exception) { c = null; } sheets[t] = c; return c; }
        internal static float Hash(int a, int b) { unchecked { int n = a * 374761393 + b * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 1023) / 1023f; } }
        internal static Color32[] Look(LimbBehaviour l, out int w, out int h, out float ppu, out Vector2 pivot)
        {
            var sp = l.SkinMaterialHandler.renderer.sprite; float k = 18f / sp.texture.width; int X = Mathf.RoundToInt(sp.rect.x * k), Y = Mathf.RoundToInt(sp.rect.y * k); w = Mathf.Max(1, Mathf.RoundToInt(sp.rect.width * k)); h = Mathf.Max(1, Mathf.RoundToInt(sp.rect.height * k)); ppu = sp.pixelsPerUnit * k; pivot = sp.pivot * k; var s = Sheet(sp.texture); var o = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int sx = X + x, sy = Y + y; int j = Mathf.Clamp((int)((sy + .5f) / k), 0, sp.texture.height - 1) * sp.texture.width + Mathf.Clamp((int)((sx + .5f) / k), 0, sp.texture.width - 1); Color32 c = new Color32(0, 0, 0, 0); if (s != null) c = s[j]; else { int row = Art.Body.Length - 1 - sy; if (row >= 0 && row < Art.Body.Length && sx >= 0 && sx < 18 && Art.Body[row][sx] != '.') { byte v = (byte)(120 + 40 * Hash(sx, sy)); c = new Color32(v, v, v, 255); } } o[y * w + x] = c.a > 100 ? new Color32(c.r, c.g, c.b, 255) : new Color32(0, 0, 0, 0);
                }
            return o;
        }
        void Begin()
        {
            born = Time.time; skin = Look(l, out w, out h, out ppu, out pivot); px = new Color32[w * h]; grain = new float[w * h]; float lo = 1f, hi = 0f; foreach (var c in skin) if (c.a > 0) { float v = (c.r * .3f + c.g * .59f + c.b * .11f) / 255f; lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); } int seed = l.gameObject.name.Length * 7;
            for (int i = 0; i < px.Length; i++) { if (skin[i].a == 0) continue; int x = i % w, y = i / w; float v = (skin[i].r * .3f + skin[i].g * .59f + skin[i].b * .11f) / 255f, t = Mathf.InverseLerp(lo, Mathf.Max(lo + .05f, hi), v) * .34f + .28f, a = (x + .5f) / w, n = Hash(x + seed, y); bool rim = x == 0 || x == w - 1 || y == 0 || y == h - 1 || skin[i - 1].a == 0 || skin[i + 1].a == 0 || skin[i - w].a == 0 || skin[i + w].a == 0;
                if (mat == "wood") t += .2f * Mathf.Sin(x * 2.1f + Mathf.Sin(y * .5f + seed) * 1.1f) + (n - .5f) * .1f; else if (mat == "stone") t += (n - .5f) * .34f + (Hash(x / 3, y / 3 + seed) - .5f) * .2f; else if (mat == "metal") t += .42f * Mathf.Exp(-Mathf.Pow((a - .3f) * 5f, 2f)) - .16f * a + (y % 7 == 0 ? -.12f : 0f) + (n - .5f) * .06f; else if (mat == "glass") { bool lit = x > 0 && skin[i - 1].a != 0 && (x == w - 1 || skin[i + 1].a == 0) || y == h - 1 || skin[i + w].a == 0; t = rim ? lit ? .86f : .3f : (t - .28f) * 1.3f + .06f + n * .09f + ((x * 2 + y + seed) % 17 < 2 ? .4f : 0f); } else if (mat == "ember") t = Mathf.Abs(Mathf.Sin(x * 1.3f + Mathf.Sin(y * .7f + seed) * 1.6f)) < .3f ? .82f : .1f + n * .12f; else t += (n - .5f) * .3f; if (rim && mat != "glass") t -= .16f; grain[i] = t; }
            var r = l.SkinMaterialHandler.renderer; var go = new GameObject("Turned " + mat, typeof(SpriteRenderer), typeof(Optout)); go.transform.SetParent(l.transform, false); go.layer = l.gameObject.layer; tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; sr = go.GetComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(pivot.x / w, pivot.y / h), ppu, 0, SpriteMeshType.FullRect); sr.sortingLayerID = r.sortingLayerID; sr.sortingOrder = r.sortingOrder + 1; Paint(); if (Whole1) r.enabled = false;
            shot0 = l.ShotDamageMultiplier; hit0 = l.ImpactDamageMultiplier; break0 = l.BreakingThreshold; l.ShotDamageMultiplier *= of.take; l.ImpactDamageMultiplier *= of.take; l.BreakingThreshold /= Mathf.Max(.1f, of.take); var ph = l.PhysicalBehaviour; props0 = ph.Properties; mass0 = ph.rigidbody.mass; in0 = l.ExternalToInternalTempTransferRate; out0 = l.InternalToExternalTempTransferRate; if (his && mat == "metal") l.ExternalToInternalTempTransferRate = l.InternalToExternalTempTransferRate = 0f; ph.rigidbody.mass = mass0 * of.mass; if (of.like != null) { var q = ModAPI.FindPhysicalProperties(of.like); if (q != null) ph.Properties = q; if (mat == "glass" && q != null) { own = Instantiate(q); own.name = q.name; own.ShotImpact = Quiet.Get(); ph.Properties = own; } if (his && mat == "metal" && q != null) { own = Instantiate(q); own.name = q.name; own.Flammability = 0f; own.BurningTemperatureThreshold = 1e6f; ph.Properties = own; } } wounds = l.SkinMaterialHandler.currentDamagePointCount;
        }
        bool Whole1 { get { return mat != "volt"; } }
        float glow; LightSprite lamp; PhysicalProperties own; float in0, out0; static readonly Collider2D[] warm = new Collider2D[24]; internal float Heat { get { return mat == "metal" && l != null ? l.PhysicalBehaviour.Temperature : 0f; } }
        void Heating(PhysicalBehaviour ph)
        {
            if (ph.OnFire) { ph.Extinguish(); ph.Temperature = Mathf.Min(900f, ph.Temperature + 40f); } ph.BurnProgress = 0f; ph.Temperature = Mathf.Min(1500f, ph.Temperature); if (ph.Temperature > 25f) ph.Temperature = Mathf.Lerp(ph.Temperature, 22f, Time.fixedDeltaTime * (ph.IsUnderWater ? .9f : .022f));
            if ((tick + w) % 10 == 0 && ph.Temperature < 900f) { int n = Physics2D.OverlapCircleNonAlloc(transform.position, .34f, warm, SandWorld.SolidMask), hot = 0; for (int i = 0; i < n && hot < 3; i++) { var o = warm[i].GetComponent<PhysicalBehaviour>(); if (o != null && o != ph && o.OnFire) hot++; } if (hot > 0) ph.Temperature += 12f + 8f * hot; }
            if (tick % 4 != 0) return; float g = Mathf.Clamp01(ph.Temperature / 1000f); g *= g; if (g < .03f) g = 0f; if (Mathf.Abs(g - glow) > .015f || g == 0f && glow > 0f) { glow = g; Paint(); }
            if (glow > .08f && lamp == null) lamp = ModAPI.CreateLight(l.transform, new Color(1f, .42f, .1f, 1f), 1.1f, 0f); if (lamp != null) { lamp.Brightness = glow * 1.1f; lamp.Color = Color.Lerp(new Color(1f, .2f, .04f, 1f), new Color(1f, .62f, .24f, 1f), glow); if (glow <= 0f) { Destroy(lamp.gameObject); lamp = null; } }
            if (glow > .35f && Random.value < .02f) Fx.Dot((Vector2)transform.position + Random.insideUnitCircle * .1f, new Vector2(Random.Range(-.2f, .2f), .6f), Kinds["ember"].chip[Random.Range(0, 2)], .7f, -.05f);
        }
        static readonly Color32 Dull = new Color32(120, 18, 8, 255), Orange = new Color32(255, 104, 18, 255), Pale1 = new Color32(255, 176, 66, 255);
        void Paint()
        {
            for (int i = 0; i < px.Length; i++)
            {
                if (skin[i].a == 0) { px[i] = new Color32(0, 0, 0, 0); continue; } float t = grain[i]; int x = i % w, y = i / w; if (mat == "ember" && t > .5f) t = .62f + .34f * Mathf.Sin(tick * .09f + x * .8f + y * .4f); if (mat == "volt") { float z = Mathf.Abs(x - (w * .5f + w * .42f * Mathf.Sin(y * .9f + Hash(tick / 4, y / 2) * 5f + tick))); bool on = Hash(tick / 9, y / 4 + (int)(transform.position.y * 9f)) > .45f; px[i] = on && z < .6f ? new Color32(214, 232, 255, 235) : on && z < 1.2f ? new Color32(90, 140, 255, 150) : new Color32(40, 70, 170, 46); continue; }
                Color32 c = Color32.Lerp(of.lo, of.hi, Mathf.Clamp01(t)); if (glow > 0f) { float g = Mathf.Clamp01(glow + (t - .4f) * .22f * Mathf.Min(1f, glow * 4f)); Color32 z = g < .3f ? Color32.Lerp(Dull, Orange, g / .3f) : Color32.Lerp(Orange, Pale1, (g - .3f) / .85f); c = Color32.Lerp(c, z, Mathf.Clamp01(glow * 3.2f) * .9f); } c.a = mat == "glass" && t < .7f ? (byte)(t < .2f ? 150 : 178) : (byte)255; px[i] = c;
            }
            tex.SetPixels32(px); tex.Apply(false, false);
        }
        internal void Mark(Vector2 at, float r)
        {
            Vector2 q = sr.transform.InverseTransformPoint(at) * ppu; q += pivot; for (int i = 0; i < px.Length; i++) { if (skin[i].a == 0) continue; float dx = i % w + .5f - q.x, dy = i / w + .5f - q.y, d = Mathf.Sqrt(dx * dx + dy * dy); if (mat == "glass") { float a = Mathf.Atan2(dy, dx); if (d < r * 2.4f && Mathf.Abs(Mathf.Sin(a * 2.5f + d * .2f)) < .22f) grain[i] = 1f; } else if (d < r) grain[i] -= (1f - d / r) * .4f; else if (d < r + 1f) grain[i] += .12f; } Paint();
        }
        internal bool Tough { get { return his; } }
        internal void Knock(float n, Vector2 at, bool shot)
        {
            if (over || Time.time - born < .15f) return; Fx.Burst(at, 3 + (int)Mathf.Min(8f, n * .3f), of.chip, 2.4f, .5f); Mark(at, Mathf.Min(3f, 1f + n * .05f)); l.CirculationBehaviour.HealBleeding(); l.CirculationBehaviour.BleedingRate = 0f;
            if (mat == "metal") Fx.Sound(1500f, 900f, .14f, .1f, .25f); else if (mat == "glass") Fx.Sound(3000f, 1600f, .1f, .1f, .2f); if (mat != "glass") return; cracked += n; if (cracked > (his ? 60f : 9f)) Shatter((at - (Vector2)l.transform.position) * -3f);
        }
        void Holed(global::Shot s)
        {
            if (over) return; Vector2 d = -s.normal.normalized; float k = Mathf.Clamp(s.damage * .22f, 8f, 60f); for (int i = 0; i < 12; i++) Fx.Dot(s.point, d * Random.Range(2f, 9f) + Random.insideUnitCircle * 1.8f, of.chip[Random.Range(0, of.chip.Length)], Random.Range(.3f, .9f), 1f, Random.value < .4f ? 2f : 1f); for (int i = 0; i < 5; i++) Fx.Dot(s.point, -d * Random.Range(1f, 4f) + Random.insideUnitCircle * 1.4f, of.chip[Random.Range(0, of.chip.Length)], .4f);
            var next = new List<Plate>(); if (who != null) foreach (var o in who.Limbs) { if (o == null || o == l) continue; bool by = o.Joint != null && o.Joint.connectedBody == l.PhysicalBehaviour.rigidbody || l.Joint != null && l.Joint.connectedBody == o.PhysicalBehaviour.rigidbody; var p = by ? On(o) : null; if (p != null && p.mat == "glass" && !p.his) next.Add(p); }
            Shatter(d * Mathf.Min(8f, 2f + k * .16f)); foreach (var p in next) { if (p == null || p.over) continue; p.Mark(s.point, 3f); p.cracked += k * .3f; Clock.Push(p.l.PhysicalBehaviour.rigidbody, d * Mathf.Min(2.4f, .5f + k * .04f)); if (p.cracked > 9f) p.Shatter(d * 2.5f); }
        }
        void Shot(global::Shot s) { if (mat == "glass" && !his) { Holed(s); return; } Knock(Mathf.Clamp(s.damage * .22f, 8f, 60f) * (his ? .35f : 1f), s.point, true); }
        void OnFragmentHit(float f) { Knock(12f, l.transform.position, true); }
        static readonly ContactPoint2D[] hits = new ContactPoint2D[4];
        PhysicalBehaviour ph1 { get { return l.PhysicalBehaviour; } }
        void OnCollisionEnter2D(Collision2D c)
        {
            if (over || l == null) return; float v = c.relativeVelocity.magnitude, m = c.rigidbody != null ? Mathf.Clamp(c.rigidbody.mass, .02f, 1.4f) : 1f; int k = c.GetContacts(hits); Vector2 at = k > 0 ? hits[0].point : (Vector2)transform.position; float n = mat == "glass" && !his ? (v - 2.8f) * m * 1.6f : (v - 4f) * m; if (n > 1f) Knock(n * 2f, at, false);
            var o = c.collider != null ? c.collider.GetComponent<PhysicalBehaviour>() : null; if (!his || o == null) return; var z = c.collider.GetComponent<LimbBehaviour>(); if (z != null && z.Person == who) return; if (mat == "metal" && ph1.Temperature > 280f) { float T = ph1.Temperature; o.Temperature = Mathf.Max(o.Temperature, Mathf.Lerp(o.Temperature, T, .3f)); if (T > 600f) o.Ignite(); if (z != null && z.Person != null) { z.Person.AddPain(.3f); z.Damage(T * .006f); } Fx.Burst(at, 5, Kinds["ember"].chip, 2.6f, .35f); } else if (mat == "ember") o.Ignite(true); else if (mat == "volt" && z != null) Zap(z);
        }
        internal static void Zap(LimbBehaviour z) { z.PhysicalBehaviour.Charge = Mathf.Max(z.PhysicalBehaviour.Charge, 6f); if (z.Person != null) { z.Person.AddPain(.6f); z.Person.ShockLevel = Mathf.Min(1f, z.Person.ShockLevel + .12f); } Fx.Burst(z.transform.position, 4, Kinds["volt"].chip, 3f, .2f); }
        void FixedUpdate()
        {
            if (over || l == null) return; tick++; var ph = l.PhysicalBehaviour; if (his && mat == "metal") Heating(ph); else if (his || mat == "glass") { ph.Temperature = Mathf.Min(ph.Temperature, 60f); if (ph.OnFire && mat != "wood") ph.Extinguish(); if (mat != "wood") ph.BurnProgress = 0f; }
            if (tick % 6 == 0 && (mat == "ember" || mat == "volt")) Paint(); if (mat == "ember" && Random.value < .04f) Fx.Dot((Vector2)transform.position + Random.insideUnitCircle * .1f, new Vector2(Random.Range(-.2f, .2f), .7f), of.chip[Random.Range(0, 2)], .8f, -.05f);
            if (tick % 10 == 0 && l.SkinMaterialHandler.currentDamagePointCount > wounds) { l.SkinMaterialHandler.currentDamagePointCount = wounds; l.SkinMaterialHandler.Sync(); }
        }
        void LateUpdate() { if (!over && Whole1 && l != null && l.SkinMaterialHandler.renderer.enabled) l.SkinMaterialHandler.renderer.enabled = false; }
        internal void Off()
        {
            if (over) return; over = true; if (l != null) { l.SkinMaterialHandler.renderer.enabled = true; l.ShotDamageMultiplier = shot0; l.ImpactDamageMultiplier = hit0; l.BreakingThreshold = break0; l.PhysicalBehaviour.Properties = props0; l.ExternalToInternalTempTransferRate = in0; l.InternalToExternalTempTransferRate = out0; if (mat == "metal") l.PhysicalBehaviour.Temperature = Mathf.Min(60f, l.PhysicalBehaviour.Temperature); l.PhysicalBehaviour.rigidbody.mass = mass0; } if (sr != null) Destroy(sr.gameObject); if (tex != null) Destroy(tex); if (lamp != null) Destroy(lamp.gameObject); if (own != null) Destroy(own); Destroy(this);
        }
        void OnDestroy() { if (!over && sr != null) { over = true; Destroy(sr.gameObject); if (tex != null) Destroy(tex); } }
        internal void Shatter(Vector2 v)
        {
            if (over || mat != "glass") return; var p = who; var limb = l; Vector2 was = limb.PhysicalBehaviour.rigidbody.velocity; GlassBit.Smash(this, was * .6f + v); Fx.Sound(4200f, 900f, .32f, .7f, .55f); Fx.Shake(6f, transform.position); Off(); Gifted.Remove(limb);
        }
    }

    public class GlassBit : MonoBehaviour
    {
        internal static readonly List<GlassBit> All = new List<GlassBit>(); Texture2D tex; Color32[] px; int w, h; float ppu, born, cutAt; Rigidbody2D rb; bool over; static PhysicalProperties glass; static readonly ContactPoint2D[] hits = new ContactPoint2D[4];
        internal static void Smash(Plate p, Vector2 v) { Break(p.px, p.w, p.h, p.ppu, p.pivot, p.sr.transform, p.sr, v, Mathf.Clamp(p.w * p.h / 22, 2, 6)); }
        static void Break(Color32[] src, int w, int h, float ppu, Vector2 pivot, Transform t, SpriteRenderer like, Vector2 v, int n)
        {
            var q = new Vector2[n]; for (int i = 0; i < n; i++) q[i] = new Vector2(Random.Range(0f, w), Random.Range(0f, h)); var own = new int[src.Length]; for (int j = 0; j < src.Length; j++) { float b = 1e9f; for (int i = 0; i < n; i++) { float d = (q[i] - new Vector2(j % w + .5f, j / w + .5f)).sqrMagnitude; if (d < b) { b = d; own[j] = i; } } }
            for (int i = 0; i < n; i++)
            {
                int x0 = 999, y0 = 999, x1 = -1, y1 = -1, c = 0; for (int j = 0; j < src.Length; j++) if (own[j] == i && src[j].a > 0) { int x = j % w, y = j / w; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); c++; } if (c == 0) continue; Vector2 mid = t.TransformPoint((new Vector2((x0 + x1 + 1) * .5f, (y0 + y1 + 1) * .5f) - pivot) / ppu); Vector2 go1 = v + Random.insideUnitCircle * 2.6f + Vector2.up * .8f;
                if (c < 5) { for (int k = 0; k < c; k++) Fx.Dot(mid, go1 + Random.insideUnitCircle, new Color32(201, 245, 221, 255), 1.2f); continue; } int W = x1 - x0 + 1, H = y1 - y0 + 1; var o = new Color32[W * H]; for (int j = 0; j < src.Length; j++) if (own[j] == i && src[j].a > 0) o[(j / w - y0) * W + j % w - x0] = src[j]; Make(o, W, H, ppu, mid, t.rotation, t.lossyScale, like, go1);
            }
        }
        internal static GlassBit Make(Color32[] o, int W, int H, float ppu, Vector2 at, Quaternion turn, Vector3 size, SpriteRenderer like, Vector2 v)
        {
            for (int i = All.Count - 1; i >= 0; i--) if (All[i] == null) All.RemoveAt(i); while (All.Count > 70) { var z = All[0]; All.RemoveAt(0); z.over = true; Destroy(z.gameObject); }
            var go = new GameObject("Glass piece", typeof(SpriteRenderer)); go.layer = LayerMask.NameToLayer("Objects"); go.transform.position = at; go.transform.rotation = turn; go.transform.localScale = size; var g = go.AddComponent<GlassBit>(); g.w = W; g.h = H; g.px = o; g.ppu = ppu; g.born = Time.time; g.tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; g.tex.SetPixels32(o); g.tex.Apply(false, false);
            var s = go.GetComponent<SpriteRenderer>(); s.sprite = Sprite.Create(g.tex, new Rect(0, 0, W, H), new Vector2(.5f, .5f), ppu, 0, SpriteMeshType.FullRect); if (like != null) { s.sortingLayerID = like.sortingLayerID; s.sortingOrder = like.sortingOrder + 1; } g.rb = go.AddComponent<Rigidbody2D>(); g.rb.useAutoMass = false; g.rb.position = at; g.rb.mass = .02f + W * H * .0014f; g.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(W * .84f, H * .84f) / ppu;
            if (glass == null) glass = ModAPI.FindPhysicalProperties("Glass"); var p = go.AddComponent<PhysicalBehaviour>(); if (glass != null) p.Properties = glass; p.SpawnSpawnParticles = false; p.PlaySliderSound = false; p.Deletable = true; go.AddComponent<AudioSourceTimeScaleBehaviour>(); g.rb.velocity = v; g.rb.angularVelocity = Random.Range(-500f, 500f); All.Add(g); return g;
        }
        void OnCollisionEnter2D(Collision2D c)
        {
            if (over) return; float v = c.relativeVelocity.magnitude; int k = c.GetContacts(hits); Vector2 at = k > 0 ? hits[0].point : (Vector2)transform.position; var l = c.collider != null ? c.collider.GetComponent<LimbBehaviour>() : null;
            if (l != null && v > 3f && Time.time > cutAt && Plate.On(l) == null && l.GetComponent<SiltLimb>() == null) { cutAt = Time.time + .5f; Beast.Ouch(l, Mathf.Min(8f, v * .7f), at, true); } if (v > 9f && Time.time - born > .25f) Crack();
        }
        void Shot(global::Shot s) { Crack(); }
        void OnFragmentHit(float f) { Crack(); }
        void Crack() { if (over) return; over = true; All.Remove(this); Fx.Sound(3600f, 1400f, .14f, .6f, .22f); if (w * h > 26) Break(px, w, h, ppu, new Vector2(w * .5f, h * .5f), transform, GetComponent<SpriteRenderer>(), rb.velocity * .5f, 3); else Fx.Burst(transform.position, w * h / 2, Plate.Kinds["glass"].chip, 2.2f, .9f); Destroy(gameObject); }
        internal void Eat() { if (over) return; over = true; All.Remove(this); Destroy(gameObject); }
        void OnDestroy() { All.Remove(this); if (tex != null) Destroy(tex); }
    }
}
