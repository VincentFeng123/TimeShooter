Shader "UI/HelmetBlur"
{
    Properties
    {
        _MainTex ("Helmet Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Range(0, 10)) = 3
        _BlurSamples ("Blur Quality", Range(1, 4)) = 2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        GrabPass { "_GrabTexture" }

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
                float4 grabPos : TEXCOORD1;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _GrabTexture;
            float4 _GrabTexture_TexelSize;
            float _BlurSize;
            float _BlurSamples;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.grabPos = ComputeGrabScreenPos(o.vertex);
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                // Sample the helmet texture
                half4 helmetColor = tex2D(_MainTex, i.uv) * i.color;

                // If helmet alpha is 0 (the hole), don't render anything (show scene behind)
                if (helmetColor.a < 0.01)
                {
                    discard;
                }

                // Calculate grab UV
                float2 grabUV = i.grabPos.xy / i.grabPos.w;

                // Blur the background where helmet frame is visible
                half4 blurredBg = half4(0, 0, 0, 0);
                float blurPixels = _BlurSize * _BlurSamples;
                float sampleCount = 0;

                // Box blur with configurable samples
                for (float x = -blurPixels; x <= blurPixels; x += _BlurSamples)
                {
                    for (float y = -blurPixels; y <= blurPixels; y += _BlurSamples)
                    {
                        float2 offset = float2(x, y) * _GrabTexture_TexelSize.xy;
                        blurredBg += tex2D(_GrabTexture, grabUV + offset);
                        sampleCount++;
                    }
                }
                blurredBg /= sampleCount;

                // Blend blurred background with helmet color/tint
                half4 result;
                result.rgb = lerp(blurredBg.rgb, helmetColor.rgb, helmetColor.a * 0.5);
                result.a = helmetColor.a;

                return result;
            }
            ENDCG
        }
    }

    FallBack "UI/Default"
}
