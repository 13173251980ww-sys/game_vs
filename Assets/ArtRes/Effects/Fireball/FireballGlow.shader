Shader "GameVs/Effects/Fireball Glow"
{
    Properties
    {
        _Intensity ("Glow Intensity", Range(0, 6)) = 2
        [Toggle] _Ribbon ("Trail Profile", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Intensity;
                half _Ribbon;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half distanceFromCenter = lerp(length(input.uv), abs(input.uv.y), _Ribbon);
                half glow = saturate(1.0 - distanceFromCenter);
                return half4(input.color.rgb * input.color.a * glow * glow * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
