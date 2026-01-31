Shader "UI/HelmetOverlay"
{
    Properties
    {
        _MaskTex ("Mask (Helmet)", 2D) = "white" {}
        _OverlayColor ("Overlay Color", Color) = (0, 0, 0, 0.94)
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

            sampler2D _MaskTex;
            float4 _OverlayColor;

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

                // Show overlay color where mask is opaque
                half4 color = _OverlayColor;
                color.a *= mask.a;

                return color;
            }
            ENDCG
        }
    }
}
