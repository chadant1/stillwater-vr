#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Stillwater
{
    /// Editor-only automated player. "shots" photographs the level; "run" plays it start to finish; "loud" checks that being careless gets you killed.
    public class Playtest : MonoBehaviour
    {
        public string mode, only; string dir; PlayerRig P; DesktopDriver D; Director R; Dredged B; LevelMap L; float t0; int fails;
        void Log(string s) => Debug.Log($"[SW] {mode} t={Time.time - t0:0.0} {s}");
        void Check(string what, bool ok) { if (!ok) fails++; Log((ok ? "PASS " : "FAIL ") + what); }
        IEnumerator Start()
        {
            Time.captureDeltaTime = mode == "shots" ? 1f / 72 : 1f / 48; Random.InitState(5); dir = Path.GetFullPath("../shots"); Directory.CreateDirectory(dir); yield return null; yield return null; P = PlayerRig.I; D = P.desk; D.scripted = true; if (mode != "shots") FindFirstObjectByType<WaterMirror>().enabled = false; R = Director.I; B = Dredged.I; L = LevelMap.I; t0 = Time.time; B.Hunts += w => Log($"HUNT: {w}, player {P.HeadPos}, surge {R.Surging}");
            IEnumerator run = mode == "shots" ? Shots() : mode == "loud" ? Loud() : mode == "hands" ? HandsTest() : mode == "warn" ? WarnTest() : mode == "easy" ? Easy() : mode == "wander" ? Wander() : mode == "a" ? PartA() : mode == "b" ? PartB() : mode == "c" ? PartC() : Run(); 
            while (true) { object c; try { if (!run.MoveNext()) break; c = run.Current; } catch (System.Exception e) { Debug.LogException(e); fails++; Log("FAIL exception " + e.Message); break; } yield return c; }
            Log(fails == 0 ? "RESULT PASS" : "RESULT FAIL " + fails); EditorApplication.Exit(fails == 0 ? 0 : 1);
        }
        void Snap(string n, int w = 1200, int h = 900) { var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); var c = P.cam; c.targetTexture = rt; c.Render(); c.targetTexture = null; var a = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); File.WriteAllBytes($"{dir}/{n}.png", t.EncodeToPNG()); RenderTexture.active = a; RenderTexture.ReleaseTemporary(rt); DestroyImmediate(t); }
        static IEnumerator W(float s) { float t = 0; while (t < s) { t += Time.deltaTime; yield return null; } }
        void Stand(float x, float z, float yaw, float pitch = 0) { P.Place(new Vector3(x, 0, z), yaw); D.pitch = pitch; }
        IEnumerator Shots()
        {
            bool Want(string n) => string.IsNullOrEmpty(only) || only.Contains(n); P.frozen = true; yield return W(3); if (!string.IsNullOrEmpty(only)) R.beat = 4;
            if (Want("a")) { D.pitch = 12; Snap("a_entry"); }
            if (Want("o")) { Stand(0, 16.1f, 180, 24); yield return W(.5f); Snap("o_start"); Stand(-.42f, 15.35f, 184, 38); yield return W(.5f); Snap("o_board"); D.pitch = 0; Stand(0, 16.1f, 180); }
            if (Want("b")) { Stand(0, 12.6f, 180); B.Warp(new Vector3(.55f, 0, 4.1f), 20); B.Startle(new Vector3(.2f, .6f, 9), 9); yield return W(1.5f); Snap("b_reveal"); }
            if (Want("c")) { R.beat = 4; Stand(-11.5f, 9.6f, 180, 6); B.Warp(new Vector3(-11.4f, 0, 4.2f), 0); B.Startle(new Vector3(-11, 0, 9), 9); D.ToggleLantern(); yield return W(1.6f); Snap("c_gallery"); D.ToggleLantern(); yield return W(1); }
            if (Want("d")) { Stand(-13.4f, 3.6f, 215, 8); B.Warp(new Vector3(3, 0, 0), 0); yield return W(1.2f); Snap("d_ledge"); }
            if (Want("e")) { Stand(-15.05f, 1.5f, 90, 0); B.Warp(new Vector3(-13.6f, 0, 1.4f), 275); Lantern.I.SetStop(1); B.alert = .1f; B.ListenHere(P.HeadPos, 9); yield return W(3.4f); D.pitch = 8; yield return null; yield return null; Snap("e_listening"); Lantern.I.SetStop(0); }
            if (Want("f")) { Stand(-5.6f, 2.8f, 115, 4); B.Warp(new Vector3(1.6f, 0, 1.2f), 270); B.Startle(new Vector3(-3, 0, 2), 9); D.move = new Vector2(0, 0); while (R.Omen < .15f) yield return null; yield return W(.25f); Snap("f_lightning"); while (!R.Surging) yield return null; yield return W(2.5f); Snap("g_surge"); yield return W(7); }
            if (Want("h")) { Stand(0, -12.85f, 180, 10); yield return W(.6f); D.reach = true; for (float t = 0; t < 1.6f; t += Time.deltaTime) { D.reachAngle += Time.deltaTime * 40; yield return null; } Snap("h_valve"); D.reach = false; yield return W(.5f); }
            if (Want("i")) { Stand(-9.6f, 7.4f, 230, 24); D.plumb = true; yield return W(3f); Snap("i_plumb"); D.plumb = false; yield return W(1.2f); }
            if (Want("j")) { Stand(-2.4f, 1.6f, 120, 30); R.valveOpen = true; foreach (var s in R.sleepers) s.gameObject.SetActive(true); typeof(Director).GetField("drainY", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(R, -.39f); yield return W(3); Stand(-1.4f, -.9f, 270, 38); yield return W(4); Snap("j_sleeper"); }
            if (Want("k")) { L.gateClosed = false; Stand(11.4f, 1.7f, 232, 2); B.Warp(new Vector3(8.4f, 0, 0f), 60); B.state = Dredged.S.Hunt; B.chase = true; yield return W(2.6f); Snap("k_chase"); B.chase = false; }
            if (Want("l")) { B.Warp(new Vector3(0, 0, 0), 0); Stand(18.1f, 9, 90, 10); yield return W(1); Snap("l_beacon"); }
            if (Want("m")) { R.valveOpen = false; Stand(-11.5f, 0, 0, 0); P.frozen = false; B.Warp(new Vector3(-11.5f, 0, .5f), 180); yield return W(.85f); Snap("m_grab"); }
            if (Want("n")) { yield return W(6); P.frozen = true; Stand(-9.4f, 2.6f, 200, 34); D.move = new Vector2(0, 1); P.frozen = false; yield return W(.9f); Snap("n_ripples"); D.move = Vector2.zero; }
        }
        // ---------------------------------------------------------------- a careful human, more or less
        IEnumerator Go(Vector3 to, float sp, bool wait = false, float tol = .3f)
        {
            var path = new System.Collections.Generic.List<Vector3>(); PathGrid.Find(P.HeadPos, to, .3f, path); path.Add(to); int i = 0; float tm = 0;
            while (i < path.Count && tm < 90)
            {
                Vector3 d = path[i] - P.HeadPos; d.y = 0; if (d.magnitude < tol) { i++; continue; } D.yaw = Mathf.MoveTowardsAngle(D.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 200 * Time.deltaTime); float bd = Vector3.Distance(B.transform.position, P.HeadPos);
                bool hold = heed ? Heeding() : !wait ? false : bd < 4f && !R.Surging && L.Sight(B.transform.position, P.HeadPos); if (heed) { } else if (wait && bd < 5 && Lantern.I.closed < .5f) Lantern.I.SetStop(2); else if (wait && bd > 6.5f && Lantern.I.closed > .5f) Lantern.I.SetStop(0); D.crouch = L.Ceil(P.HeadPos + d.normalized * .4f) < 1.0f; D.speed = sp; D.move = hold ? Vector2.zero : new Vector2(0, Mathf.Clamp01(1.2f - Mathf.Abs(Mathf.DeltaAngle(D.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)) / 60)); if (!hold) tm += Time.deltaTime; if (R.deaths > dw) { dw = R.deaths; D.move = Vector2.zero; Log("died during move, trace " + B.Trace); yield return W(6); yield break; } yield return null;
            }
            D.move = Vector2.zero; D.crouch = false; if (tm >= 90) { Check("reach " + to, false); }
        }
        int dw;
        IEnumerator Fresh() { while (R.Surging) yield return null; while (!R.Surging) yield return null; }      // a whole downpour, not the last seconds of one
        IEnumerator Touch(Vector3 at) { Vector3 d = at - P.HeadPos; D.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; D.reachTarget = at; D.reach = true; yield return W(2.2f); D.reach = false; yield return W(.3f); }
        // whole level in one go, or any third of it on its own so the thirds can run side by side
        IEnumerator Run() { yield return PartA(); yield return PartB(); yield return PartC(); }
        IEnumerator PartA()
        {
            Check("starts on dry ledge", P.OnLedge && Mathf.Abs(P.transform.position.y - .3f) < .02f); Check("quiet when still", P.Emission < .02f); yield return W(6); Check("creature reacts to drips in beat 1", R.beat == 1 && B.state == Dredged.S.Patrol);
            yield return Go(new Vector3(0, 0, 14.5f), .4f); yield return Touch(Marker.All.Find(m => m.spawnYaw == 180 && m.transform.position.z > 0).transform.position); Check("entry mark logs", Marker.All.Exists(m => m.logged));
            yield return Go(new Vector3(-1, 0, 10.2f), .35f); Check("knee-deep hall", P.Depth > .35f && P.Depth < .6f); Check("slow wade is quiet", P.Emission < .35f);
            yield return Go(new Vector3(-9.6f, 0, 10f), .4f); D.plumb = true; yield return W(4); Check("plumb line finds bottom", PlumbLine.I.lastSounding > .3f && PlumbLine.I.lastSounding < .7f); D.plumb = false; yield return W(1.2f); 
            yield return Go(new Vector3(-12.1f, 0, 7.9f), .4f, true); yield return Go(new Vector3(-13.2f, 0, 3.4f), .45f, true); yield return Go(new Vector3(-14.9f, 0, 1.5f), .45f, true, .2f); Check("on the hiding ledge", P.OnLedge); Check("beat 3 running", R.beat >= 3);
            yield return Touch(Marker.All.Find(m => m.spawnYaw == 90).transform.position); D.yaw = 90; Lantern.I.SetStop(2); B.Closest = 99; float t = 0; while (t < 100 && R.beat == 3) { t += Time.deltaTime; yield return null; } Log($"passed at {B.Closest:0.00} m, alert {B.alert:0.00}, state {B.state}"); Check("it passes within 1.9 m", B.Closest < 1.9f); Check("survived the freeze", R.deaths == 0);
        }
        IEnumerator PartB()
        {
            if (mode == "b") { yield return W(1); Stand(-14.9f, 1.5f, 90); R.beat = 4; yield return W(8); }
            yield return W(6); Lantern.I.SetStop(0); while (!R.Surging) yield return null; yield return Go(new Vector3(-7f, 0, -3.2f), 1f, false); Log("deaths " + R.deaths + " alert " + B.alert.ToString("0.00")); 
            for (int tries = 0; tries < 6 && L.ZoneOf(P.HeadPos) != Zone.Sluice; tries++) { yield return Fresh(); yield return W(.3f); yield return Go(new Vector3(0, 0, -9.5f), 1f, false); }
            Check("crossed to the sluice under cover of rain", L.ZoneOf(P.HeadPos) == Zone.Sluice); yield return Go(new Vector3(0, 0, -12.95f), .35f, false, .15f); D.yaw = 180; yield return Touch(Marker.All.Find(m => m.transform.position.z < -10).transform.position);
            float t = 0; int d0 = R.deaths; while (!R.valve.open && t < 260) { t += Time.deltaTime; if (L.ZoneOf(P.HeadPos) != Zone.Sluice && R.deaths == d0) { D.reach = false; Log("walking back to the wheel"); yield return Fresh(); yield return Go(new Vector3(0, 0, -9.5f), 1f, false); yield return Go(new Vector3(0, 0, -12.95f), .35f, false, .15f); d0 = R.deaths; continue; } if (R.deaths > d0) { d0 = R.deaths; dw = d0; D.reach = false; Log("caught at the wheel at progress " + R.valve.Progress.ToString("0.00")); yield return W(6); yield return Go(new Vector3(0, 0, -12.95f), .35f, false, .15f); } D.yaw = 180; D.reach = R.Surging; if (D.reach) D.reachAngle += Time.deltaTime * 78; yield return null; } D.reach = false; Check("wheel opened, only during surges", R.valve.open); Log($"wheel took {t:0} s, deaths {R.deaths}, water {L.waterY:0.00}");
        }
        IEnumerator PartC()
        {
            if (mode == "c") { yield return W(1); Stand(0, -12.95f, 180); R.beat = 5; yield return W(1); R.valve.turned = 719; D.reach = true; for (float q = 0; q < 1.5f; q += Time.deltaTime) { D.reachAngle += Time.deltaTime * 78; yield return null; } D.reach = false; }
            yield return W(9); Check("exit grate raised", !L.gateClosed); while (!R.Surging) yield return null; yield return W(.4f); yield return Go(new Vector3(5.2f, 0, -1.2f), 1f); 
            for (int k = 0; k < 6 && P.HeadPos.x < 17.6f; k++) { if (R.deaths > dw) { dw = R.deaths; yield return W(6); } yield return Go(new Vector3(18.35f, 0, 9f), 1f, false, .25f); if (P.HeadPos.x < 17.6f) while (!R.Surging) yield return null; }
            Check("reached the beacon", P.HeadPos.x > 17.6f); Log($"creature at {B.transform.position} {B.state}"); Check("chase happened", R.beat == 6); yield return W(5); Check("creature could not follow", B.transform.position.x < 17.4f && P.frozen == false); Log($"now {B.state} at {B.transform.position}");
            yield return Touch(Marker.All.Find(m => m.final).transform.position); float t = 0; while (R.Ended != "complete" && t < 25) { t += Time.deltaTime; yield return null; } Check("ending plays", R.Ended == "complete"); Log($"total deaths {R.deaths}, surges {R.surges}, trace {B.Trace}, haptics {PlayerRig.PulseLog:0.0}, sounds {Sfx.Log.Count}");
        }
        /// two free hands in body space, driven like real controllers
        class TwoHands : IRigDriver
        {
            public Vector3[] at = { new Vector3(-.3f, -.3f, .45f), new Vector3(.3f, -.3f, .45f) }; public float[] grip = new float[2], trig = new float[2];
            public void Read(RigState s, float dt) { s.headPos = new Vector3(0, 1.65f, 0); s.headRot = Quaternion.identity; s.move = Vector2.zero; s.turn = 0; for (int i = 0; i < 2; i++) { s.pos[i] = Vector3.MoveTowards(s.pos[i], s.headPos + at[i], dt * 2.5f); s.rot[i] = Quaternion.Euler(-70, 0, 0); s.grip[i] = grip[i]; s.trig[i] = trig[i]; } }
            public void Pulse(int hand, float amp, float dur) { }
        }
        IEnumerator HandsTest()
        {
            var H = new TwoHands(); var A = Lantern.I; P.driver = H; yield return W(2); Vector3 free(int i) => new Vector3(i == 0 ? -.3f : .3f, -.25f, .45f); Vector3 chest() { var r = PlayerRig.LanternRest; r.x = Mathf.Abs(r.x) * A.Side; return hip(r); }
            IEnumerator To(int i, Vector3 v) { H.at[i] = v; yield return W(.6f); } IEnumerator Grip(int i, float g) { H.grip[i] = g; yield return W(.25f); } Vector3 local(Vector3 w) => Quaternion.Inverse(P.transform.rotation) * (w - P.HeadPos); Vector3 hip(Vector3 v) => local(P.BodyPoint(v)); float across() => (Quaternion.Inverse(P.BodyRot) * (A.transform.position - P.HeadPos)).x;
            for (int h = 1; h >= 0; h--)
            {
                string n = h == 0 ? "left" : "right", m = h == 0 ? "right" : "left"; int o = 1 - h;
                yield return To(h, chest()); yield return Grip(h, 1); Check(n + " hand takes it from the chest", A.Holder == h); yield return To(h, free(h)); Check(n + " hand carries it", Vector3.Distance(A.transform.position, P.hands[h].position) < .3f);
                H.trig[h] = 1; yield return W(.2f); H.trig[h] = 0; yield return W(.3f); Check(n + " trigger works the sleeve", A.closed > .5f); A.SetStop(0); yield return W(.3f);
                yield return To(o, local(P.hands[h].position) + new Vector3(0, .02f, .03f)); yield return Grip(o, 1); Check(m + " hand takes it out of the " + n, A.Holder == o && P.holding[h] == null); yield return Grip(h, 0); yield return To(h, free(h)); Check("still in the " + m + " hand after the " + n + " lets go", A.Holder == o);
                yield return Grip(o, 0); yield return To(o, free(o)); yield return W(.5f); Check("hangs on the " + m + " side", A.Holder < 0 && Mathf.Sign(across()) == (o == 0 ? -1 : 1) && P.holding[o] == null);
            }
            // the sleeve knob still belongs to the free hand
            yield return To(0, chest()); yield return Grip(0, 1); yield return To(0, new Vector3(-.1f, -.2f, .45f)); yield return W(.6f); yield return To(1, local(A.shutter.position + A.transform.up * .09f + A.transform.forward * .06f)); yield return Grip(1, 1); Check("other hand slides the sleeve, does not steal it", A.Holder == 0 && P.holding[1] == (object)A.shutter); yield return Grip(1, 0); yield return To(1, free(1));
            // dying with it in hand
            A.Restore(); yield return Grip(0, 0); yield return W(.5f); Check("hands are empty after dying with it", P.holding[0] == null && P.holding[1] == null); yield return To(0, chest()); yield return Grip(0, 1); Check("same hand can take it again", A.Holder == 0); yield return Grip(0, 0); yield return To(0, free(0));
            // hip gear is still reachable from both sides
            for (int side = 0; side < 2; side++) { A.Restore(); yield return To(side, chest()); if (A.Side != (side == 0 ? -1 : 1)) { yield return Grip(side, 1); yield return Grip(side, 0); yield return W(.6f); } int c = StonePouch.I.count; yield return To(0, hip(PlayerRig.StoneRest)); yield return Grip(0, 1); Check("pebble with lantern on side " + side, StonePouch.I.count == c - 1 || P.holding[0] is Floater); yield return Grip(0, 0); yield return To(0, free(0)); yield return To(1, hip(PlayerRig.ReelRest)); yield return Grip(1, 1); Check("sounding line with lantern on side " + side, P.holding[1] == (object)PlumbLine.I); yield return Grip(1, 0); yield return To(1, free(1)); }
        }
        // ---------------------------------------------------------------- easier mode: a player who knows only what the warning tells them
        bool heed; float still; bool Heeding() { bool h = Forewarning.I.Level == 2 && !R.Surging && still < 40; still = h ? still + Time.deltaTime : Forewarning.I.Level < 2 ? 0 : still; return h; }
        IEnumerator Easy() { Difficulty.Easier = true; heed = true; StartCoroutine(Lamp()); yield return Run(); Log($"rattles {Count("dredged_rattle")}, all-clears {Count("dredged_ebb")}"); Check("it warned", Count("dredged_rattle") > 10); }
        IEnumerator Lamp() { bool mine = false; float calm = 0; while (true) { int l = Forewarning.I.Level; calm = l == 0 ? calm + Time.deltaTime : 0; if (l > 0 && Lantern.I.closed < .5f) { Lantern.I.SetStop(2); mine = true; } else if (mine && calm > 1.5f) { Lantern.I.SetStop(0); mine = false; } yield return null; } }
        /// the same walk through the gallery with the creature crossing it, first ignoring the warning, then doing what it says
        IEnumerator Wander()
        {
            Difficulty.Easier = true; StartCoroutine(Obey()); var pts = new[] { new Vector3(-13.2f, 0, 3.4f), new Vector3(-9.6f, 0, 2.6f), new Vector3(-11.5f, 0, -1.2f), new Vector3(-13.4f, 0, 0), new Vector3(-11.5f, 0, 4.4f) }; var died = new int[2]; var hunts = new int[2]; int who = 0; B.Hunts += w => hunts[who]++; yield return W(1);
            for (int trial = 0; trial < 10; trial++)
            {
                who = trial % 2; heed = who == 1; Random.InitState(100 + trial / 2); dw = R.deaths; int d0 = R.deaths; R.beat = 4; Lantern.I.Restore(); Stand(-11.5f, 4.4f, 180); B.Warp(new Vector3(-2.6f, 0, 3.4f), 270); B.Send(new Vector3(-9.2f, 0, 4.2f), new Vector3(-11.5f, 0, 1.4f), new Vector3(-13.4f, 0, 0), new Vector3(-11.5f, 0, -2.6f), new Vector3(-5.6f, 0, -3.1f), new Vector3(0, 0, 0)); float t = 0; int i = 0;
                while (t < 38 && R.deaths == d0) { t += Time.deltaTime; Vector3 d = pts[i % 5] - P.HeadPos; d.y = 0; if (d.magnitude < .35f) i++; D.yaw = Mathf.MoveTowardsAngle(D.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 200 * Time.deltaTime); D.speed = .55f; D.move = heed && Heeding() ? Vector2.zero : new Vector2(0, 1); yield return null; }
                D.move = Vector2.zero; Log($"trial {trial / 2} {(heed ? "obeying " : "ignoring")}: {(R.deaths > d0 ? "caught at " + t.ToString("0.0") + " s" : "survived")}"); if (R.deaths > d0) { died[who]++; yield return W(6.5f); }
            }
            heed = false; Log($"ignoring: caught {died[0]} of 5, hunted {hunts[0]}; obeying: caught {died[1]} of 5, hunted {hunts[1]}"); Check("obeying the warning is safer", died[1] < died[0]); Check("obeying it usually saves you", died[1] <= 1);
        }
        IEnumerator Obey() { while (true) { if (heed) { int l = Forewarning.I.Level; if (l > 0 && Lantern.I.closed < .5f) Lantern.I.SetStop(2); else if (l == 0 && Lantern.I.closed > .5f) Lantern.I.SetStop(0); } yield return null; } }
        static int Count(string k) { int n = 0; foreach (var s in Sfx.Log) if (s.StartsWith(k)) n++; return n; }
        IEnumerator WarnTest()
        {
            var F = Forewarning.I; var M = FindFirstObjectByType<ModeBoard>(); yield return W(1); Check("starts on original", !Difficulty.Easier);
            Stand(-.54f, 15.15f, 180, 20); yield return W(.5f); yield return Touch(M.easier.transform.position); Check("board switches to easier", Difficulty.Easier); Check("choosing it plays the warning once", Count("dredged_rattle") == 1); yield return Touch(M.original.transform.position); Check("board switches back", !Difficulty.Easier);
            D.mode = true; yield return W(.6f); D.mode = false; yield return W(.3f); Check("a short press does nothing", !Difficulty.Easier); D.mode = true; yield return W(2.6f); D.mode = false; Check("holding the button switches once", Difficulty.Easier); yield return W(1); D.mode = true; yield return W(1.5f); D.mode = false; Check("and back again", !Difficulty.Easier); yield return W(1);
            // it walks past the ledge, once in each mode
            for (int e = 0; e < 2; e++)
            {
                Difficulty.Easier = e == 1; R.beat = 4; Stand(-14.9f, 1.5f, 90); Lantern.I.SetStop(0); int r0 = Count("dredged_rattle"), a0 = Count("dredged_ebb"), d0 = R.deaths; float t = 0, t1 = -1, t2 = -1, tn = -1, gone = -1, d1 = 0, dmin = 99; B.Warp(new Vector3(-3.5f, 0, 3.2f), 270); B.Send(new Vector3(-9.2f, 0, 4.4f), new Vector3(-11.5f, 0, 4.6f), new Vector3(-13.6f, 0, 3.2f), new Vector3(-13.8f, 0, 1.6f), new Vector3(-13.75f, 0, -.8f), new Vector3(-9.6f, 0, -3.6f), new Vector3(-5.6f, 0, -3.1f), new Vector3(0, 0, 0), new Vector3(4, 0, 2));
                while (t < 75 && R.deaths == d0 && gone < 0) { t += Time.deltaTime; float d = Vector3.Distance(B.transform.position, P.Feet); dmin = Mathf.Min(dmin, d); if (F.Level >= 1 && t1 < 0) { t1 = t; d1 = d; } if (F.Level == 2 && t2 < 0) t2 = t; if (t1 >= 0 && t > t1 + 1.2f && Lantern.I.closed < .1f) Lantern.I.SetStop(2); if (e == 0 && d < 4.5f && Lantern.I.closed < .1f) Lantern.I.SetStop(2); if (d < 2.6f && tn < 0) tn = t; if (tn >= 0 && (e == 1 ? F.Level == 0 : d > 8)) gone = t; yield return null; }
                int r = Count("dredged_rattle") - r0, a = Count("dredged_ebb") - a0; Log($"{(e == 1 ? "easier" : "original")}: warned at {t1:0.0} s ({d1:0.0} m), close at {t2:0.0} s, within reach at {tn:0.0} s, nearest {dmin:0.00} m, gone at {gone:0.0} s, rattles {r}, all-clears {a}");
                if (e == 0) Check("original mode never warns", r == 0 && a == 0 && F.Level == 0); else { Check("at least 5 s to shut the lamp", t1 >= 0 && tn - t1 > 5); Check("at least 2 s to stand still", t2 >= 0 && tn - t2 > 2); Check("keeps rattling while it is there", r >= 5); Check("one all-clear when it has gone", a == 1 && gone > 0); } Check("shut lamp and standing still is survived", R.deaths == d0); if (R.deaths > d0) yield return W(7);
            }
            // original mode: with it right beside you, the new parts must not draw a random number, make a noise or touch the creature
            Difficulty.Easier = false; yield return W(3); Stand(-14.9f, 1.5f, 90); B.Warp(new Vector3(-13.6f, 0, 1.5f), 270); yield return null; { var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var u = typeof(Forewarning).GetMethod("Update", bf); var v = typeof(ModeBoard).GetMethod("Update", bf); string Now() => JsonUtility.ToJson(Random.state) + B.alert + B.state + B.transform.position + B.lastHeard + NoiseBus.PlayerPeak + Sfx.Log.Count; string s0 = Now(); for (int i = 0; i < 500; i++) { u.Invoke(F, null); v.Invoke(M, null); } string s1 = Now(); if (s0 != s1) Log("before " + s0 + " after " + s1); Check("original mode: creature, noise and chance untouched", s0 == s1); Check("original mode: no warning, microphone as before", F.Level == 0 && !F.Sounding); }
            Difficulty.Easier = true;
            // a wall between you, and the last chase
            Stand(-8.6f, .5f, 90); B.Warp(new Vector3(-5.2f, 0, .5f), 90); yield return W(.7f); float flat = Vector3.Distance(B.transform.position, P.Feet); Log($"through the wall {flat:0.0} m, on foot {F.Reach:0.0} m, level {F.Level}"); Check("a wall counts", F.Reach > flat + 1 && F.Level < 2);
            Stand(-3, 2, 90); B.Warp(new Vector3(3, 0, 2), 0); yield return W(.6f); Check("level is up before the chase", F.Level > 0); B.chase = true; yield return W(.2f); Check("silent in the last chase", F.Level == 0); B.Warp(new Vector3(4, 0, -4), 0);
        }
        IEnumerator Loud()
        {   // someone who never read the sign
            yield return W(4); yield return Go(new Vector3(-1, 0, 10.2f), 1f); yield return Go(new Vector3(-9.6f, 0, 10f), 1f); yield return Go(new Vector3(-9.4f, 0, 5f), 1f); float peak = 0, t = 0; while (R.deaths == 0 && t < 90) { t += Time.deltaTime; D.yaw += Time.deltaTime * 60; D.move = new Vector2(0, 1); D.speed = 1; peak = Mathf.Max(peak, B.alert); yield return null; } Log($"alert peak {peak:0.00}, deaths {R.deaths} after {t:0} s, trace {B.Trace}"); Check("thrashing about gets you killed", R.deaths == 1); D.move = Vector2.zero; yield return W(7); Check("wakes at last mark, able to move", !P.frozen && P.OnLedge); Check("water restored", L.waterY < .4f);
            // stepping in the sinkhole
            P.frozen = false; B.Warp(new Vector3(0, 0, 0), 0); Stand(-11.4f, 8.6f, 180); yield return W(1); float low = 9; D.move = new Vector2(0, 1); D.speed = .6f; for (t = 0; t < 3; t += Time.deltaTime) { low = Mathf.Min(low, P.transform.position.y); yield return null; } D.move = Vector2.zero; Log($"sinkhole floor {low:0.00}, eye above water {P.HeadPos.y - L.waterY:0.00}"); Check("sinkhole drops you", low < -1.1f); Check("eyes stay above water", P.HeadPos.y > L.waterY);
            // a decoy pulls it away from you
            B.Warp(new Vector3(-9.5f, 0, -3.4f), 0); R.beat = 4; Stand(-11.4f, 8.6f, 180, -8); B.alert = 0; D.Throw(); yield return W(1.6f); Log($"decoy: creature heard {B.lastHeard}, player at {P.HeadPos}, alert {B.alert:0.00}"); Check("stone thrown", StonePouch.I.count == 5); Check("it goes to the splash, not to you", B.alert > .15f && B.lastHeard.z < 7.5f);
            // dunk the lantern
            Stand(3, -1, 0); D.crouch = true; yield return W(2); Check("crouching waist-deep drowns the chest lantern", !Lantern.I.lit); D.crouch = false; yield return W(1.5f);
        }
    }
}
#endif
