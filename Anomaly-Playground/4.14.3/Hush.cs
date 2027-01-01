
using UnityEngine;

namespace SiltMod
{
    public class SandHush : MonoBehaviour
    {
        static SandHush me; AudioSource a; float want, at, wander; const int Rate = 22050;
        internal static void Flow(float k) { if (me == null) { me = new GameObject("Anomaly sand rush", typeof(Optout)).AddComponent<SandHush>(); me.Ready(); } me.want = Mathf.Max(me.want, k); me.at = Time.time; if (!me.a.isPlaying) me.a.Play(); }
        void Ready() { var d = Wave(); var c = AudioClip.Create("Anomaly sand rush", d.Length, 1, Rate, false); c.SetData(d, 0); a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; a.loop = true; a.clip = c; a.volume = 0f; if (Global.main != null) Global.main.AddAudioSource(a); }
        void Update()
        {
            if (Time.time - at > .15f) want = 0f; float to = want * .3f; a.volume = Mathf.MoveTowards(a.volume, to, Time.deltaTime * (to > a.volume ? .5f : .35f)); wander = Mathf.Lerp(wander, Mathf.PerlinNoise(Time.time * .4f, 3f) - .5f, Time.deltaTime * 2f); a.pitch = (.92f + wander * .16f) * Mathf.Clamp(Time.timeScale, .25f, 1f); if (want <= 0f && a.volume <= 0f && a.isPlaying) a.Stop();
        }
        internal static float[] Wave()
        {
            int n = Rate * 4, x = Rate / 2; var r = new System.Random(41); var o = new float[n + x]; float hi = 0f, lo = 0f, deep = 0f, tick = 0f, top = .001f;
            for (int i = 0; i < o.Length; i++)
            {
                float w = (float)r.NextDouble() * 2f - 1f; if (r.NextDouble() < 260.0 / Rate) { float z = (float)r.NextDouble(); tick = Mathf.Max(tick, z * z * z); } tick *= .9f;
                float s = w * (.32f + tick * 1.5f); hi += (s - hi) * .3f; lo += (hi - lo) * .11f; deep += (w - deep) * .02f; float t = i / (float)n * 6.2832f; o[i] = ((hi - lo) + deep * .35f) * (.8f + .12f * Mathf.Sin(t * 2f) + .08f * Mathf.Sin(t * 5f + 1f));
            }
            var d = new float[n]; for (int i = 0; i < n; i++) { float k = i < x ? i / (float)x : 1f; d[i] = i < x ? o[i] * Mathf.Sqrt(k) + o[n + i] * Mathf.Sqrt(1f - k) : o[i]; top = Mathf.Max(top, Mathf.Abs(d[i])); } for (int i = 0; i < n; i++) d[i] *= .8f / top; return d;
        }
        void OnDestroy() { if (me == this) me = null; }
    }
}
