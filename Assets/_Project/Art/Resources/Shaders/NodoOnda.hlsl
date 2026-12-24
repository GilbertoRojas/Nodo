// La cuenta de las ondas, igual a la de WaveField.cs pero en la tarjeta gráfica.
// Cada bocina aporta una onda a = A·cos(fase - k·d). Se suman todas y lo que queda es la envolvente:
// 0 es silencio total y 1 es ruido total.
#ifndef NODO_ONDA_INCLUDED
#define NODO_ONDA_INCLUDED

#define NODO_MAX 8

struct Onda
{
    float e;      // envolvente, 0 a 1
    float2 g;     // hacia dónde sube el ruido (pendiente)
    float fase;   // en qué parte del vaivén va la suma
};

// em: x, y, k (número de onda) y volumen ya dividido entre la suma.  fa: fase de cada una en este instante.
Onda SumarOndas(float2 p, float4 em[NODO_MAX], float4 fa[NODO_MAX], int n)
{
    float2 s = 0.0;
    float2 gx = 0.0, gy = 0.0;
    for (int i = 0; i < NODO_MAX; i++)
    {
        if (i >= n) break;
        float2 d = p - em[i].xy;
        float r = max(length(d), 0.0001);
        float se, co;
        sincos(fa[i].x - em[i].z * r, se, co);
        float a = em[i].w;
        s += a * float2(co, se);
        float2 u = d / r * (a * em[i].z);
        gx += u.x * float2(se, -co);
        gy += u.y * float2(se, -co);
    }
    Onda o;
    o.e = length(s);
    o.g = float2(dot(s, gx), dot(s, gy)) / max(o.e, 0.0001);
    o.fase = atan2(s.y, abs(s.x) < 0.000001 ? 0.000001 : s.x); // atan2(0, 0) no existe y dejaba puntos negros
    return o;
}

// Los colores se eligen en sRGB (los de siempre) y la salida va en lineal.
float3 ALineal(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float Suave(float a, float b, float x) { float t = saturate((x - a) / (b - a)); return t * t * (3.0 - 2.0 * t); }

#endif
