using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace TimeShooter
{
    public class HelmetBlurEffect : MonoBehaviour
    {
        [Header("Blur Settings")]
        [Range(1, 16)] public int iterations = 4;
        [Range(1, 4)] public int downsample = 2;
        [Range(0.5f, 10.0f)] public float blurRadius = 1.2f;
        [Range(0f, 5f)] public float blurStrength = 1f;

        [Header("Mask Settings")]
        [Range(0f, 1f)] public float alphaCutoff = 0.001f;
        [Range(0f, 1f)] public float showSpriteColor = 0f;
        public Color tint = Color.white;

        [Header("Pass Timing")]
        public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingTransparents;

        private Material _kawaseMat;
        private Material _maskMat;
        private MaskedBlurFeature _featureInstance;
        private Image _helmetImage;

        void OnEnable()
        {
            _helmetImage = GetComponent<Image>();
            if (_helmetImage == null || _helmetImage.sprite == null)
            {
                Debug.LogError("HelmetBlurEffect requires an Image with a sprite");
                return;
            }

            EnsureRuntimeMaterials();

            _featureInstance = ScriptableObject.CreateInstance<MaskedBlurFeature>();
            _featureInstance.name = "HelmetBlurFeature";
            _featureInstance.settings = new MaskedBlurFeature.Settings
            {
                passEvent = passEvent,
                iterations = iterations,
                downsample = downsample,
                blurRadius = blurRadius,
                kawaseBlurMaterial = _kawaseMat
            };

            RenderPipelineManager.beginCameraRendering += BeginCameraRendering;

            _helmetImage.material = _maskMat;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCameraRendering;

            if (_featureInstance) Destroy(_featureInstance);
            if (_kawaseMat) Destroy(_kawaseMat);
            if (_maskMat) Destroy(_maskMat);

            if (_helmetImage) _helmetImage.material = null;
        }

        void Update()
        {
            if (_featureInstance != null)
            {
                _featureInstance.settings.iterations = iterations;
                _featureInstance.settings.downsample = downsample;
                _featureInstance.settings.blurRadius = blurRadius;
                _featureInstance.settings.passEvent = passEvent;
            }

            if (_maskMat != null)
            {
                _maskMat.SetFloat("_BlurStrength", blurStrength);
                _maskMat.SetFloat("_AlphaCutoff", alphaCutoff);
                _maskMat.SetFloat("_ShowSpriteColor", showSpriteColor);
                _maskMat.SetColor("_Tint", tint);
            }
        }

        void BeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            if (cam.cameraType != CameraType.Game) return;

            var urpData = cam.GetUniversalAdditionalCameraData();
            if (urpData == null) return;

            var renderer = urpData.scriptableRenderer;
            if (renderer == null) return;

            _featureInstance.Enqueue(renderer, cam);
        }

        void EnsureRuntimeMaterials()
        {
            var kawaseShader = CreateShader("Hidden/HelmetKawaseBlur", KawaseShaderSource);
            var maskShader = CreateShader("UI/HelmetMaskedBlur", MaskShaderSource);

            _kawaseMat = new Material(kawaseShader);
            _maskMat = new Material(maskShader);

            _maskMat.SetFloat("_BlurStrength", blurStrength);
            _maskMat.SetFloat("_AlphaCutoff", alphaCutoff);
            _maskMat.SetFloat("_ShowSpriteColor", showSpriteColor);
            _maskMat.SetColor("_Tint", tint);
        }

        static Shader CreateShader(string name, string source)
        {
#if UNITY_EDITOR
            var shader = UnityEditor.ShaderUtil.CreateShaderAsset(source, false);
            shader.name = name;
            return shader;
#else
            var shader = Shader.Find(name);
            if (shader == null)
                Debug.LogError($"Shader '{name}' not found. Include it as an asset for builds.");
            return shader;
#endif
        }

        // ---------------- Renderer Feature ----------------
        class MaskedBlurFeature : ScriptableObject
        {
            [System.Serializable]
            public class Settings
            {
                public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingTransparents;
                public int iterations = 4;
                public int downsample = 2;
                public float blurRadius = 1.2f;
                public Material kawaseBlurMaterial;
            }

            public Settings settings = new Settings();
            BlurPass _pass;

            public void Enqueue(ScriptableRenderer renderer, Camera cam)
            {
                if (settings.kawaseBlurMaterial == null) return;

                if (_pass == null) _pass = new BlurPass();
                _pass.renderPassEvent = settings.passEvent;
                _pass.Setup(settings, cam);
                renderer.EnqueuePass(_pass);
            }

            class BlurPass : ScriptableRenderPass
            {
                Settings s;
                Camera cam;

                static readonly int _BlurRadius = Shader.PropertyToID("_BlurRadius");
                static readonly int _BlurTex = Shader.PropertyToID("_BlurTex");

                public void Setup(Settings settings, Camera camera)
                {
                    s = settings;
                    cam = camera;
                }

                // Render Graph implementation for Unity 6+
                class PassData
                {
                    public TextureHandle source;
                    public TextureHandle ping;
                    public TextureHandle pong;
                    public Material blurMaterial;
                    public int iterations;
                    public float blurRadius;
                }

                public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
                {
                    if (s == null || s.kawaseBlurMaterial == null) return;

                    var resourceData = frameData.Get<UniversalResourceData>();
                    var cameraData = frameData.Get<UniversalCameraData>();

                    int w = Mathf.Max(1, cameraData.cameraTargetDescriptor.width / Mathf.Max(1, s.downsample));
                    int h = Mathf.Max(1, cameraData.cameraTargetDescriptor.height / Mathf.Max(1, s.downsample));

                    var desc = new TextureDesc(w, h)
                    {
                        colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
                        clearBuffer = false,
                        name = "_HelmetBlurTemp"
                    };

                    TextureHandle ping = renderGraph.CreateTexture(desc);
                    desc.name = "_HelmetBlurTemp2";
                    TextureHandle pong = renderGraph.CreateTexture(desc);

                    // Initial blit from camera to ping
                    using (var builder = renderGraph.AddRasterRenderPass<PassData>("Helmet Blur Copy", out var passData))
                    {
                        passData.source = resourceData.activeColorTexture;
                        passData.ping = ping;
                        passData.blurMaterial = s.kawaseBlurMaterial;

                        builder.UseTexture(passData.source);
                        builder.SetRenderAttachment(passData.ping, 0);

                        builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                        {
                            Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), 0, false);
                        });
                    }

                    // Blur iterations
                    TextureHandle current = ping;
                    TextureHandle other = pong;

                    for (int i = 0; i < Mathf.Max(1, s.iterations); i++)
                    {
                        using (var builder = renderGraph.AddRasterRenderPass<PassData>($"Helmet Blur Iter {i}", out var passData))
                        {
                            passData.ping = current;
                            passData.pong = other;
                            passData.blurMaterial = s.kawaseBlurMaterial;
                            passData.blurRadius = s.blurRadius + i * 0.5f;

                            builder.UseTexture(passData.ping);
                            builder.SetRenderAttachment(passData.pong, 0);

                            builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                            {
                                data.blurMaterial.SetFloat(_BlurRadius, data.blurRadius);
                                Blitter.BlitTexture(ctx.cmd, data.ping, new Vector4(1, 1, 0, 0), data.blurMaterial, 0);
                            });
                        }

                        // Swap
                        var temp = current;
                        current = other;
                        other = temp;
                    }

                    // Set global texture using unsafe pass (allows global state modification)
                    using (var builder = renderGraph.AddUnsafePass<PassData>("Set Blur Global", out var passData))
                    {
                        passData.ping = current;

                        builder.UseTexture(passData.ping, AccessFlags.Read);
                        builder.AllowPassCulling(false);
                        builder.AllowGlobalStateModification(true);

                        builder.SetRenderFunc((PassData data, UnsafeGraphContext ctx) =>
                        {
                            var cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
                            cmd.SetGlobalTexture(_BlurTex, data.ping);
                        });
                    }
                }
            }
        }

        // ---------------- Shader Sources ----------------
        const string KawaseShaderSource = @"
