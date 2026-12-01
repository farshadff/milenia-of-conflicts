Shader "AgeOfConflicts/FordFootsteps"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+40" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 state : TEXCOORD1;
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 state : TEXCOORD1;
            };

            Interpolators vert(Vertex input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv * 2.0 - 1.0;
                output.state = input.state;
                return output;
            }

            half4 frag(Interpolators input) : SV_Target
            {
                float2 uv = input.uv;
                float r = length(uv);
                if (input.state.x > 0.5)
                {
                    float disturbance = cos(uv.x * 17.0 + uv.y * 11.6 + input.state.y) * 0.035;
                    float outer = 1.0 - smoothstep(0.008, 0.080, abs(r - 0.79 + disturbance));
                    float inner = 1.0 - smoothstep(0.007, 0.087, abs(r - 0.51 - disturbance * 1.4));
                    float breaks = 0.52 + 0.48 * saturate(0.5 + 0.5 * cos(uv.x * -15.0 + uv.y * 16.3 + input.state.y));
                    return half4(input.color.rgb, input.color.a * (outer + inner * 0.46) * breaks);
                }
                float softness = saturate(1.0 - r * r);
                float mottle = 0.68 + 0.32 * sin((uv.x + uv.y) * 9.0 + input.state.y)
                    * cos((uv.x - uv.y) * 8.3 - input.state.y);
                return half4(input.color.rgb, input.color.a * softness * softness * mottle);
            }
            ENDCG
        }
    }
    FallBack Off
}
