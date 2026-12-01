Shader "AgeOfConflicts/RiverWater"
{
    Properties
    {
        _ShallowColor ("Shallow Water", Color) = (0.19, 0.53, 0.43, 1)
        _DeepColor ("Deep Water", Color) = (0.03, 0.28, 0.33, 1)
        _FoamColor ("Foam", Color) = (0.88, 0.92, 0.84, 1)
        _FlowSpeed ("Current Speed (m/s)", Float) = 0.6
        _DepthBlend ("Depth Blend (m)", Float) = 1.5
        _FoamDepth ("Foam Depth Range (m)", Float) = 0.38
        _Smoothness ("Smoothness", Range(0, 1)) = 0.76
        _Refraction ("Refraction Strength", Range(0, 0.04)) = 0.021
        [NoScaleOffset] _ContactFoam ("Rock Foam and Wake", 2D) = "black" {}
        [NoScaleOffset] _CausticPattern ("Riverbed Caustic Pattern", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        LOD 300

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D _FordOpaqueColor;
            sampler2D _ContactFoam;
            sampler2D _CausticPattern;
            float _FordOpaqueColorAvailable;
            float4 _ShallowColor, _DeepColor, _FoamColor;
            float _FlowSpeed, _DepthBlend, _FoamDepth, _Smoothness, _Refraction;

            struct v2f
            {
                float4 position : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float3 world : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
                float bakedDepth : TEXCOORD3;
            };

            v2f vert(appdata_full input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.screenPos = ComputeScreenPos(output.position);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.eyeDepth = -UnityObjectToViewPos(input.vertex).z;
                output.bakedDepth = input.color.r * _DepthBlend;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
            }

            float SignedDepth(float2 screenUV, v2f input)
            {
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, screenUV);
                float plane = raw;
                #if defined(UNITY_REVERSED_Z)
                    plane = 1.0 - plane;
                #endif
                if (plane > 0.9999 || plane < 0.0001)
                    return input.bakedDepth;

                float eye = unity_OrthoParams.w > 0.5
                    ? lerp(_ProjectionParams.y, _ProjectionParams.z, plane)
                    : LinearEyeDepth(raw);
                return (eye - input.eyeDepth) * max(0.12, abs(UNITY_MATRIX_V[2].y));
            }

            float FoamCells(float2 p, float pixelFootprint)
            {
                float2 cell = floor(p);
                float closest = 8.0;
                float next = 8.0;
                [unroll] for (int z = -1; z <= 1; ++z)
                {
                    [unroll] for (int x = -1; x <= 1; ++x)
                    {
                        float2 neighbor = cell + float2(x, z);
                        float2 seed = float2(Hash(neighbor + 17.3), Hash(neighbor - 28.7));
                        float2 delta = neighbor + 0.06 + seed * 0.88 - p;
                        float distance = dot(delta, delta);
                        next = min(next, max(closest, distance));
                        closest = min(closest, distance);
                    }
                }
                return 1.0 - smoothstep(0.026, 0.064 + pixelFootprint * 0.41, next - closest);
            }

            half4 frag(v2f input) : SV_Target
            {
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float depth = max(0.0, SignedDepth(screenUV, input));
                float2 xz = input.world.xz;
                float2 stream = xz - float2(_Time.y * _FlowSpeed, 0.0);
                float wind = Noise(stream * float2(0.42, 0.94));
                float eddies = Noise(stream * float2(1.11, 2.87) + 18.5);
                float fine = Noise(stream * float2(2.84, 6.93) - 6.13);
                float current = Noise(stream * float2(0.81, 1.62) - 25.0);
                float ripple = sin(dot(stream, float2(1.21, 14.2)) + wind * 7.8 + eddies * 4.6 + current * 4.8);
                float cross = sin(dot(stream, float2(-4.76, 11.10)) + wind * 3.8 + fine * 3.1 + current * 3.1);
                float chop = sin(dot(stream, float2(5.47, 26.4)) + eddies * 5.1 + ripple * 1.21);
                float3 normal = normalize(float3(cross * 0.096 + chop * 0.068,
                    1.0, ripple * (0.044 + current * 0.062) + chop * 0.094));
                float3 view = unity_OrthoParams.w > 0.5
                    ? normalize(UNITY_MATRIX_V[2].xyz)
                    : normalize(_WorldSpaceCameraPos - input.world);
                float facing = saturate(dot(normal, view));
                float fresnel = 0.018 + 0.982 * pow(1.0 - facing, 5.0);
                float glint = pow(saturate(dot(normal, normalize(view + normalize(_WorldSpaceLightPos0.xyz)))),
                    lerp(22.0, 61.0, _Smoothness));
                float3 sky = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflect(-view, normal), 3.0), unity_SpecCube0_HDR);
                sky = min(sky, float3(0.38, 0.55, 0.67));
                float3 reflection = lerp(float3(0.012, 0.067, 0.077), sky, 0.33) * fresnel;
                reflection += glint * float3(0.34, 0.28, 0.15) * (0.64 + wind * 0.40);
                float crest = smoothstep(0.72, 0.995, ripple * 0.31 + cross * 0.40 + chop * 0.29);
                reflection += crest * smoothstep(0.40, 0.78, fine) * float3(0.104, 0.23, 0.24);

                float2 contact = tex2D(_ContactFoam, xz / float2(144.0, 24.0) + 0.5).rg;
                float shoal = (1.0 - smoothstep(0.061, max(0.12, _FoamDepth), depth))
                    * smoothstep(0.007, 0.058, depth);
                float whiteWater = max(shoal * 0.40, contact.x * 1.02 + contact.y * 0.45);
                float footprint = (fwidth(stream.x) + fwidth(stream.y)) * 0.8;
                float foam = 0.0;
                if (whiteWater > 0.018)
                {
                    float2 warp = float2(
                        Noise(stream * 2.2 + float2(23.7, 5.8)),
                        Noise(stream * 1.62 + float2(5.2, 31.7))) - 0.5;
                    float2 cells = stream * float2(2.41, 3.66) + warp * 2.16;
                    float gaps = smoothstep(0.23, 0.67, Noise(stream * 1.23 + 47.2));
                    float lace = FoamCells(cells, footprint);
                    foam = whiteWater * lace * (0.53 + gaps * 0.57);
                    foam += contact.x * smoothstep(0.50, 0.85, eddies) * (0.12 + current * 0.12);
                }

                float shelfFade = smoothstep(0.045, 0.53, input.bakedDepth - depth) * (1.0 - contact.x * 0.72);
                float opticalDepth = lerp(depth, max(depth, input.bakedDepth * 0.94), shelfFade);
                opticalDepth = max(0.0, opticalDepth + (wind - 0.5) * 0.16 * smoothstep(0.34, 0.84, depth));
                float nearCaustics = smoothstep(0.064, 0.19, depth) * (1.0 - smoothstep(0.66, 1.42, opticalDepth));
                float2 bedXZ = xz - view.xz * depth / max(0.23, abs(view.y));
                float2 drift = float2(_Time.y * _FlowSpeed * 0.115, _Time.y * -0.021);
                float2 raysA = bedXZ * 0.43 - drift + normal.xz * 0.28;
                float2 raysB = float2(bedXZ.x * 0.80 - bedXZ.y * 0.60, bedXZ.y * 0.80 + bedXZ.x * 0.60) * 0.54
                    + drift.yx + normal.zx * 0.23 + float2(0.37, 0.19);
                float filaments = tex2D(_CausticPattern, raysA).r * 0.68 + tex2D(_CausticPattern, raysB).r * 0.47;
                float focus = smoothstep(0.13, 0.78, filaments) * (0.50 + eddies * 0.38 + wind * 0.18);
                float movingLight = pow(saturate(0.48 + ripple * 0.165 + cross * 0.25 + chop * 0.105), 6.0);
                float caustic = (focus * 0.48 + movingLight * 0.62) * nearCaustics;
                float deep = smoothstep(0.20, max(0.22, _DepthBlend), opticalDepth);
                float3 scattering = lerp(_ShallowColor.rgb, _DeepColor.rgb, deep);
                scattering *= 0.72 + wind * 0.39 + eddies * 0.12;

                float opacity = 1.0 - exp(-depth * 1.62);
                float3 water;
                if (_FordOpaqueColorAvailable > 0.5)
                {
                    float3 slope = normal - float3(0.0, 1.0, 0.0);
                    float2 warp = float2(dot(slope, UNITY_MATRIX_V[0].xyz), dot(slope, UNITY_MATRIX_V[1].xyz));
                    float2 displacedUV = clamp(screenUV + warp * (_Refraction * saturate(0.12 + depth * 1.15)), 0.001, 0.999);
                    float displacedDepth = SignedDepth(displacedUV, input);
                    float insideWater = smoothstep(0.023, 0.11, displacedDepth);
                    insideWater *= 1.0 - smoothstep(0.27, 0.68, abs(displacedDepth - depth));
                    float3 bed = tex2D(_FordOpaqueColor, lerp(screenUV, displacedUV, insideWater)).rgb;
                    float3 transmission = exp(-opticalDepth * float3(2.87, 1.34, 1.21));
                    transmission *= 1.0 - 0.18 * fresnel;
                    bed *= 1.0 + caustic * float3(1.75, 1.61, 1.18);
                    water = bed * transmission + scattering * (1.0 - transmission);
                    opacity = 1.0;
                }
                else
                {
                    water = scattering + caustic * float3(0.24, 0.24, 0.08);
                }

                water += reflection;
                water = lerp(water, _FoamColor.rgb, saturate(foam * 1.33));
                opacity = max(opacity, saturate(foam));
                opacity *= max(smoothstep(0.001, 0.040, depth), saturate(foam * 0.54));
                return half4(water, opacity);
            }
            ENDCG
        }
    }

    FallBack Off
}
