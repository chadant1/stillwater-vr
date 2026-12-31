#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Stillwater
{
    /// Editor-only automated player for the Drowned Nave.
    public class PlaytestNave : MonoBehaviour
    {
        public string mode, only; string dir; PlayerRig P; DesktopDriver D; NaveDirector R; Sexton B; LevelMap L; float t0; int fails, dw; bool heed, careful = true;
        void Log(string s) => Debug.Log($"[SW] {mode} t={Time.time - t0:0.0} {s}"); void Check(string what, bool ok) { if (!ok) fails++; Log((ok ? "PASS " : "FAIL ") + what); }
        static IEnumerator W(float s) { float t = 0; while (t < s) { t += Time.deltaTime; yield return null; } }
        static int Count(string k) { int n = 0; foreach (var s in Sfx.Log) if (s.StartsWith(k)) n++; return n; }
        IEnumerator Start()
        {
            Time.captureDeltaTime = mode == "n_shots" ? 1f / 72 : 1f / 48; Random.InitState(5); dir = Path.GetFullPath("../shots"); Directory.CreateDirectory(dir); yield return null; yield return null; P = PlayerRig.I; D = P.desk; D.scripted = true; if (mode != "n_shots") FindFirstObjectByType<WaterMirror>().enabled = false; R = NaveDirector.I; B = Sexton.I; L = LevelMap.I; t0 = Time.time; B.Hunts += w => Log($"HUNT: {w}, player {P.Feet}, organ {R.Surging}");
            IEnumerator run = mode == "n_shots" ? Shots() : mode == "n_loud" ? Loud() : mode == "n_parts" ? Parts() : mode == "n_still" ? Still() : mode == "n_easy" ? Easy() : Run(); while (true) { object c; try { if (!run.MoveNext()) break; c = run.Current; } catch (System.Exception e) { Debug.LogException(e); fails++; Log("FAIL exception " + e.Message); break; } yield return c; }
            Log(fails == 0 ? "RESULT PASS" : "RESULT FAIL " + fails); EditorApplication.Exit(fails == 0 ? 0 : 1);
        }
        void Snap(string n, int w = 1200, int h = 900) { var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); var c = P.cam; c.targetTexture = rt; c.Render(); c.targetTexture = null; var a = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); File.WriteAllBytes($"{dir}/{n}.png", t.EncodeToPNG()); RenderTexture.active = a; RenderTexture.ReleaseTemporary(rt); DestroyImmediate(t); }
        System.Collections.IEnumerator Watch()
        {
            float low = 9; bool was = Lantern.I.lit; while (true) { var p = Lantern.I.transform.position; low = Mathf.Min(low, p.y); if (was && !Lantern.I.lit) Log($"lamp out at {p}, head {P.HeadPos}, water {LevelMap.I.waterY:0.00}, held {Lantern.I.Held}, crouch {D.crouch}, raise {D.raise}, lowest {low:0.00}"); was = Lantern.I.lit; yield return null; }
        }
        void Stand(float x, float z, float yaw, float pitch = 0) { P.Place(new Vector3(x, 0, z), yaw); D.pitch = pitch; if (mode == "n_shots") Lantern.I.lit = true; }
        IEnumerator Shots()
        {
            bool Want(string n) => string.IsNullOrEmpty(only) || only.Contains(n); P.frozen = true; yield return W(1.5f); D.ToggleLantern(); D.raise = true; yield return W(1.5f);
            if (Want("a")) { D.raise = false; Stand(0, 16.35f, 180, 16); yield return W(1); Snap("n_a_porch"); D.raise = true; } if (Want("b")) { Stand(0, 12.4f, 180, 2); yield return W(2.5f); Snap("n_b_nave"); }
            if (Want("c")) { Stand(0, 6.9f, 205, 6); yield return W(1.5f); Snap("n_c_pews"); R.people.mood = Congregation.Mood.Watching; Stand(0, 6.9f, 20); yield return W(.5f); Stand(0, 6.9f, 205, 6); yield return null; Snap("n_c_watching"); Stand(-.3f, 3.6f, 118, 8); yield return W(.4f); Snap("n_c_close"); }
            if (Want("d")) { Stand(-5.2f, 7.5f, 180, 26); B.Warp(new Vector3(-5.5f, 0, 5.4f), 100); B.Send(new Vector3(-4.6f, 0, 5.8f), new Vector3(-5.2f, 0, 2)); yield return W(1.6f); Snap("n_d_ghost"); Stand(-5.2f, 7.5f, 180, 26); B.Warp(new Vector3(-6.4f, 0, 5.6f), 90); B.Send(new Vector3(-2.4f, 0, 6f)); yield return W(1.9f); Snap("n_d_ghost2"); }
            if (Want("e")) { Stand(-.8f, -3.4f, 172, -4); yield return W(1.5f); Snap("n_e_crossing"); } if (Want("f")) { Stand(-9.9f, -6.2f, 200, 4); yield return W(1.2f); Snap("n_f_rope"); }
            if (Want("g")) { Stand(3.4f, -6.3f, 90, 6); D.crouch = true; yield return W(2.4f); Stand(4.6f, -6.3f, 90, 4); yield return W(1); Lantern.I.lit = true; yield return W(.3f); Snap("n_g_gap"); D.crouch = false; yield return W(1.5f); }
            if (Want("h")) { Stand(-5.4f, 3f, 270, 4); yield return W(1); Snap("n_h_tomb"); } if (Want("i")) { D.raise = false; R.gateOpen = true; yield return W(7.5f); Stand(0, -10.6f, 180, -2); yield return W(1); Snap("n_i_choir"); Stand(0, -13.6f, 180, 24); yield return W(.8f); Snap("n_i_altar"); }
            if (Want("j")) { L.gateClosed = false; D.raise = false; Stand(0, -13.2f, 0, 14); B.Warp(new Vector3(0, 0, -11.7f), 180); B.chase = true; B.state = Sexton.S.Barred; yield return W(2.6f); Lantern.I.lit = true; yield return W(.3f); Snap("n_j_barred"); B.chase = false; }
            if (Want("k")) { B.Warp(new Vector3(0, 0, 8), 0); R.people.Gather(new Vector3(0, 1.1f, -14.6f)); Stand(0, -13.95f, 0, 6); R.altarLight.intensity = 2.6f; yield return W(.7f); Snap("n_k_gathered"); R.altarLight.intensity = 0; }
            if (Want("l")) { P.frozen = false; Stand(-5.2f, 0, 0, 0); D.raise = true; yield return W(.6f); B.Warp(new Vector3(-5.2f, 0, 1.2f), 180); B.alert = 1; B.state = Sexton.S.Hunt; B.lastHeard = P.Feet; yield return W(.95f); Snap("n_l_grab"); yield return W(.5f); Snap("n_l_grab2"); yield return W(7); }
        }
        // ---------------------------------------------------------------- somebody who read the board
        bool Hold() { float d = Vector3.Distance(B.transform.position, P.Feet); if (heed) return Forewarning.I.Level == 2 && !R.Surging && held < 25; return careful && !R.Surging && held < 25 && d < (B.state == Sexton.S.Rounds ? 3.6f : 6f); }
        float held; IEnumerator Go(Vector3 to, float sp, float tol = .3f, bool rush = false)
        {
            var path = new System.Collections.Generic.List<Vector3>(); PathGrid.Find(P.HeadPos, to, .3f, path); path.Add(to); int i = 0; float tm = 0; while (i < path.Count && tm < 90)
            {
                Vector3 d = path[i] - P.HeadPos; d.y = 0; if (d.magnitude < tol) { i++; continue; } float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; bool h = !rush && Hold(); held = h ? held + Time.deltaTime : Mathf.Max(0, held - Time.deltaTime * 4); if (!h) D.yaw = Mathf.MoveTowardsAngle(D.yaw, ty, 200 * Time.deltaTime); D.crouch = L.Ceil(P.HeadPos + d.normalized * .45f) < .9f || L.Ceil(P.HeadPos) < .9f; D.speed = R.Surging && !rush ? Mathf.Max(sp, .9f) : sp; D.move = h ? Vector2.zero : new Vector2(0, Mathf.Clamp01(1.2f - Mathf.Abs(Mathf.DeltaAngle(D.yaw, ty)) / 60)); if (!h) tm += Time.deltaTime;
                if (R.deaths > dw) { dw = R.deaths; D.move = Vector2.zero; Log($"died during move to {to}, trace {B.Trace}, {B.Why}"); yield return W(6.5f); if (!Lantern.I.Held) { yield return Lamp(); } yield break; } yield return null;
            }
            D.move = Vector2.zero; if (tm >= 90) Check("reach " + to, false);
        }
        IEnumerator Lamp() { if (P.desk == null) yield break; var f = typeof(DesktopDriver).GetField("holdL", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); f.SetValue(D, false); yield return W(.6f); D.ToggleLantern(); D.raise = true; yield return W(1); }
        IEnumerator Touch(Vector3 at) { Vector3 d = at - P.HeadPos; D.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; D.reachTarget = at; D.reach = true; yield return W(2.2f); D.reach = false; yield return W(.3f); }
        Marker At(float x, float z) => Marker.All.Find(m => Mathf.Abs(m.transform.position.x - x) < 1 && Mathf.Abs(m.transform.position.z - z) < 1);
        IEnumerator Haul(BellRope r, float sp) { float t = 0; int d0 = R.deaths; while (!r.rung && t < 120 && R.deaths == d0) { t += Time.deltaTime; Vector3 d = r.transform.position - P.HeadPos; D.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; bool close = !R.Surging && Vector3.Distance(B.transform.position, P.Feet) < 3; D.reach = !close; if (!close) D.reachAngle += Time.deltaTime * sp; yield return null; } D.reach = false; Log($"rope took {t:0} s, rung {r.rung}, alert {B.alert:0.00}, beast {B.state} {B.transform.position}"); }
        IEnumerator Easy() { Difficulty.Easier = true; heed = true; yield return Run(); Log($"rattles {Count("dredged_rattle")}, all-clears {Count("dredged_ebb")}"); Check("it warned", Count("dredged_rattle") > 8); }
        IEnumerator Run()
        {
            Check("starts dry on the porch", P.OnLedge); yield return W(1); yield return Go(new Vector3(.45f, 0, 16.05f), .4f, .15f); yield return Touch(At(.62f, 15.42f).transform.position); Check("porch mark logs", At(.62f, 15.42f).logged); yield return Lamp(); Check("lantern in hand", Lantern.I.Held);
            yield return Go(new Vector3(0, 0, 12.9f), .4f); Check("chest-deep", P.Depth > 1.15f); Check("lantern held high stays lit", Lantern.I.lit); Check("eyes above water", P.HeadPos.y - L.waterY > .3f); int s0 = Votive.Snuffed; float t = 0; while (t < 16) { t += Time.deltaTime; yield return null; } Log($"candles out {Votive.Snuffed - s0}, nearest {B.Closest:0.0}"); Check("candles go out as it comes up the nave", Votive.Snuffed - s0 >= 4); Check("still alive in the doorway", R.deaths == 0);
            yield return Go(new Vector3(0, 0, 9.4f), .45f); yield return Go(new Vector3(-5.2f, 0, 8.2f), .45f); yield return Go(new Vector3(-5.6f, 0, 3.2f), .45f); yield return Go(new Vector3(-8.0f, 0, 3f), .45f, .2f); Check("up on the tomb", P.OnLedge); yield return Touch(At(-8.5f, 3f).transform.position); Check("aisle mark logs", At(-8.5f, 3f).logged);
            yield return Bell(0, new Vector3(-10.35f, 0, -7.2f), new Vector3(-13.85f, 0, -6.25f), At(-14.4f, -6.25f)); Check("first bell", R.bells >= 1); Check("they turned round", R.people.mood == Congregation.Mood.Watching);
            yield return Bell(1, new Vector3(10.35f, 0, -7.2f), new Vector3(13.85f, 0, -6.35f), At(14.4f, -6.35f)); Check("second bell", R.bells == 2); Log("deaths " + R.deaths);
            t = 0; while (L.gateClosed && t < 40) { t += Time.deltaTime; yield return null; } Check("rood gate raised", !L.gateClosed); Log($"moved in the pews {R.people.Moved}");
            for (int k = 0; k < 7 && P.HeadPos.z > -13f; k++)
            {
                if (R.deaths > dw) { dw = R.deaths; yield return W(6.5f); yield return Lamp(); } t = 0; while (t < 70 && !(R.Surging && Vector3.Distance(B.transform.position, P.Feet) > 3.5f)) { t += Time.deltaTime; yield return null; }
                float x = P.HeadPos.x; if (Mathf.Abs(x) > 3.2f) yield return Go(new Vector3(Mathf.Sign(x) * 3.7f, 0, -6.3f), .7f); if (R.deaths > dw) continue; float c0 = Time.time; yield return Go(new Vector3(0, 0, -13.6f), 1f, .25f, true); Log($"dash {Time.time - c0:0.0} s, at {P.Feet}, beast {B.state} {Vector3.Distance(B.transform.position, P.Feet):0.0} m away");
            }
            Check("reached the choir", P.HeadPos.z < -13f && P.OnLedge); Check("chase happened", R.beat == 6); yield return W(4); Check("it could not follow", B.state == Sexton.S.Barred && !P.frozen); Log($"it is {B.state} at {B.transform.position}");
            D.raise = false; yield return Go(new Vector3(0, 0, -14.0f), .5f, .12f); Marker f = Marker.All.Find(m => m.final); yield return Touch(f.transform.position); t = 0; while (R.Ended != "complete" && t < 45) { t += Time.deltaTime; yield return null; } Check("ending plays", R.Ended == "complete"); Check("it went past your legs", B.brushes > 0); Check("they came to the altar", R.people.mood == Congregation.Mood.Gathered); Log($"total deaths {R.deaths}, brushes {B.brushes}, chords {R.chords}, candles {Votive.Snuffed}, trace {B.Trace}");
        }
        IEnumerator Bell(int i, Vector3 stand, Vector3 tomb, Marker m)
        {
            var r = R.ropes[i]; for (int k = 0; k < 6 && !(m.logged && r.rung); k++)
            {
                if (R.deaths > dw) { dw = R.deaths; yield return W(6.5f); yield return Lamp(); }
                if (!m.logged) { yield return Go(tomb, .5f, .2f); if (R.deaths > dw || !P.OnLedge) continue; yield return Touch(m.transform.position); if (!m.logged) continue; Log($"mark {i + 2} logged, deaths {R.deaths}"); }
                yield return Go(stand, .4f, .15f); if (R.deaths > dw) continue; yield return Haul(r, 60); if (R.deaths > dw || !r.rung) continue; yield return Go(tomb, .75f, .2f, true); Log($"back on the tomb {P.OnLedge}, beast {Vector3.Distance(B.transform.position, P.Feet):0.0} m, {B.state}"); if (R.deaths > dw) continue; float t = 0; while (t < 9 || t < 60 && Vector3.Distance(B.transform.position, P.Feet) < 5.5f) { t += Time.deltaTime; yield return null; } Check("the tomb is safe", R.deaths == dw);
            }
        }
        /// it goes through your legs, and only that
        IEnumerator Still()
        {
            yield return W(1); yield return Lamp(); R.beat = 4; int brushed = 0; for (int k = 0; k < 8; k++)
            {
                Random.InitState(40 + k); Stand(-5.3f, 4f, 180); D.move = Vector2.zero; B.Closest = 99; int d0 = R.deaths, b0 = B.brushes; B.Warp(new Vector3(-5.3f, 0, -2.5f), 0); yield return W(.5f); if (k % 2 == 0) B.Send(new Vector3(-5.1f, 0, 2.6f), new Vector3(-5.5f, 0, 6.5f), new Vector3(-1, 0, 10)); else { B.lastHeard = P.Feet; B.alert = .6f; B.state = Sexton.S.Taste; } float t = 0; while (t < 17 && R.deaths == d0) { t += Time.deltaTime; yield return null; } if (B.brushes > b0) brushed++; Log($"trial {k}: nearest {B.Closest:0.00} m, brushes {B.brushes - b0}, {(R.deaths > d0 ? "TAKEN " + B.Why : "left alone")}, trace {B.Trace}"); if (R.deaths > d0) { yield return W(7); yield return Lamp(); }
            }
            Check("standing still is always survived", R.deaths == 0); Check("it brushes past you", brushed >= 5);
        }
        IEnumerator Loud()
        {
            yield return W(2); yield return Lamp(); careful = false; for (int k = 0; k < 3; k++) { int d0 = R.deaths; R.beat = 4; Random.InitState(9 + k); Stand(k == 0 ? 0 : -5.3f, k == 2 ? 0 : 8, 180); B.Warp(new Vector3(0, 0, -6.6f), 0); float t = 0, pk = 0; while (R.deaths == d0 && t < 70) { t += Time.deltaTime; D.yaw += Time.deltaTime * 50; D.speed = 1; D.move = new Vector2(0, 1); pk = Mathf.Max(pk, B.alert); yield return null; } D.move = Vector2.zero; Log($"thrashing {k}: {(R.deaths > d0 ? "taken after " + t.ToString("0") + " s" : "survived 70 s")}, peak {pk:0.00}, trace {B.Trace}"); yield return W(7); yield return Lamp(); }
            Check("thrashing gets you taken", R.deaths >= 2); Check("wakes able to move, on stone", !P.frozen && P.OnLedge); Check("water where it was", Mathf.Abs(L.waterY) < .01f); Check("lantern back and lit", Lantern.I.lit); Check("mode board and way back present", FindFirstObjectByType<ModeBoard>() && FindFirstObjectByType<Passage>());
        }
        IEnumerator Parts()
        {
            yield return W(1); P.frozen = false; B.Warp(new Vector3(0, 0, 10), 0); B.enabled = false; R.beat = 4; Stand(-10.1f, -7.25f, 180); yield return W(1.8f); Check("a lamp left on the chest drowns", !Lantern.I.lit); yield return Lamp(); Check("held high it is out of the water", Lantern.I.transform.position.y > .0f); var tf = typeof(DesktopDriver); D.Seq(0, new Vector3(-.25f, .05f, .38f), 1, 1, 2.8f); yield return W(3.4f); Check("and can be lit again", Lantern.I.lit); var watch = StartCoroutine(Watch());
            Vector3 hook = Vector3.zero; foreach (var h in FindObjectsByType<LanternHook>(FindObjectsSortMode.None)) if (h.tip.position.x < -8) hook = h.tip.position; Vector3 loc = Quaternion.Inverse(Quaternion.Euler(0, D.yaw, 0)) * (hook - P.HeadPos); Log($"hook {hook}, {loc} from the head"); Check("hook is in reach", loc.magnitude < 1.25f); D.raise = false; D.Seq(0, loc + Vector3.up * .1f, 1, 0, .5f); D.Seq(0, loc + Vector3.up * .1f, 0, 0, .3f); typeof(DesktopDriver).GetField("holdL", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(D, false); yield return W(1.6f); Check("lantern hangs on the hook", Lantern.I.Hung != null && Lantern.I.lit); Check("above the water", Lantern.I.transform.position.y > .3f);
            var r = R.ropes[0]; float n0 = 0; System.Action<Vector3, float, bool> ear = (a, k, p) => n0 = Mathf.Max(n0, k); NoiseBus.Heard += ear; float t = 0; D.yaw = Mathf.Atan2(r.transform.position.x - P.HeadPos.x, r.transform.position.z - P.HeadPos.z) * Mathf.Rad2Deg; D.reach = true; while (r.pulled < .8f && t < 40) { t += Time.deltaTime; D.reachAngle += Time.deltaTime * 55; yield return null; } float slow = n0, ts = t; n0 = 0; t = 0; while (!r.rung && t < 40) { t += Time.deltaTime; D.reachAngle += Time.deltaTime * 260; yield return null; } D.reach = false; NoiseBus.Heard -= ear; Log($"slow hauling noise {slow:0.00} over {ts:0} s, fast {n0:0.00} over {t:0} s"); Check("rope rings the bell", r.rung && R.bells == 1); Check("hauling hard is louder", n0 > slow + .15f);
            // take it down again, through the gap, crouched
            loc = Quaternion.Inverse(Quaternion.Euler(0, D.yaw, 0)) * (Lantern.I.transform.position + Vector3.up * .12f - P.HeadPos); D.Seq(0, loc, 0, 0, .5f); D.Seq(0, loc, 1, 0, .4f); typeof(DesktopDriver).GetField("holdL", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(D, true); D.raise = true; yield return W(1.4f); Check("lantern comes off the hook", Lantern.I.Held); careful = false; Stand(2.4f, -6.9f, 90); D.yaw = 90; D.move = new Vector2(0, 1); D.speed = .6f; D.crouch = false; yield return W(3.5f); Log($"standing, stopped at {P.HeadPos.x:0.0}"); Check("too low to walk into", P.HeadPos.x < 3.9f); D.move = Vector2.zero; Check("still lit going into the gap", Lantern.I.lit); yield return Go(new Vector3(9.2f, 0, -6.3f), .6f); StopCoroutine(watch); Check("through the gap crouched", P.HeadPos.x > 8.5f && !D.crouch); Check("lantern survived it", Lantern.I.lit);
            // the fallen bell pulls it
            B.enabled = true; B.Warp(new Vector3(-6, 0, -5.6f), 90); Stand(3.0f, -3.6f, 215); yield return W(.4f); var f = Instantiate(StonePouch.I.prefab, new Vector3(2.2f, .9f, -4.2f), Quaternion.identity); f.gameObject.SetActive(true); f.Launch((new Vector3(1.75f, .45f, -5.35f) - f.transform.position).normalized * 5, Vector3.zero); yield return W(.6f); Check("a stone rings the fallen bell", FallenBell.Struck == 1); Check("and it goes there", (B.state == Sexton.S.Taste || B.state == Sexton.S.Hunt) && Vector3.Distance(B.lastHeard, new Vector3(1.75f, B.lastHeard.y, -5.35f)) < 1.7f);
            // it never leaves deep water, and never passes the closed gate
            Stand(-8f, 3f, 90); float shallow = 9, zmin = 9; R.beat = 5; for (t = 0; t < 45; t += Time.deltaTime) { if (Mathf.Repeat(t, 9) < .03f) B.Called(t < 20 ? P.Feet : new Vector3(0, 0, -13)); shallow = Mathf.Min(shallow, L.Depth(B.transform.position)); zmin = Mathf.Min(zmin, B.transform.position.z); yield return null; } Log($"shallowest {shallow:0.00} m, furthest {zmin:0.0}"); Check("stays in deep water", shallow > .6f); Check("cannot pass the closed gate", zmin > -9f); Check("safe on the tomb while it circles", R.deaths == 0);
        }
    }
}
#endif
