Shader "Hephaestus/Forge Cutaway"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.5
        _Metallic("Metallic", Range(0,1)) = 0
        _MetallicGlossMap("Metallic", 2D) = "white" {}
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Strength", Float) = 1
        _OcclusionMap("Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion Strength", Range(0,1)) = 1
        _EmissionMap("Emission", 2D) = "white" {}
        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0,1)
        _Cull("Cull", Float) = 2
        _Reveal("Reveal", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4 _ForgeFocus;
        float _Reveal;
        void Window(float2 pixel)
        {
            float4 center = TransformWorldToHClip(_ForgeFocus.xyz);
            float2 uv = center.xy / max(0.001, center.w);
            #if UNITY_UV_STARTS_AT_TOP
                uv.y = -uv.y;
            #endif
            float2 delta = pixel - (uv * .5 + .5) * _ScaledScreenParams.xy;
            float radius = abs(UNITY_MATRIX_P._m11) * _ScaledScreenParams.y * .5 * _ForgeFocus.w / max(.001,center.w);
            float visibility = 1 - smoothstep(.53, 1, length(delta) / max(1, radius));
            float noise = frac(52.982 * frac(dot(floor(pixel), float2(.06711056, .00583715))));
            clip(noise - visibility * _Reveal * .96);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment Cutaway
            #pragma multi_compile_local_fragment _ _EMISSION
            #pragma multi_compile_local_fragment _ _METALLICSPECGLOSSMAP
            #pragma multi_compile_local _ _NORMALMAP
            #pragma multi_compile_local_fragment _ _OCCLUSIONMAP
            #pragma multi_compile_local_fragment _ _SPECULARHIGHLIGHTS_OFF
            #pragma multi_compile_local_fragment _ _ENVIRONMENTREFLECTIONS_OFF
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            half4 Cutaway(Varyings input) : SV_Target
            {
                Window(input.positionCS.xy);
                half4 color;
                LitPassFragment(input, color);
                return color;
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            float4 DepthVertex(float4 vertex : POSITION) : SV_POSITION { return TransformObjectToHClip(vertex.xyz); }
            half4 DepthFragment(float4 pixel : SV_POSITION) : SV_Target { Window(pixel.xy); return 0; }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
