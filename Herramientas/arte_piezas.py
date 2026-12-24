"""Ecos, centinela, bocinas, motores, salida, chispas, compuertas, muros y demás piezas del nivel."""
from artlib import *

SAL = ARTE
PI = np.pi


def circulo(c, x, y, r):
    c.new_sub_path(); c.arc(x, y, r, 0, 2 * PI)


def poligono(c, pts):
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; c.close_path()


# ---------------------------------------------------------------- ecos
E = 768; C = 384

def _picos(n, r1, r2, giro=0.0, var=0.0):
    p = []
    for i in range(n * 2):
        a = giro + i * PI / n
        r = r1 if i % 2 == 0 else r2
        r *= 1 + var * np.sin(i * 2.399)
        p.append((C + r * np.cos(a), C + r * np.sin(a)))
    return p

def eco_estatica(c):
    poligono(c, _picos(11, 270, 178, .1, .10)); c.set_line_width(26); c.stroke_preserve(); c.fill()
def eco_medusa(c):
    curva(c, espejo_x([(C, 130), (C + 150, 170), (C + 232, 300), (C + 222, 408), (C, 420)], C)); c.fill()
    c.set_line_width(44)
    for x, d in ((-170, -30), (-60, 22), (60, -22), (170, 30)):
        c.move_to(C + x, 390); c.curve_to(C + x + d, 470, C + x - d * 1.6, 540, C + x + d * .8, 636); c.stroke()
def eco_mascara(c):
    curva(c, espejo_x([(C, 210), (C + 110, 200), (C + 214, 250), (C + 206, 420), (C + 110, 560), (C, 650)], C)); c.fill()
    for s in (-1, 1):
        poligono(c, [(C + s * 96, 250), (C + s * 250, 96), (C + s * 232, 330)]); c.set_line_width(22); c.stroke_preserve(); c.fill()
def eco_engrane(c):
    n = 9
    for i in range(n):
        a = i * 2 * PI / n
        c.save(); c.translate(C, C); c.rotate(a); rect_redondo(c, -46, -284, 92, 150, 20); c.fill(); c.restore()
    circulo(c, C, C, 206); c.fill()
def eco_espina(c):
    n = 13
    for i in range(n):
        a = i * 2 * PI / n; L = 296 if i % 2 == 0 else 246
        poligono(c, [(C + 190 * np.cos(a - .17), C + 190 * np.sin(a - .17)), (C + L * np.cos(a), C + L * np.sin(a)), (C + 190 * np.cos(a + .17), C + 190 * np.sin(a + .17))])
        c.set_line_width(10); c.stroke_preserve(); c.fill()
    circulo(c, C, C, 204); c.fill()
def eco_cometa(c):
    curva(c, [(C - 60, 120), (C + 40, 200), (C + 100, 110), (C + 130, 230), (C + 220, 190), (C + 214, 330), (C + 238, 470), (C + 150, 620), (C, 660), (C - 150, 620), (C - 236, 470), (C - 206, 320), (C - 170, 230), (C - 110, 260)]); c.fill()

T = (0.05, 0.055, 0.085)
def _ojos_enojados(c, y=C + 6, sep=84, w=70, h=58, col=(1, .95, .82)):
    for s in (-1, 1):
        x = C + s * sep
        poligono(c, [(x - s * w * .75, y - h * .15), (x + s * w * .85, y - h * .95), (x + s * w * .62, y + h * .72), (x - s * w * .3, y + h * .66)])
        c.set_source_rgb(*col); c.set_line_width(12); c.stroke_preserve(); c.fill()
        circulo(c, x + s * 4, y + 6, 15); c.set_source_rgb(*T); c.fill()

def cara_estatica(c):
    _ojos_enojados(c, C - 18)
    c.set_source_rgb(*T); c.set_line_width(20)
    c.move_to(C - 110, C + 92)
    for i, x in enumerate(np.linspace(-110, 110, 9)): c.line_to(C + x, C + 92 + (24 if i % 2 else -18))
    c.stroke()
