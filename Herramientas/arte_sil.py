"""Las piezas de Sil: cuerpos, antenas y miradas.

Cada pieza es una imagen de 512 x 512 dibujada en el mismo lugar del lienzo, así cualquier cuerpo
combina con cualquier antena y cualquier mirada. Las bases son grises y el juego las tiñe.
"""
import numpy as np
from artlib import *

G = 1024            # se dibuja al doble y se reduce
F = 512
CX = 512
SAL = os.path.join(ARTE, "Sil")


# ---------- cuerpos ----------
def gota(c):
    der = [(CX, 330), (CX + 74, 418), (CX + 168, 520), (CX + 226, 640), (CX + 214, 760), (CX + 128, 842), (CX, 862)]
    curva(c, espejo_x(der, CX)); c.fill()

def semilla(c):
    curva(c, [(CX - 40, 336), (CX + 96, 420), (CX + 206, 556), (CX + 222, 700), (CX + 140, 822), (CX - 10, 860),
              (CX - 160, 812), (CX - 222, 690), (CX - 196, 540), (CX - 120, 420)]); c.fill()

def luna(c):
    c.arc(CX, 618, 238, 0, 2 * np.pi); c.fill()

def nube(c):
    for x, y, r in [(CX - 130, 660, 132), (CX + 134, 668, 126), (CX, 560, 176), (CX - 70, 740, 128), (CX + 80, 742, 124), (CX, 720, 140)]:
        c.new_sub_path(); c.arc(x, y, r, 0, 2 * np.pi); c.fill()

def cristal(c):
    pts = [(CX, 338), (CX + 150, 440), (CX + 232, 610), (CX + 164, 790), (CX, 868), (CX - 164, 790), (CX - 232, 610), (CX - 150, 440)]
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; c.close_path()
    c.set_line_width(44); c.stroke_preserve(); c.fill()

def campana(c):
    der = [(CX, 356), (CX + 104, 382), (CX + 166, 480), (CX + 188, 640), (CX + 214, 744), (CX + 258, 806), (CX + 214, 836), (CX, 842)]
    curva(c, espejo_x(der, CX)); c.fill()
    c.arc(CX, 846, 46, 0, 2 * np.pi); c.fill()

def hongo(c):
    der = [(CX, 318), (CX + 160, 350), (CX + 270, 456), (CX + 262, 548), (CX + 170, 574), (CX, 578)]
    curva(c, espejo_x(der, CX)); c.fill()
    rect_redondo(c, CX - 190, 500, 380, 362, 150); c.fill()

def estrella(c):
    pts = []
    for i in range(10):
        a = -np.pi / 2 + i * np.pi / 5
        r = 268 if i % 2 == 0 else 176
        pts.append((CX + r * np.cos(a), 622 + r * np.sin(a)))
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; c.close_path()
    c.set_line_width(84); c.stroke_preserve(); c.fill()


# ---------- detalles que van pintados en la base ----------
def det_vacio(c):
    pass

def det_panza(c):
    g = cairo.RadialGradient(CX, 770, 10, CX, 760, 170)
    g.add_color_stop_rgba(0, 1, 1, 1, .50); g.add_color_stop_rgba(1, 1, 1, 1, 0)
    c.set_source(g); c.arc(CX, 760, 170, 0, 2 * np.pi); c.fill()

def det_cristal(c):
    c.set_line_width(7)
    P = [(CX, 338), (CX + 150, 440), (CX + 232, 610), (CX + 164, 790), (CX, 868), (CX - 164, 790), (CX - 232, 610), (CX - 150, 440)]
    I = [(CX, 470), (CX + 120, 560), (CX + 96, 726), (CX, 780), (CX - 96, 726), (CX - 120, 560)]
    tri = [(0, 1, 0, .92), (1, 2, 1, .66), (2, 3, 2, .50), (3, 4, 3, .42), (4, 5, 3, .55), (5, 6, 4, .72), (6, 7, 5, .95), (7, 0, 0, 1.0)]
    for a, b, k, t in tri:
        c.set_source_rgba(t, t, t, .75); c.move_to(*P[a]); c.line_to(*P[b]); c.line_to(*I[k]); c.close_path(); c.fill()
    c.set_source_rgba(.88, .88, .88, .85); c.move_to(*I[0]); [c.line_to(*p) for p in I[1:]]; c.close_path(); c.fill()

