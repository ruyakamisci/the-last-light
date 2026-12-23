// Yumuşak parçacık: zemini kesen yerde kaybolur, sisle birlikte söner.
Shader "The Last Light/Forest Mist"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; float eye : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = float3(v.uv * 2.0 - 1.0, ComputeFogFactor(o.positionCS.z));
                o.eye = -TransformWorldToView(TransformObjectToWorld(v.positionOS.xyz)).z;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half falloff = saturate(1.0 - dot(i.uv.xy, i.uv.xy));
                float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                half a = falloff * falloff * i.color.a * saturate((scene - i.eye) / 1.8) * saturate((i.eye - 0.6) / 3.0);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                a *= ComputeFogIntensity(i.uv.z);
                #endif
                return half4(i.color.rgb, a);
            }
            ENDHLSL
        }
    }
}
