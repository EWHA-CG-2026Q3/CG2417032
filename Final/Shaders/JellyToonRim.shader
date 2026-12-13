
Shader "CandyHouse/JellyToonRim"
{
    Properties
    {
        _BaseColor ("Jelly Color", Color) = (1, 0.35, 0.65, 1)
        _ShadowColor ("Shadow Color", Color) = (0.3, 0.08, 0.25, 1)
        _RimColor ("Rim Color", Color) = (1, 0.8, 1, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _RimColor;
                half _RimPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();

                half3 N = normalize(IN.normalWS);
                half3 L = normalize(mainLight.direction);
                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // 3단계 Toon Shading
                half brightness = saturate(dot(N, L));

                half shade = 0.25;
                if (brightness > 0.65)
                    shade = 1.0;
                else if (brightness > 0.3)
                    shade = 0.65;

                half3 toon = lerp(
                    _ShadowColor.rgb,
                    _BaseColor.rgb * (0.4 + 0.6 * mainLight.color),
                    shade
                );

                // 카메라를 향한 면의 가장자리에 빛 추가
                half rim = pow(
                    1.0 - saturate(dot(N, V)),
                    _RimPower
                );

                half3 finalColor = toon + rim * _RimColor.rgb;

                return half4(finalColor, 1);
            }
            ENDHLSL
        }
    }
}