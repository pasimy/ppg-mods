
using System.Collections.Generic;
using UnityEngine;

namespace SiltMod
{
    public class Foley : MonoBehaviour
    {
        static Foley me; readonly List<AudioSource> voices = new List<AudioSource>(); int at; const int Rate = 22050;
        static readonly Dictionary<string, AudioClip[]> known = new Dictionary<string, AudioClip[]>(); static readonly Dictionary<string, int> last = new Dictionary<string, int>();
        static Foley Me
        {
            get
            {
                if (me != null) return me; me = new GameObject("Anomaly foley", typeof(Optout)).AddComponent<Foley>();
                for (int i = 0; i < 10; i++) { var a = me.gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; if (Global.main != null) Global.main.AddAudioSource(a); me.voices.Add(a); }
                return me;
            }
        }

        static AudioClip[] Clean(AudioClip[] a) { var L = new List<AudioClip>(); if (a != null) foreach (var c in a) if (c != null) L.Add(c); return L.Count > 0 ? L.ToArray() : null; }
        static AudioClip[] Of(string like, int which) { var p = ModAPI.FindPhysicalProperties(like); if (p == null) return null; var a = Clean(which == 0 ? p.HardImpact : which == 1 ? p.SoftImpact : p.StabSound); return a ?? (which == 1 ? Clean(p.HardImpact) : null); }
        static AudioClip[] Shot() { var s = ModAPI.FindSpawnable("Pistol"); if (s == null || s.Prefab == null) return null; var g = s.Prefab.GetComponent<FirearmBehaviour>(); return g != null ? Clean(g.ShotSounds) : null; }

        internal static void Play(string kind, float vol, float pitch = 1f, PersonBehaviour who = null)
        {
            AudioClip[] c; if (!known.TryGetValue(kind, out c) || c == null || c[0] == null) { c = Find(kind, who); if (c == null) c = Make(kind); if (c == null) return; if (kind != "bone" && kind != "tear" || who != null) known[kind] = c; }
            int i = Random.Range(0, c.Length), w; if (c.Length > 1 && last.TryGetValue(kind, out w) && w == i) i = (i + 1) % c.Length; last[kind] = i;
            var m = Me; m.at = (m.at + 1) % m.voices.Count; var a = m.voices[m.at]; if (a == null) return; a.Stop(); a.pitch = pitch * Random.Range(.94f, 1.06f) * Mathf.Clamp(Time.timeScale, .25f, 1f); a.PlayOneShot(c[i], vol);
        }
        static AudioClip[] Find(string k, PersonBehaviour who)
        {
            switch (k)
            {
                case "flesh": return Of("Human", 0); case "soft": return Of("Human", 1); case "stab": return Of("Human", 2); case "bone": return who != null ? Clean(who.BoneBreakClips) : null; case "tear": return who != null ? Clean(who.DismembermentClips) : null; case "shot": return Shot();
                case "metal": return Of("Metal", 0); case "stone": return Of("Concrete", 0); case "wood": return Of("Wood", 0); case "glass": return Of("Glass", 0); case "tap-metal": return Of("Metal", 1); case "tap-stone": return Of("Concrete", 1); case "tap-wood": return Of("Wood", 1); case "tap-glass": return Of("Glass", 1);
            }
            return null;
        }


        static AudioClip[] Make(string k)
        {
            int n = k == "drone" || k == "wind" ? 1 : 3; var a = new AudioClip[n]; for (int i = 0; i < n; i++) { var d = Wave(k, i); a[i] = AudioClip.Create("Anomaly " + k, d.Length, 1, Rate, false); a[i].SetData(d, 0); } return a;
        }
        static float[] Wave(string k, int v)
        {
            float len = k == "drone" ? 4.5f : k == "wind" ? 3.2f : k == "boom" ? .7f : k == "whoosh" ? .28f : k == "back" ? .6f : k == "crackle" ? .22f : k == "creak" ? .16f : k == "shot" ? .6f : .2f; int n = (int)(Rate * len); var d = new float[n]; var r = new System.Random(v * 77 + k.Length * 13 + k[0]); float lo = 0f, lo2 = 0f, ph = 0f, click = 0f, top = .001f;
            for (int i = 0; i < n; i++)
            {
                float q = i / (float)n, t = i / (float)Rate, w = (float)r.NextDouble() * 2f - 1f, o;
                switch (k)
                {
                    case "boom": ph += (36f + v * 2f + 46f * Mathf.Exp(-t * 55f)) / Rate * 6.2832f; lo += (w - lo) * .05f; o = Mathf.Sin(ph) * Mathf.Exp(-t * 7f) + lo * 2.4f * Mathf.Exp(-t * 16f); break;
                    case "whoosh": lo += (w - lo) * (.05f + .16f * Mathf.Sin(q * Mathf.PI)); lo2 += (lo - lo2) * .03f; o = (lo - lo2) * Mathf.Pow(Mathf.Sin(q * Mathf.PI), 2f); break;
                    case "back": lo += (w - lo) * (.03f + .16f * q); lo2 += (lo - lo2) * .02f; o = (lo - lo2) * Mathf.Pow(q, 2.4f) * Mathf.Min(1f, (1f - q) * 26f); break;
                    case "crackle": if (r.NextDouble() < .012) click = (float)r.NextDouble(); click *= .93f; lo += (w - lo) * .35f; o = lo * click * Mathf.Sin(q * Mathf.PI); break;
                    case "creak": if (r.NextDouble() < .006) click = (float)r.NextDouble(); click *= .86f; o = (w - lo) * click; lo += (w - lo) * .5f; break;
                    case "drone": lo += (w - lo) * .012f; lo2 += (lo - lo2) * .012f; o = lo2 * (1f + .3f * Mathf.Sin(t * 5f)) * Mathf.Min(1f, q * 4f) * Mathf.Min(1f, (1f - q) * 3f); break;
                    case "wind": lo += (w - lo) * (.045f + .025f * Mathf.Sin(t * 3.1f)); lo2 += (lo - lo2) * .01f; o = (lo - lo2) * Mathf.Min(1f, q * 5f) * Mathf.Min(1f, (1f - q) * 4f); break;
                    case "shot": lo += (w - lo) * Mathf.Lerp(.7f, .04f, Mathf.Min(1f, t * 8f)); o = lo * Mathf.Exp(-t * 9f); break;
                    default: lo += (w - lo) * (k == "glass" || k == "tap-glass" || k == "metal" ? .6f : k == "bone" || k == "wood" ? .3f : .1f); o = lo * Mathf.Exp(-t * 26f); break;
                }
                d[i] = o * Mathf.Min(1f, i / 40f); top = Mathf.Max(top, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] *= .85f / top; return d;
        }
    }
}
