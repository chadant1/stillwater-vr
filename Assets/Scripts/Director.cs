using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Stillwater
{
    /// Storm clock, rising water, the six beats, death and the way out.
    public class Director : MonoBehaviour
    {
        public static Director I;
        public Dredged beast; public Dredged[] sleepers; public Valve valve; public Transform gate; public Light drainLight, beaconLight; public Renderer[] fall; public Renderer beaconFlame, shaft; public Renderer dome; public Transform spawn; public Floater skullPrefab; public Transform tally; public Marker entryMarker;
        public float period = 30, surgeLen = 8, risePerSurge = .022f, riseMax = .26f;
        float softT, firstLook = 1; bool passDone; public float Clock { get; private set; } public float Omen { get; private set; } public bool Surging { get; private set; } public bool drained, valveOpen; public int beat = 1, deaths, surges; public string Ended = "";
        float surge, level, drainY, flash, dripT, black = 1, blackT, under, passT, nudgeT, beatT, heart; bool omenPlayed, dying, passSent, doorSent, chaseOn, finale; Vector3 cp; float cpYaw; AudioSource roar, roar2, drone, deep, drain; MaterialPropertyBlock mb; Vector3 gate0; float gateK; Material domeM; float lastSeen;

        void Awake() { I = this; mb = new MaterialPropertyBlock(); NoiseBus.Mask = 0; Sfx.Log.Clear(); Application.targetFrameRate = XRDriver.Present ? -1 : 72; }
        void Start()
        {
            cp = spawn.position; cpYaw = spawn.eulerAngles.y; gate0 = gate.position; domeM = dome.material; Clock = -4; drone = Sfx.I.Flat("amb_drone", .30f, true); deep = Sfx.I.Flat("underwater_loop", 0, true);
            roar = Sfx.I.Loop("surge_loop", transform, Vector3.zero, 0, 5); roar.transform.position = new Vector3(0, .6f, 0); roar2 = Sfx.I.Loop("rain_trickle", transform, Vector3.zero, .16f, 2.5f); roar2.transform.position = new Vector3(0, 1, 0); drain = Sfx.I.Loop("drain_loop", transform, Vector3.zero, 0, 3); drain.transform.position = new Vector3(0, -.2f, -6);
            PlayerRig.I.Place(cp, cpYaw); beast.Warp(new Vector3(3.6f, 0, 2.2f), 250); beast.Send(new Vector3(1.6f, 0, 4.4f), new Vector3(-2.2f, 0, 3.6f)); foreach (var s in sleepers) s.gameObject.SetActive(false); blackT = 0; dripT = 3;
        }
        public Vector3 NextWaypoint(Vector3 from)
        {
            var P = PlayerRig.I; Zone z = LevelMap.I.ZoneOf(P.HeadPos); float r = Random.value; bool near = Time.time > nudgeT; if (near) nudgeT = Time.time + Random.Range(35, 60);
            if (near && beat >= 3) { switch (z) { case Zone.Gallery: return new Vector3(-11.5f, 0, Random.value < .5f ? 1.5f : 6.5f); case Zone.Sluice: return new Vector3(0, 0, -8.4f); case Zone.Crawl: return new Vector3(5, 0, 4.4f); case Zone.Entry: return new Vector3(1.5f, 0, 5.4f); } }
            if (beat >= 3 && r < .16f) return new Vector3(-11.5f, 0, Random.Range(-4f, 8f)); float a = Random.value * 6.283f; float R = Random.Range(2.4f, 5.2f); return new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); var P = PlayerRig.I; var L = LevelMap.I; if (!P || !L) return;
            Storm(dt); Water(dt, L); Beats(dt, P, L); Drips(dt, P, L);
            if (valveOpen && gateK < 1) { gateK = Mathf.MoveTowards(gateK, 1, dt / 5.7f); gate.position = gate0 + Vector3.up * (gateK * 2.5f) + Random.insideUnitSphere * .006f * (gateK < 1 ? 1 : 0); WaterSim.I.Drop(L.Surface(gate0), .4f, Random.Range(-.012f, .012f)); if (gateK > .55f) L.gateClosed = false; }
            black = Mathf.MoveTowards(black, blackT, dt / (blackT > black ? .7f : 2.2f)); bool uw = P.HeadPos.y < L.waterY + .01f; under = Mathf.MoveTowards(under, uw ? 1 : 0, dt * 6); float inStone = L.Stone(P.HeadPos) > .04f ? 1 : 0; domeM.SetFloat("_Black", Mathf.Max(black, inStone)); domeM.SetFloat("_Under", under); domeM.SetFloat("_Vig", P.vignette); dome.enabled = black > .001f || under > .001f || P.vignette > .01f || inStone > 0; deep.volume = under * .9f; AudioListener.volume = finale && black > .99f ? AudioListener.volume : 1;
            float fear = beast.isActiveAndEnabled ? Mathf.Clamp01(1 - Vector3.Distance(beast.transform.position, P.HeadPos) / 6f) : 0; heart -= dt * Mathf.Lerp(.7f, 1.7f, fear); if (fear > .12f && heart <= 0 && !dying) { heart = 1; Sfx.I.Play("heartbeat", P.HeadPos + Vector3.down * .3f, .55f * fear); P.RumbleBoth(.18f * fear); }
        }

        void Storm(float dt)
        {
            Clock += dt; float c = Mathf.Repeat(Clock - 12, period); bool started = Clock > 12 - 3.2f; float lead = period - 3.2f; bool omen = started && c > lead; Omen = Mathf.MoveTowards(Omen, omen ? 1 : 0, dt * 1.2f);
            if (omen) { if (!omenPlayed) { omenPlayed = true; Sfx.I.Play("surge_rumble", new Vector3(0, 3, 0), 1.6f, 1, 9); flash = 1; Sfx.I.Play("thunder", new Vector3(0, 9, 0), .9f, 1, 9); } PlayerRig.I.RumbleBoth(.08f + .18f * Omen); }
            bool on = Clock > 12 && c < surgeLen; if (on && !Surging) { surges++; omenPlayed = false; } Surging = on; surge = Mathf.MoveTowards(surge, on ? 1 : 0, dt * (on ? 2.2f : .9f)); NoiseBus.Mask = surge * surge * (3 - 2 * surge);
            roar.GetComponent<Binaural>().gain = NoiseBus.Mask * 1.5f; roar2.GetComponent<Binaural>().gain = .16f; drain.GetComponent<Binaural>().gain = valveOpen && !finale ? .5f * Mathf.Clamp01(gateK * 2) : 0;
            flash = Mathf.MoveTowards(flash, 0, dt * .75f); float fl = flash > 0 ? flash * flash * (.55f + .45f * Mathf.PerlinNoise(Time.time * 9, 0)) : 0; firstLook = Mathf.MoveTowards(firstLook, beat == 1 ? 1 : 0, dt / 5); drainLight.intensity = 5.5f + 7f * firstLook + 55 * fl - 2.5f * surge; mb.Clear(); mb.SetFloat("_Amount", surge); foreach (var f in fall) { f.enabled = surge > .02f; f.SetPropertyBlock(mb); } mb.SetFloat("_Amount", Mathf.Clamp01(.55f + .45f * fl)); shaft.SetPropertyBlock(mb);
            if (surge > .15f) { for (int i = 0; i < 3; i++) { var a = Random.insideUnitCircle * 1.05f; var p = new Vector3(a.x, LevelMap.I.waterY, a.y); WaterSim.I.Drop(p, Random.Range(.1f, .28f), Random.Range(-.035f, .03f) * surge); if (i == 0) Fx.Spray(p, 3, 1.6f); } }
        }
        void Water(float dt, LevelMap L)
        {
            if (dying) return; if (Surging && !valveOpen) level = Mathf.Min(riseMax, level + risePerSurge * dt / surgeLen); if (valveOpen) drainY = Mathf.MoveTowards(drainY, -.40f, dt * .40f / 26f); if (!drained && drainY < -.10f) { drained = true; } if (valveOpen) level = Mathf.MoveTowards(level, 0, dt * .02f); L.waterY = level + drainY;
        }
        void Drips(float dt, PlayerRig P, LevelMap L)
        {
            dripT -= dt; if (dripT > 0) return; dripT = Random.Range(1.2f, 4f); bool show = beat == 1; Vector3 p = show ? beast.transform.position + new Vector3(Random.Range(-1.6f, 1.6f), 0, Random.Range(-1.6f, 1.6f)) : P.HeadPos + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)); if (L.Stone(p) > -.1f || L.Depth(p) < .02f) return; float h = L.Ceil(p) - L.waterY; Fx.Drip(L.Surface(p), h); StartCoroutine(Land(L.Surface(p), Mathf.Sqrt(2 * h / 9.8f), show)); if (show) dripT = Random.Range(3.5f, 5f);
        }
        IEnumerator Land(Vector3 p, float t, bool show) { yield return new WaitForSeconds(t * .93f); Sfx.I.Play("drip", p, show ? .9f : .4f, 1, 2); WaterSim.I.Splash(p, .09f, -.05f); if (Vector3.Distance(p, beast.transform.position) < 2.6f) beast.Startle(p, show ? 2.4f : 1.2f); }

        void Beats(float dt, PlayerRig P, LevelMap L)
        {
            Zone z = L.ZoneOf(P.HeadPos); beatT += dt; if (dying) return;
            if (beat == 1 && P.HeadPos.z < 12f) { beat = 2; beatT = 0; }
            if (beat == 2 && z == Zone.Gallery && P.HeadPos.z < 8.4f) { beat = 3; beatT = 0; passSent = false; }
            if (beat == 3)
            {   // it comes down the aisle, past the ledge, and goes home
                if (!passSent && beatT > 1.5f) { passSent = true; beast.Warp(new Vector3(-5.6f, L.waterY, -3.1f), 270); beast.Send(new Vector3(-9.6f, 0, -3.6f), new Vector3(-11.5f, 0, -2.6f), new Vector3(-13.75f, 0, -.6f), new Vector3(-13.8f, 0, 1.6f), new Vector3(-13.6f, 0, 3.2f), new Vector3(-11.5f, 0, 4.6f), new Vector3(-9.2f, 0, 4.4f), new Vector3(-4.5f, 0, 3.4f), new Vector3(3f, 0, 3f)); }
                if (Vector3.Distance(beast.transform.position, new Vector3(-13.8f, beast.transform.position.y, 1.5f)) < 1.6f) passDone = true;
                if (passSent && !passDone && !beast.Scripted && beast.state == Dredged.S.Patrol && z == Zone.Gallery) { passT += dt; if (passT > 4) { passT = 0; beast.Send(new Vector3(-13.75f, 0, -.8f), new Vector3(-13.8f, 0, 1.6f), new Vector3(-13.6f, 0, 3.2f), new Vector3(-9.2f, 0, 4.4f), new Vector3(3f, 0, 3f)); } }     // something distracted it: it still comes
                if (passDone && !beast.Scripted || z == Zone.Rotunda || beatT > 110) { beat = 4; beatT = 0; nudgeT = Time.time + 25; }
            }
            // something soft underfoot, before you know what it is
            if (!valveOpen && Time.time > softT) foreach (var s in sleepers) { Vector3 q = s.transform.position - P.HeadPos; q.y = 0; if (q.magnitude < .55f && P.Speed > .1f) { softT = Time.time + 6; P.RumbleBoth(.55f); Sfx.I.Play("dredged_moan", s.transform.position + Vector3.down * .4f, .10f, .5f); } }
            if (beat == 4 && z == Zone.Sluice) { beat = 5; beatT = 0; }
            if (beat == 5 && !doorSent && valve.Progress > .42f && !Surging) { doorSent = true; beast.Send(new Vector3(0, 0, -5), new Vector3(0, 0, -8.6f)); }
            if (valveOpen && z == Zone.Exit && P.HeadPos.x > 9.2f && !chaseOn) { chaseOn = true; beat = 6; Vector3 b = beast.transform.position; if (Vector3.Distance(b, P.HeadPos) > 7 || LevelMap.I.ZoneOf(b) != Zone.Rotunda) beast.Warp(new Vector3(4.2f, L.waterY, 0), 90); beast.chase = true; Sfx.I.Play("dredged_shriek", beast.HeadPos, 1, .9f, 3); Sfx.I.Flat("sting", .5f, false); }
        }
        public void Logged(Marker m) { if (m.final) { StartCoroutine(Finale()); return; } cp = m.spawn; cpYaw = m.spawnYaw; }
        public void ValveOpened() { valveOpen = true; Sfx.I.Play("gate_grind", gate0, 1.5f, 1, 5); beast.speedMul = 1.3f; beast.floorAlert = .20f; beast.lastHeard = gate0; beast.alert = Mathf.Max(beast.alert, .5f); beast.Send(new Vector3(4.6f, 0, 0), new Vector3(3, 0, -3.5f), new Vector3(-3, 0, 3)); foreach (var s in sleepers) s.gameObject.SetActive(true); }
        public void Hunted() { if (Time.time > lastSeen) { lastSeen = Time.time + 20; Sfx.I.Flat("sting", .28f, false); } }
        public void Jammed() { }
        public void Taken() { if (!dying) StartCoroutine(Die()); }

        IEnumerator Die()
        {
            dying = true; deaths++; var L = LevelMap.I; float y0 = L.waterY, t = 0; yield return new WaitForSeconds(1.35f);
            // the water comes up to meet you: your view is never dragged anywhere
            float top = PlayerRig.I.HeadPos.y + .5f; PlayerRig.I.underAllowed = true; while (t < 1) { t += Time.deltaTime / 1.1f; L.waterY = Mathf.Lerp(y0, top, t * t); yield return null; } blackT = 1; yield return new WaitForSeconds(2.6f);
            L.waterY = level + drainY; beast.floorAlert = valveOpen ? .2f : 0; chaseOn = false; beast.Warp(new Vector3(3.5f, L.waterY, 1.5f), 200); Lantern.I.Restore(); PlayerRig.I.underAllowed = false; if (PlayerRig.I.s.crouch) PlayerRig.I.s.crouch = false; PlayerRig.I.Place(cp, cpYaw); if (StonePouch.I.count < 3) StonePouch.I.count = 3;
            // one more for the ledge
            var s = Instantiate(skullPrefab, tally.position + new Vector3((deaths - 1) % 5 * .21f, .06f, -(deaths - 1) / 5 * .22f), Quaternion.Euler(0, 180 + Random.Range(-20, 20), 0)); s.gameObject.SetActive(true); s.mode = Floater.Mode.Rest;
            if (beat == 3) { beat = 2; } passSent = passDone = false; yield return new WaitForSeconds(.8f); PlayerRig.I.frozen = false; blackT = 0; dying = false;
        }
        IEnumerator Finale()
        {
            Ended = "beacon"; finale = true; beast.state = Dredged.S.Dormant; float t = 0; beaconFlame.enabled = true; Sfx.I.Play("lantern_strike", beaconLight.transform.position, .8f); while (t < 1) { t += Time.deltaTime / 2.5f; beaconLight.intensity = Mathf.Lerp(0, 6, t) * (.85f + .15f * Mathf.PerlinNoise(Time.time * 7, 0)); yield return null; }
            yield return new WaitForSeconds(3.5f); beast.gameObject.SetActive(false); t = 0; while (t < 1) { t += Time.deltaTime / .35f; beaconLight.intensity = 6 * (1 - t); yield return null; }     // every flame at once
            beaconFlame.enabled = false; Lantern.I.lit = false; Sfx.I.Play("lantern_douse", beaconLight.transform.position, .5f, 1.4f); yield return new WaitForSeconds(2.2f); var P = PlayerRig.I; Sfx.I.Play("drip", P.HeadPos - P.HeadFwd * .8f, .8f); yield return new WaitForSeconds(1.4f);
            Vector3 ear = P.HeadPos - P.HeadFwd * .28f + P.cam.transform.right * .14f; Sfx.I.Play("dredged_breath", ear, 1.2f, .8f); P.RumbleBoth(.5f); yield return new WaitForSeconds(3f); blackT = 1; Ended = "complete"; yield return new WaitForSeconds(6); if (!Application.isBatchMode) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
