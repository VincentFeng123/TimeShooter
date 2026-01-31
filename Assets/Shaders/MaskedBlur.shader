Shader "UI/MaskedBlur"
{
    Properties
    {
        _MainTex ("Blurred Texture", 2D) = "white" {}
        _MaskTex ("Mask (Helmet)", 2D) = "white" {}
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
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 mask = tex2D(_MaskTex, i.uv);

                // Dark overlay where mask is opaque (helmet frame)
                // rgba(0, 0, 0, 240) = (0, 0, 0, 0.94)
                half4 color = half4(0, 0, 0, 0.94);
                color.a *= mask.a;

                return color;
            }
            ENDCG
        }
    }
}
