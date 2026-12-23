Shader "Aeterna/Magic Potion Sparkle"
{
    Properties
    {
        _MainTex ("Sparkle", 2D) = "white" {}
        _OutlineWidth ("Outline Width (Screen Pixels)", Range(0, 2)) = 0.85
        _OutlineOpacity ("Black Outline Opacity", Range(0, 1)) = 0.72
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _OutlineWidth;
            half _OutlineOpacity;

            struct ParticleVertex
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Interpolators vert(ParticleVertex input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Interpolators input) : SV_Target
            {
                float2 uv = input.uv;
                float2 dx = ddx(uv) * _OutlineWidth;
                float2 dy = ddy(uv) * _OutlineWidth;
                half4 star = tex2D(_MainTex, uv);
                half outer = max(tex2D(_MainTex, uv + dx).a, tex2D(_MainTex, uv - dx).a);
                outer = max(outer, max(tex2D(_MainTex, uv + dy).a, tex2D(_MainTex, uv - dy).a));
                half rim = saturate(outer - star.a) * _OutlineOpacity;
                half alpha = (star.a + rim) * input.color.a;
                return half4(star.rgb * input.color.rgb * star.a * input.color.a, alpha);
            }
            ENDCG
        }
    }
}
