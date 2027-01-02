// 开始菜单圆形选项按钮的边缘淡出。
// 只改片元 alpha：选项移到左侧时，外（左）半侧从中心到外缘逐渐透明；移到右侧时右半侧同理。
// 用半透明渐隐而不是 Mask 裁切，所以能保留“逐渐消失”的过渡，也不会盖到后面的背景。
Shader "TimelineJam/UI/OptionEdgeFade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        // 人工调这个：从外侧边缘往里算，占按钮宽度的比例；0.5 = 外半侧（默认），越小渐隐区越窄。
        _FadeWidth ("Fade Width (outer fraction, 0.5 = outer half)", Range(0.01, 1)) = 0.5
        [HideInInspector] _FadeSide ("Fade Side (-1 left, 1 right)", Range(-1, 1)) = 0
        [HideInInspector] _FadeStrength ("Fade Strength", Range(0, 1)) = 0
        // 当前 sprite 在图集里的 UV 范围（minX, minY, maxX, maxY），由 StartMenuOptionView 按选项图标写入。
        // 用 sprite UV 而不是顶点坐标算横向进度，避免 UGUI 批处理坐标空间不同导致整枚按钮被淡没。
        [HideInInspector] _UVRect ("Sprite UV Rect (minX, minY, maxX, maxY)", Vector) = (0, 0, 1, 1)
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
            "CanUseSpriteAtlas"="True"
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
            Name "OptionEdgeFade"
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
            float4 _UVRect;
            float _FadeWidth;
            float _FadeSide;
            float _FadeStrength;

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

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                // 0..1 是图标内从左到右的位置；外侧 _FadeWidth 那一段平滑地变成透明。
                float nx = saturate((IN.texcoord.x - _UVRect.x) / max(_UVRect.z - _UVRect.x, 0.0001));
                float fadeWidth = clamp(_FadeWidth, 0.001, 1.0);
                float leftFade = smoothstep(0.0, fadeWidth, nx);
                float rightFade = 1.0 - smoothstep(1.0 - fadeWidth, 1.0, nx);
                float edgeFade = lerp(leftFade, rightFade, saturate(_FadeSide));
                color.a *= lerp(1.0, edgeFade, saturate(_FadeStrength));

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