def det_hongo(c):
    g = cairo.LinearGradient(0, 562, 0, 640)
    g.add_color_stop_rgba(0, .26, .26, .30, .85); g.add_color_stop_rgba(1, .30, .30, .34, 0)
    c.set_source(g); c.rectangle(CX - 184, 566, 368, 80); c.fill()
    c.set_source_rgba(1, 1, 1, .95)
    for x, y, r in [(CX - 134, 430, 34), (CX + 14, 384, 28), (CX + 150, 452, 38), (CX - 196, 512, 22), (CX + 48, 500, 18)]:
        c.save(); c.translate(x, y); c.scale(1, .78); c.arc(0, 0, r, 0, 2 * np.pi); c.restore(); c.fill()

def det_campana(c):
    c.set_source_rgba(.45, .45, .5, .75); c.set_line_width(16)
    c.move_to(CX - 214, 778); c.curve_to(CX - 90, 800, CX + 90, 800, CX + 214, 778); c.stroke()

def det_luna(c):
    c.set_source_rgba(.60, .60, .66, .55)
    for x, y, r in [(CX + 120, 500, 34), (CX + 168, 610, 20), (CX - 150, 770, 26), (CX + 70, 806, 18)]:
        c.new_sub_path(); c.arc(x, y, r, 0, 2 * np.pi); c.fill()

CUERPOS = [("gota", gota, det_panza, 120), ("semilla", semilla, det_panza, 120), ("luna", luna, det_luna, 130),
           ("nube", nube, det_panza, 90), ("cristal", cristal, det_cristal, 60), ("campana", campana, det_campana, 110),
           ("hongo", hongo, det_hongo, 100), ("estrella", estrella, det_panza, 110)]


# ---------- antenas ----------
def diapason(c):
    c.set_line_width(38)
    c.move_to(CX, 392); c.line_to(CX, 300); c.stroke()
    c.move_to(CX - 78, 120); c.line_to(CX - 78, 212)
    c.curve_to(CX - 78, 320, CX + 78, 320, CX + 78, 212); c.line_to(CX + 78, 120); c.stroke()
    for s in (-1, 1):
        c.new_sub_path(); c.arc(CX + 78 * s, 112, 34, 0, 2 * np.pi); c.fill()

def hojas(c):
    for s in (-1, 1):
        curva(c, [(CX + 6 * s, 396), (CX + 60 * s, 300), (CX + 170 * s, 214), (CX + 268 * s, 196), (CX + 236 * s, 292), (CX + 130 * s, 372)]); c.fill()

def resortes(c):
    c.set_line_width(24)
    for s in (-1, 1):
        t = np.linspace(0, 1, 60)
        for i, k in enumerate(t):
            x = CX + s * (70 + 78 * k) + np.sin(k * np.pi * 6) * 30; y = 420 - 246 * k
            (c.move_to if i == 0 else c.line_to)(x, y)
        c.stroke()
        c.new_sub_path(); c.arc(CX + s * 150, 156, 46, 0, 2 * np.pi); c.fill()

def audifonos(c):
    c.set_line_width(40)
    c.arc(CX, 596, 262, np.pi * 1.06, np.pi * 1.94); c.stroke()
    for s in (-1, 1):
        rect_redondo(c, CX + s * 262 - 52, 520, 104, 190, 50); c.fill()

def corona(c):
    pts = [(CX - 150, 400), (CX - 190, 230), (CX - 92, 312), (CX, 176), (CX + 92, 312), (CX + 190, 230), (CX + 150, 400)]
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]
    c.curve_to(CX + 70, 366, CX - 70, 366, CX - 150, 400); c.close_path()
    c.set_line_width(26); c.stroke_preserve(); c.fill()
    for x, y in [(CX - 190, 226), (CX, 170), (CX + 190, 226)]:
        c.new_sub_path(); c.arc(x, y, 28, 0, 2 * np.pi); c.fill()

def pluma(c):
    curva(c, [(CX - 10, 398), (CX - 74, 300), (CX - 40, 190), (CX + 60, 110), (CX + 176, 92), (CX + 150, 190), (CX + 84, 300), (CX + 26, 390)]); c.fill()

def det_pluma(c):
    c.set_source_rgba(.35, .35, .4, .8); c.set_line_width(12)
    c.move_to(CX + 6, 380); c.curve_to(CX + 10, 280, CX + 60, 190, CX + 140, 126); c.stroke()

ANTENAS = [("diapason", diapason, None, 26), ("hojas", hojas, None, 46), ("resortes", resortes, None, 24),
           ("audifonos", audifonos, None, 34), ("corona", corona, None, 40), ("pluma", pluma, det_pluma, 46)]


