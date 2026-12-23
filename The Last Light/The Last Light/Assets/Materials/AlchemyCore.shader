Shader "The Last Light/Alchemy Core"
{
    Properties { _Pulse ("Pulse", Range(0,1)) = 0.5 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Pulse;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                o.viewWS = GetWorldSpaceViewDir(world);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half facing = saturate(dot(normalize(i.normalWS), normalize(i.viewWS)));
                half inner = smoothstep(0.53h - 0.08h * _Pulse, 0.96h, facing);
                half3 gold = lerp(half3(1.2h, 0.32h, 0.025h), half3(1.6h, 0.78h, 0.16h), facing);
                half3 light = lerp(gold, half3(2.7h, 2.2h, 1.35h), inner);
                light += 0.55h * (1.0h - smoothstep(0.0h, 0.24h, facing));
                return half4(MixFog(light * (1.0h + 0.26h * _Pulse), i.fog), 1.0h);
            }
            ENDHLSL
        }
    }
}
