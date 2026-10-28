// Thorba's sky: a warm, hazy golden-hour gradient built to cost next to nothing on phones. The gradient (zenith, a warm
// band, the horizon in the fog's own colour) is worked out per vertex of the sky mesh; per pixel there is only a soft sun
// glow and disc round _SunDir (set from the scene's sun by ThorbaLighting) and one fetch of a small tiling cirrus mask,
// laid flat over the sky and faded out toward the horizon. No scattering maths, no loops; clouds drift only if
// _CloudDrift is above 0.
Shader "Thorba/Sky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.42, 0.56, 0.72, 1)
        _MidColor ("Warm band", Color) = (0.86, 0.78, 0.64, 1)
        _HorizonColor ("Horizon (the fog's colour)", Color) = (0.9, 0.78, 0.6, 1)
        _GroundColor ("Below the horizon", Color) = (0.72, 0.62, 0.48, 1)
        _BandHeight ("Warm band height", Range(0.02, 0.6)) = 0.12
        _SunDir ("Toward the sun (world)", Vector) = (0.3, 0.35, 0.88, 0)
        _SunColor ("Sun glow", Color) = (1, 0.84, 0.6, 1)
        _SunGlow ("Glow strength", Range(0, 2)) = 0.55
        _SunDisc ("Disc strength", Range(0, 8)) = 3
        _CloudTex ("Cirrus mask", 2D) = "black" {}
        _CloudColor ("Cirrus colour", Color) = (1, 0.93, 0.82, 1)
        _CloudOpacity ("Cirrus opacity", Range(0, 1)) = 0.25
        _CloudScale ("Cirrus scale", Float) = 0.22
        _CloudDrift ("Cirrus drift (0 = still)", Float) = 0
        _Exposure ("Exposure", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CloudTex);
            SAMPLER(sampler_CloudTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _MidColor, _HorizonColor, _GroundColor, _SunColor, _CloudColor;
                float4 _SunDir, _CloudTex_ST;
                half _BandHeight, _SunGlow, _SunDisc, _CloudOpacity, _Exposure;
                float _CloudScale, _CloudDrift;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
                half3 sky : TEXCOORD1;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                float3 d = normalize(i.positionOS.xyz);
                o.dir = d;
                // the gradient: horizon (the fog's colour) to the warm band to the zenith; below it, the ground haze
                half up = saturate(d.y);
                half3 c = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0h, _BandHeight, up));
                c = lerp(c, _ZenithColor.rgb, smoothstep(_BandHeight * 0.5h, 0.6h, up));
                o.sky = lerp(c, _GroundColor.rgb, smoothstep(0.0h, -0.08h, d.y));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 c = i.sky;
                // the sun: a broad warm glow, a tighter one, a soft disc
                half s = saturate(dot(d, normalize(_SunDir.xyz)));
                half s2 = s * s, s4 = s2 * s2, s8 = s4 * s4, s32 = s8 * s8 * s8 * s8;
                c += _SunColor.rgb * (_SunGlow * (0.35h * s8 + s32) + _SunDisc * smoothstep(0.9993h, 0.9997h, s));
                // the cirrus: a flat layer over the sky, thinning out toward the horizon
                float h = max(d.y, 0.0);
                float2 uv = d.xz / (h + 0.35) * _CloudScale + _Time.x * _CloudDrift * float2(1, 0.3);
                half m = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, uv).r * smoothstep(0.08h, 0.45h, (half)h);
                c = lerp(c, _CloudColor.rgb * (1.0h + 0.3h * s8), m * _CloudOpacity);
                return half4(c * _Exposure, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
