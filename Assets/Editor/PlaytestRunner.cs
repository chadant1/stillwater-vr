using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Stillwater.EditorTools
{
    [InitializeOnLoad]
    public static class PlaytestRunner
    {
        static PlaytestRunner() { EditorApplication.playModeStateChanged += s => { string m = SessionState.GetString("sw.test", ""); if (s == PlayModeStateChange.EnteredPlayMode && m != "") { SessionState.EraseString("sw.test"); string o = SessionState.GetString("sw.only", ""); if (m.StartsWith("n_")) { var n = new GameObject("Playtest").AddComponent<PlaytestNave>(); n.mode = m; n.only = o; } else { var p = new GameObject("Playtest").AddComponent<Playtest>(); p.mode = m; p.only = o; } } }; }
        static void Go(string m) { SessionState.SetString("sw.test", m); var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-only"); SessionState.SetString("sw.only", i > 0 ? a[i + 1] : ""); EditorSceneManager.OpenScene(m.StartsWith("n_") ? "Assets/Scenes/DrownedNave.unity" : "Assets/Scenes/BoneCisterns.unity"); EditorApplication.EnterPlaymode(); }
        [MenuItem("Stillwater/Test/Play through")] public static void Run() => Go("run"); public static void Hands() => Go("hands"); public static void A() => Go("a"); public static void B() => Go("b"); public static void C() => Go("c");
        [MenuItem("Stillwater/Test/Play through, easier mode")] public static void Easy() => Go("easy"); [MenuItem("Stillwater/Test/Warning")] public static void Warn() => Go("warn"); [MenuItem("Stillwater/Test/Ignore or obey the warning")] public static void Wander() => Go("wander");
        [MenuItem("Stillwater/Test/Careless player")] public static void Loud() => Go("loud");
        [MenuItem("Stillwater/Test/Nave, play through")] public static void NRun() => Go("n_run"); [MenuItem("Stillwater/Test/Nave, easier mode")] public static void NEasy() => Go("n_easy"); [MenuItem("Stillwater/Test/Nave, careless player")] public static void NLoud() => Go("n_loud"); [MenuItem("Stillwater/Test/Nave, parts")] public static void NParts() => Go("n_parts"); [MenuItem("Stillwater/Test/Nave, screenshots")] public static void NShots() => Go("n_shots"); public static void NStill() => Go("n_still");
        [MenuItem("Stillwater/Test/Screenshots")] public static void Shots() => Go("shots");
    }
}
