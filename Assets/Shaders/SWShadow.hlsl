#ifndef SW_SHADOW
#define SW_SHADOW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection; float3 _LightPosition;
struct SA { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct SV { float4 p : SV_POSITION; };
SV ShadowVert(SA i)
{
    SV o; UNITY_SETUP_INSTANCE_ID(i);
    float3 wp = TransformObjectToWorld(i.p.xyz), wn = TransformObjectToWorldNormal(i.n);
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 ld = normalize(_LightPosition - wp);
    #else
    float3 ld = _LightDirection;
    #endif
    o.p = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(wp, wn, ld)));
    return o;
}
half4 ShadowFrag(SV i) : SV_Target { return 0; }
#endif
