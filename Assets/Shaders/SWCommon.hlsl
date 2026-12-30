#ifndef SW_COMMON
#define SW_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_SW_Stone);   SAMPLER(sampler_SW_Stone);
TEXTURE2D(_SW_Grain);   SAMPLER(sampler_SW_Grain);
TEXTURE2D(_SW_Caustic); SAMPLER(sampler_SW_Caustic);
TEXTURE2D(_SW_Ripple);  SAMPLER(sampler_SW_Ripple);   // r height, g energy, ba slope
TEXTURE2D(_SW_Map);     SAMPLER(sampler_SW_Map);      // r floor height, g distance to wall (negative = open)
float4 _SW_Rect;        // xy origin, zw 1/size
float  _SW_WaterY;
float  _SW_Agitation;   // how disturbed the water around the player is, 0..1
float4 _SW_Lantern;     // xyz position, w brightness 0..1
half4  _SW_Ambient;
half   _SW_FogK;

float2 SW_MapUV(float3 wp) { return (wp.xz - _SW_Rect.xy) * _SW_Rect.zw; }
// Filmic shoulder: the lantern may be 20 cm from a glove and 8 m from a wall.
half3 SW_Tone(half3 c) { half l = dot(c, half3(0.3, 0.59, 0.11)); c = lerp(c, l.xxx, saturate(l * 0.10 - 0.04)); return c * (1 + c * 0.06) / (1 + c * 0.62); }
half SW_Fog(float3 wp) { return exp(-distance(wp, GetCameraPositionWS()) * _SW_FogK); }

// Compact GGX for every light that touches the pixel. Lantern shadows come through GetAdditionalLight.
half3 SW_Light(float3 wp, half3 N, half3 V, half3 albedo, half gloss, half metal, half wrap, half specScale)
{
    half3 f0 = lerp(half3(0.04, 0.04, 0.04), albedo, metal);
    half3 diff = albedo * (1 - metal);
    half r = max(1 - gloss, 0.09); half a = r * r; half a2 = a * a;
    half3 o = 0;
    uint n = GetAdditionalLightsCount();
    for (uint i = 0u; i < n; i++)
    {
        Light L = GetAdditionalLight(i, wp, half4(1, 1, 1, 1));
        half3 H = SafeNormalize(L.direction + V);
        half nl0 = dot(N, L.direction);
        half nl = saturate(nl0), nw = saturate((nl0 + wrap) / (1 + wrap));
        half nh = saturate(dot(N, H)), lh = saturate(dot(L.direction, H));
        half d = nh * nh * (a2 - 1) + 1.00001;
        half spec = a2 / (d * d * max(0.1, lh * lh) * (a * 4 + 2));
        o += L.color * (min(L.distanceAttenuation, 2.6) * L.shadowAttenuation) * (diff * nw + f0 * min(spec, 60) * nl * specScale);
    }
    return o;
}

// Light bounced off the water on to stone. It only dances if the water does.
half3 SW_Caustics(float3 wp, half3 N, half3 albedo)
{
    float3 d = _SW_Lantern.xyz - wp; float d2 = dot(d, d);
    half up = saturate((wp.y - _SW_WaterY) * 3) * saturate(0.6 - N.y * 0.6);
    float2 uv = wp.xz * 0.45 + wp.y * float2(0.31, 0.27);
    float t = _Time.y * 0.05;
    half c = SAMPLE_TEXTURE2D(_SW_Caustic, sampler_SW_Caustic, uv + float2(t, t * 0.6)).r
           * SAMPLE_TEXTURE2D(_SW_Caustic, sampler_SW_Caustic, uv * 0.83 - float2(t * 0.7, t)).g;
    return albedo * half3(1.0, 0.62, 0.30) * (c * up * _SW_Lantern.w * (0.15 + 3.2 * _SW_Agitation) * 3.2 / (1.2 + d2));
}
#endif
