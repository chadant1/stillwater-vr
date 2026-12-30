Shader "Stillwater/Fx"
{
    // One additive shader for everything that is light rather than matter. _Mode: 0 glow card, 1 light shaft, 2 falling water, 3 soft particle
    Properties
    {
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        [Enum(Glow,0,Shaft,1,Fall,2,Particle,3)] _Mode ("Mode", Float) = 0
        _Amount ("Amount", Range(0,1)) = 1
        _Lit ("Lit by lantern", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "SWCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float _Mode; half _Amount; half _Lit;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 wp : TEXCOORD0; half4 c : TEXCOORD1; float2 uv : TEXCOORD2; half3 n : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wp = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c;
                if (_Mode < 0.5)
                {   // billboard in world space so both eyes agree
                    float3 c = TransformObjectToWorld(float3(0, 0, 0)); float s = length(TransformObjectToWorld(float3(1, 0, 0)) - c);
                    float3 f = normalize(GetCameraPositionWS() - c), r = normalize(cross(float3(0, 1, 0), f)), u = cross(f, r);
                    o.wp = c + (r * (i.uv.x - 0.5) + u * (i.uv.y - 0.5)) * s;
                }
                o.p = TransformWorldToHClip(o.wp); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 c = _Color.rgb; half a = 0;
                half2 q = i.uv * 2 - 1; half r2 = dot(q, q);
                if (_Mode < 0.5) { half g = saturate(1 - r2); c *= g * g * g * _Amount; }
                else if (_Mode < 1.5)
                {
                    half v = abs(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.wp)));
                    half m = SAMPLE_TEXTURE2D(_SW_Caustic, sampler_SW_Caustic, float2(i.uv.x * 2 + _Time.y * 0.006, i.uv.y * 0.08)).b;
                    c *= v * v * i.uv.y * (0.35 + 1.3 * m) * _Amount;
                }
                else if (_Mode < 2.5)
                {
                    float2 u = i.uv * float2(5, 0.42); u.y += _Time.y * 2.9;
                    half n = SAMPLE_TEXTURE2D(_SW_Caustic, sampler_SW_Caustic, u).b + SAMPLE_TEXTURE2D(_SW_Grain, sampler_SW_Grain, u * float2(0.7, 0.5) + 0.3).z * 0.7;
                    half v = abs(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.wp)));
                    half n2 = SAMPLE_TEXTURE2D(_SW_Grain, sampler_SW_Grain, float2(i.uv.x * 2.3 + 0.17, i.uv.y * 0.16 + _Time.y * 1.7)).w;
                    half s = saturate((n * 0.62 + n2 * 0.9 - 1.22 + 0.30 * _Amount) * 3.4) * _Amount * smoothstep(0.05, 0.7, v) * (0.55 + 0.45 * i.uv.y);
                    half3 L = half3(1.0, 0.6, 0.28) * _SW_Lantern.w * 5 / (2 + dot(i.wp - _SW_Lantern.xyz, i.wp - _SW_Lantern.xyz));
                    c = (c + L * 0.35) * s; a = s * 0.45;
                }
                else
                {
                    half g = saturate(1 - r2); half3 L = half3(1.0, 0.62, 0.30) * _SW_Lantern.w * 4 / (0.6 + dot(i.wp - _SW_Lantern.xyz, i.wp - _SW_Lantern.xyz));
                    c = i.c.rgb * lerp(c, c * (L + _SW_Ambient.rgb * 6), _Lit) * g * i.c.a;
                }
                return half4(c * SW_Fog(i.wp), a);
            }
            ENDHLSL
        }
    }
}
