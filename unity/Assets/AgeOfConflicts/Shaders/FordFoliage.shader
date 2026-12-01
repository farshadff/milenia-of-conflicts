Shader "AgeOfConflicts/FordFoliage"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Wind ("Canopy Motion", Range(0, 0.08)) = 0
        _Translucency ("Leaf Fill", Range(0, 0.30)) = 0.12
        _CanopyDetail ("Leaf Vein and Interior Shade", Range(0, 1)) = 0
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
        half _Wind, _Translucency, _CanopyDetail;

        struct Input
        {
            float4 color : COLOR;
            float facing : VFACE;
            float2 leafUV;
        };

        void moveLeaves(inout appdata_full data, out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input, output);
            output.leafUV = data.texcoord.xy;
            float3 world = mul(unity_ObjectToWorld, data.vertex).xyz;
            float phase = _Time.y * 1.21 + dot(world.xz, float2(0.87, 0.63));
            float tip = saturate(data.texcoord.y);
            float movement = _Wind * (sin(phase) * 0.72 + sin(phase * 2.9) * 0.17) * tip;
            data.vertex.xyz += float3(movement, movement * 0.44, -movement * 0.63);
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            half shade = lerp(1, saturate(input.color.a), _CanopyDetail);
            half vein = (1 - smoothstep(0.021, 0.10, abs(input.leafUV.x - 0.5)))
                * smoothstep(0.34, 0.52, input.leafUV.y) * (1 - smoothstep(0.78, 0.98, input.leafUV.y));
            half3 leaves = input.color.rgb * _Color.rgb * (1 + vein * _CanopyDetail * 0.12);
            output.Albedo = leaves * lerp(0.56, 1, shade);
            output.Normal = float3(0, 0, input.facing >= 0 ? 1 : -1);
            output.Emission = leaves * _Translucency * shade;
            output.Occlusion = 0.85 * shade;
            output.Smoothness = lerp(0.17, 0.28, _CanopyDetail);
            output.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
