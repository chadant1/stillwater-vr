using UnityEngine;

namespace Stillwater
{
    [ExecuteAlways]
    public class ShaderGlobals : MonoBehaviour
    {
        public Texture2D stone, grain, water, caustic; public Color ambient = new Color(.011f, .016f, .018f); public float fog = .075f;
        void OnEnable() { Apply(); } void Update() { if (!Application.isPlaying) Apply(); }
        public void Apply() { Shader.SetGlobalTexture("_SW_Stone", stone); Shader.SetGlobalTexture("_SW_Grain", grain); Shader.SetGlobalTexture("_SW_WaterN", water); Shader.SetGlobalTexture("_SW_Caustic", caustic); Shader.SetGlobalVector("_SW_Ambient", ambient); Shader.SetGlobalFloat("_SW_FogK", fog); }
    }
}
