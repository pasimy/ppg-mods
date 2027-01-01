
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class SiltJar : MonoBehaviour
    {
        const int W = 22, H = 30; const float Px = ModAPI.PixelSize; SpriteRenderer sr; Texture2D tex; PhysicalBehaviour ph; Rigidbody2D rb; BoxCollider2D foot; SiltBody.CoreMind held; Vector2 at, v; float shut, openT, hp = 3f, drawn = -9f; bool gone; readonly Color32[] px = new Color32[W * H]; static readonly ContactPoint2D[] hit = new ContactPoint2D[4];
        internal bool Full { get { return held != null; } }
        internal static void Dress(GameObject go) { foreach (var c in go.GetComponents<Collider2D>()) { c.enabled = false; Destroy(c); } go.name = "Containment jar"; go.AddComponent<SiltJar>().Begin(); }
        void Begin()
        {
            sr = GetComponent<SpriteRenderer>(); ph = GetComponent<PhysicalBehaviour>(); rb = GetComponent<Rigidbody2D>(); tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; Draw(); sr.sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); sr.sortingOrder += 6;
            Wall(new Vector2(-9.5f, 0f), new Vector2(3f, 30f)); Wall(new Vector2(9.5f, 0f), new Vector2(3f, 30f)); Wall(new Vector2(0f, 13f), new Vector2(22f, 4f)); foot = Wall(new Vector2(0f, -13.5f), new Vector2(18f, 3f)); foot.enabled = false; if (rb != null) { rb.useAutoMass = false; rb.mass = .45f; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; }
            if (ph != null) { var g = ModAPI.FindPhysicalProperties("Glass"); if (g != null) ph.Properties = g; ph.ResetColliderArray(); ph.BakeColliderGridPoints(); if (ph.ContextMenuOptions != null) ph.ContextMenuOptions.Buttons.Add(new ContextMenuButton("siltJar", () => held != null ? "Open the jar" : "Shut by itself: " + (openT > 1e6f ? "off" : "on"), "Lets the core out, or stops the jar from closing over it", new UnityEngine.Events.UnityAction[] { () => { if (held != null) Open(); else openT = openT > 1e6f ? 0f : 1e9f; } })); }
        }
        BoxCollider2D Wall(Vector2 p, Vector2 s) { var b = gameObject.AddComponent<BoxCollider2D>(); b.offset = p * Px; b.size = s * Px; return b; }
        void Use(ActivationPropagation a) { if (held != null) Open(); }

        void FixedUpdate()
        {
            shut = Mathf.MoveTowards(shut, held != null ? 1f : 0f, Time.fixedDeltaTime * 6f); if (held != null || gone || Time.time < openT) return;
            foreach (var m in SandWorld.Men) { if (m == null || m.mode != Mode.Heap || m.Moving && !m.Carried) continue; var k = m.Thinker; if (k.jar != null || k.dead) continue; Vector2 p = Local(m.heap); if (Mathf.Abs(p.x) > 7.4f || p.y > 10.5f || p.y < -12.5f) continue; Shut(k, m); return; }
        }
        Vector2 Local(Vector2 w) { return (Vector2)transform.InverseTransformPoint(w) / Px; }
        void Shut(SiltBody.CoreMind k, SiltBody m)
        {
            held = k; k.jar = this; k.fear = k.trap = 0f; k.stage = 0; k.buried = false; at = Local(m.heap); at.y = Mathf.Max(at.y, -9f); v = Vector2.zero; foot.enabled = true; m.stay = true; m.Unhand(); Fx.Shake(1.6f, transform.position); Foley.Play("glass", .5f, 1.5f); Foley.Play("metal", 1f, 1.1f); Fx.Ring(transform.position, .7f, new Color(.7f, .86f, .95f, .6f), .3f); SandWord.Say("Contained", transform, sr, .5f);
        }
        internal void Keep(SiltBody.CoreMind k, float dt)
        {
            Vector2 g = transform.InverseTransformDirection(Physics2D.gravity * 1f); v += g / Px * dt * .7f; if (k.on && !k.Out && at.y < -8f && Random.value < .02f) { v = new Vector2(Random.Range(-1f, 1f) * 260f, Random.Range(120f, 330f)); } at += v * dt; float lx = 5.5f, lo = -9.5f, hi = 8.5f; bool knock = false;
            if (Mathf.Abs(at.x) > lx) { knock |= Mathf.Abs(v.x) > 90f; if (rb != null && Mathf.Abs(v.x) > 90f) rb.AddForce((Vector2)transform.right * Mathf.Sign(at.x) * .05f, ForceMode2D.Impulse); at.x = Mathf.Sign(at.x) * lx; v.x *= -.45f; } if (at.y < lo) { at.y = lo; v.y *= -.3f; v.x *= .8f; } if (at.y > hi) { knock |= v.y > 90f; at.y = hi; v.y *= -.4f; } if (knock) Foley.Play("tap-glass", .5f, Random.Range(.9f, 1.3f)); var b = k.Of; b.heap = transform.TransformPoint(at * Px); b.coreV = Vector2.zero;
        }
        internal void Open()
        {
            if (held == null) return; var k = held; held = null; k.jar = null; foot.enabled = false; openT = Time.time + 3f; Foley.Play("metal", .8f, 1.3f); var b = k.Of; if (b != null) { b.heap = transform.TransformPoint(new Vector2(at.x, at.y) * Px); b.coreV = Vector2.zero; b.stay = false; b.Restart(); k.Fright(b.heap, 3f, null); }
        }
        void Smash(Vector2 p) { if (gone) return; gone = true; Open(); var cols = new[] { new Color32(196, 222, 230, 255), new Color32(150, 186, 198, 255), new Color32(232, 244, 248, 255) }; for (int i = 0; i < 5; i++) Fx.Burst(transform.TransformPoint(new Vector3(Random.Range(-8f, 8f), Random.Range(-12f, 12f), 0f) * Px), 9, cols, 3.4f, .7f); Foley.Play("glass", 1f, .9f); Fx.Shake(2f, p); Destroy(gameObject); }
        void Shot(global::Shot s) { hp -= 1f; Fx.Burst(s.point, 5, new[] { new Color32(214, 234, 240, 255) }, 2f, .4f); drawn = -9f; if (hp <= 0f) Smash(s.point); }
        void OnFragmentHit(float f) { hp -= .4f + f * .12f; if (hp <= 0f) Smash(transform.position); }
        void OnCollisionEnter2D(Collision2D c) { if (gone || c.relativeVelocity.magnitude < 11f || c.GetContacts(hit) == 0) return; hp -= c.relativeVelocity.magnitude > 17f ? 3f : 1f; drawn = -9f; if (hp <= 0f) Smash(hit[0].point); else Foley.Play("tap-glass", 1f, .8f); }
        void OnDestroy() { if (!gone) { gone = true; if (gameObject.scene.isLoaded) Open(); else if (held != null) held.jar = null; } if (tex != null) Destroy(tex); }
        void LateUpdate() { float key = Mathf.Round(shut * 6f) + hp * 10f; if (key != drawn) { drawn = key; Draw(); } }

        void Draw()
        {
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0); Color32 rim = new Color32(196, 222, 228, 190), glass = new Color32(150, 190, 200, 46), lit = new Color32(236, 248, 252, 170), dark = new Color32(70, 98, 108, 150), steel = new Color32(116, 118, 122, 255), top = new Color32(170, 172, 176, 255), low = new Color32(58, 60, 66, 255), red = new Color32(176, 58, 40, 255), green = new Color32(116, 214, 120, 255);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; bool side = x == 0 || x == W - 1; if (y >= H - 4) { if ((y == H - 1 || y == H - 4) && side) continue; px[i] = y == H - 1 ? top : y == H - 4 ? low : x % 3 == 0 ? low : steel; continue; } if (x < 2 || x > W - 3) { px[i] = x == 0 ? dark : x == W - 1 ? dark : rim; continue; } px[i] = glass; if (x == 4 && y > 6 && y < H - 8) px[i] = lit; if (x == 6 && y > 14 && y < H - 9) px[i] = new Color32(236, 248, 252, 90);
                }
            int wide = Mathf.RoundToInt((W - 2) * .5f * shut); for (int y = 0; y < 3; y++) for (int x = 1; x < W - 1; x++) { bool inn = x <= wide || x >= W - 1 - wide; if (y == 0 && (x < 2 || x > W - 3) || inn && wide > 0) px[y * W + x] = y == 2 ? top : y == 0 ? low : steel; } px[(H - 2) * W + W / 2] = px[(H - 2) * W + W / 2 - 1] = held != null ? green : red;
            if (hp < 3f) { var r = new System.Random(5); int n = hp < 1.5f ? 3 : 1; for (int k = 0; k < n; k++) { int x = 5 + r.Next(12), y = 6 + r.Next(16); for (int q = 0; q < 9; q++) { x += r.Next(3) - 1; y += r.Next(2); if (x > 1 && x < W - 2 && y > 2 && y < H - 4) px[y * W + x] = new Color32(240, 250, 252, 220); } } }
            tex.SetPixels32(px); tex.Apply(false, false);
        }
    }
}
