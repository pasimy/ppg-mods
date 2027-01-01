
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Frost
    {
        class Thrower { internal FlamethrowerBehaviour f; internal PhysicalBehaviour ph; internal GameObject was; internal bool used; internal int born; }
        class Arcs { internal LightningGunBehaviour b; internal bool used; internal Vector2 at; internal float a; internal int n; }
        static readonly List<Thrower> throwers = new List<Thrower>(); static readonly List<Arcs> arcs = new List<Arcs>(); static readonly List<ParticleSystem> hung = new List<ParticleSystem>(); static readonly List<ParticleSystem> stay = new List<ParticleSystem>();
        internal static readonly List<Puff> puffs = new List<Puff>(); static readonly Dictionary<int, int> spots = new Dictionary<int, int>(); static readonly Dictionary<GameObject, GameObject> own = new Dictionary<GameObject, GameObject>(); static int tick; internal static int Held { get { int n = 0; foreach (var p in puffs) if (p != null && p.held) n++; return n; } } internal static int Hung { get { return hung.Count; } }

        static GameObject Own(GameObject p) { GameObject g; if (own.TryGetValue(p, out g) && g != null) return g; g = Object.Instantiate(p, new Vector3(0f, -5000f, 0f), Quaternion.identity); g.SetActive(false); g.name = p.name; g.AddComponent<Puff>(); own[p] = g; return g; }
        internal static void Add(FlamethrowerBehaviour f) { if (f == null || f.particlePrefab == null) return; throwers.Add(new Thrower { f = f, ph = f.GetComponent<PhysicalBehaviour>(), was = f.particlePrefab }); f.particlePrefab = Own(f.particlePrefab); }
        internal static void Add(LightningGunBehaviour b) { if (b == null || b.Phys == null || b.ParticleSystem == null) return; var a = new Arcs { b = b, used = b.Phys.IsBeingUsedContinuously() }; Mark(a); arcs.Add(a); if (b.ParticleSystem.isPlaying && b.ParticleSystem.particleCount > 0) Hang(a); }
        static void Mark(Arcs a) { a.at = a.b.transform.position; a.a = a.b.transform.eulerAngles.z; a.n = 0; }

        internal static void Born(Puff p) { if (!puffs.Contains(p)) puffs.Add(p); foreach (var t in throwers) t.born = tick; }
        internal static bool Room(Transform t) { if (puffs.Count > 170) return false; int k = Mathf.RoundToInt(t.position.x / .35f) * 7919 ^ Mathf.RoundToInt(t.position.y / .35f) * 104729 ^ Mathf.RoundToInt(t.eulerAngles.z / 14f) * 1299709, n; spots.TryGetValue(k, out n); if (n >= 5) return false; spots[k] = n + 1; return true; }

        internal static void Keep()
        {
            tick++; puffs.RemoveAll(q => q == null || !q.gameObject.activeSelf);
            foreach (var t in throwers)
            {
                if (t.f == null || t.ph == null) continue; bool u = t.f.enabled && t.ph.Wetness <= 0f && t.ph.IsBeingUsedContinuously(); if (u && !t.used) t.born = tick;
                if (!u && t.used) foreach (var p in puffs) p.Hold(); else if (u && tick - t.born > 6) { t.born = tick; int k = 0; foreach (var p in puffs) if (p.held) { p.Let(); if (++k > 9) break; } }
                t.used = u;
            }
            foreach (var a in arcs)
            {
                if (a.b == null || a.b.ParticleSystem == null) continue; bool u = a.b.enabled && a.b.Phys.IsBeingUsedContinuously(); a.n++; if (u && !a.used) Mark(a);
                if (!u && a.used) Hang(a); else if (u && a.n > 5 && hung.Count < 14 && (((Vector2)a.b.transform.position - a.at).sqrMagnitude > .5f || Mathf.Abs(Mathf.DeltaAngle(a.a, a.b.transform.eulerAngles.z)) > 15f)) Hang(a); a.used = u;
            }
        }
        static void Hang(Arcs a)
        {
            var b = a.b; var s = b.ParticleSystem; Mark(a); if (s.particleCount == 0) return; var t = s.transform; if (t == b.transform || t.parent == null || b.LoopSource != null && b.LoopSource.transform.IsChildOf(t)) { if (!b.Phys.IsBeingUsedContinuously()) { s.Pause(); if (!stay.Contains(s)) stay.Add(s); } return; }
            var g = Object.Instantiate(t.gameObject, t.parent); g.name = t.name; g.transform.localPosition = t.localPosition; g.transform.localRotation = t.localRotation; g.transform.localScale = t.localScale; var n = g.GetComponent<ParticleSystem>(); n.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (b.TargetPosition != null && b.TargetPosition != t && b.TargetPosition.IsChildOf(t)) { var k = g.transform.Find(b.TargetPosition.name); if (k != null) b.TargetPosition = k; } else if (b.TargetPosition == t) b.TargetPosition = g.transform;
            t.SetParent(null, true); s.Pause(); hung.Add(s); b.ParticleSystem = n; if (b.enabled && b.Phys.IsBeingUsedContinuously()) n.Play(); while (hung.Count > 20) { if (hung[0] != null) Object.Destroy(hung[0].gameObject); hung.RemoveAt(0); }
        }
        internal static bool Mine(ParticleSystem s) { return s.GetComponentInParent<LightningGunBehaviour>() != null || s.GetComponentInParent<Puff>() != null || hung.Contains(s); }
        internal static void Go()
        {
            foreach (var t in throwers) if (t.f != null) t.f.particlePrefab = t.was; throwers.Clear(); foreach (var p in puffs) if (p != null) p.Let(); puffs.Clear(); spots.Clear(); arcs.Clear();
            foreach (var s in hung) if (s != null) { s.Play(); s.Stop(); Object.Destroy(s.gameObject, 2f); } hung.Clear(); foreach (var s in stay) if (s != null) { s.Play(); s.Stop(); } stay.Clear();
        }
    }

    public class Puff : MonoBehaviour
    {
        internal bool held; int age, till; ParticleSystem[] all; ReturnToPoolAfterTime back;
        void OnPoolableInitialised(ObjectPoolBehaviour p) { if (all == null) { all = GetComponentsInChildren<ParticleSystem>(true); back = GetComponent<ReturnToPoolAfterTime>(); } held = false; age = 0; till = Random.Range(4, 26); if (back != null) back.enabled = true; if (Clock.On) Frost.Born(this); }
        void FixedUpdate() { if (held || !Clock.On || ++age != till) return; if (Frost.Room(transform)) Hold(); }
        internal void Hold() { if (held || all == null || !gameObject.activeSelf) return; held = true; foreach (var s in all) if (s != null) s.Pause(); if (back != null) back.enabled = false; }
        internal void Let() { if (!held) return; held = false; age = 9999; foreach (var s in all) if (s != null && s.isPaused) s.Play(); if (back != null) back.enabled = true; }
    }
}
