// Para Adivina el silencio: las crestas (línea llena) y los valles (línea de puntos) de cada bocina.
Shader "Nodo/Crestas"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NodoOnda.hlsl"

            float4 _Em[NODO_MAX];
            float4 _Fa[NODO_MAX];
            float4 _Tono[NODO_MAX];
            float _N, _Alfa;
            float4 _Cuarto;

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float2 w : TEXCOORD0; };
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(w); o.w = w.xy; return o; }

            half4 frag(V i) : SV_Target
            {
                float px = max(fwidth(i.w.x), 0.0001);
                float3 col = 0.0; float al = 0.0;
                for (int k = 0; k < NODO_MAX; k++)
                {
                    if (k >= (int)_N) break;
                    float2 d = i.w - _Em[k].xy;
                    float r = length(d);
                    float w = (_Em[k].z * r - _Fa[k].x) / 6.2831853;          // vueltas desde la bocina
                    float lam = 6.2831853 / _Em[k].z;
                    float cresta = abs(frac(w + 0.5) - 0.5) * lam;            // distancia a la cresta más cercana
                    float valle = abs(frac(w) - 0.5) * lam;
                    float a = saturate(3.4 - cresta / px) + 0.26 * exp(-cresta / 0.10);
                    float ang = atan2(d.y, d.x) * r;
                    float b = saturate(2.6 - valle / px) * step(0.5, frac(ang * 2.4)) * 0.75;
                    float m = saturate(max(a, b)) * saturate(1.15 - r / 26.0);
                    col = lerp(col, _Tono[k].rgb, m / max(m + al * (1.0 - m), 0.0001));
                    al = m + al * (1.0 - m);
                }
                float2 q = abs(i.w) - _Cuarto.xy;
                return half4(ALineal(col), al * step(max(q.x, q.y), 0.0) * _Alfa);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
