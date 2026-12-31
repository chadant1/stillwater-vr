using System.Collections.Generic;
using UnityEngine;

namespace Stillwater
{
    /// Clip banks by prefix, pooled binaural one-shots, and the room the player is standing in.
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        readonly Dictionary<string, List<AudioClip>> bank = new Dictionary<string, List<AudioClip>>();
        readonly List<AudioSource> pool = new List<AudioSource>(); int next;
        AudioReverbZone room; float decay = 1.5f, wet = -900;
        public static readonly List<string> Log = new List<string>();

        void Awake()
        {
            I = this;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio"))
            {
                string k = c.name; int u = k.LastIndexOf('_'); if (u > 0 && int.TryParse(k.Substring(u + 1), out _)) k = k.Substring(0, u);
                if (!bank.TryGetValue(k, out var l)) bank[k] = l = new List<AudioClip>(); l.Add(c);
            }
            for (int i = 0; i < 20; i++) pool.Add(Make("shot" + i, transform, 1));
            room = gameObject.AddComponent<AudioReverbZone>(); room.minDistance = 500; room.maxDistance = 600; room.reverbPreset = AudioReverbPreset.User;
        }
        public AudioClip Clip(string k) { if (bank.TryGetValue(k, out var l)) return l[Random.Range(0, l.Count)]; Debug.LogError("[SW] no sound: " + k); return null; }
        public static AudioSource Make(string n, Transform parent, float gain)
        {
            var g = new GameObject("snd " + n); g.transform.SetParent(parent, false);
            var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.dopplerLevel = 0; g.AddComponent<Binaural>().gain = gain; return s;
        }
        public AudioSource Loop(string clip, Transform parent, Vector3 local, float gain, float refDist = 1.6f)
        {
            var s = Make(clip, parent, gain); s.transform.localPosition = local; s.GetComponent<Binaural>().refDist = refDist; s.clip = Clip(clip); s.loop = true; s.Play(); return s;
        }
        public AudioSource Flat(string clip, float vol, bool loop) { var g = new GameObject("snd " + clip); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.spatialBlend = 0; s.clip = Clip(clip); s.volume = vol; s.loop = loop; s.reverbZoneMix = 0; s.Play(); return s; }
        public void Play(string clip, Vector3 p, float gain = 1, float pitch = 1, float refDist = 1.6f) => PlayClip(Clip(clip), p, gain, pitch * Random.Range(0.95f, 1.05f), refDist);
        public void PlayClip(AudioClip c, Vector3 p, float gain, float pitch, float refDist = 1.6f)
        {
            if (!c) return; if (Log.Count < 4000) Log.Add(c.name);
            var s = pool[next]; next = (next + 1) % pool.Count; for (int k = 0; k < pool.Count && s.isPlaying; k++) { s = pool[next]; next = (next + 1) % pool.Count; }
            s.transform.position = p; var b = s.GetComponent<Binaural>(); b.gain = gain; b.refDist = refDist; b.Tick(true); s.pitch = pitch; s.clip = c; s.Play();
        }
        /// Gallery slaps back in a second; the rotunda holds a sound for four.
        public static void RoomOf(Zone z, out float dec, out float level)
        {
            switch (z)
            {
                case Zone.Rotunda: dec = 4.2f; level = -650; break;
                case Zone.Gallery: dec = 1.1f; level = -500; break;
                case Zone.Entry: dec = 1.9f; level = -800; break;
                case Zone.Crawl: dec = 0.6f; level = -450; break;
                case Zone.Sluice: dec = 0.8f; level = -400; break;
                case Zone.Nave: dec = 5.2f; level = -620; break;
                case Zone.Crossing: dec = 5.8f; level = -600; break;
                case Zone.Aisle: dec = 3.0f; level = -600; break;
                case Zone.Transept: dec = 2.6f; level = -600; break;
                case Zone.Choir: dec = 3.4f; level = -650; break;
                case Zone.Porch: dec = 1.8f; level = -700; break;
                case Zone.Gap: dec = 0.5f; level = -350; break;
                case Zone.Chapel: dec = 1.2f; level = -500; break;
                default: dec = 0.9f; level = -550; break;
            }
        }
        void Update()
        {
            if (!PlayerRig.I || !LevelMap.I) return;
            RoomOf(LevelMap.I.ZoneOf(PlayerRig.I.HeadPos), out float d, out float l);
            decay = Mathf.Lerp(decay, d, Time.deltaTime * 2.5f); wet = Mathf.Lerp(wet, l, Time.deltaTime * 2.5f);
            room.decayTime = decay; room.room = (int)wet; room.roomHF = -900; room.decayHFRatio = 0.55f; room.reflections = decay < 1.4f ? 200 : -900; room.reflectionsDelay = decay < 1.4f ? 0.028f : 0.06f; room.reverb = decay < 1.4f ? -300 : 300; room.reverbDelay = 0.04f; room.diffusion = decay < 1.4f ? 45 : 100; room.density = 100;
            transform.position = PlayerRig.I.HeadPos;
        }
    }
}
