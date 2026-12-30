Shader "Stillwater/Prop"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        [HDR] _Emit ("Emission", Color) = (0,0,0,0)
        _Detail ("Detail scale", Float) = 3
        _DetailAmt ("Detail strength", Range(0,1)) = 0.5
        _Wrap ("Flesh wrap", Range(0,1)) = 0
        _Metal ("Metal from gloss", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "SWCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; half4 _Emit; float _Detail; half _DetailAmt; half _Wrap; half _Metal; float _Cull;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float3 b : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 wp : TEXCOORD0; half3 n : TEXCOORD1; half4 c : TEXCOORD2; float3 b : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.b = i.b;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 gn = normalize(i.n); float3 q = i.b * _Detail;
                float3 bn = abs(cross(ddx(q), ddy(q))); bn = bn * bn; bn /= max(bn.x + bn.y + bn.z, 1e-12);       // facing in the undeformed pose, so skin and bone never streak
                half4 t1 = SAMPLE_TEXTURE2D(_SW_Grain, sampler_SW_Grain, q.zy) * bn.x + SAMPLE_TEXTURE2D(_SW_Grain, sampler_SW_Grain, q.xz) * bn.y + SAMPLE_TEXTURE2D(_SW_Grain, sampler_SW_Grain, q.xy) * bn.z;
                half2 d = (t1.xy * 2 - 1) * _DetailAmt;
                half3 N = normalize(gn + half3(d.x, d.y, d.x * 0.5 - d.y * 0.5));
                half g = i.c.a, metal = smoothstep(0.5, 0.75, g) * _Metal;
                half3 alb = i.c.rgb * _Tint.rgb * lerp(1, 0.55 + 0.9 * t1.w, _DetailAmt);
                half wet = saturate(1 - (i.wp.y - _SW_WaterY) * 2.2);
                alb *= lerp(1, 0.6, wet * (1 - metal)); g = lerp(g * (0.75 + 0.4 * t1.z), 0.86, wet * 0.8);
                half3 V = GetWorldSpaceNormalizeViewDir(i.wp);
                half3 c = SW_Light(i.wp, N, V, alb, saturate(g), metal, _Wrap, 1);
                half rim = 1 - saturate(dot(N, V)); 
                c += alb * _SW_Ambient.rgb * (0.7 + 0.3 * N.y + rim * rim * _Wrap);
                return half4(SW_Tone(c * SW_Fog(i.wp) + _Emit.rgb), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "SWShadow.hlsl"
            ENDHLSL
        }
    }
}
