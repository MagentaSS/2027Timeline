// 只用于关卡 HUD 最底层固定背景的 UGUI 模糊材质。
// 基于 UI/Default 的位置/裁剪/混合流程，在单 pass 内做一次 21 抽样高斯模糊；
// 不依赖相机、RenderTexture 或后处理，核心场景和 UI 在它上面，不受影响。
Shader "TimelineJam/UI/BackdropBlur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BlurRadius ("Blur Radius (source texels, sigma)", Range(0, 16)) = 6
        // 由 AmbientBackdropView 在绑定时写入，避免依赖 CanvasRenderer 不保证提供的 _MainTex_TexelSize。
        _TexelSize ("Texel Size (xy = 1/size)", Vector) = (0.0006802721, 0.0017094017, 1470, 585)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "BackdropBlur"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            sampler2D _MainTex;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float4 _TexelSize;
            float _BlurRadius;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 SampleClamped(float2 uv)
            {
                // 背景图不是图集，贴图边缘钳制可避免 Repeat 导入时把另一侧像素卷进来。
                return tex2D(_MainTex, clamp(uv, float2(0.0, 0.0), float2(1.0, 1.0)));
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // 1D 距离 0 / r / 2r 的高斯权重为 0.4026 / 0.2442 / 0.0545（sigma = r），
                // 展开成 2D 后共 21 个抽样；不取最外层 (2r, 2r) 四个几乎为 0 的角。
                float2 s = _TexelSize.xy * max(_BlurRadius, 0.0001);
                float2 uv = IN.texcoord;

                fixed4 sum = 0;
                sum += 0.1640 * SampleClamped(uv);
                sum += 0.0995 * SampleClamped(uv + float2( s.x, 0));
                sum += 0.0995 * SampleClamped(uv + float2(-s.x, 0));
                sum += 0.0995 * SampleClamped(uv + float2(0,  s.y));
                sum += 0.0995 * SampleClamped(uv + float2(0, -s.y));
                sum += 0.0603 * SampleClamped(uv + float2( s.x,  s.y));
                sum += 0.0603 * SampleClamped(uv + float2(-s.x,  s.y));
                sum += 0.0603 * SampleClamped(uv + float2( s.x, -s.y));
                sum += 0.0603 * SampleClamped(uv + float2(-s.x, -s.y));
                sum += 0.0222 * SampleClamped(uv + float2( 2 * s.x, 0));
                sum += 0.0222 * SampleClamped(uv + float2(-2 * s.x, 0));
                sum += 0.0222 * SampleClamped(uv + float2(0,  2 * s.y));
                sum += 0.0222 * SampleClamped(uv + float2(0, -2 * s.y));
                sum += 0.0135 * SampleClamped(uv + float2( s.x,  2 * s.y));
                sum += 0.0135 * SampleClamped(uv + float2(-s.x,  2 * s.y));
                sum += 0.0135 * SampleClamped(uv + float2( s.x, -2 * s.y));
                sum += 0.0135 * SampleClamped(uv + float2(-s.x, -2 * s.y));
                sum += 0.0135 * SampleClamped(uv + float2( 2 * s.x,  s.y));
                sum += 0.0135 * SampleClamped(uv + float2(-2 * s.x,  s.y));
                sum += 0.0135 * SampleClamped(uv + float2( 2 * s.x, -s.y));
                sum += 0.0135 * SampleClamped(uv + float2(-2 * s.x, -s.y));

                fixed4 color = (sum + _TextureSampleAdd) * IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
