Shader "Silence/FilmGrade"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _Vignette ("Vignette", Range(0, 1)) = 0.35
        _Grain ("Grain", Range(0, 0.2)) = 0.045
        _Sat ("Saturation", Range(0, 1.5)) = 0.88
        _Contrast ("Contrast", Range(0.5, 2)) = 1.08
        _Lift ("Lift", Range(0, 0.2)) = 0.012
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Vignette;
            float _Grain;
            float _Sat;
            float _Contrast;
            float _Lift;
            float _Seed;

            float hash21(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 d = uv - 0.5;
                fixed3 col = tex2D(_MainTex, uv).rgb;

                // 边缘轻微色散，模拟老镜头
                float ca = dot(d, d) * 0.0016;
                col.r = tex2D(_MainTex, uv + d * ca).r;
                col.b = tex2D(_MainTex, uv - d * ca).b;

                // 去饱和
                float lum = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(float3(lum, lum, lum), col, _Sat);

                // 抬黑 + 对比
                col = col * (1.0 - _Lift) + _Lift;
                col = saturate((col - 0.5) * _Contrast + 0.5);

                // 暗部偏青、高光偏暖
                col += float3(-0.010, 0.0, 0.016) * (1.0 - lum);
                col += float3(0.018, 0.008, -0.010) * lum;

                // 暗角
                col *= saturate(1.0 - dot(d, d) * (1.7 * _Vignette));

                // 颗粒：只在中间调与亮部出现，暗部保持干净
                float n = hash21(uv * _MainTex_TexelSize.zw + frac(_Seed) * 137.0) - 0.5;
                col += n * _Grain * saturate(0.15 + lum * 1.6);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
