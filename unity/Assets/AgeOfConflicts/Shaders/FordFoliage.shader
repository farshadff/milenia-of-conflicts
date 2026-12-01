Shader "AgeOfConflicts/FordFoliage"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Wind ("Canopy Motion", Range(0, 0.08)) = 0
        _Translucency ("Leaf Fill", Range(0, 0.30)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        LOD 220

        CGPROGRAM
        #pragma surface surf Standard vertex:moveLeaves addshadow
        #pragma target 3.0

        fixed4 _Color;
        half _Wind, _Translucency;

        struct Input
        {
            float4 color : COLOR;
            float facing : VFACE;
        };

        void moveLeaves(inout appdata_full data)
        {
            float3 world = mul(unity_ObjectToWorld, data.vertex).xyz;
            float phase = _Time.y * 1.21 + dot(world.xz, float2(0.87, 0.63));
            float tip = saturate(data.texcoord.y);
            float movement = _Wind * (sin(phase) * 0.72 + sin(phase * 2.9) * 0.17) * tip;
            data.vertex.xyz += float3(movement, movement * 0.44, -movement * 0.63);
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float3 leaves = input.color.rgb * _Color.rgb;
            output.Albedo = leaves;
            output.Normal = float3(0, 0, input.facing >= 0 ? 1 : -1);
            output.Emission = leaves * _Translucency;
            output.Occlusion = 0.85;
            output.Smoothness = 0.22;
            output.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
