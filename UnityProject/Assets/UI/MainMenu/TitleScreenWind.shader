Shader "The Five Trials/UI/Title Screen Wind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Title artwork", 2D) = "white" {}
        _CloudMotion ("Cloud movement", Range(0, 1)) = 1
        _HairMotion ("Hair movement", Range(0, 1)) = 1
        _BannerMotion ("Banner movement", Range(0, 1)) = 1

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;
            float _CloudMotion, _HairMotion, _BannerMotion;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 mask : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                output.color = input.color;

                // Title Artwork is a child of a RectMask2D.
                float2 pixelSize = output.position.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 rect = clamp(_ClipRect, -2e10, 2e10);
                float2 softness = float2(_UIMaskSoftnessX, _UIMaskSoftnessY);
                output.mask = float4(input.vertex.xy * 2 - rect.xy - rect.zw,
                                     0.25 / (0.25 * softness + abs(pixelSize)));
                return output;
            }

            float Ellipse(float2 artPosition, float2 center, float2 radii, float flatRadius)
            {
                float2 distanceFromCenter = (artPosition - center) / radii;
                return 1 - smoothstep(flatRadius, 1, dot(distanceFromCenter, distanceFromCenter));
            }

            float BannerTip(float2 artPosition, float left, float right, float top, float bottom)
            {
                float across = smoothstep(left, left + 9, artPosition.x)
                             * (1 - smoothstep(right - 9, right, artPosition.x));
                float down = smoothstep(top, bottom - 18, artPosition.y)
                           * (1 - smoothstep(bottom - 5, bottom, artPosition.y));
                return across * down;
            }

            float2 WindOffset(float2 uv, float time)
            {
                // Coordinates match a 1000-pixel-wide reference of TitleScreen.png, from the top left.
                const float2 referenceSize = float2(1000, 547.5);
                float2 artPosition = float2(uv.x, 1 - uv.y) * referenceSize;

                // Keep the displacement away from the moon's rim and the foreground silhouettes.
                float skyCloud = Ellipse(artPosition, float2(664, 69), float2(79, 24), 0.33);
                float moonCloud = Ellipse(artPosition, float2(849, 107), float2(45, 19), 0.26);
                float cloud = skyCloud * 10 * sin(time * 0.23)
                            + moonCloud * 7 * sin(time * 0.29 + 0.65);

                float leftTip = BannerTip(artPosition, 434, 506, 84, 173);
                float rightTip = BannerTip(artPosition, 933, 978, 61, 116);
                float leftSway = sin(time * 1.45 - artPosition.y * 0.027);
                float rightSway = sin(time * 1.6 - artPosition.y * 0.038 + 1.9);
                float2 banner = leftTip * float2(3.1 * leftSway, 1.0 * sin(time * 1.45 - 3.6))
                              + rightTip * float2(2.3 * rightSway, 0.8 * sin(time * 1.6 + 0.6));

                // Move the loose curls and spikes, tapering the motion toward the roots.
                float curls = max(Ellipse(artPosition, float2(492, 243), float2(20, 17), 0.28),
                                  Ellipse(artPosition, float2(668, 240), float2(20, 23), 0.23));
                float spikes = max(Ellipse(artPosition, float2(706, 118), float2(30, 16), 0.21),
                                   Ellipse(artPosition, float2(730, 99), float2(19, 13), 0.20));
                float curlGust = smoothstep(0.1, 0.95, sin(time * 1.63 - 0.8));
                float spikeGust = smoothstep(0.15, 0.97, sin(time * 1.51 - 1.4));
                float2 hair = curls * curlGust * float2(1.5, -2.2)
                            + spikes * spikeGust * float2(1.8, -1.7);

                float2 offset = float2(cloud * _CloudMotion, 0) + banner * _BannerMotion + hair * _HairMotion;
                // Sample whole source texels to retain the artwork's stepped edges.
                return round(offset * float2(1, -1) / referenceSize * _MainTex_TexelSize.zw)
                     * _MainTex_TexelSize.xy;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 color = tex2D(_MainTex, input.uv - WindOffset(input.uv, _Time.y)) * input.color;
                #ifdef UNITY_UI_CLIP_RECT
                    half2 mask = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
                    color.a *= mask.x * mask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(color.a - 0.001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
