using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stillwater.EditorTools
{
    /// Assembles Assets/Scenes/DrownedNave.unity, and adds the way there to the cistern ledge.
    public static partial class SceneBuilder
    {
        const string NavePath = "Assets/Scenes/DrownedNave.unity";
        static void NaveMaterials()
        {
            Mt.Clear(); foreach (var f in Directory.GetFiles(MatDir, "*.mat")) { var m = AssetDatabase.LoadAssetAtPath<Material>(f.Replace('\\', '/')); Mt[m.name] = m; }
            Mat("Linen", "Stillwater/Prop", m => { m.SetFloat("_Detail", 4.2f); m.SetFloat("_DetailAmt", .8f); m.SetFloat("_Metal", 0); m.SetFloat("_Wrap", .25f); }); Mat("Wax", "Stillwater/Prop", m => { m.SetFloat("_DetailAmt", .1f); m.SetFloat("_Metal", 0); m.SetFloat("_Wrap", .5f); m.SetColor("_Emit", new Color(.055f, .026f, .008f)); });
            Mat("Drowned", "Stillwater/Prop", m => { m.SetFloat("_Detail", 2.1f); m.SetFloat("_DetailAmt", .5f); m.SetFloat("_Wrap", .4f); m.SetFloat("_Metal", 0); m.SetColor("_Tint", new Color(.86f, .92f, .82f)); m.SetColor("_Emit", new Color(.0035f, .0045f, .0040f)); }); Mat("Pew", "Stillwater/Prop", m => { m.SetFloat("_Detail", 1.5f); m.SetFloat("_DetailAmt", .7f); m.SetFloat("_Metal", 0); }); Mat("CandleGlow", "Stillwater/Fx", m => { m.SetFloat("_Mode", 0); m.SetColor("_Color", new Color(1.55f, .66f, .17f)); });
        }
        [MenuItem("Stillwater/3. Build the Drowned Nave")]
        public static void BuildNave() { Import(); NaveMaterials(); Nave(); AddWayDown(); AssetDatabase.SaveAssets(); Debug.Log("[SW] NAVE OK"); }

        static void Nave()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.skybox = null; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; Lightmapping.lightingSettings = new LightingSettings { bakedGI = false, realtimeGI = false, autoGenerate = false };
            var level = Go("Level", null, Vector3.zero).transform; var map = level.gameObject.AddComponent<LevelMap>(); map.nave = true; map.gate = new Vector4(0, -9.0f, 1.4f, .16f); map.data = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Generated/navemap.bytes"); map.Load(); var stone = Go("Stone", level, Vector3.zero).transform; var bonesT = Go("Bones", level, Vector3.zero).transform;
            foreach (var k in M.Keys.Where(k => k.StartsWith("nstone_")).ToArray()) Put(k, "Stone", stone, Vector3.zero).isStatic = true; foreach (var k in M.Keys.Where(k => k.StartsWith("nbones_")).ToArray()) Put(k, "Bone", bonesT, Vector3.zero).isStatic = true;
            Asset("nwater", WaterMesh(map)); var water = Put("nwater", "Water", level, Vector3.zero, null, 1, false); water.layer = 4;
            var sys = Go("Systems", null, Vector3.zero).transform; var sg = sys.gameObject.AddComponent<ShaderGlobals>(); sg.stone = Tex("tex_stone"); sg.grain = Tex("tex_grain"); sg.water = Tex("tex_water"); sg.caustic = Tex("tex_caustic"); sg.ambient = new Color(.013f, .019f, .022f); sg.fog = .058f; sg.Apply(); Go("Sound", sys, Vector3.zero).AddComponent<Sfx>(); Go("Water simulation", sys, Vector3.zero).AddComponent<WaterSim>().shader = Shader.Find("Hidden/Stillwater/Ripple"); Go("Water mirror", sys, Vector3.zero).AddComponent<WaterMirror>(); Go("Microphone", sys, Vector3.zero).AddComponent<MicListener>(); Go("Forewarning", sys, Vector3.zero).AddComponent<Forewarning>();
            var fx = Go("Particles", sys, Vector3.zero).AddComponent<Fx>(); fx.spray = Parts("Spray", fx.transform, "Spray", 1.1f, .3f); fx.steam = Parts("Steam", fx.transform, "Steam", -.05f, 1.5f); fx.drip = Parts("Drip", fx.transform, "Spray", 1, 1); var dr = fx.drip.GetComponent<ParticleSystemRenderer>(); dr.renderMode = ParticleSystemRenderMode.Stretch; dr.lengthScale = 5; dr.velocityScale = .01f;
            var props = Go("Props", null, Vector3.zero).transform; var rng = new System.Random(17); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            // the porch
            Lamp("Porch light", props, new Vector3(.1f, 3.3f, 16f), LightType.Spot, new Color(1, .70f, .40f), 5, 8, false, 100).transform.rotation = Quaternion.Euler(82, 180, 0); Put("entryshaft", "ShaftWarm", props, new Vector3(.1f, .28f, 16f), null, .95f, false);
            GameObject Board(Vector3 p, Vector3 size, float yaw, string text, float ts) => Slab(props, p, size, Quaternion.Euler(-24, yaw, 0) * Quaternion.Euler(0, 180, 0), text, ts);
            Board(new Vector3(-1.28f, .98f, 15.72f), new Vector3(.76f, .54f, .03f), 34, "ntext_orders", .98f); Put("ntext_title", "Letter", props, WallPoint(map, new Vector3(1.6f, 0, 14f), Vector3.back, .06f) + new Vector3(-1.6f, 2.98f, 0), Quaternion.Euler(0, 180, 0), 1.25f);
            {
                var b = Board(new Vector3(-.60f, .97f, 15.36f), new Vector3(.56f, .42f, .03f), 15, "text_mode", .9f); b.name = "Mode board"; var m = b.AddComponent<ModeBoard>(); Renderer Disc(float x) => Put("marker", "Brass", b.transform, new Vector3(x, .058f, -.004f), Quaternion.FromToRotation(Vector3.up, Vector3.back), .56f).GetComponent<Renderer>(); m.easier = Disc(-.135f); m.original = Disc(.135f); m.flame = new[] { -.135f, .135f }.Select(x => Quad("Chosen", b.transform, new Vector3(x, .058f, -.035f), .12f, "Glow")).ToArray();
            }
            WayBoard(props, new Vector3(1.30f, .97f, 15.75f), -36, "ntext_back", "BoneCisterns");

            // furniture
            var pews = Go("Pews", props, Vector3.zero).transform; var folk = new List<Transform>(); var flock = Go("Congregation", props, Vector3.zero); foreach (var z in new[] { 9f, 7.6f, 6.2f, 4.8f, 3.4f, 2f, .6f, -.8f }) foreach (int s in new[] { -1, 1 })
                {
                    Put("pew", "Pew", pews, new Vector3(s * 1.83f, .31f + R(-.03f, .03f), z), Quaternion.Euler(R(-1.5f, 1.5f), 180 + R(-2, 2), R(-1.5f, 1.5f)));
                    if (z > 8.5f) continue; foreach (var dx in new[] { -.5f, .12f, .62f }) if (R(0, 1) < .34f) { var f = Put("mourner", "Linen", flock.transform, new Vector3(s * 1.83f + dx + R(-.06f, .06f), .36f + R(-.06f, .06f), z + .02f), Quaternion.Euler(R(4, 16), 180 + R(-7, 7), R(-6, 6)), R(.96f, 1.07f), false); folk.Add(f.transform); }
                }
            var con = flock.AddComponent<Congregation>(); con.people = folk.ToArray(); Debug.Log("[SW] congregation of " + folk.Count);
            var fb = Put("bell", "Iron", props, new Vector3(1.75f, -.52f, -5.35f), Quaternion.Euler(13, 40, -9), 1.06f); fb.AddComponent<FallenBell>();
            var gate = Put("roodgate", "Iron", props, new Vector3(0, 0, -9.0f)); Put("organ", "Iron", props, new Vector3(0, .15f, -15.95f), null, .98f); Put("altar", "Bone", props, new Vector3(0, .15f, -14.8f));
            Put("ntext_scratch", "Letter", props, WallPoint(map, new Vector3(-6.6f, 1.05f, -5f), Vector3.forward, .035f), Quaternion.identity, 1.0f);

            // ropes, each with a hook beside it
            BellRope Rope(Vector3 p) { var g = Go("Bell rope", props, p); var r = g.AddComponent<BellRope>(); r.rope = Put("bellrope", "Linen", g.transform, new Vector3(0, -.12f, 0)).transform; return r; }
            var ropes = new[] { Rope(new Vector3(-10.4f, 0, -7.75f)), Rope(new Vector3(10.4f, 0, -7.75f)) };
            void Hook(Vector3 from, Vector3 dir) { var p = WallPoint(map, from, dir, 0); var g = Put("hook", "Brass", props, p, Quaternion.LookRotation(-dir), 1.7f); var h = g.AddComponent<LanternHook>(); h.tip = Go("Tip", g.transform, new Vector3(0, .02f, .19f)).transform; Put("ntext_lamp", "Letter", props, WallPoint(map, from, dir, .04f) + Vector3.up * .24f, Quaternion.LookRotation(dir), 1); }
            Hook(new Vector3(-9.85f, .78f, -7.4f), Vector3.back); Hook(new Vector3(9.85f, .78f, -7.4f), Vector3.back); Hook(new Vector3(-2.0f, .86f, 11.2f), Vector3.forward); Hook(new Vector3(2.6f, .80f, 1.5f), Vector3.right); Hook(new Vector3(-2.6f, .80f, -1.5f), Vector3.left);

            // light: the open tower, a candle bank at each tomb, the altar
            var tl = Lamp("Tower light", props, new Vector3(0, 8.7f, -6.3f), LightType.Spot, new Color(.55f, .72f, .95f), 6.5f, 17, false, 58); tl.transform.rotation = Quaternion.Euler(90, 0, 0); Asset("nshaft", Tube(2.5f, -.05f, 1.35f, 8.8f, 28)); var shaft = Put("nshaft", "Shaft", props, new Vector3(0, 0, -6.3f), null, 1, false);
            var flames = new[] { new Vector3(0, .215f, 0), new Vector3(.075f, .145f, .03f), new Vector3(-.07f, .175f, .035f) };
            void Bank(Vector3 p, float glow) { Put("candles", "Wax", props, p, Quaternion.Euler(0, R(0, 360), 0), 1.1f, false); Quad("Candle flame", props, p + new Vector3(0, .24f, 0), .26f, "CandleGlow"); Quad("Candle flame", props, p + new Vector3(.05f, .17f, .04f), .16f, "CandleGlow"); Lamp("Candlelight", props, p + new Vector3(0, .45f, 0), LightType.Point, new Color(1, .56f, .22f), glow, 4.2f); }
            Bank(new Vector3(-8.35f, .06f, 3.62f), .75f); Bank(new Vector3(8.35f, .06f, 6.9f), .75f); Bank(new Vector3(-14.25f, .06f, -5.6f), .75f); Bank(new Vector3(14.25f, .06f, -7.0f), .75f);
            var al = Lamp("Altar light", props, new Vector3(0, 1.75f, -14.3f), LightType.Point, new Color(1, .60f, .26f), 0, 7.5f); var af = new List<Renderer>(); foreach (var x in new[] { -.68f, .68f }) { Put("candles", "Wax", props, new Vector3(x, 1.105f, -14.85f), Quaternion.Euler(0, x * 200, 0), 1.0f, false); foreach (var q in flames) af.Add(Quad("Altar flame", props, new Vector3(x, 1.12f, -14.85f) + q, .17f, "CandleGlow")); }

            // survey marks: the porch, four tombs, the altar
            Mark(props, new Vector3(.62f, 1.0f, 15.42f), Vector3.up, new Vector3(0, 0, 16.2f), 180, true); Mark(props, new Vector3(-8.52f, 1.46f, 3f), Vector3.right, new Vector3(-8.0f, 0, 3f), 90, false); Mark(props, new Vector3(8.52f, 1.46f, 7.5f), Vector3.left, new Vector3(8.0f, 0, 7.5f), 270, false); Mark(props, new Vector3(-14.42f, 1.46f, -6.25f), Vector3.right, new Vector3(-13.85f, 0, -6.25f), 90, false); Mark(props, new Vector3(14.42f, 1.46f, -6.35f), Vector3.left, new Vector3(13.85f, 0, -6.35f), 270, false);
            var last = Mark(props, new Vector3(0, 1.12f, -14.62f), Vector3.up, Vector3.zero, 0, false); last.final = true;

            // what floats
            var loose = Go("Loose", props, Vector3.zero).transform; foreach (var p in new[] { new Vector2(.3f, 11.0f), new Vector2(-.35f, 9.6f), new Vector2(.25f, 8.3f), new Vector2(-.2f, 6.8f), new Vector2(.35f, 5.4f), new Vector2(-.3f, 4.1f), new Vector2(.2f, 2.6f), new Vector2(-.25f, 1.2f), new Vector2(.3f, -.3f), new Vector2(-.5f, -2.4f), new Vector2(-5.2f, 9.8f), new Vector2(-5.6f, 6.4f), new Vector2(-5.0f, .6f), new Vector2(5.4f, 9.4f), new Vector2(5.0f, 4.4f), new Vector2(5.6f, .2f), new Vector2(-1.6f, -7.4f), new Vector2(-7.6f, -5.6f), new Vector2(-11.2f, -5.4f), new Vector2(9.0f, -5.4f), new Vector2(11.6f, -6.0f) })
            {
                var g = Put("votive", "Wax", loose, new Vector3(p.x, 0, p.y), Quaternion.Euler(0, R(0, 360), 0), 1.25f, false); var f = g.AddComponent<Floater>(); f.radius = .085f; f.ride = .012f; f.loud = .25f; f.upright = true; var v = g.AddComponent<Votive>(); v.flame = Quad("Flame", g.transform, new Vector3(0, .075f, 0), .17f, "CandleGlow");
            }
            foreach (var p in new[] { new Vector2(-4.6f, 8.2f), new Vector2(6.3f, 2.8f), new Vector2(-6.2f, -.8f), new Vector2(-8.6f, -7.2f), new Vector2(8.4f, -7.4f), new Vector2(4.9f, 11f) }) Float("skull", "Bone", loose, p, .085f, .012f, .55f, "stone_clack", R(0, 360), true); foreach (var p in new[] { new Vector2(4.4f, 6.9f), new Vector2(-6.4f, 4.6f), new Vector2(-3.0f, -5.0f) }) Float("lid", "Gear", loose, p, .27f, 0, .75f, "debris_knock", R(0, 360), false);
            var skullP = Proto("skull", "Bone", .085f, .012f, .55f, "stone_clack", false); var pebP = Proto("pebble", "Bone", .022f, 0, .85f, "stone_clack", true); skullP.transform.SetParent(props); pebP.transform.SetParent(props);

            var beast = Swimmer(new Vector3(-2.2f, -.42f, -6.8f)); var rig = Player(); var spawn = Go("Spawn", null, new Vector3(0, .3f, 16.2f), Quaternion.Euler(0, 180, 0)).transform; rig.GetComponentInChildren<StonePouch>().prefab = pebP;
            var d = Go("Director", sys, Vector3.zero).AddComponent<NaveDirector>(); d.beast = beast; d.ropes = ropes; d.people = con; d.gate = gate.transform; d.towerLight = tl; d.altarLight = al; d.altarFlames = af.ToArray(); d.shaft = shaft.GetComponent<Renderer>(); d.spawn = spawn; d.skullPrefab = skullP; d.organ = new Vector3(0, 2.6f, -15.7f); d.tally = Go("Tally of the lost", props, new Vector3(-.9f, .30f, 16.5f)).transform; d.dome = rig.cam.transform.Find("Overlay").GetComponent<Renderer>();
            EditorSceneManager.SaveScene(scene, NavePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene(NavePath, true) };
        }
        static void WayBoard(Transform props, Vector3 p, float yaw, string text, string to)
        {
            var b = Slab(props, p, new Vector3(.50f, .34f, .03f), Quaternion.Euler(-24, yaw, 0) * Quaternion.Euler(0, 180, 0), text, 1); b.name = "Way to " + to; var w = b.AddComponent<Passage>(); w.scene = to; w.disc = Put("marker", "Brass", b.transform, new Vector3(0, .0f, -.004f), Quaternion.FromToRotation(Vector3.up, Vector3.back), .56f).GetComponent<Renderer>();
        }
        /// One plate on the cistern ledge. Everything already in that scene stays as it is.
        static void AddWayDown()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath); if (UnityEngine.Object.FindFirstObjectByType<Passage>()) { Debug.Log("[SW] way down already there"); return; } WayBoard(GameObject.Find("Props").transform, new Vector3(2.35f, .98f, 15.35f), -48, "ntext_go", "DrownedNave"); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); Debug.Log("[SW] way down added");
        }
        static Sexton Swimmer(Vector3 at)
        {
            var g = Go("The Sexton", null, at); var d = g.AddComponent<Sexton>(); var js = JsonUtility.FromJson<RigJson>(FlattenRig(File.ReadAllText(Src + "/sexton_rig.json"))); const int k = 15; d.bones = new Transform[k]; d.heads = new Vector3[k]; d.tails = new Vector3[k]; for (int i = 0; i < k; i++) { d.heads[i] = js.H(i); d.tails[i] = js.T(i); }
            for (int i = 0; i < k; i++) { int par = i < 10 ? -1 : i == 10 ? 0 : i % 2 == 1 ? 1 : i - 1; var b = Go("bone " + i, par < 0 ? g.transform : d.bones[par], Vector3.zero).transform; b.position = g.transform.TransformPoint(i == 0 ? d.tails[0] : d.heads[i]); b.rotation = g.transform.rotation; d.bones[i] = b; }
            var binds = d.bones.Select(b => b.worldToLocalMatrix * g.transform.localToWorldMatrix).ToArray(); foreach (var (mesh, mat) in new[] { ("sexton", "Drowned"), ("sexton_hair", "Hair") }) { M[mesh].bindposes = binds; EditorUtility.SetDirty(M[mesh]); var s = Go(mesh, g.transform, Vector3.zero).AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = M[mesh]; s.bones = d.bones; s.rootBone = d.bones[0]; s.sharedMaterial = Mt[mat]; s.localBounds = new Bounds(new Vector3(0, 0, -1.4f), new Vector3(6, 6, 6)); s.quality = SkinQuality.Bone4; s.shadowCastingMode = ShadowCastingMode.Off; } return d;
        }
    }
}
