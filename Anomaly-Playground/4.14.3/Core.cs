
using UnityEngine;

namespace SiltMod
{
    public class SiltCore : MonoBehaviour
    {
        static readonly string[] Lump = { "..bb...", ".bdecb.", "bdfgfdb", "cegygeb", ".dfgfec", ".bdeddb", "..bcb.." };
        SiltBody body; SpriteRenderer sr, halo; Texture2D tex; static Texture2D soft; readonly Color32[] px = new Color32[49]; LightSprite lamp; int hurtWas; float shown, warm, through = 1f; int last = -1; Vector2 at;
        internal static void Make(SiltBody b)
        {
            var g = new GameObject("Silt core", typeof(Optout)); var c = g.AddComponent<SiltCore>(); c.body = b; c.sr = Pix.Picture(g, 7, 7, out c.tex); var like = b.limbs[0].skin; c.sr.sortingLayerID = like.sortingLayerID; c.sr.sortingOrder = SandWorld.Get().sortOrder + 4;
            var h = new GameObject("glow", typeof(SpriteRenderer), typeof(Optout)); h.transform.SetParent(g.transform, false); c.halo = h.GetComponent<SpriteRenderer>(); if (soft == null) { const int N = 25; soft = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; var p = new Color32[N * N]; for (int i = 0; i < p.Length; i++) { float x = i % N - 12f, y = i / N - 12f, d = Mathf.Sqrt(x * x + y * y) / 12.5f; p[i] = new Color32(255, 255, 255, (byte)(d >= 1f ? 0 : 255f * Mathf.Floor((1f - d) * (1f - d) * 9f) / 9f)); } soft.SetPixels32(p); soft.Apply(false, false); }
            c.halo.sprite = Sprite.Create(soft, new Rect(0, 0, 25, 25), new Vector2(.5f, .5f), 1f, 0, SpriteMeshType.FullRect); c.halo.sortingLayerID = c.sr.sortingLayerID; c.halo.sortingOrder = c.sr.sortingOrder - 1; c.at = b.heap; g.transform.localScale = Vector3.one * ModAPI.PixelSize; c.sr.enabled = c.halo.enabled = false;
        }
        void LateUpdate()
        {
            if (body == null) { Destroy(gameObject); return; } bool rising = body.mode == Mode.Rising, clear = body.Clear1, want = rising || body.Cored || clear; Vector2 to = rising ? body.Inside : clear ? (Vector2)body.Rib.transform.position : body.heap; if (shown <= 0f) at = to; at = rising ? Vector2.MoveTowards(at, to, Time.deltaTime * Mathf.Clamp((to - at).magnitude * 9f, .5f, 4f)) : body.mode == Mode.Whole && !clear ? at : to; body.coreAt = at;
            int order1 = SandWorld.Get().sortOrder + 4; if (clear) order1 = body.Rib.skin.sortingOrder; else if (rising && body.Pushed) order1 = SandWorld.Get().sortOrder - 1; else if (rising || body.mode == Mode.Whole) { order1 = int.MaxValue; foreach (var l in body.limbs) order1 = Mathf.Min(order1, l.skin.sortingOrder); order1--; } if (sr.sortingOrder != order1) { sr.sortingOrder = order1; halo.sortingOrder = rising || body.mode == Mode.Whole ? SandWorld.Get().sortOrder + 4 : order1 - 1; } through = Mathf.MoveTowards(through, clear ? .85f : rising && !body.Pushed || body.mode == Mode.Whole ? .4f : rising ? .75f : 1f, Time.deltaTime * 2f);
            shown = Mathf.MoveTowards(shown, want ? 1f : 0f, Time.deltaTime * (want ? 7f : body.mode == Mode.Whole ? 1.1f : 5f)); bool on = shown > .01f; if (sr.enabled != on) sr.enabled = halo.enabled = on; if (!on) { if (lamp != null) { Destroy(lamp.gameObject); lamp = null; } return; }
            bool held = body.Carried, faint = body.Short && !held; warm = Mathf.MoveTowards(warm, held || body.Pointed ? 1f : 0f, Time.deltaTime * 6f); var mk = body.mind; bool off = mk != null && mk.Out, low = mk != null && mk.stage == 4 && !held, hid = mk != null && mk.buried, wild = mk != null && mk.Scared; float s = Time.time * (held ? 1.7f : wild ? 2.1f : low ? .4f : faint ? .55f : .95f), u = s - Mathf.Floor(s), beat = Mathf.Max(Bump(u, .12f), Bump(u, .32f) * .7f), lit = Mathf.Clamp01((faint ? .28f : .5f) + beat * .5f + warm * .35f) * (off ? .06f : low ? .3f : hid ? .4f : 1f); int hurt = mk == null ? 0 : mk.hp < 25f ? 3 : mk.hp < 50f ? 2 : mk.hp < 76f ? 1 : 0; if (hurt != hurtWas) { hurtWas = hurt; last = -1; }
            float size0 = ModAPI.PixelSize * Mathf.Clamp(body.size, .8f, 1.5f); int step = Mathf.RoundToInt(lit * 12f); if (clear) { last = -2; Paint(step / 12f); Mask(size0); tex.SetPixels32(px); tex.Apply(false, false); } else if (step != last) { last = step; Paint(step / 12f); }
            float size = ModAPI.PixelSize * Mathf.Clamp(body.size, .8f, 1.5f); transform.position = new Vector3(at.x, at.y, clear ? -.01f : 0f); transform.localScale = new Vector3(size, size, 1f); transform.rotation = Quaternion.Euler(0f, 0f, -body.heap.x * 260f * (rising || clear ? 0f : 1f)); halo.transform.localScale = Vector3.one * (.95f + beat * .22f + warm * .25f);
            sr.color = new Color(1f, 1f, 1f, shown); halo.color = new Color(1f, .62f, .24f, shown * lit * .55f * through); if (lamp == null) lamp = ModAPI.CreateLight(transform, new Color(1f, .6f, .26f, 1f), 1.1f, 0f); if (lamp != null) lamp.Brightness = shown * lit * .7f;
        }
        static readonly int[] Cracks = { 17, 25, 32, 23, 30, 38, 11, 19, 26 };
        static float Bump(float u, float c) { float d = (u - c) / .075f; return Mathf.Exp(-d * d); }
        void Mask(float s) { var l = body.Rib; for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) { int i = y * 7 + x; if (px[i].a == 0) continue; Vector2 c = l.grid.ToCell(at + new Vector2(x - 3, y - 3) * s); if (!l.grid.Pane(Mathf.FloorToInt(c.x), Mathf.FloorToInt(c.y))) { px[i].a = 0; continue; } px[i] = Color32.Lerp(px[i], new Color32(158, 200, 184, 255), .22f); } }
        void Paint(float k)
        {
            Color32 hot = new Color32(255, 214, 140, 255), glow = new Color32(240, 140, 52, 255), cold = new Color32(96, 60, 30, 255);
            for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) { char c = Lump[y][x]; Color32 q = new Color32(0, 0, 0, 0); if (c == 'y') q = Color32.Lerp(glow, hot, k); else if (c == 'g') q = Color32.Lerp(cold, hot, k * .9f); else if (c == 'f') q = Color32.Lerp(new Color32(82, 52, 28, 255), glow, k * .8f); else if (c == 'e') q = Color32.Lerp(new Color32(72, 48, 27, 255), glow, k * .45f); else if (c != '.') q = c == 'b' ? new Color32(44, 30, 18, 255) : c == 'c' ? new Color32(58, 40, 23, 255) : new Color32(70, 48, 27, 255); px[(6 - y) * 7 + x] = q; }
            for (int i = 0; i < hurtWas * 3; i++) { int c = Cracks[i]; if (px[c].a > 0) px[c] = Color32.Lerp(new Color32(20, 12, 8, 255), hot, i % 3 == 1 ? k : 0f); }
            tex.SetPixels32(px); tex.Apply(false, false);
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }
}
