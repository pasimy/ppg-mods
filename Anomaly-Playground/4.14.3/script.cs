
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SiltMod
{
    public class Mod
    {
        internal const string Shelf = "Anomaly Playground";

        static void Dress(GameObject Instance)
        {
            var person = Instance.GetComponent<PersonBehaviour>();
            if (person == null || Instance.GetComponent<SiltBody>() != null) return;
            var under = ModAPI.LoadTexture("under.png");
            person.SetBodyTextures(ModAPI.LoadTexture("skin.png"), under, under, 1);
            person.SetBloodColour(120, 92, 52); person.SetBruiseColor(135, 108, 69); person.SetSecondBruiseColor(109, 84, 50); person.SetThirdBruiseColor(174, 145, 96); person.SetRottenColour(96, 72, 41);
            Instance.AddComponent<SiltBody>().Setup(person);
        }

        public static void OnLoad() { MapKeeper.Begin(); }

        public static void Main()
        {
            MapKeeper.Begin();
            ModAPI.RegisterCategory(Shelf, "People with abilities, creatures, and the things that go with them", ModAPI.LoadSprite("category.png"));

            foreach (var k in SiltKeys.All) ModAPI.RegisterInput("[Silt] " + k.Label, k.Id, k.Key);

            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Human"),
                NameOverride = "Silt",
                NameToOrderByOverride = "1 Silt",
                DescriptionOverride = "A man made of sand. F or H on a limb uses its power. Y on a limb opens a wheel of its powers. R on a limb opens the power menu. Fists: H on and off, F to punch. Swallow: use his head, then click on somebody. Fallen apart: hold H to flow after the mouse, tap H to get up, or drag him about like anything else. Lasers, energy swords and fire turn him to glass where they touch. His chest builds things that stand still, his middle turns into things that move, and his lower body falls apart, draws sand in or lets it go. The more sand he has, the bigger he is, and the bigger all of that gets.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("thumb.png"),
                AfterSpawn = Dress
            });

            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Brick"),
                NameOverride = "Pitch",
                NameToOrderByOverride = "2 Pitch",
                DescriptionOverride = "A black slime that needs somebody to be. Loose, it hunts for the nearest person and climbs onto them. Hold H to lead it with the mouse. Wearing somebody, it heals them, grows back what they lose and gives them its powers: F or H on a limb uses one, Y opens a wheel of them, R opens the menu. It can wear the dead, too.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("pitch.png"),
                AfterSpawn = Pitch.Dress
            });
            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Brick"),
                NameOverride = "Glut",
                NameToOrderByOverride = "2 Glut",
                DescriptionOverride = "A lump of flesh with one mouth and too many arms. It hunts by itself, and what it eats is what it can do: feed it people, guns, blades, bricks, bombs, syringes. F on it to be it: WASD to move, click to grab and throw, right click to eat, and the rest is on the screen. T to stop.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("glut.png"),
                AfterSpawn = Glut.Dress
            });
            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Human"),
                NameOverride = "Mender",
                NameToOrderByOverride = "1 Mender",
                DescriptionOverride = "She heals. Hold F on an arm and put that hand on somebody: wounds close, bones set, limbs grow back, and a cut-off limb grows a whole new person. She can restart a heart, wake everybody nearby and make the floor heal. She knows three ways to do it wrong, too. F or H on a limb uses its power, Y opens a wheel of them, R opens the menu.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("mender.png"),
                AfterSpawn = (Instance) => Gifted.Give<Mender>(Instance, "skin_mender.png", 118, 20, 16)
            });
            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Human"),
                NameOverride = "Keeper",
                NameToOrderByOverride = "1 Keeper",
                DescriptionOverride = "Time does what he says. F on his head stops it for a while. Hold F on his chest and everything goes back, lost limbs and all. His arms age things to dust or rewind just one of them, and he can skip ahead. F or H on a limb uses its power, Y opens a wheel of them, R opens the menu.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("keeper.png"),
                AfterSpawn = (Instance) => Gifted.Give<Keeper>(Instance, "skin_keeper.png", 118, 20, 16)
            });
            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Human"),
                NameOverride = "Vitrine",
                NameToOrderByOverride = "1 Vitrine",
                DescriptionOverride = "Glass. He throws it, grows it out of the ground, spins a storm of it and can be made of it. Whoever he looks at turns to glass, and one good hit is enough. F or H on a limb uses its power, Y opens a wheel of them, R opens the menu.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("vitrine.png"),
                AfterSpawn = (Instance) => Gifted.Give<Vitrine>(Instance, "skin_vitrine.png", 118, 20, 16)
            });
            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Human"),
                NameOverride = "Alloy",
                NameToOrderByOverride = "1 Alloy",
                DescriptionOverride = "He turns into whatever he touches: wood, concrete, metal, glass, burning coal, electricity, sand or slime. Then his hands can be blades or hammers. Every material hits harder and hurts less. F or H on a limb uses its power, Y opens a wheel of them, R opens the menu.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("alloy.png"),
                AfterSpawn = (Instance) => Gifted.Give<Alloy>(Instance, "skin_alloy.png", 118, 20, 16)
            });
            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Brick"),
                NameOverride = "Settings",
                NameToOrderByOverride = "0 Settings",
                DescriptionOverride = "Spawn it and the settings open: slime stretch, wall climbing, regeneration speed and the rest.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("settings.png"),
                AfterSpawn = SettingsMenu.Dress
            });
            Flesh.Watch();
            RegenSerum.Ready();
            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Life Syringe"),
                NameOverride = "Regeneration Syringe",
                NameToOrderByOverride = "4 Regeneration Syringe",
                DescriptionOverride = "Once is enough, and it lasts for good. Wounds close, bones knit, and lost limbs grow back: all the bone first, then flesh, then skin. The old limb stays where it fell. Slide it into a cut-off limb and a whole new person grows out of that.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("regen.png"),
                AfterSpawn = (Instance) => { Object.Destroy(Instance.GetComponent<SyringeBehaviour>()); Instance.AddComponent<RegenSyringe>(); }
            });

            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Brick"),
                NameOverride = "Containment Jar",
                NameToOrderByOverride = "3 Containment Jar",
                DescriptionOverride = "Put it over Silt's core and it snaps shut. He cannot get up until somebody opens it, with F or a right click, or smashes the glass.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("jar.png"),
                AfterSpawn = SiltJar.Dress
            });

            bool there = false; foreach (var q in ToolLibrary.Instance.Tools) if (q.Name == "Pour sand") there = true;
            if (!there)
            {
                ModAPI.RegisterTool<SiltPourTool>("Pour sand", "Hold to pour sand. It piles up, and Silt can swim in it or soak it up", ModAPI.LoadSprite("pour.png"));
                ModAPI.RegisterTool<SiltSweepTool>("Clean up sand", "Hold and drag over loose sand or water to take it away", ModAPI.LoadSprite("sweep.png"));
                ModAPI.RegisterTool<WaterTool>("Pour water", "Hold to pour water. It runs downhill, fills holes and washes sand along", ModAPI.LoadSprite("water.png"));
            }

            ModAPI.Register(new Modification()
            {
                OriginalItem = ModAPI.FindSpawnable("Brick"),
                NameOverride = "Sandbag",
                NameToOrderByOverride = "3 Sandbag",
                DescriptionOverride = "Use it, shoot it or drop it hard and the sand runs out. Silt can soak it up.",
                CategoryOverride = ModAPI.FindCategory(Shelf),
                ThumbnailOverride = ModAPI.LoadSprite("bag.png"),
                AfterSpawn = (Instance) =>
                {
                    Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("bag.png", 1f, true);
                    Instance.FixColliders();
                    Instance.AddComponent<Sandbag>();
                }
            });
        }
    }

    public class Sandbag : MonoBehaviour
    {
        bool spilt;
        void Use(ActivationPropagation a) { Spill(); }
        void Shot(global::Shot s) { Spill(); }
        void Stabbed(Stabbing s) { Spill(); }
        void Slice() { Spill(); }
        void OnFragmentHit(float f) { Spill(); }
        void OnCollisionEnter2D(Collision2D c) { if (c.relativeVelocity.magnitude > 14f && (c.rigidbody == null || c.rigidbody.mass > .02f)) Spill(); }
        void Spill()
        {
            if (spilt) return; spilt = true;
            var w = SandWorld.Get(); var r = GetComponent<SpriteRenderer>(); w.sortLayer = r.sortingLayerID;
            var v = GetComponent<Rigidbody2D>().velocity;
            for (int i = 0; i < 100; i++)
                w.Spawn((Vector2)transform.TransformPoint(new Vector2(Random.Range(-.2f, .2f), Random.Range(-.1f, .1f))), v * .7f + Random.insideUnitCircle * .8f, i % 3 == 0 ? 1f : 4f, SandGrid.Tone(Random.Range(3, 11)), null);
            Destroy(gameObject);
        }
    }

    public class SiltKeys : MonoBehaviour
    {
        internal struct K { internal string Id, Label; internal KeyCode Key; }
        internal static readonly K[] All =
        {
            new K { Id = "silt3_use", Label = "Use power", Key = KeyCode.H },
            new K { Id = "silt4_wheel", Label = "Power wheel", Key = KeyCode.Y },
            new K { Id = "silt4_menu", Label = "Power menu", Key = KeyCode.R },
        };
        internal static bool Down(int i) { return InputSystem.Has(All[i].Id) ? InputSystem.Down(All[i].Id) : Input.GetKeyDown(All[i].Key); }
        internal static bool Held(int i) { return InputSystem.Has(All[i].Id) ? InputSystem.Held(All[i].Id) : Input.GetKey(All[i].Key); }
        static bool FHeld { get { return InputSystem.Has("activateDirect") && InputSystem.Held("activateDirect"); } }

        internal static SiltBody last;
        static SiltBody hold; static float holdAt; static int kind, holdSlot; static bool tapUp, latch;
        internal static void Hold(SiltBody b, int k, int s, bool menu) { if (hold != null) Stop(); hold = b; kind = k; holdSlot = s; latch = menu; holdAt = Time.unscaledTime; tapUp = b.mode == Mode.Heap && !menu; }

        static void Stop() { var b = hold; hold = null; if (b == null) return; if (kind == 0) b.EndRiver(); else if (kind == 1) b.EndSwim(); else if (kind == 2) b.EndPour(); else if (kind < 8) b.EndMorph(); else if (kind == 8 || kind == 14) b.EndDraw(); else if (kind < 11) b.EndLift(Time.unscaledTime - holdAt < .3f); else if (kind == 11) b.EndRaise(); }

        static SiltBody aim; static float aimAt; AimMark mark;
        internal static bool Aiming(SiltBody b) { return aim != null && aim == b; }
        internal static void Aim(SiltBody b) { if (aim == b) { aim = null; return; } if (b.mode == Mode.Swallow) return; aim = b; aimAt = Time.unscaledTime; }

        static LimbBehaviour Somebody(Vector2 m)
        {
            LimbBehaviour best = null; float d = float.MaxValue;
            foreach (var c in Physics2D.OverlapCircleAll(m, .12f, SandWorld.SolidMask))
            {
                var q = c.GetComponent<LimbBehaviour>(); if (q == null || q.Person == null || q.Person.GetComponent<SiltBody>() != null || q.PhysicalBehaviour.isDisintegrated) continue;
                float e = ((Vector2)c.transform.position - m).sqrMagnitude; if (e < d) { d = e; best = q; }
            }
            return best;
        }

        void Pointing(Vector2 m)
        {
            if (aim == null) return;
            var who = Somebody(m); if (mark == null) mark = AimMark.Make(aim.limbs[0].skin); mark.At(m, who != null);
            if (Input.GetMouseButtonDown(1) && Time.unscaledTime - aimAt > .15f || Time.unscaledTime - aimAt > 15f) { aim = null; return; }
            if (!Input.GetMouseButtonDown(0) || Time.unscaledTime - aimAt < .08f || who == null) return;
            var b = aim; aim = null; if (b.pick[0] > 1) b.Finish(who.Person, b.pick[0] - 2); else b.Swallow(who.transform.position);
        }

        internal static SiltBody HeapAt(Vector2 m)
        {
            var s = Nearest(m, 2.4f); if (s == null || s.mode != Mode.Heap && s.mode != Mode.Rising) return null;
            if (s.mode == Mode.Heap && (s.heap - m).sqrMagnitude < .2f) return s;
            foreach (var g in SandWorld.Get().live) if ((g.p - m).sqrMagnitude < .04f) return s;
            return null;
        }

        static SiltBody Nearest(Vector2 m, float reach)
        {
            SiltBody b = null; float d = reach * reach;
            foreach (var s in SandWorld.Men) { if (s == null) continue; float q = (s.Centre - m).sqrMagnitude; if (q < d) { d = q; b = s; } }
            return b;
        }

        void Update()
        {
            if (mark != null && aim == null) { Destroy(mark.gameObject); mark = null; }
            if (Global.main == null || SandWorld.Men.Count == 0) { Stop(); aim = null; return; }
            if (PowerMenu.Open) { if (Down(2)) PowerMenu.Toggle(null); Stop(); return; }
            if (Global.ActiveUiBlock || Global.main.GetPausedMenu()) { Stop(); return; }
            Vector2 m = Global.main.MousePosition;
            var u = SelectionController.Main != null ? SelectionController.Main.CurrentlyUnderMouse : null;
            SiltLimb l = u != null ? u.GetComponent<SiltLimb>() : null; SiltFist f = u != null ? u.GetComponent<SiltFist>() : null; SandShape sh = u != null ? u.GetComponent<SandShape>() : null; SiltHandle ha = u != null ? u.GetComponent<SiltHandle>() : null;
            if (f != null) l = f.arm;
            SiltBody here = l != null ? l.body : sh != null ? sh.body : ha != null ? ha.body : HeapAt(m), him = here != null ? here : last != null ? last : Nearest(m, 9999f);

            if (here == null && aim == null && hold == null && (PitchKeys.last != null || GlutKeys.last != null || GiftKeys.last != null || GlutKeys.Over || GiftKeys.Over)) return; if (here != null && Down(0)) { PitchKeys.last = null; GlutKeys.last = null; GiftKeys.last = null; }
            if (hold != null && latch && Time.unscaledTime - holdAt > .2f && (Down(0) || Input.GetMouseButtonDown(0) || InputSystem.Has("activateDirect") && InputSystem.Down("activateDirect"))) { Stop(); return; }
            if (aim != null) Pointing(m);
            if (u == null && here != null && here.mode == Mode.Heap && !here.Settling && hold == null && InputSystem.Has("activateDirect") && InputSystem.Down("activateDirect")) { last = here; Hold(here, here.move, 4, false); return; }
            if (Down(2) && GlutPilot.me == null) { if (here != null) PowerMenu.Toggle(here, l != null ? l.Slot : here.mode == Mode.Shape ? 3 : 5); return; }
            if (Down(1) && GlutPilot.me == null)
            {
                if (l != null) { if (l.Slot < 0) l.body.Swap(l); else PowerWheel.Show(l.body, l.Slot, l.transform); }
                else if (here != null && (here.mode == Mode.Heap || here.mode == Mode.Shape))
                {
                    var who = here; PowerWheel.Show(who, 3, null, 0f, 0, SiltBody.Forms.Length, (s, k) => { if (s == 5) { if (k == 3) who.Magnet(); else who.Toggle(); return; } if (who.mode == Mode.Heap || who.mode == Mode.Shape) who.Build(k); }, who.mode == Mode.Heap ? new[] { 5, 3, 5, 0 } : null);
                }
            }
            if (Down(0))
            {
                if (l != null) { last = l.body; if (!l.body.PutAway(l.Slot)) l.body.UseSlot(l.Slot, l, -l.transform.up); }
                else if (sh != null) sh.body.Toggle();
                else if (him != null) { last = him; if (aim != null) aim = null; else if (him.mode == Mode.Heap) { if (!him.Settling) Hold(him, him.move, 4, false); } else if (him.mode == Mode.Whole) him.AttackAt(m); }
            }
            if (hold != null && !latch && !Held(0) && !FHeld && Time.unscaledTime - holdAt > .05f)
            {
                var b = hold; bool up = tapUp && Time.unscaledTime - holdAt < .25f && b.mode == Mode.Heap; if (up) { hold = null; b.Toggle(); } else Stop();
            }
        }

        void FixedUpdate()
        {
            if (hold == null || Global.main == null || tapUp && Time.unscaledTime - holdAt < .25f) return;
            Vector2 m = Global.main.MousePosition; float dt = Time.fixedDeltaTime;
            if (kind == 0) hold.River(m, dt); else if (kind == 1) hold.Swim(m, dt); else if (kind == 2) hold.Pouring(m, holdSlot); else if (kind < 8) hold.Morph(kind - 3, m, dt); else if (kind == 8) hold.Draw(); else if (kind < 11) hold.Lift(kind == 9 ? 1 : -1, dt); else if (kind == 11) hold.Raise(m, holdSlot, dt); else if (kind == 12) hold.Quicken(m, dt); else if (kind == 14) hold.DrawFar(); else hold.Blasting(m);
        }
    }
}
