Shader "AgeOfConflicts/BattlefieldTerrain"
{
    Properties
    {
        _DryColor ("Dry Ground Color", 2D) = "white" {}
        _DryNormal ("Dry Ground Normal", 2D) = "bump" {}
        _DryMask ("Dry Ground Occlusion and Roughness", 2D) = "white" {}
        _GravelColor ("River Gravel Color", 2D) = "white" {}
        _GravelNormal ("River Gravel Normal", 2D) = "bump" {}
        _GravelMask ("River Gravel Occlusion and Roughness", 2D) = "white" {}
        _ScrubColor ("Stony Soil Color", 2D) = "white" {}
        _ScrubNormal ("Stony Soil Normal", 2D) = "bump" {}
        _ScrubMask ("Stony Soil Occlusion and Roughness", 2D) = "white" {}
        _DryScale ("Dry Ground Texture Scale", Float) = 0.55
        _GravelScale ("Gravel Texture Scale", Float) = 0.57
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"

        sampler2D _DryColor, _DryNormal, _DryMask;
        sampler2D _GravelColor, _GravelNormal, _GravelMask;
        sampler2D _ScrubColor, _ScrubNormal, _ScrubMask;
        float _DryScale, _GravelScale;

        struct Input
        {
            float4 color : COLOR;
            float2 uv_DryColor;
        };

        float Hash(float2 p)
        {
            float3 q = frac(float3(p.xyx) * 0.1031);
            q += dot(q, q.yzx + 33.33);
            return frac((q.x + q.y) * q.z);
        }

        float Field(float2 p)
        {
            float2 cell = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                        lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float2 uv = input.uv_DryColor;
            float broad = Field(uv * 0.39);
            float grit = Field(uv * 2.35 + 15.3);
            float gravel = saturate(input.color.r + (grit - 0.5) * 0.46);
            float path = input.color.g * (1.0 - gravel * 0.68);
            float scrub = saturate(input.color.b * (0.51 + broad * 1.19) * (1.0 - gravel));
            float wet = input.color.a;

            float2 sandUV = uv * _DryScale;
            float2 gravelUV = uv * _GravelScale;
            float2 scrubUV = uv * 0.39 + 0.23;
            float3 dry = tex2D(_DryColor, sandUV).rgb;
            float3 bed = tex2D(_GravelColor, gravelUV).rgb;
            float3 roughSoil = tex2D(_ScrubColor, scrubUV).rgb;
            float3 dryMask = tex2D(_DryMask, sandUV).rgb;
            float3 bedMask = tex2D(_GravelMask, gravelUV).rgb;
            float3 scrubMask = tex2D(_ScrubMask, scrubUV).rgb;
            float3 sandNormal = UnpackScaleNormal(tex2D(_DryNormal, sandUV), 1.04);
            float3 bedNormal = UnpackScaleNormal(tex2D(_GravelNormal, gravelUV), 1.16);
            float3 scrubNormal = UnpackScaleNormal(tex2D(_ScrubNormal, scrubUV), 1.45);

            dry *= lerp(float3(1.29, 1.13, 0.82), float3(1.78, 1.43, 1.00), path);
            dry = lerp(dry, roughSoil * float3(0.91, 0.86, 0.48), scrub);
            dryMask = lerp(dryMask, scrubMask, scrub);
            sandNormal = normalize(lerp(sandNormal, scrubNormal, scrub));
            bed *= lerp(float3(0.90, 0.75, 0.54), float3(1.43, 1.17, 0.87), input.color.g);
            float3 color = lerp(dry, bed, gravel) * (0.74 + broad * 0.42 + grit * 0.14);
            color *= lerp(1.0, float3(0.84, 0.83, 0.71), wet);

            output.Albedo = color;
            output.Normal = normalize(lerp(sandNormal, bedNormal, gravel));
            output.Occlusion = lerp(0.67, 1.0, lerp(dryMask.r, bedMask.r, gravel));
            output.Smoothness = saturate(1.0 - lerp(dryMask.g, bedMask.g, gravel)) * 0.73 + wet * 0.21;
            output.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
