
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class MapKeeper : MonoBehaviour
    {
        const string Id = "timestopplayground.bunker"; static MapKeeper me; static Map map; float next;
        internal static void Begin()
        {
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<Map>(); map.name = "Bunker"; map.UniqueIdentity = Id; map.Description = "A concrete bunker with a sand pit and a pool. The walls, the roof and the floor all break.";
                map.Thumbnail = ModAPI.LoadSprite("bunker.png", 1f, false); map.Preview = map.Thumbnail; map.InstantiateOverride = t => Bunker.Build(t, null);
            }
            Site.Ready();
            if (me != null) return; var g = new GameObject("Time Stop Playground maps"); DontDestroyOnLoad(g); me = g.AddComponent<MapKeeper>(); me.Look();
        }
        void Update() { if (Time.unscaledTime < next) return; next = Time.unscaledTime + 1f; Look(); }
        static void Others() { foreach (var m in MapRegistry.GetAllMaps()) if (m != null) { Site.Look(); return; } }
        void Look()
        {
            if (map == null) return; Others(); Map was; if (MapRegistry.TryGetMap(Id, out was)) { if (was != map) { was.InstantiateOverride = t => Bunker.Build(t, null); map = was; } return; }
            foreach (var m in MapRegistry.GetAllMaps()) if (m != null) { MapRegistry.Register(map); return; }
        }
    }

    public class Slab : MonoBehaviour
    {
        internal Bunker b; internal int cx, cy; internal readonly List<BoxCollider2D> boxes = new List<BoxCollider2D>(); internal Texture2D tex; internal SpriteRenderer sr; internal float shotAt = -9f;
        static readonly ContactPoint2D[] hits = new ContactPoint2D[8];
        void Shot(global::Shot s) { shotAt = Time.time; b.Bite(s.point - s.normal * .03f, Mathf.Clamp(.05f + s.damage * .0011f, .06f, .34f), s.normal, 5); }
        void OnFragmentHit(float force) { b.Blast(force, this); }
        void OnCollisionEnter2D(Collision2D c)
        {
            var r = c.rigidbody; if (r == null || r.bodyType != RigidbodyType2D.Dynamic) return; int n = c.GetContacts(hits); if (n == 0) return; float v = Mathf.Abs(Vector2.Dot(c.relativeVelocity, hits[0].normal)); if (v < 9f) return;
            float w = .11f * Mathf.Sqrt(Mathf.Min(120f, r.mass)) * (v - 8f) / 8f; if (w < .09f || r.mass < 6f && r.GetComponent<Rubble>() != null) return; b.Bite(hits[0].point, Mathf.Min(1.3f, w), (r.position - hits[0].point).normalized, 10);
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }

    public partial class Bunker : MonoBehaviour
    {
        internal const int Part = 96, C = 3, Cells = Part / C; internal static int W = 1728, H = 768, GW = 576, GH = 256, X0 = -864, Y0 = -208; const float Px = ModAPI.PixelSize;
        static void Frame(int w, int h, int under) { W = w; H = h; GW = W / C; GH = H / C; X0 = -W / 2; Y0 = -under; }
        const float K = .0109f / Px;
        const int Side = 60, Roof = 341;
        const byte Air = 0, Conc = 1, Gravel = 2, Earth = 3, Rock = 4;
        internal static Bunker me; internal Slab[] Slabs { get { return slabs; } } float heard = -9f; internal void Struck(global::Shot s) { heard = Time.time; Bite(s.point - s.normal * .03f, Mathf.Clamp(.05f + s.damage * .0011f, .06f, .34f), s.normal, 5); } readonly byte[] mat = new byte[W * H]; readonly bool[] sol = new bool[GW * GH]; readonly Slab[] slabs = new Slab[W / Part * (H / Part)]; readonly HashSet<int> dirty = new HashSet<int>(); readonly List<int> seeds = new List<int>();
        static int[] floorAt; int wetAt; int layer, back, step; Texture2D backTex; readonly List<Rubble> rubble = new List<Rubble>();


        static Site going; static Texture2D scan; Site site; Color32[] art;
        internal static void Build(Transform parent) { Build(parent, null); }
        internal static void Build(Transform parent, Site to)
        {
            WaterField.Drain(); going = to; scan = null; if (to == null) Frame(1728, 768, 208); else { scan = to.Read(false, true); if (scan != null && (scan.width % Part != 0 || scan.height % Part != 0)) { Destroy(scan); scan = null; } Frame(scan != null ? scan.width : 1728, scan != null ? scan.height : 768, scan != null ? to.under : 130); } var go = new GameObject(to != null ? to.name : "Bunker"); go.SetActive(false); go.transform.SetParent(parent, false);
            var box = go.AddComponent<BoundingBoxBehaviour>(); box.BoundingBox = new Bounds(new Vector3(0f, (Y0 + H * .5f) * Px, 0f), new Vector3(W * Px, H * Px, 100f));
            var cfg = go.AddComponent<MapConfig>(); cfg.Settings = new EnvironmentalSettings(); WaterBehaviour pool = null; switches = null;
var cfgs = new List<MapConfig>();
            foreach (var m in MapRegistry.GetAllMaps())
            {
                if (m == null || m.Prefab == null) continue; var o = m.Prefab.GetComponentInChildren<MapConfig>(true);
                if (o != null) cfgs.Add(o);
                if (o != null && cfg.SnowPrefab == null && o.SnowPrefab != null) { cfg.SnowPrefab = o.SnowPrefab; cfg.RainPrefab = o.RainPrefab; cfg.FogPrefab = o.FogPrefab; cfg.LightningCreatorPrefab = o.LightningCreatorPrefab; cfg.RainLoop = o.RainLoop; cfg.FoliageColour = o.FoliageColour; if (o.Settings != null) o.Settings.CopyTo(cfg.Settings); }
                if (switches == null) foreach (var l in m.Prefab.GetComponentsInChildren<MapLightBehaviour>(true)) if (l.Switches != null && l.Switches.Length > 0) { switches = l.Switches; break; }
                if (pool == null) pool = m.Prefab.GetComponentInChildren<WaterBehaviour>(true);
            }
            MapConfig usual = null; int most = 0; foreach (var a in cfgs) { int n = 0; foreach (var o in cfgs) if (Same(a, o)) n++; if (n > most) { most = n; usual = a; } }
            far = 0f; if (usual != null) { cfg.OverrideAmbientSounds = usual.OverrideAmbientSounds; cfg.Ambience = usual.Ambience; foreach (var o in cfgs) { if (!Same(usual, o)) continue; var bb = o.GetComponent<BoundingBoxBehaviour>(); if (bb != null) far = Mathf.Max(far, Mathf.Max(bb.BoundingBox.extents.x, bb.BoundingBox.extents.y) * 1.41421f); } }
            cfg.Settings.Snow = cfg.Settings.Fog = false; cfg.Settings.Lightning_chance = 0f; cfg.Settings.Floodlights = true; cfg.Settings.Rain = to != null && to.rain;
            var b = go.AddComponent<Bunker>(); go.SetActive(true); b.Water(pool);
        }

        static float far;
        static bool Same(MapConfig a, MapConfig b)
        {
            if (a.OverrideAmbientSounds != b.OverrideAmbientSounds) return false; if (!a.OverrideAmbientSounds) return true; int x = a.Ambience.Clips != null ? a.Ambience.Clips.Length : 0, y = b.Ambience.Clips != null ? b.Ambience.Clips.Length : 0;
            return x == y && Mathf.Abs(a.Ambience.Chance - b.Ambience.Chance) < .001f && (x == 0 || a.Ambience.Clips[0] == b.Ambience.Clips[0]);
        }

        void Awake()
        {
            me = this; site = going; transform.position = Vector3.zero; if (site != null) Lay1(); else { Surface(); Lay(); }
            layer = 0; var a = ModAPI.FindSpawnable("Human"); if (a != null && a.Prefab != null) { int low = int.MaxValue; foreach (var q in a.Prefab.GetComponentsInChildren<SpriteRenderer>(true)) { int v = SortingLayer.GetLayerValueFromID(q.sortingLayerID); if (v < low) { low = v; layer = q.sortingLayerID; } } }
            var all = SortingLayer.layers; back = all != null && all.Length > 0 ? all[0].id : layer; foreach (var q in all) if (q.value < SortingLayer.GetLayerValueFromID(back)) back = q.id;
            for (int cy = 0; cy < H / Part; cy++) for (int cx = 0; cx < W / Part; cx++)
                {
                    var g = new GameObject("Bunker ground"); g.transform.SetParent(transform, false); g.layer = LayerMask.NameToLayer("Bounds"); g.transform.position = new Vector3((X0 + (cx + .5f) * Part) * Px, (Y0 + (cy + .5f) * Part) * Px, 0f);
                    var s = g.AddComponent<Slab>(); s.b = this; s.cx = cx; s.cy = cy; slabs[cy * (W / Part) + cx] = s; Solid(s); Fit(s); Draw(s);
                }
            worn = true; if (site != null) { Backdrop1(); Lamps1(); Fence(); } else { Backdrop(); Lamps(); }
        }

        static float SS(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        internal const float PitL = -17.6f, PitR = -10.4f, PoolL = 10.2f, PoolR = 18.6f, PitDeep = 1.15f, PoolDeep = 2.14f;
        static void Surface()
        {
            floorAt = new int[W]; for (int x = 0; x < W; x++)
            {
                float u = (X0 + x + .5f) * Px, d = 0f; if (u > PitL && u < PitR) d = PitDeep * SS(Mathf.Min(u - PitL, PitR - u) / .75f); if (u > PoolL && u < PoolR) d = PoolDeep * Mathf.Min(SS((u - PoolL) / 2.2f), SS((PoolR - u) / .24f)); floorAt[x] = -Mathf.RoundToInt(d / Px);
            }
        }
        const byte Pack = 5; bool worn;
        void Lay1()
        {
            var t = scan; scan = null; if (t != null) { art = t.GetPixels32(); Destroy(t); } if (art == null) { art = new Color32[W * H]; for (int i = 0; i < W * -Y0; i++) art[i] = new Color32(70, 62, 52, 255); }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { byte a = art[y * W + x].a; strewn |= a >= 30 && a < 100; sleepy |= a >= 100 && a < 230; mat[y * W + x] = a < 100 ? Air : x < 9 || x >= W - 9 || y < 9 || !site.open && y >= H - 9 ? Rock : a < 230 ? Pack : Conc; }
            stir = new bool[W / Part]; if (sleepy) for (int x = 0; x < W; x++) { float d = 0f; for (int y = H - 1; y >= 0; y--) { byte a = art[y * W + x].a; if (a < 30 || a >= 230) { d = 0f; continue; } d += Px; if (a >= 100) { var c = SandWorld.Buried((X0 + x + .5f) * Px, (Y0 + y + .5f) * Px, d); c.a = a; art[y * W + x] = c; } } }
        }
        Color32 Tone1(int x, int y)
        {
            var c = art[y * W + x]; if (!worn) return new Color32(c.r, c.g, c.b, 255); float e = 1f; if (Fresh(x, y + 1)) e = 1.35f; else if (Fresh(x, y - 1)) e = .5f; else if (Fresh(x - 1, y) || Fresh(x + 1, y)) e = .64f; else if (Fresh(x, y - 3) || Fresh(x - 3, y) || Fresh(x + 3, y)) e = .78f;
            return new Color32((byte)Mathf.Min(255f, c.r * e), (byte)Mathf.Min(255f, c.g * e), (byte)Mathf.Min(255f, c.b * e), 255);
        }
        bool Fresh(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && mat[y * W + x] == Air && art[y * W + x].a >= 100; }
        void Backdrop1()
        {
            backTex = site.Read(true, false); if (backTex == null) return; backTex.wrapMode = TextureWrapMode.Clamp; var g = new GameObject("Bunker back"); g.transform.SetParent(transform, false); g.transform.position = new Vector3(0f, (Y0 + H * .5f) * Px, 5f); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(backTex, new Rect(0, 0, backTex.width, backTex.height), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); sr.sortingLayerID = back; sr.sortingOrder = -32000;
        }
        void Lamps1()
        {
            var g = new GameObject("Bunker lights"); g.transform.SetParent(transform, false); var c = g.AddComponent<BunkerLights>(); c.gain = site.gain * 1.5f; c.quiet = site.key != "sewer"; for (int i = 0; i < 3; i++) { var q = Sky(g.transform, site.light); if (q != null) c.fill.Add(q); }
            for (int i = 0; i + 1 < site.lamps.Length; i += 2) { var k = site.lamps[i + 1]; var l = ModAPI.CreateLight(g.transform, new Color(k.x, k.y, k.z, 1f), 8f, 0f); if (l == null) continue; l.transform.position = new Vector3(site.lamps[i].x, site.lamps[i].y, 0f); l.Brightness = 0f; c.lamps.Add(l); }
            c.Sounds(switches, made); if (!c.quiet) LightSwitch.Make(transform, c, new Vector2(-2.05f, 16.9f), back, made);
        }
        void Pour() { var w = SandWorld.Get(); if (w.live.Count > 7500) return; var p = site.pours[step / 5 % site.pours.Length]; w.Spawn(p + new Vector2(Random.Range(-.09f, .09f), 0f), new Vector2(Random.Range(-.1f, .1f), -1.5f), 4f, SandGrid.Tone(Random.Range(3, 11)), null); }
        LightSprite Sky(Transform on, Color tint) { var l = ModAPI.CreateLight(on, tint, 3120f, 0f); if (l == null) return null; l.transform.localScale = new Vector3(9360f, 3120f, 1f); l.transform.position = new Vector3(0f, 624f + (Y0 + H * .5f) * Px, 0f); l.Brightness = 0f; return l; }
        void Fence()
        {
            var g = new GameObject("Bunker ends"); g.transform.SetParent(transform, false); g.layer = LayerMask.NameToLayer("Bounds"); g.transform.position = Vector3.zero; float w = W * Px, h = H * Px, mid = (Y0 + H * .5f) * Px;
            for (int s = -1; s < 2; s += 2) { var c = g.AddComponent<BoxCollider2D>(); c.size = new Vector2(4f, h + 8f); c.offset = new Vector2(s * (w * .5f + 2f - 4f * Px), mid); } var t = g.AddComponent<BoxCollider2D>(); t.size = new Vector2(w + 8f, 4f); t.offset = new Vector2(0f, (Y0 + H) * Px + 2f - 4f * Px);
        }
        void Lay()
        {
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                {
                    int i = y * W + x, wy = Y0 + y; bool side = x < Side + 60 || x >= W - Side - 60; if (!side && wy >= floorAt[x] && wy < Roof) continue;
                    if (x < 9 || x >= W - 9 || y < 9 || y >= H - 9) { mat[i] = Rock; continue; }
                    float wob = (Hash(x / 5, 3) - .5f) * 5f; int skin, sub;
                    if (wy >= Roof || side && wy >= 0) { float d = 999f; if (wy >= Roof) d = wy - Roof; if (x < Side + 60) d = wy >= Roof ? Mathf.Max(d, Side + 60 - x) : Side + 60 - x; if (x >= W - Side - 60) d = wy >= Roof ? Mathf.Max(d, x - (W - Side - 61)) : x - (W - Side - 61); mat[i] = d < 13f + (Hash(x / 2, y / 2) - .5f) * 2f ? Conc : Earth; continue; }
                    float down = floorAt[x] - wy; foreach (int o in new[] { -14, -9, -5, 5, 9, 14 }) { int q = Mathf.Clamp(x + o, 0, W - 1); if (q < Side + 60 || q >= W - Side - 60) continue; float e = Mathf.Max(0, floorAt[q] - wy); down = Mathf.Min(down, Mathf.Sqrt(e * e + o * o)); }
                    skin = 21; sub = 31; mat[i] = down < skin + Hash(x / 2, 9) * 1.5f ? Conc : down < sub + wob ? Gravel : Earth;
                }
        }

        static float Hash(int a, int b) { unchecked { int n = a * 374761393 + b * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 1023) / 1023f; } }
        bool Open(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && mat[y * W + x] == Air; }

        internal Color32 Tone(int x, int y)
        {
            if (art != null) return Tone1(x, y);
            byte m = mat[y * W + x]; float n = Hash(x, y) - .5f, n2 = Hash(x >> 2, (y >> 2) + 77) - .5f, n3 = Hash(x / 17, y / 13 + 31) - .5f, r, g, b;
            if (m == Conc)
            {
                float k = 1f + n * .13f + n2 * .10f + n3 * .16f; int wy = Y0 + y; bool seam = wy < 0 || wy < floorAt[x] + 1 ? x % 109 == 4 : wy >= Roof ? x % 94 == 3 : wy % 92 == 5; bool next = wy < 0 || wy < floorAt[x] + 1 ? x % 109 == 5 : wy >= Roof ? x % 94 == 4 : wy % 92 == 4;
                if (seam) k *= .5f; else if (next) k *= 1.16f; if (Hash(x / 3, y / 3 + 500) > .965f) k *= .72f; if (Hash(x / 2, y / 2 + 900) > .985f) k *= 1.22f; r = 106f * k; g = 100f * k; b = 91f * k;
            }
            else if (m == Gravel) { int sx = (x + (y / 4 % 2) * 2) / 4, sy = y / 4; float k = .55f + Hash(sx, sy + 11) * .75f; if ((x + (y / 4 % 2) * 2) % 4 == 0 || y % 4 == 0) k *= .55f; k *= 1f + n * .12f; r = 92f * k; g = 84f * k; b = 74f * k; }
            else
            {
                float k = .86f + n * .16f + n2 * .22f + n3 * .24f; int sy = y / 8, xo = x + (int)(Hash(sy, 5) * 40f), sx = xo / 11; if (Hash(sx, sy + 210) > .87f) { float big = .5f + Hash(sx, sy + 90) * .6f, dx = xo % 11 - 5f, dy = y % 8 - 3.5f, q = (dx * dx / 22f + dy * dy / 9f) / big; if (q < 1f) k = 1.5f + dy * .08f - q * .3f; } r = 64f * k; g = 54f * k; b = 44f * k; if (m == Rock) { r *= .55f; g *= .55f; b *= .6f; }
            }
            { float u = (Y0 + y) * Px, s = u < -.75f ? Mathf.Lerp(1f, .24f, (-.75f - u) / 3.4f) : u > 10.1f ? Mathf.Lerp(.7f, .36f, (u - 10.1f) / 5f) : 1f; r *= s; g *= s; b *= s; }
            float e = 1f; if (Open(x, y + 1)) e = 1.42f; else if (Open(x, y - 1)) e = .42f; else if (Open(x - 1, y) || Open(x + 1, y)) e = .56f; else if (Open(x, y + 2) || Open(x, y + 3)) e = .92f; else if (Open(x, y - 3) || Open(x - 3, y) || Open(x + 3, y)) e = .72f;
            return new Color32((byte)Mathf.Min(255f, r * e), (byte)Mathf.Min(255f, g * e), (byte)Mathf.Min(255f, b * e), 255);
        }

        Color32 Chip(int x, int y) { if (art != null) { var c = art[y * W + x]; if (mat[y * W + x] == Pack) return SandGrid.Tone(Random.Range(3, 11)); float k1 = .95f + Hash(x + 3, y + 7) * .5f; return new Color32((byte)Mathf.Min(255f, c.r * k1 + 8f), (byte)Mathf.Min(255f, c.g * k1 + 8f), (byte)Mathf.Min(255f, c.b * k1 + 7f), 255); } byte m = mat[y * W + x]; float k = .8f + Hash(x + 3, y + 7) * .5f; return m == Conc ? new Color32((byte)(118 * k), (byte)(112 * k), (byte)(102 * k), 255) : m == Gravel ? new Color32((byte)(104 * k), (byte)(95 * k), (byte)(84 * k), 255) : new Color32((byte)(82 * k), (byte)(69 * k), (byte)(56 * k), 255); }


        void Solid(Slab s)
        {
            for (int y = 0; y < Cells; y++) for (int x = 0; x < Cells; x++) { int px = s.cx * Part + x * C, py = s.cy * Part + y * C, n = 0; for (int b = 0; b < C; b++) for (int a = 0; a < C; a++) if (mat[(py + b) * W + px + a] != Air) n++; sol[(s.cy * Cells + y) * GW + s.cx * Cells + x] = n >= 5; }
        }
        static readonly bool[] on = new bool[Cells * Cells];
        void Fit(Slab s)
        {
            int used = 0; for (int y = 0; y < Cells; y++) for (int x = 0; x < Cells; x++) on[y * Cells + x] = sol[(s.cy * Cells + y) * GW + s.cx * Cells + x];
            for (int y = 0; y < Cells; y++) for (int x = 0; x < Cells; x++)
                {
                    if (!on[y * Cells + x]) continue; int x2 = x; while (x2 + 1 < Cells && on[y * Cells + x2 + 1]) x2++; int y2 = y; bool more = true;
                    while (more && y2 + 1 < Cells) { for (int q = x; q <= x2; q++) if (!on[(y2 + 1) * Cells + q]) { more = false; break; } if (more) y2++; }
                    for (int b = y; b <= y2; b++) for (int a = x; a <= x2; a++) on[b * Cells + a] = false;
                    BoxCollider2D c; if (used < s.boxes.Count) c = s.boxes[used]; else { c = s.gameObject.AddComponent<BoxCollider2D>(); s.boxes.Add(c); } used++;
                    c.size = new Vector2((x2 - x + 1) * C * Px, (y2 - y + 1) * C * Px); c.offset = new Vector2(((x + x2 + 1) * .5f * C - Part * .5f) * Px, ((y + y2 + 1) * .5f * C - Part * .5f) * Px); c.enabled = true;
                }
            for (int i = used; i < s.boxes.Count; i++) s.boxes[i].enabled = false;
        }
        static readonly Color32[] buf = new Color32[Part * Part];
        void Draw(Slab s)
        {
            bool any = false; for (int y = 0; y < Part; y++) for (int x = 0; x < Part; x++) { int gx = s.cx * Part + x, gy = s.cy * Part + y; bool full = mat[gy * W + gx] != Air; any |= full; buf[y * Part + x] = full ? Tone(gx, gy) : new Color32(0, 0, 0, 0); }
            if (s.sr == null) { if (!any) return; s.tex = new Texture2D(Part, Part, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; s.sr = s.gameObject.AddComponent<SpriteRenderer>(); s.sr.sprite = Sprite.Create(s.tex, new Rect(0, 0, Part, Part), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); s.sr.sortingLayerID = back; s.sr.sortingOrder = -30000; }
            s.tex.SetPixels32(buf); s.tex.Apply(false, false);
        }

        void FixedUpdate()
        {
            if (++step == 3) Pit(); if (site != null && site.pours.Length > 0 && step > 60 && step % 5 == 0) Pour(); Wakers(); if (wetAt > 0 && step == wetAt) { wetAt = 0; if (site == null) WaterField.Fill(PoolL - .1f, PoolR + .1f, -.12f); else foreach (var q in site.water) WaterField.Fill(q.x, q.y, q.z); } if (step == 5) Distance(); if (step % 50 == 0 && !listening) { listening = true; ModAPI.OnGunShot += Fired; } Aim1();
            if (blasts.Count > 0) Boom();
            if (seeds.Count > 0) Loosen();
            if (dirty.Count == 0) return; var w = SandWorld.Get(); foreach (int i in dirty) { var s = slabs[i]; Fit(s); Draw(s); WaterField.Stir((X0 + (s.cx + .5f) * Part) * Px, Part * Px); } foreach (int i in dirty) w.Stir(slabs[i].gameObject); dirty.Clear(); Undermine();
            for (int i = rubble.Count - 1; i >= 0; i--) if (rubble[i] == null) rubble.RemoveAt(i); for (int i = 0; rubble.Count - i > 46 && i < rubble.Count; i++) rubble[i].Crumble();
        }


        internal int Bite(Vector2 at, float r, Vector2 back, int grit)
        {
            float cx = at.x / Px - X0, cy = at.y / Px - Y0, R = r / Px; int seed = Random.Range(0, 9999), n = 0; int x0 = Mathf.Max(0, (int)(cx - R * 1.35f)), x1 = Mathf.Min(W - 1, (int)(cx + R * 1.35f)), y0 = Mathf.Max(0, (int)(cy - R * 1.2f)), y1 = Mathf.Min(H - 1, (int)(cy + R * 1.2f)); if (x0 > x1 || y0 > y1) return 0; if (sleepy) { x0 &= ~1; y0 &= ~1; x1 = Mathf.Min(W - 1, x1 | 1); y1 = Mathf.Min(H - 1, y1 | 1); }
            var w = SandWorld.Get(); float left = grit + Mathf.Min(110f, R * R * .05f); int area = Mathf.Max(1, (int)(R * R * 1.6f));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    int i = y * W + x; byte m = mat[i]; if (m == Air || m == Rock) continue; float bx = m == Pack ? (x & ~1) + .5f : x, by = m == Pack ? (y & ~1) + .5f : y; float dx = (bx + .5f - cx) / 1.1f, dy = (by + .5f - cy) / .92f, d = Mathf.Sqrt(dx * dx + dy * dy); if (d > R * 1.13f) continue;
                    float a = (Mathf.Atan2(dy, dx) / 6.2832f + 1f) * 22f; int q = (int)a % 22, q2 = (q + 1) % 22; float f = a - (int)a, h0 = .82f + .2f * Hash(q >> 1, seed) + .12f * Hash(q, seed + 5), h1 = .82f + .2f * Hash(q2 >> 1, seed) + .12f * Hash(q2, seed + 5); if (d > R * (h0 + (h1 - h0) * f)) continue;
                    if (m == Pack) { Spill(x, y, back * Random.Range(.6f, 4.2f) + Random.insideUnitCircle * (1f + r * 2.4f)); mat[i] = Air; n++; continue; }
                    if (left > 0f && Random.value < left / area && w.live.Count < 9000)
                    {
                        left -= 1f; var g = w.Spawn(new Vector2((X0 + x + .5f) * Px, (Y0 + y + .5f) * Px), back * Random.Range(.6f, 4.2f) + Random.insideUnitCircle * (1f + r * 2.4f), Random.value < .55f ? 4f : 1f, Chip(x, y), null); if (g != null) g.grit = true;
                    }
                    mat[i] = Air; n++;
                }
            if (n == 0) return 0;
            for (int gy = Mathf.Max(0, (y0 - 3) / C); gy <= Mathf.Min(GH - 1, (y1 + 3) / C); gy++) for (int gx = Mathf.Max(0, (x0 - 3) / C); gx <= Mathf.Min(GW - 1, (x1 + 3) / C); gx++)
                { int c = 0; for (int b = 0; b < C; b++) for (int q = 0; q < C; q++) if (mat[(gy * C + b) * W + gx * C + q] != Air) c++; bool now = c >= 5; int k = gy * GW + gx; sol[k] = now; if (now) seeds.Add(k); }
            Touch(x0 - 3, y0 - 3, x1 + 3, y1 + 3); if (site != null) { bitten.Add(new Bitten { x0 = x0, y0 = y0, x1 = x1, y1 = y1 }); for (int q = Mathf.Max(0, (x0 - 3) / Part); q <= Mathf.Min(W / Part - 1, (x1 + 3) / Part); q++) stir[q] = true; } return n;
        }
        void Touch(int x0, int y0, int x1, int y1) { for (int cy = Mathf.Max(0, y0 / Part); cy <= Mathf.Min(H / Part - 1, y1 / Part); cy++) for (int cx = Mathf.Max(0, x0 / Part); cx <= Mathf.Min(W / Part - 1, x1 / Part); cx++) dirty.Add(cy * (W / Part) + cx); }

        readonly int[] seen = new int[GW * GH]; int stamp; readonly List<int> flood = new List<int>();
        void Loosen()
        {
            stamp += 2; const int Far = 3200;
            foreach (int s in seeds)
            {
                if (!sol[s] || seen[s] >= stamp) continue; flood.Clear(); flood.Add(s); seen[s] = stamp; bool held = false; int from = 0;
                for (; from < flood.Count && !held; from++)
                {
                    int k = flood[from], x = k % GW, y = k / GW; if (x < 3 || y < 3 || x >= GW - 3 || y >= GH - 3 || flood.Count > Far) { held = true; break; }
                    for (int d = 0; d < 4; d++) { int j = d == 0 ? k - 1 : d == 1 ? k + 1 : d == 2 ? k - GW : k + GW; if (!sol[j]) continue; if (seen[j] == stamp + 1) { held = true; break; } if (seen[j] == stamp) continue; seen[j] = stamp; flood.Add(j); }
                }
                if (held) { foreach (int k in flood) seen[k] = stamp + 1; continue; }
                Fall();
            }
            seeds.Clear();
        }
        void Fall()
        {
            int x0 = W, y0 = H, x1 = 0, y1 = 0; foreach (int k in flood) { int x = k % GW * C, y = k / GW * C; x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x + C - 1); y1 = Mathf.Max(y1, y + C - 1); }
            var sw = SandWorld.Get(); int w = x1 - x0 + 1, h = y1 - y0 + 1; int soft = 0; foreach (int k in flood) if (mat[k / GW * C * W + W + k % GW * C + 1] == Pack) soft++; Rubble r = flood.Count > 5 && soft * 2 < flood.Count ? Rubble.Make(new Vector2((X0 + x0 + w * .5f) * Px, (Y0 + y0 + h * .5f) * Px), w, h, layer) : null;
            foreach (int k in flood) { int gx = k % GW * C, gy = k / GW * C; for (int b = 0; b < C; b++) for (int a = 0; a < C; a++) { int x = gx + a, y = gy + b, i = y * W + x; if (mat[i] == Air) continue; if (mat[i] == Pack) { Spill(x, y, Vector2.zero); continue; } if (r != null) r.Put(x - x0, y - y0, Tone(x, y)); else if (Random.value < .2f) { var g = sw.Spawn(new Vector2((X0 + x) * Px, (Y0 + y) * Px), Random.insideUnitCircle * .4f, 1f, Tone(x, y), null); if (g != null) g.grit = true; } } }
            foreach (int k in flood) { int gx = k % GW * C, gy = k / GW * C; sol[k] = false; for (int b = 0; b < C; b++) for (int a = 0; a < C; a++) mat[(gy + b) * W + gx + a] = Air; }
            Touch(x0 - 3, y0 - 3, x1 + 3, y1 + 3); if (r != null) { r.Finish(); rubble.Add(r); }
        }


        struct Hit { internal float force; internal Slab s; } readonly List<Hit> blasts = new List<Hit>(); readonly HashSet<int> gone = new HashSet<int>(); static List<string> flashes;
        internal void Blast(float force, Slab s) { blasts.Add(new Hit { force = force, s = s }); }
        void Boom()
        {
            float f = 0f; foreach (var b in blasts) f = Mathf.Max(f, b.force); int rays = blasts.Count; blasts.Clear();
            if (flashes == null) { flashes = new List<string>(); foreach (ExplosionCreator.EffectSize e in System.Enum.GetValues(typeof(ExplosionCreator.EffectSize))) { var p = ExplosionCreator.GetEffectPrefabForSize(e); flashes.Add(p != null ? p.name + "(Clone)" : ""); } }
            foreach (var p in FindObjectsOfType<ParticleSystem>())
            {
                var t = p.transform; int size = -1; for (int up = 0; t != null && up < 4 && size < 0; up++) { size = flashes.IndexOf(t.gameObject.name); if (size < 0) t = t.parent; } if (size < 0 || t == null || !gone.Add(t.gameObject.GetInstanceID())) continue;
                Vector2 at = t.position; float r = Mathf.Min(2.7f, .55f + size * .4f + Mathf.Min(1.1f, f * .045f)); Bite(at, r, Vector2.up, 20);
                for (int i = 0; i < Mathf.Min(14, rays); i++) { float a = Random.value * 6.283f; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); int n = Physics2D.RaycastNonAlloc(at + d * r, d, ray, r * 3f, SandWorld.SolidMask); float near = 99f; int k = -1; for (int j = 0; j < n; j++) if (!ray[j].collider.isTrigger && ray[j].distance < near) { near = ray[j].distance; k = j; } if (k >= 0 && ray[k].collider.GetComponent<Slab>() != null) Bite(ray[k].point, Random.Range(.05f, .16f), -d, 2); }
            }
            if (gone.Count > 400) gone.Clear();
        }
        static readonly RaycastHit2D[] ray = new RaycastHit2D[12];

        static bool listening; struct Waiting { internal Slab s; internal Vector2 at, n; internal float dmg, t; } static readonly List<Waiting> waiting = new List<Waiting>();
        static void Fired(object from, FirearmBehaviour f)
        {
            if (me == null || f == null) return; int n = Physics2D.RaycastNonAlloc(f.BarrelPosition, f.BarrelDirection, ray, 60f, SandWorld.SolidMask); float best = 99f; int k = -1;
            for (int i = 0; i < n; i++) { if (ray[i].collider.isTrigger || ray[i].distance >= best || ray[i].collider.transform.root == f.transform.root) continue; best = ray[i].distance; k = i; } if (k < 0) return; var s = ray[k].collider.GetComponent<Slab>(); if (s == null) return;
            waiting.Add(new Waiting { s = s, at = ray[k].point, n = ray[k].normal, dmg = f.Cartridge != null ? f.Cartridge.Damage : 40f, t = Time.time });
        }
        void Aim1() { for (int i = waiting.Count - 1; i >= 0; i--) { var w = waiting[i]; if (Time.time - w.t < .3f) continue; waiting.RemoveAt(i); if (w.s != null && w.s.shotAt < w.t - .02f && heard < w.t - .02f) Bite(w.at - w.n * .03f, Mathf.Clamp(.05f + w.dmg * .0011f, .06f, .34f), w.n, 5); } }


        void Pit() { if (site != null) { Strew(); return; } var w = SandWorld.Get(); if (SandWorld.Men.Count == 0) w.sortLayer = layer; w.Fill(PitL + .1f, PitR - .1f, u => floorAt[Mathf.Clamp((int)(u / Px) - X0, 0, W - 1)] * Px, u => -.07f + .05f * Mathf.Sin(u * 1.9f) + .03f * Mathf.Sin(u * 4.7f)); }
        void Water(WaterBehaviour like)
        {
            if (like != null) { WaterField.Lift = like.Buoyancy; int top = int.MinValue, lay = 0; foreach (var q in like.GetComponentsInChildren<SpriteRenderer>(true)) if (q.sortingOrder > top) { top = q.sortingOrder; lay = q.sortingLayerID; } if (top > int.MinValue) WaterField.Look(lay, top); }
            wetAt = 5;
        }

        void OnDestroy() { if (me == this) { me = null; WaterField.Drain(); } if (backTex != null) Destroy(backTex); foreach (var o in made) if (o != null) Destroy(o); }


        Color32[] px; const int OW = 4200, F0 = 1442; const float T = 508f;
        int PX(float x) { return Mathf.RoundToInt((x - OW * .5f) * K) - X0; } int PY(float y) { return Mathf.RoundToInt((F0 - y) * K) - Y0; }
        void Dot(int x, int y, float r, float g, float b, float a) { if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return; int i = y * W + x; var c = px[i]; px[i] = new Color32((byte)Mathf.Clamp(c.r + (r - c.r) * a, 0f, 255f), (byte)Mathf.Clamp(c.g + (g - c.g) * a, 0f, 255f), (byte)Mathf.Clamp(c.b + (b - c.b) * a, 0f, 255f), 255); }
        void Glow(int x, int y, float r, float g, float b, float a) { if (x < 0 || y < 0 || x >= W || y >= H) return; int i = y * W + x; var c = px[i]; px[i] = new Color32((byte)Mathf.Min(255f, c.r + r * a), (byte)Mathf.Min(255f, c.g + g * a), (byte)Mathf.Min(255f, c.b + b * a), 255); }
        void Rect1(float x, float y, float w, float h, float r, float g, float b, float a) { int x0 = PX(x), x1 = Mathf.Max(x0 + 1, PX(x + w)), y1 = PY(y), y0 = Mathf.Min(y1 - 1, PY(y + h)); for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) Dot(i, j, r, g, b, a); }
        void Streak(float x, float y, float l, float w, float a) { int x0 = PX(x), n = Mathf.Max(1, (int)(w * K)); for (int i = 0; i < n; i++) { float q = l * Random.Range(.45f, 1f) * K; int y0 = PY(y + Random.Range(-3f, 6f)); for (int j = 0; j < q; j++) Dot(x0 + i, y0 - j, 18, 12, 8, a * (1f - j / q)); } }
        void Crack(float x, float y, float a, int n) { for (int i = 0; i < n; i++) { a += Random.Range(-.5f, .5f); float X = x + Mathf.Cos(a) * Random.Range(6f, 17f), Y = y + Mathf.Sin(a) * Random.Range(6f, 17f); for (int q = 0; q <= 6; q++) { int u = PX(Mathf.Lerp(x, X, q / 6f)), v = PY(Mathf.Lerp(y, Y, q / 6f)); Dot(u, v, 8, 6, 5, .5f); Dot(u + 1, v - 1, 255, 236, 206, .06f); } x = X; y = Y; if (n > 5 && Random.value < .16f) Crack(x, y, a + (Random.value < .5f ? -.8f : .8f), (int)(n * .4f)); } }
        void Pipe(float x0, float y0, float x1, float y1, float r, float cr, float cg, float cb)
        {
            bool v = x0 == x1; float L = v ? y1 - y0 : x1 - x0; int R = Mathf.Max(1, Mathf.RoundToInt(r * K)), len = (int)(L * K), ax = PX(x0), ay = PY(y0);
            for (int q = 0; q < len; q++) for (int i = -R; i <= R; i++) { int x = v ? ax + i : ax + q, y = v ? ay - q : ay - i; Dot(v ? x + 3 : x, v ? y : y - 3 - R, 0, 0, 0, .3f); }
            for (int q = 0; q < len; q++) { bool clamp = (q + 23) % 80 < 4; for (int i = -R - (clamp ? 1 : 0); i <= R + (clamp ? 1 : 0); i++) { float u = (i + R) / (2f * R + .01f), k = u < .28f ? .5f + u * 2.7f : u < .42f ? 1.25f : 1.05f - (u - .42f) * 1.36f; if (clamp) k *= .72f; if (Hash(q / 7, ax + ay) > .9f) { k *= .9f; } Dot(v ? ax + i : ax + q, v ? ay - q : ay - i, cr * k, cg * k, cb * k, 1f); } }
        }

        void Backdrop()
        {
            var old = Random.state; Random.InitState(1187); px = new Color32[W * H]; int l = PX(156), r = PX(OW - 156), top = PY(548), fl = PY(F0);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float n = Hash(x, y) - .5f, n2 = Hash(x >> 2, y >> 2) - .5f, n3 = Hash(x / 19, y / 15) - .5f; if (x >= l && x < r && y >= fl && y < top) { float k = 1f + n * .09f + n2 * .08f + n3 * .14f, d = 1f - (y - fl) / (float)(top - fl), sh = d < .35f ? .78f - d / .35f * .28f : d < .8f ? .5f - (d - .35f) / .45f * .2f : .3f + (d - .8f) * .8f; k *= 1f - sh * .82f; px[y * W + x] = new Color32((byte)(92 * k), (byte)(85 * k), (byte)(76 * k), 255); }
                    else { float k = .23f + n * .05f + n2 * .06f + n3 * .06f; px[y * W + x] = new Color32((byte)(62 * k), (byte)(53 * k), (byte)(44 * k), 255); }
                }
            for (int i = 0; i < 34; i++) Crack(Random.Range(160f, OW - 160f), Random.Range(650f, F0 - 60f), Random.value * 6.28f, Random.Range(4, 15)); for (int i = 0; i < 120; i++) Streak(Random.Range(170f, OW - 220f), i % 2 == 1 ? 548f : Random.Range(560f, F0 - 200f), Random.Range(60f, 420f), Random.Range(4f, 46f), Random.Range(.1f, .3f));
            for (int i = 0; 156 + i * 246 < OW - 156; i++)
            {
                float x = 156 + i * 246; for (float y = F0 - 240; y > 548; y -= 240) { Rect1(x, y, 246, 2.7f, 0, 0, 0, .42f); Rect1(x, y + 2.7f, 246, 2.7f, 255, 238, 210, .06f); } Rect1(x, 548, 2.7f, F0 - 548, 0, 0, 0, .46f); Rect1(x + 2.7f, 548, 2.7f, F0 - 548, 255, 238, 210, .05f); if (i % 2 == 1) Rect1(x, 548, 246, F0 - 548, 0, 0, 0, .06f);
                for (float y = F0 - 300; y > 560; y -= 240) foreach (int q in new[] { 46, 200 }) foreach (int v in new[] { 0, 118 }) { if (y + v < 556) continue; Rect1(x + q - 4, y + v - 4, 8, 8, 6, 5, 4, .55f); Rect1(x + q - 2, y + v - 2, 5, 5, 4, 3, 2, .9f); if (Random.value > .5f) Streak(x + q - 2, y + v + 3, Random.Range(30f, 120f), 5, .3f); }
            }
            foreach (int x in new[] { 1330, 2380, 2960 }) { for (int i = 0; i < 28; i++) { float u = i / 28f, k = u < .2f ? .62f + u * 1.9f : 1f - (u - .2f) * .84f; Rect1(x + i * 74f / 28f, 548, 2.7f, F0 - 548, 88 * k, 79 * k, 69 * k, .72f); } Rect1(x + 74, 548, 26, F0 - 548, 0, 0, 0, .4f); }
            foreach (var s in new[] { "B1", "B2", "B3" }) { float x = s == "B1" ? 820 : s == "B2" ? 2140 : 3400; string[] pic = Big(s); int w9 = (int)(240 * K), h9 = (int)(150 * K), ux = PX(x - 110), uy = PY(F0 - 410); for (int q = 0; q < h9; q++) for (int p = 0; p < w9; p++) { if (pic[q * 9 / h9][p * 15 / w9] != '#') continue; float worn = Hash((ux + p) / 7, (uy - q) / 4) * .6f + Hash(ux + p, uy - q) * .4f; if (worn > .24f) Dot(ux + p, uy - q, 206, 190, 160, .05f + worn * .12f); } }
            for (float x = 156; x < OW - 156; x += 2.7f) { bool gap = Hash((int)x / 9, 71) > .72f; if (!gap) Rect1(x, F0 - 96, 2.7f, 13, 150, 112, 38, .24f * (.6f + Hash((int)x, 5) * .5f)); }
            Pipe(156, T + 64, OW - 156, T + 64, 17, 74, 66, 56); Pipe(156, T + 112, OW - 156, T + 112, 8, 92, 60, 42); Pipe(1720, 548, 1720, F0, 11, 74, 66, 56); Pipe(2684, T + 112, 2684, F0 - 150, 8, 92, 60, 42);
            foreach (int x in new[] { 620, 1900, 3180 }) { Rect1(x - 70, F0 - 424, 140, 92, 26, 22, 19, 1f); Rect1(x - 64, F0 - 418, 128, 80, 10, 9, 8, 1f); for (int i = 0; i < 8; i++) { Rect1(x - 60, F0 - 412 + i * 10, 120, 5, 56, 49, 42, 1f); Rect1(x - 60, F0 - 412 + i * 10, 120, 2.7f, 92, 84, 74, .6f); } Streak(x - 60, F0 - 334, 170, 116, .3f); }
            for (int i = 0; i < 9; i++) Lamp(440 + i * 420, T + 168);
            for (int y = fl; y < top; y++) for (int x = l; x < r; x++) { int e = Mathf.Min(top - y, Mathf.Min(x - l, r - 1 - x)); float a = Mathf.Max(0f, 1f - (top - y) / 44f) * .6f; a = Mathf.Max(a, Mathf.Max(0f, 1f - Mathf.Min(x - l, r - 1 - x) / 48f) * .6f); a = Mathf.Max(a, Mathf.Max(0f, 1f - (y - fl) / 26f) * .42f); if (a > 0f) Dot(x, y, 0, 0, 0, a); }
            backTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; backTex.SetPixels32(px); backTex.Apply(false, true); px = null; Random.state = old;
            var g = new GameObject("Bunker back"); g.transform.SetParent(transform, false); g.transform.position = new Vector3(0f, (Y0 + H * .5f) * Px, 5f); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(backTex, new Rect(0, 0, W, H), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); sr.sortingLayerID = back; sr.sortingOrder = -32000;
        }
        static string[] Big(string s)
        {
            string[] b = { "#####..", "##..##.", "##...##", "##..##.", "#####..", "##..##.", "##...##", "##..##.", "#####.." }, d = s == "B1" ? new[] { "..##...", ".###...", "####...", "..##...", "..##...", "..##...", "..##...", "..##...", "######." } : s == "B2" ? new[] { ".#####.", "##...##", ".....##", "....##.", "...##..", "..##...", ".##....", "##.....", "#######" } : new[] { "######.", ".....##", ".....##", ".....##", "..####.", ".....##", ".....##", ".....##", "######." };
            var r = new string[9]; for (int i = 0; i < 9; i++) r[i] = b[i] + "." + d[i]; return r;
        }
        void Lamp(float x, float y)
        {
            Rect1(x - 1.4f, 548, 2.8f, y - 562, 12, 10, 9, 1f); for (int i = 0; i < 7; i++) Rect1(x - 8 - i * 3.6f, y - 18 + i * 2.7f, 16 + i * 7.2f, 2.8f, 29, 25, 22, 1f);
            int cx = PX(x), cy = PY(y), fl = PY(F0); for (int j = cy; j >= fl; j--) { float d = (cy - j) / (float)(cy - fl), half = (20f + 230f * d) * K; for (int i = -(int)half; i <= (int)half; i++) { float e = 1f - Mathf.Abs(i) / half; Glow(cx + i, j, 255, 206, 142, (.115f - .085f * d) * Mathf.Min(1f, e * 2.2f)); } }
            for (int j = -70; j <= 70; j++) for (int i = -70; i <= 70; i++) { float d = Mathf.Sqrt(i * i + j * j) / 70f; if (d < 1f) Glow(cx + i, cy + j, 255, 206, 142, .2f * (1f - d) * (1f - d)); } Rect1(x - 25, y, 50, 5, 255, 232, 184, 1f);
        }
