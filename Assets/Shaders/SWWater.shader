Shader "Stillwater/Water"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "SWCommon.hlsl"
            TEXTURE2D(_SW_WaterN); SAMPLER(sampler_SW_WaterN);
            TEXTURE2D(_SW_Mirror); SAMPLER(sampler_SW_Mirror); float4x4 _SW_MirrorVP; float _SW_MirrorOn;
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 wp : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 wp = TransformObjectToWorld(i.p.xyz); wp.y = _SW_WaterY;
                wp.y += clamp(SAMPLE_TEXTURE2D_LOD(_SW_Ripple, sampler_SW_Ripple, SW_MapUV(wp), 0).r, -0.12, 0.12);
                o.wp = wp; o.p = TransformWorldToHClip(wp); return o;
            }
            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = SW_MapUV(i.wp);
                half4 rp = SAMPLE_TEXTURE2D(_SW_Ripple, sampler_SW_Ripple, uv);
                half2 map = SAMPLE_TEXTURE2D(_SW_Map, sampler_SW_Map, uv).rg;
                half e = saturate(rp.g * 2.6);
                float t = _Time.y;
                half4 m1 = SAMPLE_TEXTURE2D(_SW_WaterN, sampler_SW_WaterN, i.wp.xz * 0.55 + t * float2(0.013, 0.009)) * 2 - 1;
                half4 m2 = SAMPLE_TEXTURE2D(_SW_WaterN, sampler_SW_WaterN, i.wp.xz * 1.7 - t * float2(0.05, 0.07)) * 2 - 1;
                // glass when nothing moves; broken when something does
                half2 s = rp.ba * 1.9 + m1.xy * (0.018 + 0.30 * e) + m2.zw * (0.006 + 0.45 * e);
                half3 N = normalize(half3(-s.x, 1, -s.y));
                half3 V = GetWorldSpaceNormalizeViewDir(i.wp);
                if (!IS_FRONT_VFACE(face, true, false)) N = -N;
                half nv = saturate(dot(N, V)), F = 0.055 + 0.945 * pow(1 - nv, 3.6);
                half depth = max(_SW_WaterY - map.r, 0);
                half op = 1 - exp(-depth * 4.2 / max(abs(V.y), 0.25));
                half3 murk = half3(0.0052, 0.0072, 0.0050);
                half3 c = SW_Light(i.wp, N, V, murk * op, 0.90 - 0.18 * e, 0, 0.4, 2.2);
                // what stands above the water, smeared across it: the lantern's bounce off nearby stone
                half3 R = reflect(-V, N); half dl = distance(i.wp, _SW_Lantern.xyz);
                half4 st = SAMPLE_TEXTURE2D_LOD(_SW_Stone, sampler_SW_Stone, (i.wp.xz + R.xz * 1.6) * 0.33, 4);
                half3 fake = (_SW_Ambient.rgb * 0.5 + half3(0.30, 0.17, 0.075) * st.w * _SW_Lantern.w * saturate(1 + map.g * 0.35 + 0.35) / (1 + dl * dl * 0.35));
                float4 mp = mul(_SW_MirrorVP, float4(i.wp + R * 2.6, 1)); float2 mu = mp.xy / max(mp.w, 1e-3) * 0.5 + 0.5;
                half in01 = saturate(min(min(mu.x, 1 - mu.x), min(mu.y, 1 - mu.y)) * 12) * step(0.001, mp.w) * _SW_MirrorOn;
                half3 seen = SAMPLE_TEXTURE2D_LOD(_SW_Mirror, sampler_SW_Mirror, mu, e * 2.5).rgb;
                c += F * lerp(fake, seen * 1.25, in01);
                // foam and scum: churned areas, and a thin line where water works at the walls
                half edge = smoothstep(-0.16, -0.01, map.g) * (0.05 + 0.5 * e);
                half foam = saturate((e - 0.80 + m2.x * 0.55 + m1.z * 0.35) * 1.8) * 0.45 + edge * saturate(m1.z * 1.3 + 0.25);
                c += SW_Light(i.wp, half3(0, 1, 0), V, half3(0.34, 0.33, 0.27) * saturate(foam), 0.3, 0, 0.6, 0) + _SW_Ambient.rgb * foam * 0.25;
                half fg = SW_Fog(i.wp);
                return half4(SW_Tone(c * fg), saturate(max(op, F) + foam));
            }
            ENDHLSL
        }
    }
}
