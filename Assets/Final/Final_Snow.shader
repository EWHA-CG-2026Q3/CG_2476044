Shader "Final/Snow"
{
    Properties
    {
        _LitColor ("Lit Color", Color) = (1, 0.97, 0.92, 1)
        _ShadeColor ("Shade Color", Color) = (0.42, 0.55, 0.8, 1)
        [HDR] _SparkleColor ("Sparkle Color", Color) = (1.6, 1.8, 2.2, 1)
        _SparkleScale ("Sparkle Scale", Float) = 40
        _SparkleStrength ("Sparkle Strength", Range(0, 4)) = 1.2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _LitColor;
            float4 _ShadeColor;
            float4 _SparkleColor;
            float _SparkleScale;
            float _SparkleStrength;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float fogFactor   : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // Dave Hoskins, Hash without Sine
            float3 Hash3(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1));
                float3 L = mainLight.direction;
                float h = dot(N, L) * 0.5 + 0.5;
                h = smoothstep(0.05, 0.85, h * h) * mainLight.shadowAttenuation;
                // 빛 받는 면은 따뜻한 흰색, 그늘은 푸른색
                float3 color = lerp(_ShadeColor.rgb, _LitColor.rgb, h) * mainLight.color
                             + _ShadeColor.rgb * SampleSH(N);

                // Forward+에서 LIGHT_LOOP_BEGIN 매크로가 inputData를 읽음
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, input.positionWS);
                    color += _LitColor.rgb * l.color * l.distanceAttenuation * saturate(dot(N, l.direction));
                LIGHT_LOOP_END

                // 눈 알갱이마다 법선이 조금씩 달라 시선에 따라 몇 개만 반짝임
                float3 grain = Hash3(floor(input.positionWS * _SparkleScale));
                float3 grainN = normalize(N + (grain - 0.5) * 0.8);
                // 지수 96으로 하이라이트를 아주 작게, grain.x가 0.9 이상인 10% 알갱이만 반짝임
                float glint = pow(saturate(dot(grainN, normalize(L + V))), 96) * step(0.9, grain.x);
                color += _SparkleColor.rgb * glint * _SparkleStrength * mainLight.color * mainLight.shadowAttenuation;

                color = MixFog(color, input.fogFactor);
                return float4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