def cara_medusa(c):
    _ojos_enojados(c, 300, 88, 62, 52)
    c.set_source_rgba(1, 1, 1, .30); c.set_line_width(12)
    c.arc(C, 330, 176, PI * 1.12, PI * 1.45); c.stroke()
def cara_mascara(c):
    _ojos_enojados(c, 360, 92, 80, 60)
    c.set_source_rgb(*T)
    for i in range(5):
        x = C - 70 + i * 35; h = 70 - abs(i - 2) * 16
        rect_redondo(c, x - 8, 486, 16, h, 8); c.fill()
def cara_engrane(c):
    c.set_source_rgb(*T); circulo(c, C, C, 132); c.fill()
    c.set_source_rgb(1, .95, .82); circulo(c, C, C, 100); c.fill()
    c.set_source_rgb(*T); rect_redondo(c, C - 21, C - 82, 42, 164, 21); c.fill()
    c.set_source_rgb(1, 1, 1); circulo(c, C - 40, C - 40, 16); c.fill()
def cara_espina(c):
    c.set_source_rgb(*T); c.save(); c.translate(C, C - 6); c.scale(1.5, .92); circulo(c, 0, 0, 96); c.restore(); c.fill()
    c.set_source_rgb(1, .95, .82); c.save(); c.translate(C, C - 6); c.scale(1.5, .80); circulo(c, 0, 0, 82); c.restore(); c.fill()
    c.set_source_rgb(*T); circulo(c, C, C - 2, 42); c.fill(); c.set_source_rgb(1, 1, 1); circulo(c, C - 16, C - 18, 12); c.fill()
    c.set_source_rgb(*T); c.set_line_width(26); c.move_to(C - 136, C - 104); c.line_to(C + 136, C - 60); c.stroke()
def cara_cometa(c):
    _ojos_enojados(c, 432, 86, 68, 56)
    c.set_source_rgb(*T); c.set_line_width(18); c.arc(C, 520, 62, .15 * PI, .85 * PI); c.stroke()

ECOS = [("estatica", eco_estatica, cara_estatica, 90), ("medusa", eco_medusa, cara_medusa, 90), ("mascara", eco_mascara, cara_mascara, 90),
        ("engrane", eco_engrane, cara_engrane, 60), ("espina", eco_espina, cara_espina, 90), ("cometa", eco_cometa, cara_cometa, 90)]


# ---------------------------------------------------------------- centinela
def centinela(c):
    poligono(c, [(C, 90), (C + 196, C - 40), (C + 196, C + 40), (C, 678), (C - 196, C + 40), (C - 196, C - 40)]); c.set_line_width(54); c.stroke_preserve(); c.fill()
def det_centinela(c):
    c.set_source_rgba(.32, .32, .38, .85); c.set_line_width(16)
    c.move_to(C, 116); c.line_to(C, 250); c.stroke(); c.move_to(C, 520); c.line_to(C, 652); c.stroke()
    for s in (-1, 1): c.move_to(C + s * 206, C); c.line_to(C + s * 150, C); c.stroke()
def cara_centinela(c):
    c.set_source_rgb(*T); circulo(c, C, C, 140); c.fill()
    g = cairo.RadialGradient(C - 26, C - 30, 8, C, C, 118)
    g.add_color_stop_rgb(0, 1, 1, .92); g.add_color_stop_rgb(.5, 1, .78, .42); g.add_color_stop_rgb(1, .78, .22, .16)
    c.set_source(g); circulo(c, C, C, 112); c.fill()
    c.set_source_rgb(*T); rect_redondo(c, C - 78, C - 18, 156, 36, 18); c.fill()


# ---------------------------------------------------------------- bocina, por capas
def boc_marco(c): circulo(c, C, C, 330); c.fill()
def det_marco(c):
    c.set_source_rgb(.20, .215, .26); circulo(c, C, C, 262); c.fill()
    for i in range(8):
        a = i * PI / 4 + PI / 8; x, y = C + 297 * np.cos(a), C + 297 * np.sin(a)
        c.set_source_rgba(.12, .13, .17, .9); circulo(c, x, y, 17); c.fill(); c.set_source_rgba(1, 1, 1, .5); circulo(c, x - 4, y - 5, 7); c.fill()
