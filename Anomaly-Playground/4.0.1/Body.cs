
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SiltMod
{
    public class SiltLimb : MonoBehaviour
    {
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
            slot = head ? 0 : arm ? (n.Contains("Front") ? 1 : 2) : n.Contains("Foot") ? 4 : n.Contains("Upper") && !leg ? 3 : -1;
            var r = l.SkinMaterialHandler.renderer; var sp = r.sprite;
            float k = 18f / sp.texture.width;
            int X = Mathf.RoundToInt(sp.rect.x * k), Y = Mathf.RoundToInt(sp.rect.y * k), W = Mathf.Max(1, Mathf.RoundToInt(sp.rect.width * k)), H = Mathf.Max(1, Mathf.RoundToInt(sp.rect.height * k));
            grid = new SandGrid(W, H, sp.pivot * k, sp.pixelsPerUnit * k, transform);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int sx = X + x, sy = Art.Body.Length - 1 - (Y + y);
                    if (sy >= 0 && sy < Art.Body.Length && sx >= 0 && sx < 18) grid.Paint(x, y, Art.Body[sy][sx]);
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

        struct Link { internal int a, b; internal float d; } readonly List<Link> links = new List<Link>(); readonly List<int> from = new List<int>();
        internal void Join()
        {
            links.Clear(); if (parent == null) return; var p = parent.grid; float best = float.MaxValue; Vector2 j = limb.Joint != null ? (Vector2)transform.TransformPoint(limb.Joint.anchor) : (Vector2)transform.position; float px = ModAPI.PixelSize * body.size, r = px * 6.5f; var mine = new List<int>(); var his = new List<int>();
            for (int i = 0; i < grid.solid.Length; i++) if (grid.solid[i] && (grid.World(i) - j).sqrMagnitude < r * r) mine.Add(i); for (int i = 0; i < p.solid.Length; i++) if (p.solid[i] && (p.World(i) - j).sqrMagnitude < r * r) his.Add(i);
            if (mine.Count == 0 || his.Count == 0) { mine.Clear(); his.Clear(); for (int i = 0; i < grid.solid.Length; i++) if (grid.solid[i]) mine.Add(i); for (int i = 0; i < p.solid.Length; i++) if (p.solid[i]) his.Add(i); }
            foreach (int a in mine) { Vector2 w = grid.World(a); foreach (int b in his) { float d = (p.World(b) - w).magnitude / px; if (d < best) best = d; if (d < best + 2.3f) links.Add(new Link { a = a, b = b, d = d }); } } links.RemoveAll(q => q.d > best + 2.3f);
        }
        bool Joined() { if (parent == null || links.Count == 0) return true; from.Clear(); foreach (var q in links) if (grid.Held(q.a) && parent.grid.Held(q.b) && (from.Count == 0 || from[from.Count - 1] != q.a)) from.Add(q.a); return from.Count > 0; }

        internal float Share { get { return grid.total == 0 ? 1f : grid.Full / (float)grid.total; } }
        bool Busy { get { return body == null || !body.Solid; } }

        internal bool hurt; internal float temp = 60f, heatAt = -9f, warm;
        internal bool[] want;
        internal bool Glassy { get { return grid.glassN > grid.count * .5f && grid.count > 0; } }
        bool Hot { get { return limb.PhysicalBehaviour.Temperature > temp + .5f || Time.time - heatAt < .2f; } }
        void OnLasered(Messages.ILasered.LaserArgs a)
        {
            if (Busy || a.Laser == null || !Hot) return; heatAt = Time.time; grid.Bore(a.Hit.point, a.Hit.point - (Vector2)a.Laser.transform.position, 1.7f, .3f);
        }
        void Shot(global::Shot shot)
        {
            if (Busy) return;
            if (SandGrid.Hot(shot, limb.PhysicalBehaviour, temp)) { heatAt = Time.time; grid.Bolt(shot); body.calm = 3; Hurt(); return; }
            grid.hard = true; grid.Knock(shot.point, .8f + Mathf.Min(1.8f, shot.damage * .006f), shot.normal * 2.4f, 1.4f, body);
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

        void Stabbed(Stabbing s) { if (Busy) return; body.loosen = true; if (s.stabber != null) foreach (var c in s.stabber.GetComponents<Collider2D>()) body.Through(c); grid.Knock(s.point, 1.6f, s.normal * 1.5f, .8f, body); Hurt(); }

        void Slice() { if (Busy || Hot) return; body.Slit(this); }
        internal void Bridge1(System.Action<int, int> f) { foreach (var q in links) f(q.a, q.b); }

        void OnFragmentHit(float force)
        {
            if (Busy) return;
            grid.hard = true; Vector2 away = Random.insideUnitCircle; away.y = Mathf.Abs(away.y);
            grid.Knock(grid.World(Random.Range(0, grid.w * grid.h)), Mathf.Clamp(1.5f + force * .5f, 1.5f, 7f), away * Mathf.Min(9f, 2f + force), 2f, body);
            Hurt();
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (Busy || (c.rigidbody != null && c.rigidbody.mass < .02f)) return;
            if (c.rigidbody != null && c.rigidbody.bodyType == RigidbodyType2D.Dynamic && body.Coming(c.rigidbody) && body.Thrown(c.collider) && body.Through(c.collider)) { body.calm = 3; return; }
            int n = c.GetContacts(hits); if (n == 0) return; Vector2 nor = hits[0].normal;
            float hard = body.Into(this, nor); if (SandWorld.Surface(c.collider)) hard *= .7f; else if (c.rigidbody != null && c.rigidbody.bodyType == RigidbodyType2D.Dynamic) hard *= Mathf.Min(1f, .25f + c.rigidbody.mass * .4f);
            if (hard >= SiltBody.Burst) { body.Splat(hits[0].point, nor); return; }
            if (hard < SiltBody.Chip) return;
            if (hard > 8.5f) grid.hard = true; grid.Knock(hits[0].point, Mathf.Clamp(.8f + (hard - SiltBody.Chip) * .5f, .8f, leg ? 1.9f : 3.4f), nor * Mathf.Min(5f, hard * .3f), 1.4f, body);
            Hurt();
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

    public class SiltBody : MonoBehaviour, IPowers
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
        SiltLimb Torso { get { foreach (var l in limbs) if (l.parent == null && !l.arm && !l.leg && !l.head) return l; return limbs[0]; } }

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
            SandWorld.Men.Add(this); counter = SandCount.Make(this);
        }


        internal static readonly string[] Slots = { "Head", "Front arm", "Back arm", "Chest", "Feet" };
        static readonly string[] ArmP = { "Sandblast", "Big fist", "Hammer", "Pour sand", "Flying fist", "Sand wall" };
        internal static readonly string[][] Powers = { new[] { "Swallow", "Sandstorm", "Copy", "Send", "Dust to dust", "From below", "Full", "Applause", "Out of time", "Nail" }, ArmP, ArmP, new[] { "Fall apart", "River", "Castle", "Skull", "Wall", "Tower", "Pyramid", "Idol", "Arch", "Cactus", "Serpent", "Scorpion", "Vulture", "Giant hand", "Boulder", "Draw sand" }, new[] { "Swim", "Quicksand", "Raise up", "Let down" } };
        static readonly string[] ArmA = { "Blasts sand along the arm. It takes the skin off", "H turns the fist on and off. F punches with it", "H turns the hammer on and off. F swings it", "Hold to pour his spare sand out where you point", "Throws a whole fist of sand at the mouse", "Hold to raise a wall of sand by the mouse. It comes up hard" };
        internal static readonly string[][] About = {
            new[] { "Use it, then click on somebody. He goes for them", "Blinds, stings and blows everybody along. Not him", "Another one of him, up to three", "The copies go for whoever is nearest the mouse", "Finisher. Wind strips them to the bone. Then click on somebody", "Finisher. Something comes up under them. Then click on somebody", "Finisher. He goes in through the mouth until there is no more room. Then click", "Finisher. Two hands, three claps. Then click on somebody", "Finisher. Shut in an hourglass with him. Then click on somebody", "Finisher. Hammered into the floor. Then click on somebody" }, ArmA, ArmA,
            new[] { "Drops into a heap. Use it again to get up", "Hold and lead it. It takes whoever it touches along. Take them down into sand and let go to leave them buried", "Builds himself into a castle", "Builds himself into a skull", "Builds himself into a wall", "Builds himself into a tower", "Builds himself into a pyramid", "Builds himself into an idol", "Builds himself into an arch", "Builds himself into a cactus", "Hold and lead it. It takes hold of whoever it hits. Let go to throw", "Hold and it walks to the mouse. The tail goes for anybody close", "Hold and lead it. It picks people up. Let go to drop them", "Hold. It grabs and squeezes. Let go to throw him where you point", "Hold and he rolls to the mouse, over anybody in the way", "Hold to pull in all the loose sand round him" },
            new[] { "Hold to swim to the mouse. In deep sand he goes under. Let go to leap out", "A patch by the mouse goes soft and pulls people down. Hold to spread it, use it again to set it", "Tap or hold and the sand lifts him up", "Tap or hold to come down off it again" } };
        internal readonly int[] pick = new int[5]; readonly float[] usedAt = new float[5]; int lastArm = 1;
        internal int Sum() { int n = 0; foreach (int p in pick) n = n * 20 + p; return n; }

        internal void Pick(int s, int k)
        {
            if (pick[s] == k) return; pick[s] = k; if (s == 3 && k > 1 && k < 10) shapeSel = k - 2;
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
            if (mode != Mode.Whole && !(s == 3 && pick[3] > 0) && !(s == 0) && s != 4) { if (s == 3) Toggle(); return; }
            if (s == 0) { if (pick[0] == 0 || pick[0] > 3) SiltKeys.Aim(this); else if (pick[0] == 1) { if (storm != null) Say("There is one blowing already"); else storm = SandStorm.Make(this, Global.main != null && Aimed.Off(person, Global.main.MousePosition) ? Global.main.MousePosition.x < Centre.x ? -1f : 1f : person.transform.localScale.x < 0f ? -1f : 1f); } else if (pick[0] == 2) Copy(); else Send(); return; }
            if (s == 3) { if (pick[3] == 0) Toggle(); else if (pick[3] == 1) SiltKeys.Hold(this, 0, s, menu); else if (pick[3] >= 10) SiltKeys.Hold(this, pick[3] == 15 ? 8 : pick[3] - 7, s, menu); else Build(pick[3] - 2); return; }
            if (s == 4) { if (pick[4] == 0) SiltKeys.Hold(this, 1, s, menu); else if (pick[4] == 1) { if (Quick()) SiltKeys.Hold(this, 12, s, menu); } else SiltKeys.Hold(this, pick[4] == 2 ? 9 : 10, s, menu); return; }
            var h = Hand(s); if (h == null || h.gone) return; lastArm = s;
            if (h.Glassy) { Say("That arm is glass. Break it and it grows back"); return; }
            if (dir.sqrMagnitude < .01f) dir = -h.transform.up;
            if (pick[s] == 0) { Attack(h, dir); return; }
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
            if (s == 0) return k > 3 ? finisher != null && finisher.kind == k - 4 || pick[0] == k && SiltKeys.Aiming(this) : k == 0 ? mode == Mode.Swallow || pick[0] == 0 && SiltKeys.Aiming(this) : k == 1 ? storm != null : k == 2 ? copies.Count > 0 : foe != null || Sent;
            if (s == 1 || s == 2) return pick[s] == k && (k == 0 ? blastT > 0f && blastArm != null && blastArm.Slot == s : k == 3 ? pouring && pourArm == s : k == 4 ? false : k == 5 ? walling && pourArm == s : fists[s - 1] != null);
            if (s == 3) return k == 0 ? down : k == 1 ? rivering : k == 15 ? drawing : k >= 10 ? beast != null && beast.kind == k - 10 : mode == Mode.Shape && shapeSel == k - 2;
            return k == 0 ? swimming : k == 1 ? World.quickBy == this : k == 2 ? lifting == 1 : lifting == -1;
        }
        internal long Live() { long n = 0; int b = 0; for (int s = 0; s < 5; s++) for (int k = 0; k < Powers[s].Length; k++, b++) if (Active(s, k)) n |= 1L << b; return n; }

        internal bool PutAway(int s)
        {
            if (s != 1 && s != 2 || fists[s - 1] == null) return false;
            var h = Hand(s); fists[s - 1].Crumble(true); if (h != null) SandWord.Say(Powers[s][pick[s]] + " off", h.transform, h.skin, .12f); return true;
        }

        internal void Menu(PhysicalBehaviour ph, int slot = 3)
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
        const float Reach = 2.2f, PileReach = 3f;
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
        internal float Total() { float n = Mathf.Max(0f, reserve); foreach (var l in limbs) n += l.grid.Full * l.grid.cost + l.grid.owed; if (shape != null) n += shape.grid.count * shape.grid.cost + shape.grid.owed; foreach (var f in fists) if (f != null) n += f.grid.count * f.grid.cost + f.grid.owed; foreach (var c in coats) if (c != null) n += c.grid.count * c.grid.cost + c.grid.owed; foreach (var g in World.live) n += g.amt; return n; }

        void Say(string s) { if (lord != null || Time.unscaledTime - saidAt < 1.5f) return; saidAt = Time.unscaledTime; ModAPI.Notify(s); }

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

        internal void Hurt(SiltLimb l) { hurtAt = Time.time; dirtyLimbs = true; if (grow != null) { grow.dead = true; grow = null; } }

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
            float full = 0f, left = 0f; foreach (var l in limbs) { full += l.grid.total; if (l.gone) continue; if (l.Share < .12f && Time.time - hurtAt < 1f && l != stub) Lose(l, l.rb.velocity); else left += l.grid.Full; } if (left < full * .24f) Collapse(Vector2.zero, false);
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
                if (l.gone || l.grid.Full >= l.grid.total || Wet(l)) continue;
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
            meltY -= 4.6f * dt; bool left = false;
            foreach (var l in melt)
            {
                var g = l.grid;
                for (int i = 0; i < g.have.Length; i++) if (g.have[i] && g.World(i).y > meltY - Random.value * .09f) g.Eject(i, new Vector2(Random.Range(-.7f, .7f), Random.Range(-1f, .2f)), this, .5f);
                if (g.count > 0) left = true; else if (l.rb.simulated) Hide(l);
            }
            if (!left || meltY < heap.y - 6f) EndMelt();
        }
        void EndMelt() { foreach (var l in melt) { l.grid.DropAll(Vector2.zero, .6f, this, .6f); Hide(l); } melt.Clear(); }
        static void Hide(SiltLimb l) { l.rb.velocity = Vector2.zero; l.rb.angularVelocity = 0f; l.rb.simulated = false; l.gone = false; }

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
            else if (mode == Mode.Heap) { stay = false; t = 9f; }
        }

        internal void Collapse(Vector2 push, bool hold)
        {
            if (mode != Mode.Whole && mode != Mode.Rising) return;
            if (!measured) Measure(); mine = Has();
            if (plan != null) { plan.dead = true; plan = null; }
            if (grow != null) { grow.dead = true; grow = null; }
            for (int i = 0; i < 2; i++) if (fists[i] != null) fists[i].Crumble();
            heap = Torso.transform.position; blastT = 0f; EndMelt();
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
            float spill = Mathf.Min(reserve, 160f); reserve -= spill;
            for (; spill >= 4f; spill -= 4f) World.Spawn(heap + Random.insideUnitCircle * .15f, Random.insideUnitCircle * 1.2f, 4f, SandGrid.Tone(Random.Range(3, 9)), this);
            reserve += spill;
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
            foreach (var g in World.Near(heap, r)) { if (n > need) break; sandQ.Enqueue(g); n += g.amt; }
        }

        float InReach(float r) { float n = reserve; foreach (var g in World.Near(heap, r)) n += g.amt; return n; }

        void Feed(Plan p, float rate, float dt)
        {
            quota += rate * dt;
            while (quota > 0f && !p.Done)
            {
                Grain g = null;
                while (sandQ.Count > 0) { var q = sandQ.Dequeue(); if (q.live && q.st == GrainState.Loose) { g = q; break; } }
                if (g == null)
                {
                    if (reserve < 1f) { quota = 0f; return; }
                    float a = Mathf.Min(4f, reserve);
                    g = World.Spawn(heap + Random.insideUnitCircle * .1f, Vector2.up, a, SandGrid.Tone(Random.Range(3, 10)), this);
                    if (g == null) return; reserve -= a;
                }
                if (g.owner != this) g.owner = this;
                quota -= g.amt; World.Send(g, p);
            }
        }
        bool Dry { get { return sandQ.Count == 0 && reserve < 1f; } }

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

        bool Drowned(Vector2 p) { for (int i = -1; i < 2; i++) { Vector2 q = p + new Vector2(i * .12f, .32f); if (WaterField.Under(q) || WaterBehaviour.IsPointUnderWater(q)) return true; } return false; }
        float wetSaid = -99f;
        void Rise()
        {
            if (Drowned(heap)) { t = .8f; if (Time.time - wetSaid > 12f) { wetSaid = Time.time; Say("He cannot build himself under water. Hold H and flow out of it"); } return; }
            Resize(Mathf.Sqrt(Mathf.Min(InReach(PileReach), Mathf.Max(Normal, mine)) / Normal));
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
            mode = Mode.Whole; hurtAt = Time.time - .4f;
        }

        bool Beside(SiltLimb l) { if (l.parent != null && !l.parent.gone && l.parent.Share >= .85f) return true; if (l.arm || l.head) return false; foreach (var c in limbs) if (c.parent == l && !c.gone && !c.arm && !c.head && c.Share >= .85f) return true; return false; }
        int[] steps = new int[0];
        void Outward(int k)
        {
            var g = limbs[k].grid; int n = g.have.Length; if (steps.Length < n) steps = new int[n]; for (int i = 0; i < n; i++) steps[i] = 999; front.Clear(); for (int i = 0; i < n; i++) if (g.Held(i)) { steps[i] = 0; front.Enqueue(i); } foreach (var b in Bridges(k)) if (steps[b.from] > 0 && !limbs[b.limb].gone && limbs[b.limb].grid.Held(b.to)) { steps[b.from] = 1; front.Enqueue(b.from); }
            while (front.Count > 0) { int i = front.Dequeue(), x = i % g.w, d = steps[i] + 1; if (x > 0 && g.solid[i - 1] && steps[i - 1] > d) { steps[i - 1] = d; front.Enqueue(i - 1); } if (x < g.w - 1 && g.solid[i + 1] && steps[i + 1] > d) { steps[i + 1] = d; front.Enqueue(i + 1); } if (i >= g.w && g.solid[i - g.w] && steps[i - g.w] > d) { steps[i - g.w] = d; front.Enqueue(i - g.w); } if (i + g.w < n && g.solid[i + g.w] && steps[i + g.w] > d) { steps[i + g.w] = d; front.Enqueue(i + g.w); } }
        }
        SiltLimb rootless, stub; int liftFor;
        bool Up(SiltLimb l, float dt)
        {
            Vector2 j = l.limb.Joint != null ? (Vector2)l.transform.TransformPoint(l.limb.Joint.anchor) : (Vector2)l.transform.position, f; float low = float.MaxValue; for (int i = 0; i < l.grid.solid.Length; i++) if (l.grid.solid[i]) low = Mathf.Min(low, l.grid.World(i).y); if (l.parent != null) j.y = Mathf.Max(j.y, l.parent.transform.position.y);
            if (Dragged || !Floor(j, out f, false, true) || low > f.y - .02f) return false; float deep = f.y - low, d = Mathf.Min(deep, 1.1f * dt);
            foreach (var q in limbs) { var r = q.rb; if (!r.simulated || r.bodyType != RigidbodyType2D.Dynamic) continue; r.position += new Vector2(0f, d); r.velocity = new Vector2(r.velocity.x * .8f, -Physics2D.gravity.y * r.gravityScale * dt); } hurtAt = Mathf.Min(hurtAt, Time.time - 2f); return true;
        }
        void Shorten(SiltLimb l) { if (l.gone) return; l.gone = true; l.grid.DropAll(Vector2.zero, .3f, this, .3f); l.Solid(false); LetGo(l); foreach (var c in limbs) if (c.parent == l && !c.gone) Shorten(c); }

        void Regrow(float dt)
        {
            if (stub != null && !stub.gone && stub.Share < .9f) Up(stub, dt);
            if (Time.time - hurtAt < 1.1f && Time.time - soakAt > .5f) return;
            if (grow != null) { Feed(grow, 150f, dt); if ((grow.Done && grow.flying <= 0) || Dry && grow.flying <= 0) { grow = null; hurtAt = Time.time - .8f; } return; }
            if (stub != null) { if (stub.gone || stub.Share >= .3f) stub = null; else { var q = stub; stub = null; Shorten(q); } }
            if (rootless != null) { if (!rootless.gone) rootless = null; else if (Up(rootless, dt)) { if (++liftFor < 260) return; rootless = null; liftFor = 0; return; } }
            if ((tick & 15) != 0 && rootless == null) return;
            foreach (var l in limbs) { reserve += l.grid.owed; l.grid.owed = 0f; }
            var p = new Plan(); bool one = false; heap = Feet; float left = InReach(Reach);
            foreach (var l in Order)
            {
                if (l.grid.Full >= l.grid.total || (l.arm || l.head) && l.parent != null && l.parent.gone || Wet(l)) continue;
                if (l.gone)
                {
                    if (one || !Beside(l) || left < l.grid.total * l.grid.cost * .9f) continue;
                    if (rootless != l) { rootless = l; liftFor = 0; if (Up(l, dt)) return; } rootless = null; liftFor = 0; one = true; stub = l; l.gone = false; l.Solid(true); Clear(l);
                }
                else if (l.leg && l.Share < .85f && Up(l, 0f)) { if (l.Share < .3f) { Shorten(l); return; } stub = l; continue; }
                Outward(limbs.IndexOf(l)); for (int i = 0; i < l.grid.solid.Length; i++) if (l.grid.solid[i] && !l.grid.Held(i)) p.Add(l.grid, i, steps[i] * .03f + Random.value * .04f);
            }
            if (p.slots.Count == 0) { Soak(); return; }
            p.Sort(); Gather(p.slots.Count * Cost, Reach); if (Dry) return;
            quota = 0f; grow = p;
        }

        void Soak()
        {
            if (reserve >= 400f * Cost || Time.time < soakAfter) return;
            int n = 0; Transform foot = null; float low = float.MaxValue;
            foreach (var l in limbs) if (l.leg && l.transform.position.y < low) { low = l.transform.position.y; foot = l.transform; }
            foreach (var g in World.Near(foot != null ? (Vector2)foot.position : heap, Reach)) { g.owner = this; g.eat = foot; World.Fly(g); if (++n > 14) break; }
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
            if (who != null && who.Person != null) { foreach (var l in who.Person.Limbs) if (l != null && l.Collider != null && l.Collider.enabled) Let(l.Collider); }
            else foreach (var o in rb.GetComponents<Collider2D>()) if (o.enabled && !o.isTrigger) Let(o);
            return true;
        }

        void Let(Collider2D c)
        {
            foreach (var q in passes) if (q.c == c) { q.seen = Mathf.Max(q.seen, Time.time + .1f); return; }
            var p = new Pass { c = c, rb = c.attachedRigidbody, seen = Time.time + .35f };
            for (int i = 0; i < limbs.Count; i++) { var o = limbs[i].limb.Collider; if (o == null || o == c || Physics2D.GetIgnoreCollision(o, c)) continue; p.let |= 1 << i; foreach (var q in limbs[i].All) if (q != null) Physics2D.IgnoreCollision(q, c, true); }
            passes.Add(p);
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
            int k = limbs.IndexOf(l); var top = lord != null ? lord : this; Kin(top, l, n); foreach (var c in top.copies) if (c != null) Kin(c, l, n);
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
        bool Dragged { get { var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; var h = c != null && c.CurrentTool != null ? c.CurrentTool.ActiveSingleSelected : null; var l = h != null ? h.GetComponent<SiltLimb>() : null; return l != null && l.body == this && Input.GetMouseButton(0); } }

        void Clear(SiltLimb l)
        {
            int at = limbs.IndexOf(l); foreach (var p in passes) if (p.c != null && (p.let >> at & 1) != 0) foreach (var o in l.All) if (o != null) Physics2D.IgnoreCollision(o, p.c, true);
            int n = Physics2D.OverlapCircleNonAlloc(l.transform.position, .32f, near, SandWorld.SolidMask);
            var found = new Collider2D[n]; for (int i = 0; i < n; i++) found[i] = near[i];
            foreach (var c in found) if (!c.isTrigger) Through(c);
        }


        internal const float Chip = 7f, Burst = 12.5f; Vector2 going, splatN, splatV; float goingAt; bool splat;
        internal bool Coming(Rigidbody2D r) { return r.velocity.magnitude > Fast && r.velocity.sqrMagnitude > going.sqrMagnitude * .5f; }
        internal float Into(SiltLimb l, Vector2 n) { int i = limbs.IndexOf(l); float own = i >= 0 && i < wasV.Count ? -Vector2.Dot(wasV[i], n) : 0f; return Mathf.Max(-Vector2.Dot(going, n), own * .55f); }
        internal void Splat(Vector2 at, Vector2 n) { if (splat || mode != Mode.Whole) return; splat = true; splatN = n; splatV = going; }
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
        {
            shapeSel = k;
            if (mode == Mode.Shape) Unshape();
            if (mode == Mode.Whole) Collapse(Vector2.zero, true);
            if (mode != Mode.Heap) return;
            stay = true; StartCoroutine(BuildSoon(k));
        }

        System.Collections.IEnumerator BuildSoon(int k)
        {
            yield return new WaitForSeconds(1f);
            if (mode != Mode.Heap) yield break; EndMelt();
            if (!Floor(heap, out ground)) { Say("He needs a floor to build on"); yield break; }
            shape = SandShape.Make(this, Shapes[k], ground, Forms[k]);
            if (InReach(PileReach) < shape.grid.total * shape.grid.cost * .5f) { shape.Crumble(); shape = null; Say("Not enough sand near him for that"); yield break; }
            plan = new Plan(); var gr = shape.grid;
            for (int i = 0; i < gr.solid.Length; i++) if (gr.solid[i]) plan.Add(gr, i, i / gr.w + Random.value * 3f);
            plan.Sort(); Gather(gr.total * gr.cost * 1.05f, PileReach); quota = 0f; mode = Mode.Shape; t = 0f;
        }

        void Mend(float dt)
        {
            if (shape == null || Time.time - shape.hitAt < 1.1f) { if (grow != null) { grow.dead = true; grow = null; if (shape != null) shape.growing = false; } return; }
            if (grow != null)
            {
                Feed(grow, 260f, dt);
                if ((grow.Done || Dry) && grow.flying <= 0) { grow = null; shape.growing = false; shape.grid.changed = true; mendAt = Time.time + 1f; }
                return;
            }
            if ((tick & 15) != 0 || Time.time < mendAt || shape.grid.count >= shape.grid.total) return;
            heap = (Vector2)shape.transform.position - new Vector2(0f, shape.grid.h * .4f / shape.grid.ppu); var g = shape.grid; reserve += g.owed; g.owed = 0f; var p = new Plan();
            for (int i = 0; i < g.solid.Length; i++) if (g.solid[i] && !g.have[i]) p.Add(g, i, i / g.w + Random.value * 2f);
            p.Sort(); Gather(p.slots.Count * g.cost * 1.05f, PileReach); if (Dry) return;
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
            blastArm = l; blastDir = dir; blastT = .55f;
        }

        void Blast(float dt)
        {
            if (blastT <= 0f) return;
            blastT -= dt;
            if (blastArm == null || blastArm.gone || mode != Mode.Whole) { blastT = 0f; return; }
            Vector2 p = Palm(blastArm), side1 = new Vector2(-blastDir.y, blastDir.x);
            for (int i = 0; i < 5; i++)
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
            if (mode == Mode.Whole) { Collapse(Vector2.zero, true); return false; }
            if (mode == Mode.Shape) Unshape(); if (carrying) carrying = false;
            return mode == Mode.Heap;
        }

        void Claim()
        {
            EndMelt(); float n = 0f, cap = Mathf.Max(200f, mine - reserve);
            foreach (var g in World.live) if (g.river == this) g.river = null;
            foreach (var g in World.Near(heap, PileReach)) { if (n >= cap) break; if (g.river != null) continue; g.river = this; n += g.amt; }
        }

        bool carrying, poor; internal bool Carried { get { return carrying; } }
        internal void Carry(Vector2 at, float dt)
        {
            if (mode != Mode.Heap || rivering || swimming || beast != null || finisher != null) return; if (!carrying) { heap = Lying(at); Claim(); carrying = true; } stay = true; heap = at; Lump(at, .1f);
        }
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
        internal void Drop(Vector2 v) { if (!carrying) return; carrying = false; if (v.sqrMagnitude > 100f) v = v.normalized * 10f; foreach (var g in World.live) if (g.river == this) { g.river = null; g.v = v + Random.insideUnitCircle * .4f; } t = 0f; }

        SiltHandle handle;
        void Handle()
        {
            bool want = mode == Mode.Heap && melt.Count == 0 && beast == null && finisher == null;
            if (want && handle == null) handle = SiltHandle.Make(this); else if (!want && handle != null) { if (carrying) Drop(Vector2.zero); handle.Away(); handle = null; }
            if (poor && mode == Mode.Heap && !Moving && tick % 40 == 0) { float need = 0f; foreach (var l in limbs) need += l.grid.total;
                 if (InReach(PileReach) >= need * .66f) { poor = false; stay = false; t = 9f; } }
        }


        internal Beast beast; float shyAt = -9f;
        internal void Morph(int k, Vector2 m, float dt)
        {
            move = 3 + k; if (!Flowing()) return; stay = true;
            if (beast == null)
            {
                Claim(); float n = reserve; foreach (var g in World.live) if (g.river == this) n += g.amt;
                if (n < 520f) { Unclaim(); if (Time.time - shyAt > 2f) { shyAt = Time.time; Say("Not enough sand left in him for that"); } return; }
                taken = 0f; beast = Beast.Make(this, k, heap);
            }
            beast.aim = m; taken += World.TakeIn(this, 18); Lump(beast.Middle, .4f); heap = beast.Middle;
            int left = 0; foreach (var g in World.live) if (g.river == this) left++; beast.grown = left == 0 ? 1f : Mathf.Clamp01(.25f + reserve / 1300f);
        }
        internal void EndMorph() { if (beast == null) return; beast.End(); beast = null; Unclaim(); if (mode == Mode.Heap) { stay = false; t = .7f; } }


        internal Finisher finisher;
        internal void Finish(PersonBehaviour who, int k)
        {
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
            float keep = 240f * size * size; for (int i = 0; i < 420 && reserve > keep; i++) { reserve -= 4f; World.Spawn(at + new Vector2(Random.Range(-w, w), Random.Range(0f, h)), Random.insideUnitCircle * 1.4f, 4f, SandGrid.Tone(Random.Range(3, 11)), this); } stay = false; t = .4f;
        }


        internal float size = 1f; const float Biggest = 1.7f, Normal = 1406f;
        float Cost { get { return size * size; } }
        internal void Resize(float k)
        {
            k = Mathf.Clamp(k, 1f, Biggest); if (Mathf.Abs(k - size) < .001f) return; float r = k / size, c0 = Cost; Vector2 f = Feet; if (mode == Mode.Whole) f.y -= .05f * size; size = k; float n = 0f;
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
            if (d > 0f && reserve < 260f * Cost) return; var c = Global.main != null ? Global.main.ToolControllerBehaviour : null; var held = c != null && c.CurrentTool != null ? c.CurrentTool.ActiveSingleSelected : null; if (held != null && held.GetComponent<SiltLimb>() != null) return;
            Resize(size + Mathf.Clamp(d, -.012f, .012f));
        }


        bool drawing, walling; int lifting; SandBlock under1, wall; internal SandStorm storm;
        internal void Draw()
        {
            if (mode != Mode.Whole && mode != Mode.Heap) return; drawing = true; if (tick % 2 != 0) return; Vector2 c = mode == Mode.Whole ? Feet : heap;
            if (Has() >= Normal * Biggest * Biggest) { Say("He cannot hold any more"); return; } Transform to = mode == Mode.Whole ? Torso.transform : handle != null ? handle.transform : null; if (to == null) return; int n = 0;
            foreach (var g in World.Near(c, 4.5f)) { if (g.owner != null) continue; g.owner = this; g.eat = to; World.Fly(g); if (++n > 9) break; } if (n == 0 && tick % 50 == 0) Say("No loose sand near him");
        }
        internal void EndDraw() { drawing = false; }
        internal void Lift(int way, float dt)
        {
            if (mode != Mode.Whole) return; Vector2 p = Feet; lifting = way; float mid = Torso.transform.position.x;
            if (under1 == null) foreach (var b in SandBlock.All) if (b != null && Mathf.Abs(b.foot.x - mid) < .5f && p.y > b.foot.y - .1f) under1 = b;
            if (way < 0) { if (under1 == null) { autoT = 0f; Say("He is not standing on raised sand"); return; } if (!under1.Down(3f, dt)) { under1 = null; autoT = 0f; } return; }
            if (under1 == null) { Vector2 at; if (!Floor(p, out at) || p.y - World.Over(p.x, at.y) > .5f * size + .2f) { autoT = 0f; Say("He has to be standing on something"); return; } under1 = SandBlock.Make(this, new Vector2(mid, at.y), 5); }
            float before = under1.Top; if (!under1.Up(3.4f, dt)) { autoT = 0f; Say("That is all the sand there is"); }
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
            float was = wall.Top; if (!wall.Up(3.7f, dt)) { Say("That is all the sand there is"); return; } if (wall.Top <= was) return;
            int n = Physics2D.OverlapCircleNonAlloc(new Vector2(wall.foot.x, wall.Top + .05f), .3f, near, SandWorld.SolidMask); for (int i = 0; i < n; i++) { var r = near[i].attachedRigidbody; if (r != null && r.bodyType == RigidbodyType2D.Dynamic && !near[i].isTrigger && !Mine(near[i]) && r.velocity.y < 5.5f) r.velocity = new Vector2(r.velocity.x, 5.5f); }
        }
        internal void EndRaise() { walling = false; wall = null; }


        internal SiltBody lord; internal readonly List<SiltBody> copies = new List<SiltBody>(); PersonBehaviour foe; float hitAt1; bool ran;
        bool Sent { get { foreach (var c in copies) if (c != null && c.foe != null) return true; return false; } }
        void Copy()
        {
            if (lord != null) { Say("Only the real one can do that"); return; } copies.RemoveAll(q => q == null); if (copies.Count >= 3) { Say("That is all three of them"); return; }
            float s = copies.Count % 2 == 0 ? 1f : -1f; Vector2 at, p = new Vector2(Centre.x + s * (.9f + copies.Count * .45f), Centre.y); if (!Floor(p, out at)) at = Feet; var go = Mod.Another(at + new Vector2(0f, person.transform.position.y - Feet.y + .05f), person.transform.localScale); if (go == null) return;
            var b = go.GetComponent<SiltBody>(); if (b == null) return; b.lord = this; copies.Add(b); foreach (var q in b.limbs) foreach (var c in q.All) Own(q, c);
        }
        void Send()
        {
            copies.RemoveAll(q => q == null); if (copies.Count == 0) { Say("No copies out. Make one first"); return; } Vector2 m = Global.main != null ? (Vector2)Global.main.MousePosition : Centre; PersonBehaviour who = null; float d = 14f;
            foreach (var c in Physics2D.OverlapCircleAll(m, 14f, SandWorld.SolidMask)) { var l = c.GetComponent<LimbBehaviour>(); if (l == null || l.Person == null || l.Person.GetComponent<SiltBody>() != null || !l.Person.IsAlive()) continue; float q = Vector2.Distance(c.transform.position, m); if (q < d) { d = q; who = l.Person; } }
            if (who == null) { Say("Nobody to send them after"); return; } foreach (var c in copies) c.foe = who; Say(copies.Count + (copies.Count == 1 ? " copy is on them" : " copies are on them"));
        }
        void Hunt(float dt)
        {
            if (foe == null || !foe.IsAlive() || foe.Limbs[0] == null) { foe = null; if (ran) { ran = false; EndSwim(); } return; }
            Vector2 at = foe.Limbs[0].transform.position; float side1 = lord != null ? lord.copies.IndexOf(this) % 2 == 0 ? 1f : -1f : 1f, off = at.x + side1 * .85f - Centre.x;
            if (ran) { if (Mathf.Abs(off) < .25f || t > 12f) { ran = false; EndSwim(); } else Swim(new Vector2(at.x + side1 * .85f, at.y), dt); return; }
            if (mode != Mode.Whole) return; if (Mathf.Abs(off) > 1.5f) { ran = true; t = 0f; Swim(at, dt); return; }
            if (Time.time - hitAt1 < 1.1f) return; hitAt1 = Time.time; int s = at.x > Centre.x ? 1 : 2; var h = Hand(s); if (h == null || h.gone) { s = 3 - s; h = Hand(s); if (h == null || h.gone) return; }
            if (reserve >= 110f || fists[s - 1] != null) pick[s] = 1; else pick[s] = 0; UseSlot(s, h, (at - Palm(h)).normalized);
        }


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
                if (l.Glassy && l.parent != null && !l.parent.gone) l.rb.angularVelocity = Mathf.Lerp(l.rb.angularVelocity, l.parent.rb.angularVelocity, .8f);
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
            if (deep != under) { under = deep; if (deep) World.Bulge(sx, sy, .35f, 2.4f, sv * .3f, 1f); }
            if (under)
            {
                taken += World.TakeIn(this, 26); float top = sy + bed * SandWorld.S;
                heap = new Vector2(sx, top); if (Mathf.Abs(sv) > .7f) World.Bulge(sx, sy, .24f, .9f + Mathf.Abs(sv) * .24f, sv * .3f, .4f);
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
            float go = sv * .65f; World.Bulge(sx, sy, .5f, 5f, go * .5f, 1f); Stand(); if (mode != Mode.Whole) return;
            foreach (var l in limbs) l.rb.velocity = new Vector2(go, 5.6f); wasV.Clear(); wasW.Clear();
        }


        bool Quick()
        {
            if (World.quickBy != null) { World.quickBy = null; Say("The sand sets again"); return false; }
            Vector2 at, m = Global.main != null ? (Vector2)Global.main.MousePosition : Centre; if (Mathf.Abs(m.x - Centre.x) > 9f) m = Centre;
            if (!Floor(new Vector2(m.x, Feet.y), out at)) at = Feet;
            for (float q = 0f; q < 1.6f; q += .06f) for (int z = -1; z < 2; z += 2)
                    if (World.Bed(at.x + q * z, at.y) >= 2) { World.Soften(this, at.x + q * z, at.y); return true; }
            Say("It has to be sand. Point at some, or pour some out first"); return false;
        }

        internal void Quicken(Vector2 m, float dt) { if (World.quickBy == this) World.Widen(Mathf.Clamp(m.x, Centre.x - 9f, Centre.x + 9f), dt); }


        internal void Pouring(Vector2 m, int s)
        {
            var h = Hand(s); if (mode != Mode.Whole || h == null || h.gone) { pouring = false; return; }
            pouring = true; pourArm = s; soakAfter = Time.time + 8f; if (reserve < 8f) { pouring = false; Say("That is all he can give. Let him soak some up first"); return; }
            Vector2 p = Palm(h), d = m - p; float T = Mathf.Clamp(d.magnitude / 7f, .22f, .9f); if (d.magnitude > 7f) d = d.normalized * 7f;
            Vector2 v = new Vector2(d.x / T, d.y / T - .5f * Physics2D.gravity.y * T);
            for (int i = 0; i < 2; i++) { reserve -= 2f; for (int k = 0; k < 2; k++) World.Spawn(p + Random.insideUnitCircle * .05f, v + Random.insideUnitCircle * .35f, 1f, SandGrid.Tone(Random.Range(3, 11)), this); }
        }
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
                if (c.limb != null) { c.Bleed(); c.Burst(this); if (!c.limb.PhysicalBehaviour.isDisintegrated) c.limb.Crush(); }
                if (CameraShakeBehaviour.main != null) CameraShakeBehaviour.main.Shake(.6f, heap);
                return;
            }
            DropCoats(true); prey = null; mode = Mode.Heap; stay = false; t = 0f;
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
            tick++; float dt = Time.fixedDeltaTime; t += dt; if (Solid) Scorch(); Keep(); foreach (var l in limbs) l.temp = l.limb.PhysicalBehaviour.Temperature; Handle(); Lifted(dt); if (foe != null) Hunt(dt); if (finisher != null) Finishing(); Grow();
            if (splat) Smash();
            if (mode == Mode.Whole || mode == Mode.Rising) { Steady(); Watch(dt); Jammed(); Plough(dt); } else if (passes.Count > 0) { foreach (var p in passes) Unlet(p); passes.Clear(); foreach (var l in limbs) l.grid.ShowAll(); }
            if (dirtyLimbs) { dirtyLimbs = false; if (mode == Mode.Whole) { foreach (var l in limbs) l.Settle(); Sever(); } }
            if (mode == Mode.Whole || mode == Mode.Rising) foreach (var l in limbs) if (l.grid.changed && Time.time >= l.fitAt) l.Fit();
            switch (mode)
            {
                case Mode.Whole: Wash(); Push(); Blast(dt); if (mode == Mode.Whole) Regrow(dt); break;
                case Mode.Heap:
                    Melt(dt);
                    if ((tick & 7) == 0 && !Moving) FollowHeap();
                    if (!stay && t > 1.6f && melt.Count == 0) Rise();
                    break;
                case Mode.Rising:
                    if ((tick & 7) == 0 && Drowned(heap)) { Collapse(Vector2.zero, false); break; }
                    Feed(plan, 640f, dt);
                    foreach (var l in limbs) if (!l.rb.simulated && l.Share > .5f) { Clear(l); l.rb.bodyType = RigidbodyType2D.Kinematic; l.rb.simulated = true; l.rb.velocity = Vector2.zero; l.rb.angularVelocity = 0f; }
                    if ((plan.Done || Dry) && plan.flying <= 0 || t > 7f) Stand();
                    break;
                case Mode.Shape:
                    if (shape == null) { mode = Mode.Heap; stay = true; break; }
                    if (plan != null) { Feed(plan, 620f, dt); if ((plan.Done || Dry) && plan.flying <= 0 || t > 6f) { plan = null; shape.Finish(); } }
                    else Mend(dt);
                    break;
                case Mode.Swallow: Swallowing(dt); break;
            }
            Remember();
        }

        void FollowHeap()
        {
            Vector2 s = Vector2.zero; int n = 0;
            foreach (var g in World.live) if (g.st == GrainState.Loose && (g.p - heap).sqrMagnitude < 3.2f) { s += g.p; n++; }
            if (n > 20) heap = Vector2.Lerp(heap, s / n, .5f);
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
            if (plan != null) plan.dead = true; if (grow != null) grow.dead = true;
            foreach (var c in coats) if (c != null) Destroy(c.gameObject);
            foreach (var f in fists) if (f != null) Destroy(f.gameObject);
            if (shape != null) Destroy(shape.gameObject); if (handle != null) handle.Away(); if (beast != null) Destroy(beast.gameObject); if (storm != null) Destroy(storm.gameObject); if (finisher != null) Destroy(finisher.gameObject);
            foreach (var c in copies) if (c != null && c.person != null) Destroy(c.person.gameObject);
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

        internal static SandShape Make(SiltBody b, string[] art, Vector2 at, string name)
        {
            var go = new GameObject("Silt " + name, typeof(SpriteRenderer), typeof(Optout)); go.layer = LayerMask.NameToLayer("Objects");
            var s = go.AddComponent<SandShape>(); s.body = b;
            var g = s.grid = SandGrid.FromArt(art, go.transform); g.cost = Mathf.Min(.5f, 1150f / g.total);
            go.transform.position = at + new Vector2(0f, g.h * .5f / g.ppu);
            g.sr = go.GetComponent<SpriteRenderer>(); g.sr.sprite = g.MakeSprite();
            var r = b.limbs[0].skin; g.sr.sortingLayerID = r.sortingLayerID; g.sr.sortingOrder = r.sortingOrder;
            var rb = go.AddComponent<Rigidbody2D>(); rb.useAutoMass = false; rb.mass = 60f; rb.gravityScale = 0f; rb.constraints = RigidbodyConstraints2D.FreezeAll;
            return s;
        }

        internal void Finish()
        {
            most = Mathf.Max(1, grid.count); if (most < 40) { Crumble(); return; }
            grid.DropLoose(true, Vector2.zero, body); SandWorld.Get().Pack(grid, body); grid.Boxes(boxes, gameObject, 3, SandWorld.Get().mat);
            ph = gameObject.AddComponent<PhysicalBehaviour>(); ph.Properties = Quiet.Stone(); ph.SpawnSpawnParticles = false; ph.Deletable = true; ph.PlaySliderSound = false;
            gameObject.AddComponent<AudioSourceTimeScaleBehaviour>();
            ph.OverrideShotSounds = new AudioClip[0]; ph.OverrideImpactSounds = new AudioClip[0];
            body.Menu(ph); done = true;
        }

        void Hit(Vector2 p, float r, Vector2 v, float spread) { if (over) return; hitAt = Time.time; growing = false; grid.Knock(p, r, v, spread, body); }
        void Use(ActivationPropagation a) { if (done && !over) body.Toggle(); }
        void Shot(global::Shot s) { if (ph != null && SandGrid.Hot(s, ph, temp)) { hitAt = Time.time; grid.Bolt(s); return; } Hit(s.point, 2.2f + Mathf.Min(6f, s.damage * .04f), s.normal * 2.4f, 1.6f); }
        float temp = 60f; void OnLasered(Messages.ILasered.LaserArgs a) { if (ph != null && ph.Temperature > temp + .5f) grid.Bore(a.Hit.point, a.Hit.point - (Vector2)a.Laser.transform.position, 1.8f, .3f); }
        void ExitShot(global::Shot s) { Hit(s.point, 2.6f + Mathf.Min(6f, s.damage * .04f), s.normal * 4f, 2f); }
        void Stabbed(Stabbing s) { Hit(s.point, 2f, s.normal, 1f); }
        void OnFragmentHit(float f) { Hit(grid.World(Random.Range(0, grid.w * grid.h)), Mathf.Clamp(3f + f, 3f, 16f), Random.insideUnitCircle * 5f, 3f); }
        void OnCollisionEnter2D(Collision2D c)
        {
            if (over || c.rigidbody == null || c.rigidbody.mass < .02f) return;
            float v = c.relativeVelocity.magnitude * Mathf.Min(3f, c.rigidbody.mass * 2f + .4f); if (v < 5f) return;
            int n = c.GetContacts(hits); if (n > 0) Hit(hits[0].point, Mathf.Clamp(v * .45f, 1.5f, 15f), hits[0].normal * -2f, 1.6f);
        }

        void FixedUpdate()
        {
            if (ph != null) { ph.Temperature = Mathf.Min(ph.Temperature, 60f); temp = ph.Temperature; }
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
