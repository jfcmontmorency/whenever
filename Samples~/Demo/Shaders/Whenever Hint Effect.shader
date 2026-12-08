// A highlight made for Whenever's Hint Material (Add On Top) and Material Action (Add): put on top of an
// object's own materials, it can draw any mix of
//   - Fill: the object covered with a colour (alpha = strength, 1 = solid),
//   - Rim Glow: a glow on the edges facing away from the camera (Fresnel),
//   - Outline: a line around the silhouette (the mesh pushed out along its normals, kept outside the
//     object with the stencil buffer),
//   - Behind Objects: the parts hidden behind other objects drawn as stripes, with the Outline showing
//     through too - like a character seen through a wall,
//   - Pulse: all of the above breathing over time.
// Set an effect's colour alpha (or the Outline Width) to 0 to turn it off.
//
// Universal Render Pipeline only. The outline follows the mesh's normals. On hard-edged meshes (a cube, a
// cylinder) those split apart at the edges and leave gaps - with Smooth Outline Corners on, Whenever closes
// them when it puts the material on (Hint Material, Material Action) by giving the vertices shared
// directions (UV channel 7, through the Renderer's additional vertex streams). That needs a MeshRenderer
// whose mesh has Read/Write turned on; put on by hand, or on a Skinned Mesh Renderer, the plain normals are
// used.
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
        [ToggleUI] _SmoothOutline ("Smooth Outline Corners", Float) = 1

        [Header(Behind Objects)]
        // The values are the Outline pass's depth test: 8 = Always (seen through everything), 4 = Less Equal.
        [Enum(Off, 4, On, 8)] _ShowBehind ("Show Behind Objects", Float) = 8
        _HatchColor ("Hatch Color (alpha = strength)", Color) = (1, 0.78, 0.2, 0.6)
        _HatchSpacing ("Hatch Spacing (pixels)", Range(3, 32)) = 8
        _HatchThickness ("Hatch Thickness", Range(0.05, 0.95)) = 0.4
        _ContactTolerance ("Contact Tolerance (metres)", Range(0, 0.5)) = 0.1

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
            float _SmoothOutline;
            float _ShowBehind;
            half4 _HatchColor;
            float _HatchSpacing;
            half _HatchThickness;
            float _ContactTolerance;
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

        // Moves a point straight towards the camera by Contact Tolerance. It stays at the same place on
        // screen (it slides along the line of sight), only its depth changes - so whatever it sinks into by
        // less than that (the ground it rests on) no longer counts as being in front of it.
        float3 TowardsCamera(float3 positionWS)
        {
            return positionWS + normalize(GetCameraPositionWS() - positionWS) * _ContactTolerance;
        }

        // Show Behind Objects is stored as the Outline's depth test: 8 (Always) means on.
        bool ShowBehind()
        {
            return _ShowBehind > 6;
        }
        ENDHLSL

        // Drawn first, over the object's own surface: Fill blended on top, Rim Glow added to it. Also marks
        // every pixel where the object is visible in the stencil buffer (bit 8, one of the bits URP leaves to
        // users), for the passes after it. URP draws, for each object, its SRPDefaultUnlit pass, then
        // UniversalForward, then UniversalForwardOnly - which is what orders these three passes.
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

        // Drawn second, only where the object is hidden behind something else (depth test Greater): diagonal
        // stripes, fixed on screen. Those pixels get the stencil mark too - including the gaps between the
        // stripes, which are drawn fully transparent rather than skipped - so the Outline stays around the
        // whole silhouette instead of filling the hidden part.
        // Pulled towards the camera by Contact Tolerance first, so the bit of the object sunk into the ground
        // it rests on doesn't count as hidden (no stripes along its base).
        Pass
        {
            Name "Behind Objects"
            Tags { "LightMode" = "UniversalForward" }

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
            ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex BehindVertex
            #pragma fragment BehindFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings BehindVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(TowardsCamera(positionWS));
                return output;
            }

            half4 BehindFragment(Varyings input) : SV_Target
            {
                // Off: no stripes and no stencil mark - the Outline is then hidden by objects in front anyway.
                clip(ShowBehind() ? 1 : -1);

                // positionCS.xy is the pixel position: stripes running diagonally across the screen, softened
                // over one pixel so they don't flicker as the object moves.
                float stripe = frac((input.positionCS.x + input.positionCS.y) / _HatchSpacing);
                float edge = fwidth(stripe) + 0.0001;
                half stripeMask = smoothstep(_HatchThickness + edge, _HatchThickness - edge, stripe);

                return half4(_HatchColor.rgb, _HatchColor.a * stripeMask * Pulse());
            }
            ENDHLSL
        }

        // Drawn last: the mesh pushed out along its normals, back faces only. The stencil marks left by the
        // passes above hide it wherever the object itself is (visible or behind something), so only the line
        // around the silhouette shows - without it, a bumpy mesh (a rock) gets bits of outline poking through
        // its own surface. With Show Behind Objects on, it's drawn over everything (depth test Always);
        // otherwise it's pulled towards the camera by Contact Tolerance so it isn't cut up where it dips into
        // the ground the object rests on.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForwardOnly" }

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
            ZTest [_ShowBehind]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex OutlineVertex
            #pragma fragment OutlineFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                // Set by Whenever (Smooth Outline Corners): xyz = a direction shared by every vertex at the
                // same place, w = how far to stretch it. All zero when it isn't there.
                float4 smoothNormalOS : TEXCOORD7;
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
                float3 normalOS = input.normalOS;
                float stretch = 1;
                if (_SmoothOutline > 0.5 && input.smoothNormalOS.w > 0)
                {
                    normalOS = input.smoothNormalOS.xyz;
                    stretch = input.smoothNormalOS.w;
                }

                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                positionWS += normalWS * (_OutlineWidth * stretch);

                output.positionCS = TransformWorldToHClip(TowardsCamera(positionWS));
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
