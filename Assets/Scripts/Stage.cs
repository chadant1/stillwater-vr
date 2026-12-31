using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Stillwater
{
    /// What every level has: a clock that covers your noise, a place you wake, and a way on.
    public abstract class Stage : MonoBehaviour
    {
        public static Stage Now;
        /// 0..1 while the next cover is on its way
        public float Omen { get; protected set; }
        /// something loud is hiding you
        public bool Surging { get; protected set; }
        public int deaths; public string Ended = "";
        protected float black = 1, blackT; bool leaving;
        public abstract void Logged(Marker m);
        /// Fade out and open another section.
        public void Leave(string scene) { if (!leaving) { leaving = true; StartCoroutine(Go(scene)); } }
        IEnumerator Go(string scene) { PlayerRig.I.frozen = true; blackT = 1; yield return new WaitForSeconds(1.3f); Open(scene); }
        public static void Open(string scene) { if (Application.isBatchMode) { Debug.Log("[SW] would open " + scene); return; } if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene); else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    }
    /// Whatever is in the water with you.
    public abstract class Threat : MonoBehaviour
    {
        public static Threat Now;
        public abstract Vector3 HeadPos { get; }
        public float Speed { get; protected set; }
        /// Easier mode may give it away: it is loose, and running is not yet the answer.
        public abstract bool Warns { get; }
        public virtual void Mimic(AudioClip c, float delay) { }
    }
}