def boc_cono(c): circulo(c, C, C, 236); c.fill()
def det_cono(c):
    for r, t in ((236, .62), (204, .86), (172, .56), (140, .80)):
        c.set_source_rgba(t, t, t, 1); circulo(c, C, C, r); c.fill()
    g = cairo.LinearGradient(C - 200, C - 200, C + 200, C + 200)
    g.add_color_stop_rgba(0, 1, 1, 1, .40); g.add_color_stop_rgba(.5, .5, .5, .5, 0); g.add_color_stop_rgba(1, 0, 0, 0, .38)
    c.set_source(g); circulo(c, C, C, 236); c.fill()
def boc_tapa(c): circulo(c, C, C, 88); c.fill()


# ---------------------------------------------------------------- motor y núcleo
M = 1024; MC = 512
def mot_base(c):
    n = 24
    for i in range(n):
        a = i * 2 * PI / n
        c.save(); c.translate(MC, MC); c.rotate(a); rect_redondo(c, -34, -476, 68, 90, 14); c.fill(); c.restore()
    circulo(c, MC, MC, 420); c.fill()
def det_mot_base(c):
    c.set_source_rgb(.10, .105, .14); circulo(c, MC, MC, 340); c.fill()
    for i in range(12):
        a = i * PI / 6; x, y = MC + 380 * np.cos(a), MC + 380 * np.sin(a)
        c.set_source_rgba(.13, .14, .18, .95); circulo(c, x, y, 19); c.fill(); c.set_source_rgba(1, 1, 1, .45); circulo(c, x - 5, y - 6, 7); c.fill()
def mot_aspas(c):
    for i in range(7):
        c.save(); c.translate(MC, MC); c.rotate(i * 2 * PI / 7)
        c.move_to(0, -90); c.curve_to(60, -170, 170, -250, 128, -318); c.curve_to(40, -338, -40, -300, -52, -90); c.close_path(); c.fill(); c.restore()
    circulo(c, MC, MC, 120); c.fill()
def mot_ojo(c):
    circulo(c, MC, MC, 116); c.fill()
def nuc_petalos(c):
    for i in range(5):
        c.save(); c.translate(MC, MC); c.rotate(i * 2 * PI / 5)
        curva(c, [(0, -470), (150, -400), (190, -260), (90, -150), (-90, -150), (-190, -260), (-150, -400)]); c.fill(); c.restore()
def det_petalos(c):
    c.set_source_rgba(.24, .24, .30, .8); c.set_line_width(14)
    for i in range(5):
        c.save(); c.translate(MC, MC); c.rotate(i * 2 * PI / 5); c.move_to(0, -430); c.line_to(0, -210); c.stroke()
        c.move_to(0, -350); c.line_to(92, -300); c.stroke(); c.move_to(0, -350); c.line_to(-92, -300); c.stroke(); c.restore()
def nuc_anillo(c):
    c.set_line_width(46)
    for i in range(3):
        a = i * 2 * PI / 3; c.arc(MC, MC, 300, a + .16, a + 2 * PI / 3 - .16); c.stroke()
        c.save(); c.translate(MC, MC); c.rotate(a + PI / 3 + PI / 2); rect_redondo(c, -40, -356, 80, 100, 22); c.fill(); c.restore()
def corazon(g=1.0):
    """El ojo de los motores: una esfera de luz. Blanco para teñirlo."""
    y, x = np.mgrid[0:M, 0:M].astype(np.float32); r = np.hypot(x - MC, y - MC) / 200
    a = np.exp(-(r / .55) ** 2) + .55 * np.exp(-(r / 1.1) ** 2)
    rgb = np.ones((M, M, 3), np.float32)
    return np.concatenate([rgb, np.clip(a, 0, 1)[..., None]], -1)


