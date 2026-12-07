Shader "GameVs/Fireball Surface"
{
    Properties
    {
        [MainTexture] _BaseMap ("Fireball Surface", 2D) = "white" {}
        _Brightness ("Brightness", Range(0, 3)) = 1
        [HDR] _RimColor ("Rim Color", Color) = (0, 0, 0, 0)
        _FlowSpeed ("Flow Speed", Range(0, 6)) = 2.4
        _ChargeBoost ("Charge Brightness", Range(0, 1)) = 0.65
        _ChargeRatio ("Charge Ratio", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "FireballSurface"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _RimColor;
                half _Brightness;
                half _FlowSpeed;
                half _ChargeBoost;
                half _ChargeRatio;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionOS = input.positionOS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = 1 - saturate(dot(normalWS, viewWS));
                rim = rim * rim * rim;

                float3 surfacePosition = input.positionOS * 20.0;
                float time = _Time.y * _FlowSpeed;
                float ripple = sin(dot(surfacePosition, float3(1.2, 7.1, -3.1)) - time * 1.35);
                float phase = dot(surfacePosition, float3(2.4, 4.6, 3.4)) - time + ripple * 0.8;
                float flow = sin(phase);
                float2 flowOffset = float2(flow * 0.006, ripple * 0.0045);
                half3 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv + flowOffset).rgb;
                half3 color = surface * (_Brightness * (0.95 + 0.13 * flow));
                
                half charge = saturate(_ChargeRatio);
                color += saturate(1 - color) *
                    (color * (charge * _ChargeBoost) + _RimColor.rgb * rim * (1 + charge));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
