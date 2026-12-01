Shader "AgeOfConflicts/FordProp"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _ArmMap ("Occlusion and Roughness", 2D) = "white" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _Wetness ("Wetness", Range(0, 1)) = 0
        _Bleach ("Pale Weathering", Range(0, 1)) = 0
        _AlbedoBoost ("Rock Exposure", Range(0.5, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 260

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"

        sampler2D _MainTex, _BumpMap, _ArmMap;
        fixed4 _Color;
        half _BumpScale, _Wetness, _Bleach, _AlbedoBoost;

        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
        };

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float3 mask = tex2D(_ArmMap, input.uv_MainTex).rgb;
            float3 scan = tex2D(_MainTex, input.uv_MainTex).rgb;
            float luminance = dot(scan, float3(0.299, 0.587, 0.114));
            float3 weathered = lerp(scan, float3(1.20, 1.13, 1.03) * (0.055 + luminance * 1.28), _Bleach);
            output.Albedo = weathered * input.color.rgb * _Color.rgb * _AlbedoBoost
                * lerp(float3(1.0, 1.0, 1.0), float3(0.52, 0.58, 0.60), _Wetness);
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, input.uv_MainTex), _BumpScale);
            output.Smoothness = min(0.87, (1.0 - mask.g) * 0.8 + _Wetness * 0.38);
            output.Occlusion = lerp(0.58, 1.0, mask.r);
            output.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
