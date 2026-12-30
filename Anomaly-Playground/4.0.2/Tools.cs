
using UnityEngine;

namespace SiltMod
{
    public class SiltPourTool : ToolBehaviour
    {
        const int Limit = 4600; static float saidAt = -99f; Vector2 was;
        public override bool UsesEmptyDrag { get { return true; } }
        internal static bool Blocked { get { return Global.main == null || Global.ActiveUiBlock || Global.main.UILock || Global.main.GetPausedMenu(); } }
        public override void OnToolChosen() { }
        public override void OnToolUnchosen() { }
        public override void OnSelect() { if (Global.main != null) was = Global.main.MousePosition; }
        public override void OnHold() { }
        public override void OnDeselect() { }
        public override void OnFixedHold()
        {
            if (Blocked) return;
            var w = SandWorld.Get(); Vector2 m = Global.main.MousePosition, v = (m - was) / Time.fixedDeltaTime * .12f; if (v.sqrMagnitude > 25f) v = v.normalized * 5f;
            for (int i = 0; i < 3; i++)
            {
                if (w.live.Count >= Limit) { if (Time.unscaledTime - saidAt > 4f) { saidAt = Time.unscaledTime; ModAPI.Notify("That is all the sand the map can hold. Clean some up first"); } break; }
                w.Spawn(Vector2.Lerp(was, m, (i + 1) / 3f) + Random.insideUnitCircle * .09f, v + new Vector2(Random.Range(-.4f, .4f), Random.Range(-1.6f, -.6f)), 4f, SandGrid.Tone(Random.Range(3, 11)), null);
            }
            was = m;
        }
    }

    public class SiltSweepTool : ToolBehaviour
    {
        public override bool UsesEmptyDrag { get { return true; } }
        public override void OnToolChosen() { }
        public override void OnToolUnchosen() { }
        public override void OnSelect() { }
        public override void OnHold() { }
        public override void OnDeselect() { }
        public override void OnFixedHold() { if (!SiltPourTool.Blocked) { SandWorld.Get().Sweep(Global.main.MousePosition, .4f); WaterField.Sweep(Global.main.MousePosition, .4f); } }
    }
}
