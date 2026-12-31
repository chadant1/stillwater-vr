using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Stillwater.EditorTools
{
    /// Imports Tools/gen/out and assembles Assets/Scenes/BoneCisterns.unity from it.
    public static partial class SceneBuilder
    {
        const string Src = "Tools/gen/out", MeshDir = "Assets/Generated/Meshes", TexDir = "Assets/Generated/Textures", MatDir = "Assets/Generated/Materials", ScenePath = "Assets/Scenes/BoneCisterns.unity";
        static readonly Dictionary<string, Mesh> M = new Dictionary<string, Mesh>(); static readonly Dictionary<string, Material> Mt = new Dictionary<string, Material>();
        [Serializable] class Rig { public string[] names; public float[] flat; }

        [MenuItem("Stillwater/2. Import assets and build scene")]
        public static void BuildAll()
        {
            Import(); Build(); AssetDatabase.SaveAssets(); Debug.Log("[SW] SCENE OK");
        }

        // ---------------------------------------------------------------- import
        static Mesh ReadMesh(string path)
        {
            var b = File.ReadAllBytes(path); int nv = BitConverter.ToInt32(b, 4), nt = BitConverter.ToInt32(b, 8), fl = BitConverter.ToInt32(b, 12), o = 16; var f = new float[nv * 3];
            Vector3[] V3() { Buffer.BlockCopy(b, o, f, 0, nv * 12); o += nv * 12; var a = new Vector3[nv]; for (int i = 0; i < nv; i++) a[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return a; }
            var p = V3(); var n = V3(); var c = new Color32[nv]; for (int i = 0; i < nv; i++, o += 4) c[i] = new Color32(b[o], b[o + 1], b[o + 2], b[o + 3]); var t = new int[nt * 3]; Buffer.BlockCopy(b, o, t, 0, nt * 12); o += nt * 12;
            var m = new Mesh { name = Path.GetFileNameWithoutExtension(path), indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = p; m.normals = n; m.colors32 = c; m.SetUVs(0, p); m.triangles = t;
            if (fl == 1) { var w = new BoneWeight[nv]; int k = o + nv * 4; for (int i = 0; i < nv; i++) { float W(int j) => BitConverter.ToSingle(b, k + (i * 4 + j) * 4); w[i] = new BoneWeight { boneIndex0 = b[o + i * 4], boneIndex1 = b[o + i * 4 + 1], boneIndex2 = b[o + i * 4 + 2], boneIndex3 = b[o + i * 4 + 3], weight0 = W(0), weight1 = W(1), weight2 = W(2), weight3 = W(3) }; } m.boneWeights = w; }
            m.RecalculateBounds(); if (fl == 0) MeshUtility.Optimize(m); return m;
        }
        static void Import()
        {
            foreach (var d in new[] { MeshDir, TexDir, MatDir, "Assets/Resources/Audio", "Assets/Scenes" }) Directory.CreateDirectory(d);
            var names = new HashSet<string>();
            AssetDatabase.StartAssetEditing();
            foreach (var f in Directory.GetFiles(Src, "*.swm"))
            {
                string n = Path.GetFileNameWithoutExtension(f), ap = $"{MeshDir}/{n}.asset"; names.Add(n); if (File.Exists(ap) && File.GetLastWriteTimeUtc(ap) > File.GetLastWriteTimeUtc(f)) continue;
                AssetDatabase.CreateAsset(ReadMesh(f), ap);
            }
            foreach (var f in Directory.GetFiles(MeshDir, "*.asset")) { string n = Path.GetFileNameWithoutExtension(f); if (!names.Contains(n) && (n.StartsWith("stone_") || n.StartsWith("bones_") || n.StartsWith("nstone_") || n.StartsWith("nbones_"))) AssetDatabase.DeleteAsset(f.Replace('\\', '/')); }
            foreach (var f in Directory.GetFiles(Src + "/audio", "*.wav")) { string to = "Assets/Resources/Audio/" + Path.GetFileName(f); if (!File.Exists(to) || File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(to)) File.Copy(f, to, true); }
            File.Copy(Src + "/levelmap.bytes", "Assets/Generated/levelmap.bytes", true); if (File.Exists(Src + "/navemap.bytes")) File.Copy(Src + "/navemap.bytes", "Assets/Generated/navemap.bytes", true);
            foreach (var f in Directory.GetFiles(Src, "*.rgba"))
            {
                string to = $"{TexDir}/{Path.GetFileNameWithoutExtension(f)}.png"; if (File.Exists(to) && File.GetLastWriteTimeUtc(to) > File.GetLastWriteTimeUtc(f)) continue;
                var b = File.ReadAllBytes(f); int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4); var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true); var px = new byte[w * h * 4]; Buffer.BlockCopy(b, 8, px, 0, px.Length); t.LoadRawTextureData(px); t.Apply(); File.WriteAllBytes(to, t.EncodeToPNG());
            }
            AssetDatabase.StopAssetEditing(); AssetDatabase.Refresh();
            foreach (var f in Directory.GetFiles(TexDir, "*.png"))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); if (!ti.sRGBTexture && ti.anisoLevel == 4) continue; ti.sRGBTexture = false; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.alphaIsTransparency = false; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_5x5 }); ti.SaveAndReimport();
            }
            foreach (var f in Directory.GetFiles("Assets/Resources/Audio", "*.wav"))
            {
                var ai = (AudioImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); bool longer = new FileInfo(f).Length > 700000; var s = ai.defaultSampleSettings; var want = longer ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; if (s.compressionFormat == want && s.preloadAudioData) continue; s.compressionFormat = want; s.loadType = longer ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.quality = .6f; s.preloadAudioData = true; ai.defaultSampleSettings = s; ai.SaveAndReimport();
            }
            M.Clear(); foreach (var f in Directory.GetFiles(MeshDir, "*.asset")) { var m = AssetDatabase.LoadAssetAtPath<Mesh>(f.Replace('\\', '/')); M[m.name] = m; }
        }

        // ---------------------------------------------------------------- helpers
        static Material Mat(string n, string shader, Action<Material> set = null)
        {
            string p = $"{MatDir}/{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } m.shader = Shader.Find(shader); m.enableInstancing = true; set?.Invoke(m); EditorUtility.SetDirty(m); Mt[n] = m; return m;
        }
        static GameObject Go(string n, Transform parent, Vector3 p, Quaternion? r = null) { var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localRotation = r ?? Quaternion.identity; return g; }
        static GameObject Put(string mesh, string mat, Transform parent, Vector3 p, Quaternion? r = null, float s = 1, bool shadow = true)
        {
            var g = Go(mesh, parent, p, r); g.transform.localScale = Vector3.one * s; g.AddComponent<MeshFilter>().sharedMesh = M[mesh]; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mt[mat]; mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; return g;
        }
        static Mesh Asset(string n, Mesh m) { m.name = n; string p = $"{MeshDir}/{n}.asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); M[n] = m; return m; }
        static Light Lamp(string n, Transform parent, Vector3 p, LightType t, Color c, float i, float range, bool shadow = false, float angle = 60)
        {
            var g = Go(n, parent, p); var l = g.AddComponent<Light>(); l.type = t; l.color = c; l.intensity = i; l.range = range; l.spotAngle = angle; l.innerSpotAngle = angle * .4f; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 1; l.shadowBias = .04f; l.shadowNormalBias = .3f; l.shadowNearPlane = .1f; l.lightmapBakeType = LightmapBakeType.Realtime; l.renderMode = LightRenderMode.ForcePixel; g.AddComponent<UniversalAdditionalLightData>(); return l;
        }
        static Mesh Tube(float r0, float y0, float r1, float y1, int seg)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2 / seg; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * r0 + Vector3.up * y0); v.Add(d * r1 + Vector3.up * y1); n.Add(d); n.Add(d); float k = i / (float)seg; u.Add(new Vector2(k, 0)); u.Add(new Vector2(k, 1)); if (i < seg) { int b = i * 2; t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 }); } }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        // ---------------------------------------------------------------- scene
        static void Build()
        {
            Mt.Clear(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.skybox = null; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; Lightmapping.lightingSettings = new LightingSettings { bakedGI = false, realtimeGI = false, autoGenerate = false };
            Mat("Stone", "Stillwater/Stone"); Mat("Water", "Stillwater/Water");
            Mat("Bone", "Stillwater/Prop", m => { m.SetFloat("_Detail", 2.6f); m.SetFloat("_DetailAmt", .55f); m.SetFloat("_Metal", 0); }); Mat("Gear", "Stillwater/Prop", m => { m.SetFloat("_Detail", 2.4f); m.SetFloat("_DetailAmt", .32f); }); Mat("Iron", "Stillwater/Prop", m => { m.SetFloat("_Detail", 1.6f); m.SetFloat("_DetailAmt", .75f); });
            Mat("Glove", "Stillwater/Prop", m => { m.SetFloat("_Detail", 2.2f); m.SetFloat("_DetailAmt", .2f); m.SetFloat("_Metal", 0); }); Mat("Brass", "Stillwater/Prop", m => { m.SetFloat("_Detail", 3f); m.SetFloat("_DetailAmt", .35f); }); Mat("Letter", "Stillwater/Prop", m => { m.SetFloat("_DetailAmt", .25f); m.SetFloat("_Metal", 0); m.SetColor("_Emit", new Color(.012f, .010f, .007f)); });
            Mat("Flesh", "Stillwater/Prop", m => { m.SetFloat("_Detail", 2.1f); m.SetFloat("_DetailAmt", .62f); m.SetFloat("_Wrap", .34f); m.SetColor("_Tint", new Color(.80f, .86f, .75f)); m.SetFloat("_Metal", 0); }); Mat("Hair", "Stillwater/Prop", m => { m.SetFloat("_DetailAmt", .2f); m.SetFloat("_Metal", 0); }); Mat("Cork", "Stillwater/Prop", m => { m.SetFloat("_DetailAmt", .1f); m.SetFloat("_Metal", 0); m.SetColor("_Emit", new Color(.05f, .02f, .006f)); });
            Mat("Glow", "Stillwater/Fx", m => { m.SetFloat("_Mode", 0); m.SetColor("_Color", new Color(3.2f, 1.5f, .45f)); }); Mat("Shaft", "Stillwater/Fx", m => { m.SetFloat("_Mode", 1); m.SetColor("_Color", new Color(.060f, .080f, .098f)); }); Mat("ShaftWarm", "Stillwater/Fx", m => { m.SetFloat("_Mode", 1); m.SetColor("_Color", new Color(.040f, .028f, .016f)); }); Mat("Fall", "Stillwater/Fx", m => { m.SetFloat("_Mode", 2); m.SetColor("_Color", new Color(.085f, .105f, .115f)); });
            Mat("Spray", "Stillwater/Fx", m => { m.SetFloat("_Mode", 3); m.SetFloat("_Lit", 1); m.SetColor("_Color", new Color(.5f, .5f, .47f)); }); Mat("Steam", "Stillwater/Fx", m => { m.SetFloat("_Mode", 3); m.SetFloat("_Lit", 1); m.SetColor("_Color", new Color(.10f, .10f, .10f)); }); Mat("Line", "Stillwater/Line"); Mat("Overlay", "Stillwater/Overlay");

            // level
            var level = Go("Level", null, Vector3.zero).transform; var map = level.gameObject.AddComponent<LevelMap>(); map.data = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Generated/levelmap.bytes"); map.Load(); var stone = Go("Stone", level, Vector3.zero).transform; var bonesT = Go("Bones", level, Vector3.zero).transform;
            foreach (var k in M.Keys.Where(k => k.StartsWith("stone_")).ToArray()) Put(k, "Stone", stone, Vector3.zero).isStatic = true; foreach (var k in M.Keys.Where(k => k.StartsWith("bones_")).ToArray()) Put(k, "Bone", bonesT, Vector3.zero).isStatic = true;
            Asset("water", WaterMesh(map)); var water = Put("water", "Water", level, Vector3.zero, null, 1, false); water.layer = 4;
            var sys = Go("Systems", null, Vector3.zero).transform; var sg = sys.gameObject.AddComponent<ShaderGlobals>(); sg.stone = Tex("tex_stone"); sg.grain = Tex("tex_grain"); sg.water = Tex("tex_water"); sg.caustic = Tex("tex_caustic"); sg.Apply(); Go("Sound", sys, Vector3.zero).AddComponent<Sfx>(); Go("Water simulation", sys, Vector3.zero).AddComponent<WaterSim>().shader = Shader.Find("Hidden/Stillwater/Ripple"); Go("Water mirror", sys, Vector3.zero).AddComponent<WaterMirror>(); Go("Microphone", sys, Vector3.zero).AddComponent<MicListener>();
            var fx = Go("Particles", sys, Vector3.zero).AddComponent<Fx>(); fx.spray = Parts("Spray", fx.transform, "Spray", 1.1f, .3f); fx.steam = Parts("Steam", fx.transform, "Steam", -.05f, 1.5f); fx.drip = Parts("Drip", fx.transform, "Spray", 1, 1); var dr = fx.drip.GetComponent<ParticleSystemRenderer>(); dr.renderMode = ParticleSystemRenderMode.Stretch; dr.lengthScale = 5; dr.velocityScale = .01f;
            var props = Go("Props", null, Vector3.zero).transform;

            // rotunda drain
            Put("floorgrate", "Iron", props, new Vector3(0, -.93f, 0)); Put("raingrate", "Iron", props, new Vector3(0, 6.75f, 0), null, 1, false); var dl = Lamp("Storm drain light", props, new Vector3(0, 8.5f, 0), LightType.Spot, new Color(.55f, .72f, .95f), 5.5f, 16, false, 64); dl.transform.rotation = Quaternion.Euler(90, 0, 0);
            Asset("shaft", Tube(2.6f, -.05f, .82f, 6.9f, 28)); Asset("fall_a", Tube(1.15f, -.05f, .74f, 6.9f, 26)); Asset("fall_b", Tube(.78f, -.05f, .52f, 6.9f, 20)); Asset("fall_c", Tube(.42f, -.05f, .28f, 6.9f, 14)); Asset("entryshaft", Tube(.95f, 0, .35f, 3.1f, 20)); var shaft = Put("shaft", "Shaft", props, Vector3.zero, null, 1, false); var fa = Put("fall_a", "Fall", props, Vector3.zero, null, 1, false); var fb = Put("fall_b", "Fall", props, Vector3.zero, Quaternion.Euler(0, 77, 0), 1, false); var fc = Put("fall_c", "Fall", props, Vector3.zero, Quaternion.Euler(0, 200, 0), 1, false);
            // entry
            Lamp("Entry grate light", props, new Vector3(.2f, 3.1f, 15.6f), LightType.Spot, new Color(1, .70f, .40f), 5, 8, false, 105).transform.rotation = Quaternion.Euler(80, 180, 0); Put("entryshaft", "ShaftWarm", props, new Vector3(.2f, .28f, 15.6f), null, 1, false); Put("bars", "Iron", props, new Vector3(0, .1f, 7.25f));
            Slab(props, new Vector3(-1.30f, .95f, 14.65f), new Vector3(.76f, .54f, .03f), Quaternion.Euler(-22, 14, 0) * Quaternion.Euler(0, 180, 0), "text_orders", .98f); Put("text_title", "Brass", props, new Vector3(1.30f, 1.02f, 14.5f), Quaternion.Euler(0, 166, 0), .86f); var post = Slab(props, new Vector3(1.30f, .98f, 14.46f), new Vector3(1.12f, .42f, .03f), Quaternion.Euler(0, 166, 0), null, 1); Put("text_scratch", "Letter", props, WallPoint(map, new Vector3(-2.6f, 1.25f, 11.2f), Vector3.left, .035f), Quaternion.Euler(0, 270, 0), 1.05f);

            ModeChoice(props, sys);

            // machinery
            var vg = Go("Sluice valve", props, new Vector3(0, .82f, -13.52f)); var valve = vg.AddComponent<Valve>(); valve.wheel = Put("valve", "Iron", vg.transform, Vector3.zero).transform; Put("valve_mount", "Iron", vg.transform, Vector3.zero);
            var gate = Put("exitgate", "Iron", props, new Vector3(6.85f, .02f, 0), Quaternion.Euler(0, 90, 0)); 
            // survey marks
            var m1 = Mark(props, new Vector3(0, 1.0f, 13.9f), Vector3.up, new Vector3(0, 0, 16.1f), 180, true); var m2 = Mark(props, new Vector3(-15.42f, 1.46f, 1.5f), Vector3.right, new Vector3(-14.95f, 0, 1.5f), 90, false); var m3 = Mark(props, WallPoint(map, new Vector3(-1.2f, 1.05f, -11.3f), Vector3.left, .03f), Vector3.right, new Vector3(-.7f, 0, -12f), 180, false); var m4 = Mark(props, new Vector3(19.25f, 1.0f, 9f), Vector3.up, Vector3.zero, 0, true); m4.final = true;
            var beacon = Put("beacon", "Brass", props, new Vector3(19.72f, .08f, 9f)); var bl = Lamp("Beacon light", props, new Vector3(19.72f, 1.28f, 9f), LightType.Point, new Color(1, .62f, .26f), 0, 9); var bf = Quad("Beacon flame", props, new Vector3(19.72f, 1.26f, 9f), .34f, "Glow"); bf.enabled = false; Lamp("Beacon ember", props, new Vector3(19.6f, 1.3f, 9f), LightType.Point, new Color(1, .5f, .18f), .9f, 5); Quad("Ember glow", props, new Vector3(19.72f, 1.22f, 9f), .10f, "Glow");

            // loose things
            var rng = new System.Random(8); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); var loose = Go("Loose", props, Vector3.zero).transform;
            foreach (var p in new[] { new Vector2(-11.2f, 9.6f), new Vector2(-13.7f, 7.7f), new Vector2(-9.3f, 7.4f), new Vector2(-11.7f, 4.7f), new Vector2(-9.4f, 1.2f), new Vector2(-12.1f, -1.6f), new Vector2(1.4f, 10.4f), new Vector2(-3.6f, 1.7f), new Vector2(3.2f, -3.4f) }) Float("lid", "Gear", loose, p, .27f, 0f, .75f, "debris_knock", R(0, 360), false);
            foreach (var p in new[] { new Vector2(-10.9f, 8.3f), new Vector2(-13.5f, 5.9f), new Vector2(-9.2f, 4.9f), new Vector2(-11.0f, 2.0f), new Vector2(-13.6f, -.9f), new Vector2(-9.5f, -1.9f), new Vector2(-1.8f, 11.2f), new Vector2(4.4f, 2.4f), new Vector2(-4.4f, -2.6f), new Vector2(.9f, -12.6f), new Vector2(7.6f, 10.0f) }) Float("skull", "Bone", loose, p, .085f, .012f, .55f, "stone_clack", R(0, 360), true);
            foreach (var p in new[] { new Vector2(-12.0f, 6.4f), new Vector2(-4.9f, 3.9f) }) Float("bucket", "Iron", loose, p, .15f, .03f, 1f, "debris_knock", R(0, 360), true);
            foreach (var p in new[] { new Vector3(-8.7f, .30f, 7.6f), new Vector3(-14.3f, .30f, 9.4f), new Vector3(-8.7f, .30f, -.6f), new Vector3(-7f, .30f, 5.0f), new Vector3(8.6f, .28f, .85f), new Vector3(12.9f, .30f, 4.3f), new Vector3(1f, .30f, -8.9f) }) Pile(map, loose, p, R);
            var skullP = Proto("skull", "Bone", .085f, .012f, .55f, "stone_clack", false); var pebP = Proto("pebble", "Bone", .022f, 0, .85f, "stone_clack", true); skullP.transform.SetParent(props); pebP.transform.SetParent(props);

            // creature
            var beast = Beast("The Dredged", null, new Vector3(3.6f, 0, 2.2f), Quaternion.identity, false); var sl = new List<Dredged>(); foreach (var q in new[] { (new Vector3(2.2f, -.43f, -2.7f), 200f), (new Vector3(-2.7f, -.44f, -.6f), 65f), (new Vector3(3.6f, -.42f, 1.5f), 310f) }) sl.Add(Beast("Sleeper", null, q.Item1, Quaternion.LookRotation(Vector3.up, Quaternion.Euler(0, q.Item2, 0) * Vector3.forward), true));
            // player
            var rig = Player(); var spawn = Go("Spawn", null, new Vector3(0, .3f, 16.1f), Quaternion.Euler(0, 180, 0)).transform; StonePouch pouch = rig.GetComponentInChildren<StonePouch>(); pouch.prefab = pebP;
            var d = Go("Director", sys, Vector3.zero).AddComponent<Director>(); d.beast = beast; d.sleepers = sl.ToArray(); d.valve = valve; d.gate = gate.transform; d.drainLight = dl; d.beaconLight = bl; d.beaconFlame = bf; d.fall = new[] { fa.GetComponent<Renderer>(), fb.GetComponent<Renderer>(), fc.GetComponent<Renderer>() }; d.shaft = shaft.GetComponent<Renderer>(); d.spawn = spawn; d.skullPrefab = skullP; d.entryMarker = m1; d.tally = Go("Tally of the lost", props, new Vector3(-3.0f, .30f, 16.6f)).transform; d.dome = rig.cam.transform.Find("Overlay").GetComponent<Renderer>();
            EditorSceneManager.SaveScene(scene, ScenePath); EditorBuildSettings.scenes = new[] { ScenePath, NavePath }.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToArray(); AssetDatabase.DeleteAsset("Assets/Probe.unity");
        }
        /// The easier-mode board on the entry ledge, and the part that makes the creature give itself away.
        static void ModeChoice(Transform props, Transform sys)
        {
            Go("Forewarning", sys, Vector3.zero).AddComponent<Forewarning>(); var b = Slab(props, new Vector3(-.54f, .99f, 14.45f), new Vector3(.62f, .46f, .03f), Quaternion.Euler(-24, 12, 0) * Quaternion.Euler(0, 180, 0), "text_mode", 1); b.name = "Mode board"; var m = b.AddComponent<ModeBoard>();
            Renderer Disc(float x) => Put("marker", "Brass", b.transform, new Vector3(x, .065f, -.004f), Quaternion.FromToRotation(Vector3.up, Vector3.back), .62f).GetComponent<Renderer>(); m.easier = Disc(-.15f); m.original = Disc(.15f); m.flame = new[] { -.15f, .15f }.Select(x => Quad("Chosen", b.transform, new Vector3(x, .065f, -.035f), .13f, "Glow")).ToArray();
        }
        /// Adds the board to the scene as it stands, leaving everything else in it alone.
        [MenuItem("Stillwater/Add mode board to the current scene")]
        public static void AddModeChoice()
        {
            Import(); Mt.Clear(); foreach (var n in new[] { "Brass", "Bone", "Iron", "Letter", "Glow" }) Mt[n] = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{n}.mat"); var scene = EditorSceneManager.OpenScene(ScenePath); if (UnityEngine.Object.FindFirstObjectByType<ModeBoard>()) { Debug.Log("[SW] MODE BOARD already there"); return; }
            ModeChoice(GameObject.Find("Props").transform, GameObject.Find("Systems").transform); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[SW] MODE BOARD OK");
        }
        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{n}.png");
        static Mesh WaterMesh(LevelMap L)
        {
            const int st = 2; int w = L.nx / st, h = L.nz / st; float c = L.res * st; var id = new Dictionary<int, int>(); var v = new List<Vector3>(); var t = new List<int>(); int V(int i, int j) { int k = j * (w + 1) + i; if (!id.TryGetValue(k, out int r)) { id[k] = r = v.Count; v.Add(new Vector3(L.x0 + i * c, 0, L.z0 + j * c)); } return r; }
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { var p = new Vector3(L.x0 + (i + .5f) * c, 0, L.z0 + (j + .5f) * c); bool ok = false; for (int a = -1; a <= 1 && !ok; a++) for (int b = -1; b <= 1 && !ok; b++) { var q = p + new Vector3(a * c * .5f, 0, b * c * .5f); ok = L.Stone(q) < .1f && L.Floor(q) < .3f; } if (!ok) continue; int A = V(i, j), B = V(i, j + 1), C = V(i + 1, j + 1), D = V(i + 1, j); t.AddRange(new[] { A, B, C, A, C, D }); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds(); var b0 = m.bounds; b0.Expand(new Vector3(0, 5, 0)); m.bounds = b0; return m;
        }
        static Vector3 WallPoint(LevelMap L, Vector3 p, Vector3 dir, float off) { Vector3 q = p; for (int i = 0; i < 300 && L.Stone(q) < 0; i++) q += dir * .02f; return q - dir * off; }
        static GameObject Slab(Transform parent, Vector3 p, Vector3 size, Quaternion r, string text, float ts)
        {
            var g = Go("Board", parent, p, r); var c = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.DestroyImmediate(c.GetComponent<Collider>()); var src = c.GetComponent<MeshFilter>().sharedMesh; if (!M.ContainsKey("slab")) { var m = UnityEngine.Object.Instantiate(src); m.colors32 = Enumerable.Repeat(new Color32(20, 18, 15, 60), m.vertexCount).ToArray(); m.SetUVs(0, m.vertices); Asset("slab", m); } UnityEngine.Object.DestroyImmediate(c);
            var s = Put("slab", "Bone", g.transform, new Vector3(0, 0, size.z / 2 + .004f)); s.transform.localScale = size; var leg = Put("slab", "Iron", parent, new Vector3(p.x, (p.y + .3f) / 2 - .02f, p.z - .06f)); leg.transform.localScale = new Vector3(.07f, p.y - .3f, .07f); if (text != null) Put(text, "Letter", g.transform, new Vector3(0, 0, -.002f), null, ts); return g;
        }
        static Marker Mark(Transform parent, Vector3 p, Vector3 up, Vector3 spawn, float yaw, bool plinth)
        {
            var g = Go("Survey mark", parent, p, Quaternion.FromToRotation(Vector3.up, up)); var m = g.AddComponent<Marker>(); m.disc = Put("marker", "Brass", g.transform, Vector3.zero).GetComponent<Renderer>(); m.spawn = spawn; m.spawnYaw = yaw; if (plinth) { if (!M.ContainsKey("plinth")) Asset("plinth", Paint(Tube(.17f, -1.3f, .125f, 0, 10), new Color32(60, 54, 42, 50))); Put("plinth", "Bone", parent, p); if (!M.ContainsKey("plinthcap")) Asset("plinthcap", Paint(Tube(.125f, 0, .001f, .001f, 10), new Color32(60, 54, 42, 50))); Put("plinthcap", "Bone", parent, p); } return m;
        }
        static Mesh Paint(Mesh m, Color32 c) { m.colors32 = Enumerable.Repeat(c, m.vertexCount).ToArray(); var v = m.vertices; m.SetUVs(0, v); var t = m.triangles; Array.Reverse(t); var n = m.normals; var a = m.triangles; Vector3 f = Vector3.Cross(v[a[1]] - v[a[0]], v[a[2]] - v[a[0]]); if (Vector3.Dot(f, n[a[0]]) < 0) m.triangles = t; return m; }
        static Renderer Quad(string n, Transform parent, Vector3 p, float s, string mat)
        {
            if (!M.ContainsKey("card")) { var m = new Mesh(); m.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }; m.normals = Enumerable.Repeat(Vector3.back, 4).ToArray(); m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }; m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.bounds = new Bounds(Vector3.zero, Vector3.one); Asset("card", m); }
            var g = Put("card", mat, parent, p, null, s, false); g.name = n; return g.GetComponent<Renderer>();
        }
        static Floater Proto(string mesh, string mat, float r, float ride, float loud, string knock, bool sinks) { var g = Put(mesh, mat, null, new Vector3(0, -20, 0)); g.name = mesh + " (prototype)"; var f = g.AddComponent<Floater>(); f.radius = r; f.ride = ride; f.loud = loud; f.knock = knock; f.sinks = sinks; f.mode = Floater.Mode.Rest; g.SetActive(false); return f; }
        static void Float(string mesh, string mat, Transform parent, Vector2 p, float r, float ride, float loud, string knock, float yaw, bool tilt) { var g = Put(mesh, mat, parent, new Vector3(p.x, ride, p.y), tilt ? Quaternion.Euler(28, yaw, -16) : Quaternion.Euler(0, yaw, 0)); var f = g.AddComponent<Floater>(); f.radius = r; f.ride = ride; f.loud = loud; f.knock = knock; f.grabbable = mesh != "lid"; }
        static void Pile(LevelMap L, Transform parent, Vector3 p, Func<float, float, float> R)
        {
            for (int i = 0; i < 80 && L.Stone(p) < -.13f; i++) p += L.WallGrad(p) * .02f; for (int i = 0; i < 80 && L.Stone(p) > -.13f; i++) p -= L.WallGrad(p) * .02f; Vector3 inw = -L.WallGrad(p); var g = Go("Bone pile", parent, p, Quaternion.LookRotation(inw)); var pile = g.AddComponent<BonePile>(); var l = new List<Floater>(); var c = Put("slab", "Bone", g.transform, new Vector3(0, -.035f, -.06f)); c.transform.localScale = new Vector3(.46f, .07f, .30f);
            void B(string m, Vector3 q, Quaternion r, float rad, bool sink) { var b = Put(m, "Bone", g.transform, q, r); var f = b.AddComponent<Floater>(); f.mode = Floater.Mode.Rest; f.radius = rad; f.ride = .012f; f.sinks = sink; f.loud = .5f; f.knock = "stone_clack"; l.Add(f); }
            for (int i = 0; i < 3; i++) B("femur", new Vector3(R(-.02f, .02f), .018f, -.05f + .055f * i), Quaternion.Euler(0, R(-6, 6), 90), .05f, true); B("skull", new Vector3(-.09f, .135f, .0f), Quaternion.Euler(0, R(-25, 15), 0), .085f, false); B("skull", new Vector3(.10f, .135f, -.01f), Quaternion.Euler(0, R(-15, 25), 0), .085f, false); B("skull", new Vector3(0, .300f, -.01f), Quaternion.Euler(4, R(-20, 20), R(-6, 6)), .085f, false); pile.bones = l.ToArray();
        }
        static ParticleSystem Parts(string n, Transform parent, string mat, float grav, float life)
        {
            var ps = Go(n, parent, Vector3.zero).AddComponent<ParticleSystem>(); var m = ps.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = grav; m.maxParticles = 300; m.startLifetime = life; var e = ps.emission; e.enabled = false; var s = ps.shape; s.enabled = false; var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mt[mat]; r.shadowCastingMode = ShadowCastingMode.Off; if (n == "Steam") { var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .5f, 1, 2)); var c = ps.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); c.color = gr; } return ps;
        }
        static Dredged Beast(string n, Transform parent, Vector3 p, Quaternion r, bool sleeper)
        {
            var g = Go(n, parent, p, r); var d = g.AddComponent<Dredged>(); d.sleeper = sleeper; var js = JsonUtility.FromJson<RigJson>(FlattenRig(File.ReadAllText(Src + "/dredged_rig.json"))); int[] par = { -1, 0, 1, 2, 3, 4, 2, 6, 7, 8, 2, 10, 11, 12 }; int k = par.Length; d.bones = new Transform[k]; d.heads = new Vector3[k]; d.tails = new Vector3[k];
            for (int i = 0; i < k; i++) { d.heads[i] = js.H(i); d.tails[i] = js.T(i); } for (int i = 0; i < k; i++) { var b = Go(BoneNames[i], par[i] < 0 ? g.transform : d.bones[par[i]], Vector3.zero).transform; b.position = g.transform.TransformPoint(d.heads[i]); b.rotation = g.transform.rotation; d.bones[i] = b; }
            var binds = d.bones.Select(b => b.worldToLocalMatrix * g.transform.localToWorldMatrix).ToArray(); var rs = new List<Renderer>();
            foreach (var (mesh, mat) in new[] { ("dredged", "Flesh"), ("dredged_hair", "Hair") }) { M[mesh].bindposes = binds; EditorUtility.SetDirty(M[mesh]); var s = Go(mesh, g.transform, Vector3.zero).AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = M[mesh]; s.bones = d.bones; s.rootBone = d.bones[0]; s.sharedMaterial = Mt[mat]; s.localBounds = new Bounds(new Vector3(0, .1f, .2f), new Vector3(2.8f, 2.8f, 2.8f)); s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = false; if (sleeper) s.shadowCastingMode = ShadowCastingMode.Off; rs.Add(s); } d.skins = rs.ToArray(); return d;
        }
        static readonly string[] BoneNames = { "root", "spine", "chest", "neck", "head", "jaw", "upL", "loL", "haL", "fiL", "upR", "loR", "haR", "fiR" };
        [Serializable] class RigJson { public float[] heads, tails; public Vector3 H(int i) => new Vector3(heads[i * 3], heads[i * 3 + 1], heads[i * 3 + 2]); public Vector3 T(int i) => new Vector3(tails[i * 3], tails[i * 3 + 1], tails[i * 3 + 2]); }
        static string FlattenRig(string s) { string A(string k) { int i = s.IndexOf("\"" + k + "\""), a = s.IndexOf('[', i), b = s.IndexOf("]]", a); return s.Substring(a, b - a).Replace("[", "").Replace("]", ""); } return "{\"heads\":[" + A("heads") + "],\"tails\":[" + A("tails") + "]}"; }
        static PlayerRig Player()
        {
            var g = Go("Hydrographer", null, new Vector3(0, .3f, 16.1f)); var P = g.AddComponent<PlayerRig>(); var c = Go("Head", g.transform, new Vector3(0, 1.65f, 0)); c.tag = "MainCamera"; var cam = c.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = .05f; cam.farClipPlane = 45; cam.fieldOfView = 80; cam.allowHDR = false; c.AddComponent<AudioListener>(); var cd = c.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = false; cd.renderShadows = true; P.cam = cam;
            var sph = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.DestroyImmediate(sph.GetComponent<Collider>()); sph.name = "Overlay"; sph.transform.SetParent(c.transform, false); sph.transform.localScale = Vector3.one * .6f; var sr = sph.GetComponent<Renderer>(); sr.sharedMaterial = Mt["Overlay"]; sr.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "L" : "R"; var h = Go(i == 0 ? "Left hand" : "Right hand", g.transform, new Vector3(i == 0 ? -.2f : .2f, 1.2f, .3f)); P.hands[i] = h.transform; P.open[i] = Put("glove_open_" + s, "Glove", h.transform, Vector3.zero, null, 1, false); P.fist[i] = Put("glove_fist_" + s, "Glove", h.transform, Vector3.zero, null, 1, false); P.fist[i].SetActive(false); }
            var gg = Put("gauge", "Gear", P.hands[0], new Vector3(-.064f, .165f, -.004f), Quaternion.LookRotation(Vector3.up, Vector3.left), 1.15f, false); var wg = gg.AddComponent<WristGauge>(); wg.cork = Put("gauge_cork", "Cork", gg.transform, Vector3.zero, null, 1, false).transform;
            var body = Go("Chest rig and belt", g.transform, Vector3.zero).transform; P.body = body; Put("holster", "Gear", body, PlayerRig.LanternRest + new Vector3(0, .11f, 0), null, 1, false); var pouch = Put("satchel", "Gear", body, PlayerRig.StoneRest + new Vector3(0, -.05f, 0), null, 1, false).AddComponent<StonePouch>(); var pb = new List<Renderer>(); for (int i = 0; i < 6; i++) pb.Add(Put("pebble", "Bone", pouch.transform, new Vector3(-.035f + .035f * (i % 3), .058f + .012f * (i / 3), -.008f + .018f * (i / 3)), Quaternion.Euler(i * 50, i * 80, 0), .8f, false).GetComponent<Renderer>()); pouch.show = pb.ToArray();
            var lg = Put("lantern", "Brass", null, new Vector3(0, 1.3f, 16)); lg.name = "Lantern"; lg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; var L = lg.AddComponent<Lantern>(); L.shutter = Put("lantern_shutter", "Brass", lg.transform, Vector3.zero, null, 1, false).transform; L.beam = Lamp("Beam", lg.transform, Vector3.zero, LightType.Spot, new Color(1, .73f, .45f), 7, 13, true, 130); L.fill = Lamp("Glow", lg.transform, Vector3.zero, LightType.Point, new Color(1, .66f, .36f), 1, 5.5f); L.flame = Quad("Flame", lg.transform, new Vector3(0, .09f, 0), .20f, "Glow");
            var rg = Put("reel", "Gear", null, new Vector3(0, 1, 16)); rg.name = "Sounding line"; rg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; var pl = rg.AddComponent<PlumbLine>(); pl.bob = Put("bob", "Brass", null, Vector3.zero, null, 1, false).transform; pl.bob.name = "Plumb bob"; var lr = Go("Line", null, Vector3.zero).AddComponent<LineRenderer>(); lr.positionCount = 3; lr.widthMultiplier = .005f; lr.sharedMaterial = Mt["Line"]; lr.textureMode = LineTextureMode.Stretch; lr.shadowCastingMode = ShadowCastingMode.Off; lr.useWorldSpace = true; pl.line = lr; return P;
        }
    }
}
