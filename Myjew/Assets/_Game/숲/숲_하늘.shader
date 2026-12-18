// 숲 배경 하늘. 지평선 색은 장면의 안개 색(Lighting 창의 Fog)을 따라가서 땅과 자연스럽게 이어진다.
Shader "LightEscape/ForestSky"
{
    Properties
    {
        _Mist ("Horizon (no fog)", Color) = (.435, .514, .56, 1)
        _Zenith ("Upper sky", Color) = (.108, .15, .198, 1)
        _EdgeFade ("Side edge fade", Range(0, .5)) = .15
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Mist;
                half4 _Zenith;
                half _EdgeFade;
            CBUFFER_END
            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float2 heightSide : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Input input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = TransformObjectToHClip(input.position.xyz);
                o.heightSide = float2((input.uv.y - .25) * 100, input.uv.x);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 horizon = _Mist.rgb;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    horizon = unity_FogColor.rgb;
                #endif
                // 양옆 끝은 안개 색으로 풀어 배경이 잘린 선이 보이지 않게 한다
                half side = smoothstep(0, max(_EdgeFade, .001), min(i.heightSide.y, 1 - i.heightSide.y));
                return half4(lerp(horizon, _Zenith.rgb, smoothstep(1.5, 20, i.heightSide.x) * side), 1);
            }
            ENDHLSL
        }
    }
}
