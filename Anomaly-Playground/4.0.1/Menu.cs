
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public static class Pix
    {
        static readonly Dictionary<char, string> F = new Dictionary<char, string>
        {
            {'A',".#./#.#/###/#.#/#.#"},{'B',"##./#.#/##./#.#/##."},{'C',".##/#../#../#../.##"},{'D',"##./#.#/#.#/#.#/##."},{'E',"###/#../##./#../###"},{'F',"###/#../##./#../#.."},
            {'G',".##/#../#.#/#.#/.##"},{'H',"#.#/#.#/###/#.#/#.#"},{'I',"#/#/#/#/#"},{'J',"..#/..#/..#/#.#/.#."},{'K',"#.#/#.#/##./#.#/#.#"},{'L',"#../#../#../#../###"},
            {'M',"#...#/##.##/#.#.#/#...#/#...#"},{'N',"#..#/##.#/#.##/#..#/#..#"},{'O',"###/#.#/#.#/#.#/###"},{'P',"###/#.#/###/#../#.."},{'Q',"###/#.#/#.#/###/..#"},{'R',"##./#.#/##./#.#/#.#"},
            {'S',".##/#../.#./..#/##."},{'T',"###/.#./.#./.#./.#."},{'U',"#.#/#.#/#.#/#.#/###"},{'V',"#.#/#.#/#.#/#.#/.#."},{'W',"#...#/#...#/#.#.#/##.##/#...#"},{'X',"#.#/#.#/.#./#.#/#.#"},
            {'Y',"#.#/#.#/.#./.#./.#."},{'Z',"###/..#/.#./#../###"},
            {'0',"###/#.#/#.#/#.#/###"},{'1',".#./##./.#./.#./###"},{'2',"##./..#/.#./#../###"},{'3',"##./..#/.#./..#/##."},{'4',"#.#/#.#/###/..#/..#"},{'5',"###/#../##./..#/##."},
            {'6',".##/#../###/#.#/###"},{'7',"###/..#/.#./.#./.#."},{'8',"###/#.#/###/#.#/###"},{'9',"###/#.#/###/..#/##."},
            {'.',"././././#"},{',',"../../../.#/#."},{':',"./#/./#/."},{'-',".../.../###/.../..."},{'/',"..#/..#/.#./#../#.."},{'+',".../.#./###/.#./..."},{'%',"#.#/..#/.#./#../#.#"},{'\'',"#/#/././."},{'!',"#/#/#/./#"},{'?',"##./..#/.#./.../.#."},
        };
        internal static int Wide(string s) { int n = 0; foreach (char c in s.ToUpperInvariant()) n += Adv(c); return Mathf.Max(0, n - 1); }
        static int Adv(char c) { string f; return F.TryGetValue(c, out f) ? f.IndexOf('/') + 1 : 3; }

        internal static void Text(Color32[] px, int w, int h, int x, int y, string s, Color32 col)
        {
            foreach (char c in s.ToUpperInvariant())
            {
                string f;
                if (F.TryGetValue(c, out f))
                {
                    int cx = 0, cy = 0;
                    foreach (char d in f) { if (d == '/') { cy++; cx = 0; continue; } if (d == '#') Dot(px, w, h, x + cx, y + cy, col); cx++; }
                }
                x += Adv(c);
            }
        }
        internal static void Dot(Color32[] px, int w, int h, int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) px[(h - 1 - y) * w + x] = c; }
        internal static void Box(Color32[] px, int w, int h, int x, int y, int bw, int bh, Color32 c) { for (int j = 0; j < bh; j++) for (int i = 0; i < bw; i++) Dot(px, w, h, x + i, y + j, c); }
        internal static void Edge(Color32[] px, int w, int h, int x, int y, int bw, int bh, Color32 c)
        {
            for (int i = 0; i < bw; i++) { Dot(px, w, h, x + i, y, c); Dot(px, w, h, x + i, y + bh - 1, c); }
            for (int j = 0; j < bh; j++) { Dot(px, w, h, x, y + j, c); Dot(px, w, h, x + bw - 1, y + j, c); }
        }
        internal static SpriteRenderer Picture(GameObject go, int w, int h, out Texture2D tex)
        {
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 1f, 0, SpriteMeshType.FullRect);
            return sr;
        }
        internal static float Scale(float lines) { var c = Camera.main; if (c == null) return ModAPI.PixelSize; float h = Mathf.Max(1, Screen.height); return c.orthographicSize * 2f / h * Mathf.Max(1f, Mathf.Round(h / lines)); }
    }

    public class SandWord : MonoBehaviour
    {
        SpriteRenderer sr; Texture2D tex; Transform on; float born, up; static SandWord last;
        internal static void Say(string s, Transform on, SpriteRenderer like, float up = .35f)
        {
            if (last != null) Destroy(last.gameObject);
            var go = new GameObject("Silt word", typeof(Optout)); var w = last = go.AddComponent<SandWord>(); w.on = on; w.up = up; w.born = Time.unscaledTime;
            int W = Pix.Wide(s) + 6, H = 11; w.sr = Pix.Picture(go, W, H, out w.tex); var px = new Color32[W * H];
            Pix.Box(px, W, H, 0, 0, W, H, new Color32(16, 12, 8, 225)); Pix.Edge(px, W, H, 0, 0, W, H, new Color32(110, 82, 46, 255)); Pix.Text(px, W, H, 3, 3, s, new Color32(236, 206, 146, 255));
            w.tex.SetPixels32(px); w.tex.Apply(false, false);
            if (like != null) w.sr.sortingLayerID = like.sortingLayerID; w.sr.sortingOrder = 30000; w.LateUpdate();
        }
        void LateUpdate()
        {
            float a = Time.unscaledTime - born; if (a > 1.5f) { Destroy(gameObject); return; }
            float s = Pix.Scale(260f); transform.localScale = new Vector3(s, s, 1f);
            if (on != null) transform.position = (Vector2)on.position + new Vector2(0f, up + s * (8f + a * 10f));
            sr.color = new Color(1f, 1f, 1f, a < 1f ? 1f : Mathf.Clamp01((1.5f - a) * 2f));
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }

    public interface IPowers { bool Here { get; } string Title { get; } string Count { get; } string[] Parts { get; } string[][] Names { get; } string[][] Notes { get; } int Picked(int s); bool IsOn(int s, int k); void Choose(int s, int k); void Fire(int s); SpriteRenderer Like { get; } long Stamp { get; } bool Dark { get; } }

    public class Dial { internal string name; internal float lo, hi; internal bool flip; internal System.Func<float> get; internal System.Action<float> set; internal string unit = ""; }
    public interface IDials { Dial[] Dials { get; } }

    public class PowerMenu : MonoBehaviour
    {
        const int W = 300, H = 204, Col = 58, Left = 6, TopY = 27, Row = 9;
        static PowerMenu me; internal static bool Open { get { return me != null; } }
        IPowers body; SpriteRenderer sr; Texture2D tex; readonly Color32[] px = new Color32[W * H]; int hot = -1; long drawn = -99; bool blocked; float opened; int slot = -1;
        static readonly string[] Foot = { "Sweep up", "Close" };

        internal static void Toggle(IPowers b, int slot = -1)
        {
            if (me != null) { if (Time.unscaledTime - me.opened < .12f) return; Destroy(me.gameObject); me.Shut(); me = null; return; }
            if (b == null) return;
            var go = new GameObject("Silt powers", typeof(Optout)); me = go.AddComponent<PowerMenu>(); me.body = b; me.slot = slot; me.opened = Time.unscaledTime;
            me.sr = Pix.Picture(go, W, H, out me.tex); me.sr.sortingLayerID = b.Like.sortingLayerID; me.sr.sortingOrder = 31000;
            if (Global.main != null) { Global.main.AddUiBlocker(); me.blocked = true; }
            me.Place(); me.Draw();
        }
        void Shut() { if (blocked && Global.main != null) Global.main.RemoveUiBlocker(); blocked = false; }

        void Place()
        {
            float s = Pix.Scale(290f); transform.localScale = new Vector3(s, s, 1f);
            var c = Camera.main; if (c != null) transform.position = new Vector3(c.transform.position.x, c.transform.position.y, 0f);
        }

        int Under(Vector2 m)
        {
            Vector2 p = transform.InverseTransformPoint(m); int x = Mathf.FloorToInt(p.x + W * .5f), y = Mathf.FloorToInt(H * .5f - p.y);
            for (int s = 0; s < 5; s++)
            {
                int cx = Left + s * Col; if (x < cx || x >= cx + Col - 3) continue;
                int r = (y - TopY) / Row; if (y >= TopY && r < body.Names[s].Length) return s * 100 + r;
            }
            var D = Dials; for (int i = 0; i < D.Length; i++) if (x >= Left && x < W - Left && y >= DialY(i) && y < DialY(i) + DialH) return 800 + i;
            for (int i = 0; i < 2; i++) if (y >= H - 14 && y < H - 4 && x >= FootX(i) && x < FootX(i) + 50) return 900 + i;
            return -1;
        }
        const int DialH = 11, Bar0 = 118, Bar1 = 250; static readonly Dial[] none = new Dial[0]; Dial[] Dials { get { var d = body as IDials; return d != null ? d.Dials : none; } } int DialY(int i) { return H - 31 - (Dials.Length - i) * DialH; } int pull = -1;
        void Turn(int i, Vector2 m) { var d = Dials[i]; if (d.flip) return; float x = transform.InverseTransformPoint(m).x + W * .5f; d.set(Mathf.Lerp(d.lo, d.hi, Mathf.Clamp01((x - Bar0) / (Bar1 - Bar0)))); }
        static int FootX(int i) { return i == 1 ? W - 56 : Left; }

        void Draw()
        {
            long key = body.Stamp * 1000003L + hot; foreach (var d in Dials) key = key * 31 + Mathf.RoundToInt(d.get() * 100f); if (key == drawn) return; drawn = key;
            Color32 back = new Color32(15, 12, 9, 242), line = new Color32(96, 70, 38, 255), dim = new Color32(150, 122, 82, 255), lit = new Color32(236, 206, 146, 255), sand = new Color32(204, 166, 104, 255), ink = new Color32(26, 18, 10, 255), low = new Color32(33, 26, 18, 255); if (body.Dark) { back = new Color32(9, 9, 12, 244); line = new Color32(58, 62, 78, 255); dim = new Color32(118, 124, 144, 255); lit = new Color32(214, 220, 236, 255); sand = new Color32(150, 158, 184, 255); ink = new Color32(8, 8, 12, 255); low = new Color32(22, 23, 30, 255); }
            Pix.Box(px, W, H, 0, 0, W, H, back); Pix.Edge(px, W, H, 0, 0, W, H, line);
            Pix.Text(px, W, H, Left, 5, body.Title, lit); string g = body.Count; Pix.Text(px, W, H, W - 7 - Pix.Wide(g), 5, g, dim);
            Pix.Box(px, W, H, 1, 13, W - 2, 1, line);
            for (int s = 0; s < 5; s++)
            {
                int x = Left + s * Col; bool mine = s == slot; if (mine) Pix.Box(px, W, H, x - 1, 15, Col - 1, H - 28 - 16, body.Dark ? new Color32(28, 30, 40, 255) : new Color32(40, 30, 18, 255)); Pix.Text(px, W, H, x + 2, 18, body.Parts[s], mine ? lit : dim);
                for (int i = 0; i < body.Names[s].Length; i++)
                {
                    int y = TopY + i * Row; bool picked = body.Picked(s) == i, on = body.IsOn(s, i), h = hot == s * 100 + i;
                    Pix.Box(px, W, H, x, y, Col - 3, Row - 1, on ? sand : low); if (picked && !on) Pix.Box(px, W, H, x, y, 2, Row - 1, sand); if (h) Pix.Edge(px, W, H, x, y, Col - 3, Row - 1, lit);
                    Pix.Text(px, W, H, x + 4, y + 1, body.Names[s][i], on ? ink : picked || h ? lit : dim); if (on) Pix.Text(px, W, H, x + Col - 12, y + 1, "on", ink);
                }
            }
            var D = Dials; for (int i = 0; i < D.Length; i++)
            {
                var d = D[i]; int y = DialY(i); bool h = hot == 800 + i || pull == i; Pix.Text(px, W, H, Left + 2, y + 3, d.name, h ? lit : dim); float v = d.get();
                if (d.flip) { Pix.Box(px, W, H, Bar0, y + 1, 26, 9, v > .5f ? sand : low); if (h) Pix.Edge(px, W, H, Bar0, y + 1, 26, 9, lit); string w = v > .5f ? "on" : "off"; Pix.Text(px, W, H, Bar0 + 13 - Pix.Wide(w) / 2, y + 3, w, v > .5f ? ink : dim); continue; }
                int at = Bar0 + Mathf.RoundToInt((Bar1 - Bar0) * Mathf.InverseLerp(d.lo, d.hi, v)); Pix.Box(px, W, H, Bar0, y + 4, Bar1 - Bar0, 3, low); Pix.Box(px, W, H, Bar0, y + 4, at - Bar0, 3, sand); Pix.Box(px, W, H, at - 1, y + 1, 3, 9, h ? lit : sand); Pix.Text(px, W, H, Bar1 + 7, y + 3, v.ToString("0.0") + d.unit, h ? lit : dim);
            }
            int fy = H - 28; Pix.Box(px, W, H, 1, fy, W - 2, 1, line);
            string say = hot >= 0 && hot < 800 ? body.Notes[hot / 100][hot % 100] : "Click to pick a power. Right click to use it. Filled means it is on now";
            Pix.Text(px, W, H, Left, fy + 4, say, hot >= 0 && hot < 800 ? lit : dim);
            for (int i = 0; i < 2; i++)
            {
                bool h = hot == 900 + i; Pix.Box(px, W, H, FootX(i), H - 14, 50, 10, low); if (h) Pix.Edge(px, W, H, FootX(i), H - 14, 50, 10, lit);
                string f = Foot[i]; Pix.Text(px, W, H, FootX(i) + 25 - Pix.Wide(f) / 2, H - 12, f, h ? lit : dim);
            }
            tex.SetPixels32(px); tex.Apply(false, false);
        }

        void LateUpdate()
        {
            if (body == null || !body.Here || Global.main == null || Global.main.GetPausedMenu()) { Toggle(null); return; }
            Place(); Vector2 m = Global.main.MousePosition; hot = Under(m); if (pull >= 0) { if (Input.GetMouseButton(0) && pull < Dials.Length) Turn(pull, m); else pull = -1; } Draw();
            bool l = Input.GetMouseButtonDown(0), r = Input.GetMouseButtonDown(1); if (!l && !r || Time.unscaledTime - opened < .1f) return;
            if (hot < 0)
            {
                Vector2 p = transform.InverseTransformPoint(m); if (Mathf.Abs(p.x) > W * .5f || Mathf.Abs(p.y) > H * .5f) Toggle(null);
                return;
            }
            if (hot >= 800 && hot < 900) { var d = Dials[hot - 800]; if (d.flip) d.set(d.get() > .5f ? 0f : 1f); else if (l) { pull = hot - 800; Turn(pull, m); } return; }
            if (hot == 900) { SandWorld.Get().Clear(); return; }
            if (hot == 901) { Toggle(null); return; }
            body.Choose(hot / 100, hot % 100);
            if (r) { var b = body; int s = hot / 100; Toggle(null); b.Fire(s); }
        }
        void OnDestroy() { Shut(); if (tex != null) Destroy(tex); if (me == this) me = null; }
    }

    public class AimMark : MonoBehaviour
    {
        SpriteRenderer sr; Texture2D tex; int was = -1; const int N = 15;
        internal static AimMark Make(SpriteRenderer like)
        {
            var go = new GameObject("Silt sight", typeof(Optout)); var a = go.AddComponent<AimMark>(); a.sr = Pix.Picture(go, N, N, out a.tex); a.sr.sortingLayerID = like.sortingLayerID; a.sr.sortingOrder = 30500; return a;
        }
        internal void At(Vector2 m, bool on)
        {
            float s = Pix.Scale(260f); transform.position = m; transform.localScale = new Vector3(s, s, 1f); transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            if (was == (on ? 1 : 0)) return; was = on ? 1 : 0;
            var px = new Color32[N * N]; Color32 c = on ? new Color32(236, 206, 146, 255) : new Color32(120, 96, 62, 230); int e = on ? 2 : 0;
            for (int i = 0; i < 4; i++) { Pix.Dot(px, N, N, e + i, e, c); Pix.Dot(px, N, N, e, e + i, c); Pix.Dot(px, N, N, N - 1 - e - i, e, c); Pix.Dot(px, N, N, N - 1 - e, e + i, c); Pix.Dot(px, N, N, e + i, N - 1 - e, c); Pix.Dot(px, N, N, e, N - 1 - e - i, c); Pix.Dot(px, N, N, N - 1 - e - i, N - 1 - e, c); Pix.Dot(px, N, N, N - 1 - e, N - 1 - e - i, c); }
            if (on) Pix.Dot(px, N, N, 7, 7, c);
            tex.SetPixels32(px); tex.Apply(false, false);
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }
}
