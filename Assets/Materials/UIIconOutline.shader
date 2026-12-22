// An icon cut out of its soft square haze, with a hard outline and a pulsing glow that follow its shape. The art is
// drawn smaller than the graphic by _Pad on each side, to leave room for them. Expects a sprite that fills its texture.
Shader "Crookedile/UI/Icon Outline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Cut ("Alpha Kept As Icon", Range(0.05, 1)) = 0.93
        _Pad ("Room Around Icon", Range(0, 0.5)) = 0.17
        _OutlineColor ("Outline Color", Color) = (0.08, 0.06, 0.05, 1)
        _OutlineWidth ("Outline Width (part of icon)", Range(0, 0.15)) = 0.055
        _GlowColor ("Glow Color", Color) = (1, 0.85, 0.5, 0.9)
        _GlowWidth ("Glow Width (part of icon)", Range(0, 0.2)) = 0.1
        _PulseSpeed ("Glow Pulses Per Second", Float) = 0.5
        _PulseAmount ("Glow Pulse Amount", Range(0, 1)) = 0.35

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

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _Cut;
            float _Pad;
            fixed4 _OutlineColor;
            float _OutlineWidth;
            fixed4 _GlowColor;
            float _GlowWidth;
            float _PulseSpeed;
            float _PulseAmount;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            // The icon at uv: rgb is its color, a is 1 inside its shape and 0 in the haze or past the texture.
            half4 icon(float2 uv)
            {
                half4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                float2 inside = step(0, uv) * step(uv, 1);
                c.a = smoothstep(_Cut - 0.06, _Cut + 0.06, c.a) * inside.x * inside.y;
                return c;
            }

            // How much of a ring of samples at this radius lands on the icon's shape, at most 1.
            half reach(float2 uv, float radius)
            {
                half hit = 0;
                for (int i = 0; i < 16; i++)
                {
                    float s, c;
                    sincos(i * 0.3926991, s, c);
                    hit = max(hit, icon(uv + float2(c, s) * radius).a);
                }
                return hit;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = (IN.texcoord - 0.5) * (1 + 2 * _Pad) + 0.5;
                float2 dx = ddx(uv);
                float2 dy = ddy(uv);

                // The icons have no mipmaps, so average 4x4 samples across the pixel.
                half3 body = 0;
                half shape = 0;
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        half4 c = icon(uv + dx * ((x - 1.5) / 4) + dy * ((y - 1.5) / 4));
                        body += c.rgb * c.a;
                        shape += c.a;
                    }
                body /= max(shape, 0.001);
                shape /= 16;

                half ring = 0;
                for (int k = 0; k < 4; k++)
                {
                    float2 at = uv + dx * (k % 2 - 0.5) * 0.5 + dy * (k / 2 - 0.5) * 0.5;
                    ring += max(icon(at).a, max(reach(at, _OutlineWidth), reach(at, _OutlineWidth * 0.5))) / 4;
                }

                half glow = 0;
                for (int g = 1; g <= 5; g++)
                    glow = max(glow, reach(uv, _OutlineWidth + _GlowWidth * g / 5) * (1 - (g - 0.5) / 5));
                glow *= glow * (1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed * 6.2831853)));

                half outline = ring * _OutlineColor.a;
                half4 color;
                color.a = max(shape, max(outline, glow * _GlowColor.a));
                color.rgb = lerp(_GlowColor.rgb, _OutlineColor.rgb, outline);
                color.rgb = lerp(color.rgb, body, shape);
                color *= IN.color;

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
