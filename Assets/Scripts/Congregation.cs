using UnityEngine;

namespace Stillwater
{
    /// The people in the pews. They do not move. They have moved.
    public class Congregation : MonoBehaviour
    {
        public enum Mood { Praying, Watching, Gone, Gathered }
        public Transform[] people; public Mood mood; float[] home; int moved; public int Moved => moved;
        void Start() { home = new float[people.Length]; for (int i = 0; i < people.Length; i++) home[i] = people[i].eulerAngles.y; }
        static bool Seen(Vector3 a) { var P = PlayerRig.I; Vector3 d = a - P.HeadPos; return Vector3.Dot(d.normalized, P.HeadFwd) > .42f; }
        void Update()
        {
            var P = PlayerRig.I; if (!P || mood == Mood.Gathered || mood == Mood.Praying) return;
            for (int i = 0; i < people.Length; i++)
            {
                var t = people[i]; if (!t.gameObject.activeSelf || Seen(t.position)) continue; if (mood == Mood.Gone) { t.gameObject.SetActive(false); moved++; continue; }
                Vector3 d = P.HeadPos - t.position; float y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; if (Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, y)) > 6) { t.rotation = Quaternion.Euler(4, y, 0); moved++; }
            }
        }
        /// On the steps behind whoever is at the altar.
        public void Gather(Vector3 altar)
        {
            mood = Mood.Gathered; int n = people.Length; for (int i = 0; i < n; i++)
            {
                int row = i / 5, c = i % 5; Vector3 p = new Vector3(-1.9f + .95f * c + (row % 2 == 0 ? 0 : .35f), 0, -11.7f + row * .62f); float fl = LevelMap.I.Floor(p); p.y = fl + 1.50f + .07f * Mathf.Sin(i * 2.3f); if (i == 2) { p = new Vector3(.22f, LevelMap.I.Floor(new Vector3(0, 0, -13.1f)) + 1.52f, -13.05f); }
                Vector3 d = altar - p; people[i].gameObject.SetActive(true); people[i].SetPositionAndRotation(p, Quaternion.Euler(5, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0));
            }
        }
    }
}
