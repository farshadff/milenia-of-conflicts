Shader "AgeOfConflicts/FordUniform"
{
    Properties
    {
        _Color ("Surface Color", Color) = (1, 1, 1, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.3
        _Weave ("Cloth Weave", Range(0, 1)) = 0
        _VertexTint ("Anatomical Tone", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 220

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Color;
        half _Metallic, _Smoothness, _Weave, _VertexTint;
        float _FordCloseupDetail;

        struct Input
        {
            float3 worldPos;
            float4 color : COLOR;
        };

        float Grain(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float3 model = mul(unity_WorldToObject, float4(input.worldPos, 1.0)).xyz;
            float3 surfaceCell = model * 44.0;
            float wear = Grain(floor(surfaceCell));
            float footprint = length(fwidth(model));
            float visibility = 1.0 - smoothstep(0.004, 0.036, footprint);
            float weave = 0.0;
            UNITY_BRANCH
            if (_FordCloseupDetail > 0.01 && _Weave > 0.01)
            {
                float threads = sin((model.x + model.z * 0.48) * 145.0) * sin(model.y * 175.0);
                float weaveVisibility = 1.0 - smoothstep(0.015, 0.038, footprint);
                weave = threads * 0.12 * _Weave * _FordCloseupDetail * weaveVisibility;
            }
            output.Albedo = _Color.rgb * lerp(1.0, input.color.rgb, _VertexTint)
                * (1.0 + (wear - 0.5) * visibility * (0.13 + _Weave * 0.09) + weave);
            output.Metallic = _Metallic;
            output.Smoothness = saturate(_Smoothness + (wear - 0.5) * visibility * 0.18);
            output.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Standard"
}
