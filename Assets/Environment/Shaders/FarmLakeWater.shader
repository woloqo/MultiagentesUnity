Shader "Farm/Lake Water"
{
    Properties
    {
        _DayWater ("Day Water", Color) = (0.075, 0.46, 0.53, 1)
        _DayShore ("Day Shore", Color) = (0.19, 0.69, 0.64, 1)
        _NightWater ("Night Water", Color) = (0.031, 0.115, 0.21, 1)
        _NightShore ("Night Shore", Color) = (0.09, 0.29, 0.37, 1)
        _NightBlend ("Day to Night", Range(0, 1)) = 0
        _WaveScale ("Wave Frequency", Range(0.05, 4)) = 0.85
        _WaveSpeed ("Wave Speed", Range(0, 4)) = 0.75
        _ShoreStrength ("Shore Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _DayWater;
            half4 _DayShore;
            half4 _NightWater;
            half4 _NightShore;
            half _NightBlend;
            float _WaveScale;
            float _WaveSpeed;
            half _ShoreStrength;
            float4 _DuckWakes[4];
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Lake Water"
            Tags { "LightMode" = "UniversalForwardOnly" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings WaterVertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half DuckWake(float2 position, float4 duck, float reach, float phase)
            {
                float2 offset = position - duck.xy;
                float behind = -dot(offset, duck.zw);
                float side = abs(dot(offset, float2(-duck.w, duck.z)));
                float edge = abs(side - behind * 0.52);
                half band = 1 - smoothstep(0.008, 0.044, edge);
                half fade = smoothstep(0.09, 0.22, behind) * (1 - smoothstep(reach * 0.48, reach, behind));
                half ripple = 0.67 + 0.33 * sin(behind * 30 - phase * 6);
                return band * fade * ripple;
            }

            half4 WaterFragment(Varyings input) : SV_Target
            {
                // Two crossing waves move in world space so their size is independent of mesh scale.
                const float2 waveDirectionA = float2(0.94, 0.34);
                const float2 waveDirectionB = float2(-0.53, 0.85);
                float2 field = input.positionWS.xz * _WaveScale;
                float time = _Time.y * _WaveSpeed;
                float waveA;
                float slopeA;
                float waveB;
                float slopeB;
                sincos(dot(field, waveDirectionA) * 2.3 + time, waveA, slopeA);
                sincos(dot(field, waveDirectionB) * 3.6 - time * 0.73, waveB, slopeB);

                float2 slope = waveDirectionA * (slopeA * 0.105) + waveDirectionB * (slopeB * 0.07);
                half3 normalWS = normalize(half3(-slope.x, 1, -slope.y));
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half facing = 1 - saturate(dot(normalWS, viewWS));
                half fresnel = facing * facing * facing;

                // UV0 is centered at (0.5, 0.5), with the shoreline at radius 0.5.
                float radial = 2 * length(input.uv - 0.5);
                half shallows = smoothstep(0.62, 1.0, radial) * _ShoreStrength;
                float shoreDistance = radial + waveA * 0.019 + waveB * 0.013;
                half outerRipple = 1 - smoothstep(0.005, 0.030, abs(shoreDistance - 0.939));
                half innerRipple = 1 - smoothstep(0.003, 0.022, abs(shoreDistance - 0.879));
                half shoreRipples = (outerRipple * smoothstep(-0.18, 0.70, waveB)
                    + innerRipple * 0.54 * smoothstep(0.20, 0.86, -waveB)) * _ShoreStrength;

                // Crossing phases split the narrow crests into moving streaks with softer wakes.
                half waveCrest = smoothstep(0.66, 0.94, waveA * 0.76 + waveB * 0.24);
                half waveWake = smoothstep(0.27, 0.91, waveA)
                    * smoothstep(-0.45, 0.36, waveB) * saturate(0.62 + slopeA * 0.52);

                half3 deep = lerp(_DayWater.rgb, _NightWater.rgb, _NightBlend);
                half3 shore = lerp(_DayShore.rgb, _NightShore.rgb, _NightBlend);
                half waveTint = waveA * 0.06 + waveB * 0.045;
                half3 water = lerp(deep, shore, saturate(0.13 + shallows * 0.77 + waveTint));
                water = lerp(water, shore, fresnel * 0.42);
                half3 rippleColor = lerp(half3(0.27, 0.64, 0.58), half3(0.045, 0.15, 0.22), _NightBlend);
                half rippleMask = waveCrest * 0.42 + waveWake * 0.13 + shoreRipples * 0.42;
                water = lerp(water, rippleColor, saturate(rippleMask * (1 - fresnel * 0.23)));

                half duckWake = DuckWake(input.positionWS.xz, _DuckWakes[0], 0.78, time);
                [unroll]
                for (int i = 1; i < 4; i++)
                    duckWake = max(duckWake, DuckWake(input.positionWS.xz, _DuckWakes[i], 0.50, time));
                half3 wakeColor = lerp(half3(0.53, 0.77, 0.66), half3(0.10, 0.26, 0.31), _NightBlend);
                water = lerp(water, wakeColor, duckWake * 0.57);

                Light sun = GetMainLight();
                half3 moonDirection = half3(0.43, 0.87, -0.24);
                half3 lightWS = SafeNormalize(lerp(sun.direction, moonDirection, _NightBlend));
                half3 halfDirection = SafeNormalize(lightWS + viewWS);
                half glint = pow(saturate(dot(normalWS, halfDirection)), 34.0);
                half3 glintColor = lerp(saturate(sun.color) * 0.22, half3(0.018, 0.055, 0.10), _NightBlend);
                water += glintColor * glint;

                half fog = InitializeInputDataFog(float4(input.positionWS, 1), 0);
                return half4(MixFog(water, fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Depth Only"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            float4 DepthVertex(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }

            float DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }
    }
}
