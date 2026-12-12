// Fake volumetric light beam / laser for the club lighting.
// Additive, unlit, fades along the beam and (for cones) towards the silhouette edges.
Shader "Club/AdditiveBeam"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 0.3)
        _Intensity ("Intensity", Float) = 1
        _Falloff ("Fade Along Length", Float) = 1.5
        _FadeAxis ("Fade Along U (1) or V (0)", Float) = 0
        _UseEdge ("Soft Edges (cones)", Float) = 1
        _EdgePower ("Edge Softness", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Beam"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _Falloff;
                half _FadeAxis;
                half _UseEdge;
                half _EdgePower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                float3 normalWS   : TEXCOORD1;
                float3 viewWS     : TEXCOORD2;
            };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.uv = i.uv;
                o.color = i.color;
                o.normalWS = mul((float3x3)UNITY_MATRIX_M, i.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float along = lerp(i.uv.y, i.uv.x, _FadeAxis);
                half fade = pow(saturate(1.0 - along), _Falloff);
                half edge = 1.0;
                if (_UseEdge > 0.5)
                {
                    float3 n = i.normalWS;
                    float len = max(length(n), 1e-5);
                    edge = pow(saturate(abs(dot(n / len, normalize(i.viewWS)))), _EdgePower);
                }
                half a = _Color.a * i.color.a * fade * edge * _Intensity;
                return half4(_Color.rgb * i.color.rgb * a, 1.0);
            }
            ENDHLSL
        }
    }
}
