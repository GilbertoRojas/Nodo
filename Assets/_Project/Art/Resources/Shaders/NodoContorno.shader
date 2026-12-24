// El patrón que hay que copiar en los retos: solo la orilla de su silencio y un velo muy tenue por dentro.
Shader "Nodo/Contorno"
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
            float _N, _T, _Alfa;
            float4 _Cuarto, _Umbral, _Color;

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float2 w : TEXCOORD0; };
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(w); o.w = w.xy; return o; }

            half4 frag(V i) : SV_Target
            {
                Onda o = SumarOndas(i.w, _Em, _Fa, (int)_N);
                float px = max(fwidth(i.w.x), 0.0001);
                float d = (o.e - _Umbral.y) / (length(o.g) + 0.0001);
                // línea de guiones que camina, para que no se confunda con la orilla del jugador
                float2 t = float2(-o.g.y, o.g.x) / (length(o.g) + 0.0001);
                float guion = 0.55 + 0.45 * step(0.0, sin(dot(i.w, t) * 7.0 + _T * 3.0));
                float linea = saturate(3.2 - abs(d) / px) * guion;
                float velo = saturate(-d / px + 0.5) * (0.12 + 0.08 * step(0.5, frac((i.w.x - i.w.y) * 2.2)));
                float halo = exp(-abs(d) / 0.12) * 0.30;
                float2 q = abs(i.w) - _Cuarto.xy;
                float a = max(max(linea, velo), halo) * step(max(q.x, q.y), 0.0) * _Alfa;
                return half4(ALineal(_Color.rgb), a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
