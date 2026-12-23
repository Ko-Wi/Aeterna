Shader "Aeterna/EclipseSun"
{
    Properties
    {
        _DiskColor ("Disk Color", Color) = (.018,.005,.033,1)
        [HDR] _RimColor ("Rim Color", Color) = (1,.97,.48,1)
        [HDR] _FireColor ("Corona Color", Color) = (.82,.49,.035,1)
        [HDR] _GlowColor ("Glow Color", Color) = (.87,.23,.012,1)
        _Radius ("Disk Radius", Range(.25,.65)) = .49
        _RimWidth ("Rim Width", Range(.005,.09)) = .03
        _Length ("Corona Length", Range(0,1.6)) = 1
        _Speed ("Corona Speed", Range(0,4)) = 1
        _Glow ("Glow Intensity", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _DiskColor, _RimColor, _FireColor, _GlowColor;
            float _Radius, _RimWidth, _Length, _Speed, _Glow;
            struct Varying { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying vert(appdata_base v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                // 검은 원판 주위의 금빛 고리와 길이가 다른 코로나
                float r = length(i.uv);
                float a = atan2(i.uv.y,i.uv.x);
                float t = _Time.y * _Speed;
                float d = r - _Radius;
                float flame = sin(a * 13 + t * 2 + d * 8) * .46
                            + sin(a * 23 - t * 3 - d * 13) * .32
                            + sin(a * 7 + t) * .22;
                float fire = max(.025, .109 + flame * .22) * _Length;
                float plume = 1 - smoothstep(0, max(.001,fire), max(0,d));
                float rim = 1 - smoothstep(_RimWidth*.3,_RimWidth,abs(d));
                float glow = exp(-abs(d) * 12) * _Glow;
                float3 col = _DiskColor.rgb + _GlowColor.rgb * glow;
                col += _FireColor.rgb * plume * smoothstep(-.03,.005,d);
                col += _RimColor.rgb * rim;
                float opacity = d < 0 ? 1 : saturate(glow + plume + rim) * (1 - smoothstep(.94,1,r));
                return half4(col, opacity);
            }
            ENDCG
        }
    }
}
