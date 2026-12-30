Shader "Stillwater/Line"
{
    // Sounding line with a knot every quarter metre and a red rag every metre, so depth can be counted by eye.
    Properties { _Len ("Length", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "SWCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Len;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 wp : TEXCOORD0; float2 uv : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.wp); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float l = i.uv.x * _Len; half k = step(frac(l * 4), 0.10), m = step(frac(l), 0.05);
                half3 a = lerp(lerp(half3(0.30, 0.25, 0.16), half3(0.75, 0.7, 0.55), k), half3(0.75, 0.07, 0.04), m);
                float3 d = i.wp - _SW_Lantern.xyz;
                return half4(a * (half3(1, 0.62, 0.3) * _SW_Lantern.w * 2.2 / (0.4 + dot(d, d)) + _SW_Ambient.rgb * 2) * SW_Fog(i.wp), 1);
            }
            ENDHLSL
        }
    }
}
