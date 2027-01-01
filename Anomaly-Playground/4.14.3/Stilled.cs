
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Stilled
    {
        static readonly HashSet<Object> seen = new HashSet<Object>(); static readonly List<Behaviour> off = new List<Behaviour>(); static readonly List<Later> later = new List<Later>(); static bool on; static PersonBehaviour by;
        class Bomb { internal ExplosiveBehaviour e; internal float delay, left; internal bool lit; } static readonly List<Bomb> bombs = new List<Bomb>();
        class Spike { internal SpikeGrenadeBehaviour e; internal float left; internal bool lit; } static readonly List<Spike> spikes = new List<Spike>();
        class Burn { internal LimbBehaviour l; internal float acid, burn; } static readonly List<Burn> burns = new List<Burn>(); static readonly List<AcidPoison> acids = new List<AcidPoison>();
        class Dark { internal BeamCannonBehaviour b; internal LayerMask m; internal float recoil, shake, vol; } static readonly List<Dark> dark = new List<Dark>();

        static readonly Dictionary<Object, float> lit = new Dictionary<Object, float>(); static readonly List<Object> old = new List<Object>();
        internal static void Watch()
        {
            old.Clear(); foreach (var k in lit) if (k.Key == null) old.Add(k.Key); foreach (var k in old) lit.Remove(k);
            foreach (var e in Object.FindObjectsOfType<ExplosiveBehaviour>()) if (!e.Armed) lit.Remove(e); else if (!lit.ContainsKey(e)) lit[e] = Time.time; foreach (var e in Object.FindObjectsOfType<SpikeGrenadeBehaviour>()) if (!e.Ignited) lit.Remove(e); else if (!lit.ContainsKey(e)) lit[e] = Time.time;
        }
        static float Rest(Object e, float all) { float t; return Mathf.Max(.05f, lit.TryGetValue(e, out t) ? all - (Time.time - t) : all); }

        internal static void Begin(PersonBehaviour who) { Watch(); on = true; by = who; seen.Clear(); Scan(); }
        static void Off(Behaviour b) { if (b == null || !b.enabled) return; b.enabled = false; off.Add(b); }
        static void Fires(MonoBehaviour b) { if (b == null || !seen.Add(b)) return; var l = b.gameObject.AddComponent<Later>(); l.gun = b; l.kind = -1; later.Add(l); }
        static void Beam(MonoBehaviour b, int kind) { if (b == null || !seen.Add(b)) return; bool was = b.enabled; var c = b as BeamCannonBehaviour; if (c != null) Blind(c); else Off(b); if (!was) return; var l = b.gameObject.AddComponent<Later>(); l.gun = b; l.kind = kind; later.Add(l); }
        static readonly string[] watchers = { "CeilingTurretBehaviour", "GatlingTurretBehaviour", "SentryTurretBehaviour", "SentryTurretGunBehaviour", "TeslaCoilLightningBoltBehaviour", "EnergyVesselLightningBehaviour" };
        internal static void Scan() { if (!on) return; foreach (var b in Object.FindObjectsOfType<MonoBehaviour>()) if (b != null) One(b); foreach (var n in Global.main.PhysicalObjectsInWorld) if (n != null) Turret(n); }
        internal static void Look(PhysicalBehaviour p) { if (!on) return; foreach (var b in p.GetComponentsInChildren<MonoBehaviour>()) if (b != null) One(b); Turret(p); }
        static void Turret(PhysicalBehaviour p) { foreach (var n in watchers) { var b = p.gameObject.GetComponent(n) as Behaviour; if (b != null && seen.Add(b)) Off(b); } }
        static void One(MonoBehaviour b)
        {
            var p = b as PersonBehaviour; if (p != null)
            {
                if (p == by || !seen.Add(p)) return; Off(p); if (p.Limbs == null) return; foreach (var l in p.Limbs) { if (l == null) continue; Off(l); Off(l.CirculationBehaviour); burns.Add(new Burn { l = l, acid = l.SkinMaterialHandler != null ? l.SkinMaterialHandler.AcidProgress : 0f, burn = l.PhysicalBehaviour != null ? l.PhysicalBehaviour.BurnProgress : 0f }); } return;
            }
            var a = b as PoisonSpreadBehaviour; if (a != null) { if (a.Limb != null && a.Limb.Person == by || !seen.Add(a)) return; var c = a as AcidPoison; if (c != null) { c.StopAllCoroutines(); acids.Add(c); } Off(a); return; }
            var e = b as ExplosiveBehaviour; if (e != null)
            {
                if (!seen.Add(e)) return; var q = new Bomb { e = e, delay = e.Delay, left = e.Delay }; if (e.Armed) { q.lit = true; q.left = Rest(e, e.Delay); e.Disarm(); } e.Delay = 9999f; bombs.Add(q); Off(e); var s = e.GetComponent<StickyGrenadeBehaviour>(); if (s != null) { s.StopAllCoroutines(); Off(s); } return;
            }
            var g = b as SpikeGrenadeBehaviour; if (g != null) { if (!seen.Add(g)) return; bool was = g.Ignited; float left = Rest(g, g.Delay); if (was) { g.StopAllCoroutines(); spikes.Add(new Spike { e = g, left = left, lit = true }); } Off(g); var l = g.gameObject.AddComponent<Later>(); l.gun = g; l.kind = -2; l.go = () => { if (!g.Ignited) g.Ignite(); }; later.Add(l); return; }
            if (b is BlasterboltBehaviour || b is BaseBoltBehaviour || b is IonBoltBehaviour || b is GenericScifiProjectileBehaviour || b is MachineGunProjectileBehaviour || b is LaunchedRocketBehaviour || b is JavelinMissileBehaviour) { Clock.Down(b, false); return; }
            if (b is CanShoot) { if (b is FirearmBehaviour) return; if (b is BeamCannonBehaviour) Beam(b, 0); else if (b is RayCannonBehaviour) Beam(b, 4); else if (Is(b, "BeamRepeaterBehaviour")) Beam(b, 1); else if (Is(b, "RailgunBehaviour")) Beam(b, 5); else Fires(b); return; }
            if (b is GenericScifiWeapon40Behaviour) { Beam(b, 2); return; } if (b is BeamformerBehaviour) { Beam(b, 3); return; }
            if (b is RocketLauncherBehaviour || b is TankBarrelBehaviour || b is ProjectileLauncherBehaviour) { Fires(b); return; }
            var sc = b as SeismicChargeBehaviour; if (sc != null) { Wait(sc, () => sc.Use(Go1(sc))); return; } var ab = b as AtomBombBehaviour; if (ab != null) { Wait(ab, () => ab.Use(Go1(ab))); return; } var em = b as EMPBehaviour; if (em != null) { Wait(em, () => em.Activate()); return; }
            var ft = b as FlamethrowerBehaviour; if (ft != null) { if (seen.Add(ft)) Frost.Add(ft); return; } var lg = b as LightningGunBehaviour; if (lg != null) { if (seen.Add(lg)) Frost.Add(lg); return; }
            var mg = b as MachineGunBehaviour; if (mg != null) { if (!seen.Add(mg)) return; HeldShot.Still(mg.BallisticsEmitter); var l = mg.gameObject.AddComponent<Later>(); l.gun = mg; l.mg = mg; later.Add(l); return; }
            if (b is TelevisionBehaviour && seen.Add(b)) Off(b);
        }
        static bool Is(MonoBehaviour b, string n) { return b.gameObject.GetComponent(n) == b; }
        static void Wait(MonoBehaviour b, System.Action go) { if (!seen.Add(b)) return; bool was = b.enabled; Off(b); if (!was) return; var l = b.gameObject.AddComponent<Later>(); l.gun = b; l.kind = -2; l.go = go; later.Add(l); }
        static ActivationPropagation Go1(Component c) { return new ActivationPropagation(c.transform.root, 0, c.gameObject); }
        static void Blind(BeamCannonBehaviour b)
        {
            dark.Add(new Dark { b = b, m = b.LayerMask, recoil = b.Recoil, shake = b.ScreenShake, vol = b.AudioSource != null ? b.AudioSource.volume : 1f }); b.LayerMask = 0; b.Recoil = 0f; b.ScreenShake *= .3f; if (b.LineRenderer != null) b.LineRenderer.forceRenderingOff = true; if (b.GlowSprite != null) b.GlowSprite.forceRenderingOff = true;
        }
        internal static void Keep(int tick)
        {
            if (!on) return; if (tick % 20 == 0) foreach (var q in burns) if (q.l != null) foreach (var p in q.l.GetComponents<PoisonSpreadBehaviour>()) if (!seen.Contains(p)) One(p); foreach (var q in burns) { if (q.l == null) continue; var h = q.l.SkinMaterialHandler; if (h != null && h.AcidProgress > q.acid) h.AcidProgress = q.acid; var p = q.l.PhysicalBehaviour; if (p != null && p.BurnProgress > q.burn) p.BurnProgress = q.burn; }
            foreach (var b in bombs) if (b.e != null && !b.lit && b.e.Armed) { b.lit = true; b.left = b.delay; }
        }
        internal static void Go()
        {
            if (!on) return; on = false; by = null;
            foreach (var b in off) if (b != null) b.enabled = true; off.Clear();
            foreach (var a in acids) if (a != null) a.StartCoroutine("Acid"); acids.Clear(); burns.Clear(); lit.Clear();
            foreach (var b in bombs) { if (b.e == null) continue; if (b.lit) { b.e.Disarm(); b.e.Delay = b.left; b.e.Activate(); lit[b.e] = Time.time - (b.delay - b.left); } b.e.Delay = b.delay; } bombs.Clear();
            foreach (var s in spikes) if (s.e != null) { float d = s.e.Delay; s.e.Delay = s.left; s.e.Ignite(); lit[s.e] = Time.time - (d - s.left); } spikes.Clear();
            foreach (var d in dark) if (d.b != null) { d.b.StopAllCoroutines(); if (d.b.LineRenderer != null) { d.b.LineRenderer.enabled = false; d.b.LineRenderer.forceRenderingOff = false; } if (d.b.GlowSprite != null) { d.b.GlowSprite.enabled = false; d.b.GlowSprite.forceRenderingOff = false; } d.b.LayerMask = d.m; d.b.Recoil = d.recoil; d.b.ScreenShake = d.shake; if (d.b.AudioSource != null) { d.b.AudioSource.Stop(); d.b.AudioSource.volume = d.vol; } } dark.Clear();
            foreach (var l in later) if (l != null) l.Start1(); later.Clear(); seen.Clear();
        }
    }

    public class Later : MonoBehaviour
    {
        internal MonoBehaviour gun; internal MachineGunBehaviour mg; internal System.Action go; internal int used, kind = -2; bool off; float next, wait;
        void Use(ActivationPropagation a)
        {
            if (off || !Clock.On || Time.time < next) return; if (mg != null) { next = Time.time + .05f; HeldShot.Make(mg.BallisticsEmitter, mg, mg.BarrelPosition, mg.BarrelDirection); return; }
            if (kind == -1) { next = Time.time + .01f; Clock.Expect(Hint, true); return; } if (kind >= 0) { next = Time.time + .06f; HeldBeam.Make(gun, kind); Clock.Expect(-1, false); return; }
            next = Time.time + .05f; used = 1; Fx.Ring(transform.position, .22f, new Color(.78f, .62f, 1f, .8f), .3f);
        }
        int Hint { get { return gun is BlasterBehaviour ? 0 : gun is RocketLauncherBehaviour || gun is TankBarrelBehaviour ? 4 : gun is ProjectileLauncherBehaviour ? -1 : 1; } }
        void UseContinuous(ActivationPropagation a) { if (off || !Clock.On) return; if (kind == -1) Clock.Expect(Hint, gun is BlasterBehaviour); else if (kind == 1 && Time.time >= next) { next = Time.time + .08f; HeldBeam.Make(gun, kind); } else if (mg != null && mg.Automatic && Time.time >= next) { next = Time.time + .09f; HeldShot.Make(mg.BallisticsEmitter, mg, mg.BarrelPosition, mg.BarrelDirection); } }
        internal void Start1() { if (kind != -2 || mg != null || used == 0) { Destroy(this); return; } off = true; wait = Random.Range(.02f, .12f); }
        void Update() { if (!off) return; wait -= Time.deltaTime; if (wait > 0f) return; if (gun != null && gun.enabled && used > 0) go(); Destroy(this); }
    }

    public class HeldBeam : MonoBehaviour
    {
        static readonly List<HeldBeam> all = new List<HeldBeam>(); static readonly RaycastHit2D[] ray = new RaycastHit2D[64]; MonoBehaviour gun; int kind; Vector2 p, d; float dist, reach, wait, fade = -1f, w0, glow0; bool off; LineRenderer line, src; SpriteRenderer glow, gsrc; Vector3 at, big; Quaternion turn;
        internal static void Make(MonoBehaviour gun, int kind)
        {
            all.RemoveAll(q => q == null); if (all.Count > 70) return; Vector2 p, d; LineRenderer l = null; SpriteRenderer g = null; float gk = 1f; Color? tint = null; var c = gun as BeamCannonBehaviour; var r = gun as RayCannonBehaviour; var s = gun as GenericScifiWeapon40Behaviour; var f = gun as BeamformerBehaviour; AudioSource au = null; AudioClip clip = null;
            if (c != null) { p = c.BarrelPosition; d = c.BarrelDirection; l = c.LineRenderer; g = c.GlowSprite; gk = 2f; } else if (r != null) { p = r.BarrelPosition; d = r.BarrelDirection; l = r.RayRenderer; g = r.GlowSprite; au = r.AudioSource; clip = r.CannonClip; } else if (s != null) { p = s.BarrelPosition; d = s.BarrelDirection; } else if (f != null) { p = f.BarrelPosition; d = f.BarrelDirection; l = f.BeamLineRenderer; au = f.AudioSource; clip = au != null ? au.clip : null; }
            else { var q = gun as CanShoot; if (q == null) return; p = q.BarrelPosition; d = gun.transform.right; if (Vector2.Dot(d, p - (Vector2)gun.transform.position) < 0f) d = -d; l = gun.GetComponentInChildren<LineRenderer>(true); if (kind == 5) tint = new Color(.75f, .93f, 1f, 1f); }
            d = d.normalized; var go = new GameObject("Held beam", typeof(Optout)); go.transform.position = p; var h = go.AddComponent<HeldBeam>(); h.gun = gun; h.kind = kind; h.p = p; h.d = d; h.src = l; h.gsrc = g; var t = gun.transform; h.at = t.position; h.turn = t.rotation; h.big = t.localScale;
            float far = 90f; int n = Physics2D.RaycastNonAlloc(p, d, ray, far, SandWorld.SolidMask); bool on = kind == 3 || kind == 5; for (int i = 0; i < n; i++) { var o = ray[i].collider; if (o.isTrigger || o.transform.root == gun.transform.root || on && o.attachedRigidbody != null && o.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue; far = Mathf.Min(far, ray[i].distance); } h.dist = far; h.reach = f != null && f.BeamRange > 1f ? f.BeamRange : far > 89f && (kind == 0 || kind == 4) ? 10000f : far; h.Draw(l, g, gk, tint); all.Add(h);
            if (au != null && clip != null) au.PlayOneShot(clip); else if (c == null) Fx.Sound(1700f, 260f, .2f, .15f, .4f); Fx.Glow(p, .5f, new Color(.7f, .9f, 1f, 1f), .2f);
        }
        void Draw(LineRenderer l, SpriteRenderer g, float gk, Color? tint)
        {
            float z = gun.transform.position.z; line = gameObject.AddComponent<LineRenderer>(); line.useWorldSpace = true; line.positionCount = kind == 3 ? 3 : 2;
            if (l != null) { line.sharedMaterial = l.sharedMaterial; line.widthCurve = l.widthCurve; line.widthMultiplier = kind == 5 ? 1f : l.widthMultiplier; line.colorGradient = l.colorGradient; line.numCapVertices = l.numCapVertices; line.textureMode = l.textureMode; line.alignment = l.alignment; line.sortingLayerID = l.sortingLayerID; line.sortingOrder = l.sortingOrder; }
            else { line.sharedMaterial = gun.GetComponent<SpriteRenderer>() != null ? gun.GetComponent<SpriteRenderer>().sharedMaterial : null; line.widthMultiplier = .05f; line.sortingLayerID = Fx.Layer; line.sortingOrder = 25400; if (tint == null) tint = new Color(1f, .85f, .6f, 1f); }
            if (tint != null) line.startColor = line.endColor = tint.Value; w0 = line.widthMultiplier;
            Vector2 e = p + d * reach, m1 = p + d * (reach * .5f); line.SetPosition(0, new Vector3(p.x, p.y, z)); if (kind == 3) line.SetPosition(1, new Vector3(m1.x, m1.y, z)); line.SetPosition(kind == 3 ? 2 : 1, new Vector3(e.x, e.y, z));
            if (g == null) return; var o = new GameObject("glow", typeof(SpriteRenderer), typeof(Optout)); o.transform.SetParent(transform, false); glow = o.GetComponent<SpriteRenderer>(); glow.sprite = g.sprite; glow.sharedMaterial = g.sharedMaterial; glow.color = g.color; glow0 = g.color.a; glow.sortingLayerID = g.sortingLayerID; glow.sortingOrder = g.sortingOrder; float k = Mathf.Min(dist, 60f); Vector2 m = p + d * (k * .5f); o.transform.position = new Vector3(m.x, m.y, z); o.transform.rotation = g.transform.rotation; o.transform.localScale = new Vector3(k * gk, k * gk, 1f);
        }
        internal static void Go() { all.RemoveAll(q => q == null); foreach (var h in all) { h.off = true; h.wait = Random.Range(0f, .09f); } all.Clear(); }
        void Update()
        {
            if (!off) return; wait -= Time.deltaTime; if (wait > 0f) return; if (fade < 0f) { fade = 0f; Burn(); return; }
            fade += Time.deltaTime / .16f; float k = Mathf.Clamp01(1f - fade); line.widthMultiplier = w0 * k; if (glow != null) { var c = glow.color; c.a = glow0 * k; glow.color = c; } if (fade >= 1f) Destroy(gameObject);
        }
        void OnDestroy() { if (fade < 0f) return; if (src != null) src.forceRenderingOff = false; if (gsrc != null) gsrc.forceRenderingOff = false; }
        void Burn()
        {
            if (SandWorld.me != null) SandWorld.me.Shine(p, d, kind == 4 ? .3f : kind == 0 || kind == 3 ? .24f : .12f, 2f, 0f);
            if (gun != null && kind < 3)
            {
                if (src != null) src.forceRenderingOff = true; if (gsrc != null) gsrc.forceRenderingOff = true; var t = gun.transform; Vector3 a = t.position, s = t.localScale; Quaternion q = t.rotation; t.position = at; t.rotation = turn; t.localScale = big; Backstop.Open();
                try { if (kind == 2) ((GenericScifiWeapon40Behaviour)gun).Fire(); else ((CanShoot)gun).Shoot(); } finally { t.position = a; t.rotation = q; t.localScale = s; } return;
            }
            Lance();
        }
        void Lance()
        {
            Vector2 end = p + d * dist; int n = Physics2D.RaycastNonAlloc(p, d, ray, dist + .1f, SandWorld.SolidMask); var done = new HashSet<Rigidbody2D>(); int left = kind == 4 ? 3 : 14;
            for (int i = 0; i < n && left > 0; i++)
            {
                var c = ray[i].collider; if (c == null || c.isTrigger || gun != null && c.transform.root == gun.transform.root) continue; var r = c.attachedRigidbody; var ph = c.GetComponent<PhysicalBehaviour>(); if (r == null || ph == null || r.bodyType != RigidbodyType2D.Dynamic || !done.Add(r)) continue; left--; Vector2 at = ray[i].point; ph.Temperature += 150f; if (Random.value < .5f) ph.Ignite(); r.AddForceAtPosition(d * Mathf.Min(12f, r.mass * 9f), at, ForceMode2D.Impulse); ph.SendMessage("Break", d * 12f, SendMessageOptions.DontRequireReceiver);
                var l = c.GetComponent<LimbBehaviour>(); if (l != null) { Beast.Ouch(l, 40f, at, true); if (kind == 5 && l.GetComponent<SiltLimb>() == null) l.Crush(); else ph.SendMessage("Slice", SendMessageOptions.DontRequireReceiver); }
            }
            if (Bunker.me != null) Bunker.me.Bite(end, kind == 4 ? .6f : .28f, -d, 8); if (kind == 4) { var rc = gun as RayCannonBehaviour; if (rc != null) { var e = rc.ExplosionParams; e.Position = end; ExplosionCreator.Explode(e); } } else if (kind == 3) ExplosionCreator.Explode(end, .5f); Fx.Shake(8f, end);
        }
    }
}
