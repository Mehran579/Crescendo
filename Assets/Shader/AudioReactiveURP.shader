
Shader "Custom/AudioReactiveOrganicOrb"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (0.08, 0.35, 0.9, 1)
        [HDR] _EmissionColor("Emission Color", Color) = (0.05, 0.4, 1, 1)
        _EmissionIntensity("Emission Intensity", Range(0, 10)) = 1.5

        [Header(Audio Response)]
        [HideInInspector] _Bass("Bass", Float) = 0
        [HideInInspector] _Mids("Mids", Float) = 0
        [HideInInspector] _Treble("Treble", Float) = 0
        [HideInInspector] _AudioLevel("Audio Level", Float) = 0

        [Header(Organic Deformation)]
        _BassBulge("Bass Bulge", Range(0, 1.5)) = 0.45
        _MidWaves("Mid Waves", Range(0, 1)) = 0.16
        _TrebleDetail("Treble Detail", Range(0, 1)) = 0.08
        _NoiseScale("Noise Scale", Range(0.5, 12)) = 3
        _NoiseSpeed("Noise Speed", Range(0, 5)) = 0.8
        _WaveFrequency("Wave Frequency", Range(1, 20)) = 7
        _OverallPulse("Overall Pulse", Range(0, 0.5)) = 0.08

        [Header(Surface)]
        _Smoothness("Smoothness", Range(0, 1)) = 0.65
        _Metallic("Metallic", Range(0, 1)) = 0.1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _EmissionIntensity;

                float _Bass;
                float _Mids;
                float _Treble;
                float _AudioLevel;

                float _BassBulge;
                float _MidWaves;
                float _TrebleDetail;
                float _NoiseScale;
                float _NoiseSpeed;
                float _WaveFrequency;
                float _OverallPulse;

                half _Smoothness;
                half _Metallic;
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
                half3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            // --------------------------------
            // 3D NOISE
            // --------------------------------

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0,0,0));
                float n100 = Hash31(i + float3(1,0,0));
                float n010 = Hash31(i + float3(0,1,0));
                float n110 = Hash31(i + float3(1,1,0));

                float n001 = Hash31(i + float3(0,0,1));
                float n101 = Hash31(i + float3(1,0,1));
                float n011 = Hash31(i + float3(0,1,1));
                float n111 = Hash31(i + float3(1,1,1));

                float x00 = lerp(n000, n100, f.x);
                float x10 = lerp(n010, n110, f.x);
                float x01 = lerp(n001, n101, f.x);
                float x11 = lerp(n011, n111, f.x);

                float y0 = lerp(x00, x10, f.y);
                float y1 = lerp(x01, x11, f.y);

                return lerp(y0, y1, f.z) * 2.0 - 1.0;
            }

            // --------------------------------
            // ORGANIC DEFORMATION
            // --------------------------------

            float3 DeformPosition(float3 positionOS, float3 normalOS)
            {
                float timeValue = _Time.y * _NoiseSpeed;

                float3 direction = normalize(positionOS);

                // Large, slowly changing surface bulges
                float slowNoise = Noise3D(
                    direction * _NoiseScale + timeValue * 0.35
                );

                // Smaller, faster surface details
                float detailNoise = Noise3D(
                    direction * (_NoiseScale * 2.7) - timeValue * 0.8
                );

                // Bass: large organic deformation
                float broadBulge =
                    slowNoise * _Bass * _BassBulge;

                // Mids: flowing waves
                float flowingWave = sin(
                    (direction.x * 1.7 +
                     direction.y * 2.3 +
                     direction.z * 1.4) *
                    _WaveFrequency + timeValue * 2.0
                ) * _Mids * _MidWaves;

                // Treble: finer surface distortion
                float fineRipple =
                    detailNoise * _Treble * _TrebleDetail;

                // Overall audio pulse
                float pulse = _AudioLevel * _OverallPulse;

                float displacement =
                    broadBulge +
                    flowingWave +
                    fineRipple +
                    pulse;

                return positionOS + normalOS * displacement;
            }

            // --------------------------------
            // VERTEX
            // --------------------------------

            Varyings Vert(Attributes input)
            {
                Varyings output;

                float3 deformedOS = DeformPosition(
                    input.positionOS.xyz,
                    input.normalOS
                );

                VertexPositionInputs posInputs =
                    GetVertexPositionInputs(deformedOS);

                VertexNormalInputs normalInputs =
                    GetVertexNormalInputs(input.normalOS);

                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(
                    normalInputs.normalWS
                );

                output.fogFactor =
                    ComputeFogFactor(posInputs.positionCS.z);

                return output;
            }

            // --------------------------------
            // FRAGMENT
            // --------------------------------

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);

                Light mainLight = GetMainLight();

                half NdotL = saturate(
                    dot(normalWS, mainLight.direction)
                );

                half3 diffuse =
                    _BaseColor.rgb *
                    (0.22h + NdotL * mainLight.color);

                half3 viewDir = SafeNormalize(
                    GetWorldSpaceViewDir(input.positionWS)
                );

                half3 halfDir = SafeNormalize(
                    mainLight.direction + viewDir
                );

                half spec = pow(
                    saturate(dot(normalWS, halfDir)),
                    lerp(8.0h, 96.0h, _Smoothness)
                );

                half3 specular =
                    spec *
                    lerp(0.04h.xxx, _BaseColor.rgb, _Metallic) *
                    mainLight.color;

                // Audio-reactive glow
                half audioGlow = saturate(
                    _Bass * 0.45 +
                    _Mids * 0.25 +
                    _Treble * 0.3
                );

                half3 emission =
                    _EmissionColor.rgb *
                    (_EmissionIntensity * (0.35h + audioGlow));

                half3 color = diffuse + specular + emission;

                color = MixFog(color, input.fogFactor);

                return half4(color, _BaseColor.a);
            }

            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
