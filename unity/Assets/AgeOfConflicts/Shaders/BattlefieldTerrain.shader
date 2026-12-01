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
        _LitterColor ("Dry Grass and Leaf Litter Color", 2D) = "white" {}
        _LitterNormal ("Dry Grass and Leaf Litter Normal", 2D) = "bump" {}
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
        sampler2D _LitterColor, _LitterNormal;
        float _DryScale, _GravelScale;
        float _FordCloseupDetail;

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
            float scrub = saturate((0.31 + input.color.b * 0.62) * (0.54 + broad * 0.73) * (1.0 - gravel));
            float litter = smoothstep(0.23, 0.75, input.color.b + (grit - 0.5) * 0.36) * (1.0 - gravel) * (1.0 - path);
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

            dry *= lerp(float3(1.23, 1.10, 0.80), float3(1.75, 1.53, 1.10), path);
            float3 stonyTint = lerp(float3(0.94, 0.97, 0.62), float3(1.52, 1.43, 1.04), path);
            dry = lerp(dry, roughSoil * stonyTint, scrub * (0.72 + grit * 0.33));
            dryMask = lerp(dryMask, scrubMask, scrub);
            sandNormal = normalize(lerp(sandNormal, scrubNormal, scrub));
            float2 litterUV = float2(uv.x * 0.87 + uv.y * 0.49, uv.y * 0.87 - uv.x * 0.49) * 0.52;
            float2 litterDx = ddx(litterUV);
            float2 litterDy = ddy(litterUV);
            UNITY_BRANCH
            if (litter > 0.015)
            {
                float3 grass = tex2Dgrad(_LitterColor, litterUV, litterDx, litterDy).rgb
                    * lerp(float3(1.20, 1.19, 0.78), float3(0.82, 1.04, 0.46), input.color.b);
                float3 matted = UnpackScaleNormal(tex2Dgrad(_LitterNormal, litterUV, litterDx, litterDy), 1.06);
                matted.xy = float2(matted.x * 0.87 - matted.y * 0.49, matted.y * 0.87 + matted.x * 0.49);
                float amount = litter * (0.63 + broad * 0.31);
                dry = lerp(dry, grass, amount);
                dryMask.rg = lerp(dryMask.rg, float2(0.74, 0.90), amount);
                sandNormal = normalize(lerp(sandNormal, matted, amount));
            }
            bed *= lerp(float3(0.90, 0.75, 0.54), float3(1.43, 1.17, 0.87), input.color.g);
            float3 color = lerp(dry, bed, gravel) * (0.74 + broad * 0.42 + grit * 0.14);
            color *= lerp(1.0, float3(0.84, 0.83, 0.71), wet);

            // Reuse the existing mipmapped sand map for a subtle close-range detail pass.
            // The camera supplies a uniform blend, so the extra sample is skipped at distant zoom.
            UNITY_BRANCH
            if (_FordCloseupDetail > 0.01)
            {
                float2 detailUV = float2(uv.x * 0.83 - uv.y * 0.56, uv.x * 0.56 + uv.y * 0.83) * 1.38;
                float detailLuma = dot(tex2D(_DryColor, detailUV).rgb, float3(0.299, 0.587, 0.114));
                float detailShade = lerp(0.78, 1.18, saturate(detailLuma));
                float detailMask = (1.0 - gravel * 0.66) * (1.0 - wet * 0.72);
                color *= lerp(1.0, detailShade, _FordCloseupDetail * detailMask * 0.34);
            }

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
