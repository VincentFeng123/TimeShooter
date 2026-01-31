Shader "UI/HelmetBlurURP"
{
    Properties
    {
        [PerRendererData] _MainTex ("Helmet Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Range(0, 20)) = 5
        _TintStrength ("Tint Strength", Range(0, 1)) = 0.3

        // UI Mask support
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Pass
        {
            Name "HelmetBlur"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Cull Off
            ColorMask [_ColorMask]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _BlurSize;
                float _TintStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 helmetColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;

                if (helmetColor.a < 0.01)
                {
                    discard;
                }

                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float2 texelSize = float2(1.0 / _ScreenParams.x, 1.0 / _ScreenParams.y) * _BlurSize;

                // Simple 9-tap box blur - unrolled for compatibility
                half3 blur = half3(0, 0, 0);

                blur += SampleSceneColor(screenUV + float2(-texelSize.x, -texelSize.y));
                blur += SampleSceneColor(screenUV + float2(0, -texelSize.y));
                blur += SampleSceneColor(screenUV + float2(texelSize.x, -texelSize.y));
                blur += SampleSceneColor(screenUV + float2(-texelSize.x, 0));
                blur += SampleSceneColor(screenUV);
                blur += SampleSceneColor(screenUV + float2(texelSize.x, 0));
                blur += SampleSceneColor(screenUV + float2(-texelSize.x, texelSize.y));
                blur += SampleSceneColor(screenUV + float2(0, texelSize.y));
                blur += SampleSceneColor(screenUV + float2(texelSize.x, texelSize.y));

                blur /= 9.0;

                half3 finalColor = lerp(blur, helmetColor.rgb, _TintStrength * helmetColor.a);
                return half4(finalColor, helmetColor.a);
            }
            ENDHLSL
        }
    }

    // Fallback for non-URP
    FallBack "UI/Default"
}
