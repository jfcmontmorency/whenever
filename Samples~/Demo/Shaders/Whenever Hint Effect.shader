// A highlight made for Whenever's Hint Material (Add On Top) and Material Action (Add): put on top of an
// object's own materials, it can draw any mix of
//   - Fill: the object covered with a colour (alpha = strength, 1 = solid),
//   - Rim Glow: a glow on the edges facing away from the camera (Fresnel),
//   - Outline: a line around the silhouette (the mesh pushed out along its normals, kept outside the
//     object with the stencil buffer),
//   - Pulse: all of the above breathing over time.
// Set an effect's colour alpha (or the Outline Width) to 0 to turn it off.
//
// Universal Render Pipeline only. The outline follows the mesh's normals, so on hard-edged meshes (a cube,
// a crate) it can show gaps at the corners - smooth meshes give a clean line.
Shader "Whenever/Hint Effect"
{
    Properties
    {
        [Header(Fill)]
        _FillColor ("Fill Color (alpha = strength)", Color) = (1, 0.78, 0.2, 0.25)

        [Header(Rim Glow)]
        [HDR] _RimColor ("Rim Color (alpha = strength)", Color) = (1, 0.78, 0.2, 1)
        _RimPower ("Rim Sharpness", Range(0.5, 8)) = 3

        [Header(Outline)]
        _OutlineColor ("Outline Color", Color) = (1, 0.78, 0.2, 1)
        _OutlineWidth ("Outline Width (metres)", Range(0, 0.1)) = 0.02

        [Header(Pulse)]
        _PulseSpeed ("Pulses Per Second (0 = off)", Range(0, 5)) = 1
        _PulseMin ("Pulse Minimum", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _FillColor;
            half4 _RimColor;
            half _RimPower;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _PulseSpeed;
            half _PulseMin;
        CBUFFER_END

        // 1 when Pulse is off; otherwise a smooth wave between Pulse Minimum and 1.
        half Pulse()
        {
            if (_PulseSpeed <= 0) return 1;

            half wave = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed * TWO_PI);
            return lerp(_PulseMin, 1, wave);
        }
        ENDHLSL

        // Drawn first, over the object's own surface: Fill blended on top, Rim Glow added to it. Also marks
        // every pixel where the object is visible in the stencil buffer (bit 8, one of the bits URP leaves to
        // users), for the Outline pass. URP draws SRPDefaultUnlit passes before UniversalForward ones.
        Pass
        {
            Name "Fill"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            // NotEqual: a pixel already marked (by an earlier layer of this same bumpy mesh) is skipped, so
            // the Fill is blended in once per pixel and stays even when it's see-through.
            Stencil
            {
                Ref 8
                ReadMask 8
                WriteMask 8
                Comp NotEqual
                Pass Replace
            }

            Cull Back
            ZWrite Off
            ZTest LEqual
            // Premultiplied alpha: the Fill covers what's underneath by its alpha, while the Rim Glow (which
            // adds no alpha) is purely added light.
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex FillVertex
            #pragma fragment FillFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings FillVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 FillFragment(Varyings input) : SV_Target
            {
                half pulse = Pulse();

                float3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1 - saturate(dot(normalWS, viewDirWS)), _RimPower);

                half fillAlpha = _FillColor.a * pulse;
                half3 color = _FillColor.rgb * fillAlpha + _RimColor.rgb * (_RimColor.a * rim * pulse);

                return half4(color, fillAlpha);
            }
            ENDHLSL
        }
        // Drawn second: the mesh pushed out along its normals, back faces only. The stencil mark left by the
        // Fill pass hides it wherever the object itself is visible, so only the line around the silhouette
        // shows - without it, a bumpy mesh (a rock) gets bits of outline poking through its own surface.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }

            // Skips pixels already marked - by the object itself, or by a layer of the outline already drawn
            // there - then marks them: the outline is drawn once per pixel, so it stays even when it's
            // see-through (alpha below 1, or Pulse) instead of getting patchy where its layers overlap.
            Stencil
            {
                Ref 8
                ReadMask 8
                WriteMask 8
                Comp NotEqual
                Pass Replace
            }

            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex OutlineVertex
            #pragma fragment OutlineFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings OutlineVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                // Pushed out in world space, so the width stays in metres whatever the object's scale.
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                positionWS += normalWS * _OutlineWidth;

                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 OutlineFragment(Varyings input) : SV_Target
            {
                clip(_OutlineWidth - 0.00001);
                return half4(_OutlineColor.rgb, _OutlineColor.a * Pulse());
            }
            ENDHLSL
        }
    }

    FallBack Off
}
