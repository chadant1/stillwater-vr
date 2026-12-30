Shader "Stillwater/Stone"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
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
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 wp : TEXCOORD0; half3 n : TEXCOORD1; half4 c : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c;
                // lichen shivers when ripples lap against it
                half e = SAMPLE_TEXTURE2D_LOD(_SW_Ripple, sampler_SW_Ripple, SW_MapUV(o.wp + o.n * 0.2), 0).g;
                o.c.b = saturate(e * 3);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 gn = normalize(i.n); float3 q = i.wp * 0.5;
                half3 w = pow(abs(gn), 5); w /= (w.x + w.y + w.z);
                half4 tx = SAMPLE_TEXTURE2D(_SW_Stone, sampler_SW_Stone, q.zy);
                half4 ty = SAMPLE_TEXTURE2D(_SW_Stone, sampler_SW_Stone, q.xz * 0.8);
                half4 tz = SAMPLE_TEXTURE2D(_SW_Stone, sampler_SW_Stone, q.xy);
                half2 nx = tx.xy * 2 - 1, ny = ty.xy * 2 - 1, nz = tz.xy * 2 - 1;
                half3 N = normalize(gn + half3(0, nx.y, nx.x) * w.x + half3(ny.x, 0, ny.y) * w.y * 0.85 + half3(nz.x, nz.y, 0) * w.z);
                half h = tx.z * w.x + ty.z * w.y + tz.z * w.z, tone = tx.w * w.x + ty.w * w.y + tz.w * w.z;
                half3 alb = lerp(half3(0.085, 0.072, 0.052), half3(0.36, 0.315, 0.235), saturate(tone * 1.15 - 0.05)) * (0.45 + 0.65 * h);
                // tide marks: wet and black near the surface, damp above, dry far above
                float over = i.wp.y - _SW_WaterY + (tone - 0.5) * 0.5;
                half wet = saturate(1 - over * 1.6), slime = saturate(1 - abs(over) * 3.2);
                alb *= lerp(1, 0.38, wet); alb = lerp(alb, half3(0.018, 0.026, 0.014), slime * 0.55);
                half gloss = lerp(0.34, 0.84, wet) * (0.7 + 0.45 * h);
                half ao = i.c.r; ao *= ao;
                half3 V = GetWorldSpaceNormalizeViewDir(i.wp);
                half3 c = SW_Light(i.wp, N, V, alb * lerp(ao, 1, 0.35), gloss, 0, 0, lerp(ao, 1, 0.2));
                c += SW_Caustics(i.wp, gn, alb) + alb * _SW_Ambient.rgb * ao * (0.55 + 0.45 * N.y);
                half l = i.c.g * saturate(h * 1.9 - 0.25);
                c = lerp(c, c * half3(0.5, 0.9, 0.55), l) + half3(0.20, 0.60, 0.30) * (l * l * (0.055 + 0.35 * i.c.b));
                return half4(SW_Tone(c * SW_Fog(i.wp)), 1);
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
