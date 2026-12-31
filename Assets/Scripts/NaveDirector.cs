using System.Collections;
using UnityEngine;

namespace Stillwater
{
    /// The Drowned Nave: the organ's breath, two bells, the rood gate, and who is standing behind you at the altar.
    public class NaveDirector : Stage
    {
        public static NaveDirector I;
        public Sexton beast; public BellRope[] ropes; public Congregation people; public Transform gate, tally; public Transform spawn; public Light towerLight, altarLight; public Renderer shaft, dome; public Renderer[] altarFlames; public Floater skullPrefab; public Vector3 organ;
        public float period = 33, chordLen = 8.6f; public int beat = 1, chords, bells; public bool gateOpen; public float Clock { get; private set; }
        float mask, under, heart, beatT, nudgeT, passT, dripT = 4, shiver, gateK, lastSting, tollT = -1, callT = -1, hums = .16f; int tolls, station, chordN; bool breathed, dying, finale, chaseOn; Vector3 cp, callAt, gate0; float cpYaw; Material domeM; AudioSource drone, deep, hum; MaterialPropertyBlock mb;

        // it keeps the order of service: up the nave, down one aisle, back, down the other
        static readonly Vector3[] Stations = { new Vector3(0, 0, -2.6f), new Vector3(0, 0, 4f), new Vector3(0, 0, 10.6f), new Vector3(-5.3f, 0, 8.6f), new Vector3(-5.3f, 0, 1.4f), new Vector3(-5.4f, 0, -5.4f), new Vector3(-9.2f, 0, -6f), new Vector3(-2.2f, 0, -6.6f), new Vector3(0, 0, 1f), new Vector3(0, 0, 10.6f), new Vector3(5.3f, 0, 8.6f), new Vector3(5.3f, 0, 2f), new Vector3(3.4f, 0, 0f), new Vector3(1.2f, 0, -3.2f), new Vector3(3.4f, 0, -6.4f), new Vector3(9f, 0, -6.2f), new Vector3(2.4f, 0, -7.2f) };

