// Thorba's wall damage decals (bullet holes, shell scars, water stains, soot): the texture multiplied onto what is
// already drawn at twice its value, so 0.5 leaves the wall as it is, darker darkens and lighter lightens. The decal
// takes the wall's own light, shadow and fog. The texture must be imported linear (it is: *_detail_albedo*).
Shader "Thorba/Decal Multiply 2x"
{
    Properties
    {
        _BaseMap ("Texture (0.5 = no change)", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend DstColor SrcColor
            ZWrite Off
            Offset -1, -1
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
