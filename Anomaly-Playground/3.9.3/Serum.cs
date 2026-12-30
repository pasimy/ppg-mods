
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class RegenSyringe : SyringeBehaviour { public override string GetLiquidID() { return RegenSerum.ID; } }

    public class RegenSerum : Liquid
    {
        internal const string ID = "TIMESTOP REGENERATION";
        public RegenSerum() { Color = new Color(.56f, .82f, .42f); }
        internal static void Ready() { if (!HasID(ID)) Register(ID, new RegenSerum()); }
        public override string GetDisplayName() { return "Regeneration serum"; }
        public override void OnEnterLimb(LimbBehaviour l) { }
        public override void OnEnterContainer(BloodContainer c) { }
        public override void OnExitContainer(BloodContainer c) { }
        public override void OnUpdate(BloodContainer c)
        {
            float n = c.GetAmount(this); if (n < .015f) return; c.RemoveLiquid(this, n);
            var meat = c.GetComponent<Leftover>(); if (meat != null) { Grow(meat); return; }
            var b = c as CirculationBehaviour; if (b == null || b.Limb == null || b.Limb.Person == null) return; var p = b.Limb.Person; if (p.GetComponent<SiltBody>() != null || p.GetComponent<Sprout>() != null) return;
            if (!Flesh.Of(p).Joined(b.Limb)) { Grow(b.Limb); return; }
            var h = p.GetComponent<Healing>(); if (h == null) { p.gameObject.AddComponent<Healing>(); ModAPI.Notify("He heals by himself now, for good"); } else h.once = false;
        }
        internal static void Grow(Leftover meat) { if (meat.taken) return; var all = meat.Piece(); all.Remove(meat); all.Insert(0, meat); if (Sprout.From(all, meat.looks, meat.kind, meat.size)) { Say(); foreach (var o in all) o.taken = true; } }
        internal static void Grow(LimbBehaviour q) { var p = q.Person; if (p == null || p.GetComponent<SiltBody>() != null || p.GetComponent<Sprout>() != null) return; var f = Flesh.Of(p); var looks = Leftover.Looks(p); var o = f.Drop(q); if (o == null) return; o.looks = looks; Grow(o); }
        static void Say() { ModAPI.Notify("Something is growing out of it"); }
    }

    public class Healing : MonoBehaviour
    {
        PersonBehaviour who; Flesh flesh; int tick, up; internal bool once; internal static float Speed = 1.25f; internal static bool Keep;
        void FixedUpdate()
        {
            if (Clock.Halt) return;
            if (who == null) { who = GetComponent<PersonBehaviour>(); if (who == null) return; flesh = Flesh.Of(who); } float dt = Time.fixedDeltaTime; tick++;
            flesh.Mend(dt, Speed, l => true); who.PainLevel = Mathf.Max(0f, who.PainLevel - dt * .2f); bool whole = flesh.Whole; if (!whole && tick % 20 == 0) flesh.Renew(l => true);
            if (whole && tick % 25 == 0 && (!who.IsAlive() || who.Braindead)) { flesh.Wake(); up = 0; } up = whole && flesh.Healed && who.IsAlive() && !who.Braindead ? up + 1 : 0; if (once && up > 60) { flesh.Unpin(); ModAPI.Notify("A second one, alive"); once = false; if (!Keep) Destroy(this); }
        }
    }
}
