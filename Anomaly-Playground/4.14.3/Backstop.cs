
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Backstop : MonoBehaviour
    {
        static Backstop wall, sand; bool isSand; PhysicalBehaviour ph; static int until = -1; static readonly List<Transform> put = new List<Transform>();
        internal static void Ready() { if (wall == null) wall = Make(false); if (sand == null) sand = Make(true); }
        static Backstop Make(bool s)
        {
            var go = new GameObject(s ? "Sand backstop" : "Wall backstop", typeof(SpriteRenderer), typeof(Optout)); go.transform.position = new Vector3(0f, -860f, 0f); var r = go.AddComponent<Rigidbody2D>(); r.bodyType = RigidbodyType2D.Static;
            var b = go.AddComponent<Backstop>(); b.isSand = s; var p = b.ph = go.AddComponent<PhysicalBehaviour>(); p.SpawnSpawnParticles = false; p.PlaySliderSound = false; p.Deletable = false; p.Properties = s ? Quiet.Stone() : ModAPI.FindPhysicalProperties("Concrete"); p.BulletPenetration = false; if (s) { var q = Instantiate(p.Properties); q.Softness = 1f; p.Properties = q; p.OverrideShotSounds = new AudioClip[0]; }
            p.enabled = false;
            return b;
        }
        void Awake() { if (!listening) { listening = true; ModAPI.OnGunShot += Fired; } }
        static bool listening; void OnDestroy() { if (this == wall) wall = null; if (this == sand) sand = null; if (wall == null && sand == null && listening) { listening = false; ModAPI.OnGunShot -= Fired; } }
        static void Fired(object o, FirearmBehaviour f) { Open(); }
        internal static void Open() { if (wall == null || Global.main == null) return; until = Time.frameCount + 24; Put(); }
        static void Put()
        {
            if (put.Count > 0) return; var d = Global.main.PhysicalObjectsInWorldByTransform; if (d == null) return;
            if (Bunker.me != null) foreach (var s in Bunker.me.Slabs) if (s != null) Add(d, s.transform, wall); foreach (var t in SandWorld.Tops) if (t != null) Add(d, t.transform, sand);
        }
        static void Add(Dictionary<Transform, PhysicalBehaviour> d, Transform t, Backstop b) { if (b == null || b.ph == null || d.ContainsKey(t)) return; d[t] = b.ph; put.Add(t); }
        static void Take() { if (put.Count == 0) return; if (Global.main != null) { var d = Global.main.PhysicalObjectsInWorldByTransform; foreach (var t in put) if (!ReferenceEquals(t, null)) d.Remove(t); } put.Clear(); }
        void Update() { if (this == wall && Time.frameCount <= until && Global.main != null) Put(); }
        void FixedUpdate() { if (this == wall) Take(); }
        void Shot(global::Shot s)
        {
            if (!isSand && Bunker.me != null) Bunker.me.Struck(s); if (SandWorld.me != null) SandWorld.me.Struck(s.point, s.normal, s.damage);
        }
    }
}
