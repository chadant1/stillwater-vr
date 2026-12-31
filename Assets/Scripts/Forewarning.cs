using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Easier mode. The Dredged rattles as it comes near: three dry shakes, felt in the hands as well, quicker the closer it is.
    /// One long breath out means it has gone. It hears, feels and moves exactly as in the original mode.
    public class Forewarning : MonoBehaviour
    {
        public static Forewarning I;
        public float near = 8, close = 5.5f;                    // metres it would have to travel to reach you
        /// 0 nothing, 1 it is near: shut the lamp, 2 it is close: stand still
        public int Level { get; private set; }
        public float Reach { get; private set; } = 99;
        /// The speakers are carrying a warning, so the microphone should not mistake it for the player.
        public bool Sounding => Time.time < soundT;
        readonly List<Vector3> path = new List<Vector3>(); float next, check, soundT, buzz = 9, buzzAmp, buzzSide, held, demo; bool switched; Vector3 demoAt;

        void Awake() { I = this; }
        public void Choose(bool easier, Vector3 at)
        {
            Difficulty.Easier = easier; Sfx.I.Play("marker_chime", at, .35f, easier ? 1.15f : .8f); PlayerRig.I.RumbleBoth(.5f); Level = 0; next = 0; demo = easier ? .9f : 0; demoAt = at;      // so you know the sound when it matters
        }
        void Update()
        {
            var P = PlayerRig.I; if (!P || !LevelMap.I) return; float dt = Mathf.Min(Time.deltaTime, .05f);
            if (P.s.mode && !P.frozen) { held += dt; if (!switched) P.Rumble(0, .12f); if (held > 1.2f && !switched) { switched = true; Choose(!Difficulty.Easier, P.HeadPos + P.HeadFwd * .7f); } } else { held = 0; switched = false; }
            if (demo > 0) { demo -= dt; if (demo <= 0) Rattle(P, demoAt, .8f, .6f); }
            Buzz(P, dt); if (!Difficulty.Easier) { Level = 0; return; }
            var B = Dredged.I; bool on = B && B.isActiveAndEnabled && !B.chase && !P.frozen && B.state != Dredged.S.Grab && B.state != Dredged.S.Jammed && B.state != Dredged.S.Dormant;      // in the last chase the answer is to run
            if (!on) { Level = 0; next = check = 0; Reach = 99; return; }
            check -= dt; if (check <= 0) { check = .3f; Reach = Distance(B.transform.position, P.HeadPos); }
            int was = Level; Level = Reach < close + (was == 2 ? .6f : 0) ? 2 : Reach < near + (was > 0 ? 1.2f : 0) ? 1 : 0;
            if (Level == 0) { if (was > 0) { next = 0; soundT = Time.time + 2.6f; Sfx.I.Play("dredged_ebb", B.HeadPos, 1, 1, 4); } return; }
            next -= dt; if (Level > was) next = 0; if (next > 0) return;
            float k = Mathf.InverseLerp(near, 1.5f, Reach); next = Mathf.Lerp(2.6f, 1.15f, k); Rattle(P, B.HeadPos, Mathf.Lerp(.8f, 1.1f, k), k);
        }
        /// How far it has to come. A wall between you counts for what it is worth.
        float Distance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0; float d = Vector3.Distance(a, b); if (d > near + 1.5f || LevelMap.I.Sight(a, b)) return d;
            if (!PathGrid.Find(a, b, .3f, path)) return 99; float s = 0; for (int i = 1; i < path.Count; i++) s += Vector3.Distance(path[i - 1], path[i]); return Mathf.Max(s, d);
        }
        void Rattle(PlayerRig P, Vector3 at, float gain, float k)
        {
            Sfx.I.Play("dredged_rattle", at, gain, Mathf.Lerp(.9f, 1.1f, k), 3.5f); soundT = Time.time + 1.1f; buzz = 0; buzzAmp = Mathf.Lerp(.25f, .6f, k); Vector3 to = P.cam.transform.InverseTransformPoint(at); to.y = 0; buzzSide = to.sqrMagnitude > .01f ? to.normalized.x : 0;
        }
        /// the same three shakes in the palms, stronger on the side it is on
        void Buzz(PlayerRig P, float dt)
        {
            if (buzz > .80f) return; buzz += dt; if (buzz % .28f > .16f) return; P.Rumble(0, buzzAmp * Mathf.Clamp(.65f - .5f * buzzSide, .2f, 1)); P.Rumble(1, buzzAmp * Mathf.Clamp(.65f + .5f * buzzSide, .2f, 1));
        }
    }
}
