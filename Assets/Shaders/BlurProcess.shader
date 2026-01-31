Shader "Hidden/BlurProcess"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BlurDirection ("Blur Direction", Vector) = (1, 0, 0, 0)
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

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
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _BlurDirection;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 dir = _BlurDirection.xy;

                half4 color = half4(0, 0, 0, 0);

                // 9-tap Gaussian blur
                color += tex2D(_MainTex, i.uv - dir * 4.0) * 0.05;
                color += tex2D(_MainTex, i.uv - dir * 3.0) * 0.09;
                color += tex2D(_MainTex, i.uv - dir * 2.0) * 0.12;
                color += tex2D(_MainTex, i.uv - dir * 1.0) * 0.15;
                color += tex2D(_MainTex, i.uv) * 0.18;
                color += tex2D(_MainTex, i.uv + dir * 1.0) * 0.15;
                color += tex2D(_MainTex, i.uv + dir * 2.0) * 0.12;
                color += tex2D(_MainTex, i.uv + dir * 3.0) * 0.09;
                color += tex2D(_MainTex, i.uv + dir * 4.0) * 0.05;

                return color;
            }
            ENDCG
        }
    }
}
