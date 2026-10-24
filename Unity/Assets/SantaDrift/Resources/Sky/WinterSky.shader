// Cel de capvespre de Nadal (equivalent al ProceduralSkyMaterial de la versió Godot).
// Viu dins de Resources perquè s'inclogui sempre a la compilació web.
Shader "SantaDrift/WinterSky"
{
    Properties
    {
        _Top ("Zenit", Color) = (0.12, 0.21, 0.40, 1)
        _Horizon ("Horitzó", Color) = (0.85, 0.65, 0.63, 1)
        _Ground ("Terra", Color) = (0.56, 0.65, 0.74, 1)
        _Curve ("Corba del degradat", Float) = 0.45
        _SunDir ("Direcció del sol", Vector) = (-0.45, 0.16, 0.88, 0)
        _SunColor ("Color del sol", Color) = (1, 0.82, 0.62, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Horizon, _Ground, _SunColor;
                float4 _SunDir;
                float _Curve;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings vert (Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                half3 color;
                if (d.y >= 0)
                    color = lerp(_Horizon.rgb, _Top.rgb, pow(saturate(d.y), _Curve));
                else
                    color = lerp(_Horizon.rgb, _Ground.rgb, saturate(-d.y * 5));
                float sun = saturate(dot(d, normalize(_SunDir.xyz)));
                color += _SunColor.rgb * (pow(sun, 900) * 1.5 + pow(sun, 14) * 0.22);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
