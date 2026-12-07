Shader "Aeterna/Lightning Stroke"
{
    Properties
    {
        _BaseMap ("Lightning Sheet", 2D) = "white" {}
        _StrokePixels ("Stroke Thickness (Pixels)", Range(0, 5)) = 1.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _StrokePixels;
                float4 _BaseMap_TexelSize;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float Jitter(float x, float seed)
            {
                float n = floor(x);
                float2 h = frac(sin((n + float2(0,1)) * 127.1 + seed) * 4375.54);
                return lerp(h.x, h.y, frac(x)) * 2 - 1;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float age = saturate(i.uv.z);
                if (i.color.a < 0.7)
                {
                    float r = length(i.uv.xy - 0.5);
                    float pulse = 1 - smoothstep(0.12, 1, age);
                    half3 glow = i.color.rgb * exp2(-32 * r*r);
                    return half4((glow + exp2(-320 * r*r)) * pulse * (1-smoothstep(0.4,0.5,r)), 1);
                }
                float x = saturate(i.uv.x);
                float seed = floor(age * 3) + 1;
                float bend = (0.18 * Jitter(x * 9,seed) + 0.075 * Jitter(x * 29,seed + 7))
                           * saturate(12 * min(x,1-x));
                float offset = i.uv.y - (0.5 + bend);
                float dist = abs(offset) / max(fwidth(offset), 0.0001);
                float width = max(_StrokePixels, 0.65);
                float core = 1 - smoothstep(width * 0.45, width + 0.7, dist);
                float glowDistance = dist / (width * 2.1);
                float halo = exp2(-glowDistance * glowDistance);
                halo *= smoothstep(0, 0.12, min(i.uv.y, 1 - i.uv.y));
                float head = saturate(age / 0.07);
                float reveal = 1 - smoothstep(head, head + 0.04, x);
                float fade = 1 - smoothstep(0.38, 1, age);
                half3 blue = i.color.rgb;
                half3 light = lerp(blue, half3(1,1,1), 0.75) * core + blue * halo;
                return half4(light * reveal * fade * i.color.a, 1);
            }
            ENDHLSL
        }
    }
}
