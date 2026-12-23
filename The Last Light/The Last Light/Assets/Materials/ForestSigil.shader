// Zemine serilen ince botanik madalyon. Doku gerektirmez.
Shader "The Last Light/Forest Sigil"
{
    Properties
    {
        [HDR] _Color ("Renk", Color) = (0.67, 0.57, 0.36, 1)
        _Petals ("Yaprak sayısı", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Petals;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float Line(float d, float w) { float aa = fwidth(d) + 1e-4; return 1.0 - smoothstep(w, w + aa * 1.5, abs(d)); }
            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv), a = atan2(i.uv.y, i.uv.x);
                float petal = abs(cos(a * _Petals * 0.5));
                float ink = Line(r - 0.95, 0.008) + Line(r - 0.90, 0.004);
                ink += Line(r - (0.42 + 0.40 * petal), 0.007);
                ink += Line(r - (0.80 - 0.36 * petal), 0.004) * 0.7;
                ink += Line(r - 0.33, 0.005) + Line(r - (0.12 + 0.16 * abs(sin(a * _Petals * 0.5))), 0.005);
                float soft = saturate(1.0 - r) * 0.10;
                half3 c = _Color.rgb * (saturate(ink) + soft);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                c *= ComputeFogIntensity(i.fog);
                #endif
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