# ---------- miradas ----------
OY = 628
def _ojo(c, x, y, rx, ry, col=(0.05, 0.06, 0.09)):
    c.save(); c.translate(x, y); c.scale(rx, ry); c.arc(0, 0, 1, 0, 2 * np.pi); c.restore(); c.set_source_rgb(*col); c.fill()

def curiosa(c):
    for s in (-1, 1):
        _ojo(c, CX + 88 * s, OY, 50, 66)
        _ojo(c, CX + 88 * s - 14, OY - 26, 18, 21, (1, 1, 1)); _ojo(c, CX + 88 * s + 16, OY + 28, 9, 10, (1, 1, 1))

def serena(c):
    for s in (-1, 1):
        x = CX + 88 * s
        c.save(); c.rectangle(x - 80, OY - 6, 160, 120); c.clip(); _ojo(c, x, OY, 52, 58); c.restore()
        c.set_source_rgb(0.05, 0.06, 0.09); c.set_line_width(17); c.move_to(x - 60, OY - 6); c.line_to(x + 60, OY - 6); c.stroke()
        _ojo(c, x - 14, OY + 16, 11, 11, (1, 1, 1))

def feliz(c):
    c.set_source_rgb(0.05, 0.06, 0.09); c.set_line_width(24)
    for s in (-1, 1):
        x = CX + 90 * s
        c.move_to(x - 52, OY + 22); c.curve_to(x - 34, OY - 48, x + 34, OY - 48, x + 52, OY + 22); c.stroke()

def valiente(c):
    for s in (-1, 1):
        x = CX + 88 * s
        c.save()
        c.move_to(x - 70 * s, OY - 22); c.line_to(x + 80 * s, OY - 74); c.line_to(x + 80 * s, OY + 90); c.line_to(x - 70 * s, OY + 90); c.close_path(); c.clip()
        _ojo(c, x, OY, 52, 62); _ojo(c, x - 12, OY + 2, 15, 16, (1, 1, 1)); c.restore()
        c.set_source_rgb(0.05, 0.06, 0.09); c.set_line_width(18); c.move_to(x - 62 * s, OY - 20); c.line_to(x + 62 * s, OY - 62); c.stroke()

def ciclope(c):
    _ojo(c, CX, OY, 116, 112); _ojo(c, CX, OY, 92, 88, (1, 1, 1)); _ojo(c, CX, OY + 4, 56, 56, (0.05, 0.06, 0.09)); _ojo(c, CX - 20, OY - 18, 18, 18, (1, 1, 1))

def visor(c):
    c.set_source_rgb(0.05, 0.06, 0.09); rect_redondo(c, CX - 176, OY - 62, 352, 124, 60); c.fill()
    g = cairo.LinearGradient(0, OY - 50, 0, OY + 50); g.add_color_stop_rgb(0, .10, .20, .26); g.add_color_stop_rgb(1, .05, .09, .13)
    c.set_source(g); rect_redondo(c, CX - 162, OY - 48, 324, 96, 46); c.fill()
    c.set_source_rgb(.45, 1, .85); c.set_line_width(13)
    xs = np.linspace(-126, 126, 80)
    for i, x in enumerate(xs):
        y = OY + np.sin(x / 252 * 2 * np.pi * 2.5) * 24 * np.exp(-(x / 90) ** 2)
        (c.move_to if i == 0 else c.line_to)(CX + x, y)
    c.stroke()

MIRADAS = [("curiosa", curiosa), ("serena", serena), ("feliz", feliz), ("valiente", valiente), ("ciclope", ciclope), ("visor", visor)]


def generar():
    out = {}
    for n, f, d, r in CUERPOS:
        b, br = pieza(G, G, f, r, 20, .50, d)
        out["cuerpo_" + n] = reducir(b, F, F); out["cuerpo_" + n + "_luz"] = reducir(br, F, F)
    for n, f, d, r in ANTENAS:
        b, br = pieza(G, G, f, r, 18, .42, d)
        out["antena_" + n] = reducir(b, F, F)
    for n, f in MIRADAS:
        s, c = lienzo(G, G); f(c); out["mirada_" + n] = reducir(a_numpy(s), F, F)
    return out


if __name__ == "__main__":
    o = generar()
    for k, v in o.items():
        guardar(os.path.join(SAL, k + ".png"), v)
    print(len(o), "piezas de Sil")