# ---------------------------------------------------------------- salida: portal de cuatro hojas
def sal_aro(c):
    c.set_line_width(58); circulo(c, C, C, 290); c.stroke()
    for i in range(4):
        c.save(); c.translate(C, C); c.rotate(i * PI / 2); rect_redondo(c, -44, -350, 88, 110, 24); c.fill(); c.restore()
def espiral():
    y, x = np.mgrid[0:E, 0:E].astype(np.float32); dx, dy = x - C, y - C
    r = np.hypot(dx, dy) / 262; a = np.arctan2(dy, dx)
    s = .5 + .5 * np.cos(a * 3 - 7.5 * np.log(r + .12))
    v = np.clip(1.15 - r, 0, 1) ** .8 * (.25 + .75 * s ** 1.6) + np.exp(-(r / .22) ** 2)
    v *= suave(1.0, .90, r)
    return np.concatenate([np.ones((E, E, 3), np.float32), np.clip(v, 0, 1)[..., None]], -1).astype(np.float32)
def sal_hoja(c):
    # una de las cuatro hojas que tapan el portal cuando hay ruido
    c.move_to(C, C); c.line_to(C + 262, C); c.arc_negative(C, C, 262, 0, -PI / 2); c.close_path(); c.fill()
def det_hoja(c):
    c.set_source_rgba(.24, .25, .31, .9); c.set_line_width(12); c.arc(C, C, 200, -PI / 2 + .16, -.16); c.stroke(); c.arc(C, C, 132, -PI / 2 + .24, -.24); c.stroke()


# ---------------------------------------------------------------- piezas chicas
def chispa(c):
    p = []
    for i in range(8):
        a = -PI / 2 + i * PI / 4; r = 300 if i % 2 == 0 else 112
        p.append((C + r * np.cos(a), C + r * np.sin(a)))
    c.move_to(*p[0])
    for i in range(8):
        q = p[(i + 1) % 8]; a = p[i]; c.curve_to(a[0] * .62 + C * .38, a[1] * .62 + C * .38, q[0] * .9 + C * .1, q[1] * .9 + C * .1, *q)
    c.close_path(); c.set_line_width(20); c.stroke_preserve(); c.fill()
def oido(c):
    # un receptor: aro, punto y dos ondas que llegan
    c.set_line_width(50); circulo(c, C, C, 262); c.stroke()
    circulo(c, C - 96, C, 52); c.fill()
    c.set_line_width(44)
    for r in (120, 214): c.arc(C - 96, C, r, -.82, .82); c.stroke()
def marca(c):
    c.set_line_width(48); circulo(c, C, C, 226); c.stroke()
    for i in range(4):
        c.save(); c.translate(C, C); c.rotate(i * PI / 2); rect_redondo(c, -23, -330, 46, 130, 22); c.fill(); c.restore()
    circulo(c, C, C, 46); c.fill()
def anillo_sel(c):
    c.set_line_width(26)
    for i in range(4):
        c.arc(C, C, 344, i * PI / 2 + .22, i * PI / 2 + PI / 2 - .22); c.stroke()
def flechas(c):
    # las flechitas que dicen "esta se mueve"
    for s in (-1, 1):
        poligono(c, [(C + s * 372, C), (C + s * 318, C - 44), (C + s * 318, C + 44)]); c.set_line_width(14); c.stroke_preserve(); c.fill()


def muro():
    """Placa de metal para estirar en nueve partes. Gris, se tiñe con el tema."""
    w = 384
    b, br = pieza(w, w, lambda c: (rect_redondo(c, 14, 14, w - 28, w - 28, 46), c.fill()), 34, 12, .52, det_muro)
    return encima(b, br, .8)
def det_muro(c):
    w = 384
    c.set_source_rgba(.40, .41, .47, .55); c.set_line_width(9); rect_redondo(c, 58, 58, w - 116, w - 116, 22); c.stroke()
    for x in (47, w - 47):
        for y in (47, w - 47):
            c.set_source_rgba(.16, .17, .22, .9); circulo(c, x, y, 13); c.fill(); c.set_source_rgba(1, 1, 1, .6); circulo(c, x - 3, y - 4, 5); c.fill()
