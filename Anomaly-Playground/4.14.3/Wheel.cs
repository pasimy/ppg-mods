
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class PowerWheel : MonoBehaviour
    {
        const int W = 306, H = 214, CX = W / 2, CY = 98; static PowerWheel me; internal static bool Open { get { return me != null; } }
        struct Item { internal int s, k; internal string name, note; internal float a0, a1, r0, r1; }
        IPowers body; int slot; Transform on; float up; System.Action<int, int> then; readonly List<Item> items = new List<Item>(); SpriteRenderer sr; Texture2D tex; readonly Color32[] px = new Color32[W * H]; int hot = -1, drawn = -99; bool blocked, moved, held; float opened; Vector2 at, from; string title;

        internal static void Show(IPowers b, int slot, Transform on, float up = .12f, int first = 0, int count = 99, System.Action<int, int> then = null, int[] more = null)
        {
            Shut(); SandWord.Hush(); if (b == null || !b.Here || Global.main == null || PowerMenu.Open) return; Drop(); var names = b.Names; bool all = slot < 0; if (!all && slot >= names.Length) return;
            var go = new GameObject("Silt wheel", typeof(Optout)); var w = me = go.AddComponent<PowerWheel>(); w.body = b; w.slot = slot; w.on = on; w.up = up; w.then = then; w.opened = Time.unscaledTime; w.held = true; w.title = all ? b.Title : then != null ? "Core" : b.Parts[slot];
            for (int s = 0; s < names.Length; s++) { if (!all && s != slot) continue; for (int k = all ? 0 : first; k < names[s].Length && k < first + count; k++) w.items.Add(new Item { s = s, k = k, name = names[s][k], note = b.Notes[s][k] }); }
            if (more != null) for (int i = 0; i + 1 < more.Length; i += 2) w.items.Insert(i / 2, new Item { s = more[i], k = more[i + 1], name = more[i + 1] == 0 ? "Get up" : names[more[i]][more[i + 1]], note = more[i + 1] == 0 ? "Builds himself back up out of the sand" : b.Notes[more[i]][more[i + 1]] });
            if (w.items.Count == 0) { Destroy(go); me = null; return; } w.Lay();
            w.sr = Pix.Picture(go, W, H, out w.tex); w.sr.sortingLayerID = b.Like.sortingLayerID; w.sr.sortingOrder = 31000; Global.main.AddUiBlocker(); w.blocked = true;
            w.from = w.at = Global.main.MousePosition; w.Place(); w.Draw();
        }
        internal static void Drop() { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; var t = c != null ? c.CurrentTool : null; if (t == null || t.ActiveSingleSelected == null) return; t.OnDeselect(); t.ActiveSingleSelected = null; }
        internal static void Shut() { if (me == null) return; me.Free(); Destroy(me.gameObject); me = null; }
        void Free() { if (blocked && Global.main != null) Global.main.RemoveUiBlocker(); blocked = false; }

        void Lay()
        {
            int n = items.Count, inner = n <= 10 ? n : Mathf.Clamp(Mathf.RoundToInt(n * .36f), 4, 10);
            for (int i = 0; i < n; i++) { var q = items[i]; bool one = i < inner; int m = one ? inner : n - inner, j = one ? i : i - inner; float step = 6.28318f / m; q.a0 = (j - .5f) * step; q.a1 = (j + .5f) * step; q.r0 = one ? 25f : 61f; q.r1 = n <= 10 ? 84f : one ? 60f : 96f; items[i] = q; }
        }
        void Place()
        {
            float s = Pix.Scale(360f); transform.localScale = new Vector3(s, s, 1f); var c = Camera.main; Vector2 p = at - new Vector2(0f, (H * .5f - CY) * s);
            if (c != null) { float hh = c.orthographicSize, hw = hh * Screen.width / Mathf.Max(1f, Screen.height); Vector2 o = c.transform.position; p.x = hw > 100f * s ? Mathf.Clamp(p.x, o.x - hw + 100f * s, o.x + hw - 100f * s) : o.x; p.y = hh > H * .5f * s ? Mathf.Clamp(p.y, o.y - hh + H * .5f * s, o.y + hh - H * .5f * s) : o.y; }
            transform.position = p;
        }
        static float Turn(float x, float y) { float a = Mathf.Atan2(x, y); return a < 0f ? a + 6.28318f : a; }
        int Find(float x, float y, bool far)
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Turn(x, y); if (r < 24f) return -1; int best = -1;
            for (int i = 0; i < items.Count; i++) { var q = items[i]; bool last = i == items.Count - 1 || q.r1 > 61f; if (r < q.r0 - 1f || r > q.r1 + (last && far ? 60f : 0f)) continue; if (a >= q.a0 && a < q.a1 || a - 6.28318f >= q.a0 && a - 6.28318f < q.a1) best = i; }
            return best;
        }
        Vector2 Mouse { get { Vector2 p = transform.InverseTransformPoint(Global.main.MousePosition); return new Vector2(p.x, p.y - (H * .5f - CY)); } }

        void Draw()
        {
            if (hot == drawn) return; drawn = hot;
            Color32 none = new Color32(0, 0, 0, 0), back = new Color32(15, 12, 9, 236), dim = new Color32(168, 138, 94, 255), lit = new Color32(236, 206, 146, 255), sand = new Color32(204, 166, 104, 255), ink = new Color32(26, 18, 10, 255), low = new Color32(40, 31, 20, 236), was = new Color32(74, 56, 32, 240);
            if (body.Dark) { back = new Color32(9, 9, 12, 238); dim = new Color32(136, 142, 162, 255); lit = new Color32(214, 220, 236, 255); sand = new Color32(150, 158, 184, 255); ink = new Color32(8, 8, 12, 255); low = new Color32(27, 29, 38, 238); was = new Color32(56, 60, 78, 240); }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float u = x + .5f - CX, v = CY - y - .5f, r = Mathf.Sqrt(u * u + v * v); Color32 c = none; if (r < 98f) { int i = Find(u, v, false); if (r < 23f) c = back; else if (i >= 0) { var q = items[i]; float a = Turn(u, v); if (a > q.a1) a -= 6.28318f; float gap = items.Count > 1 ? Mathf.Min(a - q.a0, q.a1 - a) * r : 9f; bool edge = gap < 1f || r > q.r1 - 1f || r < q.r0; bool pick = body.Picked(q.s) == q.k; c = edge ? back : i == hot ? sand : body.IsOn(q.s, q.k) || pick ? was : low; } }
                    px[(H - 1 - y) * W + x] = c;
                }
            for (int i = 0; i < items.Count; i++)
            {
                var q = items[i]; float a = (q.a0 + q.a1) * .5f, r = items.Count <= 10 ? 57f : q.r0 < 40f ? 44f : 80f; if (items.Count == 1) a = 0f; int x = CX + Mathf.RoundToInt(Mathf.Sin(a) * r), y = CY - Mathf.RoundToInt(Mathf.Cos(a) * r);
                var col = i == hot ? ink : body.Picked(q.s) == q.k ? lit : dim; var words = q.name.Split(' '); var rows = new List<string>(); foreach (var one in words) if (rows.Count > 0 && Pix.Wide(rows[rows.Count - 1] + " " + one) <= 30) rows[rows.Count - 1] += " " + one; else rows.Add(one);
                int y0 = y - (rows.Count * 7 - 2) / 2; for (int k = 0; k < rows.Count; k++) Pix.Text(px, W, H, x - Pix.Wide(rows[k]) / 2, y0 + k * 7, rows[k], col);
            }
            int ty = CY - 2; foreach (var part in title.Split(' ')) { Pix.Text(px, W, H, CX - Pix.Wide(part) / 2, ty - (title.IndexOf(' ') > 0 ? 4 : 0), part, lit); ty += 7; }
            string say = hot >= 0 ? items[hot].note : "Click one, or hold the key, point and let go"; int wide = Mathf.Min(W, Pix.Wide(say) + 8); Pix.Box(px, W, H, CX - wide / 2, H - 13, wide, 11, back); Pix.Text(px, W, H, CX - wide / 2 + 4, H - 10, say, hot >= 0 ? lit : dim);
            tex.SetPixels32(px); tex.Apply(false, false);
        }

        void LateUpdate()
        {
            if (body == null || !body.Here || Global.main == null || Global.main.GetPausedMenu()) { Shut(); return; }
            Place(); float s = transform.localScale.x, t = Time.unscaledTime - opened; if (((Vector2)Global.main.MousePosition - from).magnitude > 5f * s) moved = true; Vector2 p = Mouse; hot = moved ? Find(p.x, p.y, true) : -1; Draw();
            if (held && !SiltKeys.Held(1)) { held = false; if (t > .2f && hot >= 0) { Take(false); return; } }
            if (t < .1f) return; if (!held && SiltKeys.Down(1) || SiltKeys.Down(2)) { Shut(); return; }
            bool l = Input.GetMouseButtonDown(0), r = Input.GetMouseButtonDown(1); if (!l && !r) return; if (hot < 0) { Shut(); return; } Take(r);
        }
        void Take(bool use)
        {
            var q = items[hot]; var b = body; var o = on; float u = up; var act = then; Shut(); if (!b.Here) return; if (act == null || q.s == slot) b.Choose(q.s, q.k); if (act != null) { act(q.s, q.k); return; } if (o != null) SandWord.Say(q.name, o, b.Like, u); if (use) b.Fire(q.s);
        }
        void OnDestroy() { Free(); if (tex != null) Destroy(tex); if (me == this) me = null; }
    }
}
