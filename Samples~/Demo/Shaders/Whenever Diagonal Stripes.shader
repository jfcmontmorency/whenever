// A plain (unlit) material of diagonal stripes on a background: white with black stripes by default. Both
// colours' alpha counts (set either below 1 to make that part see-through, 0 to make it disappear). The
// stripes follow the mesh's UV coordinates, so each face of a cube or a plane gets the same pattern; Stripe
// Count is how many there are along each side. Handy for marking an area (a danger zone, a work in
// progress) or as a neutral "placeholder" look.
//
// Universal Render Pipeline only.
Shader "Whenever/Diagonal Stripes"
{
    Properties
    {
        _BackgroundColor ("Background Color", Color) = (1, 1, 1, 1)
        _StripeColor ("Stripe Color", Color) = (0, 0, 0, 1)
        _StripeCount ("Stripe Count (per side)", Range(1, 64)) = 8
        _StripeThickness ("Stripe Thickness", Range(0, 1)) = 0.5
        [ToggleUI] _Mirror ("Mirror Direction", Float) = 0
        // Off lets what's behind show through a see-through part without the object hiding it; On keeps the
        // object in the depth buffer like an opaque one (right while both colours are solid).
        [Enum(Off, 0, On, 1)] _ZWrite ("Depth Write", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BackgroundColor;
            half4 _StripeColor;
            float _StripeCount;
            half _StripeThickness;
            float _Mirror;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            // Premultiplied alpha, see the end of Fragment.
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // u + v is constant along a 45 degree diagonal; scaled by the count, it grows by 1 per stripe.
                // Mirror flips the direction (u - v).
                float along = (_Mirror > 0.5 ? input.uv.x - input.uv.y : input.uv.x + input.uv.y) * _StripeCount;

                // Distance from the middle of the stripe (0 there, 0.5 halfway to the next one). The stripe is
                // centred in its period so that frac()'s jump from 1 to 0 falls in the background, and the edges
                // are softened over one pixel (fwidth of the continuous value) so they don't shimmer.
                float fromCentre = abs(frac(along) - 0.5);
                float edge = fwidth(along) * 0.5 + 0.0001;
                half stripe = smoothstep(_StripeThickness * 0.5 + edge, _StripeThickness * 0.5 - edge, fromCentre);

                // Mixed premultiplied (colour already multiplied by its alpha): on a stripe's soft edge, mixing plain
                // colours would give a half-way grey that is still fairly see-through, which shows as a light line
                // around black stripes on a see-through background.
                half4 background = half4(_BackgroundColor.rgb * _BackgroundColor.a, _BackgroundColor.a);
                half4 stripeColor = half4(_StripeColor.rgb * _StripeColor.a, _StripeColor.a);
                return lerp(background, stripeColor, stripe);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