static AudioClip[] switches; readonly List<Object> made = new List<Object>();

        void Lamps()
        {
            var g = new GameObject("Bunker lights"); g.transform.SetParent(transform, false); var c = g.AddComponent<BunkerLights>(); foreach (float x in new[] { -5f, 5f }) { var q = Far(g.transform, x); if (q != null) c.fill.Add(q); }
            for (int i = 0; i < 9; i++)
            {
                var l = ModAPI.CreateLight(g.transform, new Color(1f, .9f, .74f, 1f), 8f, 0f); if (l == null) continue; l.transform.position = new Vector3((440 + i * 420 - OW * .5f) * .0109f, (F0 - T - 180f) * .0109f, 0f); l.Brightness = 0f; c.lamps.Add(l);
            }
            c.Sounds(switches, made); LightSwitch.Make(transform, c, new Vector2(-2.05f, 1.45f), back, made);
        }
        internal const float Fill = 1.48f;
        LightSprite Far(Transform on, float x) { return Far(on, x, new Color(1f, .97f, .92f, 1f)); }
        LightSprite Far(Transform on, float x, Color tint) { var l = ModAPI.CreateLight(on, tint, 104f, 0f); if (l == null) return null; l.transform.localScale = new Vector3(312f, 104f, 1f); l.transform.position = new Vector3(x, 30f, 0f); l.Brightness = 0f; return l; }

        void Distance() { if (transform.parent == null || far <= 0f) return; var p = transform.parent.GetComponent<PlayAudioAtRandom>(); if (p != null) p.Radius = Mathf.Max(p.Radius, far); }
    }

    public class BunkerLights : MonoBehaviour
    {
        internal readonly List<LightSprite> fill = new List<LightSprite>(); internal readonly List<LightSprite> lamps = new List<LightSprite>(); internal bool on, quiet; internal float gain = Bunker.Fill; internal static float level = 1f; float[] lit = new float[9], due = new float[9]; AudioSource sound; AudioClip[] clicks; bool asked, known, settled = true;
        internal void Sounds(AudioClip[] borrowed, List<Object> made)
        {
            sound = gameObject.AddComponent<AudioSource>(); sound.playOnAwake = false; sound.spatialBlend = 0f; clicks = borrowed; if (clicks != null && clicks.Length > 0) return;
            const int rate = 22050; var d = new float[rate / 4]; var rnd = new System.Random(7); float a = 0f; for (int i = 0; i < d.Length; i++) { float q = i / (float)rate; a += ((float)rnd.NextDouble() * 2f - 1f - a) * .35f; d[i] = a * Mathf.Exp(-q * 70f) * .8f + Mathf.Sin(q * 6.2832f * 96f) * Mathf.Exp(-q * 26f) * .5f; }
            var c = AudioClip.Create("Bunker lamp", d.Length, 1, rate, false); c.SetData(d, 0); made.Add(c); clicks = new[] { c };
        }
        void Start() { Switch(true, .9f); }
        internal void Toggle() { Switch(!on, 0f); }
        internal void Switch(bool to, float wait) { on = to; settled = false; for (int i = 0; i < 9; i++) due[i] = quiet ? 0f : to ? Time.time + wait + i * .24f + Random.Range(0f, .1f) : 0f; if (!to && !quiet) Click(.5f); var c = MapConfig.Instance; if (c != null && c.Settings != null) { c.Settings.Floodlights = to; asked = to; known = true; } }
        internal void Brighter(float by) { level = Mathf.Clamp(level + by, .2f, 6f); settled = false; ModAPI.Notify("Bunker lights: " + Mathf.RoundToInt(level * 100f) + "%"); }
        void Click(float v) { if (sound != null && clicks != null && clicks.Length > 0) sound.PlayOneShot(clicks[Random.Range(0, clicks.Length)], v); }
        void Update()
        {
            var c = MapConfig.Instance; if (c != null && c.Settings != null) { bool want = c.Settings.Floodlights; if (!known) { known = true; asked = want; } else if (want != asked) { asked = want; if (want != on) Switch(want, 0f); } }
            if (settled) return; settled = true; float sum = 0f;
            for (int i = 0; i < 9; i++)
            {
                float was = lit[i]; if (!on) lit[i] = Mathf.Max(0f, was - Time.deltaTime * 9f); else if (Time.time >= due[i]) { if (was == 0f && !quiet) Click(.35f); lit[i] = quiet ? 1f : Mathf.Min(1f, was + Time.deltaTime * 2.6f); }
                if (on ? lit[i] < 1f : lit[i] > 0f) settled = false; float k = lit[i]; if (on && k < .8f && k > 0f) k *= Mathf.PerlinNoise(Time.time * 24f, i * 7.3f) > .45f ? 1f : .25f;
                sum += k; if (i < lamps.Count && lamps[i] != null) lamps[i].Brightness = k * .14f * level;
            }
            for (int i = 9; i < lamps.Count; i++) if (lamps[i] != null) lamps[i].Brightness = sum / 9f * .14f * level;
            foreach (var q in fill) if (q != null) q.Brightness = gain * level * sum / 9f;
        }
    }

    public class LightSwitch : MonoBehaviour
    {
        BunkerLights lights; SpriteRenderer sr; Texture2D tex; int shown = -1; const int W = 19, H = 27; const float Px = ModAPI.PixelSize;
        internal static void Make(Transform parent, BunkerLights l, Vector2 at, int layer, List<Object> made)
        {
            var g = new GameObject("Light switch", typeof(SpriteRenderer)); g.transform.SetParent(parent, false); g.transform.position = at; var s = g.AddComponent<LightSwitch>(); s.lights = l; s.sr = g.GetComponent<SpriteRenderer>(); s.tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; made.Add(s.tex); s.Draw(0, -1);
            s.sr.sprite = Sprite.Create(s.tex, new Rect(0, 0, W, H), new Vector2(.5f, .5f), 1f / Px, 0, SpriteMeshType.FullRect); s.sr.sortingLayerID = layer; s.sr.sortingOrder = -31000;
            var q = ModAPI.CreateLight(g.transform, new Color(1f, .82f, .66f, 1f), 2.6f, 1.6f); if (q != null) q.transform.localPosition = new Vector3(0f, .05f, 0f);
        }
        int Under()
        {
            if (Global.main == null || Global.ActiveUiBlock || Global.main.GetPausedMenu()) return -1; Vector2 p = (Vector2)Global.main.MousePosition - (Vector2)transform.position; float x = p.x / Px + W * .5f, y = H * .5f - p.y / Px;
            if (x < -2f || y < -2f || x > W + 2f || y > H + 2f) return -1; return y < 17f ? 0 : x < W * .5f ? 1 : 2;
        }
        void Update()
        {
            if (lights == null) return; int u = Under(), key = (lights.on ? 1 : 0) + (u + 1) * 2; if (key != shown) Draw(key, u); if (u < 0) return;
            if (!Input.GetMouseButtonDown(0) && !(InputSystem.Has("activateDirect") && InputSystem.Down("activateDirect"))) return; if (u == 0) lights.Toggle(); else lights.Brighter(u == 1 ? -.15f : .15f);
        }
        void Draw(int key, int u)
        {
            bool on = (key & 1) == 1; shown = key; var px = new Color32[W * H]; Color32 plate = new Color32(96, 93, 87, 255), edge = new Color32(38, 36, 34, 255), hole = new Color32(26, 25, 24, 255), hot = new Color32(255, 226, 170, 255), pale = new Color32(206, 200, 188, 255);
            Pix.Box(px, W, H, 0, 0, W, H, plate); Pix.Edge(px, W, H, 0, 0, W, H, edge); Pix.Box(px, W, H, 1, 1, W - 2, 1, new Color32(148, 144, 134, 255)); Pix.Box(px, W, H, 6, 3, 7, 12, hole); if (u == 0) Pix.Edge(px, W, H, 5, 2, 9, 14, hot);
            int y = on ? 4 : 9; Pix.Box(px, W, H, 7, y, 5, 5, new Color32(178, 58, 38, 255)); Pix.Box(px, W, H, 7, y, 5, 1, new Color32(234, 112, 80, 255)); Pix.Box(px, W, H, 3, 4, 1, 2, on ? new Color32(130, 240, 120, 255) : new Color32(126, 30, 24, 255));
            for (int k = 0; k < 2; k++) { int x = k == 0 ? 2 : 10; Pix.Box(px, W, H, x, 18, 7, 7, hole); if (u == k + 1) Pix.Edge(px, W, H, x, 18, 7, 7, hot); Pix.Box(px, W, H, x + 2, 21, 3, 1, pale); if (k == 1) Pix.Box(px, W, H, x + 3, 20, 1, 3, pale); }
            tex.SetPixels32(px); tex.Apply(false, false);
        }
    }

    public class Rubble : MonoBehaviour
    {
        SandGrid grid; Rigidbody2D rb; PhysicalBehaviour ph; readonly List<BoxCollider2D> boxes = new List<BoxCollider2D>(); bool over; float at; static readonly ContactPoint2D[] hits = new ContactPoint2D[8];
        internal static Rubble Make(Vector2 mid, int w, int h, int layer)
        {
            var go = new GameObject("Rubble", typeof(SpriteRenderer)); go.layer = LayerMask.NameToLayer("Objects"); go.transform.position = mid; var r = go.AddComponent<Rubble>(); var g = r.grid = new SandGrid(w, h, new Vector2(w * .5f, h * .5f), 1f / ModAPI.PixelSize, go.transform); g.cost = .3f; g.grit = true; g.sr = go.GetComponent<SpriteRenderer>(); g.sr.sortingLayerID = layer; g.sr.sortingOrder = -200; return r;
        }
        internal void Put(int x, int y, Color32 c) { int i = y * grid.w + x; if (grid.solid[i]) return; grid.solid[i] = true; grid.col[i] = c; grid.total++; }
        internal void Finish()
        {
            grid.Fill(); grid.Flush(); grid.sr.sprite = grid.MakeSprite(); rb = gameObject.AddComponent<Rigidbody2D>(); rb.useAutoMass = false; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; Weigh(); grid.Boxes(boxes, gameObject, 3, SandWorld.Get().mat);
            ph = gameObject.AddComponent<PhysicalBehaviour>(); ph.Properties = ModAPI.FindPhysicalProperties("Concrete"); ph.SpawnSpawnParticles = false; ph.Deletable = true; gameObject.AddComponent<AudioSourceTimeScaleBehaviour>(); at = Time.time;
        }
        void Weigh() { rb.mass = Mathf.Clamp(grid.count * ModAPI.PixelSize * ModAPI.PixelSize * 3.4f, .04f, 90f); }
        void Shot(global::Shot s) { if (!over) grid.Knock(s.point, 1.6f + Mathf.Min(6f, s.damage * .035f), s.normal * 3f, 1.6f, null); }
        void OnFragmentHit(float f) { if (!over) grid.Knock(grid.World(Random.Range(0, grid.w * grid.h)), Mathf.Clamp(3f + f * .6f, 3f, 12f), Random.insideUnitCircle * 4f, 2f, null); }
        void OnCollisionEnter2D(Collision2D c)
        {
            if (over || Time.time - at < .1f) return; float v = c.relativeVelocity.magnitude; if (v < 6f) return; int n = c.GetContacts(hits); if (n == 0) return; grid.Knock(hits[0].point, Mathf.Clamp((v - 4f) * .55f, 1f, 9f), hits[0].normal * 1.6f, 1.6f, null);
        }
        void FixedUpdate()
        {
            if (over || !grid.changed || Time.time - at < .06f) return; at = Time.time; grid.DropLoose(false, rb.velocity, null); if (grid.count < 40) { Crumble(); return; } grid.Boxes(boxes, gameObject, 3, SandWorld.Get().mat); Weigh(); if (ph != null) ph.ResetColliderArray(); SandWorld.Get().Stir(gameObject);
        }
        internal void Crumble() { if (over) return; over = true; foreach (var b in boxes) b.enabled = false; grid.DropAll(rb.velocity, .6f, null, .5f); Destroy(gameObject); }
        void LateUpdate() { grid.Flush(); }
        void OnDestroy() { if (grid != null) grid.Free(); }
    }
}
