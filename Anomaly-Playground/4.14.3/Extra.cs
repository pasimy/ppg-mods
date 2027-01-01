
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class SiltHandle : MonoBehaviour
    {
        internal SiltBody body; PhysicalBehaviour ph; Rigidbody2D rb; bool done; static Sprite clear;
        internal static SiltHandle Make(SiltBody b)
        {
            var go = new GameObject("Silt", typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects"); go.transform.position = b.heap;
            if (clear == null) { var t = new Texture2D(4, 4, TextureFormat.RGBA32, false); t.SetPixels32(new Color32[16]); t.Apply(false, false); clear = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 8f, 0, SpriteMeshType.FullRect); }
            go.GetComponent<SpriteRenderer>().sprite = clear; var h = go.AddComponent<SiltHandle>(); h.body = b;
            h.rb = go.AddComponent<Rigidbody2D>(); h.rb.useAutoMass = false; h.rb.mass = .08f; h.rb.gravityScale = 0f; h.rb.drag = 4f; h.rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            var c = h.grab = go.AddComponent<CircleCollider2D>(); c.radius = .1f; c.enabled = false;
            h.ph = go.AddComponent<PhysicalBehaviour>(); h.ph.Properties = Quiet.Stone(); h.ph.SpawnSpawnParticles = false; h.ph.PlaySliderSound = false; go.AddComponent<AudioSourceTimeScaleBehaviour>();
            b.Menu(h.ph); var L = h.ph.ContextMenuOptions.Buttons; var k = b.Thinker;
            L.Add(new ContextMenuButton("siltMind", () => "Core AI: " + (k.on ? "on" : "off"), "Off: it stays where you put it, and does not get up by itself", new UnityEngine.Events.UnityAction[] { () => { k.on = !k.on; b.coreV = Vector2.zero; SandWord.Say(k.on ? "AI on" : "AI off", h.transform, b.limbs[0].skin, .25f); } }));
            L.Add(new ContextMenuButton("siltTough", () => "Core can be destroyed: " + (SiltBody.CoreBreaks ? "yes" : "no"), "The same switch as in the settings. It is for every core", new UnityEngine.Events.UnityAction[] { () => SiltBody.CoreBreaks = !SiltBody.CoreBreaks }));
            L.Add(new ContextMenuButton("siltHealth", () => "Core health: " + Mathf.CeilToInt(k.hp) + "%", "It mends slowly while he is on his feet", new UnityEngine.Events.UnityAction[] { () => ModAPI.Notify("Core: " + Mathf.CeilToInt(k.hp) + "%") }));
            return h;
        }
        internal bool Held { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; return c != null && c.CurrentTool is DragTool && c.CurrentTool.ActiveSingleSelected == ph; } }
        void Use(ActivationPropagation a) { if (body != null && !body.Settling) SiltKeys.Hold(body, body.move, 4, false); }
        bool hand; Vector2 was; CircleCollider2D grab;
        System.Collections.IEnumerator Start()
        {
            var w = new WaitForFixedUpdate();
            while (true)
            {
                yield return w; if (grab == null || done) yield break; if (body == null || Global.main == null || hand || Held) continue; Vector2 m = Global.main.MousePosition; if (body.pull ? (m - body.heap).sqrMagnitude > .3f && SiltKeys.HeapAt(m) != body : (m - body.heap).sqrMagnitude > .1f) continue;
                grab.offset = transform.InverseTransformPoint(m); grab.enabled = true;
            }
        }
        void LateUpdate() { if ((hand || Held) && SelectionBoxBehaviour.Main != null) SelectionBoxBehaviour.Main.Hide(); }
        void Update()
        {
            if (body == null || Global.main == null) return; if (hand) { if (!Input.GetMouseButton(0) || Global.ActiveUiBlock) hand = false; return; }
            if (!Input.GetMouseButtonDown(0) || Held || Global.ActiveUiBlock || Global.main.GetPausedMenu() || SiltKeys.Aiming(body)) return; var c = Global.main.ToolControllerBehaviour; if (c == null || !(c.CurrentTool is DragTool)) return;
            var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null; if (u != null && u != ph) return; Vector2 m = Global.main.MousePosition; if (body.pull ? (m - body.heap).sqrMagnitude < .3f || SiltKeys.HeapAt(m) == body : (m - body.heap).sqrMagnitude < .1f) { hand = true; was = m; }
        }
        void FixedUpdate()
        {
            grab.enabled = false; if (body == null) { done = true; Destroy(gameObject); return; }
            if (Held) { body.Carry(rb.position, Time.fixedDeltaTime); return; }
            if (hand) { Vector2 m = Global.main.MousePosition; rb.velocity = Vector2.ClampMagnitude((m - was) / Time.fixedDeltaTime, 14f); was = Vector2.Lerp(was, m, .6f); body.Carry(was, Time.fixedDeltaTime); rb.position = was; return; }
            if (body.Carried) body.Drop(rb.velocity); rb.velocity = Vector2.zero; rb.position = body.heap; transform.position = body.heap;
        }
        internal void Away() { done = true; Destroy(gameObject); }
        void OnDestroy() { if (!done && body != null && body.person != null && gameObject.scene.isLoaded) Destroy(body.person.gameObject); }
    }

    public class SandBlock : MonoBehaviour
    {
        internal static readonly List<SandBlock> All = new List<SandBlock>(); const float S = SandWorld.S; const int Foot = 7;
        SiltBody body; internal Vector2 foot; internal float high; int c, half; float[] floor; Collider2D[] under; readonly List<BoxCollider2D> box = new List<BoxCollider2D>(); int[] rows, tall; int nBox; PhysicalBehaviour ph; bool over; int tick, skimAt; internal float usedAt; List<Grain> skim; int next; float top;
        static readonly ContactPoint2D[] hits = new ContactPoint2D[8]; static readonly RaycastHit2D[] ray = new RaycastHit2D[48]; static Sprite clear;
        static SandWorld W { get { return SandWorld.Get(); } }
        internal static bool Is(Collider2D q) { foreach (var b in All) if (b != null) foreach (var o in b.box) if (ReferenceEquals(q, o)) return true; return false; }
        internal bool Core(int x) { return !over && Mathf.Abs(x - c) <= half && (rows == null || rows[x - c + half] > 0); }
        internal float Top { get { return top - Sink; } } const float Sink = .045f;
        internal const float Most = 4.7f;
        internal bool Spare(Vector2 p) { return !over && Time.time - usedAt > 1.2f && !(Mathf.Abs(foot.x - p.x) < .6f && p.y > top - .35f); }

        internal static SandBlock Make(SiltBody b, Vector2 at, int half)
        {
            var go = new GameObject("Silt sand block", typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects"); var s = go.AddComponent<SandBlock>(); s.body = b; s.half = half; s.c = SandWorld.Cell(at.x);
            int n = (half + Foot) * 2 + 1; s.floor = new float[n]; s.under = new Collider2D[n]; for (int i = 0; i < n; i++) s.Under(i, at);
            float y; W.Tall(s.c, s.floor[n / 2], out y); s.top = y; s.foot = new Vector2((s.c + .5f) * S, y); go.transform.position = s.foot;
            for (int i = 0; i < n; i++) { int x = s.c + i - half - Foot; if (!W.packed.ContainsKey(x)) W.packed[x] = s; }
            if (clear == null) { var t = new Texture2D(4, 4, TextureFormat.RGBA32, false); t.SetPixels32(new Color32[16]); t.Apply(false, false); clear = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 8f, 0, SpriteMeshType.FullRect); } go.GetComponent<SpriteRenderer>().sprite = clear;
            var rb = go.AddComponent<Rigidbody2D>(); rb.useAutoMass = false; rb.mass = 60f; rb.gravityScale = 0f; rb.constraints = RigidbodyConstraints2D.FreezeAll; s.rows = new int[half * 2 + 1]; s.tall = new int[half * 2 + 1]; var b0 = go.AddComponent<BoxCollider2D>(); b0.sharedMaterial = W.mat; b0.enabled = false; s.box.Add(b0); All.Add(s);
            s.ph = go.AddComponent<PhysicalBehaviour>(); s.ph.Properties = Quiet.Stone(); s.ph.SpawnSpawnParticles = false; s.ph.Deletable = false; s.ph.Selectable = false; s.ph.PlaySliderSound = false; s.ph.OverrideShotSounds = new AudioClip[0]; s.ph.OverrideImpactSounds = new AudioClip[0]; go.AddComponent<AudioSourceTimeScaleBehaviour>(); return s;
        }
        void Under(int i, Vector2 at)
        {
            Vector2 o = new Vector2((c + i - half - Foot + .5f) * S, at.y + .4f); floor[i] = at.y; int n = Physics2D.RaycastNonAlloc(o, Vector2.down, ray, 12f, SandWorld.SolidMask); float best = float.MaxValue;
            for (int k = 0; k < n; k++) { var h = ray[k]; if (h.collider.isTrigger || h.distance >= best || SandWorld.Surface(h.collider) || h.collider.GetComponent<LimbBehaviour>() != null || h.rigidbody != null && (h.rigidbody.bodyType != RigidbodyType2D.Static && h.rigidbody.constraints != RigidbodyConstraints2D.FreezeAll)) continue; best = h.distance; floor[i] = h.point.y; under[i] = h.collider; }
            if (best == float.MaxValue) floor[i] = float.NaN;
        }
        float Goal(int i) { int k = Mathf.Abs(i - half - Foot); return foot.y + high * (k <= half ? 1f : .34f * Mathf.Pow(1f - (k - half) / 8f, 2.2f)); }

        internal bool Up(float speed, float dt)
        {
            usedAt = Time.time; float was = high; high = Mathf.Min(Most, high + speed * dt); if (skim == null || next >= skim.Count || tick - skimAt > 9) { skim = W.Skim(foot, (half + Foot + 1) * S); next = 0; skimAt = tick; } bool more = true, any = true; int put = 0;
            while (any && more && put < 90)
            {
                any = false;
                for (int i = 0; i < floor.Length && more; i++)
                {
                    if (float.IsNaN(floor[i])) continue; float t; int x = c + i - half - Foot; W.Tall(x, floor[i], out t); if (t + S * .6f > Goal(i)) continue; Grain g = null;
                    while (next < skim.Count && g == null) { var q = skim[next++]; if (q.live && q.still && q.heap != null && !W.packed.ContainsKey(q.heap.x)) g = q; }
                    if (g != null && Random.value < .25f && next < skim.Count) { var q = skim[next]; if (q.live && q.still) { W.Wake(q); q.v = new Vector2(Mathf.Sign(foot.x - q.p.x) * Random.Range(1.5f, 4.5f), Random.Range(.6f, 2.6f)); } }
                    if (g == null) { if (body == null || body.reserve < 14f) { more = false; break; } g = W.Spawn(foot, Vector2.zero, 2f, SandGrid.Tone(Random.Range(3, 11)), null); if (g == null) { more = false; break; } body.reserve -= 2f; }
                    W.Stack(x, floor[i], under[i], g); put++; any = true;
                }
            }
            Fit(); if (!more) high = Mathf.Max(0f, Mathf.Min(high, top - foot.y + S * .4f)); return more || high > was;
        }
        internal bool Down(float speed, float dt)
        {
            usedAt = Time.time; high = Mathf.Max(0f, high - speed * dt); for (int i = 0; i < floor.Length; i++) { if (float.IsNaN(floor[i])) continue; int x = c + i - half - Foot; float t; for (int k = 0; k < 6; k++) { W.Tall(x, floor[i], out t); if (t - S * .5f <= Goal(i)) break; var g = W.Lid(x, floor[i]); if (g == null) break; Sink1(g); } }
            float a = 0f, b = 0f; { float t; var q = At1(c - half - 3); if (!q.bad) { W.Tall(c - half - 3, q.y, out t); a = t; } q = At1(c + half + 3); if (!q.bad) { W.Tall(c + half + 3, q.y, out t); b = t; } } Fit(); if (high < S || foot.y + high < Mathf.Max(a, b) + S * 1.2f) { Gone(); return false; } return true;
        }
        struct Spot { internal float y; internal Collider2D c; internal bool bad; } readonly Dictionary<int, Spot> spots = new Dictionary<int, Spot>();
        Spot At1(int x)
        {
            Spot s; if (spots.TryGetValue(x, out s)) return s; s.y = foot.y; Vector2 o = new Vector2((x + .5f) * S, foot.y + .5f); int n = Physics2D.RaycastNonAlloc(o, Vector2.down, ray, 12f, SandWorld.SolidMask); float best = float.MaxValue;
            for (int k = 0; k < n; k++) { var h = ray[k]; if (h.collider.isTrigger || h.distance >= best || SandWorld.Surface(h.collider) || h.collider.GetComponent<LimbBehaviour>() != null || h.rigidbody != null && h.rigidbody.bodyType != RigidbodyType2D.Static && h.rigidbody.constraints != RigidbodyConstraints2D.FreezeAll) continue; best = h.distance; s.y = h.point.y; s.c = h.collider; }
            s.bad = best == float.MaxValue || best <= .01f; spots[x] = s; return s;
        }
        void Sink1(Grain g)
        {
            if (Random.value < .06f) { float e = Random.value < .5f ? -1f : 1f; W.Wake(g); g.p = new Vector2(foot.x + e * (half + .8f + Random.value) * S, top - Random.value * .2f); g.v = new Vector2(e * Random.Range(.05f, .35f), -Random.Range(.4f, 1.4f)); return; }
            float best = float.MaxValue; int to = int.MaxValue; for (int s = -1; s < 2; s += 2) for (int d = half + 1; d < half + 30; d++) { int x = c + s * d; var q = At1(x); if (q.bad) break; SandBlock o; if (W.packed.TryGetValue(x, out o) && o != null && !ReferenceEquals(o, this)) break; float t; W.Tall(x, q.y, out t); float k = t + (d - half) * S * .3f + Random.value * S * .4f; if (k < best) { best = k; to = x; } }
            if (to == int.MaxValue) { W.Wake(g); return; } var z = At1(to); W.Stack(to, z.y, z.c, g);
        }
        void Fit()
        {
            if (over) return; int y0 = SandWorld.Cell(foot.y), n = half * 2 + 1; bool same = true, using1 = Time.time - usedAt < .12f;
            for (int k = 0; k < n; k++) { int x = c - half + k, r = 0; while (r < 90 && W.Much(x, y0 + r) >= (W.Here(x, y0 + r + 1) ? .5f : 1.9f)) r++; tall[k] = r; }
            int best = 0; for (int k = 0; k + 2 < n; k++) best = Mathf.Max(best, Mathf.Min(tall[k], Mathf.Min(tall[k + 1], tall[k + 2])));
            for (int k = 0; k < n; k++) { if (tall[k] > best + 1) { W.Loosen(c - half + k, y0 + best + 1, Vector2.down * .3f); tall[k] = best; } else if (Mathf.Abs(tall[k] - best) <= 1) tall[k] = best; if (tall[k] != rows[k]) { same = false; if ((tall[k] > 0) != (rows[k] > 0)) W.Touched(c - half + k); rows[k] = tall[k]; } }
            top = foot.y + best * S; if (!using1) high = Mathf.Min(high, best * S); if (same) return;
            int had = box.Count; nBox = 0; Slab(0, n - 1, 0); for (int i = nBox; i < box.Count; i++) box[i].enabled = false; if (box.Count != had && ph != null) ph.ResetColliderArray();
        }
        void Slab(int a, int b, int from)
        {
            while (a <= b && rows[a] <= from) a++; while (b >= a && rows[b] <= from) b--; if (a > b) return; int m = int.MaxValue; for (int k = a; k <= b; k++) m = Mathf.Min(m, rows[k]);
            if (m > from)
            {
                if (nBox >= box.Count) { var o = gameObject.AddComponent<BoxCollider2D>(); o.sharedMaterial = W.mat; box.Add(o); } var q = box[nBox++]; float lo = from * S - (from > 0 ? Sink : 0f), hi = Mathf.Max(lo + .01f, m * S - Sink);
                q.size = new Vector2((b - a + 1) * S, hi - lo); q.offset = new Vector2(((a + b) * .5f - half) * S, (lo + hi) * .5f); q.enabled = true;
            }
            for (int k = a; k <= b; k++) { if (rows[k] <= m) continue; int e = k; while (e < b && rows[e + 1] > m) e++; Slab(k, e, m); k = e; }
        }
        void Blow(Vector2 p, float r, Vector2 v) { if (over) return; for (int y = SandWorld.Cell(p.y + r); y >= SandWorld.Cell(p.y - r); y--) for (int x = SandWorld.Cell(p.x - r); x <= SandWorld.Cell(p.x + r); x++) if ((new Vector2((x + .5f) * S, (y + .5f) * S) - p).sqrMagnitude < r * r * Random.Range(.7f, 1.2f)) W.Loosen(x, y, v); }
        void Shot(global::Shot s) { Blow(s.point, .07f + Mathf.Min(.16f, s.damage * .001f), s.normal * 2.2f); }
        void ExitShot(global::Shot s) { Blow(s.point, .08f + Mathf.Min(.18f, s.damage * .0011f), s.normal * 4f); }
        void OnFragmentHit(float f) { Blow(new Vector2(foot.x + Random.Range(-.3f, .3f), Random.Range(foot.y, top)), Mathf.Clamp(.12f + f * .04f, .12f, .5f), Random.insideUnitCircle * 4f); }
        void OnCollisionEnter2D(Collision2D q)
        {
            if (over || q.rigidbody == null || q.rigidbody.mass < .02f || Time.time - usedAt < .2f || body != null && body.Mine(q.collider)) return; float v = q.relativeVelocity.magnitude * Mathf.Clamp(q.rigidbody.mass * 2f + .4f, .9f, 3f); if (v < 3.6f) return;
            int n = q.GetContacts(hits); if (n > 0) Blow(hits[0].point, Mathf.Clamp(v * .02f, .08f, .5f), hits[0].normal * -2f);
        }
        void FixedUpdate() { tick++; if (over) return; if (ph != null) ph.Temperature = Mathf.Min(ph.Temperature, 60f); if (tick % 4 != 0 || Time.time - usedAt < .05f) return; Fit(); if (top - foot.y < S * 1.5f && Time.time - usedAt > .6f) Gone(); }
        void Loose() { var L = new List<int>(); foreach (var q in W.packed) if (ReferenceEquals(q.Value, this)) L.Add(q.Key); foreach (int x in L) W.packed.Remove(x); }
        void Gone() { if (over) return; over = true; foreach (var o in box) o.enabled = false; Loose(); All.Remove(this); Destroy(gameObject); }
        void OnDestroy() { All.Remove(this); if (!over && gameObject.scene.isLoaded) { over = true; Loose(); } }
    }

    public class FlyingFist : MonoBehaviour
    {
        SandGrid grid; Rigidbody2D rb; float t; bool over; Vector2 dir; static readonly ContactPoint2D[] hits = new ContactPoint2D[12];
        internal static void Throw(SiltBody b, Vector2 from, Vector2 d, float sand)
        {
            var go = new GameObject("Silt flying fist", typeof(SpriteRenderer), typeof(AudioSourceTimeScaleBehaviour), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects"); var f = go.AddComponent<FlyingFist>(); f.dir = d;
            var g = f.grid = SandGrid.FromArt(Art.Fist, go.transform, 2); g.cost = sand / g.total; g.Fill(); g.sr = go.GetComponent<SpriteRenderer>(); g.sr.sprite = g.MakeSprite(); var r = b.limbs[0].skin; g.sr.sortingLayerID = r.sortingLayerID; g.sr.sortingOrder = r.sortingOrder + 2; g.sr.flipY = d.x < 0f;
            go.transform.position = from + d * .3f; go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            f.rb = go.AddComponent<Rigidbody2D>(); f.rb.useAutoMass = false; f.rb.mass = 1.6f; f.rb.gravityScale = .12f; f.rb.velocity = d * 17f; f.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var L = new List<BoxCollider2D>(); g.Boxes(L, go, 3, SandWorld.Get().mat); foreach (var x in L) foreach (var l in b.limbs) foreach (var c in l.All) if (c != null) Physics2D.IgnoreCollision(x, c, true);
            var p = go.AddComponent<PhysicalBehaviour>(); p.Properties = Quiet.Stone(); p.SpawnSpawnParticles = false; p.OverrideImpactSounds = new AudioClip[0];
        }
        void OnCollisionEnter2D(Collision2D c)
        {
            if (over || c.rigidbody != null && c.rigidbody.mass < .02f) return; int n = c.GetContacts(hits); Vector2 at = n > 0 ? hits[0].point : rb.position; var l = c.collider != null ? c.collider.GetComponent<LimbBehaviour>() : null;
            if (c.rigidbody != null && c.rigidbody.bodyType == RigidbodyType2D.Dynamic) c.rigidbody.velocity += dir * 9f * Mathf.Min(1f, 1.6f / Mathf.Max(.1f, c.rigidbody.mass));
            if (l != null) { Beast.Ouch(l, 16f, at, false); if (Random.value < .35f) l.BreakBone(); } if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(1.2f, at); Burst(3f);
        }
        void Shot(global::Shot s) { Burst(3f); }
        void Burst(float k) { if (over) return; over = true; grid.DropAll(dir * 2f, k, null, .4f); Destroy(gameObject); }
        void FixedUpdate() { t += Time.fixedDeltaTime; if (t > 1.3f) Burst(.8f); else if (!over && Random.value < .3f) { int i = Random.Range(0, grid.have.Length); if (grid.have[i]) grid.Eject(i, dir * 2f + Random.insideUnitCircle, null, 0f); } }
        void LateUpdate() { grid.Flush(); }
        void OnDestroy() { if (grid != null) grid.Free(); }
    }

    public class SandStorm : MonoBehaviour
    {
        const int N = 420; const float Wide = 9f, High = 4.6f; SiltBody body; float t, dir; Vector2 mid; readonly Vector2[] p = new Vector2[N]; readonly float[] s = new float[N]; Mesh mesh; readonly Vector3[] vs = new Vector3[N * 4]; readonly Color32[] cs = new Color32[N * 4]; SpriteRenderer haze; Texture2D tex; static readonly Collider2D[] near = new Collider2D[128]; int tick;
        internal static SandStorm Make(SiltBody b, float dir)
        {
            var go = new GameObject("Silt storm", typeof(Optout)); go.layer = LayerMask.NameToLayer("Debris"); var q = go.AddComponent<SandStorm>(); q.body = b; q.dir = dir; Vector2 f; q.mid = SiltBody.Floor(b.Centre, out f) ? f : b.Centre;
            for (int i = 0; i < N; i++) { q.p[i] = new Vector2(Random.Range(-Wide, Wide), Random.Range(0f, High)); q.s[i] = Random.Range(5f, 13f); Color32 c = SandWorld.Linear(SandGrid.Tone(Random.Range(4, 12))); for (int k = 0; k < 4; k++) q.cs[i * 4 + k] = c; }
            q.mesh = SandWorld.Quads(go, N, b.limbs[0].skin.sortingLayerID, b.limbs[0].skin.sortingOrder + 40);
            const int W = 160, H = 64; var h = new GameObject("haze", typeof(Optout)); h.transform.SetParent(go.transform, false); q.haze = Pix.Picture(h, W, H, out q.tex); q.haze.sortingLayerID = b.limbs[0].skin.sortingLayerID; q.haze.sortingOrder = b.limbs[0].skin.sortingOrder + 39;
            var px = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float e = Mathf.Min(1f, Mathf.Min(x, W - 1 - x) / 34f) * Mathf.Min(1f, (H - y) / 40f), n = .62f + .22f * Mathf.Sin(x * .16f + y * .21f) + .16f * Mathf.Sin(x * .07f - y * .33f); px[y * W + x] = new Color32(196, 156, 96, (byte)(135f * e * n)); }
            q.tex.SetPixels32(px); q.tex.Apply(false, false); h.transform.localScale = new Vector3(Wide * 2f / W, High / H, 1f); return q;
        }
        float Power { get { return Mathf.Clamp01(t * .8f) * Mathf.Clamp01((12f - t) * .7f); } }
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; t += dt; tick++; if (t > 12f || body == null) { Destroy(gameObject); return; } float k = Power; if (tick % 3 != 0) return;
            int n = Physics2D.OverlapAreaNonAlloc(mid + new Vector2(-Wide, -.5f), mid + new Vector2(Wide, High), near, SandWorld.SolidMask);
            for (int i = 0; i < n; i++)
            {
                var r = near[i].attachedRigidbody; if (r == null || r.bodyType != RigidbodyType2D.Dynamic || near[i].isTrigger) continue; var l = near[i].GetComponent<LimbBehaviour>(); if (l != null && l.Person != null && l.Person.GetComponent<SiltBody>() != null) continue;
                r.AddForce(new Vector2(dir * (7f + 4f * Mathf.Sin(t * 2.3f)), .4f) * Mathf.Min(r.mass, 1.5f) * 3f * k); if (l == null || l.Person == null) continue;
                if (Random.value < .05f * k) { l.SkinMaterialHandler.AddDamagePoint(DamageType.Blunt, (Vector2)l.transform.position + Random.insideUnitCircle * .12f, 5f); l.Damage(l.InitialHealth * .004f); }
                if (l.gameObject.name.Contains("Head")) { l.Person.OxygenLevel = Mathf.Max(.25f, l.Person.OxygenLevel - .02f * k); l.Person.AddPain(.05f); }
            }
        }
        void LateUpdate()
        {
            float dt = Time.deltaTime, k = Power; haze.color = new Color(1f, 1f, 1f, k); haze.transform.position = mid + new Vector2(0f, High * .5f); const float r = ModAPI.PixelSize * .5f;
            for (int i = 0; i < N; i++)
            {
                p[i].x += dir * s[i] * dt; p[i].y += Mathf.Sin(t * 3f + i) * .7f * dt; if (p[i].x * dir > Wide) p[i] = new Vector2(-Wide * dir, Random.Range(0f, High)); if (p[i].y < 0f) p[i].y = .02f; Vector2 q = mid + p[i]; int a = i * 4; float len = r * (1f + s[i] * .22f), y = i > N * k ? 0f : r;
                vs[a] = new Vector3(q.x - len, q.y - y, 0f); vs[a + 1] = new Vector3(q.x - len, q.y + y, 0f); vs[a + 2] = new Vector3(q.x + len, q.y + y, 0f); vs[a + 3] = new Vector3(q.x + len, q.y - y, 0f);
            }
            mesh.vertices = vs; mesh.colors32 = cs;
        }
        void OnDestroy() { if (mesh != null) Destroy(mesh); if (tex != null) Destroy(tex); }
    }
}
