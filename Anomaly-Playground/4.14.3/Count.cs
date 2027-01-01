
using UnityEngine;

namespace SiltMod
{
    public class SandCount : MonoBehaviour
    {
        static bool On { get { return Global.main != null && Global.main.ShowLimbStatus; } }
        bool shown;
        const int W = 46, H = 11;
        SiltBody body; SpriteRenderer sr; Texture2D tex; readonly Color32[] px = new Color32[W * H]; float next; int was = -1;

        internal static SandCount Make(SiltBody b)
        {
            var go = new GameObject("Silt sand count", typeof(Optout)); var c = go.AddComponent<SandCount>(); c.body = b;
            c.tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            c.sr = go.AddComponent<SpriteRenderer>(); c.sr.sprite = Sprite.Create(c.tex, new Rect(0, 0, W, H), new Vector2(.5f, 0f), 1f, 0, SpriteMeshType.FullRect);
            var r = b.limbs[0].skin; c.sr.sortingLayerID = r.sortingLayerID; c.sr.sortingOrder = r.sortingOrder + 900;
            return c;
        }

        void Dot(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) px[y * W + x] = c; }

        void Draw()
        {
            float has = body.Has(), over = body.mode == Mode.Whole ? Mathf.Max(0f, body.reserve) : 0f, own = has - over; int key = Mathf.RoundToInt(own) * 100003 + Mathf.RoundToInt(over); if (key == was) return; was = key;
            Color32 none = new Color32(0, 0, 0, 0), dark = new Color32(16, 12, 8, 215), light = new Color32(236, 206, 146, 255);
            for (int i = 0; i < px.Length; i++) px[i] = none;
            string s = Mathf.RoundToInt(own).ToString() + (over >= 1f ? " +" + Mathf.RoundToInt(over) : ""); int x = (W - Pix.Wide(s)) / 2;
            Pix.Text(px, W, H, x, 0, s, light);
            int full = Mathf.RoundToInt(Mathf.Clamp01(own / body.Whole1) * (W - 2));
            for (int i = 0; i < W; i++) for (int y = 0; y < 4; y++) Dot(i, y, dark);
            for (int i = 0; i < full; i++) { Dot(i + 1, 2, new Color32(226, 190, 126, 255)); Dot(i + 1, 1, new Color32(186, 148, 90, 255)); }
            tex.SetPixels32(px); tex.Apply(false, false);
        }

        void LateUpdate()
        {
            if (body == null) { Destroy(gameObject); return; }
            bool on = On, fresh = on && !shown; shown = on; sr.enabled = on; if (!on) return;
            if (Time.unscaledTime > next) { next = Time.unscaledTime + .12f; Draw(); }
            float s = Pix.Scale(260f);
            transform.localScale = new Vector3(s, s, 1f);
            Vector2 p = body.Top; transform.position = Vector2.Lerp(transform.position, p + new Vector2(0f, s * 5f), (p - (Vector2)transform.position).sqrMagnitude > 9f || fresh ? 1f : .25f);
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }
    }
}
