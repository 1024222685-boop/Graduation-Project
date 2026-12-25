Shader "Silence/Sky"
{
    Properties
    {
        _MainTex ("Gradient", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Top ("Top Color", Color) = (0.1,0.14,0.2,1)
        _Bottom ("Bottom Color", Color) = (0.02,0.03,0.05,1)
        _SkyBlend ("Sky Blend", Range(0,1)) = 0.65
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        ZWrite Off
        Cull Front
        Lighting Off
        Fog { Mode Off }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wdir : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _Color;
            fixed4 _Top;
            fixed4 _Bottom;
            float _SkyBlend;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.wdir = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float h = saturate(i.uv.y);
                fixed4 grad = lerp(_Bottom, _Top, pow(h, 0.9));
                fixed4 tex = tex2D(_MainTex, i.uv);
                return lerp(grad, tex, _SkyBlend) * _Color;
            }
            ENDCG
        }
    }
}
