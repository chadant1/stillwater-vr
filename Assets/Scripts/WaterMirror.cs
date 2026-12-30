using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Stillwater
{
    /// Renders the world from under the water once per frame, small and without shadows. The water shader follows each
    /// eye's own reflected ray into this picture, so one mono image still gives sane depth in stereo and bends with every ripple.
    [DefaultExecutionOrder(200)]
    public class WaterMirror : MonoBehaviour
    {
        public int size = 640; public LayerMask layers = ~0; [Range(1, 3)] public int everyNthFrame = 1; Camera cam; RenderTexture rt; static readonly int Tex = Shader.PropertyToID("_SW_Mirror"), VP = Shader.PropertyToID("_SW_MirrorVP"), On = Shader.PropertyToID("_SW_MirrorOn");
        void OnEnable()
        {
            rt = new RenderTexture(size, size, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Water mirror", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = true, autoGenerateMips = true }; rt.Create();
            var g = new GameObject("Mirror camera"); g.transform.SetParent(transform); cam = g.AddComponent<Camera>(); cam.enabled = false; cam.targetTexture = rt; cam.stereoTargetEye = StereoTargetEyeMask.None; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = layers; cam.allowHDR = false; cam.allowMSAA = false; cam.depth = -20; cam.farClipPlane = 26; cam.nearClipPlane = .05f;
            var d = g.AddComponent<UniversalAdditionalCameraData>(); d.renderShadows = false; d.renderPostProcessing = false; d.requiresColorTexture = false; d.requiresDepthTexture = false; Shader.SetGlobalTexture(Tex, rt); Shader.SetGlobalFloat(On, 1); cam.enabled = true;
        }
        void OnDisable() { Shader.SetGlobalFloat(On, 0); if (cam) Destroy(cam.gameObject); if (rt) rt.Release(); }
        void LateUpdate()
        {
            var P = PlayerRig.I; var L = LevelMap.I; if (!P || !L) return; Transform h = P.cam.transform; bool above = h.position.y > L.waterY + .02f, due = Time.frameCount % everyNthFrame == 0; cam.enabled = above && due; Shader.SetGlobalFloat(On, above ? 1 : 0); if (!cam.enabled) return;
            Vector3 p = h.position, f = h.forward, u = h.up; p.y = 2 * L.waterY - p.y; f.y = -f.y; u.y = -u.y; cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f, -u)); cam.ResetProjectionMatrix(); cam.fieldOfView = 104; cam.aspect = 1;
            Matrix4x4 plain = cam.projectionMatrix, v = cam.worldToCameraMatrix; Vector3 n = v.MultiplyVector(Vector3.up).normalized, q = v.MultiplyPoint(new Vector3(0, L.waterY + .015f, 0)); cam.projectionMatrix = cam.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(q, n))); Shader.SetGlobalMatrix(VP, plain * v);
        }
    }
}
