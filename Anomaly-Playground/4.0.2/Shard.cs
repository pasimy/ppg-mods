
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Shard : MonoBehaviour
    {
        static int n; internal static bool Room { get { return n < 44; } }
        SandGrid grid; Rigidbody2D rb; float born, life, cutAt; bool over; static readonly ContactPoint2D[] hits = new ContactPoint2D[8]; static PhysicalProperties glass;

        internal static void Make(SandGrid from, List<int> cells, Vector2 v, float share)
        {
            int x0 = 9999, y0 = 9999, x1 = -1, y1 = -1; foreach (int i in cells) { int x = i % from.w, y = i / from.w; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            int w = x1 - x0 + 1, h = y1 - y0 + 1; var go = new GameObject("Glass", typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects");
            go.transform.position = from.t.TransformPoint(new Vector2((x0 + w * .5f - from.pivot.x) / from.ppu, (y0 + h * .5f - from.pivot.y) / from.ppu)); go.transform.rotation = from.t.rotation; go.transform.localScale = from.t.lossyScale;
            var s = go.AddComponent<Shard>(); n++; s.born = Time.time; s.life = Random.Range(5f, 9f);
            var g = s.grid = new SandGrid(w, h, new Vector2(w * .5f, h * .5f), from.ppu, go.transform); g.cost = from.cost * share; g.grit = from.grit;
            foreach (int i in cells) { int j = (i / from.w - y0) * w + i % from.w - x0; g.solid[j] = true; g.col[j] = from.col[i]; g.total++; }
            g.Fill(); g.Vitrify(); g.sr = go.GetComponent<SpriteRenderer>(); g.sr.sprite = g.MakeSprite(); if (from.sr != null) { g.sr.sortingLayerID = from.sr.sortingLayerID; g.sr.sortingOrder = from.sr.sortingOrder + 1; } g.Flush();
            var rb = s.rb = go.AddComponent<Rigidbody2D>(); rb.useAutoMass = false; rb.mass = Mathf.Min(.018f, .008f + cells.Count * .0006f); rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            g.Boxes(new List<BoxCollider2D>(), go, Mathf.Min(w, h) < 4 ? 1 : 2, SandWorld.Get().mat);
            if (glass == null) glass = ModAPI.FindPhysicalProperties("Glass"); var p = go.AddComponent<PhysicalBehaviour>(); p.Properties = glass != null ? glass : Quiet.Stone(); p.SpawnSpawnParticles = false; p.PlaySliderSound = false; p.Deletable = true; go.AddComponent<AudioSourceTimeScaleBehaviour>();
            rb.velocity = v; rb.angularVelocity = Random.Range(-420f, 420f);
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (over) return; float v = c.relativeVelocity.magnitude; int k = c.GetContacts(hits); Vector2 at = k > 0 ? hits[0].point : (Vector2)transform.position; var l = c.collider != null ? c.collider.GetComponent<LimbBehaviour>() : null;
            if (l != null && l.GetComponent<SiltLimb>() == null && v > 3.5f && Time.time > cutAt) { cutAt = Time.time + .4f; Beast.Ouch(l, Mathf.Min(6f, v * .5f), at, true); }
            if (v > 5f && Time.time - born > .2f) Break(v * .15f);
        }
        void Shot(global::Shot s) { Break(3f); }
        void OnFragmentHit(float f) { Break(3f); }
        void Break(float k) { if (over) return; over = true; grid.Crush(rb.velocity * .4f, k); Destroy(gameObject); }
        void FixedUpdate()
        {
            if (over || Time.time - born < life) return; over = true; grid.Melted(); grid.DropAll(Vector2.zero, .3f, null, 0f); Destroy(gameObject);
        }
        void OnDestroy() { n--; if (grid != null) grid.Free(); }
    }
}
