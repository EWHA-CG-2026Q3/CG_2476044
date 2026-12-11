Shader "Final/Ice"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.45, 0.72, 0.85, 1)
        _SpecColor ("Specular Color", Color) = (1, 1, 1, 1)
        _Shininess ("Shininess", Range(4, 512)) = 96
        [HDR] _RimColor ("Rim Color", Color) = (0.55, 0.9, 1.2, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        [HDR] _TransColor ("Transmission Color", Color) = (0.3, 1.1, 1.3, 1)
        _TransPower ("Transmission Power", Range(1, 16)) = 4
        _Distortion ("Distortion", Range(0, 1)) = 0.35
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

            float4 _BaseColor;
            float4 _SpecColor;
            float _Shininess;
            float4 _RimColor;
            float _RimPower;
            float4 _TransColor;
            float _TransPower;
            float _Distortion;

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

            // 빛이 얼음 뒤에 있을 때 법선 쪽으로 휘어 들어와 비쳐 보이는 양
            float Transmission(float3 N, float3 L, float3 V)
            {
                float3 through = normalize(L + N * _Distortion);
                return pow(saturate(dot(V, -through)), _TransPower);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1));
                float3 L = mainLight.direction;
                float3 mainColor = mainLight.color * mainLight.shadowAttenuation;
                float3 diffuse = mainColor * saturate(dot(N, L));
                float3 spec = mainColor * pow(saturate(dot(N, normalize(L + V))), _Shininess);
                float3 trans = mainLight.color * Transmission(N, L, V);

                // Forward+에서 LIGHT_LOOP_BEGIN 매크로가 inputData를 읽음
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, input.positionWS);
                    float3 lc = l.color * l.distanceAttenuation;
                    diffuse += lc * saturate(dot(N, l.direction));
                    trans += lc * Transmission(N, l.direction, V);
                LIGHT_LOOP_END

                float rim = pow(saturate(1 - dot(N, V)), _RimPower);

                float3 color = _BaseColor.rgb * (SampleSH(N) + diffuse)
                             + _SpecColor.rgb * spec
                             + _RimColor.rgb * rim
                             + _TransColor.rgb * trans;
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
