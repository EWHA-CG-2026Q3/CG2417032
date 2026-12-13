
Shader "CandyHouse/CookieSoftLight"
{
    Properties
    {
        _BaseColor ("Cookie Color", Color) = (0.73, 0.43, 0.25, 1)
        _Ambient ("Ambient Brightness", Range(0, 1)) = 0.25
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
                half _Ambient;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();

                half3 N = normalize(IN.normalWS);
                half3 L = normalize(mainLight.direction);

                // Half-Lambert: 어두운 면도 부드럽게 표현
                half NdotL = dot(N, L);
                half diffuse = (NdotL * 0.5 + 0.5);
                diffuse = diffuse * diffuse;

                half3 lighting =
                    _Ambient +
                    diffuse * mainLight.color;

                return half4(_BaseColor.rgb * lighting, 1);
            }
            ENDHLSL
        }
    }
}