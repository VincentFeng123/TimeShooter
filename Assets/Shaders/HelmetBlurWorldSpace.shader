Shader "UI/HelmetBlurWorldSpace"
{
    Properties
    {
        _MainTex ("Helmet Texture", 2D) = "white" {}
        _BlurredBgTex ("Blurred Background", 2D) = "black" {}
        _TintStrength ("Tint Strength", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _BlurredBgTex;
            float _TintStrength;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.screenPos = ComputeScreenPos(o.vertex);
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 helmetColor = tex2D(_MainTex, i.uv) * i.color;

                if (helmetColor.a < 0.01)
                {
                    discard;
                }

                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                half4 blurredBg = tex2D(_BlurredBgTex, screenUV);

                half4 result;
                result.rgb = lerp(blurredBg.rgb, helmetColor.rgb, _TintStrength * helmetColor.a);
                result.a = helmetColor.a;

                return result;
            }
            ENDCG
        }
    }

    FallBack "UI/Default"
}
