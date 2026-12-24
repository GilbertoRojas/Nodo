// Dibuja el campo de sonido: los canales de silencio (lisos y con luz) y el ruido (puntos que laten).
// Todo se calcula por pixel, por eso se ve nítido en cualquier pantalla.
Shader "Nodo/Campo"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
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
            float _N, _Gain, _T, _Vis, _Fx;
            float4 _Cuarto;        // medio ancho, medio alto, radio de las esquinas, cuánto se ve lo de afuera
            float4 _Umbral;        // silencio, casi silencio
            float4 _Sonar;         // x, y, radio, fuerza
            float4 _Ola;           // x del frente, 1 si hay ola
            float4 _Golpe;         // x, y, radio, fuerza
            float4 _Entrada;       // x, y, radio de lo que ya se destapó, 1 si está activa
            float4 _C0, _C1, _C2, _C3, _C4, _C5, _C6, _C7, _C8;

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float2 w : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(w);
                o.w = w.xy;
                return o;
            }

            float Cuarto(float2 p)
            {
                float2 q = abs(p) - _Cuarto.xy + _Cuarto.z;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - _Cuarto.z;
            }

            half4 frag(V i) : SV_Target
            {
                float2 p = i.w;
                float px = max(fwidth(p.x), 0.0001);

                // un golpe (morir, cambio de etapa) empuja la imagen como una piedra en el agua
                if (_Golpe.w > 0.001)
                {
                    float2 dg = p - _Golpe.xy;
                    float rg = length(dg);
                    float w = exp(-pow((rg - _Golpe.z) / 0.55, 2.0)) * _Golpe.w;
                    p -= dg / max(rg, 0.001) * w * 0.38;
                }

                Onda o = SumarOndas(p, _Em, _Fa, (int)_N);
                float e = o.e * _Gain;
                float2 g = o.g * _Gain;
                float gl = length(g) + 0.0001;
                float nm = _Umbral.x, em = _Umbral.y;
                float d = (e - em) / gl;             // distancia a la orilla: negativa adentro del silencio
                d = clamp(d, -3.0, 3.0);

                // ---------- silencio ----------
                float q = saturate(e / em);
                float3 c = lerp(_C0.rgb, _C1.rgb, Suave(0.0, 0.42, q));
                c = lerp(c, _C2.rgb, Suave(0.50, 0.62, q));
                c = lerp(c, _C3.rgb, Suave(0.62, 1.0, q));
                if (_Fx > 0.5)
                {
                    float t = _T;
                    float u = sin(p.x * 2.1 + t * 0.62 + 1.7 * sin(p.y * 1.9 - t * 0.41));
                    float v = sin(p.y * 2.3 - t * 0.53 + 1.4 * sin(p.x * 1.6 + t * 0.34));
                    float k = pow(1.0 - abs(u * v), 7.0) + 0.6 * pow(1.0 - abs(u + v) * 0.5, 9.0);
                    c = lerp(c, lerp(_C0.rgb, float3(1.0, 1.0, 1.0), 0.45), saturate(0.62 * k) * (1.0 - Suave(0.30, 0.66, q)));
                }

                // ---------- ruido: rejilla de bocina que vibra ----------
                float n = saturate((e - em) / (1.0 - em));
                float cre = 0.5 + 0.5 * cos(o.fase);
                float cr = cre * cre * cre;
                float3 b = lerp(_C4.rgb, _C5.rgb, (0.18 + 0.55 * n) * (0.55 + 0.45 * cre));
                const float s = 0.25;
                float2 h = float2(p.x * 0.866 + p.y * 0.5, -p.x * 0.5 + p.y * 0.866) / s;
                float fila = floor(h.y);
                h.x += 0.5 * frac(fila * 0.5) * 2.0;
                float2 f = float2(frac(h.x), frac(h.y)) - 0.5;
                float r = (0.10 + 0.34 * cr) * Suave(0.0, 0.22, n) + 0.02;
                float dp = length(f);
                float aa = px / s;
                float punto = saturate((r - dp) / aa + 0.5) * Suave(0.0, 0.08, n);
                b *= 1.0 - 0.35 * saturate(1.0 - (dp - r) / 0.18) * (1.0 - punto);
                b = lerp(b, lerp(_C6.rgb, _C7.rgb, cr * n), punto * (0.35 + 0.65 * cre));

                float dentro = saturate(-d / px + 0.5);
                float3 col = lerp(b, c, dentro);

                // ---------- relieve y orilla ----------
                float luz = dot(g / gl, float2(-0.6, 0.8));
                col *= 1.0 + 0.55 * luz * exp(-d * d / 0.0484);
                float ad = abs(d);
                col += _C8.rgb * (0.30 * exp(-ad / 0.09) + 0.12 * exp(-ad / 0.30));
                col = lerp(col, _C8.rgb, saturate(1.9 - ad / px) * 0.95);
                float dn = abs((e - nm) / gl);
                col = lerp(col, _C0.rgb, saturate(1.1 - dn / px) * 0.35);

                // ---------- a oscuras: solo se ve lo que toca el sonar ----------
                float ver = _Vis;
                if (_Sonar.w > 0.001)
                {
                    float rs = length(p - _Sonar.xy);
                    float atras = _Sonar.z - rs;
                    ver = max(ver, step(0.0, atras) * exp(-atras / 4.2) * _Sonar.w);
                    col += _C8.rgb * (0.9 * exp(-pow(atras / 0.16, 2.0)) * _Sonar.w);
                }
                float3 negro = float3(0.030, 0.038, 0.062) + 0.012 * step(0.5, frac((p.x + p.y) * 0.5));
                col = lerp(negro, col, saturate(ver));

                // ---------- la ola ----------
                if (_Ola.y > 0.5)
                {
                    float fr = _Ola.x + 0.24 * sin(p.y * 2.7 + _T * 6.0) + 0.12 * sin(p.y * 6.3 - _T * 9.0);
                    float dx = fr - p.x;
                    float m = saturate(dx / px + 0.5);
                    float ray = 0.5 + 0.5 * sin(p.y * 9.0 + sin(p.x * 3.0 + _T * 12.0) * 2.0 + _T * 14.0);
                    float3 fu = lerp(_C5.rgb, _C6.rgb, ray);
                    fu = lerp(fu, _C7.rgb, exp(-dx / 0.35));
                    fu *= 0.35 + 0.65 * exp(-dx / 3.5);
                    col = lerp(col, fu, m);
                    col += _C7.rgb * ((1.0 - m) * exp(dx / 0.55) * 0.7);
                }

                // ---------- el cuarto ----------
                float sd = Cuarto(i.w);
                col *= 1.0 - 0.42 * exp(min(sd, 0.0) / 0.55);
                float gris = dot(col, float3(0.33, 0.34, 0.33));
                float3 fuera = (gris * 0.35 + col * 0.65) * 0.16 * _Cuarto.w + float3(0.035, 0.043, 0.063);
                fuera *= 1.0 - 0.35 * saturate(sd / 3.0);
                col = lerp(col, fuera, saturate(sd / px + 0.5));
                col = lerp(col, _C8.rgb * 0.75 + 0.1, exp(-pow(sd / max(0.035, px * 1.2), 2.0)) * 0.8);
                col += _C8.rgb * (exp(-abs(sd) / 0.25) * 0.10);

                // ---------- al empezar, el nivel se destapa desde Sil ----------
                if (_Entrada.w > 0.5)
                {
                    float re = length(i.w - _Entrada.xy) - _Entrada.z;
                    col = lerp(col, float3(0.043, 0.059, 0.11), saturate(re / 0.5));
                    col += _C8.rgb * exp(-pow(re / 0.18, 2.0)) * 0.8;
                }
                return half4(ALineal(saturate(col)), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
