// Ink outline for the characters (inverted hull): a second material on each body piece draws its
// back faces pushed out along the smoothed normal, so a dark rim shows round the silhouette.
// The smoothed normal is baked into the tangents on import (CharacterOutlineNormals), so hard
// low-poly edges don't split the outline, and it follows the skinned sleeves.
// The width is in screen pixels (at 1080p), thinning a little with distance.
Shader "Freelancer/CharacterOutline"
{
    Properties
    {
        _OutlineColor ("Colour", Color) = (0.08, 0.06, 0.07, 1)
        _OutlineWidth ("Width (pixels at 1080p)", Range(0, 8)) = 4.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 n = input.tangentOS.xyz;              // smoothed normal (see the header)
                if (dot(n, n) < 0.25) n = input.normalOS;     // meshes without one: the plain normal

                float4 pos = TransformObjectToHClip(input.positionOS.xyz);
                float2 dir = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(n)).xy;
                float len = length(dir);
                if (len > 1e-5)
                {
                    float px = _OutlineWidth * (_ScreenParams.y / 1080.0) * clamp(5.0 / max(pos.w, 1e-3), 0.5, 1.0);
                    pos.xy += dir / len * px * 2.0 / _ScreenParams.xy * pos.w;
                }
                o.positionCS = pos;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
