
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SiltMod
{
    public class SiltLimb : MonoBehaviour
    {
        void OnPreFlip() { PowerMenu.Turned(transform); }
        internal LimbBehaviour limb; internal SiltBody body; internal SandGrid grid; internal SiltLimb parent;
        internal SpriteRenderer skin; internal bool arm, leg, hand, head, gone; internal float wetAt = -9f;
        internal Vector2 rest; internal float restAngle;
        Vector2 shotAt; float shotTime = -9f;
        static readonly ContactPoint2D[] hits = new ContactPoint2D[12];

        internal Rigidbody2D rb { get { return limb.PhysicalBehaviour.rigidbody; } }

        internal void Init(SiltBody b, LimbBehaviour l)
        {
            body = b; limb = l;
            string n = l.gameObject.name;
            arm = n.Contains("Arm"); leg = n.Contains("Leg") || n.Contains("Foot"); head = n.Contains("Head"); hand = arm && l.GripBehaviour != null;
            slot = head ? 0 : arm ? (n.Contains("Front") ? 1 : 2) : n.Contains("Foot") ? 6 : leg ? -1 : n.Contains("Upper") ? 3 : n.Contains("Middle") ? 4 : n.Contains("Lower") ? 5 : -1;
            var r = l.SkinMaterialHandler.renderer; var sp = r.sprite;
            float k = 18f / sp.texture.width;
            int X = Mathf.RoundToInt(sp.rect.x * k), Y = Mathf.RoundToInt(sp.rect.y * k), W = Mathf.Max(1, Mathf.RoundToInt(sp.rect.width * k)), H = Mathf.Max(1, Mathf.RoundToInt(sp.rect.height * k));
            grid = new SandGrid(W, H, sp.pivot * k, sp.pixelsPerUnit * k, transform);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int sx = X + x, sy = Art.Body.Length - 1 - (Y + y);
                    if (sy >= 0 && sy < Art.Body.Length && sx >= 0 && sx < 18) grid.Paint(x, y, Art.Body[sy][sx], .3f, leg ? .7f : arm ? .3f : head ? -.5f : 0f);
                }
            grid.Fill();
            var go = new GameObject("Sand skin", typeof(Optout)); go.transform.SetParent(transform, false); go.layer = gameObject.layer;
            skin = go.AddComponent<SpriteRenderer>(); skin.sprite = grid.MakeSprite(); skin.sortingLayerID = r.sortingLayerID; skin.sortingOrder = r.sortingOrder;
            r.enabled = false; grid.sr = skin; if (l.Collider != null) All.Add(l.Collider);
        }

        internal readonly List<Collider2D> All = new List<Collider2D>(); readonly List<BoxCollider2D> boxes = new List<BoxCollider2D>(); bool there = true, pieces; internal bool weighed; internal float fitAt; internal int buried;
        internal void Solid(bool on) { there = on; if (on) Fit(); else foreach (var c in All) if (c != null) c.enabled = false; }
        internal void Fit()
        {
            grid.changed = false; if (!there || limb.Collider == null) return; fitAt = Time.time + .06f; bool whole = grid.Full >= grid.total - 2;
            if (whole && !pieces) { if (!limb.Collider.enabled) limb.Collider.enabled = true; return; }
            Vector2 mid = rb.centerOfMass; float turn = rb.inertia; pieces = !whole;
            if (whole) { foreach (var b in boxes) b.enabled = false; limb.Collider.enabled = true; }
            else
            {
                int had = boxes.Count; grid.Boxes(boxes, gameObject, 2, limb.Collider.sharedMaterial); limb.Collider.enabled = false;
                for (int i = had; i < boxes.Count; i++) { body.Own(this, boxes[i]); All.Add(boxes[i]); }
            }
            if (rb.simulated && rb.bodyType == RigidbodyType2D.Dynamic && turn > 0f) { rb.centerOfMass = mid; rb.inertia = turn; weighed = true; } limb.PhysicalBehaviour.ResetColliderArray();
        }
        internal Bounds Box { get { bool any = false; Bounds b = new Bounds(transform.position, new Vector3(.4f, .4f, 0f)); foreach (var c in All) if (c != null && c.enabled) { if (any) b.Encapsulate(c.bounds); else { b = c.bounds; any = true; } } return b; } }

        internal struct Link { internal int a, b; internal float d; } internal readonly List<Link> Seam = new List<Link>(); readonly List<Link> links = new List<Link>(); readonly List<int> from = new List<int>();
        internal void Join()
        {
            links.Clear(); if (parent == null) return; var p = parent.grid; float best = float.MaxValue; Vector2 j = limb.Joint != null ? (Vector2)transform.TransformPoint(limb.Joint.anchor) : (Vector2)transform.position; float px = ModAPI.PixelSize * body.size, r = px * 6.5f; var mine = new List<int>(); var his = new List<int>();
            for (int i = 0; i < grid.solid.Length; i++) if (grid.solid[i] && (grid.World(i) - j).sqrMagnitude < r * r) mine.Add(i); for (int i = 0; i < p.solid.Length; i++) if (p.solid[i] && (p.World(i) - j).sqrMagnitude < r * r) his.Add(i);
            if (mine.Count == 0 || his.Count == 0) { mine.Clear(); his.Clear(); for (int i = 0; i < grid.solid.Length; i++) if (grid.solid[i]) mine.Add(i); for (int i = 0; i < p.solid.Length; i++) if (p.solid[i]) his.Add(i); }
            foreach (int a in mine) { Vector2 w = grid.World(a); foreach (int b in his) { float d = (p.World(b) - w).magnitude / px; if (d < best) best = d; if (d < best + 2.3f) links.Add(new Link { a = a, b = b, d = d }); } } links.RemoveAll(q => q.d > best + 2.3f);
            Seam.Clear(); if (head) Neck(p); foreach (var q in links) { int at = Seam.FindIndex(o => o.a == q.a); if (at < 0) Seam.Add(q); else if (q.d < Seam[at].d) Seam[at] = q; }
        }
        void Neck(SandGrid p)
        {
            int low = -1, high = -1; for (int y = 0; y < grid.h && low < 0; y++) for (int x = 0; x < grid.w; x++) if (grid.solid[y * grid.w + x]) low = y; for (int y = p.h - 1; y >= 0 && high < 0; y--) for (int x = 0; x < p.w; x++) if (p.solid[y * p.w + x]) high = y; if (low < 0 || high < 0) return;
            for (int up = 0; up < 2; up++) for (int x = 0; x < grid.w; x++)
                {
                    int a = (low + up) * grid.w + x; if (low + up >= grid.h || !grid.solid[a]) continue; Vector2 w = grid.World(a); int b = -1; float d = 1e9f; for (int down = up; down < 2; down++) for (int z = 0; z < p.w; z++) { int c = (high - down) * p.w + z; if (high - down < 0 || !p.solid[c]) continue; float e = (p.World(c) - w).magnitude; if (e < d) { d = e; b = c; } } if (b >= 0) Seam.Add(new Link { a = a, b = b, d = d });
                }
        }
        bool Joined() { if (parent == null || links.Count == 0) return true; from.Clear(); foreach (var q in links) if (grid.Held(q.a) && parent.grid.Held(q.b) && (from.Count == 0 || from[from.Count - 1] != q.a)) from.Add(q.a); return from.Count > 0; }

        internal float Share { get { return grid.total == 0 ? 1f : grid.Full / (float)grid.total; } }
        bool Busy { get { return body == null || !body.Solid; } }

        internal bool hurt; internal float smearAt, temp = 60f, heatAt = -9f, warm;
        internal bool[] want;
        internal bool Glassy { get { return grid.glassN > grid.count * .6f && grid.count > 0; } }
        FixedJoint2D stiff;
        internal void Stiffen(bool on)
        {
            on = on && !gone && parent != null && !parent.gone && limb.Joint != null && limb.Joint.connectedBody != null && rb.simulated && rb.bodyType == RigidbodyType2D.Dynamic && parent.rb.simulated; if (on == (stiff != null)) return;
            if (!on) { Destroy(stiff); stiff = null; return; } stiff = gameObject.AddComponent<FixedJoint2D>(); stiff.connectedBody = limb.Joint.connectedBody; stiff.autoConfigureConnectedAnchor = true; stiff.enableCollision = false; stiff.frequency = 0f;
        }
        bool Hot { get { return limb.PhysicalBehaviour.Temperature > temp + .5f || Time.time - heatAt < .2f; } }
        void OnLasered(Messages.ILasered.LaserArgs a)
        {
            if (Busy || a.Laser == null || !Hot) return; heatAt = Time.time; grid.Bore(a.Hit.point, a.Hit.point - (Vector2)a.Laser.transform.position, 1.7f, .3f);
        }
        internal bool Stops(Collider2D c)
        {
            if (gone || grid.glassN < 6) return false; if (Glassy) return true; var r = c.attachedRigidbody; var b = c.bounds; Vector2 o = b.center, d = (r != null ? r.velocity : Vector2.zero) - rb.velocity; bool still = d.sqrMagnitude < .04f; if (!still) d = d.normalized; float wide = Mathf.Min(b.extents.x, b.extents.y) + ModAPI.PixelSize * 1.5f, first = float.MaxValue; int hard = 0, soft = 0;
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < grid.have.Length; i++)
                {
                    if (!grid.Held(i)) continue; Vector2 q = grid.World(i) - o; float along = still ? 0f : Vector2.Dot(q, d); if (still ? q.sqrMagnitude > .09f : Mathf.Abs(q.x * d.y - q.y * d.x) > wide) continue;
                    if (pass == 0) { first = Mathf.Min(first, along); continue; } if (along > first + ModAPI.PixelSize * 4f) continue; if (grid.glass[i]) hard++; else soft++;
                }
            return hard > 0 && hard * 2 >= soft;
        }

        void Shot(global::Shot shot)
        {
            if (Busy) return;
            if (SandGrid.Hot(shot, limb.PhysicalBehaviour, temp)) { heatAt = Time.time; grid.Bolt(shot); body.calm = 3; Hurt(); return; }
            grid.hard = true; grid.Whack(1.3f + shot.damage * .03f); grid.Knock(shot.point, .8f + Mathf.Min(1.8f, shot.damage * .006f), shot.normal * 2.4f, 1.4f, body);
            body.Spray(shot.point, shot.normal, 2, 2f, 4.5f, .5f);
            shotAt = shot.point; shotTime = Time.time; body.calm = 3; Hurt();
        }

        void ExitShot(global::Shot shot)
        {
            if (Busy) return;
            grid.hard = true; bool through = Time.time - shotTime < .1f;
            Vector2 dir = through ? shot.point - shotAt : shot.point - (Vector2)transform.position;
            dir = dir.sqrMagnitude > .00001f ? dir.normalized : shot.normal;
            if (through) grid.Line(shotAt, shot.point, .45f, dir * 7f, body);
            grid.Knock(shot.point, 1f + Mathf.Min(2.2f, shot.damage * .008f), dir * 8f, 1.8f, body);
            body.Spray(shot.point, dir, 3 + (int)Mathf.Min(4f, shot.damage * .03f), 6f, 14f, .16f); Hurt();
        }

        internal void Hurt() { hurt = true; body.Hurt(this); }

        void Stabbed(Stabbing s) { if (Busy) return; body.loosen = true; if (grid.glassN > 5 && grid.Glazed(s.point)) { grid.Whack(3f); grid.Crack(s.point, 2f); Hurt(); return; } if (s.stabber != null) foreach (var c in s.stabber.GetComponents<Collider2D>()) body.Through(c); grid.Knock(s.point, 1.6f, s.normal * 1.5f, .8f, body); Hurt(); }

        void Slice() { if (Busy || Hot) return; body.Slit(this); }
        internal void Bridge1(System.Action<int, int> f) { foreach (var q in links) f(q.a, q.b); }

        void OnFragmentHit(float force)
        {
            if (Busy) return;
            grid.hard = true; grid.Whack(2f + force); Vector2 away = Random.insideUnitCircle; away.y = Mathf.Abs(away.y);
            grid.Knock(grid.World(Random.Range(0, grid.w * grid.h)), Mathf.Clamp(1.5f + force * .5f, 1.5f, 7f), away * Mathf.Min(9f, 2f + force), 2f, body);
            Hurt();
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (Busy || (c.rigidbody != null && c.rigidbody.mass < .02f)) return;
            if (grid.glassN > 8 && c.rigidbody != null && c.rigidbody.bodyType == RigidbodyType2D.Dynamic && c.GetContacts(hits) > 0 && grid.Glazed(hits[0].point)) { float hit = c.relativeVelocity.magnitude * Mathf.Clamp(c.rigidbody.mass * 2f, .25f, 1.3f); if (hit > 3f) { grid.Whack((hit - 2f) * .7f); grid.Crack(hits[0].point, 1.8f); Hurt(); } if (Glassy) return; }
            if (c.rigidbody != null && c.rigidbody.bodyType == RigidbodyType2D.Dynamic && body.Coming(c.rigidbody) && body.Thrown(c.collider) && body.Through(c.collider)) { body.calm = 3; return; }
            int n = c.GetContacts(hits); if (n == 0) return; Vector2 nor = hits[0].normal;
            float hard = body.Into(this, nor); if (SandWorld.Surface(c.collider)) hard *= .7f; else if (c.rigidbody != null && c.rigidbody.bodyType == RigidbodyType2D.Dynamic) hard *= Mathf.Min(1f, .55f + c.rigidbody.mass * .4f);
            if (hard >= SiltBody.Burst && !body.Dragged) { body.Splat(hits[0].point, nor); return; }
            if (hard > 4.5f && grid.glassN > 0) { grid.Whack((hard - 3f) * .9f); grid.Crack(hits[0].point, 2.4f); Hurt(); } if (hard > 8.5f) grid.hard = true; if (hard > SiltBody.Soft) body.Smear(this, hits[0].point, nor, hard);
        }

        void OnCollisionStay2D(Collision2D c)
        {
            if (Busy || c.contactCount == 0) return; var q = c.GetContact(0); Vector2 v = rb.velocity - (c.rigidbody != null ? c.rigidbody.velocity : Vector2.zero), s = v - q.normal * Vector2.Dot(v, q.normal); if (s.sqrMagnitude > .64f) body.Rub(q.point, q.normal, s);
        }

        int slot = -1;
        internal int Slot { get { return slot; } }

        void Use(ActivationPropagation a)
        {
            if (body == null) return;
            if (hand) { body.StartCoroutine(body.UseHand(this)); return; }
            var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null; var q = u != null ? u.GetComponent<SiltLimb>() : null;
            if (q != null && q != this && q.body == body) return;
            if (Slot >= 0) body.UseSlot(Slot, this, -transform.up);
        }

        internal void Settle()
        {
            if (gone) return; bool was = hurt; hurt = false; if (was) grid.Shatter(body);
        }

        void LateUpdate()
        {
            if (limb == null) return;
            var r = limb.SkinMaterialHandler.renderer; if (r.enabled) r.enabled = false;
            grid.Cool(Time.deltaTime); grid.Flush();
            bool there = rb.simulated;
            if (there != barOn && limb.LimbStatus != null && limb.LimbStatus.scene.isLoaded) { barOn = there; foreach (var b in limb.LimbStatus.GetComponentsInChildren<SpriteRenderer>(true)) b.enabled = there; }
        }
        bool barOn = true;

        void OnDestroy()
        {
            if (grid != null) grid.Free();
        }
    }

    public class Quiet : MonoBehaviour
    {
        bool master; static GameObject me; static PhysicalProperties stone;
        internal static GameObject Get()
        {
            if (me == null) { me = new GameObject("Silt no smoke"); me.AddComponent<Quiet>().master = true; me.transform.position = new Vector3(0f, -800f, 0f); }
            return me;
        }
        internal static PhysicalProperties Stone()
        {
            if (stone == null) stone = Instantiate(ModAPI.FindPhysicalProperties("Concrete"));
            stone.ShotImpact = Get(); return stone;
        }
        void Start() { if (!master) Destroy(gameObject); }
    }

    public enum Mode { Whole, Heap, Rising, Shape, Swallow }

    public partial class SiltBody : MonoBehaviour, IPowers
    {
        public bool Here { get { return this != null; } } public string Title { get { return "Silt"; } } public string Count { get { return Mathf.RoundToInt(Has()) + " grains"; } } public string[] Parts { get { return Slots; } } public string[][] Names { get { return Powers; } } public string[][] Notes { get { return About; } }
        public int Picked(int s) { return pick[s]; } public bool IsOn(int s, int k) { return Active(s, k); } public void Choose(int s, int k) { Pick(s, k); } public void Fire(int s) { UseSlot(s, null, Vector2.zero); } public SpriteRenderer Like { get { return limbs[0].skin; } } public long Stamp { get { return (Live() * 1000003L + Sum()) * 1000003L + Mathf.RoundToInt(Has() / 4f); } } public bool Dark { get { return false; } }
        internal PersonBehaviour person; internal readonly List<SiltLimb> limbs = new List<SiltLimb>();
        internal float reserve = 400f;
        internal Mode mode = Mode.Whole; internal bool stay; internal Vector2 heap;
        internal int shapeSel; internal SandShape shape; internal SiltFist[] fists = new SiltFist[2];
        float t, hurtAt = -9f, soakAt = -9f, quota, saidAt; int tick; bool measured, dirtyLimbs; float side = 1f;
        Plan plan, grow; Queue<Grain> sandQ = new Queue<Grain>(); Vector2 ground;
        SiltLimb blastArm; float blastT;
        PersonBehaviour prey; readonly List<Coat> coats = new List<Coat>(); int crushed;
        static readonly RaycastHit2D[] ray = new RaycastHit2D[64]; static readonly Collider2D[] near = new Collider2D[48];

        internal static readonly string[] Forms = { "Castle", "Skull", "Wall", "Tower", "Pyramid", "Idol", "Arch", "Cactus" };
        static string[][] Shapes { get { return new[] { Art.Castle, Art.Skull, Art.Wall, Art.Tower, Art.Pyramid, Art.Idol, Art.Arch, Art.Cactus }; } }

        internal bool Solid { get { return measured && (mode == Mode.Whole || mode == Mode.Rising); } }
        static SandWorld World { get { return SandWorld.Get(); } }
        internal Vector2 Centre { get { return mode == Mode.Whole && limbs.Count > 0 ? (Vector2)Torso.transform.position : heap; } }
        SiltLimb Root { get { foreach (var l in limbs) if (l.parent == null && !l.arm && !l.leg && !l.head) return l; return limbs[0]; } }
        SiltLimb Torso { get { var r = Root; if (!r.gone || mode != Mode.Whole) return r; foreach (var l in limbs) if (!l.gone && !l.arm && !l.leg && !l.head) return l; SiltLimb b = null; foreach (var l in limbs) if (!l.gone && !l.arm && (b == null || l.transform.position.y > b.transform.position.y)) b = l; if (b != null) return b; foreach (var l in limbs) if (!l.gone) return l; return r; } }

        internal void Setup(PersonBehaviour p)
        {
            person = p;
            var props = Object.Instantiate(ModAPI.FindPhysicalProperties("Human"));
            props.ShotImpact = Quiet.Get();
            props.Flammability = 0f;
            foreach (var l in p.Limbs)
            {
                l.PhysicalBehaviour.Properties = props;
                l.ImmuneToDamage = true; l.CirculationBehaviour.ImmuneToDamage = true;
                l.BreakingThreshold = float.PositiveInfinity; l.ImpactPainMultiplier = 0f; l.ShotDamageMultiplier = 0f;
                l.BloodDecal = null; l.IsLethalToBreak = false;
                var s = l.gameObject.AddComponent<SiltLimb>(); s.Init(this, l); limbs.Add(s);
                Menu(l.PhysicalBehaviour, s.Slot);
            }
            foreach (var s in limbs)
            {
                var j = s.limb.Joint; if (j == null || j.connectedBody == null) continue;
                var q = j.connectedBody.GetComponent<SiltLimb>();
                if (q != null && (s.arm || s.leg || s.head || !(q.arm || q.leg || q.head))) s.parent = q;
            }
            var r = limbs[0].limb.SkinMaterialHandler.renderer;
            World.sortLayer = r.sortingLayerID; World.sortOrder = r.sortingOrder + 2;
            heap = p.transform.position;
            SandWorld.Men.Add(this); counter = SandCount.Make(this); SiltSeams.Make(this); SiltCore.Make(this);
        }


        internal static readonly string[] Slots = { "Head", "Front arm", "Back arm", "Chest", "Middle", "Lower", "Feet" };
        static readonly string[] ArmP = { "Sandblast", "Big fist", "Hammer", "Pour sand", "Flying fist", "Sand wall" };
        internal static readonly string[][] Powers = { new[] { "Swallow", "Sandstorm", "Dust to dust", "From below", "Full", "Applause", "Out of time", "Nail" }, ArmP, ArmP, new[] { "Castle", "Skull", "Wall", "Tower", "Pyramid", "Idol", "Arch", "Cactus" }, new[] { "River", "Serpent", "Scorpion", "Vulture", "Giant hand", "Boulder" }, new[] { "Fall apart", "Draw sand", "Let go of sand", "Magnet", "Draw from afar" }, new[] { "Swim", "Quicksand", "Raise up", "Let down" } };
        static readonly string[] ArmA = { "Hold to keep it going. It follows the mouse and takes the skin off", "H turns the fist on and off. F punches with it", "H turns the hammer on and off. F swings it", "Hold to pour his spare sand out where you point", "Throws a whole fist of sand at the mouse", "Hold to raise a wall of sand by the mouse. It comes up hard" };
        internal static readonly string[][] About = {
            new[] { "Use it, then click on somebody. He goes for them", "Blinds, stings and blows everybody along. Not him", "Finisher. Wind strips them to the bone. Then click on somebody", "Finisher. Something comes up under them. Then click on somebody", "Finisher. He goes in through the mouth until there is no more room. Then click", "Finisher. Two hands, three claps. Then click on somebody", "Finisher. Shut in an hourglass with him. Then click on somebody", "Finisher. Hammered into the floor. Then click on somebody" }, ArmA, ArmA,
            new[] { "Builds himself into a castle", "Builds himself into a skull", "Builds himself into a wall", "Builds himself into a tower", "Builds himself into a pyramid", "Builds himself into an idol", "Builds himself into an arch", "Builds himself into a cactus" },
            new[] { "Hold and lead it. It takes whoever it touches along. Take them down into sand and let go to leave them buried", "Hold and lead it. It takes hold of whoever it hits. Let go to throw", "Hold and it walks to the mouse. The tail goes for anybody close", "Hold and lead it. It picks people up. Let go to drop them", "Hold. It grabs and squeezes. Let go to throw him where you point", "Hold and he rolls to the mouse, over anybody in the way" },
            new[] { "Drops into a heap. Use it again to get up", "Hold to pull in all the loose sand round him", "Everything over his own share runs off him, and he is back to his normal size", "On: drag his core and his sand comes along. Off: only the core moves", "Hold to pull sand in from right across the room, sand walls too. The more he takes the bigger he gets" },
            new[] { "Hold to swim to the mouse. In deep sand he goes under. Let go to leap out", "A patch by the mouse goes soft and pulls people down. Hold to spread it, use it again to set it", "Tap or hold and the sand lifts him up", "Tap or hold to come down off it again" } };
        internal readonly int[] pick = new int[7]; readonly float[] usedAt = new float[7]; int lastArm = 1;
        internal int Sum() { int n = 0; foreach (int p in pick) n = n * 20 + p; return n; }

        internal void Pick(int s, int k)
        {
            if (pick[s] == k) return; pick[s] = k; if (s == 3) shapeSel = k;
            if (s == 1 || s == 2) { var f = fists[s - 1]; if (f != null) f.Crumble(true); lastArm = s; }
        }

        internal void Swap(SiltLimb l)
        {
            int s = l.Slot; if (s < 0) { SandWord.Say("No power here", l.transform, l.skin, .12f); return; } int n = Powers[s].Length; Pick(s, (pick[s] + 1) % n);
            SandWord.Say(n > 1 ? Powers[s][pick[s]] : "Only " + Powers[s][0], l.transform, l.skin, .12f);
        }

        SiltLimb Hand(int s) { foreach (var l in limbs) if (l.hand && l.Slot == s) return l; return null; }

        internal void UseSlot(int s, SiltLimb l, Vector2 dir)
        {
            bool menu = l == null; if (finisher != null) return;
            if (s < 0) { if (l != null) SandWord.Say("No power here", l.transform, l.skin, .12f); return; }
            if (Time.time - usedAt[s] < .1f) return; usedAt[s] = Time.time; SiltKeys.last = this; PitchKeys.last = null; GlutKeys.last = null; GiftKeys.last = null;
            if (mode != Mode.Whole && (s == 1 || s == 2)) return;
            if (s == 0) { if (pick[0] != 1) SiltKeys.Aim(this); else { if (storm != null) Say("There is one blowing already"); else storm = SandStorm.Make(this, Global.main != null && Aimed.Off(person, Global.main.MousePosition) ? Global.main.MousePosition.x < Centre.x ? -1f : 1f : person.transform.localScale.x < 0f ? -1f : 1f); } return; }
            if (s == 3) { Build(pick[3]); return; } if (s == 4) { SiltKeys.Hold(this, pick[4] == 0 ? 0 : pick[4] + 2, s, menu); return; }
            if (s == 5) { if (pick[5] == 0) Toggle(); else if (pick[5] == 1) SiltKeys.Hold(this, 8, s, menu); else if (pick[5] == 2) LetGoSand(); else if (pick[5] == 4) SiltKeys.Hold(this, 14, s, menu); else Magnet(); return; }
            if (s == 6) { if (pick[6] == 0) SiltKeys.Hold(this, 1, s, menu); else if (pick[6] == 1) { if (Quick()) SiltKeys.Hold(this, 12, s, menu); } else SiltKeys.Hold(this, pick[6] == 2 ? 9 : 10, s, menu); return; }
            var h = Hand(s); if (h == null || h.gone) return; lastArm = s;
            if (h.Glassy) { Say("That arm is glass. Break it and it grows back"); return; }
            if (dir.sqrMagnitude < .01f) dir = -h.transform.up;
            if (pick[s] == 0) { Attack(h, dir); if (blastT > 0f) SiltKeys.Hold(this, 13, s, menu); return; }
            if (pick[s] == 3) { SiltKeys.Hold(this, 2, s, menu); return; }
            if (pick[s] == 5) { SiltKeys.Hold(this, 11, s, menu); return; }
            if (pick[s] == 4) { if (reserve < 110f) { Say("No spare sand left for that. Let him soak some up"); return; } reserve -= 110f; Vector2 p = Palm(h), m = Global.main != null ? (Vector2)Global.main.MousePosition - p : dir; if (m.magnitude < .7f) m = dir; FlyingFist.Throw(this, p, m.normalized, 110f); return; }
            if (fists[s - 1] == null) Fist(s, h); else fists[s - 1].Punch(dir);
        }

        internal void AttackAt(Vector2 m)
        {
            struckAt = Time.time;
            if (mode != Mode.Whole) return;
            var h = Hand(lastArm); if (h == null || h.gone) { h = Hand(3 - lastArm); if (h == null || h.gone) return; }
            UseSlot(h.Slot, h, (m - Palm(h)).normalized);
        }

        void Fist(int s, SiltLimb h)
        {
            if (reserve < 110f) { Say("No spare sand left for that. Let him soak some up"); return; }
            reserve -= 110f; if (h.limb.GripBehaviour.isHolding) h.limb.GripBehaviour.DropObject();
            fists[s - 1] = SiltFist.Make(this, h, pick[s] == 1 ? Art.Fist : Art.Hammer, 110f);
        }

        internal bool Active(int s, int k)
        {
            bool down = (mode == Mode.Heap || mode == Mode.Rising) && !Moving;
            if (s == 0) return k > 1 ? finisher != null && finisher.kind == k - 2 || pick[0] == k && SiltKeys.Aiming(this) : k == 0 ? mode == Mode.Swallow || pick[0] == 0 && SiltKeys.Aiming(this) : storm != null;
            if (s == 1 || s == 2) return pick[s] == k && (k == 0 ? blastT > 0f && blastArm != null && blastArm.Slot == s : k == 3 ? pouring && pourArm == s : k == 4 ? false : k == 5 ? walling && pourArm == s : fists[s - 1] != null);
            if (s == 3) return mode == Mode.Shape && shapeSel == k; if (s == 4) return k == 0 ? rivering : beast != null && beast.kind == k - 1; if (s == 5) return k == 0 ? down : k == 1 ? drawing && !afar : k == 2 ? shedding : k == 4 ? afar : pull;
            return k == 0 ? swimming : k == 1 ? World.quickBy == this : k == 2 ? lifting == 1 : lifting == -1;
        }
        internal long Live() { long n = 0; int b = 0; for (int s = 0; s < Powers.Length; s++) for (int k = 0; k < Powers[s].Length; k++, b++) if (Active(s, k)) n |= 1L << b; return n; }

        internal bool PutAway(int s)
        {
            if (s != 1 && s != 2 || fists[s - 1] == null) return false;
            var h = Hand(s); fists[s - 1].Crumble(true); if (h != null) SandWord.Say(Powers[s][pick[s]] + " off", h.transform, h.skin, .12f); return true;
        }

        internal void Menu(PhysicalBehaviour ph, int slot = 5)
        {
            var L = ph.ContextMenuOptions.Buttons;
            L.Add(new ContextMenuButton("siltPowers", "Powers", "Choose what each part of him does", new UnityAction[] { () => PowerMenu.Toggle(this, slot) }));
            L.Add(new ContextMenuButton("siltFall", () => mode == Mode.Whole ? "Fall apart" : "Get up", "Drop into a heap of sand, or build himself back up from the feet", new UnityAction[] { Toggle }));
            L.Add(new ContextMenuButton("siltLeft", () => "Sand in him: " + Mathf.RoundToInt(Has()), "What is in him, spare sand included", new UnityAction[] { () => ModAPI.Notify("Silt has " + Mathf.RoundToInt(Has()) + " grains") }));
            L.Add(new ContextMenuButton("siltClear", "Sweep up loose sand", "Clears every loose grain on the map", new UnityAction[] { () => World.Clear() }));
        }

        SandCount counter;
        internal Vector2 Top
        {
            get
            {
                if (mode == Mode.Shape && shape != null) return (Vector2)shape.transform.position + new Vector2(0f, shape.grid.h * .5f / shape.grid.ppu);
                if (mode == Mode.Whole) { foreach (var l in limbs) if (l.head) return new Vector2(l.transform.position.x, l.transform.position.y + .2f); }
                return heap + new Vector2(0f, mode == Mode.Rising ? 1.6f : .7f);
            }
        }
        float stretch; float PileReach { get { return 3f + stretch + Mathf.Clamp(Mathf.Sqrt(Mathf.Max(Normal, mine) / Normal) - 1f, 0f, 9f) * 1.3f; } }
        Vector2 Feet { get { float low = float.MaxValue; Vector2 p = Torso.transform.position; foreach (var l in limbs) if (l.leg && !l.gone && l.transform.position.y < low) { low = l.transform.position.y; p = l.transform.position; } return p; } }

        internal float Has()
        {
            float n = Mathf.Max(0f, reserve); foreach (var l in limbs) n += l.grid.Full * l.grid.cost + l.grid.owed;
            if (shape != null) n += shape.grid.count * shape.grid.cost + shape.grid.owed;
            foreach (var f in fists) if (f != null) n += f.grid.count * f.grid.cost + f.grid.owed;
            foreach (var c in coats) if (c != null) n += c.grid.count * c.grid.cost + c.grid.owed;
            bool pile = mode == Mode.Heap || mode == Mode.Rising || mode == Mode.Swallow || mode == Mode.Shape && plan != null;
            if (!pile) return n;
            float full = Mathf.Max(Normal, mine), loose = 0f;
            foreach (var g in World.live) if (g.owner == this || g.river == this || !Moving && !g.glass && !g.grit && g.st == GrainState.Loose && (g.p - heap).sqrMagnitude < PileReach * PileReach) loose += g.amt;
            n = Mathf.Max(n, Mathf.Min(full, n + loose));
            return n;
        }
        internal float Whole1 { get { float n = 0f; foreach (var l in limbs) n += l.grid.total * l.grid.cost; return Mathf.Max(1f, n); } }
        internal float Total() { float n = Mathf.Max(0f, reserve); foreach (var l in limbs) n += l.grid.Full * l.grid.cost + l.grid.owed; if (shape != null) n += shape.grid.count * shape.grid.cost + shape.grid.owed; foreach (var f in fists) if (f != null) n += f.grid.count * f.grid.cost + f.grid.owed; foreach (var c in coats) if (c != null) n += c.grid.count * c.grid.cost + c.grid.owed; foreach (var g in World.live) n += g.amt; return n; }

        void Say(string s) { if (Time.unscaledTime - saidAt < 1.5f) return; saidAt = Time.unscaledTime; ModAPI.Notify(s); }

        void Measure()
        {
            measured = true;
            float foot = float.MaxValue, x = 0f; int n = 0; side = Mathf.Sign(person.transform.localScale.x);
            foreach (var l in limbs)
            {
                for (int i = 0; i < l.grid.have.Length; i++) if (l.grid.solid[i]) foot = Mathf.Min(foot, l.grid.World(i).y);
                if (!l.arm && !l.leg && !l.head) { x += l.transform.position.x; n++; }
            }
            x /= Mathf.Max(1, n); foot -= ModAPI.PixelSize * .5f;
            foreach (var l in limbs) { l.rest = new Vector2(l.transform.position.x - x, l.transform.position.y - foot); l.restAngle = l.transform.eulerAngles.z; }
            foreach (var l in limbs) l.Join();
        }

        readonly List<SiltLimb> order = new List<SiltLimb>();
        List<SiltLimb> Order { get { if (order.Count != limbs.Count) { order.Clear(); var next = new List<SiltLimb>(); foreach (var l in limbs) if (l.parent == null) next.Add(l); while (next.Count > 0 && order.Count < limbs.Count) { var l = next[0]; next.RemoveAt(0); order.Add(l); foreach (var c in limbs) if (c.parent == l) next.Add(c); } } return order; } }

        internal void Hurt(SiltLimb l) { hurtAt = Time.time; dirtyLimbs = true; NoGrow(); }
        void NoGrow() { if (grow != null) { grow.dead = true; grow = null; } if (legs != null) { legs.dead = true; legs = null; } young.Clear(); stubs.Clear(); liftFor = 0; }

        bool CarriesLegs(SiltLimb l) { if (l.arm || l.head) return false; foreach (var c in limbs) if (c.parent == l && (c.leg || CarriesLegs(c))) return true; return false; }


        readonly List<int[]> tag = new List<int[]>(); readonly Queue<int> front = new Queue<int>();
        internal void Sever()
        {
            if (mode != Mode.Whole) return; while (tag.Count < limbs.Count) tag.Add(null); int most = 0; for (int k = 0; k < limbs.Count; k++) { int n = limbs[k].grid.have.Length; most = Mathf.Max(most, n); if (tag[k] == null || tag[k].Length != n) tag[k] = new int[n]; System.Array.Clear(tag[k], 0, n); } most++;
            var size1 = new List<int> { 0 }; int all = 0;
            for (int k0 = 0; k0 < limbs.Count; k0++)
            {
                if (limbs[k0].gone) continue; var g0 = limbs[k0].grid; for (int i0 = 0; i0 < g0.have.Length; i0++)
                {
                    if (!g0.Held(i0) || tag[k0][i0] != 0) continue; int id = size1.Count, n = 0; size1.Add(0); front.Clear(); front.Enqueue(k0 * most + i0); tag[k0][i0] = id;
                    while (front.Count > 0)
                    {
                        int q = front.Dequeue(), k = q / most, i = q % most; var l = limbs[k]; var g = l.grid; n++; int x = i % g.w, y = i / g.w;
                        for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { if (Mathf.Abs(dx) + Mathf.Abs(dy) > 2 || dx == 0 && dy == 0) continue; int X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= g.w || Y >= g.h) continue; int j = Y * g.w + X; if (tag[k][j] == 0 && g.Held(j)) { tag[k][j] = id; front.Enqueue(k * most + j); } }
                        foreach (var b in Bridges(k)) if (b.from == i && tag[b.limb][b.to] == 0 && !limbs[b.limb].gone && limbs[b.limb].grid.Held(b.to)) { tag[b.limb][b.to] = id; front.Enqueue(b.limb * most + b.to); }
                    }
                    size1[id] = n; all += n;
                }
            }
            if (size1.Count <= 2) { Stumps(); return; }
            int main = 0; for (int id = 1; id < size1.Count; id++) if (main == 0 || size1[id] > size1[main]) main = id; int stood = 0;
            for (int k = 0; k < limbs.Count; k++) { var l = limbs[k]; if (!l.leg || l.gone) continue; Vector2 f; if (!Floor(l.transform.position, out f)) continue; for (int i = 0; i < tag[k].Length; i++) { int id = tag[k][i]; if (id == 0 || id == stood || size1[id] < all * .25f || stood != 0 && size1[id] <= size1[stood]) continue; if (l.grid.World(i).y - f.y < .12f) stood = id; } }
            var h = Dragged ? Global.main.ToolControllerBehaviour.CurrentTool.ActiveSingleSelected.GetComponent<SiltLimb>() : null; if (stood != 0) main = stood; else if (h != null) { int k = limbs.IndexOf(h); var c = new Dictionary<int, int>(); foreach (int id in tag[k]) if (id != 0 && size1[id] > all * .25f) main = id; }
            hurtAt = Time.time; for (int k = 0; k < limbs.Count; k++) { var l = limbs[k]; if (l.gone) continue; var v = l.rb.velocity; for (int i = 0; i < tag[k].Length; i++) { if (tag[k][i] == 0 || tag[k][i] == main) continue; if (l.grid.gap[i]) l.grid.Show(i); l.grid.Eject(i, v + Random.insideUnitCircle * .35f, this, .5f); } }
            Stumps();
        }
        struct Bridge { internal int from, limb, to; } List<Bridge>[] bridges;
        List<Bridge> Bridges(int k) { if (bridges == null || bridges.Length != limbs.Count) { bridges = new List<Bridge>[limbs.Count]; for (int i = 0; i < limbs.Count; i++) bridges[i] = new List<Bridge>(); for (int i = 0; i < limbs.Count; i++) { int p = limbs[i].parent != null ? limbs.IndexOf(limbs[i].parent) : -1; if (p >= 0) limbs[i].Bridge1((a, b) => { bridges[i].Add(new Bridge { from = a, limb = p, to = b }); bridges[p].Add(new Bridge { from = b, limb = i, to = a }); }); } } return bridges[k]; }
        void Stumps()
        {
            float full = 0f, left = 0f; foreach (var l in limbs) { full += l.grid.total; if (l.gone) continue; if (l.Share < .12f && Time.time - hurtAt < 1f && !young.Contains(l)) { Lose(l, l.rb.velocity); dirtyLimbs = true; } else left += l.grid.Full; } if (left < full * .24f) Collapse(Vector2.zero, false);
        }
        void Lose(SiltLimb l, Vector2 vel)
        {
            if (l.gone) return; l.gone = true; hurtAt = Time.time; l.grid.DropAll(vel, .5f, this, .5f); if (l.limb.GripBehaviour != null && l.limb.GripBehaviour.isHolding) l.limb.GripBehaviour.DropObject(); for (int i = 0; i < 2; i++) if (fists[i] != null && fists[i].arm == l) fists[i].Crumble(); LetGo(l); l.Solid(false);
        }
        internal void Slit(SiltLimb l) { if (mode != Mode.Whole) return; int k = limbs.IndexOf(l); bool any = false; foreach (var b in Bridges(k)) if (l.parent == limbs[b.limb] || l.parent == null && !limbs[b.limb].arm && !limbs[b.limb].head) { l.grid.Eject(b.from, l.rb.velocity + Random.insideUnitCircle * .6f, this, .2f); any = true; } if (any) l.Hurt(); Sever(); }

        internal void LimbOff(SiltLimb l, Vector2 vel) { if (l.gone || mode != Mode.Whole) return; Lose(l, vel); Sever(); }

        internal void Spray(Vector2 p, Vector2 dir, int n, float lo, float hi, float wide)
        {
            Vector2 side = new Vector2(-dir.y, dir.x);
            for (int i = 0; i < n && reserve >= 1f; i++) { reserve -= 1f; World.Spawn(p, dir * Random.Range(lo, hi) + side * Random.Range(-wide, wide) * hi, 1f, SandGrid.Tone(Random.Range(3, 12)), this); }
        }

        void Push()
        {
            if (tick % 2 != 0 || reserve < 2f || Time.time - hurtAt > 1.2f) return;
            foreach (var l in limbs)
            {
                if (l.gone || l.grid.Full >= l.grid.total || l.Share < .8f || Wet(l)) continue;
                for (int k = 0; k < 6; k++)
                {
                    var g = l.grid; int i = Random.Range(0, g.have.Length); if (!g.solid[i] || g.Held(i)) continue;
                    int x = i % g.w; if (!(x > 0 && g.have[i - 1] || x < g.w - 1 && g.have[i + 1] || i >= g.w && g.have[i - g.w] || i + g.w < g.have.Length && g.have[i + g.w])) continue;
                    g.Set(i, true); reserve -= g.cost; break;
                }
            }
        }

        readonly List<SiltLimb> melt = new List<SiltLimb>(); float meltY;
        void Melt(float dt)
        {
            if (melt.Count == 0) return;
            meltY -= 4.6f * dt; bool left = false; foreach (var l in melt) if (l.rb.bodyType != RigidbodyType2D.Kinematic) { l.rb.bodyType = RigidbodyType2D.Kinematic; l.rb.velocity = Vector2.zero; l.rb.angularVelocity = 0f; }
            foreach (var l in melt)
            {
                var g = l.grid;
                for (int i = 0; i < g.have.Length; i++) if (g.have[i] && g.World(i).y > meltY - Random.value * .09f) g.Eject(i, new Vector2(Random.Range(-.7f, .7f), Random.Range(-1f, .2f)), this, .5f);
                if (g.count > 0) left = true; else if (l.rb.simulated) Hide(l);
            }
            if (!left || meltY < heap.y - 6f) EndMelt();
        }
        void EndMelt() { foreach (var l in melt) { l.grid.DropAll(Vector2.zero, .6f, this, .6f); Hide(l); } melt.Clear(); }
        static void Hide(SiltLimb l) { l.Stiffen(false); l.rb.velocity = Vector2.zero; l.rb.angularVelocity = 0f; l.rb.simulated = false; l.gone = false; }

        static void LetGo(SiltLimb l)
        {
            var ph = l.limb.PhysicalBehaviour;
            if (ph.victimPenetrations == null) return;
            foreach (var p in ph.victimPenetrations) if (p != null && p.Joint != null) Destroy(p.Joint);
        }

        internal void Toggle()
        {
            if (mode == Mode.Whole) Collapse(Vector2.zero, true);
            else if (mode == Mode.Shape) { Unshape(); t = 0f; stay = false; }
            else if (mode == Mode.Heap) { if (Time.time < buildTill) return; if (Locked) { Say(Why); return; } Thinker.asked = true; stretch = Mathf.Max(stretch, 3f); stay = false; t = 9f; }
        }
        internal float fellAt = -9f; float buildTill = -9f; internal bool Settling { get { return Time.time - fellAt < .45f || Time.time < buildTill; } }

        void Thaw() { foreach (var l in limbs) { var z = l.GetComponent<FreezeBehaviour>(); if (z != null) Destroy(z); } }
        internal void Collapse(Vector2 push, bool hold)
        {
            if (mode != Mode.Whole && mode != Mode.Rising) return;
            if (!measured) Measure(); mine = Has(); fellAt = Time.time;
            if (plan != null) { plan.dead = true; plan = null; }
            NoGrow();
            for (int i = 0; i < 2; i++) if (fists[i] != null) fists[i].Crumble();
            { var T1 = Torso; heap = T1.gone && trunkAt > 0f ? trunk : (Vector2)T1.transform.position; } coreV = !Torso.gone && Torso.rb.bodyType == RigidbodyType2D.Dynamic ? Vector2.ClampMagnitude(Torso.rb.velocity * .5f + push * .5f, 7f) : Vector2.zero; laidDown = home1 = false; blastT = 0f; hasSafe = false; if (!Stone(heap)) { safe = heap; hasSafe = true; } EndMelt(); Thaw();
            float low = float.MaxValue; foreach (var l in limbs) if (l.leg) low = Mathf.Min(low, l.transform.position.y);
            Vector2 under; bool slow = mode == Mode.Whole && Torso.rb.velocity.magnitude < 2.5f && Floor(new Vector2(heap.x, low), out under) && low - under.y < .3f; meltY = -9999f;
            foreach (var l in limbs)
            {
                var v = l.rb.velocity;
                if (l.limb.GripBehaviour != null && l.limb.GripBehaviour.isHolding) l.limb.GripBehaviour.DropObject();
                LetGo(l);
                if (slow && !l.gone && l.Share > .2f && (l.leg || hold))
                {
                    l.rb.velocity = Vector2.zero; l.rb.angularVelocity = 0f; l.rb.bodyType = RigidbodyType2D.Kinematic; l.grid.ShowAll(); l.grid.Splinter(this); melt.Add(l);
                    for (int i = 0; i < l.grid.have.Length; i++) if (l.grid.have[i]) meltY = Mathf.Max(meltY, l.grid.World(i).y);
                    continue;
                }
                l.grid.DropAll(v * .8f + push, loose1, this, .62f); Hide(l);
            }
            int room = World.Room; for (int i = 0; i < room && reserve >= 4f; i++) { if (World.Spawn(heap + Random.insideUnitCircle * .15f * size, Random.insideUnitCircle * 1.2f, 4f, SandGrid.Tone(Random.Range(3, 9)), this) == null) { reserve -= 4f; break; } reserve -= 4f; } Spread();
            mode = Mode.Heap; stay = hold; t = 0f;
        }

        internal static bool Floor(Vector2 from, out Vector2 at, bool sand = false, bool firm = false)
        {
            int n = Physics2D.RaycastNonAlloc(from + Vector2.up * .5f, Vector2.down, ray, 60f, SandWorld.SolidMask);
            float best = float.MaxValue; at = from;
            for (int i = 0; i < n; i++)
            {
                var h = ray[i]; if (h.collider.isTrigger || h.normal.y < .35f || h.distance >= best || !sand && SandWorld.Surface(h.collider) || firm && !SandWorld.Surface(h.collider) && h.rigidbody != null && h.rigidbody.bodyType == RigidbodyType2D.Dynamic && h.rigidbody.constraints != RigidbodyConstraints2D.FreezeAll) continue;
                if (h.collider.GetComponent<LimbBehaviour>() != null || h.rigidbody != null && (h.rigidbody.GetComponent<Glut>() != null || h.rigidbody.GetComponent<Pitch>() != null || h.rigidbody.GetComponent<PitchTip>() != null || h.rigidbody.GetComponent<GlassBit>() != null || h.rigidbody.GetComponent<Beast>() != null || h.rigidbody.GetComponent<SiltFist>() != null || h.rigidbody.GetComponent<SiltHandle>() != null) || (h.rigidbody != null && h.rigidbody.mass < .02f)) continue;
                best = h.distance; at = h.point;
            }
            return best < float.MaxValue;
        }

        void Gather(float need, float r)
        {
            sandQ.Clear(); float n = 0f;
            var L = r > 0f ? World.Near(heap, r, true) : World.Joined(heap, Arm, true); World.Layers(L, mode == Mode.Whole ? Feet : heap, .24f * size); foreach (var g in L) { if (n > need) break; sandQ.Enqueue(g); n += g.amt; }
        }

        float Arm { get { return .85f * size; } }
        internal float crumbs; float Give1 { get { return mode == Mode.Whole ? Mathf.Max(0f, reserve - Share * Cost) : mode == Mode.Shape && plan == null ? Mathf.Min(reserve, crumbs) : reserve; } }
        float InReach() { float n = Give1; foreach (var g in World.Joined(heap, Arm, true)) n += g.amt; return n; }
        float InReach(float r) { float n = reserve; foreach (var g in World.Near(heap, r, true)) n += g.amt; return n; }

        void Feed(Plan p, float rate, float dt)
        {
            quota += rate * dt;
            while (quota > 0f && !p.Done)
            {
                Grain g = null;
                while (sandQ.Count > 0) { var q = sandQ.Dequeue(); if (q.live && q.st == GrainState.Loose) { g = q; break; } }
                if (g == null)
                {
                    if (Give1 < 1f) { quota = 0f; return; }
                    float a = Mathf.Min(4f, Give1);
                    g = World.Spawn((mode == Mode.Whole ? (Vector2)Torso.transform.position : heap) + Random.insideUnitCircle * .1f, Vector2.up, a, SandGrid.Tone(Random.Range(3, 10)), this);
                    if (g == null) return; reserve -= a; crumbs -= a;
                }
                if (g.owner != this) g.owner = this;
                quota -= g.amt; World.Send(g, p);
            }
        }
        bool Dry { get { return sandQ.Count == 0 && Give1 < 1f; } }

        void Place()
        {
            if (!Floor(heap, out ground)) ground = heap; else { float bed = World.Over(ground.x, ground.y) - ground.y, need = 0f; foreach (var l in limbs) need += l.grid.total * l.grid.cost; if (bed > .25f && InReach(PileReach) > need * 2f) ground.y += Mathf.Max(0f, bed - .14f); }
            float s = Mathf.Sign(person.transform.localScale.x) * side;
            foreach (var l in limbs)
            {
                Vector3 pos = new Vector3(ground.x + l.rest.x * s * size, ground.y + .01f + l.rest.y * size, l.transform.position.z);
                l.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, l.restAngle * s));
                l.gone = false; l.Solid(true);
            }
        }

        void Sag(float dt)
        {
            Vector2 at; if (!Floor(ground + Vector2.up * .3f, out at)) return; float top = float.MaxValue; for (int k = -1; k < 2; k++) top = Mathf.Min(top, Mathf.Max(at.y, World.Over(ground.x + k * .07f, at.y) - .1f)); float d = top - ground.y; if (d > -.01f) return; d = Mathf.Max(d, -1.8f * dt);
            ground.y += d; foreach (var l in limbs) { var z = l.transform.position; z.y += d; l.transform.position = z; if (l.rb.simulated) l.rb.position = z; }
        }

        bool Drowned(Vector2 p) { for (int i = -1; i < 2; i++) { Vector2 q = p + new Vector2(i * .12f, .32f); if (WaterField.Under(q) || WaterBehaviour.IsPointUnderWater(q)) return true; } return false; }
        float wetSaid = -99f;
        void Spread()
        {
            if (reserve < 4f) return; int n = 0; foreach (var g in World.live) if (g.from == this && g.heap == null && !g.still && g.st == GrainState.Loose && !g.glass && !g.grit) n++; if (n == 0) return;
            float a = reserve / n; foreach (var g in World.live) if (g.from == this && g.heap == null && !g.still && g.st == GrainState.Loose && !g.glass && !g.grit) g.amt += a; reserve = 0f;
        }
        void Mine()
        {
            if (melt.Count > 0 || mine <= Normal) return; float n = reserve, r = PileReach + .5f;
            foreach (var g in World.live) if (g.owner == this || g.river == this || g.from == this && g.owner == null && g.river == null && !g.glass && !g.grit && (g.p - heap).sqrMagnitude < r * r) n += g.amt;
            if (n < mine * .93f) mine = Mathf.Max(Normal, n);
        }
        void Rise()
        {
            if (Drowned(heap)) { t = .8f; if (Time.time - wetSaid > 12f) { wetSaid = Time.time; Say("He cannot build himself under water. Hold H and flow out of it"); } return; }
            Mine(); Resize(Mathf.Sqrt(Mathf.Min(InReach(PileReach), Mathf.Max(Normal, mine)) / Normal));
            float need = 0f; foreach (var l in limbs) need += l.grid.total * l.grid.cost;
            if (InReach(PileReach) < need * .62f) { Say("Not enough sand near him to stand up. Drag him to some more"); stay = true; poor = true; return; }
            Place(); plan = new Plan();
            float top = 0f; foreach (var l in limbs) if (l.arm) for (int i = 0; i < l.grid.solid.Length; i++) if (l.grid.solid[i]) top = Mathf.Max(top, l.grid.World(i).y);
            foreach (var l in limbs)
                for (int i = 0; i < l.grid.solid.Length; i++)
                {
                    if (!l.grid.solid[i] || l.grid.have[i]) continue;
                    float y = l.grid.World(i).y;
                    plan.Add(l.grid, i, (l.arm ? top + (top - y) * .5f : y) + Random.value * .09f);
                }
            plan.Sort(); Gather(need * 1.05f, PileReach); quota = 0f; mode = Mode.Rising; t = 0f;
        }

        void Stand()
        {
            plan = null;
            foreach (var l in limbs) if (l.leg && l.Share < .5f || !l.arm && !l.leg && !l.head && l.Share < .5f)
                { mode = Mode.Rising; Collapse(Vector2.zero, true); Say("Not enough sand to hold him up. Drag him to some more"); poor = true; return; }
            foreach (var l in limbs)
            {
                l.rb.bodyType = RigidbodyType2D.Dynamic; l.rb.simulated = true; l.rb.velocity = Vector2.zero; l.rb.angularVelocity = 0f;
                l.gone = l.Share < .4f; if (l.gone) l.grid.DropAll(Vector2.zero, .3f, this, .5f);
                l.Solid(!l.gone);
                if (!l.gone) Clear(l);
            }
            mode = Mode.Whole; hurtAt = Time.time - .4f; gulp = Time.time + 4f;
        }
        float gulp = -9f;
        void Gulp()
        {
            if (Time.time > gulp || tick % 2 != 0 || shedding || Dragged) return; float left = mine - Has(); foreach (var g in World.live) if (g.st == GrainState.Homing && g.owner == this) left -= g.amt; if (left < 4f) { return; }
            Vector2 at = Feet; var L = World.Near(at, PileReach); World.Layers(L, at, .24f * size); int n = 0; foreach (var g in L) { if (g.owner != null && g.owner != this || g.river != null || left <= 0f || ++n > 12) break; g.owner = this; g.eat = Torso.transform; World.Fly(g); left -= g.amt; }
        }

        int[] steps = new int[0];
        void Outward(int k, HashSet<SiltLimb> coming = null)
        {
            var g = limbs[k].grid; int n = g.have.Length; if (steps.Length < n) steps = new int[n]; for (int i = 0; i < n; i++) steps[i] = 999; front.Clear(); for (int i = 0; i < n; i++) if (g.Held(i)) { steps[i] = 0; front.Enqueue(i); } foreach (var b in Bridges(k)) if (steps[b.from] > 0 && !limbs[b.limb].gone && (limbs[b.limb].grid.Held(b.to) || coming != null && coming.Contains(limbs[b.limb]))) { steps[b.from] = 1; front.Enqueue(b.from); }
            while (front.Count > 0) { int i = front.Dequeue(), x = i % g.w, d = steps[i] + 1; if (x > 0 && g.solid[i - 1] && steps[i - 1] > d) { steps[i - 1] = d; front.Enqueue(i - 1); } if (x < g.w - 1 && g.solid[i + 1] && steps[i + 1] > d) { steps[i + 1] = d; front.Enqueue(i + 1); } if (i >= g.w && g.solid[i - g.w] && steps[i - g.w] > d) { steps[i - g.w] = d; front.Enqueue(i - g.w); } if (i + g.w < n && g.solid[i + g.w] && steps[i + g.w] > d) { steps[i + g.w] = d; front.Enqueue(i + g.w); } }
        }
        readonly List<SiltLimb> young = new List<SiltLimb>(), stubs = new List<SiltLimb>(); Plan legs; int liftFor; float liftNot = -9f; readonly float[] depth1 = new float[64];
        bool Up(SiltLimb l, float dt)
        {
            Vector2 j = l.limb.Joint != null ? (Vector2)l.transform.TransformPoint(l.limb.Joint.anchor) : (Vector2)l.transform.position, f; float low = float.MaxValue; for (int i = 0; i < l.grid.solid.Length; i++) if (l.grid.solid[i]) low = Mathf.Min(low, l.grid.World(i).y); if (l.parent != null) j.y = Mathf.Max(j.y, l.parent.transform.position.y);
            if (Dragged || !Floor(j, out f, false, true) || low > f.y - .02f) return false; float deep = f.y - low, d = Mathf.Min(deep, 2.6f * size * dt);
            foreach (var q in limbs) { var r = q.rb; if (!r.simulated || r.bodyType != RigidbodyType2D.Dynamic) continue; r.position += new Vector2(0f, d); r.velocity = new Vector2(r.velocity.x * .8f, -Physics2D.gravity.y * r.gravityScale * dt); } hurtAt = Mathf.Min(hurtAt, Time.time - 2f); return true;
        }
        void Shorten(SiltLimb l) { if (l.gone) return; l.gone = true; l.grid.DropAll(Vector2.zero, .3f, this, .3f); l.Solid(false); LetGo(l); dirtyLimbs = true; bool trunk1 = !l.arm && !l.leg && !l.head; foreach (var c in limbs) if (c.parent == l && !c.gone && (!trunk1 || c.Share < .5f)) Shorten(c); }

        void Regrow(float dt)
        {
            for (int i = stubs.Count - 1; i >= 0; i--) if (stubs[i].gone || stubs[i].Share >= .9f) stubs.RemoveAt(i);
            foreach (var q in stubs) if (Up(q, dt)) break;
            if (Time.time < gave || Time.time - hurtAt < .75f && Time.time - soakAt > .5f) return;
            float rate = 230f * Mathf.Max(1f, size * size); bool had = grow != null || legs != null;
            if (grow != null) { Feed(grow, rate, dt); if ((grow.Done || Dry) && grow.flying <= 0) grow = null; }
            if (legs != null) { Feed(legs, rate, dt); if ((legs.Done || Dry) && legs.flying <= 0) legs = null; }
            if (had && grow == null && legs == null) { young.Clear(); stubs.Clear(); foreach (var l in limbs) if (!l.gone && l.Share < .3f) { Shorten(l); return; } }
            bool lifting = liftFor > 0; if (grow != null && legs != null || !had && !lifting && (tick & 7) != 0) return;
            heap = Feet; if (!lifting) foreach (var l in limbs) { reserve += l.grid.owed; l.grid.owed = 0f; }
            float left = InReach(); bool none = true; if (grow == null) none &= !Start(false, ref left, dt); else none = false; if (legs == null) none &= !Start(true, ref left, dt); else none = false;
            if (none && grow == null && legs == null && (tick & 15) == 0) Soak();
        }
        bool Start(bool leg, ref float left, float dt)
        {
            var add = new List<SiltLimb>(); var fresh = new HashSet<SiltLimb>(); bool work = false, more = true;
            while (more) { more = false; foreach (var l in Order) { if (l.leg != leg || !l.gone || fresh.Contains(l) || Wet(l) || !Next1(l, fresh)) continue; work = true; float need = l.grid.total * l.grid.cost; if (left < need * (l.leg ? .9f : .4f)) continue; left -= need; fresh.Add(l); add.Add(l); more = true; } }
            foreach (var l in Order) if (l.leg == leg && !l.gone && l.grid.Full < l.grid.total && !Wet(l)) { work = true; if (!add.Contains(l)) add.Insert(0, l); left -= (l.grid.total - l.grid.Full) * l.grid.cost; }
            if (add.Count == 0) { if (leg) liftFor = 0; if (work) Lacking(); return work; }
            if (leg && Time.time > liftNot)
            {
                foreach (var l in add) if (l.Share < .85f || l.gone) if (Up(l, dt)) { if (++liftFor < 200) return true; liftNot = Time.time + 3f; liftFor = 0; foreach (var q in add) if (!q.gone && q.Share < .3f) { Shorten(q); return true; } break; }
            }
            if (leg) liftFor = 0; var p = new Plan(); foreach (var l in add) if (l.gone) { l.gone = false; l.Solid(true); Clear(l); }
            foreach (var l in add) { if (!young.Contains(l)) young.Add(l); if (leg && l.Share < .85f && !stubs.Contains(l)) stubs.Add(l); }
            var rest = new List<SiltLimb>(add); var done = new HashSet<SiltLimb>(); int guard = 0;
            while (rest.Count > 0 && guard++ < 40)
                for (int n = 0; n < rest.Count; n++)
                {
                    var l = rest[n]; int k = limbs.IndexOf(l); float from = 0f; if (fresh.Contains(l)) { float b0 = 99f; foreach (var o in limbs) { if (o.gone || !(o == l.parent || o.parent == l) || rest.Contains(o) && fresh.Contains(o)) continue; b0 = Mathf.Min(b0, fresh.Contains(o) && done.Contains(o) ? depth1[limbs.IndexOf(o)] : 0f); } if (b0 > 98f) { if (guard < 39) continue; b0 = 0f; } from = b0; }
                    Outward(k, done); float top = 0f; for (int i = 0; i < l.grid.solid.Length; i++) if (l.grid.solid[i] && !l.grid.Held(i)) { float z = Mathf.Min(steps[i], 60) * .03f; top = Mathf.Max(top, z); p.Add(l.grid, i, from + z + Random.value * .04f); }
                    if (k < depth1.Length) depth1[k] = from + top; done.Add(l); rest.RemoveAt(n--);
                }
            if (p.slots.Count == 0) return work; p.Sort(); float all = p.slots.Count * Cost; var other = leg ? grow : legs; if (other != null) all += (other.slots.Count - other.next) * Cost; Gather(all, 0f);
            if (Dry) { foreach (var l in add) { young.Remove(l); stubs.Remove(l); } foreach (var l in fresh) if (l.grid.count == 0) { l.gone = true; l.Solid(false); } Lacking(); return true; }
            quota = 0f; if (leg) legs = p; else grow = p; return true;
        }
        bool Next1(SiltLimb l, HashSet<SiltLimb> fresh) { if (l.parent != null && (fresh.Contains(l.parent) || !l.parent.gone && l.parent.Share >= .5f)) return true; if (l.arm || l.head) return false; foreach (var c in limbs) if (c.parent == l && !c.arm && !c.head && (fresh.Contains(c) || !c.gone && c.Share >= .5f)) return true; return false; }
        void Lacking()
        {
            if (Time.time - drySaid < 14f || Time.time - hurtAt < 2.5f || Dragged || grow != null || legs != null) return; float full = 0f, left1 = 0f; foreach (var l in limbs) { full += l.grid.total; left1 += l.grid.Full; } if (left1 < full * .9f) { drySaid = Time.time; Say("No sand near him to mend with"); }
        }

        float drySaid = -99f;
        void Soak()
        {
            if (reserve >= 400f * Cost || Time.time < soakAfter) return;
            int n = 0; Transform foot = null; float low = float.MaxValue;
            foreach (var l in limbs) if (l.leg && l.transform.position.y < low) { low = l.transform.position.y; foot = l.transform; }
            Vector2 at = foot != null ? (Vector2)foot.position : heap; var L = World.Joined(at, Arm, true); World.Layers(L, at, .24f * size); foreach (var g in L) { if (g.heap != null && Mathf.Abs(g.p.x - at.x) < .24f * size && L.Count > 60) break; g.owner = this; g.eat = foot; World.Fly(g); if (++n > 14) break; }
        }


        class Pass { internal Collider2D c; internal Rigidbody2D rb; internal int let; internal float seen; internal bool lodged; }
        readonly List<Pass> passes = new List<Pass>(); internal const float Fast = 3.2f;
        internal int calm; internal bool loosen; readonly List<Vector2> wasV = new List<Vector2>(); readonly List<float> wasW = new List<float>();

        internal float struckAt = -9f; readonly Dictionary<Collider2D, int> jam = new Dictionary<Collider2D, int>();
        internal bool Thrown(Collider2D c)
        {
            var l = c.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null) return true; if (Time.time - struckAt < .8f || Dragged) return false; var q = Pitch.Trunk(l.Person); if (q == null) return true; Vector2 v = q.PhysicalBehaviour.rigidbody.velocity, d = (Vector2)Torso.transform.position - (Vector2)q.transform.position; return v.magnitude > 5.5f && v.magnitude > going.magnitude * 1.5f && Vector2.Dot(v, d) > 0f;
        }
        internal bool Through(Collider2D c)
        {
            var rb = c != null ? c.attachedRigidbody : null;
            if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic || rb.constraints == RigidbodyConstraints2D.FreezeAll || Mine(c) || Holding(rb)) return false;
            var who = c.GetComponent<LimbBehaviour>();
            if (who != null && who.Person != null) { bool any = false; foreach (var l in who.Person.Limbs) if (l != null && l.Collider != null && l.Collider.enabled) any |= Let(l.Collider); return any; }
            bool one = false; foreach (var o in rb.GetComponents<Collider2D>()) if (o.enabled && !o.isTrigger) one |= Let(o);
            return one;
        }

        bool Let(Collider2D c)
        {
            foreach (var q in passes) if (q.c == c) { q.seen = Mathf.Max(q.seen, Time.time + .1f); return true; }
            var p = new Pass { c = c, rb = c.attachedRigidbody, seen = Time.time + .35f }; bool glazed = false;
            for (int i = 0; i < limbs.Count; i++) { var o = limbs[i].limb.Collider; if (o == null || o == c || Physics2D.GetIgnoreCollision(o, c)) continue; if (limbs[i].Stops(c)) { glazed = true; continue; } p.let |= 1 << i; foreach (var q in limbs[i].All) if (q != null) Physics2D.IgnoreCollision(q, c, true); }
            if (glazed && p.let == 0) return false; passes.Add(p); return true;
        }

        bool Holding(Rigidbody2D rb) { foreach (var l in limbs) if (l.hand && l.limb.GripBehaviour.CurrentlyHolding != null && l.limb.GripBehaviour.CurrentlyHolding.rigidbody == rb) return true; return false; }

        void Watch(float dt)
        {
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = -lo; foreach (var l in limbs) { Vector2 p = l.transform.position; lo = new Vector2(Mathf.Min(lo.x, p.x), Mathf.Min(lo.y, p.y)); hi = new Vector2(Mathf.Max(hi.x, p.x), Mathf.Max(hi.y, p.y)); }
            Vector2 pad = new Vector2(.25f, .25f), wide = new Vector2(1.6f, 1.6f); lo -= pad; hi += pad;
            int n = Physics2D.OverlapAreaNonAlloc(lo - wide, hi + wide, near, SandWorld.SolidMask); Vector2 v0 = Torso.rb.velocity;
            for (int i = 0; i < n; i++)
            {
                var c = near[i]; var rb = c.attachedRigidbody; if (rb == null || c.isTrigger || rb.mass < .02f) continue;
                Vector2 v = rb.velocity - v0; float sp = v.magnitude; if (sp < Fast || !Coming(rb)) continue;
                var b = c.bounds; float gx = Mathf.Max(0f, Mathf.Max(lo.x - b.max.x, b.min.x - hi.x)), gy = Mathf.Max(0f, Mathf.Max(lo.y - b.max.y, b.min.y - hi.y));
                if (Mathf.Max(gx, gy) > sp * dt * 2.5f + .05f || !Thrown(c)) continue;
                Through(c);
            }
        }

        void Plough(float dt)
        {
            Vector2 v0 = Torso.rb.velocity; bool any = passes.Count > 0; foreach (var l in limbs) if (l.grid.gapN > 0) any = true; if (!any) return;
            foreach (var l in limbs) { if (l.want == null) l.want = new bool[l.grid.have.Length]; else System.Array.Clear(l.want, 0, l.want.Length); }
            for (int k = passes.Count - 1; k >= 0; k--)
            {
                var p = passes[k]; if (p.c == null || p.rb == null || !p.c.enabled) { passes.RemoveAt(k); continue; }
                var b = p.c.bounds; Vector2 v = p.rb.velocity, rel = v - v0; float sp = rel.magnitude; int took = 0; bool inside = false; float own = v.magnitude;
                if (p.lodged && own > 9f && own > v0.magnitude * 1.7f) p.lodged = false; bool dig = !p.lodged && own > 1.6f && own > v0.magnitude * .8f;
                int steps = Mathf.Clamp(Mathf.CeilToInt(sp * dt / .08f), 1, 8); Vector2 back = rel * dt;
                float x0 = Mathf.Min(b.min.x, b.min.x - back.x), x1 = Mathf.Max(b.max.x, b.max.x - back.x), y0 = Mathf.Min(b.min.y, b.min.y - back.y), y1 = Mathf.Max(b.max.y, b.max.y - back.y);
                foreach (var l in limbs)
                {
                    if (l.gone || !l.rb.simulated) continue;
                    var lb = new Bounds(l.transform.position, new Vector3(1f, 1f, 0f) * size);
                    if (lb.min.x > x1 || lb.max.x < x0 || lb.min.y > y1 || lb.max.y < y0) continue;
                    var g = l.grid; int got = 0;
                    for (int i = 0; i < g.have.Length; i++)
                    {
                        if (!g.Held(i)) continue; Vector2 q = g.World(i);
                        if (q.x < x0 || q.x > x1 || q.y < y0 || q.y > y1) continue;
                        bool hit = false; for (int s = 0; s < (dig ? steps : 1) && !hit; s++) hit = p.c.OverlapPoint(q + back * (s / (float)steps));
                        if (!hit) continue; inside = true;
                        if (!dig) { l.want[i] = true; continue; } if (!g.have[i]) continue;
                        if (sp > 5f) g.hard = true; g.Eject(i, v * Random.Range(.25f, .85f) + Random.insideUnitCircle * (.5f + sp * .12f), this, .35f); got++;
                    }
                    if (got > 0) { l.Hurt(); took += got; }
                }
                if (took > 0) p.rb.velocity = v0 + rel * Mathf.Max(.55f, p.rb.mass / (p.rb.mass + took * .0016f));
                if (inside) { p.seen = Mathf.Max(p.seen, Time.time + .12f); if (!dig) p.lodged = true; }
                if (Time.time > p.seen) { Unlet(p); passes.RemoveAt(k); }
            }
            SiltLimb lost = null;
            foreach (var l in limbs)
            {
                var g = l.grid; if (g.gapN == 0 && passes.Count == 0) { l.buried = 0; continue; } for (int i = 0; i < g.have.Length; i++) if (l.want[i]) g.Hide(i); else if (g.gap[i]) g.Show(i);
                if (g.gapN > g.total * .88f) { if (++l.buried > 110 && (l.arm || l.head)) lost = l; } else l.buried = 0;
            }
            if (lost != null && mode == Mode.Whole) { lost.buried = 0; LimbOff(lost, Vector2.zero); }
        }
        void Unlet(Pass p) { for (int i = 0; i < limbs.Count; i++) if ((p.let >> i & 1) != 0 && p.c != null) foreach (var o in limbs[i].All) if (o != null) Physics2D.IgnoreCollision(o, p.c, false); }

        internal void Own(SiltLimb l, Collider2D n)
        {
            int k = limbs.IndexOf(l); Kin(this, l, n);
            foreach (var p in passes) if (p.c != null && (p.let >> k & 1) != 0) Physics2D.IgnoreCollision(n, p.c, true); foreach (var f in fists) if (f != null) f.Spare(n);
        }
        static void Kin(SiltBody b, SiltLimb l, Collider2D n) { foreach (var o in b.limbs) if (o != l) foreach (var c in o.All) if (c != null && c != n) Physics2D.IgnoreCollision(n, c, true); }

        readonly HashSet<Collider2D> seenJam = new HashSet<Collider2D>();
        void Jammed()
        {
            if (mode != Mode.Whole || (tick & 3) != 0) return; bool drag = Dragged; Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = -lo; foreach (var l in limbs) if (!l.gone) { var b = l.Box; lo = new Vector2(Mathf.Min(lo.x, b.min.x), Mathf.Min(lo.y, b.min.y)); hi = new Vector2(Mathf.Max(hi.x, b.max.x), Mathf.Max(hi.y, b.max.y)); }
            int n = Physics2D.OverlapAreaNonAlloc(lo, hi, near, SandWorld.SolidMask); var found = new List<Collider2D>();
            for (int i = 0; i < n; i++)
            {
                var c = near[i]; var rb = c.attachedRigidbody; if (rb == null || c.isTrigger || rb.bodyType != RigidbodyType2D.Dynamic || rb.mass < .02f || rb.mass > 6f || Mine(c) || Passing(c) || c.GetComponent<LimbBehaviour>() != null) continue; var cb = c.bounds; int touch = 0; bool deep = false;
                foreach (var l in limbs)
                {
                    if (l.gone) continue; var lb = l.Box; if (lb.min.x > cb.max.x + .02f || lb.max.x < cb.min.x - .02f || lb.min.y > cb.max.y + .02f || lb.max.y < cb.min.y - .02f) continue; bool t = false;
                    foreach (var o in l.All) { if (o == null || !o.enabled || Physics2D.GetIgnoreCollision(o, c)) continue; float d = Physics2D.Distance(o, c).distance; if (d < .015f) t = true; if (d < -.06f) deep = true; } if (t) touch++;
                }
                if (!deep && !(drag && touch > 1)) continue; int k; jam.TryGetValue(c, out k); seenJam.Add(c); jam[c] = ++k; if (k > (deep ? 5 : 3)) found.Add(c);
            }
            if (jam.Count > 0) { var old = new List<Collider2D>(); foreach (var q in jam.Keys) if (!seenJam.Contains(q)) old.Add(q); foreach (var q in old) jam.Remove(q); } seenJam.Clear();
            foreach (var c in found) { jam.Remove(c); Through(c); }
        }
        bool Passing(Collider2D c) { foreach (var p in passes) if (p.c == c) return true; return false; }
        internal bool Dragged { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; var h = c != null && c.CurrentTool != null ? c.CurrentTool.ActiveSingleSelected : null; var l = h != null ? h.GetComponent<SiltLimb>() : null; return l != null && l.body == this && Input.GetMouseButton(0); } }

        void Clear(SiltLimb l)
        {
            int at = limbs.IndexOf(l); foreach (var p in passes) if (p.c != null && (p.let >> at & 1) != 0) foreach (var o in l.All) if (o != null) Physics2D.IgnoreCollision(o, p.c, true);
            int n = Physics2D.OverlapCircleNonAlloc(l.transform.position, .32f, near, SandWorld.SolidMask);
            var found = new Collider2D[n]; for (int i = 0; i < n; i++) found[i] = near[i];
            foreach (var c in found) if (!c.isTrigger) Through(c);
        }


        internal const float Soft = 1.7f, Burst = 12.5f; Vector2 going, splatN, splatV; float goingAt; bool splat;
        internal bool Coming(Rigidbody2D r) { return r.velocity.magnitude > Fast && r.velocity.sqrMagnitude > going.sqrMagnitude * .5f; }
        internal float Into(SiltLimb l, Vector2 n) { int i = limbs.IndexOf(l); float own = i >= 0 && i < wasV.Count ? -Vector2.Dot(wasV[i], n) : 0f; return Mathf.Max(-Vector2.Dot(going, n), own * (Dragged ? .85f : .55f)); }
        internal void Splat(Vector2 at, Vector2 n) { if (splat || mode != Mode.Whole) return; splat = true; splatN = n; splatV = going; }
        readonly List<int> thinned = new List<int>();
        internal void Smear(SiltLimb by, Vector2 p, Vector2 n, float v)
        {
            if (mode != Mode.Whole || Time.time < by.smearAt) return; by.smearAt = Time.time + .12f; float b = v / (U * 60f), all = 0f, r = (12f + b * 1.9f) * U * size; foreach (var l in limbs) all += l.grid.total;
            int take = (int)(Mathf.Min(360f, 3f + (b - 2f) * (b - 2f) * 1.25f) / 1300f * all); if (take < 3) return; Vector2 along = new Vector2(-n.y, n.x); float run = Vector2.Dot(going, along) * .15f; int had = World.live.Count; thinned.Clear();
            for (int k = 0; k < limbs.Count; k++) { var l = limbs[k]; if (l.gone || !l.rb.simulated) continue; var g = l.grid; if (((Vector2)l.transform.position - p).magnitude > r + .5f * size) continue; for (int i = 0; i < g.have.Length; i++) if (g.have[i] && !g.glass[i] && (g.World(i) - p).sqrMagnitude < r * r) thinned.Add(k * 4096 + i); }
            for (int q = 0; q < take && thinned.Count > 0; q++)
            {
                int j = Random.Range(0, thinned.Count), z = thinned[j]; thinned[j] = thinned[thinned.Count - 1]; thinned.RemoveAt(thinned.Count - 1); var l = limbs[z / 4096]; if (l.grid.count < l.grid.total * .42f) continue;
                Vector2 at = l.grid.World(z % 4096); float s = Vector2.Dot(at - p, along), w = Random.value; l.grid.Eject(z % 4096, along * ((s < 0f ? -1f : 1f) * w * v * .42f + run) + n * (Random.Range(.1f, 1f) * v * .3f), this, .2f); l.hurt = true;
                if (World.live.Count > had) { had = World.live.Count; var o = World.live[had - 1]; o.back = this; back.Add(new Back { g = o, at = Time.time + Random.Range(.75f, 1.6f) }); }
            }
            dirtyLimbs = true; if (grow == null && legs == null) hurtAt = Mathf.Max(hurtAt, Time.time - .55f);
        }
        float rubAt; internal void Rub(Vector2 p, Vector2 n, Vector2 slide)
        {
            float v = slide.magnitude; if (mode != Mode.Whole || Time.time < rubAt || v < .8f || reserve < 20f) return; rubAt = Time.time + Mathf.Lerp(.07f, .02f, v / 7f); reserve -= 1f; var g = World.Spawn(p + n * .02f + Random.insideUnitCircle * .03f, slide * Random.Range(.1f, .5f) + n * Random.Range(.1f, .3f) * Mathf.Min(4f, v), 1f, SandGrid.Tone(Random.Range(4, 10)), this); if (g == null) return; g.back = this; back.Add(new Back { g = g, at = Time.time + Random.Range(.6f, 1.5f) });
        }
        struct Hopper { internal SiltLimb l; internal int i; internal Vector2 way; internal float t0, pace, high, wide; } readonly List<Hopper> hoppers = new List<Hopper>(); float hopAt;
        internal void Hop(List<SandWorld.Speck> to)
        {
            if (mode == Mode.Rising) Crust(to);
            if (!Hops || mode != Mode.Whole || finisher != null || !(grow != null && grow.flying > 0 || legs != null && legs.flying > 0) || Wet(Torso)) { hoppers.Clear(); return; }
            if (Time.time > hopAt)
            {
                hopAt = Time.time + .25f; hoppers.RemoveAll(h => h.l == null || h.l.gone || !h.l.grid.have[h.i] || Random.value < .3f);
                for (int k = 0; k < limbs.Count && hoppers.Count < 26; k++)
                {
                    var l = limbs[k]; var g = l.grid; if (l.gone || !l.rb.simulated || g.count == 0) continue; int own = 0; foreach (var h in hoppers) if (h.l == l) own++; if (own >= 9) continue;
                    foreach (var b in Bridges(k)) { if (own >= 9) break; if (!limbs[b.limb].gone || !g.have[b.from] || Random.value > .2f) continue; Vector2 d = g.World(b.from) - (Vector2)l.transform.position; own++; Jump(l, b.from, d); }
                    if (g.Full >= g.total * .985f) continue;
                    for (int q = 0; q < 50 && own < 9; q++)
                    {
                        int i = Random.Range(0, g.have.Length); if (!g.have[i] || g.glass[i]) continue; int x = i % g.w, y = i / g.w; Vector2 open = Vector2.zero; int n = 0;
                        for (int dy = -1; dy < 2; dy++) for (int dx = -1; dx < 2; dx++) { int X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= g.w || Y >= g.h) continue; int o = Y * g.w + X; if (g.solid[o] && !g.Held(o)) { open += new Vector2(dx, dy); n++; } }
                        if (n < 2 || open.sqrMagnitude < .5f) continue; own++; Jump(l, i, (Vector2)l.transform.TransformPoint(open) - (Vector2)l.transform.position);
                    }
                }
            }
            float px = ModAPI.PixelSize * size;
            foreach (var h in hoppers) { if (h.l == null || h.l.gone || !h.l.grid.have[h.i]) continue; float u = (Time.time - h.t0) * h.pace; u -= Mathf.Floor(u); float up = 4f * u * (1f - u); Vector2 side = new Vector2(-h.way.y, h.way.x); Vector2 p = h.l.grid.World(h.i) + (h.way * (.5f + up * h.high) + side * ((u - .5f) * h.wide)) * px; to.Add(new SandWorld.Speck { p = p, c = h.l.grid.col[h.i] }); }
        }
        internal static bool Hops = true;
        void Jump(SiltLimb l, int i, Vector2 way) { way = way.normalized; way = (way + Vector2.up * .35f).normalized; hoppers.Add(new Hopper { l = l, i = i, way = way, t0 = Time.time - Random.value * .4f, pace = Random.Range(1.7f, 3.1f), high = Random.Range(.8f, 2.4f), wide = Random.Range(-2.6f, 2.6f) });
        }
        struct Back { internal Grain g; internal float at; } readonly List<Back> back = new List<Back>();
        void Homeward()
        {
            if (mode != Mode.Whole) { foreach (var b in back) if (b.g.back == this) b.g.back = null; back.Clear(); return; }
            for (int i = back.Count - 1; i >= 0; i--)
            {
                var b = back[i]; if (Time.time < b.at) continue; back[i] = back[back.Count - 1]; back.RemoveAt(back.Count - 1); var g = b.g; if (!g.live || g.back != this) continue; g.back = null;
                if (g.st != GrainState.Loose || g.river != null || g.wet > 0 || g.soaked) continue; g.owner = this; g.eat = Torso.transform; World.Fly(g);
            }
        }
        void Smash()
        {
            splat = false; if (mode != Mode.Whole) return; Vector2 n = splatN, along = new Vector2(-n.y, n.x); float into = Mathf.Max(0f, -Vector2.Dot(splatV, n)), side1 = Vector2.Dot(splatV, along); calm = 0;
            foreach (var l in limbs) l.rb.velocity = along * (side1 * .45f + Random.Range(-1f, 1f) * Mathf.Min(4.5f, into * .24f)) + n * Random.Range(.2f, Mathf.Min(2.6f, into * .12f));
            loose1 = Mathf.Min(3.2f, .7f + into * .12f); Collapse(Vector2.zero, false); loose1 = .7f; going = Vector2.zero;
            if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(Mathf.Min(3f, into * .1f), heap);
        }
        float loose1 = .7f;

        void Steady()
        {
            if (loosen) { loosen = false; foreach (var l in limbs) LetGo(l); }
            if (calm > 0 && wasV.Count == limbs.Count)
            {
                calm--;
                for (int i = 0; i < limbs.Count; i++) { var r = limbs[i].rb; if (!r.simulated || r.bodyType != RigidbodyType2D.Dynamic) continue; r.velocity = Vector2.Lerp(wasV[i], r.velocity, .15f); r.angularVelocity = wasW[i] + (r.angularVelocity - wasW[i]) * .15f; }
            }
        }
        void Remember()
        {
            wasV.Clear(); wasW.Clear(); Vector2 sum = Vector2.zero; float m = 0f; foreach (var l in limbs) { wasV.Add(l.rb.velocity); wasW.Add(l.rb.angularVelocity); if (!l.gone && l.rb.simulated) { sum += l.rb.velocity * l.rb.mass; m += l.rb.mass; } }
            Vector2 v = m > 0f ? sum / m : Vector2.zero; if (v.sqrMagnitude >= going.sqrMagnitude || Time.time - goingAt > .1f) { going = v; goingAt = Time.time; }
        }


        internal void Build(int k)
        { if (Locked) { Say(Why); return; }
            shapeSel = k; fellAt = Time.time; buildTill = Time.time + 1.2f;
            if (mode == Mode.Shape) Unshape();
            if (mode == Mode.Whole) Collapse(Vector2.zero, true);
            if (mode != Mode.Heap) return;
            stay = true; StartCoroutine(BuildSoon(k));
        }

        System.Collections.IEnumerator BuildSoon(int k)
        {
            yield return new WaitForSeconds(1f);
            if (mode != Mode.Heap || k != shapeSel) yield break; EndMelt(); buildTill = -9f; poor = false; stay = true;
            if (!Floor(heap, out ground)) { Say("He needs a floor to build on"); yield break; }
            Mine(); float reach = PileReach, have = Mathf.Min(InReach(reach), Mathf.Max(Normal, mine)), big = Mathf.Clamp(Mathf.Sqrt(have / Normal), .5f, BigForm); if (have < 330f) { Say("Not enough sand near him for that"); yield break; }
            { int n = Physics2D.RaycastNonAlloc(ground + Vector2.up * .3f, Vector2.up, ray, 20f, SandWorld.SolidMask); float room = 99f; for (int i = 0; i < n; i++) { var c = ray[i].collider; var r = ray[i].rigidbody; if (c.isTrigger || ray[i].distance <= .4f || SandWorld.Surface(c) || Mine(c) || r != null && r.bodyType != RigidbodyType2D.Static) continue; room = Mathf.Min(room, ray[i].distance + .1f); } float tall = Shapes[k].Length * ModAPI.PixelSize; if (tall * big > room && room > tall) big = room / tall; }
            form = big;
            Off(1150f * big * big * 1.12f - Mathf.Max(0f, reserve - 40f), reach + 1.5f); shape = SandShape.Make(this, Shapes[k], ground, Forms[k], big, takes);
            plan = new Plan(); var gr = shape.grid;
            for (int i = 0; i < gr.solid.Length; i++) if (gr.solid[i]) plan.Add(gr, i, i / gr.w + Random.value * 3f);
            plan.Sort(); quota = 0f; mode = Mode.Shape; t = 0f;
        }
        readonly HashSet<Grain> takes = new HashSet<Grain>();
        float form = 1f;
        void Off(float need, float reach) { takes.Clear(); sandQ.Clear(); float n = 0f; if (need <= 0f) return; foreach (var g in World.Highest(heap, reach)) { if (n > need) break; sandQ.Enqueue(g); takes.Add(g); n += g.amt; } }

        void Mend(float dt)
        {
            if (shape == null || Time.time - shape.hitAt < 1.1f) { if (grow != null) { grow.dead = true; grow = null; if (shape != null) shape.growing = false; } return; }
            if (grow != null)
            {
                Feed(grow, 260f * Mathf.Max(1f, form * form * .4f), dt);
                if ((grow.Done || Dry) && grow.flying <= 0) { grow = null; shape.growing = false; shape.grid.changed = true; mendAt = Time.time + 1f; }
                return;
            }
            if ((tick & 15) != 0 || Time.time < mendAt || shape.grid.count >= shape.grid.total) return;
            heap = (Vector2)shape.transform.position - new Vector2(0f, shape.grid.h * .4f / shape.grid.ppu); var g = shape.grid; reserve += g.owed; g.owed = 0f; var p = new Plan(); float hole = 0f;
            for (int i = 0; i < g.solid.Length; i++) if (g.solid[i] && !g.have[i]) { p.Add(g, i, i / g.w + Random.value * 2f); hole += g.World(i).x; }
            if (p.slots.Count == 0) return; p.Sort();
            hole /= p.slots.Count; float need1 = p.slots.Count * g.cost * 1.05f, got = 0f; sandQ.Clear(); var under = new Vector2(hole, heap.y + .4f); var L = World.Near(under, PileReach + g.w * .5f / g.ppu); World.Layers(L, under, 0f); foreach (var q in L) { if (got > need1) break; sandQ.Enqueue(q); got += q.amt; }
            crumbs = Mathf.Max(0f, crumbs); if (p.slots.Count < g.total * .06f) crumbs = Mathf.Max(crumbs, need1); if (Dry) { mendAt = Time.time + 1f; return; }
            quota = 0f; grow = p; shape.growing = true;
        }
        float mendAt;


        internal System.Collections.IEnumerator UseHand(SiltLimb l)
        {
            bool held = l.limb.GripBehaviour.isHolding; yield return null;
            if (held || l.limb.GripBehaviour.isHolding || l.gone) yield break;
            UseSlot(l.Slot, l, -l.transform.up);
        }

        internal static Vector2 Palm(SiltLimb l) { return l.transform.TransformPoint(new Vector2(0f, (.5f - l.grid.pivot.y) / l.grid.ppu)); }

        Vector2 blastDir;
        void Attack(SiltLimb l, Vector2 dir)
        {
            foreach (var f in fists) if (f != null && f.arm == l) { f.Punch(dir); return; }
            blastArm = l; blastDir = dir; blastT = .55f; blastFrom = Global.main != null ? (Vector2)Global.main.MousePosition : Vector2.zero; led = false;
        }
        Vector2 blastFrom; bool led;
        internal void Blasting(Vector2 m)
        {
            if (blastArm == null || blastArm.gone || mode != Mode.Whole || reserve < 1f && blastT <= 0f) return; blastT = Mathf.Max(blastT, .12f); soakAfter = Time.time + 1.5f; if (!led && (m - blastFrom).sqrMagnitude > .09f) led = true;
            if (!led) return; Vector2 d = m - Palm(blastArm); if (d.sqrMagnitude < .09f) return; blastDir = Vector2.Lerp(blastDir, d.normalized, .22f).normalized;
        }

        void Blast(float dt)
        {
            if (blastT <= 0f) return;
            blastT -= dt;
            if (blastArm == null || blastArm.gone || mode != Mode.Whole) { blastT = 0f; return; }
            Vector2 p = Palm(blastArm), side1 = new Vector2(-blastDir.y, blastDir.x);
            if (reserve < 6f) { gave = Time.time + 1.5f; Give(blastArm.Slot, 10f); }
            for (int i = 0; i < 4; i++)
            {
                if (reserve < 1f) { Say("Out of spare sand"); blastT = 0f; return; }
                reserve -= 1f;
                World.Spawn(p + blastDir * (.05f + Random.value * .3f) + side1 * Random.Range(-.03f, .03f), blastDir * Random.Range(15f, 24f) + side1 * Random.Range(-1.6f, 1.6f), 1f, SandGrid.Tone(Random.Range(3, 12)), this);
            }
            blastArm.rb.AddForce(-blastDir * blastArm.rb.mass * 6f);
            int n = Physics2D.CircleCastNonAlloc(p, .1f, blastDir, ray, 5.5f, SandWorld.SolidMask);
            RaycastHit2D hit = default(RaycastHit2D); float best = float.MaxValue;
            for (int i = 0; i < n; i++) { var h = ray[i]; if (h.collider.isTrigger || h.distance >= best || Mine(h.collider)) continue; best = h.distance; hit = h; }
            if (hit.rigidbody == null) return;
            float push = 1f - best / 7f;
            hit.rigidbody.AddForceAtPosition(blastDir * push * Mathf.Min(hit.rigidbody.mass * 1.1f, 1.6f), hit.point, ForceMode2D.Impulse);
            var limb = hit.collider.GetComponent<LimbBehaviour>();
            if (limb == null) return;
            limb.SkinMaterialHandler.AddDamagePoint(DamageType.Blunt, hit.point + Random.insideUnitCircle * .06f, 9f);
            limb.Damage(limb.InitialHealth * .006f);
            if ((tick & 7) == 0) limb.CirculationBehaviour.Cut(hit.point, -blastDir);
        }

        internal bool Mine(Collider2D c)
        {
            if (c == null) return false;
            var l = c.GetComponent<SiltLimb>(); if (l != null) return l.body == this;
            var f = c.GetComponent<SiltFist>(); if (f != null) return f.body == this;
            if (beast != null && c.gameObject == beast.gameObject || handle != null && c.gameObject == handle.gameObject) return true;
            return false;
        }


        bool rivering, swimming, under, pouring; float mine = 1000f, taken, soakAfter; internal int move;
        readonly List<Vector2> path = new List<Vector2>(); float sx, sy, sv, tossed;
        internal bool Moving { get { return rivering || swimming || carrying || beast != null || finisher != null && finisher.AsSand; } }

        void Unshape() { mine = Has(); if (plan != null) { plan.dead = true; plan = null; } if (grow != null) { grow.dead = true; grow = null; } if (shape != null) shape.Crumble(); mode = Mode.Heap; }

        bool Flowing()
        {
            if (Locked) { Say(Why); return false; } if (mode == Mode.Whole) { Collapse(Vector2.zero, true); return false; }
            if (mode == Mode.Shape) Unshape(); if (carrying) carrying = false;
            return mode == Mode.Heap;
        }

        void Claim()
        {
            EndMelt(); Mine(); float n = 0f, cap = Mathf.Max(200f, mine - reserve);
            foreach (var g in World.live) if (g.river == this) g.river = null;
            foreach (var g in World.Near(heap, PileReach)) { if (n >= cap) break; if (g.river != null) continue; g.river = g.from = this; n += g.amt; }
        }

        bool carrying, poor; internal bool Carried { get { return carrying; } }
        internal void Carry(Vector2 at, float dt)
        {
            if (mode != Mode.Heap || rivering || swimming || beast != null || finisher != null || mind != null && (mind.jar != null || mind.dead)) return; if (!carrying) { heap = Lying(at); if (pull) Claim(); carrying = true; } stay = true;
            if (!pull) { Vector2 d = at - heap; int n = Mathf.Clamp(Mathf.CeilToInt(d.magnitude / .05f), 1, 80); bool was = Stone(heap); for (int i = 0; i < n; i++) { Vector2 p = heap + d / n; if (!was && Stone(p)) { Vector2 q = new Vector2(heap.x + d.x / n, heap.y); if (Stone(q)) q = new Vector2(heap.x, heap.y + d.y / n); if (Stone(q)) break; p = q; } heap = p; } return; }
            heap = at; if (tick % 10 == 0) More(); Lump(at, .1f);
        }
        internal bool pull;
        internal void Magnet()
        {
            pull = !pull; SandWord.Say(pull ? "Magnet on" : "Magnet off", mode == Mode.Whole ? Torso.transform : handle != null ? handle.transform : Torso.transform, limbs[0].skin, .25f);
            if (mode != Mode.Heap) return; if (pull) { if (carrying) Claim(); Fx.Ring(heap, .9f, new Color(1f, .7f, .3f, .7f), .4f, true); } else { foreach (var g in World.live) if (g.river == this) { g.river = null; g.v = Random.insideUnitCircle * .5f; } Fx.Ring(heap, .7f, new Color(1f, .7f, .3f, .5f), .35f); }
        }
        void More() { float n = 0f, cap = Mathf.Max(200f, mine - reserve); foreach (var g in World.live) if (g.river == this) n += g.amt; if (n >= cap) return; foreach (var g in World.Near(heap, 1.1f)) { if (n >= cap) break; if (g.river != null) continue; g.river = g.from = this; n += g.amt; } }
        Vector2 Lying(Vector2 at) { return (at - heap).sqrMagnitude > 9f ? at : heap; }
        void Lump(Vector2 at, float swirl)
        {
            int n = 0; foreach (var g in World.live) if (g.river == this) n++; float R = Mathf.Clamp(Mathf.Sqrt(n) * .021f, .1f, .5f);
            foreach (var g in World.live)
            {
                if (g.river != this) continue; if (g.st != GrainState.Loose) { g.river = null; continue; }
                float a = (g.k & 63) * .0997f + tick * swirl * .3f, r = Mathf.Sqrt(((g.k >> 4) & 63) / 63f) * R; Vector2 to = at + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .8f) - g.p; float far = to.magnitude;
                World.Wake(g); g.v = Vector2.Lerp(g.v, to / Mathf.Max(.01f, far) * Mathf.Min(16f, far * 14f) + Random.insideUnitCircle * .3f, .4f); g.v.y -= Physics2D.gravity.y * dtFix * .95f;
            }
        }
        static float dtFix { get { return Time.fixedDeltaTime; } }
        internal void Drop(Vector2 v) { if (!carrying) return; carrying = false; if (v.sqrMagnitude > 100f) v = v.normalized * 10f; coreV = v; foreach (var g in World.live) if (g.river == this) { g.river = null; g.v = v + Random.insideUnitCircle * .4f; } t = 0f; }

        SiltHandle handle;
        void Handle()
        {
            bool want = mode == Mode.Heap && (mind == null || !mind.dead) && melt.Count == 0 && beast == null && finisher == null;
            if (want && handle == null) handle = SiltHandle.Make(this); else if (!want && handle != null) { if (carrying) Drop(Vector2.zero); handle.Away(); handle = null; }
            if (poor && !Locked && Time.time >= buildTill && mode == Mode.Heap && !Moving && tick % 40 == 0) { float need = 0f; foreach (var l in limbs) need += l.grid.total;
                 if (InReach(PileReach) >= need * .625f) { poor = false; stay = false; t = 9f; } }
        }


        internal Beast beast; float shyAt = -9f;
        internal void Morph(int k, Vector2 m, float dt)
        {
            move = 3 + k; if (!Flowing()) return; stay = true;
            if (beast == null)
            {
                Claim(); float n = reserve; foreach (var g in World.live) if (g.river == this) n += g.amt;
                if (n < 520f) { Unclaim(); if (Time.time - shyAt > 2f) { shyAt = Time.time; Say("Not enough sand left in him for that"); } return; }
                taken = 0f; beast = Beast.Make(this, k, heap, Mathf.Clamp(Mathf.Sqrt(n / Normal), .6f, BigBeast));
            }
            beast.aim = m; taken += World.TakeIn(this, Mathf.RoundToInt(18f * Mathf.Max(1f, beast.big))); Lump(beast.Middle, .4f); heap = beast.Middle;
            int left = 0; foreach (var g in World.live) if (g.river == this) left++; beast.grown = left == 0 ? 1f : Mathf.Clamp01(.25f + reserve / (1300f * beast.big * beast.big));
        }
        internal void EndMorph() { if (beast == null) return; beast.End(); beast = null; Unclaim(); if (mode == Mode.Heap) { stay = false; t = .7f; } }


        internal Finisher finisher;
        internal void Finish(PersonBehaviour who, int k)
        { if (Locked) { Say(Why); return; }
            if (finisher != null || who == null) return; if (mode == Mode.Shape) Unshape(); if (mode != Mode.Whole && mode != Mode.Heap) { Say("Wait until he is up"); return; }
            if (Vector2.Distance(who.Limbs[0].transform.position, Centre) > 14f) { Say("Too far away"); return; } if (Has() < 520f) { Say("Not enough sand left in him for that"); return; }
            finisher = Finisher.Make(this, who, k); if (finisher == null) { Say("They need a floor under them"); return; } foreach (var f in fists) if (f != null) f.Crumble(true);
            if (finisher.AsSand) { if (mode == Mode.Whole) Collapse(Vector2.zero, true); stay = true; claimed = false; }
        }
        bool claimed;
        void Finishing()
        {
            if (finisher == null || !finisher.AsSand || mode != Mode.Heap) return; stay = true; if (!claimed) { if (melt.Count > 0 && t < .25f) return; Claim(); claimed = true; }
            if (finisher.Feeding || finisher.Pouring)
            {
                Vector2 to = finisher.Feeding ? finisher.Mouth : finisher.Neck; int n = 0;
                for (int k = World.live.Count - 1; k >= 0; k--)
                {
                    var g = World.live[k]; if (g.river != this) continue; Vector2 d = to - g.p; float far = d.magnitude; if (far < .16f && n < 14) { n++; reserve += g.amt; World.Gone1(k); continue; }
                    World.Wake(g); if ((g.k & 63) > t * 60f) continue; g.v = Vector2.Lerp(g.v, d / Mathf.Max(.01f, far) * Mathf.Min(9f, 3f + far * 4f) + Random.insideUnitCircle, .2f); g.v.y -= Physics2D.gravity.y * dtFix * .9f;
                }
                return;
            }
            World.TakeIn(this, 26);
        }
        internal void Finished(Vector2 at, float w, float h)
        {
            bool sand = finisher != null && finisher.AsSand; finisher = null; if (!sand) return; Unclaim(); heap = at; if (mode != Mode.Heap) return;
            int room = World.Room; for (int i = 0; i < room && reserve >= 4f; i++) { reserve -= 4f; World.Spawn(at + new Vector2(Random.Range(-w, w), Random.Range(0f, h)), Random.insideUnitCircle * 1.4f, 4f, SandGrid.Tone(Random.Range(3, 11)), this); } Spread(); stay = false; t = .4f;
        }


        internal float size = 1f; const float Biggest = 12f, BigForm = 12f, BigBeast = 12f, Normal = 1406f;
        float Cost { get { return size * size; } }
        internal void Resize(float k)
        {
            k = Mathf.Clamp(k, 1f, Biggest); if (Mathf.Abs(k - size) < .001f) return; float r = k / size, c0 = Cost; Vector2 f = Feet; if (mode == Mode.Whole) f.y -= .05f * size; size = k; float n = 0f; foreach (var l in limbs) l.Stiffen(false);
            if (Dragged) { var h = Global.main.ToolControllerBehaviour.CurrentTool.ActiveSingleSelected; f = h.transform.position; }
            foreach (var l in limbs)
            {
                n += l.grid.Full; l.grid.cost = Cost; Vector2 p = f + ((Vector2)l.transform.position - f) * r; l.transform.localScale = new Vector3(l.transform.localScale.x * r, l.transform.localScale.y * r, 1f); l.transform.position = new Vector3(p.x, p.y, l.transform.position.z); if (l.rb.simulated) l.rb.position = p;
            }
            reserve -= n * (Cost - c0); foreach (var l in limbs) if (l.weighed && l.rb.simulated && l.rb.inertia > 0f) { l.rb.inertia *= r * r; l.rb.centerOfMass *= r; }
            foreach (var l in limbs) { var j = l.limb.Joint; if (j == null) continue; j.autoConfigureConnectedAnchor = false; j.anchor = j.anchor; j.connectedAnchor = j.connectedAnchor; }
        }
        void Grow()
        {
            if (mode != Mode.Whole || tick % 3 != 0 || finisher != null || Time.time - hurtAt < .5f) return; float want = Mathf.Clamp(Mathf.Sqrt(Has() / Normal), 1f, Biggest), d = want - size; if (Mathf.Abs(d) < .012f && !(want == 1f && size > 1f)) return;
            if (d > 0f && reserve < 260f * Cost || d < 0f && Time.time < gulp + .5f) return; float q = Mathf.Min(.05f * size, Mathf.Max(.012f, Mathf.Abs(d) * .06f)); Resize(size + Mathf.Clamp(d, -q, q));
        }


        bool drawing, walling; int lifting; SandBlock under1, wall; internal SandStorm storm;
        SandTide tide;
        internal float TideX { get { return mode == Mode.Whole ? Torso.transform.position.x : heap.x; } }
        internal Vector2 TideAt { get { Vector2 p = mode == Mode.Whole ? new Vector2(TideX, Feet.y) : heap, f; return Floor(p + Vector2.up * .25f, out f) && p.y - f.y < 6f * size ? f : p; } }
        internal float TideTop { get { return mode == Mode.Whole ? Torso.transform.position.y + .12f * size : heap.y + .5f; } }
        internal Transform TideTo { get { return mode == Mode.Whole ? Torso.transform : handle != null ? handle.transform : null; } }
        internal bool TideOk { get { return drawing && (mode == Mode.Whole || mode == Mode.Heap) && TideTo != null; } }
        internal bool Own(Collider2D c) { return Mine(c); }
        float dryTill; bool fed;
        bool Call(bool near)
        {
            if (Time.time < dryTill) { dryTill = Mathf.Max(dryTill, Time.time + .5f); return false; } if (tide != null && tide.Spent) { fed = tide.Fed; dryTill = Time.time + 2f; return false; } if (tide != null && tide.near != near) return true; if (tide == null) tide = SandTide.Make(this, near); tide.Ask(); OpenArms(tide.e); return !tide.Spent;
        }
        void OpenArms(float e)
        {
            if (mode != Mode.Whole || Dragged) return; foreach (var l in limbs) { if (!l.arm || l.gone || !l.rb.simulated) continue; float s = l.gameObject.name.Contains("Front") ? 1f : -1f, d = Mathf.DeltaAngle(l.rb.rotation, s * (12f + 78f * e)); l.rb.angularVelocity = Mathf.Lerp(l.rb.angularVelocity, Mathf.Clamp(d * 5f, -260f, 260f), .3f * e); }
        }
        internal void Draw()
        {
            if (Locked) { Say(Why); return; } if (mode != Mode.Whole && mode != Mode.Heap) return; drawing = true; if (tick % 2 != 0) return; Vector2 c = mode == Mode.Whole ? Feet : heap;
            Transform to = mode == Mode.Whole ? Torso.transform : handle != null ? handle.transform : null; if (to == null) return; int n = 0;
            var L = World.Near(c, 4.5f, true); World.Layers(L, c, 0f); foreach (var g in L) { if (g.owner != null) continue; g.owner = this; g.eat = to; World.Fly(g); if (++n > 9) break; } if (n == 0 && tick % 50 == 0) Say("No loose sand near him");
        }
        const float Reach1 = 22f; List<Grain> far1; int farAt, farI;
        internal void DrawFar()
        {
            if (Locked) { Say(Why); return; } if (mode != Mode.Whole && mode != Mode.Heap) return; drawing = afar = true; if (Call(false) || fed || SandTide.OnlySeen) return; if (tick % 2 != 0) return; Vector2 c = mode == Mode.Whole ? Feet : heap; Transform to = mode == Mode.Whole ? Torso.transform : handle != null ? handle.transform : null; if (to == null) return;
            if (far1 == null || farI >= far1.Count || tick - farAt > 16) { if (far1 != null && far1.Count == 0 && tick - farAt < 10) return; far1 = World.Afar(c, Reach1); farAt = tick; farI = 0; }
            int n = 0; while (farI < far1.Count && n < 14) { var g = far1[farI++]; if (!g.live || !g.still || g.st != GrainState.Loose || g.owner != null || g.river != null) continue; g.owner = this; g.eat = to; World.Fly(g); g.far = true; g.v = new Vector2(Random.Range(-.6f, .6f), Random.Range(1.5f, 4f)); n++; }
            if (n > 0) SandHush.Flow(1f); else if (tick % 50 == 0) Say("There is no loose sand left anywhere round here");
        }
        bool afar;
        internal void EndDraw() { drawing = afar = fed = false; far1 = null; }
        bool shedding; const float Share = 400f;
        void LetGoSand() { if (shedding) { shedding = false; return; } if (mode == Mode.Shape) { Say("Not while he is a shape"); return; } if (mode == Mode.Whole ? Has() < Normal + 12f : reserve < Share + 4f && mine < Normal + 12f) { Say("He has nothing to spare"); return; } shedding = true; }
        void Shed()
        {
            if (!shedding) return; if (mode == Mode.Shape || mode == Mode.Swallow || finisher != null || beast != null) { shedding = false; return; } soakAfter = Time.time + 2f; drawing = false;
            if (mode != Mode.Whole) { mine = Mathf.Min(mine, Normal); for (int i = 0; i < 12 && reserve > Share; i++) { reserve -= 4f; World.Spawn(heap + new Vector2(Random.Range(-.4f, .4f), Random.Range(0f, .4f)), Random.insideUnitCircle * 1.2f, 4f, SandGrid.Tone(Random.Range(3, 11)), this); } if (reserve <= Share) shedding = false; return; }
            float over = Has() - Normal; if (over < 8f && size < 1.02f) { Resize(1f); shedding = false; return; }
            for (int i = 0; i < 9 && over > 4f && reserve > 30f; i++)
            {
                var l = limbs[Random.Range(0, limbs.Count)]; if (l.gone || l.grid.count == 0) continue; int c = Random.Range(0, l.grid.have.Length); if (!l.grid.have[c]) continue; Vector2 p = l.grid.World(c), o = p - (Vector2)l.transform.position; o.x += Random.Range(-.1f, .1f); reserve -= 4f; over -= 4f;
                World.Spawn(p + new Vector2(Mathf.Sign(o.x) * .07f * size, 0f), l.rb.velocity * .5f + new Vector2(Mathf.Sign(o.x) * Random.Range(.3f, 1.5f), Random.Range(-.6f, .5f)), 4f, SandGrid.Tone(Random.Range(3, 11)), this);
            }
        }
        float Soles { get { float foot = float.MaxValue; foreach (var l in limbs) if (l.leg && !l.gone) for (int i = 0; i < l.grid.w * 2 && i < l.grid.have.Length; i++) if (l.grid.have[i]) foot = Mathf.Min(foot, l.grid.World(i).y - ModAPI.PixelSize * .5f); return foot; } }
        internal void Lift(int way, float dt)
        {
            if (mode != Mode.Whole) return; Vector2 p = Feet; lifting = way; float mid = Torso.transform.position.x;
            if (under1 == null) foreach (var b in SandBlock.All) if (b != null && Mathf.Abs(b.foot.x - mid) < .5f && p.y > b.foot.y - .1f) under1 = b;
            if (way < 0) { if (under1 == null) { autoT = 0f; Say("He is not standing on raised sand"); return; } bool on = Mathf.Abs(mid - under1.foot.x) < .5f && Soles - under1.Top < .3f; if (!under1.Down(2.7f, dt)) { under1 = null; autoT = 0f; return; } if (!on) return; float fall = under1.Top + .005f - Soles; if (fall > -.003f || fall < -.4f) return; fall = Mathf.Max(fall, -.12f); foreach (var l in limbs) { l.rb.position += new Vector2(0f, fall); if (l.rb.velocity.y > 0f) l.rb.velocity = new Vector2(l.rb.velocity.x * .9f, 0f); } return; }
            if (under1 == null) { Vector2 at; if (!Floor(p, out at) || p.y - World.Over(p.x, at.y) > .5f * size + .2f) { autoT = 0f; Say("He has to be standing on something"); return; } under1 = SandBlock.Make(this, new Vector2(mid, at.y), 5); }
            float before = under1.Top; if (!under1.Up(3.4f, dt)) { autoT = 0f; Say("There is no more sand close by"); }
            float foot = float.MaxValue; foreach (var l in limbs) if (l.leg && !l.gone) for (int i = 0; i < l.grid.w * 2 && i < l.grid.have.Length; i++) if (l.grid.have[i]) foot = Mathf.Min(foot, l.grid.World(i).y - ModAPI.PixelSize * .5f);
            if (foot == float.MaxValue || Mathf.Abs(mid - under1.foot.x) > .5f) return; Riders(before, under1.Top - before); float up = under1.Top + .005f - foot; if (up <= 0f || up > 3f) return; up = Mathf.Min(up, .16f);
            foreach (var l in limbs) { l.rb.position += new Vector2(0f, up); if (l.rb.velocity.y < 0f) l.rb.velocity = new Vector2(l.rb.velocity.x * .9f, 0f); }
        }
        void Riders(float was, float by)
        {
            if (by <= 0f) return; var who = new List<PersonBehaviour>(); int n = Physics2D.OverlapAreaNonAlloc(new Vector2(under1.foot.x - .36f, was - .08f), new Vector2(under1.foot.x + .36f, was + .28f), near, SandWorld.SolidMask);
            for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (r == null || r.bodyType != RigidbodyType2D.Dynamic || near[i].isTrigger || r.constraints == RigidbodyConstraints2D.FreezeAll || Mine(near[i])) continue; var l = near[i].GetComponent<LimbBehaviour>(); if (l != null && l.Person != null) { if (!who.Contains(l.Person)) who.Add(l.Person); } else r.position += new Vector2(0f, by); }
            foreach (var w in who) foreach (var l in w.Limbs) if (l != null && l.PhysicalBehaviour.rigidbody.simulated) l.PhysicalBehaviour.rigidbody.position += new Vector2(0f, by);
        }
        float autoT; int autoWay;
        internal void EndLift(bool tap = false) { if (tap && under1 != null) { autoWay = lifting; autoT = autoWay > 0 ? .5f : 4f; return; } lifting = 0; under1 = null; autoT = 0f; }
        void Lifted(float dt) { if (autoT <= 0f) return; autoT -= dt; Lift(autoWay, dt); if (autoT <= 0f) { lifting = 0; under1 = null; } }
        internal void Raise(Vector2 m, int s, float dt)
        {
            if (mode != Mode.Whole) return; pourArm = s; walling = true;
            if (wall == null) { Vector2 at; if (Mathf.Abs(m.x - Centre.x) > 8f || !Floor(m, out at)) { Say("Too far away"); return; } if (Mathf.Abs(at.x - Centre.x) < .5f) at.x = Centre.x + (m.x < Centre.x ? -.7f : .7f); wall = SandBlock.Make(this, at, 4); }
            float was = wall.Top; if (!wall.Up(3.7f, dt)) { Say("There is no more sand close to it"); return; } if (wall.Top <= was) return;
            int n = Physics2D.OverlapCircleNonAlloc(new Vector2(wall.foot.x, wall.Top + .05f), .3f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (r != null && r.bodyType == RigidbodyType2D.Dynamic && !near[i].isTrigger && !Mine(near[i]) && r.velocity.y < 5.5f) r.velocity = new Vector2(r.velocity.x, 5.5f); }
        }
        internal void EndRaise() { walling = false; wall = null; }


        static EnergySwordBehaviour[] swords = new EnergySwordBehaviour[0]; static float swordsAt = -9f;
        void Scorch()
        {
            if (Time.time - swordsAt > 1f) { swordsAt = Time.time; swords = FindObjectsOfType<EnergySwordBehaviour>(); }
            foreach (var l in limbs)
            {
                if (l.gone || !l.rb.simulated || l.limb.Collider == null) { l.warm = 0f; continue; } var ph = l.limb.PhysicalBehaviour; var g = l.grid; var lb = l.Box;
                foreach (var s in swords) if (s != null && s.Activated && s.BladeCollider != null) Touch(l, lb, s.BladeCollider, .16f);
                if ((tick & 3) == 0)
                {
                    int n = Physics2D.OverlapAreaNonAlloc(lb.min, lb.max, near, SandWorld.SolidMask);
                    for (int i = 0; i < n; i++) { if (near[i].isTrigger || Mine(near[i])) continue; var o = near[i].GetComponent<PhysicalBehaviour>(); if (o != null && o.Temperature > 450f) Touch(l, lb, near[i], Mathf.Min(.5f, o.Temperature * .00025f)); }
                }
                float up = ph.Temperature - l.temp; if (up > 1.5f && Time.time - l.heatAt > .15f) l.warm += Mathf.Min(40f, up);
                if (l.warm > 26f) { l.warm = 0f; for (int k = 0; k < 24; k++) { int i = Random.Range(0, g.have.Length); if (!g.have[i] || g.glass[i]) continue; int x = i % g.w; if (x > 1 && x < g.w - 2 && g.have[i - 1] && g.have[i + 1] && k < 18) continue; g.Heat(g.World(i), 1.6f, .55f); break; } }
                l.Stiffen(l.Glassy); if (l.Glassy && l.parent != null && !l.parent.gone) l.rb.angularVelocity = Mathf.Lerp(l.rb.angularVelocity, l.parent.rb.angularVelocity, .8f);
            }
        }
        void Touch(SiltLimb l, Bounds lb, Collider2D c, float amt)
        {
            var b = c.bounds; if (b.min.x > lb.max.x || b.max.x < lb.min.x || b.min.y > lb.max.y || b.max.y < lb.min.y) return; var g = l.grid; bool any = false;
            for (int i = 0; i < g.have.Length; i++) { if (!g.have[i] || g.heat[i] > 1.1f) continue; if (c.OverlapPoint(g.World(i))) { g.Warm(i, amt * Random.Range(.5f, 1.4f)); any = true; } } if (any) l.heatAt = Time.time;
        }

        void Unclaim() { foreach (var g in World.live) if (g.river == this) g.river = null; }

        const float U = .0109f; Vector2 rv; float rt; int ra; float thin = 1f; bool sunk; internal bool Carries(Rigidbody2D r) { if (!rivering) return false; foreach (var q in load) if (q.parts.Contains(r)) return true; return false; }
        class Rider { internal PersonBehaviour who; internal Rigidbody2D mid; internal readonly List<Rigidbody2D> parts = new List<Rigidbody2D>(); internal readonly List<Collider2D> cols = new List<Collider2D>(); internal float at; }
        readonly List<Rider> load = new List<Rider>(); readonly List<Collider2D> cargo = new List<Collider2D>(); readonly Dictionary<PersonBehaviour, float> freed = new Dictionary<PersonBehaviour, float>();

        internal void EndRiver()
        {
            if (rivering) { bool deep = false; foreach (var q in load) { Vector2 fl; if (q.mid == null) continue; bool down = Floor(q.mid.position, out fl) && World.Over(fl.x, fl.y) > q.mid.position.y + .05f; deep |= down; foreach (var r in q.parts) if (r != null) r.velocity = down ? Vector2.zero : new Vector2(Mathf.Clamp(rv.x * .8f, -11f, 11f), Mathf.Clamp(rv.y * .8f, -10f, 10f) + 1f); if (q.who != null) freed[q.who] = Time.time + .7f; } if (deep) Say("He leaves them down there"); }
            if (sunk && path.Count > 0) { Vector2 f2; if (Floor(path[0], out f2)) heap = new Vector2(path[0].x, World.Over(f2.x, f2.y) + .05f); } rivering = false; sunk = false; path.Clear(); load.Clear(); cargo.Clear(); Unclaim();
        }
        static bool Stone(Vector2 p)
        {
            int n = Physics2D.OverlapCircleNonAlloc(p, .04f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (!near[i].isTrigger && !SandWorld.Surface(near[i]) && (r == null || r.bodyType == RigidbodyType2D.Static || r.constraints == RigidbodyConstraints2D.FreezeAll)) return true; } return false;
        }
        internal void River(Vector2 m, float dt)
        {
            move = 0; if (!Flowing()) return; stay = true;
            if (!rivering) { Claim(); rivering = true; sunk = false; rv = Vector2.zero; rt = 0f; ra = 0; path.Clear(); for (int i = 0; i < 60; i++) path.Add(heap + new Vector2((i & 1) * .004f, 0f)); freed.Clear(); }
            rt += dt * 60f; while (rt >= 1f) { rt -= 1f; ra++; Stream(m); }
            along.Clear(); along.Add(0f); for (int i = 1; i < path.Count; i++) along.Add(along[i - 1] + (path[i] - path[i - 1]).magnitude); float len = Mathf.Max(.05f, along[along.Count - 1]);
            Vector2 sum = Vector2.zero; int n = 0; foreach (var g in World.live) if (g.river == this) n++; cargo.Clear(); foreach (var q in load) foreach (var c in q.cols) if (c != null) cargo.Add(c); thin = Mathf.Clamp(Mathf.Sqrt(n / 900f), .45f, 1.1f);
            foreach (var g in World.live)
            {
                if (g.river != this) continue; if (g.st != GrainState.Loose) { g.river = null; continue; }
                int hs = unchecked((g.k + 11) * 374761393); hs = unchecked((hs ^ (hs >> 13)) * 1274126177); float f = (((g.k * 193) & 1023) + .5f) / 1024f, l = f * len, o = ((hs >> 9) & 255) / 127.5f - 1f; int i = Seat(l); Vector2 a = path[i], b = path[Mathf.Min(path.Count - 1, i + 1)], d = a - b; d = d.sqrMagnitude > 1e-7f ? d.normalized : Vector2.right; Vector2 up = new Vector2(-d.y, d.x);
                o = o * Mathf.Abs(o) * .6f + o * .4f; float lp = l / U, wide = (9f + 25f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Min(1f, f * 1.5f + .12f) * 1.57f)), .7f) * (1f - f * f * .8f)) * (1f + .24f * Mathf.Sin(lp * .05f - ra * .13f) + .12f * Mathf.Sin(lp * .13f + ra * .2f)) * U * thin;
                Vector2 to = Vector2.Lerp(a, b, i + 1 < along.Count ? (l - along[i]) / Mathf.Max(.0001f, along[i + 1] - along[i]) : 0f) + up * (o * wide) + d * ((((hs >> 19) & 31) - 15.5f) * .012f) - new Vector2(0f, f * f * .1f) - g.p;
                if (cargo.Count > 0 && (g.k & 3) == 0) { var c = cargo[(g.k >> 2) % cargo.Count]; if (c != null) { var b2 = c.bounds; float an = (g.k * 37 & 255) * .02464f, ri = .2f + ((g.k >> 3) & 15) * .07f; to = (Vector2)b2.center + new Vector2(Mathf.Cos(an) * (b2.extents.x + .05f), Mathf.Sin(an) * (b2.extents.y + .05f)) * ri - g.p; } }
                float far = to.magnitude; World.Wake(g); g.v = Vector2.Lerp(g.v, to / Mathf.Max(.01f, far) * Mathf.Min(15f, far * 11f) + Random.insideUnitCircle * .5f, .34f); g.v.y -= Physics2D.gravity.y * dt * .9f; sum += g.p; n++;
            }
            if (path.Count > 0) heap = path[Seat(Mathf.Min(len * .3f, .8f))]; Carrying();
        }
        readonly List<float> along = new List<float>();
        int Seat(float l) { int a = 0, b = along.Count - 1; while (b - a > 1) { int c = (a + b) >> 1; if (along[c] <= l) a = c; else b = c; } return a; }

        void Stream(Vector2 m)
        {
            Vector2 p = path[0], d = (m - p) / U; float n = Mathf.Max(1f, d.magnitude), v = Mathf.Min(18f, n * .11f), wv = Mathf.Sin(ra * .13f) * 1.6f; Vector2 u = d / n;
            var hv = rv / (U * 60f); hv += (u * v + new Vector2(u.y, -u.x) * wv - hv) * .12f; Vector2 q = p + hv * U, fl; bool found = Floor(q, out fl); float top = found ? World.Over(q.x, fl.y) : q.y - 99f, deep = top - fl.y; bool into = found && deep > .26f;
            if (found && !into && q.y < top + .15f) { q.y = top + .15f; hv.y = Mathf.Max(0f, hv.y); } else if (into && q.y < fl.y + .17f) { q.y = fl.y + .17f; hv.y = Mathf.Max(0f, hv.y); }
            if (!(into && q.y < top + .06f) && Stone(q)) { hv *= -.4f; q = p; }
            bool now = into && q.y < top - .04f; if (now != sunk) { sunk = now; if (found) { World.Splash(q.x, fl.y, .33f, 4f + hv.magnitude * .3f); if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(.45f, q); } }
            if (now) { World.Open(q.x, .5f); if (ra % 4 == 0) World.Bulge(q.x, fl.y, .3f, .8f + hv.magnitude * .05f, hv.x * .02f, .5f); }
            rv = hv * (U * 60f); path.Insert(0, q); float l = 0f; int k = 1; for (; k < path.Count && l < 270f * U * Mathf.Max(.6f, thin); k++) l += (path[k] - path[k - 1]).magnitude; if (path.Count > Mathf.Max(8, k + 2)) path.RemoveRange(Mathf.Max(8, k + 2), path.Count - Mathf.Max(8, k + 2)); if (path.Count > 500) path.RemoveRange(500, path.Count - 500);
            if (found && !into) for (int i = 5; i < path.Count; i++) if (path[i].y > top + .16f && Mathf.Abs(path[i].x - q.x) < 1.6f) path[i] = new Vector2(path[i].x, Mathf.Max(top + .16f, path[i].y - Mathf.Min(2.4f, i * .03f) * U));
        }

        void Carrying()
        {
            if (ra > 12 && rv.magnitude > 1.3f) for (int i = 0; i < path.Count; i += 6)
            {
                int c = Physics2D.OverlapCircleNonAlloc(path[i], .29f, near, SandWorld.SolidMask);
                for (int k = 0; k < c; k++)
                {
                    var r = near[k].attachedRigidbody; if (r == null || r.bodyType != RigidbodyType2D.Dynamic || r.constraints == RigidbodyConstraints2D.FreezeAll || near[k].isTrigger || r.mass < .02f || Mine(near[k]) || Carries(r) || load.Count >= 8) continue; var l = near[k].GetComponent<LimbBehaviour>(); var q = new Rider { at = Mathf.Max(.38f, along[Mathf.Min(i, along.Count - 1)]) };
                    if (l != null && l.Person != null)
                    {
                        float free; if (l.Person.GetComponent<SiltBody>() != null || freed.TryGetValue(l.Person, out free) && free > Time.time) continue; q.who = l.Person;
                        foreach (var o in l.Person.Limbs) if (o != null && o.Collider != null && o.PhysicalBehaviour.rigidbody.simulated && !o.PhysicalBehaviour.isDisintegrated && ((Vector2)o.transform.position - (Vector2)l.transform.position).sqrMagnitude < 4f) { q.parts.Add(o.PhysicalBehaviour.rigidbody); q.cols.Add(o.Collider); if (q.mid == null || o.gameObject.name.Contains("MiddleBody")) q.mid = o.PhysicalBehaviour.rigidbody; } if (q.mid == null) continue;
                    }
                    else { if (r.mass > 4f) { r.velocity = Vector2.Lerp(r.velocity, rv * .5f, .1f); continue; } q.mid = r; q.parts.Add(r); q.cols.Add(near[k]); }
                    load.Add(q);
                }
            }
            float len = along[along.Count - 1]; for (int z = load.Count - 1; z >= 0; z--)
            {
                var q = load[z]; q.parts.RemoveAll(r => r == null || !r.simulated); if (q.mid == null || !q.parts.Contains(q.mid) || q.who != null && Dragging(q.who)) { load.RemoveAt(z); continue; }
                int i = Seat(Mathf.Min(q.at, len)); Vector2 p = path[i], back = path[Mathf.Min(path.Count - 1, i + 2)], fl; bool on = Floor(p, out fl); if (on) p.y = Mathf.Max(p.y, fl.y + .28f); Vector2 e = p - q.mid.position; if (e.magnitude > 2.3f) { if (q.who != null) freed[q.who] = Time.time + .7f; load.RemoveAt(z); continue; }
                Vector2 go = Vector2.ClampMagnitude((p - back) * 15f + e * 12f, 13f); foreach (var r in q.parts) { r.velocity = Vector2.Lerp(r.velocity, go, .62f) - Physics2D.gravity * (r.gravityScale * dtFix * .9f); r.angularVelocity *= .8f; }
                if (sunk || p.y < q.mid.position.y) { if (on && World.Over(p.x, fl.y) > p.y - .3f && World.Bed(p.x, fl.y) > 3) World.Open(q.mid.position.x, .5f); }
                if (q.who != null && (tick + z * 5) % 14 == 0) { var l = q.who.Limbs[Random.Range(0, q.who.Limbs.Length)]; if (l != null) Beast.Ouch(l, 1.2f, (Vector2)l.transform.position + Random.insideUnitCircle * .08f, false); }
            }
        }
        static bool Dragging(PersonBehaviour w) { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; var h = c != null && c.CurrentTool != null ? c.CurrentTool.ActiveSingleSelected : null; var l = h != null && Input.GetMouseButton(0) ? h.GetComponent<LimbBehaviour>() : null; return l != null && l.Person == w; }


        internal void Swim(Vector2 m, float dt)
        {
            move = 1; if (!Flowing()) return; Vector2 at;
            if (!swimming) { Claim(); swimming = true; under = false; sx = heap.x; sv = 0f; taken = 0f; sy = Floor(heap, out at) ? at.y : heap.y; }
            stay = true;
            int bed = Mathf.Max(World.Bed(sx, sy), (World.Bed(sx - .12f, sy) + World.Bed(sx + .12f, sy)) / 2); bool deep = bed >= (under ? 2 : 4) && World.Bed(sx, sy) > 0;
            float most = deep ? 7.5f : 3.2f, off = m.x - sx;
            sv = Mathf.Clamp(sv * .94f + Mathf.Clamp(off * 1.1f, -.6f, .6f), -most, most); if (Mathf.Abs(off) < .15f) sv *= .7f;
            float nx = sx + sv * dt; Vector2 from = new Vector2(sx, sy + .3f);
            int hits = Physics2D.LinecastNonAlloc(from, new Vector2(nx + Mathf.Sign(sv) * .3f, sy + .3f), ray, SandWorld.SolidMask); bool wall = false;
            for (int i = 0; i < hits; i++) { var rb = ray[i].rigidbody; if (!ray[i].collider.isTrigger && !SandWorld.Surface(ray[i].collider) && ray[i].distance > 0f && Mathf.Abs(ray[i].normal.x) > .7f && (rb == null || rb.bodyType == RigidbodyType2D.Static)) wall = true; }
            if (wall) { sv = 0f; nx = sx; }
            sx = nx; if (Floor(new Vector2(sx, sy), out at)) sy += Mathf.Clamp(at.y - sy, -7f * dt, 7f * dt);
            if (deep != under) { under = deep; if (deep) { World.Bulge(sx, sy, .3f, 1.9f, sv * .3f, .45f); World.Swell(sx, .5f, .2f); } }
            if (under)
            {
                taken += World.TakeIn(this, 26); float top = sy + bed * SandWorld.S;
                heap = new Vector2(sx, top); float go = Mathf.Abs(sv); World.Swell(sx + sv * .02f, .42f + go * .035f, .09f + go * .024f + Mathf.Sin(tick * .35f) * .012f); if (go > 1.6f) World.Bulge(sx - Mathf.Sign(sv) * .12f, sy, .2f, .8f + go * .2f, -sv * .06f, .035f);
                if (Mathf.Abs(sv) > 3f) Toss(new Vector2(sx, top + .1f));
            }
            else
            {
                heap = new Vector2(sx, sy + .1f);
                for (int i = 0; i < 22 && taken >= 4f; i++) { taken -= 4f; reserve -= 4f; var g = World.Spawn(new Vector2(sx + Random.Range(-.2f, .2f), sy + .1f), new Vector2(sv * .6f, Random.Range(.5f, 2f)), 4f, SandGrid.Tone(Random.Range(3, 10)), this); if (g != null) g.river = this; }
            }
            foreach (var g in World.live)
            {
                if (g.river != this) continue; if (g.st != GrainState.Loose) { g.river = null; continue; }
                float a = (g.k & 127) / 63.5f - 1f, b = ((g.k >> 5) & 31) / 31f, lift = .26f * (1f - a * a) * (1f + .35f * Mathf.Sin(a * 5f + tick * .22f));
                Vector2 to = new Vector2(sx + a * .62f, sy + .03f + b * lift) - g.p; float far = to.magnitude;
                World.Wake(g); g.v = Vector2.Lerp(g.v, to / Mathf.Max(.01f, far) * Mathf.Min(9f, far * 10f) + new Vector2(sv, 0f) + Random.insideUnitCircle * .5f, .3f); g.v.y -= Physics2D.gravity.y * dt * .9f;
            }
        }

        void Toss(Vector2 p)
        {
            if (Time.time < tossed) return; int n = Physics2D.OverlapCircleNonAlloc(p, .34f, near, SandWorld.SolidMask);
            for (int i = 0; i < n; i++)
            {
                var r = near[i].attachedRigidbody; if (r == null || r.bodyType != RigidbodyType2D.Dynamic || near[i].isTrigger || Mine(near[i])) continue;
                var l = near[i].GetComponent<LimbBehaviour>(); Vector2 v = new Vector2(sv * .5f, 4.6f); tossed = Time.time + .5f;
                if (l != null && l.Person != null) { foreach (var o in l.Person.Limbs) if (o != null && o.PhysicalBehaviour.rigidbody.simulated) o.PhysicalBehaviour.rigidbody.velocity += v; }
                else r.velocity += v * Mathf.Min(1f, 3f / Mathf.Max(.1f, r.mass));
                World.Bulge(p.x, sy, .4f, 4f, sv * .4f, 1f); return;
            }
        }

        internal void EndSwim()
        {
            bool was = under; swimming = under = false; taken = 0f; Unclaim(); if (mode != Mode.Heap) return;
            stay = false; t = 1.2f; if (was) Leap();
        }

        void Leap()
        {
            float need = 0f; foreach (var l in limbs) need += l.grid.total * Cost; if (reserve < need * .8f) return;
            Place(); foreach (var l in limbs) { var g = l.grid; for (int i = 0; i < g.solid.Length && reserve >= Cost; i++) if (g.solid[i] && !g.have[i]) { g.Set(i, true); reserve -= Cost; } }
            float go = sv * .65f; World.Bulge(sx, sy, .5f, 4.4f, go * .5f, .55f); World.Swell(sx, .8f, .24f); for (int i = 0; i < 70 && reserve > 40f; i++) { reserve -= 1f; World.Spawn(new Vector2(sx + Random.Range(-.3f, .3f), heap.y + Random.Range(0f, .2f)), new Vector2(go * .6f + Random.Range(-1.6f, 1.6f), Random.Range(1f, 5f)), 1f, SandGrid.Tone(Random.Range(4, 11)), null); } Stand(); if (mode != Mode.Whole) return;
            foreach (var l in limbs) l.rb.velocity = new Vector2(go, 5.6f); wasV.Clear(); wasW.Clear();
        }


        bool Quick()
        {
            if (World.quickBy != null) { World.quickBy = null; Say("The sand sets again"); return false; }
            Vector2 at, m = Global.main != null ? (Vector2)Global.main.MousePosition : Centre; if (Mathf.Abs(m.x - Centre.x) > 9f || Mathf.Abs(m.x - Centre.x) < .76f) m = Centre;
            if (!Floor(new Vector2(m.x, Feet.y), out at)) at = Feet;
            for (float q = 0f; q < 1.6f; q += .06f) for (int z = -1; z < 2; z += 2)
                    if (World.Bed(at.x + q * z, at.y) >= 2) { World.Soften(this, at.x + q * z, at.y); return true; }
            Say("It has to be sand. Point at some, or pour some out first"); return false;
        }

        internal void Quicken(Vector2 m, float dt) { if (World.quickBy == this) World.Widen(Mathf.Clamp(m.x, Centre.x - 9f, Centre.x + 9f), dt); }


        internal void Pouring(Vector2 m, int s)
        {
            var h = Hand(s); if (mode != Mode.Whole || h == null || h.gone) { pouring = false; return; }
            pouring = true; pourArm = s; soakAfter = Time.time + 8f; gave = Time.time + 1.5f; if (reserve < 12f) Give(s, 14f); if (reserve < 6f) { pouring = false; Say("That is all he can give. Let him soak some up first"); return; }
            Vector2 p = Palm(h), d = m - p; float T = Mathf.Clamp(d.magnitude / 7f, .22f, .9f); if (d.magnitude > 7f) d = d.normalized * 7f;
            Vector2 v = new Vector2(d.x / T, d.y / T - .5f * Physics2D.gravity.y * T);
            for (int k = 0; k < 4 && reserve >= 1f; k++) { reserve -= 1f; World.Spawn(p + Random.insideUnitCircle * .05f, v + Random.insideUnitCircle * .45f, 1f, SandGrid.Tone(Random.Range(3, 11)), this); }
        }
        float gave;
        void Give(int s, float want)
        {
            for (int turn = 0; turn < 4 && want > 0f; turn++) foreach (var l in limbs)
            {
                if (want <= 0f) break; if (l.gone || l.leg || l.arm && Side(l) == s || turn == 0 && !l.head || turn == 1 && !l.gameObject.name.Contains("LowerArm") || turn == 2 && !l.arm) continue; var g = l.grid; float keep = turn < 3 ? 0f : .45f; if (g.count <= g.total * keep) continue; int tries = 60;
                if (keep == 0f) for (int k = 0; k < g.have.Length && want > 0f; k++) { int i = l.head ? g.have.Length - 1 - k : k; if (!g.have[i] || g.glass[i] || Random.value < .25f) continue; g.Set(i, false); reserve += g.cost; want -= g.cost; } else
                while (want > 0f && tries-- > 0 && g.count > g.total * keep) { int i = Random.Range(0, g.have.Length), up = i + g.w; if (!g.have[i] || g.glass[i] || up < g.have.Length && g.have[up] && Random.value < .85f) continue; g.Set(i, false); reserve += g.cost; want -= g.cost; }
                l.hurt = true; dirtyLimbs = true; if (keep == 0f && g.count < g.total * .1f) { reserve += g.count * g.cost; want -= g.count * g.cost; for (int i = 0; i < g.have.Length; i++) if (g.have[i]) g.Set(i, false); Lose(l, Vector2.zero); }
            }
        }
        static int Side(SiltLimb l) { return l.gameObject.name.Contains("Front") ? 1 : 2; }
        int pourArm; internal void EndPour() { pouring = false; }


        internal void Swallow(Vector2 m)
        {
            if (mode == Mode.Shape) { if (plan != null) { plan.dead = true; plan = null; } if (shape != null) shape.Crumble(); mode = Mode.Heap; }
            if (mode != Mode.Whole && mode != Mode.Heap) { Say("Wait until he is up"); return; }
            PersonBehaviour who = null; float bd = 1.6f;
            foreach (var h in Physics2D.OverlapCircleAll(m, 1.6f, SandWorld.SolidMask))
            {
                var l = h.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null || l.Person.GetComponent<SiltBody>() != null || l.PhysicalBehaviour.isDisintegrated) continue;
                float d = Vector2.Distance(h.transform.position, m); if (d < bd) { bd = d; who = l.Person; }
            }
            if (who == null) { Say("Point at somebody first"); return; }
            if (Vector2.Distance(who.Limbs[0].transform.position, Centre) > 14f) { Say("Too far away"); return; }
            if (mode == Mode.Whole) Collapse(Vector2.zero, true);
            EndMelt(); prey = who; coats.Clear(); crushed = 0; plan = new Plan(); float need = 0f;
            foreach (var l in who.Limbs)
            {
                if (l == null || l.PhysicalBehaviour.isDisintegrated || l.SkinMaterialHandler.renderer.sprite == null) continue;
                var c = Coat.Make(l); coats.Add(c); need += c.grid.total * c.grid.cost;
                for (int i = 0; i < c.grid.solid.Length; i++) if (c.grid.solid[i]) plan.Add(c.grid, i, c.grid.World(i).y + Random.value * .12f);
            }
            if (InReach(PileReach) < need * .6f) { DropCoats(false); mode = Mode.Heap; stay = false; t = 1f; Say("Not enough sand to cover them"); return; }
            plan.Sort(); Gather(need * 1.05f, PileReach); quota = 0f; mode = Mode.Swallow; t = 0f;
        }

        void Swallowing(float dt)
        {
            if (prey == null) { DropCoats(false); mode = Mode.Heap; stay = false; t = 0f; return; }
            float full = 0f; int live = 0; Vector2 mid = Vector2.zero;
            foreach (var c in coats) if (c.limb != null) { live++; float k = c.grid.count / (float)Mathf.Max(1, c.grid.total); full += k; mid += (Vector2)c.limb.transform.position; var r = c.limb.PhysicalBehaviour.rigidbody; r.velocity *= 1f - .16f * k; r.angularVelocity *= 1f - .2f * k; }
            if (live == 0) { DropCoats(true); mode = Mode.Heap; stay = false; t = 0f; return; }
            full /= live; heap = mid / live;
            if (plan != null)
            {
                Feed(plan, 520f, dt); prey.AddPain(.3f);
                if ((plan.Done || Dry) && plan.flying <= 0 || t > 5f) { if (full < .45f) { DropCoats(false); mode = Mode.Heap; stay = false; t = 0f; return; } plan.dead = true; plan = null; t = 0f; }
                return;
            }
            prey.OxygenLevel = Mathf.Min(prey.OxygenLevel, .5f);
            foreach (var c in coats) if (c.limb != null) c.Squeeze(Mathf.Clamp01(t / 1.4f));
            if (t < 1.4f) return;
            if (crushed < coats.Count)
            {
                if (t < 1.4f + crushed * .11f) return;
                var c = coats[coats.Count - 1 - crushed]; crushed++;
                if (c.limb != null) { c.Bleed(); World.Stain((Vector2)c.limb.transform.position - new Vector2(0f, .1f), .75f, 1.1f); c.Burst(this); if (!c.limb.PhysicalBehaviour.isDisintegrated) c.limb.Crush(); }
                if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(.6f, heap);
                return;
            }
            DropCoats(true); World.Stain(heap, 1.5f, .8f); prey = null; mode = Mode.Heap; stay = false; t = 0f;
        }

        void DropCoats(bool bloody)
        {
            if (plan != null) { plan.dead = true; plan = null; }
            foreach (var c in coats) if (c != null) { if (bloody) c.Bleed(); c.Burst(this); Destroy(c.gameObject); }
            coats.Clear();
        }


        void FixedUpdate()
        {
            if (Clock.Halt) return;
            if (person == null) return;
            if (!measured) { Measure(); return; }
            tick++; float dt = Time.fixedDeltaTime; t += dt; if (Solid) Scorch(); Keep(); foreach (var l in limbs) l.temp = l.limb.PhysicalBehaviour.Temperature; Handle(); Lifted(dt); if (finisher != null) Finishing(); Grow();
            if (splat) Smash(); if (back.Count > 0) Homeward();
            if (mode == Mode.Whole || mode == Mode.Rising) { Steady(); Watch(dt); Jammed(); Plough(dt); } else if (passes.Count > 0) { foreach (var p in passes) Unlet(p); passes.Clear(); foreach (var l in limbs) l.grid.ShowAll(); }
            if (mode == Mode.Whole && grow == null && legs == null && tick % 12 == 0 && !dirtyLimbs) foreach (var l in limbs) if (!l.gone && l.parent != null && l.parent.gone) dirtyLimbs = true;
            if (mode == Mode.Whole) { var T1 = Torso; if (!T1.gone) { trunk = T1.transform.position; trunkAt = Time.time; } }
            if (mode == Mode.Whole && tick % 5 == 0) { bool any = false; foreach (var l in limbs) if (!l.gone) { any = true; break; } if (!any) Collapse(Vector2.zero, false); }
            if (dirtyLimbs) { dirtyLimbs = false; if (mode == Mode.Whole) { foreach (var l in limbs) l.Settle(); Sever(); } }
            if (mode == Mode.Whole || mode == Mode.Rising) foreach (var l in limbs) if (l.grid.changed && Time.time >= l.fitAt) l.Fit();
            switch (mode)
            {
                case Mode.Whole: stretch = 0f; if (mind != null) mind.Mend(dt); Wash(); Gulp(); Push(); Blast(dt); Shed(); if (mode == Mode.Whole) Regrow(dt); break;
                case Mode.Heap:
                    Melt(dt);
                    CoreMind.Listen(); Core(dt); if (mind != null && mind.dead) break; Shed();
                    if (!stay && Time.time >= buildTill && t > 1.6f && melt.Count == 0 && (laidDown && home1 || t > 5f && !(Thinker.on && scant)) && Thinker.MayRise) Rise();
                    break;
                case Mode.Rising: if (mind != null) mind.Mend(0f);
                    if ((tick & 7) == 0 && Drowned(heap)) { Collapse(Vector2.zero, false); break; }
                    Feed(plan, 640f * Mathf.Max(1f, size * size), dt); Sag(dt);
                    foreach (var l in limbs) if (!l.rb.simulated && l.Share > .5f) { Clear(l); l.rb.bodyType = RigidbodyType2D.Kinematic; l.rb.simulated = true; l.rb.velocity = Vector2.zero; l.rb.angularVelocity = 0f; }
                    if ((plan.Done || Dry) && plan.flying <= 0 || t > 7f && (plan.flying <= 0 || t > 10f)) Stand();
                    break;
                case Mode.Shape:
                    if (shape == null) { mode = Mode.Heap; stay = true; break; }
                    if (plan != null) { Feed(plan, 620f * Mathf.Clamp(form * form, 1f, 60f), dt); if ((plan.Done || Dry) && plan.flying <= 0 || t > 6f && plan.flying <= 0 || t > 12f) { plan = null; shape.Finish(); } }
                    else Mend(dt);
                    break;
                case Mode.Swallow: Swallowing(dt); break;
            }
            Remember();
        }


        Vector2 trunk; float trunkAt = -9f; internal Vector2 coreV; readonly float[] piles = new float[48]; bool laidDown, home1; float shortAt; bool scant; readonly float[] wide = new float[80], drowned1 = new float[80]; float enough = 600f, farX; internal float afloat;
        internal bool Cored { get { return mode == Mode.Heap && (mind == null || !mind.dead) && !swimming && !rivering && beast == null && finisher == null && (melt.Count == 0 || meltY < heap.y + .1f); } }
        internal bool Short { get { return scant; } }
        internal bool Pointed { get { return handle != null && Global.main != null && ((Vector2)Global.main.MousePosition - heap).sqrMagnitude < .3f; } }
        internal float Middle1 { get { return Torso.Share; } }
        internal Vector2 Inside { get { Vector2 p = Chest; float f = Front; return new Vector2(p.x, Mathf.Min(p.y, Mathf.Max(ground.y + .05f, f + .09f * size))); } }
        Vector2 Chest { get { foreach (var l in limbs) if (l.Slot == 3) return l.transform.position; return Torso.transform.position; } }
        float Front { get { if (plan == null || plan.slots.Count == 0) return 1e9f; return plan.slots[Mathf.Clamp(plan.next - plan.flying * 2, 0, plan.slots.Count - 1)].key; } }
        internal SiltLimb Rib { get { foreach (var l in limbs) if (l.Slot == 3) return l; return Torso; } }
        internal bool Clear1 { get { if (mode != Mode.Whole) return false; var l = Rib; if (l.gone || l.grid.glassN < 8) return false; int n = 0; Vector2 c = l.grid.ToCell(l.transform.position); for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++) if (l.grid.Pane((int)c.x + x, (int)c.y + y)) n++; return n > 7; } }
        internal Vector2 coreAt; internal bool Pushed { get { return mode == Mode.Rising && Front < Chest.y + .2f * size; } }
        void Crust(List<SandWorld.Speck> to)
        {
            if (!Pushed) return; float px = ModAPI.PixelSize * Mathf.Clamp(size, .8f, 1.5f), over = Mathf.Clamp01((Front - Chest.y + .12f * size) / (.26f * size)), roll = Time.time * 9f; int step = Mathf.FloorToInt(roll);
            for (int x = -4; x <= 4; x++)
            {
                float edge = -1.1f + Mathf.Sin(x * 1.9f + Time.time * 3.1f) * .9f + Mathf.Sin(x * 3.7f - Time.time * 4.3f) * .7f + over * 7f; for (int y = -4; y <= 4; y++)
                {
                    if (x * x + y * y > 17) continue; int z = unchecked((x * 73856093) ^ ((y - step) * 19349663)); z = (z ^ (z >> 11)) & 255; if (y > edge && z > 22 + over * 200f) continue; Vector2 p = coreAt + new Vector2(x, y) * px; if (!World.Under(p.x, p.y)) to.Add(new SandWorld.Speck { p = p, c = SandGrid.Tone(2 + z % 8) });
                }
            }
            for (int i = 0; i < 26; i++)
            {
                float h = (i * 193 % 97) / 97f, q = (i * 71 % 89) / 89f, u = Time.time * (.7f + h * .8f) + q; u -= Mathf.Floor(u); float a = (-90f + ((i & 1) == 0 ? 1f : -1f) * u * (90f + 70f * h)) * Mathf.Deg2Rad, r = (4.2f + 2.2f * q) * px; Vector2 p = coreAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!World.Under(p.x, p.y)) to.Add(new SandWorld.Speck { p = p, c = SandGrid.Tone(2 + (i * 5 + (int)(q * 7f)) % 8) });
            }
        }
        void Core(float dt)
        {
            if (Time.time > shortAt) { shortAt = Time.time + .5f; float need = 0f; foreach (var l in limbs) need += l.grid.total; enough = need * .62f; scant = InReach(PileReach) < need * .62f; }
            var mind1 = Thinker; if (mind1.Held(dt)) { laidDown = false; return; } if (Moving) { laidDown = false; return; } if (melt.Count > 0 && meltY > heap.y) return;
            bool wet = Under1(heap), swims = mind1.on && !mind1.Out; if (wet && swims) afloat = .3f; else afloat = Mathf.Max(0f, afloat - dt);
            bool lies = laidDown && !wet && !mind1.Leaping && Mathf.Abs(coreV.y) < .3f; if (lies) coreV.y = 0f; else coreV.y += Physics2D.gravity.y * dt * (!wet ? 1f : swims ? -.75f : .25f); if (wet) coreV = mind1.Leaping ? coreV * .99f : coreV * .95f; else coreV *= .995f; coreV = Vector2.ClampMagnitude(coreV, 16f);
            Rescue(dt);
            Vector2 go = coreV * dt; float len = go.magnitude; if (len > .0005f)
            {
                int n = Physics2D.RaycastNonAlloc(heap, go / len, ray, len + .07f, SandWorld.SolidMask), hit = -1; float best = 1e9f;
                for (int i = 0; i < n; i++) { var c = ray[i].collider; var r = ray[i].rigidbody; if (c.isTrigger || ray[i].distance <= 0f || ray[i].distance > len + .07f || ray[i].distance >= best || SandWorld.Surface(c) || Mine(c) || r != null && r.bodyType == RigidbodyType2D.Dynamic && r.constraints != RigidbodyConstraints2D.FreezeAll && !CoreMind.Firm(c)) continue; best = ray[i].distance; hit = i; }
                if (hit >= 0) { Vector2 q = ray[hit].normal; float into = Vector2.Dot(coreV, q); mind1.Thud(ray[hit].collider, ray[hit].point, into); if (into < 0f) coreV = (coreV - q * into) * .7f - q * into * .28f; float free1 = Mathf.Clamp(best - .07f, 0f, len); Vector2 rest1 = go * (1f - free1 / len); rest1 -= q * Mathf.Min(0f, Vector2.Dot(rest1, q)); heap += go / len * free1; if (rest1.sqrMagnitude > 1e-8f && !Stone(heap + rest1 + q * .05f)) heap += rest1; } else heap += go;
            }
            Vector2 f; laidDown = false; if (mind1.Ground(heap, out f)) { float rub = mind1.Charging ? .985f : .86f, top = Mathf.Max(f.y + .076f, World.Over(heap.x, f.y) - .03f); if (mind1.buried) top = Mathf.Lerp(f.y + .076f, top, .3f);
                if (lies && heap.y > top && heap.y < top + (mind1.buried ? 1.4f : .12f)) { laidDown = true; if (heap.y > top + .01f) heap.y = Mathf.MoveTowards(heap.y, top, Mathf.Max(1.2f, Mathf.Abs(coreV.x) * 1.5f) * dt); coreV.x *= rub; }
                else if (lies && heap.y > top - .01f && heap.y <= top) { laidDown = true; coreV.x *= rub; }
                else if (heap.y <= top + .02f) { if (coreV.y < -2.5f) World.Bulge(heap.x, f.y, .14f, 1.1f, coreV.x * .2f, .5f); heap.y = Mathf.MoveTowards(heap.y, top, heap.y < top - .3f ? 3f * dt : (mind1.Scared ? 2.6f : 1.6f) * dt); coreV = new Vector2(coreV.x * rub, Mathf.Max(0f, -coreV.y * .18f)); if (coreV.y < .5f) coreV.y = 0f; laidDown = true; } }
            if (!swims) afloat = 0f; bool sits = laidDown || afloat > 0f; if (sits) mind1.Drive(dt); if (home1 && (scant || poor) && laidDown && swims) stretch = Mathf.Min(6f, stretch + dt * 1.5f); else if (!home1 && laidDown && !scant) stretch = 0f; if (!sits || (tick & 3) != 0) return;
            System.Array.Clear(piles, 0, piles.Length); System.Array.Clear(wide, 0, wide.Length); System.Array.Clear(drowned1, 0, drowned1.Length); float w = 0f; Grain near1 = null; float d1 = 100f; foreach (var g in World.live) { if (g.st != GrainState.Loose || g.grit || g.glass || g.wet > 0) continue; float dx = Mathf.Abs(g.p.x - heap.x), dy = Mathf.Abs(g.p.y - heap.y); if (dx < 40f && dy < 8f)
                {
                    int bx = Mathf.Clamp((int)(g.p.x - heap.x + 40f), 0, 79);
                    if (g.soaked) { drowned1[bx] += g.amt; continue; } wide[bx] += g.amt;
                }
                if (dx < 6f && dy < 1.7f) { piles[Mathf.Clamp((int)((g.p.x - heap.x + 6f) * 4f), 0, 47)] += g.amt; w += g.amt; } else if (g.still && !g.soaked && dx * dx + dy * dy < d1) { d1 = dx * dx + dy * dy; near1 = g; } }
float at1 = heap.x, most1 = -1f; for (int i = 0; i < 48; i++) { float n = 0f; for (int q = Mathf.Max(0, i - 11); q <= Mathf.Min(47, i + 11); q++) { float z = 1f - Mathf.Abs(q - i) / 12f; n += piles[q] * z * Mathf.Sqrt(z); } float u = heap.x - 6f + (i + .5f) * .25f, k = n * (1f - .05f * Mathf.Abs(u - heap.x)); if (k > most1) { most1 = k; at1 = u; } }
            float want = w > 40f ? at1 : near1 != null ? near1.p.x : heap.x;
            if (w < enough) { float k1 = -1f, at2 = want; for (int i = 1; i < 79; i++) { float u = heap.x - 39.5f + i, n = Mathf.Min(enough, wide[i - 1] * .7f + wide[i] + wide[i + 1] * .7f), k = n / (Mathf.Abs(u - heap.x) + 4f) * (Mathf.Abs(u - farX) < 1.5f ? 1.35f : 1f); if (n > enough * .25f && k > k1) { k1 = k; at2 = u; } } if (k1 > 0f && Mathf.Abs(at2 - heap.x) > 3f) { want = at2; w = Mathf.Max(w, 41f); } farX = want; }
            bool shore = false; if (w < 40f && near1 == null) { float k1 = -1f; for (int i = 1; i < 79; i++) { float u = heap.x - 39.5f + i, n = Mathf.Min(enough, drowned1[i - 1] * .7f + drowned1[i] + drowned1[i + 1] * .7f), k = n / (Mathf.Abs(u - heap.x) + 4f) * (Mathf.Abs(u - farX) < 1.5f ? 1.35f : 1f); if (n > enough * .25f && k > k1) { k1 = k; want = u; shore = true; } } if (shore) { w = 41f; farX = want; } } float off = want - heap.x; home1 = Mathf.Abs(off) < .3f || shore && laidDown && !wet && mind1.Ashore; mind1.Wants(want, w);
            if (melt.Count == 0) foreach (var l in limbs) if (!l.rb.simulated && ((Vector2)l.transform.position - heap).sqrMagnitude > 4f) { l.transform.position = new Vector3(heap.x, heap.y, l.transform.position.z); l.rb.position = heap; }
        }

        Vector2 safe; bool hasSafe; float lostFor;
        void Rescue(float dt)
        {
            if ((tick & 1) != 0) return; Vector2 f; bool bad = float.IsNaN(heap.x) || float.IsNaN(heap.y) || Stone(heap) || !Floor(heap, out f); if (!bad) { lostFor = 0f; safe = heap; hasSafe = true; return; }
            lostFor += dt * 2f; if (lostFor < .1f) return; lostFor = 0f; coreV = Vector2.zero; if (float.IsNaN(heap.x) || float.IsNaN(heap.y)) heap = hasSafe ? safe : (Vector2)Root.transform.position;
            for (float y = .06f; y < 1.3f; y += .06f) { Vector2 p = heap + new Vector2(0f, y); if (!Stone(p) && Floor(p, out f)) { heap = p + new Vector2(0f, .05f); return; } }
            if (hasSafe && !Stone(safe) && Floor(safe, out f)) { heap = safe; return; }
            Grain g1 = null; float best = float.MaxValue; foreach (var g in World.live) { if (g.st != GrainState.Loose || !g.still || g.grit || g.glass || g.wet > 0) continue; float d = (g.p - heap).sqrMagnitude; if (d < best && !Stone(g.p + new Vector2(0f, .1f))) { best = d; g1 = g; } } if (g1 != null) heap = g1.p + new Vector2(0f, .12f);
        }

        void Keep()
        {
            person.Consciousness = 1f; person.ShockLevel = 0f; person.PainLevel = 0f; person.OxygenLevel = 1f; person.BrainDamaged = false; person.Braindead = false; person.SeizureTime = 0f;
            foreach (var l in limbs)
            {
                var b = l.limb; b.Health = b.InitialHealth; b.Numbness = 0f; b.LungsPunctured = false;
                var c = b.CirculationBehaviour; c.InternalBleedingIntensity = 0f; if (c.WasInitiallyPumping) c.IsPump = true;
                if (c.BleedingRate > 0f || c.BleedingPointCount > 0) c.HealBleeding();
                var ph = b.PhysicalBehaviour; if (ph.OnFire) ph.Extinguish(); if (ph.Temperature > 60f) ph.Temperature = 60f; ph.BurnProgress = 0f;
                b.SkinMaterialHandler.AcidProgress = 0f;
            }
        }

        internal static float Washing = 1f;
        static bool Under1(Vector2 p) { return WaterField.Under(p) || WaterBehaviour.IsPointUnderWater(p); }
        bool Wet(SiltLimb l) { if (Time.time - l.wetAt < .8f) return true; Vector2 p = l.transform.position; return Under1(p) || Under1(p - (Vector2)l.transform.up * .16f) || Under1(p + (Vector2)l.transform.up * .16f); }
        void Wash()
        {
            if (tick % 4 != 0 || Washing <= .01f) return;
            foreach (var l in limbs)
            {
                if (l.gone) continue; float want = 3f * Washing; int k = (int)want + (Random.value < want - (int)want ? 1 : 0); bool any = false;
                for (; k > 0; k--) { int i = Random.Range(0, l.grid.have.Length); if (!l.grid.have[i] || l.grid.glass[i] || !Under1(l.grid.World(i))) continue; l.grid.Eject(i, Random.insideUnitCircle * .4f, this, 0f); any = true; }
                if (!any) continue; soakAt = l.wetAt = Time.time; dirtyLimbs = true; l.hurt = true; if (mode != Mode.Whole) return;
            }
        }


        void OnDestroy()
        {
            if (!ReferenceEquals(World.quickBy, null) && World.quickBy == this) World.quickBy = null; SandWorld.Men.Remove(this); if (counter != null) Destroy(counter.gameObject);
            if (plan != null) plan.dead = true; if (grow != null) grow.dead = true; if (legs != null) legs.dead = true;
            foreach (var c in coats) if (c != null) Destroy(c.gameObject);
            foreach (var f in fists) if (f != null) Destroy(f.gameObject);
            if (shape != null) Destroy(shape.gameObject); if (handle != null) handle.Away(); if (beast != null) Destroy(beast.gameObject); if (storm != null) Destroy(storm.gameObject); if (finisher != null) Destroy(finisher.gameObject);
        }
    }

    public class Coat : MonoBehaviour
    {
        internal LimbBehaviour limb; internal SandGrid grid;
        internal static Coat Make(LimbBehaviour l)
        {
            var r = l.SkinMaterialHandler.renderer; var sp = r.sprite; float k = 1f; if (sp.rect.height > 60f) k = 34f / sp.rect.height;
            int w = Mathf.Max(3, Mathf.RoundToInt(sp.rect.width * k)) + 2, h = Mathf.Max(3, Mathf.RoundToInt(sp.rect.height * k)) + 2;
            var go = new GameObject("Sand coat", typeof(Optout)); go.transform.SetParent(l.transform, false); go.layer = l.gameObject.layer;
            var c = go.AddComponent<Coat>(); c.limb = l;
            var g = c.grid = new SandGrid(w, h, sp.pivot * k + Vector2.one, sp.pixelsPerUnit * k, go.transform); g.cost = .6f;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                    if (edge && Random.value < .4f) continue;
                    int m = Mathf.Min(x, w - 1 - x); g.Paint(x, y, (char)('a' + Mathf.Clamp(3 + m + Random.Range(-1, 3), 1, 11)));
                }
            g.sr = go.AddComponent<SpriteRenderer>(); g.sr.sprite = g.MakeSprite(); g.sr.sortingLayerID = r.sortingLayerID; g.sr.sortingOrder = r.sortingOrder + 1;
            return c;
        }
        internal void Squeeze(float k) { if (this == null) return; float s = 1f - .13f * k; transform.localScale = new Vector3(s, 1f - .05f * k, 1f); transform.localPosition = Random.insideUnitCircle * .008f * k; }
        internal void Bleed() { for (int i = 0; i < grid.col.Length; i++) if (grid.solid[i]) { var c = grid.col[i]; float k = Random.Range(.35f, .95f); grid.Tint(i, Color32.Lerp(c, new Color32((byte)(70 + c.r / 4), 8, 4, 255), k)); } }
        internal void Burst(SiltBody b) { if (grid.count > 0) grid.DropAll(Vector2.zero, 2.2f, b, .5f); }
        void LateUpdate() { grid.Flush(); }
        void OnDestroy() { if (grid != null) grid.Free(); }
    }

    public class SandShape : MonoBehaviour
    {
        internal SandGrid grid; internal SiltBody body; internal readonly List<BoxCollider2D> boxes = new List<BoxCollider2D>();
        PhysicalBehaviour ph; float boxAt; bool done, over; int most; internal float hitAt = -9f; internal bool growing;
        static readonly ContactPoint2D[] hits = new ContactPoint2D[12];

        float[] bed;
        internal static string[] Sized(string[] art, float k)
        {
            int h = Mathf.Max(8, Mathf.RoundToInt(art.Length * k)), w = Mathf.Max(6, Mathf.RoundToInt(art[0].Length * k)); if (h == art.Length && w == art[0].Length) return art; var o = new string[h]; var c = new char[w];
            for (int y = 0; y < h; y++) { string r = art[Mathf.Min(art.Length - 1, (int)((y + .5f) * art.Length / h))]; for (int x = 0; x < w; x++) c[x] = r[Mathf.Min(r.Length - 1, (int)((x + .5f) * r.Length / w))]; o[y] = new string(c); } return o;
        }
        static string[] Footed(string[] art, SandWorld w, ref Vector2 at, HashSet<Grain> taken, out float[] bed, float q1)
        {
            float Px = ModAPI.PixelSize * q1; int W = art[0].Length; var low = art[art.Length - 1]; bed = new float[W]; var flat = new List<float>(); float left = at.x - W * .5f * Px; bool sand = false;
            for (int x = 0; x < W; x += 2) { float u = left + (x + 1f) * Px, y = float.NaN; Vector2 f; if (SiltBody.Floor(new Vector2(u, at.y + .7f), out f) && f.y < at.y + 1.1f && f.y > at.y - 1.6f) { float s = w.Level(u, f.y, taken); if (s > .06f) sand = true; y = f.y + s; if (low[x] != '.') flat.Add(y); } bed[x] = y; if (x + 1 < W) bed[x + 1] = y; }
            if (flat.Count == 0) { bed = null; return art; } flat.Sort(); float foot = flat[(int)(flat.Count * (sand ? .55f : .7f))] - (sand ? .09f : 0f); at.y = foot; int most = 0; var deep = new int[W];
            for (int x = 0; x < W; x++) { if (low[x] == '.' || float.IsNaN(bed[x])) continue; float d = foot - bed[x]; if (d < Px * .7f) continue; deep[x] = Mathf.Min(44, Mathf.CeilToInt(d / Px) + (sand ? 3 : 1)); most = Mathf.Max(most, deep[x]); }
            if (most == 0) return art; at.y -= most * Px; var o = new string[art.Length + most]; art.CopyTo(o, 0); var c = new char[W]; for (int y = 0; y < most; y++) { for (int x = 0; x < W; x++) c[x] = y < deep[x] ? (char)('c' + (x * 7 + y * 5) % 5) : '.'; o[art.Length + y] = new string(c); } return o;
        }

        internal static SandShape Make(SiltBody b, string[] art, Vector2 at, string name, float k = 1f, HashSet<Grain> taken = null)
        {
            var go = new GameObject("Silt " + name, typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects");
            var s = go.AddComponent<SandShape>(); s.body = b;
            float q1 = Mathf.Max(1f, k / 3f); art = Sized(art, k / q1); float[] bed; int own = 0, tall = art.Length; foreach (var r1 in art) foreach (char q in r1) if (q != '.') own++; art = Footed(art, SandWorld.Get(), ref at, taken, out bed, q1); int foot = art.Length - tall; s.bed = bed; s.thorny = name == "Cactus" || name == "cactus";
            var g = s.grid = SandGrid.FromArt(art, go.transform, 1, q1); g.cost = Mathf.Min(.5f * q1 * q1, 1150f * k * k / Mathf.Max(1, own)); g.footing = foot; g.Root();
            go.transform.position = at + new Vector2(0f, g.h * .5f / g.ppu);
            g.sr = go.GetComponent<SpriteRenderer>(); g.sr.sprite = g.MakeSprite();
            var r = b.limbs[0].skin; g.sr.sortingLayerID = r.sortingLayerID; g.sr.sortingOrder = r.sortingOrder;
            var rb = go.AddComponent<Rigidbody2D>(); rb.useAutoMass = false; rb.mass = 60f; rb.gravityScale = 0f; rb.constraints = RigidbodyConstraints2D.FreezeAll;
            return s;
        }

        int soakT;
        internal void Finish()
        {
            most = Mathf.Max(1, grid.count); if (most < 40) { Crumble(); return; }
            grid.DropLoose(true, Vector2.zero, body); SandWorld.Get().Within(grid, body, bed); grid.Boxes(boxes, gameObject, 3, SandWorld.Get().mat);
            ph = gameObject.AddComponent<PhysicalBehaviour>(); ph.Properties = Quiet.Stone(); ph.SpawnSpawnParticles = false; ph.Deletable = true; ph.PlaySliderSound = false;
            gameObject.AddComponent<AudioSourceTimeScaleBehaviour>();
            ph.OverrideShotSounds = new AudioClip[0]; ph.OverrideImpactSounds = new AudioClip[0];
            body.Menu(ph); done = true; if (thorny) for (int i = 0; i < grid.solid.Length; i++) if (grid.solid[i] && i >= grid.w * 4 && i + grid.w < grid.solid.Length && !grid.solid[i - grid.w] && !grid.solid[i + grid.w]) thorns.Add(i);
        }
        bool thorny; readonly List<int> thorns = new List<int>(); readonly Dictionary<LimbBehaviour, float> pricked = new Dictionary<LimbBehaviour, float>();
        void Prick(Collision2D c, bool first)
        {
            if (!thorny || over || c.collider == null || thorns.Count == 0) return; var l = c.collider.GetComponent<LimbBehaviour>(); if (l == null || l.GetComponent<SiltLimb>() != null || l.PhysicalBehaviour.isDisintegrated) return; float next; if (pricked.TryGetValue(l, out next) && Time.time < next) return;
            float v = c.relativeVelocity.magnitude; if (!first && v < .5f) return; int n = c.GetContacts(hits); for (int i = 0; i < n; i++)
            {
                Vector2 p = hits[i].point; foreach (int t in thorns) { if (!grid.have[t]) continue; Vector2 q = grid.World(t); if ((q - p).sqrMagnitude > .0144f) continue; pricked[l] = Time.time + (first ? .16f : .3f); Vector2 into = ((Vector2)l.transform.position - p).normalized; Beast.Ouch(l, first ? Mathf.Clamp(2f + v * 1.7f, 2.5f, 20f) : 1.6f, p + into * .03f, true); l.CirculationBehaviour.Cut(p, -into); if (v > 6f) l.PhysicalBehaviour.rigidbody.velocity *= .35f; Fx.Sound(420f, 160f, .05f, .6f, .25f); return; }
            }
        }
        void OnCollisionStay2D(Collision2D c) { if (thorny) Prick(c, false); }

        void Hit(Vector2 p, float r, Vector2 v, float spread) { if (over) return; hitAt = Time.time; growing = false; grid.Knock(p, r, v, spread, body); }
        void Use(ActivationPropagation a) { if (done && !over) body.Toggle(); }
        void Shot(global::Shot s) { if (ph != null && SandGrid.Hot(s, ph, temp)) { hitAt = Time.time; grid.Bolt(s); return; } Hit(s.point, 2.2f + Mathf.Min(6f, s.damage * .04f), s.normal * 2.4f, 1.6f); }
        float temp = 60f; void OnLasered(Messages.ILasered.LaserArgs a) { if (ph != null && ph.Temperature > temp + .5f) grid.Bore(a.Hit.point, a.Hit.point - (Vector2)a.Laser.transform.position, 1.8f, .3f); }
        void ExitShot(global::Shot s) { Hit(s.point, 2.6f + Mathf.Min(6f, s.damage * .04f), s.normal * 4f, 2f); }
        void Stabbed(Stabbing s) { Hit(s.point, 2f, s.normal, 1f); }
        void OnFragmentHit(float f) { Hit(grid.World(Random.Range(0, grid.w * grid.h)), Mathf.Clamp(3f + f, 3f, 16f), Random.insideUnitCircle * 5f, 3f); }
        void OnCollisionEnter2D(Collision2D c)
        {
            Prick(c, true); if (over || c.rigidbody == null || c.rigidbody.mass < .02f) return;
            float v = c.relativeVelocity.magnitude * Mathf.Min(3f, c.rigidbody.mass * 2f + .4f); if (v < 5f) return;
            int n = c.GetContacts(hits); if (n > 0) Hit(hits[0].point, Mathf.Clamp(v * .45f, 1.5f, 15f), hits[0].normal * -2f, 1.6f);
        }

        void FixedUpdate()
        {
            if (ph != null) { ph.Temperature = Mathf.Min(ph.Temperature, 60f); temp = ph.Temperature; }
            if (!over && ++soakT % 12 == 0) SandWorld.Get().Within(grid, body, bed);
            if (done && !over) Settle();
            if (over || !grid.changed || Time.time < boxAt) return;
            boxAt = Time.time + .1f; grid.Shatter(body);
            if (done && !growing)
            {
                grid.DropLoose(true, Vector2.down * .3f, body);
                if (grid.count < most * .22f) { Crumble(); return; }
            }
            grid.Boxes(boxes, gameObject, 3, SandWorld.Get().mat); SandWorld.Get().Stir(gameObject);
            if (ph != null) ph.ResetColliderArray();
        }

        float drop; bool falling; static readonly RaycastHit2D[] down = new RaycastHit2D[24];
        void Settle()
        {
            if (!falling && soakT % 6 != 0) return; int n = 0, held = 0; float least = float.MaxValue; var w = SandWorld.Get();
            for (int x = 1; x < grid.w; x += 3)
            {
                int i = -1; for (int y = 0; y < grid.h / 3 + 1; y++) if (grid.have[y * grid.w + x]) { i = y * grid.w + x; break; } if (i < 0) continue; Vector2 p = grid.World(i); n++;
                int k = Physics2D.RaycastNonAlloc(p + Vector2.up * .1f, Vector2.down, down, 12f, SandWorld.SolidMask); float f = float.MinValue; for (int j = 0; j < k; j++) { var c = down[j].collider; if (c.isTrigger || SandWorld.Surface(c) || c.gameObject == gameObject) continue; var r = c.attachedRigidbody; if (r != null && r.bodyType == RigidbodyType2D.Dynamic && r.constraints != RigidbodyConstraints2D.FreezeAll) continue; f = Mathf.Max(f, down[j].point.y); }
                if (f < -9999f) continue; float gap = p.y - .5f / grid.ppu - f; if (gap > .02f) gap -= w.Level(p.x, f, null); least = Mathf.Min(least, gap); if (gap < .08f) held++;
            }
            if (n == 0 || least > 11f && least < float.MaxValue) return; if (held * 6 >= n) { if (falling) { falling = false; if (drop > 3f) { Hit(grid.World(grid.w / 2), Mathf.Min(9f, drop), Vector2.up * 2f, 2f); Fx.Shake(Mathf.Min(10f, drop * 1.4f), transform.position); } if (bed != null) for (int i = 0; i < bed.Length; i++) bed[i] = 9999f; w.Stir(gameObject); } drop = 0f; return; }
            falling = true; drop = Mathf.Min(12f, drop - Physics2D.gravity.y * Time.fixedDeltaTime); float by = drop * Time.fixedDeltaTime; if (least < float.MaxValue) by = Mathf.Min(by, Mathf.Max(.004f, least)); transform.position += new Vector3(0f, -by, 0f); GetComponent<Rigidbody2D>().position = transform.position;
        }

        internal void Crumble()
        {
            if (over) return; over = true;
            foreach (var b in boxes) b.enabled = false;
            grid.DropAll(Vector2.zero, .5f, body, .75f);
            if (body != null && body.shape == this) { body.shape = null; body.heap = transform.position; }
            Destroy(gameObject);
        }
        void LateUpdate() { grid.Cool(Time.deltaTime); grid.Flush(); }
        void OnDestroy() { if (grid != null) { if (!over && body != null && gameObject.scene.isLoaded) grid.DropAll(Vector2.zero, .4f, body, .75f); grid.Free(); } }
    }

    public class SiltFist : MonoBehaviour
    {
        internal SandGrid grid; internal SiltBody body; internal SiltLimb arm; readonly List<BoxCollider2D> boxes = new List<BoxCollider2D>();
        Rigidbody2D rb; FixedJoint2D joint; PhysicalBehaviour ph; SpriteRenderer strand; float t, mass; int phase, most; bool over; int growAt;
        static readonly ContactPoint2D[] hits = new ContactPoint2D[12];
        internal bool Ready { get { return phase == 0; } }
        Vector2 Wrist { get { return transform.TransformPoint(new Vector2((2f - grid.pivot.x) / grid.ppu, 0f)); } }

        internal static SiltFist Make(SiltBody b, SiltLimb arm, string[] art, float sand)
        {
            var go = new GameObject("Silt fist", typeof(SpriteRenderer), typeof(AudioSourceTimeScaleBehaviour), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects");
            var f = go.AddComponent<SiltFist>(); f.body = b; f.arm = arm;
            var g = f.grid = SandGrid.FromArt(art, go.transform, 2); g.cost = sand / g.total;
            g.Fill(); f.most = g.total;
            g.sr = go.GetComponent<SpriteRenderer>(); g.sr.sprite = g.MakeSprite(); g.sr.sortingLayerID = arm.skin.sortingLayerID; g.sr.sortingOrder = arm.skin.sortingOrder + 1;
            g.sr.flipY = b.person.transform.localScale.x < 0f;
            f.rb = go.AddComponent<Rigidbody2D>(); f.rb.useAutoMass = false; f.mass = arm.rb.mass * 1.6f; f.rb.mass = f.mass; f.rb.gravityScale = .5f;
            f.Snap(); g.Boxes(f.boxes, go, 3, SandWorld.Get().mat);
            f.ph = go.AddComponent<PhysicalBehaviour>(); f.ph.Properties = Quiet.Stone(); f.ph.SpawnSpawnParticles = false;
            f.ph.OverrideShotSounds = new AudioClip[0];
            f.Ignore();
            f.joint = go.AddComponent<FixedJoint2D>(); f.joint.connectedBody = arm.rb; f.joint.enableCollision = false; f.joint.autoConfigureConnectedAnchor = false; f.Join();
            var s = new GameObject("Strand", typeof(SpriteRenderer), typeof(Optout)); s.transform.SetParent(go.transform, false); s.layer = go.layer; f.strand = s.GetComponent<SpriteRenderer>();
            f.strand.sprite = Strip(); f.strand.drawMode = SpriteDrawMode.Tiled; f.strand.sortingLayerID = g.sr.sortingLayerID; f.strand.sortingOrder = g.sr.sortingOrder - 1; f.strand.enabled = false;
            return f;
        }

        static Sprite strip;
        static Sprite Strip()
        {
            if (strip != null) return strip;
            var t = new Texture2D(16, 5, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 5; y++) for (int x = 0; x < 16; x++)
                    t.SetPixel(x, y, (y == 0 || y == 4) && Random.value < .4f ? new Color(0, 0, 0, 0) : (Color)SandGrid.Tone(3 + y + Random.Range(-1, 3)));
            t.Apply(); return strip = Sprite.Create(t, new Rect(0, 0, 16, 5), new Vector2(.5f, .5f), 1f / ModAPI.PixelSize, 0, SpriteMeshType.FullRect);
        }

        float ArmAngle { get { return arm.transform.eulerAngles.z - 90f; } }
        void Snap()
        {
            float a = ArmAngle; transform.rotation = Quaternion.Euler(0, 0, a);
            Vector2 off = (Vector2)transform.position - Wrist; transform.position = SiltBody.Palm(arm) + off;
            rb.position = transform.position; rb.rotation = a;
        }
        void Join()
        {
            joint.anchor = transform.InverseTransformPoint(Wrist); joint.connectedAnchor = arm.transform.InverseTransformPoint(SiltBody.Palm(arm));
            joint.enabled = true;
        }
        internal void Spare(Collider2D n) { foreach (var b in boxes) Physics2D.IgnoreCollision(b, n); }
        void Ignore()
        {
            foreach (var b in boxes)
            {
                foreach (var l in body.limbs) foreach (var c in l.All) if (c != null) Physics2D.IgnoreCollision(b, c);
                foreach (var f in body.fists) if (f != null && f != this) foreach (var o in f.boxes) Physics2D.IgnoreCollision(b, o);
            }
        }

        internal void Punch(Vector2 d)
        {
            body.struckAt = Time.time;
            if (phase != 0 || over) return;
            phase = 1; t = 0f; joint.enabled = false; rb.gravityScale = 0f; rb.mass = mass * 5f;
            rb.velocity = d * 19f; rb.angularVelocity = 0f; rb.rotation = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; strand.enabled = true;
        }

        void Use(ActivationPropagation a) { if (body != null && arm != null) body.UseSlot(arm.Slot, arm, -arm.transform.up); }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (over || (c.rigidbody != null && c.rigidbody.mass < .02f)) return;
            float v = c.relativeVelocity.magnitude; if (v < 7f) return;
            int n = c.GetContacts(hits); if (n == 0) return;
            grid.Knock(hits[0].point, Mathf.Min(6f, 1f + v * .12f), hits[0].normal * 2.5f, 2f, body);
            if (phase == 1)
            {
                phase = 2; t = 0f;
                if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(1.2f, hits[0].point);
            }
        }
        void Shot(global::Shot s) { grid.Knock(s.point, 2f + Mathf.Min(4f, s.damage * .03f), s.normal * 2f, 1.5f, body); }
        void OnFragmentHit(float f) { grid.Knock(grid.World(Random.Range(0, grid.w * grid.h)), 4f, Random.insideUnitCircle * 4f, 2f, body); }

        void FixedUpdate()
        {
            if (over) return;
            if (arm == null || body == null) { Destroy(gameObject); return; }
            t += Time.fixedDeltaTime;
            if (grid.changed)
            {
                grid.DropLoose(false, rb.velocity, body); if (grid.count < most * .35f) { Crumble(); return; }
                grid.Boxes(boxes, gameObject, 3, SandWorld.Get().mat); Ignore(); ph.ResetColliderArray();
            }
            else if (phase == 0 && t > .8f && grid.count < most && body.reserve > 1f)
                for (int k = 0; k < 10; k++) { growAt = (growAt + 1) % grid.have.Length; if (grid.solid[growAt] && !grid.have[growAt]) { grid.Set(growAt, true); body.reserve -= grid.cost; if (k % 3 == 0) grid.changed = false; } }
            if (phase == 1 && t > .17f) { phase = 2; t = 0f; }
            if (phase == 2)
            {
                Vector2 home = SiltBody.Palm(arm), d = home - Wrist; float m = d.magnitude; rb.mass = mass;
                rb.velocity = d / Mathf.Max(.001f, m) * Mathf.Min(22f, m * 26f + 3f); rb.angularVelocity = 0f;
                if (t > .12f) rb.rotation = Mathf.LerpAngle(rb.rotation, ArmAngle, .3f);
                if (m < .09f || t > .9f) { phase = 0; t = 0f; Snap(); rb.velocity = arm.rb.velocity; rb.gravityScale = .5f; Join(); strand.enabled = false; }
            }
        }

        void LateUpdate()
        {
            grid.Flush(); if (over || arm == null || !strand.enabled) return;
            Vector2 a = SiltBody.Palm(arm), b = Wrist, d = b - a;
            strand.transform.position = (a + b) * .5f; strand.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            strand.size = new Vector2(Mathf.Max(.03f, d.magnitude), 5f * ModAPI.PixelSize);
        }

        internal void Crumble(bool keep = false)
        {
            if (over) return; over = true; foreach (var b in boxes) b.enabled = false;
            if (keep) { body.reserve += grid.count * grid.cost + grid.owed; grid.owed = 0f; } else grid.DropAll(rb.velocity, .8f, body, .5f);
            for (int i = 0; i < 2; i++) if (body.fists[i] == this) body.fists[i] = null;
            Destroy(gameObject);
        }
        void OnDestroy() { if (grid != null) grid.Free(); }
    }
}