def rejilla():
    # ranuras de ventilación
    w = 384; s, c = lienzo(w, w)
    for i in range(6):
        y = 74 + i * 47
        c.set_source_rgba(.05, .06, .09, .85); rect_redondo(c, 60, y, w - 120, 24, 12); c.fill(); c.set_source_rgba(1, 1, 1, .22); rect_redondo(c, 66, y + 23, w - 132, 5, 2); c.fill()
    return a_numpy(s)
def manometro():
    def f(c): circulo(c, C, C, 250); c.fill()
    def d(c):
        c.set_source_rgb(.10, .115, .16); circulo(c, C, C, 196); c.fill(); c.set_source_rgba(.95, .93, .86, .95); circulo(c, C, C, 176); c.fill(); c.set_source_rgb(.14, .16, .22); c.set_line_width(14)
        for i in range(9): a = PI * .80 + i * PI * 1.40 / 8; c.move_to(C + 150 * np.cos(a), C + 150 * np.sin(a)); c.line_to(C + 122 * np.cos(a), C + 122 * np.sin(a)); c.stroke()
        c.set_source_rgb(.88, .28, .20); c.set_line_width(22); c.arc(C, C, 138, PI * 1.85, PI * 2.20); c.stroke()
    b, br = pieza(E, E, f, 46, 16, .5, d); return encima(b, br, .8)
def aguja():
    b, _ = pieza(E, E, lambda c: (poligono(c, [(C - 20, C), (C, C - 130), (C + 20, C)]), c.fill(), circulo(c, C, C, 30), c.fill()), 30, 6, .3); return b
def puerta():
    w = 384
    def f(c): rect_redondo(c, 14, 14, w - 28, w - 28, 40); c.fill()
    def d(c):
        c.save(); rect_redondo(c, 40, 40, w - 80, w - 80, 20); c.clip()
        c.set_source_rgba(.22, .23, .29, .9)
        for i in range(-4, 9):
            poligono(c, [(i * 74, w), (i * 74 + 37, w), (i * 74 + 37 + w * .6, 0), (i * 74 + w * .6, 0)]); c.fill()
        c.restore()
    b, br = pieza(w, w, f, 34, 12, .50, d); return encima(b, br, .8)
def espejo():
    w = 384
    def f(c): rect_redondo(c, 14, 14, w - 28, w - 28, 40); c.fill()
    def d(c):
        g = cairo.LinearGradient(40, 40, w - 40, w - 40)
        for k, t in ((0, .62), (.24, 1), (.34, .70), (.52, .60), (.62, 1), (.70, .74), (1, .56)): g.add_color_stop_rgb(k, t, t, t)
        c.set_source(g); rect_redondo(c, 44, 44, w - 88, w - 88, 18); c.fill()
    b, br = pieza(w, w, f, 30, 12, .45, d); return encima(b, br, .8)
def particula():
    n = 128; y, x = np.mgrid[0:n, 0:n].astype(np.float32); r = np.hypot(x - 63.5, y - 63.5) / 63.5
    a = np.clip(1 - r, 0, 1) ** 2.2
    return np.concatenate([np.ones((n, n, 3), np.float32), a[..., None]], -1)
def aro_suave():
    n = 512; y, x = np.mgrid[0:n, 0:n].astype(np.float32); r = np.hypot(x - 255.5, y - 255.5) / 255.5
    a = np.exp(-((r - .86) / .035) ** 2) + .35 * np.exp(-((r - .80) / .10) ** 2) * (r < .86)
    return np.concatenate([np.ones((n, n, 3), np.float32), np.clip(a, 0, 1)[..., None]], -1)
def nota():
    b, br = pieza(E, E, lambda c: (circulo(c, C - 90, C + 190, 104), c.fill(), rect_redondo(c, C - 26, 140, 44, 440, 20), c.fill(), curva(c, [(C, 140), (C + 120, 200), (C + 200, 300), (C + 170, 380), (C + 120, 300), (C, 262)]), c.fill()), 60, 16, .4)
    return b


