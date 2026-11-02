Shader "MFPS/Triplanar Weapon Camo"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _BumpMap("Normal Map", 2D) = "bump" {}
        _AOMap("Ambient Occlusion", 2D) = "white" {}
        _Metallic("Metallic", Range(0, 1)) = 0      
        _Glossiness("Glossiness", Range(0, 1)) = 0.5    
        _AOMultiplier("AO Multiplier", Range(0, 2)) = 1
        _Scale("Scale", Vector) = (1, 1, 1) 
        _Rotation("Rotation", Range(0, 360)) = 0               
        _FlipHorizontal("Flip Horizontal", Range(0, 1)) = 0       
        _UVOffsetX("UV Offset X", Range(-1, 1)) = 0
        _UVOffsetY("UV Offset Y", Range(-1, 1)) = 0
    }

    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        LOD 100

        CGPROGRAM
        #pragma surface surf Standard

        sampler2D _MainTex;
        float3 _Scale;
        float _Rotation;
        float _FlipHorizontal;
        float _Metallic;
        sampler2D _BumpMap;
        float _Glossiness;
        sampler2D _AOMap;
        float _AOMultiplier;
        float _UVOffsetX;
        float _UVOffsetY;

        struct Input
        {
            float3 worldNormal;
            float3 worldPos;
            float2 uv_BumpMap;
            INTERNAL_DATA
        };

        float4 Projection(sampler2D tex, float3 coord, float2 uvOffset)
        {
            coord = abs(coord);
            float2 uv = float2(coord.y, coord.z);
            uv *= _Scale.yz;

            // Apply rotation
            float rad = _Rotation * (3.14159265 / 180.0);
            float2 rotatedUV;
            rotatedUV.x = uv.x * cos(rad) - uv.y * sin(rad);
            rotatedUV.y = uv.x * sin(rad) + uv.y * cos(rad);

            // Apply horizontal flipping
            rotatedUV.x = lerp(rotatedUV.x, 1.0 - rotatedUV.x, _FlipHorizontal);

            // Apply the UV offsets
            rotatedUV.x += uvOffset.x;
            rotatedUV.y += uvOffset.y;

            return tex2D(tex, rotatedUV);
        }

       void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // Calculate the world normal
            float3 worldNormal = WorldNormalVector(IN, float3(0, 0, 1));

            // Transform the world position to the object's local position
            float3 localPos = mul(unity_WorldToObject, float4(IN.worldPos, 1)).xyz;

            // Apply triplanar mapping
            float4 xProjection = Projection(_MainTex, localPos * _Scale.x, float2(_UVOffsetX, _UVOffsetY));
            float4 yProjection = Projection(_MainTex, localPos * _Scale.y, float2(_UVOffsetX, _UVOffsetY));
            float4 zProjection = Projection(_MainTex, localPos * _Scale.z, float2(_UVOffsetX, _UVOffsetY));
            o.Albedo = lerp(lerp(xProjection, yProjection, worldNormal.y), zProjection, worldNormal.z).rgb;

            // Apply metallic effect
            o.Metallic = _Metallic;

            // Sample the normal texture and apply it
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));

            // Adjust the Glossiness
            o.Smoothness = _Glossiness;

            // Sample the AO map and apply the multiplier
            o.Occlusion = tex2D(_AOMap, IN.uv_BumpMap).r * _AOMultiplier;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
