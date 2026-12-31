using UnityEngine;

namespace Stillwater
{
    /// Original, or Easier. Easier changes nothing about the creature: it only makes it give itself away (see Forewarning).
    public static class Difficulty
    {
        const string Key = "sw.easier"; static int v = -1;
        /// Original until somebody chooses otherwise; the choice is remembered on the headset. Automated tests always start on Original.
        public static bool Easier
        {
            get { if (v < 0) v = Application.isBatchMode ? 0 : PlayerPrefs.GetInt(Key, 0); return v == 1; }
            set { v = value ? 1 : 0; if (!Application.isBatchMode) { PlayerPrefs.SetInt(Key, v); PlayerPrefs.Save(); } }
        }
    }
}
