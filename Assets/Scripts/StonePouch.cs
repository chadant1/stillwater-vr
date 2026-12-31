using UnityEngine;

namespace Stillwater
{
    /// Belt satchel of limestone pebbles.
    public class StonePouch : MonoBehaviour
    {
        public static StonePouch I; public int count = 6; public Floater prefab; public Renderer[] show;
        void Awake() { I = this; }
        void Update()
        {
            var P = PlayerRig.I; if (!P || count <= 0) return;
            for (int i = 0; i < 2; i++) if (P.gripDown[i] && P.holding[i] == null && Vector3.Distance(P.hands[i].position, P.BodyPoint(PlayerRig.StoneRest)) < .17f && !Lantern.I.Claims(P.hands[i].position, Vector3.Distance(P.hands[i].position, P.BodyPoint(PlayerRig.StoneRest))))
                { count--; var f = Instantiate(prefab, P.hands[i].position, Random.rotation); f.gameObject.SetActive(true); f.Grab(i); P.Rumble(i, .25f); for (int k = 0; k < show.Length; k++) show[k].enabled = k < count; }
        }
    }
}
