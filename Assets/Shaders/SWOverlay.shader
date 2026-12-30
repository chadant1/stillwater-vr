Shader "Stillwater/Overlay"
{
    // Head-locked dome: comfort vignette, going under, and black.
    Properties { _Black ("Black", Range(0,1)) = 0 _Vig ("Vignette", Range(0,1)) = 0 _Under ("Under", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay+100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Black, _Vig, _Under;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.d = i.p.xyz; o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half z = normalize(i.d).z; half v = smoothstep(0.93, 0.70, z) * _Vig;
                half a = max(max(v, _Black), _Under * 0.86);
                return half4(lerp(half3(0, 0, 0), half3(0.006, 0.014, 0.011) * (0.4 + z), _Under * (1 - _Black)), a);
            }
            ENDHLSL
        }
    }
}
