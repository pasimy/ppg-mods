
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class SettingsMenu : MonoBehaviour
    {
        class Part { internal string name; internal Dial[] d; } static Part[] parts;
        static Dial Bar(string n, float a, float b, System.Func<float> g, System.Action<float> s) { return new Dial { name = n, lo = a, hi = b, get = g, set = s }; } static Dial Flip(string n, System.Func<bool> g, System.Action<bool> s) { return new Dial { name = n, flip = true, get = () => g() ? 1f : 0f, set = v => s(v > .5f) }; }
        static Part[] Parts { get { if (parts == null) parts = new[] {
            new Part { name = "Pitch", d = new[] { Bar("How far slime stretches", .2f, 2.5f, () => Pitch.Stretch, v => Pitch.Stretch = v), Bar("Latch stretch", 0f, 2.5f, () => Pitch.Give, v => Pitch.Give = v), Bar("How hard it holds", 1f, 10f, () => Pitch.Grip, v => Pitch.Grip = v), Bar("Pulls limbs back from", 1f, 8f, () => Pitch.Reach, v => Pitch.Reach = v), Flip("Climbs the back wall", () => Pitch.Wall, v => Pitch.Wall = v) } },
            new Part { name = "Glut", d = new[] { Bar("How far tendons reach", .5f, 1.8f, () => Glut.Far, v => Glut.Far = v), Flip("Climbs the back wall", () => Glut.Wall, v => Glut.Wall = v), Flip("Hunts by itself", () => Glut.Hunts, v => { Glut.Hunts = v; foreach (var g in Glut.All) if (g != null) g.hunt = v; }), Flip("Has a mouth", () => Glut.Jaws, v => Glut.Jaws = v) } },
            new Part { name = "Keeper", d = new[] { Bar("Time stops for, in seconds", 2f, 20f, () => Clock.Long, v => Clock.Long = v) } },
            new Part { name = "Regeneration", d = new[] { Bar("Speed", .3f, 4f, () => Healing.Speed, v => Healing.Speed = v), Flip("Clones keep it", () => Healing.Keep, v => Healing.Keep = v) } },
            new Part { name = "Silt", d = new[] { Bar("How fast water washes him", 0f, 3f, () => SiltBody.Washing, v => SiltBody.Washing = v), Flip("Sand hops as he mends", () => SiltBody.Hops, v => SiltBody.Hops = v), Flip("Core can be destroyed", () => SiltBody.CoreBreaks, v => SiltBody.CoreBreaks = v), Flip("Core grows back", () => SiltBody.CoreGrows, v => SiltBody.CoreGrows = v), Flip("Core fights back", () => SiltBody.CoreFights, v => SiltBody.CoreFights = v), Flip("Only pulls what you see", () => SandTide.OnlySeen, v => SandTide.OnlySeen = v), Flip("Old sand look", () => SandWorld.Old, v => SandWorld.Old = v) } } }; return parts; } }

        const int W = 250, Row = 11, B0 = 128, B1 = 212; static SettingsMenu me; int H; SpriteRenderer sr; Texture2D tex; Color32[] px; int hot = -1, pull = -1; long drawn = -1; float opened; readonly List<Dial> all = new List<Dial>(); readonly List<int> at = new List<int>();
        internal static void Open()
        {
            if (me != null) Destroy(me.gameObject); var go = new GameObject("Time Stop settings", typeof(Optout)); me = go.AddComponent<SettingsMenu>(); int y = 18; foreach (var p in Parts) { y += 12; foreach (var d in p.d) { me.all.Add(d); me.at.Add(y); y += Row; } y += 3; } me.H = y + 16; me.px = new Color32[W * me.H]; me.sr = Pix.Picture(go, W, me.H, out me.tex);
            Front(me.sr); me.sr.sortingOrder = 31500; me.opened = Time.unscaledTime; if (Global.main != null) Global.main.AddUiBlocker(); me.Place(); me.Draw();
        }
        internal static void Front(SpriteRenderer s) { foreach (var l in SortingLayer.layers) if (l.value >= SortingLayer.GetLayerValueFromID(s.sortingLayerID)) s.sortingLayerID = l.id; }
        void Place() { float s = ModAPI.PixelSize; { var v = Camera.main; float h = Mathf.Max(1, Screen.height); if (v != null) s = v.orthographicSize * 2f / h * Mathf.Max(1f, Mathf.Floor(h / (H + 4f))); } transform.localScale = new Vector3(s, s, 1f); var c = Camera.main; if (c != null) transform.position = new Vector3(c.transform.position.x, c.transform.position.y, 0f); }
        void Turn(Dial d, float x) { d.set(Mathf.Lerp(d.lo, d.hi, Mathf.Clamp01((x - B0) / (B1 - B0)))); }
        void Draw()
        {
            long key = hot * 7 + pull; foreach (var d in all) key = key * 31 + Mathf.RoundToInt(d.get() * 100f); if (key == drawn) return; drawn = key;
            Color32 back = new Color32(9, 9, 12, 246), line = new Color32(58, 62, 78, 255), dim = new Color32(128, 134, 154, 255), lit = new Color32(224, 229, 242, 255), on = new Color32(150, 158, 184, 255), ink = new Color32(8, 8, 12, 255), low = new Color32(28, 30, 40, 255), red = new Color32(176, 62, 48, 255);
            Pix.Box(px, W, H, 0, 0, W, H, back); Pix.Edge(px, W, H, 0, 0, W, H, line); Pix.Text(px, W, H, 6, 5, "Anomaly Playground settings", lit); Pix.Box(px, W, H, 1, 13, W - 2, 1, line); int y = 18; foreach (var p in Parts) { Pix.Text(px, W, H, 6, y + 3, p.name, red); y += 12 + p.d.Length * Row + 3; }
            for (int i = 0; i < all.Count; i++)
            {
                var d = all[i]; int t = at[i]; bool h = hot == i || pull == i; float v = d.get(); Pix.Text(px, W, H, 12, t + 3, d.name, h ? lit : dim);
                if (d.flip) { bool o = v > .5f; Pix.Box(px, W, H, B0, t + 1, 26, 9, o ? on : low); if (h) Pix.Edge(px, W, H, B0, t + 1, 26, 9, lit); string w = o ? "on" : "off"; Pix.Text(px, W, H, B0 + 13 - Pix.Wide(w) / 2, t + 3, w, o ? ink : dim); continue; }
                int x = B0 + Mathf.RoundToInt((B1 - B0) * Mathf.InverseLerp(d.lo, d.hi, v)); Pix.Box(px, W, H, B0, t + 4, B1 - B0, 3, low); Pix.Box(px, W, H, B0, t + 4, x - B0, 3, on); Pix.Box(px, W, H, x - 1, t + 1, 3, 9, h ? lit : on); Pix.Text(px, W, H, B1 + 8, t + 3, v.ToString("0.0"), h ? lit : dim);
            }
            Pix.Box(px, W, H, W - 56, H - 14, 50, 10, low); if (hot == 99) Pix.Edge(px, W, H, W - 56, H - 14, 50, 10, lit); Pix.Text(px, W, H, W - 31 - Pix.Wide("Close") / 2, H - 12, "Close", hot == 99 ? lit : dim); tex.SetPixels32(px); tex.Apply(false, false);
        }
        void LateUpdate()
        {
            if (Global.main == null || Global.main.GetPausedMenu()) { Destroy(gameObject); return; } Place(); Vector2 p = transform.InverseTransformPoint(Global.main.MousePosition); float x = p.x + W * .5f, y = H * .5f - p.y; hot = -1; for (int i = 0; i < all.Count; i++) if (x >= 6 && x < W - 6 && y >= at[i] && y < at[i] + Row) hot = i; if (x >= W - 56 && x < W - 6 && y >= H - 14 && y < H - 4) hot = 99;
            if (pull >= 0) { if (Input.GetMouseButton(0)) Turn(all[pull], x); else pull = -1; } Draw(); if (!Input.GetMouseButtonDown(0) || Time.unscaledTime - opened < .25f) return;
            if (hot == 99 || x < 0f || x > W || y < 0f || y > H) { Destroy(gameObject); return; } if (hot < 0) return; var d = all[hot]; if (d.flip) d.set(d.get() > .5f ? 0f : 1f); else { pull = hot; Turn(d, x); }
        }
        void OnDestroy() { if (Global.main != null) Global.main.RemoveUiBlocker(); if (tex != null) Destroy(tex); if (me == this) me = null; }
        internal static void Dress(GameObject go) { var p = go.GetComponent<PhysicalBehaviour>(); if (p != null) p.SpawnSpawnParticles = false; foreach (var r in go.GetComponentsInChildren<SpriteRenderer>()) r.enabled = false; Destroy(go); Open(); }
    }

    public static class Shape1 { internal static void Hug(MonoBehaviour who, SpriteRenderer pic, ref SpriteRenderer edge) { if (edge == null) { var t = who.transform.Find("Outline"); if (t == null) return; edge = t.GetComponent<SpriteRenderer>(); if (edge == null) return; } if (!edge.gameObject.activeSelf || pic == null) return; if (edge.sprite != pic.sprite) { var own = who.GetComponent<SpriteRenderer>(); if (own != null) { own.sprite = pic.sprite; who.gameObject.SendMessage("RefreshOutline", SendMessageOptions.DontRequireReceiver); } edge.sprite = pic.sprite; } var q = edge.transform; q.position = pic.transform.position; q.rotation = Quaternion.identity; Vector3 s = who.transform.lossyScale; q.localScale = new Vector3(1f / Mathf.Max(.01f, Mathf.Abs(s.x)) * Mathf.Sign(s.x), 1f / Mathf.Max(.01f, Mathf.Abs(s.y)) * Mathf.Sign(s.y), 1f); } }

    public class GlutPilot : MonoBehaviour
    {
        internal static GlutPilot me; internal Glut it; bool locked, freed; Vector2 last, flick; int whip; Texture2D tex; SpriteRenderer sr; Color32[] px; int W, H; long drawn; float since;
        internal static void Take(Glut g) { if (me != null) { var was = me.it; me.Leave1(); if (was == g) return; } if (g == null || !g.Here) return; var go = new GameObject("Being Glut", typeof(Optout)); me = go.AddComponent<GlutPilot>(); me.it = g; me.Begin(); }
        void Begin()
        {
            it.ridden = true; it.Quiet1(); since = Time.unscaledTime; if (Global.main != null) { Global.main.AddUiBlocker(); locked = true; var c = Global.main.CameraControlBehaviour; if (c != null && c.CurrentlyFollowing != null) { c.CurrentlyFollowing.Clear(); c.CurrentlyFollowing.Add(it.ph); } } last = Mouse; ModAPI.Notify("You are Glut. Eat things to take what they can do. T to stop"); Paint();
        }
        internal void Leave1() { if (me == this) me = null; if (it != null) { it.ridden = false; it.Loosen(); if (Global.main != null) { var c = Global.main.CameraControlBehaviour; if (c != null && c.CurrentlyFollowing != null) c.CurrentlyFollowing.Remove(it.ph); } } if (locked && !freed && Global.main != null) Global.main.RemoveUiBlocker(); locked = false; if (gameObject != null) Destroy(gameObject); }
        static Vector2 Mouse { get { return Global.main != null ? (Vector2)Global.main.MousePosition : Vector2.zero; } }
        static bool K(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b); }
        static readonly KeyCode[] Num = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.Minus, KeyCode.Equals };
        void Update()
        {
            if (it == null || !it.Here || Global.main == null || Global.main.GetPausedMenu() || Input.GetKeyDown(KeyCode.T)) { Leave1(); return; }
            bool wheel = Mathf.Abs(Input.mouseScrollDelta.y) > 0f && !Input.GetMouseButton(0); if (wheel && !freed) { Global.main.RemoveUiBlocker(); freed = true; } else if (!wheel && freed) { Global.main.AddUiBlocker(); freed = false; }
            Vector2 m = Mouse; flick = flick * .7f + (m - last) / Mathf.Max(.004f, Time.unscaledDeltaTime) * .3f; last = m; it.steer = Vector2.ClampMagnitude(new Vector2((K(KeyCode.D, KeyCode.RightArrow) ? 1f : 0f) - (K(KeyCode.A, KeyCode.LeftArrow) ? 1f : 0f), (K(KeyCode.W, KeyCode.UpArrow) ? 1f : 0f) - (K(KeyCode.S, KeyCode.DownArrow) ? 1f : 0f)), 1f); if (Time.unscaledTime - since < .2f) return;
            if (Input.GetMouseButtonDown(0)) it.Hand1(m); if (Input.GetMouseButtonUp(0)) it.Open1(flick); it.Feed1(m, Input.GetMouseButton(1), Input.GetMouseButtonDown(1));
            if (Input.GetKeyDown(KeyCode.F)) it.Act(1, 1, m); if (Input.GetKeyDown(KeyCode.X)) it.Act(1, 2, m); if (Input.GetKeyDown(KeyCode.Space)) it.Act(0, 1, m); if (Input.GetKeyDown(KeyCode.Q)) it.Act(0, 2, m); if (Input.GetKeyDown(KeyCode.E)) it.Act(0, 3, m); if (Input.GetKeyDown(KeyCode.R)) it.Arms3(m);
            for (int i = 0; i < Num.Length && i < it.tr.Count; i++) if (Input.GetKeyDown(Num[i])) it.Eaten1(i, m);
        }
        void LateUpdate() { if (it != null) Paint(); }
        struct Tag { internal string key, name; internal Color32 c; internal float wait; }
        static readonly string[] Keys = { "Click", "Right", "F", "X", "Space", "Q", "E", "R", "T" }, Does = { "Grab, flick to throw", "Eat", "Throw it all", "Let go", "Pounce", "Thrash", "Roar", "Weapons", "Stop" };
        void Paint()
        {
            var L = new List<Tag>(); for (int i = 0; i < it.tr.Count && i < Num.Length; i++) { var z = Glut.Kinds[it.tr[i]]; L.Add(new Tag { key = i < 9 ? (i + 1).ToString() : i == 9 ? "0" : i == 10 ? "-" : "+", name = z.name + (it.lv[it.tr[i]] > 1 ? " " + it.lv[it.tr[i]] : ""), c = z.hi, wait = it.Wait(it.tr[i], z.cd) }); } int own = L.Count; for (int i = 0; i < Keys.Length; i++) L.Add(new Tag { key = Keys[i], name = Does[i], c = new Color32(176, 158, 140, 255), wait = i == 4 ? it.Wait("pounce", 44) : i == 5 ? it.Wait("flail", 110) : i == 6 ? it.Wait("roar", 240) : 0f });
            const int Wide = 330; var X = new List<int>(); var Y = new List<int>(); var B = new List<int>(); int x = 0, y = 8, row = 0; for (int i = 0; i < L.Count; i++) { int w = Pix.Wide(L[i].key) + Pix.Wide(L[i].name) + 11; if (x + w > Wide || i == own && x > 0) { Mid(X, row, x - 2, Wide); row = i; x = 0; y += 13; } X.Add(x); Y.Add(y); B.Add(w); x += w + 2; } Mid(X, row, x - 2, Wide); int h = y + 12;
            long key = h * 1000L + Mathf.RoundToInt(it.mass * 40f); foreach (var t in L) key = key * 33 + Mathf.RoundToInt(t.wait * 24f) + t.name.Length; if (sr == null || h != H) { if (sr != null) { Destroy(tex); Destroy(sr); sr = null; } H = h; W = Wide; px = new Color32[W * H]; var go = new GameObject("Glut keys shown", typeof(Optout)); go.transform.SetParent(transform, false); sr = Pix.Picture(go, W, H, out tex); SettingsMenu.Front(sr); sr.sortingOrder = 30800; drawn = -1; }
            var cam = Camera.main; if (cam != null) { float s = Pix.Scale(290f); var t = sr.transform; if (t.parent != cam.transform) t.SetParent(cam.transform, false); t.localScale = new Vector3(s, s, 1f); t.localPosition = new Vector3(0f, -cam.orthographicSize + (H * .5f + 5f) * s, 10f); } if (key == drawn) return; drawn = key; System.Array.Clear(px, 0, px.Length);
            int mw = 120, mx = (W - mw) / 2; Pix.Box(px, W, H, mx, 0, mw, 5, new Color32(20, 6, 7, 235)); Pix.Box(px, W, H, mx + 1, 1, Mathf.RoundToInt((mw - 2) * Mathf.Clamp01((it.mass - .26f) / 3.14f)), 3, new Color32(172, 44, 34, 255));
            for (int i = 0; i < L.Count; i++) { var t = L[i]; int w = B[i]; Pix.Box(px, W, H, X[i], Y[i], w, 11, new Color32(16, 9, 10, 230)); if (t.wait > 0f) Pix.Box(px, W, H, X[i], Y[i], Mathf.CeilToInt(w * t.wait), 11, new Color32(62, 18, 17, 235)); Pix.Edge(px, W, H, X[i], Y[i], w, 11, i < own ? Color32.Lerp(t.c, new Color32(0, 0, 0, 255), .45f) : new Color32(66, 46, 42, 255)); int k = Pix.Wide(t.key); Pix.Text(px, W, H, X[i] + 3, Y[i] + 3, t.key, new Color32(240, 224, 200, 255)); Pix.Text(px, W, H, X[i] + 8 + k, Y[i] + 3, t.name, t.wait > 0f ? new Color32(120, 98, 90, 255) : t.c); }
            tex.SetPixels32(px); tex.Apply(false, false);
        }
        static void Mid(List<int> X, int from, int w, int wide) { int o = (wide - w) / 2; for (int i = from; i < X.Count; i++) X[i] += o; }
        void OnDestroy() { if (tex != null) Destroy(tex); if (sr != null) Destroy(sr.gameObject); }
    }
}
