// Gece gökyüzü: ufuk her zaman sis rengini izler, böylece ForestAtmosphere ile birlikte aydınlanır.
Shader "The Last Light/Forest Sky"
{
    Properties
    {
        _Night ("Gece tepe rengi", Color) = (0.035, 0.065, 0.075, 1)
        _Day ("Aydınlanmış tepe rengi", Color) = (0.42, 0.50, 0.47, 1)
        _Moon ("Ay rengi", Color) = (0.87, 0.82, 0.68, 1)
        _MoonDir ("Ay yönü", Vector) = (0.4, 0.45, 0.8, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Night, _Day, _Moon;
                float4 _MoonDir;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }
            float Hash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half dawn = saturate(dot(unity_FogColor.rgb, half3(0.33, 0.33, 0.33)) * 2.0 - 0.1);
                half3 zenith = lerp(_Night.rgb, _Day.rgb, dawn);
                half3 c = lerp(unity_FogColor.rgb, zenith, smoothstep(0.02, 0.62, d.y));

                float3 cell = floor(d * 90.0), f = frac(d * 90.0) - 0.5;
                float star = step(0.985, Hash(cell)) * smoothstep(0.22, 0.0, length(f));
                c += star * 0.45 * saturate(d.y * 3.0) * (1.0 - dawn);

                // Masal kitabı ayı: disk ve ince altın halkalar.
                float a = acos(clamp(dot(d, normalize(_MoonDir.xyz)), -1.0, 1.0));
                float disc = smoothstep(0.062, 0.058, a);
                float ring = smoothstep(0.004, 0.0, abs(a - 0.092)) * 0.30 + smoothstep(0.0025, 0.0, abs(a - 0.108)) * 0.20;
                float halo = exp(-a * 7.0) * 0.32;
                float mottling = 0.88 + 0.12 * sin(d.x * 95.0 + sin(d.y * 70.0) * 2.0);
                c = lerp(c, _Moon.rgb * mottling, disc) + _Moon.rgb * (ring + halo) * (1.0 - disc) * (1.0 - 0.6 * dawn);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
