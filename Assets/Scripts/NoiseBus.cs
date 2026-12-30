using System;
using UnityEngine;

namespace Stillwater
{
    /// The one rule of the game: everything that disturbs air or water goes through here, and so does what hides it.
    public static class NoiseBus
    {
        /// 0 = dead quiet, 1 = the storm drain is roaring.
        public static float Mask;
        /// position, loudness 0..1, was it the player's doing
        public static event Action<Vector3, float, bool> Heard;
        /// Last thing the player let slip, for the wrist gauge.
        public static float PlayerPeak;
        public static void Reset() { Mask = 0; PlayerPeak = 0; Heard = null; }
        public static void Emit(Vector3 p, float loud, bool player = true)
        {
            if (player) PlayerPeak = Mathf.Max(PlayerPeak, loud);
            Heard?.Invoke(p, loud, player);
        }
        /// What is left of a sound by the time it reaches a listener.
        public static float Perceived(Vector3 from, Vector3 to, float loud)
        {
            float d = Vector3.Distance(from, to), through = LevelMap.I && LevelMap.I.Sight(from, to) ? 1f : 0.55f;
            return loud * through / (1 + d * d / 30f) * (1 - 0.94f * Mask);
        }
    }
}
