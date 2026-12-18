Shader "LightEscape/BacklightGlow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Output o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv * 2 - 1;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float r2 = dot(i.uv, i.uv);
                float haze = .25 * exp(-5 * r2) + .55 * exp(-42 * r2);
                float core = 2.2 * exp(-360 * r2);
                return half4((haze + core) * half3(1,.95,.82) * saturate(1 - r2), 0);
            }
            ENDHLSL
        }
    }
}
