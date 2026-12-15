Shader "Hephaestus/Trident Foam"
{
    Properties
    {
        _Treshold ("Treshold", Range(0,1)) = 1
        [HDR] _Rim ("Pearl", Color) = (.48, 1.55, 1.8, 1)
        _Deep ("Deep water", Color) = (.015,.21,.35,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Rim, _Deep;
                float _Treshold;
            CBUFFER_END
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 local : TEXCOORD2;
            };
            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                float t = _Time.y * 5;
                float ripple = sin(14*pos.x+t) * sin(17*pos.y-t) * cos(12*pos.z+t);
                o.positionWS = TransformObjectToWorld(pos + normal * (.008 * ripple));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normal);
                o.local = pos;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float edge = 1 - saturate(dot(n, v));
                float t = _Time.y;
                float swirl = sin(i.local.x*15 + t*3) + cos(i.local.z*17 - t*2);
                float film = .5 + .5 * sin(9*edge + swirl + t*2);
                float fill = saturate((1 - _Treshold) / .85);
                float wave = .5 + i.local.y * 1.4 + .055 * swirl;
                float water = smoothstep(wave-.04, wave+.04, fill * 1.24 - .12);
                float glint = pow(saturate(dot(n,normalize(v+float3(-.6,1,.08)))),64);
                float3 tint = lerp(_Deep.rgb, float3(.02,.78,.86), .5 * water + .16 * film);
                tint += _Rim.rgb * (edge*edge + glint + .4*water*(1-water));
                tint += float3(.65,.27,.42) * film * edge;
                return half4(tint, saturate(.14 + .36*water + edge + glint));
            }
            ENDHLSL
        }
    }
}
