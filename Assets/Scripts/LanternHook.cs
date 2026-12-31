using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// An iron hook. Let go of the lantern beside it and it hangs there, leaving you both hands and nothing to see by where you are going.
    public class LanternHook : MonoBehaviour
    {
        static readonly List<LanternHook> All = new List<LanternHook>(); public Transform tip;
        void OnEnable() { All.Add(this); } void OnDisable() { All.Remove(this); }
        public static Transform Near(Vector3 p) { foreach (var h in All) if (Vector3.Distance(h.tip.position, p) < .34f) return h.tip; return null; }
    }
}
