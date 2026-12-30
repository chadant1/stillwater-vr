Shader "Hidden/Stillwater/Ripple"
{
    // Height-field wave equation on the level plan. Walls reflect, so ripples really do come back off pillars.
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    TEXTURE2D(_Src); SAMPLER(sampler_Src); TEXTURE2D(_Plan); SAMPLER(sampler_Plan);
    float4 _Texel; float4 _K; // x c2, y damping, z cell size, w energy decay
    float4 _Drops[24]; int _DropN;   // xy uv, z radius in cells, w amplitude
    struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
    V vert(uint id : SV_VertexID)
    {
        V o; o.uv = float2((id << 1) & 2, id & 2); o.p = float4(o.uv * 2 - 1, 0, 1);
        #if UNITY_UV_STARTS_AT_TOP
        o.uv.y = 1 - o.uv.y;
        #endif
        return o;
    }
    float4 S(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Src, sampler_Src, uv, 0); }
    float P(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Plan, sampler_Plan, uv, 0).g; }
    float N(float2 uv, float h) { return P(uv) > 0 ? h : S(uv).r; }
    float4 step1(V i) : SV_Target
    {
        float2 e = _Texel.xy; float4 c = S(i.uv);
        if (P(i.uv) > 0) return 0;
        float h = c.r;
        float lap = N(i.uv + float2(e.x, 0), h) + N(i.uv - float2(e.x, 0), h) + N(i.uv + float2(0, e.y), h) + N(i.uv - float2(0, e.y), h) - 4 * h;
        float n = (2 * h - c.g) + _K.x * lap; n = lerp(h, n, 1) ; n = h + (n - h) * _K.y; n *= 0.9985;
        for (int k = 0; k < _DropN; k++)
        {
            float2 d = (i.uv - _Drops[k].xy) * _Texel.zw; float r2 = dot(d, d) / (_Drops[k].z * _Drops[k].z);
            n += _Drops[k].w * exp(-r2 * 2) * (1 - r2 * 0.9);
        }
        n = clamp(n, -0.35, 0.35);
        float en = max(c.b * _K.w, saturate(abs(n - h) * 34));
        return float4(n, h, en, 1);
    }
    float4 resolve(V i) : SV_Target
    {
        float2 e = _Texel.xy; float4 c = S(i.uv);
        float dx = N(i.uv + float2(e.x, 0), c.r) - N(i.uv - float2(e.x, 0), c.r), dz = N(i.uv + float2(0, e.y), c.r) - N(i.uv - float2(0, e.y), c.r);
        return float4(c.r, c.b, dx / (2 * _K.z), dz / (2 * _K.z));
    }
    ENDHLSL
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment step1
            ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment resolve
            ENDHLSL }
    }
}