def solido(b, br, k=1.0): return encima(b, br, k) if br is not None else b


def generar():
    o = {}
    for n, f, cara, r in ECOS:
        b, br = pieza(E, E, f, r, 18, .52); o["Ecos/eco_" + n] = reducir(b, 384, 384)
        s, c = lienzo(E, E); cara(c); o["Ecos/cara_" + n] = reducir(encima(tenir(br, (1, 1, 1, .8)), a_numpy(s)), 384, 384)
    b, br = pieza(E, E, centinela, 70, 18, .50, det_centinela); o["Ecos/centinela"] = reducir(b, 384, 384)
    s, c = lienzo(E, E); cara_centinela(c); o["Ecos/cara_centinela"] = reducir(encima(tenir(br, (1, 1, 1, .8)), a_numpy(s)), 384, 384)
    for n, f, d, r, k in (("marco", boc_marco, det_marco, 46, 20), ("cono", boc_cono, det_cono, 300, 0), ("tapa", boc_tapa, None, 90, 10)):
        b, br = pieza(E, E, f, r, k, .5, d); o["Piezas/bocina_" + n] = reducir(solido(b, br, .9 if n != "cono" else 0), 384, 384)
    b, br = pieza(M, M, mot_base, 60, 20, .5, det_mot_base); o["Piezas/motor_base"] = reducir(solido(b, br, .8), 640, 640)
    b, br = pieza(M, M, mot_aspas, 46, 14, .5); o["Piezas/motor_aspas"] = reducir(solido(b, br, .8), 640, 640)
    b, br = pieza(M, M, nuc_petalos, 80, 18, .5, det_petalos); o["Piezas/nucleo_petalos"] = reducir(solido(b, br, .8), 640, 640)
    b, br = pieza(M, M, nuc_anillo, 30, 14, .45); o["Piezas/nucleo_anillo"] = reducir(solido(b, br, .8), 640, 640)
    o["Piezas/corazon"] = reducir(corazon(), 384, 384)
    b, br = pieza(E, E, sal_aro, 34, 14, .45); o["Piezas/salida_aro"] = reducir(solido(b, br, .8), 384, 384)
    b, br = pieza(E, E, sal_hoja, 40, 8, .4, det_hoja); o["Piezas/salida_hoja"] = reducir(solido(b, br, .6), 384, 384)
    o["Piezas/salida_espiral"] = reducir(espiral(), 384, 384)
    b, br = pieza(E, E, chispa, 90, 16, .35); o["Piezas/chispa"] = reducir(solido(b, br, .9), 256, 256)
    b, br = pieza(E, E, oido, 30, 14, .45); o["Piezas/oido"] = reducir(solido(b, br, .8), 256, 256)
    b, br = pieza(E, E, marca, 26, 16, .2); o["Piezas/marca"] = reducir(solido(b, br, .8), 256, 256)
    b, br = pieza(E, E, anillo_sel, 14, 10, .1); o["Piezas/anillo"] = reducir(b, 384, 384)
    b, br = pieza(E, E, flechas, 20, 12, .1); o["Piezas/flechas"] = reducir(b, 384, 384)
    o["Piezas/muro"] = reducir(muro(), 192, 192); o["Piezas/puerta"] = reducir(puerta(), 192, 192); o["Piezas/espejo"] = reducir(espejo(), 192, 192)
    o["Piezas/rejilla"] = reducir(rejilla(), 192, 192); o["Piezas/manometro"] = reducir(manometro(), 192, 192); o["Piezas/aguja"] = reducir(tenir(aguja(), (.8, .2, .15)), 192, 192)
    o["Piezas/particula"] = particula(); o["Piezas/onda"] = aro_suave(); o["Piezas/nota"] = reducir(nota(), 192, 192)
    return o


if __name__ == "__main__":
    o = generar()
    for k, v in o.items(): guardar(os.path.join(SAL, k + ".png"), v)
    print(len(o), "piezas")