Shader ""Hidden/HelmetKawaseBlur""
{
    SubShader
    {
        Tags { ""RenderPipeline""=""UniversalPipeline"" }
        Pass
        {
            Name ""KawaseBlur""
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""
            #include ""Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl""

            float _BlurRadius;

            half4 frag(Varyings i) : SV_Target
            {
                float2 texel = _BlitTexture_TexelSize.xy;
                float r = _BlurRadius;
                half4 c = 0;
                c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, i.texcoord + texel * float2( r,  r));
                c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, i.texcoord + texel * float2(-r,  r));
                c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, i.texcoord + texel * float2( r, -r));
                c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, i.texcoord + texel * float2(-r, -r));
                return c * 0.25;
            }
            ENDHLSL
        }
    }
}";

        const string MaskShaderSource = @"
Shader ""UI/HelmetMaskedBlur""
{
    Properties
    {
        [PerRendererData] _MainTex(""Sprite Texture"", 2D) = ""white"" {}
        _Tint(""Tint"", Color) = (1,1,1,1)
        _BlurStrength(""Blur Strength"", Range(0,1)) = 1
        _AlphaCutoff(""Alpha Cutoff"", Range(0,1)) = 0.001
        _ShowSpriteColor(""Show Sprite Color"", Range(0,1)) = 0

        _StencilComp(""Stencil Comparison"", Float) = 8
        _Stencil(""Stencil ID"", Float) = 0
        _StencilOp(""Stencil Operation"", Float) = 0
        _StencilWriteMask(""Stencil Write Mask"", Float) = 255
        _StencilReadMask(""Stencil Read Mask"", Float) = 255
        _ColorMask(""Color Mask"", Float) = 15
    }

    SubShader
    {
        Tags { ""RenderPipeline""=""UniversalPipeline"" ""Queue""=""Transparent"" ""RenderType""=""Transparent"" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BlurTex);
            SAMPLER(sampler_BlurTex);

            float4 _MainTex_ST;
            float4 _Tint;
            float _BlurStrength;
            float _AlphaCutoff;
            float _ShowSpriteColor;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.screenPos = ComputeScreenPos(o.positionHCS);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint * i.color;

                // Discard transparent pixels (the hole)
                clip(mask.a - _AlphaCutoff);

                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                half4 blurred;

                // For strength > 1, apply extra blur sampling
                float extraBlur = max(0, _BlurStrength - 1.0);
                if (extraBlur > 0.01)
                {
                    float2 texel = float2(1.0 / _ScreenParams.x, 1.0 / _ScreenParams.y) * extraBlur * 3.0;
                    blurred = SAMPLE_TEXTURE2D(_BlurTex, sampler_BlurTex, screenUV);
                    blurred += SAMPLE_TEXTURE2D(_BlurTex, sampler_BlurTex, screenUV + texel * float2(1, 1));
                    blurred += SAMPLE_TEXTURE2D(_BlurTex, sampler_BlurTex, screenUV + texel * float2(-1, 1));
                    blurred += SAMPLE_TEXTURE2D(_BlurTex, sampler_BlurTex, screenUV + texel * float2(1, -1));
                    blurred += SAMPLE_TEXTURE2D(_BlurTex, sampler_BlurTex, screenUV + texel * float2(-1, -1));
                    blurred *= 0.2;
                }
                else
                {
                    blurred = SAMPLE_TEXTURE2D(_BlurTex, sampler_BlurTex, screenUV);
                }

                // Blend between sprite color and blur (strength 0-1 controls blend)
                half4 outCol = lerp(mask, blurred, saturate(_BlurStrength));
                outCol.a = mask.a;

                return outCol;
            }
            ENDHLSL
        }
    }
}";
    }
}
