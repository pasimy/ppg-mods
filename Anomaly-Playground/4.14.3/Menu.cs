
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
        SpriteRenderer sr; Texture2D tex; Transform on; float born, up; static SandWord last; LimbBehaviour limb;
        Vector2 Over()
        {
            var p = limb != null ? limb.Person : null; if (p == null || p.Limbs == null) return (Vector2)on.position + new Vector2(0f, up); LimbBehaviour head = null; foreach (var l in p.Limbs) if (l != null && l.HasBrain && !l.PhysicalBehaviour.isDisintegrated) head = l;
            Vector2 at = on.position; if (head != null && ((Vector2)head.transform.position - at).magnitude < 3.5f) at = head.transform.position; float top = at.y; foreach (var l in p.Limbs) { if (l == null || l.PhysicalBehaviour.isDisintegrated) continue; Vector2 q = l.transform.position; if (Mathf.Abs(q.x - at.x) > .7f || Mathf.Abs(q.y - at.y) > 3f) continue; var c = l.Collider; top = Mathf.Max(top, c != null && c.enabled ? c.bounds.max.y : q.y + .15f); }
            return new Vector2(at.x, top + .04f);
        }
        internal static void Hush() { if (last != null) Destroy(last.gameObject); last = null; }
        internal static void Say(string s, Transform on, SpriteRenderer like, float up = .35f)
        {
            if (last != null) Destroy(last.gameObject);
            var go = new GameObject("Silt word", typeof(Optout)); var w = last = go.AddComponent<SandWord>(); w.on = on; w.up = up; w.limb = on != null ? on.GetComponent<LimbBehaviour>() : null; w.born = Time.unscaledTime;
            int W = Pix.Wide(s) + 6, H = 11; w.sr = Pix.Picture(go, W, H, out w.tex); var px = new Color32[W * H];
            Pix.Box(px, W, H, 0, 0, W, H, new Color32(16, 12, 8, 225)); Pix.Edge(px, W, H, 0, 0, W, H, new Color32(110, 82, 46, 255)); Pix.Text(px, W, H, 3, 3, s, new Color32(236, 206, 146, 255));
            w.tex.SetPixels32(px); w.tex.Apply(false, false);
            if (like != null) w.sr.sortingLayerID = like.sortingLayerID; w.sr.sortingOrder = 30000; w.LateUpdate();
        }
        void LateUpdate()
        {
            float a = Time.unscaledTime - born; if (a > 1.5f) { Destroy(gameObject); return; }
            float s = Pix.Scale(260f); transform.localScale = new Vector3(s, s, 1f);
            if (on != null) transform.position = Over() + new Vector2(0f, s * (8f + a * 10f));
            sr.color = new Color(1f, 1f, 1f, a < 1f ? 1f : Mathf.Clamp01((1.5f - a) * 2f));
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }

    public interface IPowers { bool Here { get; } string Title { get; } string Count { get; } string[] Parts { get; } string[][] Names { get; } string[][] Notes { get; } int Picked(int s); bool IsOn(int s, int k); void Choose(int s, int k); void Fire(int s); SpriteRenderer Like { get; } long Stamp { get; } bool Dark { get; } }

    public class Dial { internal string name; internal float lo, hi; internal bool flip; internal System.Func<float> get; internal System.Action<float> set; internal string unit = ""; }
    public interface IDials { Dial[] Dials { get; } }

    public class PowerMenu : MonoBehaviour
    {
        const int W = 300, H = 204, Left = 6, TopY = 19, Tab = 72, TabH = 20, ListX = 88, Row = 9, Wide1 = 82, NoteX = ListX + Wide1 + 8;
        static PowerMenu me; internal static bool Open { get { return me != null || PowerWheel.Open; } }
        static int turned = -1; int born; struct Way { internal Transform t; internal Vector3 p, s; } static readonly List<Way> ways = new List<Way>();
        internal static void Turned(Transform t) { if (turned != Time.frameCount) { turned = Time.frameCount; ways.Clear(); } t = t.root; foreach (var w in ways) if (w.t == t) return; ways.Add(new Way { t = t, p = t.position, s = t.localScale }); }
        static void Back()
        {
            var was = ways.ToArray(); turned = -1; foreach (var w in was) if (w.t != null && w.t.localScale.x * w.s.x < 0f) { w.t.gameObject.BroadcastMessage("OnPreFlip", SendMessageOptions.DontRequireReceiver); w.t.localScale = w.s; w.t.position = w.p; w.t.gameObject.BroadcastMessage("OnFlip", SendMessageOptions.DontRequireReceiver); } ways.Clear(); turned = -1;
        }
        IPowers body; SpriteRenderer sr; Texture2D tex; readonly Color32[] px = new Color32[W * H]; int hot = -1; long drawn = -99; bool blocked; float opened; int slot;
        static readonly string[] Foot = { "Sweep up", "Close" };

        internal static void Toggle(IPowers b, int slot = -1)
        {
            if (me != null) { if (Time.unscaledTime - me.opened < .12f) return; Destroy(me.gameObject); me.Shut(); me = null; return; }
            if (b == null) return; PowerWheel.Shut(); PowerWheel.Drop();
            var go = new GameObject("Silt powers", typeof(Optout)); me = go.AddComponent<PowerMenu>(); me.body = b; me.slot = slot >= 0 && slot < b.Names.Length ? slot : 3; me.opened = Time.unscaledTime; me.born = Time.frameCount;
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
            if (y >= TopY && x >= Left && x < Left + Tab) { int s = (y - TopY) / TabH; if (s < body.Names.Length) return 700 + s; }
            if (y >= TopY && x >= ListX && x < ListX + Wide1) { int r = (y - TopY) / Row; if (r < body.Names[slot].Length) return r; }
            var D = Dials; for (int i = 0; i < D.Length; i++) if (x >= Left && x < W - Left && y >= DialY(i) && y < DialY(i) + DialH) return 800 + i;
            for (int i = 0; i < 2; i++) if (y >= H - 14 && y < H - 4 && x >= FootX(i) && x < FootX(i) + 50) return 900 + i;
            return -1;
        }
        const int DialH = 11, Bar0 = 118, Bar1 = 250; static readonly Dial[] none = new Dial[0]; Dial[] Dials { get { var d = body as IDials; return d != null ? d.Dials : none; } } int DialY(int i) { return H - 31 - (Dials.Length - i) * DialH; } int pull = -1;
        void Turn(int i, Vector2 m) { var d = Dials[i]; if (d.flip) return; float x = transform.InverseTransformPoint(m).x + W * .5f; d.set(Mathf.Lerp(d.lo, d.hi, Mathf.Clamp01((x - Bar0) / (Bar1 - Bar0)))); }
        static int FootX(int i) { return i == 1 ? W - 56 : Left; }

        void Draw()
        {
            long key = (body.Stamp * 1000003L + hot) * 7 + slot; foreach (var d in Dials) key = key * 31 + Mathf.RoundToInt(d.get() * 100f); if (key == drawn) return; drawn = key;
            Color32 back = new Color32(15, 12, 9, 242), line = new Color32(96, 70, 38, 255), dim = new Color32(150, 122, 82, 255), lit = new Color32(236, 206, 146, 255), sand = new Color32(204, 166, 104, 255), ink = new Color32(26, 18, 10, 255), low = new Color32(33, 26, 18, 255), tab = new Color32(52, 39, 23, 255); if (body.Dark) { back = new Color32(9, 9, 12, 244); line = new Color32(58, 62, 78, 255); dim = new Color32(118, 124, 144, 255); lit = new Color32(214, 220, 236, 255); sand = new Color32(150, 158, 184, 255); ink = new Color32(8, 8, 12, 255); low = new Color32(22, 23, 30, 255); tab = new Color32(38, 41, 54, 255); }
            Pix.Box(px, W, H, 0, 0, W, H, back); Pix.Edge(px, W, H, 0, 0, W, H, line);
            Pix.Text(px, W, H, Left, 5, body.Title, lit); string g = body.Count; Pix.Text(px, W, H, W - 7 - Pix.Wide(g), 5, g, dim);
            Pix.Box(px, W, H, 1, 13, W - 2, 1, line); var N = body.Names; if (slot >= N.Length) slot = 0;
            for (int s = 0; s < N.Length; s++)
            {
                int y = TopY + s * TabH; bool mine = s == slot, h = hot == 700 + s; int k = body.Picked(s); Pix.Box(px, W, H, Left, y, Tab, TabH - 2, mine ? tab : low); if (mine) Pix.Box(px, W, H, Left, y, 2, TabH - 2, sand); if (h) Pix.Edge(px, W, H, Left, y, Tab, TabH - 2, lit);
                Pix.Text(px, W, H, Left + 6, y + 3, body.Parts[s], mine || h ? lit : dim); Pix.Text(px, W, H, Left + 6, y + 10, N[s].Length == 0 ? "nothing yet" : k >= 0 && k < N[s].Length ? N[s][k] : N[s].Length + (N[s].Length == 1 ? " power" : " powers"), k >= 0 && N[s].Length > 0 ? sand : dim);
            }
            Pix.Box(px, W, H, Left + Tab + 4, 14, 1, H - 28 - 14 - Dials.Length * DialH, line);
            for (int i = 0; i < N[slot].Length; i++)
            {
                int y = TopY + i * Row; bool picked = body.Picked(slot) == i, on = body.IsOn(slot, i), h = hot == i;
                Pix.Box(px, W, H, ListX, y, Wide1, Row - 1, on ? sand : picked ? tab : low); if (picked && !on) Pix.Box(px, W, H, ListX, y, 2, Row - 1, sand); if (h) Pix.Edge(px, W, H, ListX, y, Wide1, Row - 1, lit);
                Pix.Text(px, W, H, ListX + 5, y + 1, N[slot][i], on ? ink : picked || h ? lit : dim); if (on) Pix.Text(px, W, H, ListX + Wide1 - 10, y + 1, "on", ink);
            }
            int tell = hot >= 0 && hot < 700 ? hot : body.Picked(slot); if (tell >= 0 && tell < N[slot].Length)
            {
                Pix.Text(px, W, H, NoteX, TopY + 1, N[slot][tell], lit); int ny = TopY + 11; string row = ""; foreach (var one in (body.Notes[slot][tell] + " \n").Split(' ')) { string more = row.Length > 0 ? row + " " + one : one; if (one == "\n" || Pix.Wide(more) > W - NoteX - 6) { Pix.Text(px, W, H, NoteX, ny, row, dim); ny += 8; row = one == "\n" ? "" : one; } else row = more; }
            }
            var D = Dials; for (int i = 0; i < D.Length; i++)
            {
                var d = D[i]; int y = DialY(i); bool h = hot == 800 + i || pull == i; Pix.Text(px, W, H, Left + 2, y + 3, d.name, h ? lit : dim); float v = d.get();
                if (d.flip) { Pix.Box(px, W, H, Bar0, y + 1, 26, 9, v > .5f ? sand : low); if (h) Pix.Edge(px, W, H, Bar0, y + 1, 26, 9, lit); string w = v > .5f ? "on" : "off"; Pix.Text(px, W, H, Bar0 + 13 - Pix.Wide(w) / 2, y + 3, w, v > .5f ? ink : dim); continue; }
                int at = Bar0 + Mathf.RoundToInt((Bar1 - Bar0) * Mathf.InverseLerp(d.lo, d.hi, v)); Pix.Box(px, W, H, Bar0, y + 4, Bar1 - Bar0, 3, low); Pix.Box(px, W, H, Bar0, y + 4, at - Bar0, 3, sand); Pix.Box(px, W, H, at - 1, y + 1, 3, 9, h ? lit : sand); Pix.Text(px, W, H, Bar1 + 7, y + 3, v.ToString("0.0") + d.unit, h ? lit : dim);
            }
            int fy = H - 28; Pix.Box(px, W, H, 1, fy, W - 2, 1, line); Pix.Text(px, W, H, Left, fy + 4, "Click to pick a power. Right click to use it. Filled means it is on now", dim);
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
            if (born >= 0) { if (turned == born) Back(); born = -1; }
            Place(); Vector2 m = Global.main.MousePosition; if (slot >= body.Names.Length) slot = 0; hot = Under(m); if (pull >= 0) { if (Input.GetMouseButton(0) && pull < Dials.Length) Turn(pull, m); else pull = -1; } Draw();
            bool l = Input.GetMouseButtonDown(0), r = Input.GetMouseButtonDown(1); if (!l && !r || Time.unscaledTime - opened < .1f) return;
            if (hot < 0)
            {
                Vector2 p = transform.InverseTransformPoint(m); if (Mathf.Abs(p.x) > W * .5f || Mathf.Abs(p.y) > H * .5f) Toggle(null);
                return;
            }
            if (hot >= 700 && hot < 800) { slot = hot - 700; return; }
            if (hot >= 800 && hot < 900) { var d = Dials[hot - 800]; if (d.flip) d.set(d.get() > .5f ? 0f : 1f); else if (l) { pull = hot - 800; Turn(pull, m); } return; }
            if (hot == 900) { SandWorld.Get().Clear(); return; }
            if (hot == 901) { Toggle(null); return; }
            body.Choose(slot, hot);
            if (r) { var b = body; int s = slot; Toggle(null); b.Fire(s); }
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