        void Awake() { I = this; Now = this; Shader.SetGlobalFloat("_SW_LampCap", 1); mb = new MaterialPropertyBlock(); NoiseBus.Mask = 0; Sfx.Log.Clear(); Votive.Snuffed = 0; FallenBell.Struck = 0; Application.targetFrameRate = XRDriver.Present ? -1 : 72; }
        void Start()
        {
            cp = spawn.position; cpYaw = spawn.eulerAngles.y; gate0 = gate.position; domeM = dome.material; Clock = -3; drone = Sfx.I.Flat("amb_drone", .26f, true); deep = Sfx.I.Flat("underwater_loop", 0, true); hum = Sfx.I.Loop("choir_hum", transform, Vector3.zero, 0, 2.6f); hum.transform.position = new Vector3(0, .1f, 4);
            foreach (var f in altarFlames) f.enabled = false; altarLight.intensity = 0; PlayerRig.I.Place(cp, cpYaw); beast.Warp(new Vector3(-2.2f, 0, -6.8f), 60); station = 7; blackT = 0;
        }
        public Vector3 NextStation(Vector3 from)
        {
            var z = LevelMap.I.ZoneOf(PlayerRig.I.HeadPos); if (beat == 1) return new Vector3(Random.Range(-2.4f, 2.4f), 0, Random.Range(-7.5f, -3.2f));
            if (beat >= 3 && Time.time > nudgeT) { nudgeT = Time.time + Random.Range(38, 62); switch (z) { case Zone.Transept: return new Vector3(-9.6f, 0, -6.2f); case Zone.Chapel: return new Vector3(9.6f, 0, -6.2f); case Zone.Crossing: return new Vector3(-1.2f, 0, -5.4f); case Zone.Aisle: return new Vector3(PlayerRig.I.HeadPos.x > 0 ? 5.3f : -5.3f, 0, PlayerRig.I.HeadPos.z); } }
            station = (station + 1) % Stations.Length; return Stations[station];
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); var P = PlayerRig.I; var L = LevelMap.I; if (!P || !L) return; Organ(dt, P, L); Bells(dt); Beats(dt, P, L); Drips(dt, P, L);
            if (gateOpen && gateK < 1) { gateK = Mathf.MoveTowards(gateK, 1, dt / 6.5f); gate.position = gate0 + Vector3.up * (gateK * 2.55f) + Random.insideUnitSphere * (gateK < 1 ? .005f : 0); WaterSim.I.Drop(L.Surface(gate0), .4f, Random.Range(-.010f, .010f)); if (gateK > .6f) L.gateClosed = false; }
            black = Mathf.MoveTowards(black, blackT, dt / (blackT > black ? .7f : 2.2f)); under = Mathf.MoveTowards(under, P.HeadPos.y < L.waterY + .01f ? 1 : 0, dt * 6); float inStone = L.Stone(P.HeadPos) > .04f ? 1 : 0; domeM.SetFloat("_Black", Mathf.Max(black, inStone)); domeM.SetFloat("_Under", under); domeM.SetFloat("_Vig", P.vignette); dome.enabled = black > .001f || under > .001f || P.vignette > .01f || inStone > 0; deep.volume = under * .9f;
            hum.GetComponent<Binaural>().gain = Mathf.MoveTowards(hum.GetComponent<Binaural>().gain, people.mood == Congregation.Mood.Gone || finale ? 0 : hums * (1 - .8f * mask), dt * (people.mood == Congregation.Mood.Gone ? 2 : .1f));
            float fear = beast.isActiveAndEnabled && beast.state != Sexton.S.Barred ? Mathf.Clamp01(1 - Vector3.Distance(beast.transform.position, P.Feet) / 5f) : 0; heart -= dt * Mathf.Lerp(.7f, 1.6f, fear); if (fear > .15f && heart <= 0 && !dying) { heart = 1; Sfx.I.Play("heartbeat", P.HeadPos + Vector3.down * .3f, .5f * fear); P.RumbleBoth(.15f * fear); }
        }
        /// It breathes in, and then it covers you.
        void Organ(float dt, PlayerRig P, LevelMap L)
        {
            if (finale) { Omen = 0; mask = Mathf.MoveTowards(mask, 0, dt); NoiseBus.Mask = mask; Surging = false; return; }
            Clock += dt; float c = Clock - 14; int n = Mathf.FloorToInt(c / period); float u = c - n * period; bool on = c >= 0 && u < chordLen, omen = c > -3.2f && (c < 0 || u > period - 3.2f); Omen = Mathf.MoveTowards(Omen, omen ? 1 : 0, dt * 1.2f);
            if (omen && !breathed) { breathed = true; Sfx.I.Play("organ_breath", organ, 1.5f, 1, 9); } if (omen) P.RumbleBoth(.05f + .12f * Omen);
            if (on && !Surging) { chords++; breathed = false; Sfx.I.PlayClip(Sfx.I.Clip("organ_chord"), organ, 1.8f, chordN++ % 3 == 2 ? .84f : 1, 12); }
            Surging = on; mask = Mathf.MoveTowards(mask, on ? 1 : 0, dt * (on ? 1.8f : .8f)); NoiseBus.Mask = mask * mask * (3 - 2 * mask); towerLight.intensity = 6.5f + 1.2f * Mathf.PerlinNoise(Time.time * .3f, 2) + 2.5f * mask; mb.SetFloat("_Amount", .75f + .25f * mask); shaft.SetPropertyBlock(mb);
            if (mask > .2f) { WaterSim.I.agitation = Mathf.Max(WaterSim.I.agitation, .5f * mask); shiver -= dt; if (shiver <= 0) { shiver = .035f; Vector3 a = P.HeadPos + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f)); if (L.Stone(a) < -.1f) WaterSim.I.Drop(a, .16f, Random.Range(-.006f, .006f) * mask); } P.RumbleBoth(.05f * mask); }      // the whole floor of water shivers
        }
        void Bells(float dt)
        {
            if (tollT > 0) { tollT -= dt; if (tollT <= 0 && tolls > 0) { tolls--; tollT = 2.7f; Sfx.I.Play("bell_toll", new Vector3(0, 8, -6.3f), 1.7f, bells == 2 ? .84f : 1, 9); for (int i = 0; i < 5; i++) WaterSim.I.Drop(new Vector3(Random.Range(-2.5f, 2.5f), 0, -6.3f + Random.Range(-2f, 2f)), .3f, .02f); PlayerRig.I.RumbleBoth(.35f); } }
            if (callT > 0) { callT -= dt; if (callT <= 0) beast.Called(callAt); }
        }
        public void Rung(BellRope r)
        {
            bells++; tolls = 3; tollT = .5f; beat = 3 + bells; beatT = 0; float d = Vector3.Distance(beast.transform.position, r.transform.position); callAt = r.transform.position; callT = Mathf.Lerp(5f, 2f, Mathf.InverseLerp(4, 11, d)); beast.alert = Mathf.Min(beast.alert, .5f);
            if (bells == 1) { people.mood = Congregation.Mood.Watching; hums = .42f; } else { people.mood = Congregation.Mood.Gone; hums = 0; StartCoroutine(Raise()); beast.speedMul = 1.12f; }
        }
        IEnumerator Raise() { yield return new WaitForSeconds(9.5f); gateOpen = true; Sfx.I.Play("gate_grind", gate0, 1.5f, 1.1f, 5); yield return new WaitForSeconds(3.5f); beast.Called(new Vector3(0, 0, -7.6f)); }
        void Beats(float dt, PlayerRig P, LevelMap L)
        {
            Zone z = L.ZoneOf(P.HeadPos); Vector3 h = P.HeadPos; beatT += dt; if (dying || finale) return;
            if (beat == 1 && h.z < 14.2f) { beat = 2; beatT = 0; beast.Send(new Vector3(0, 0, -2.5f), new Vector3(0, 0, 4f), new Vector3(0, 0, 9.9f), new Vector3(-3.4f, 0, 8.9f), new Vector3(-5.3f, 0, 7f), new Vector3(-5.3f, 0, 0f)); station = 4; }        // the candles go out in a line, towards you
            if (beat == 2 && h.z < 8.2f && beatT > 6) { beat = 3; beatT = 0; nudgeT = Time.time + 30; }
            if ((beat == 3 || beat == 4) && beast.brushes == 0 && Time.time > passT && h.z < 7.4f && beatT > 2 && P.Depth > 1 && z != Zone.Gap && beast.state == Sexton.S.Rounds) { passT = Time.time + 11; Vector3 a = h, d = h - beast.transform.position; d.y = 0; d.Normalize(); beast.Send(a - d * 1.2f + Vector3.Cross(Vector3.up, d) * .45f, a + d * 1.4f + Vector3.Cross(Vector3.up, d) * .4f, new Vector3(h.x > 3 ? 5.3f : h.x < -3 ? -5.3f : 0, 0, h.z > 3 ? -1.5f : 9f)); }     // until it has gone by you once, it keeps coming to see
            if (beat >= 5 && gateOpen && !L.gateClosed && !chaseOn && z == Zone.Crossing && Mathf.Abs(h.x) < 3f)
            {
                chaseOn = true; beat = 6; float d = Vector3.Distance(beast.transform.position, P.Feet); bool ahead = beast.transform.position.z < h.z - .3f; if (d < 5 || d > 9 || ahead) beast.Warp(new Vector3(h.x > 0 ? -.4f : .4f, 0, h.z + 6.8f), 180); beast.chase = true; Sfx.I.Play("sexton_cry", beast.HeadPos, 1, .85f, 5); Sfx.I.Flat("sting", .5f, false);
            }
        }
        public override void Logged(Marker m) { if (m.final) { StartCoroutine(Finale(m)); return; } cp = m.spawn; cpYaw = m.spawnYaw; }
        public void Hunted() { if (Time.time > lastSting) { lastSting = Time.time + 20; Sfx.I.Flat("sting", .26f, false); } }
        public void Taken() { if (!dying) StartCoroutine(Die()); }
        void Drips(float dt, PlayerRig P, LevelMap L)
        {
            dripT -= dt; if (dripT > 0) return; dripT = Random.Range(1.6f, 4.5f); Vector3 a = P.HeadPos + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)); if (L.Stone(a) > -.1f || L.Depth(a) < .02f) return; float h = L.Ceil(a) - L.waterY; if (h > 9) return; Fx.Drip(L.Surface(a), h); StartCoroutine(Land(L.Surface(a), Mathf.Sqrt(2 * h / 9.8f)));
        }
        IEnumerator Land(Vector3 a, float t) { yield return new WaitForSeconds(t * .93f); Sfx.I.Play("drip", a, .4f, .9f, 2); WaterSim.I.Splash(a, .09f, -.05f); }

        IEnumerator Die()
        {
            dying = true; deaths++; var L = LevelMap.I; var P = PlayerRig.I; float y0 = L.waterY, t = 0; yield return new WaitForSeconds(1.35f); float top = P.HeadPos.y + .5f; P.underAllowed = true; while (t < 1) { t += Time.deltaTime / 1.1f; L.waterY = Mathf.Lerp(y0, top, t * t); yield return null; } blackT = 1; yield return new WaitForSeconds(2.6f);
            L.waterY = y0; chaseOn = false; callT = -1; Vector3 far = cp.x < -10 ? new Vector3(5.3f, 0, 6) : cp.x > 10 ? new Vector3(-5.3f, 0, 6) : new Vector3(-.5f, 0, -6.6f); beast.Warp(far, 0); beast.floorAlert = 0; Lantern.I.Restore(); P.underAllowed = false; P.s.crouch = false; if (P.desk != null) P.desk.crouch = false; P.Place(cp, cpYaw); if (StonePouch.I.count < 3) StonePouch.I.count = 3; nudgeT = Time.time + 25;
            var s = Instantiate(skullPrefab, tally.position + new Vector3((deaths - 1) % 5 * .21f, .06f, -(deaths - 1) / 5 * .22f), Quaternion.Euler(0, 180 + Random.Range(-20, 20), 0)); s.gameObject.SetActive(true); s.mode = Floater.Mode.Rest; yield return new WaitForSeconds(.8f); P.frozen = false; blackT = 0; dying = false;
        }
        IEnumerator Finale(Marker m)
        {
            Ended = "altar"; finale = true; var P = PlayerRig.I; float t = 0; foreach (var f in altarFlames) f.enabled = true; Sfx.I.Play("lantern_strike", altarLight.transform.position, .6f); while (t < 1) { t += Time.deltaTime / 2.2f; altarLight.intensity = 5 * t * (.85f + .15f * Mathf.PerlinNoise(Time.time * 7, 0)); yield return null; }
            yield return new WaitForSeconds(3.2f); beast.state = Sexton.S.Dormant; yield return new WaitForSeconds(1.2f); t = 0; while (t < 1) { t += Time.deltaTime / .3f; altarLight.intensity = 5 * (1 - t); yield return null; } foreach (var f in altarFlames) f.enabled = false; Lantern.I.lit = false; Sfx.I.Play("candle_out", altarLight.transform.position, .8f); beast.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.6f); for (int i = 0; i < 4; i++) { Sfx.I.Play("wade_slow", new Vector3(-1.2f + .8f * i, 0, -11.4f), .35f, .8f, 2); yield return new WaitForSeconds(.55f); } people.Gather(m.transform.position); yield return new WaitForSeconds(.8f); Sfx.I.Play("organ_breath", organ, 1.6f, .9f, 9); yield return new WaitForSeconds(3.0f);      // everyone breathes in
            Lantern.I.lit = true; t = 0; while (t < 5.5f) { t += Time.deltaTime; altarLight.intensity = 2.6f * Mathf.Clamp01(t * 2) * (.8f + .2f * Mathf.PerlinNoise(Time.time * 6, 3)); if (t > .2f) foreach (var f in altarFlames) f.enabled = true; yield return null; }
            Sfx.I.Play("choir_hum", new Vector3(0, .8f, -12.6f), 1.2f, 1, 3); yield return new WaitForSeconds(2.5f); blackT = 1; Ended = "complete"; yield return new WaitForSeconds(6); Open("BoneCisterns");
        }
    }
}
