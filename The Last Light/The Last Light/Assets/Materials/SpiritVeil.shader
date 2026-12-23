// Ormanın Ruhu için tül: kenarlarda parlar, aşağı doğru dalgalanır ve liflere ayrılıp söner.
Shader "The Last Light/Spirit Veil"
{
    Properties
    {
        _Tint ("Duygu rengi", Color) = (0.46, 0.86, 0.74, 1)
        _Opacity ("Saydamlık", Range(0, 1)) = 0.5
        _Glow ("Emisyon", Range(0, 3)) = 1
        _Drag ("Hareket sürüklenmesi", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Opacity, _Glow;
                float4 _Drag;
            CBUFFER_END
            // uv.x: çevre, uv.y: 0 baş - 1 etek ucu. color.r: dalga payı, color.g: katman opaklığı.
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
                half2 layer : TEXCOORD3;
                float2 fogEye : TEXCOORD4;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                float loose = v.color.r, t = _Time.y;
                float phase = v.uv.x * 12.566;
                p.x += (sin(t * 1.3 + p.y * 3.6) * 0.055 + sin(t * 2.1 + p.y * 7.0 + phase) * 0.022) * loose;
                p.z += (cos(t * 1.1 + p.y * 3.1) * 0.045 + sin(t * 1.8 + p.y * 6.2 + phase) * 0.022) * loose;
                p += _Drag.xyz * loose * loose;
                VertexPositionInputs pos = GetVertexPositionInputs(p);
                o.positionCS = pos.positionCS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(pos.positionWS);
                o.uv = v.uv;
                o.layer = v.color.rg;
                o.fogEye = float2(ComputeFogFactor(pos.positionCS.z), -pos.positionVS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half facing = abs(dot(normalize(i.normalWS), normalize(i.viewWS)));
                half rim = pow(1.0 - facing, 1.8);
                // İnce dikey kıvrımlar; aşağıda aralanıp tül liflerine dönüşür.
                float t = _Time.y * 0.35;
                float fold = 0.5 + 0.5 * sin(i.uv.x * 56.5 + sin(i.uv.y * 9.0 - t * 2.0) * 1.6);
                float wisp = 0.5 + 0.5 * sin(i.uv.x * 31.4 + sin(i.uv.y * 6.0 + t * 3.0) * 2.0);
                half frayed = smoothstep(0.38, 0.88, i.uv.y);
                half threads = lerp(0.82 + 0.18 * fold, saturate(fold * 0.6 + wisp * 0.7 - 0.25), frayed);
                half dissolve = 1.0 - smoothstep(0.50, 1.0, i.uv.y);
                half a = (0.21 + 0.79 * rim) * threads * dissolve * i.layer.y * _Opacity;
                a *= saturate((i.fogEye.y - 0.5) / 0.9); // Kameraya çok yaklaşınca görüşü kapatmaz.
                half3 c = lerp(_Tint.rgb, half3(1.0, 0.97, 0.88), 0.18 + 0.30 * rim) * _Glow * (0.62 + 0.55 * rim);
                c = MixFog(c, i.fogEye.x);
                return half4(c, saturate(a));
            }
            ENDHLSL
        }
    }
}
