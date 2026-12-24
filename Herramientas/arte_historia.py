"""Las láminas de la historia (inicio, intermedio y final), en capas dibujadas con cairo.

Miden 2000 x 900 para que llenen también los celulares largos. Las coordenadas van de 0 a 1600 y lo que sobra
a los lados (DX) es paisaje. Lo importante queda arriba de y = 690, porque abajo va el texto."""
from artlib import *
from arte_interfaz import pegar as _pegar, sil_armado, circ, poli
from arte_sil import generar as generar_sil
from arte_piezas import generar as generar_piezas

W, H = 2000, 900
DX = (W - 1600) // 2
XI, XF = -DX, 1600 + DX   # orillas izquierda y derecha
PI = np.pi
SAL = os.path.join(ARTE, "Historia")
CORAL, AMBAR, MENTA, MENTA2, NOCHE = hexc("FF6B4A"), hexc("FFC15E"), hexc("7CF0C8"), hexc("1C8F78"), hexc("0B0F1C")


def pegar(img, pieza, x, y, *a): return _pegar(img, pieza, x + DX, y, *a)

def capa(f):
    s, c = lienzo(W, H); c.translate(DX, 0); f(c); return a_numpy(s)

def fondo(arriba, abajo, medio=None):
    y = np.linspace(0, 1, H, dtype=np.float32)[:, None, None]
    a, b = np.array(hexc(arriba), np.float32), np.array(hexc(abajo), np.float32)
    if medio:
        m = np.array(hexc(medio), np.float32); g = np.where(y < .5, a + (m - a) * y * 2, m + (b - m) * (y * 2 - 1))
    else: g = a + (b - a) * y
    return np.repeat(g, W, 1).astype(np.float32)

def pon(img, ca, op=1.0): a = ca[..., 3:] * op; return img * (1 - a) + ca[..., :3] * a

def sumar(img, x, y, r, col, f=1.0, forma=1.0):
    """Luz redonda que se suma."""
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); d = np.hypot(xx - DX - x, (yy - y) * forma) / r
    return img + (np.exp(-d * d * 1.6) * f)[..., None] * np.array(col, np.float32)

def brillo(img, ca, s, f):
    """Resplandor de una capa: se desenfoca chiquito y se suma."""
    p = cv2.resize(np.concatenate([ca[..., :3] * ca[..., 3:], ca[..., 3:]], -1), (W // 4, H // 4), interpolation=cv2.INTER_AREA)
    p = cv2.GaussianBlur(p, (0, 0), s / 4); return img + cv2.resize(p[..., :3], (W, H), interpolation=cv2.INTER_LINEAR) * f

def estrellas(c, n, seed, hasta=.6):
    r = np.random.RandomState(seed)
    for _ in range(n): c.set_source_rgba(1, 1, 1, r.uniform(.15, .8)); circ(c, r.uniform(XI, XF), r.uniform(0, H * hasta), r.uniform(.8, 2.4)); c.fill()

def ciudad(c, base, seed, col, altos, ventana=None, prob=.45, ancho=(60, 130), azotea=True):
    r = np.random.RandomState(seed); x = XI - 30
    while x < XF + 30:
        w = r.uniform(*ancho); h = r.uniform(*altos); c.set_source_rgb(*col); y = base - h
        k = r.randint(0, 4)
        if k == 0: poli(c, [(x, base), (x, y + 26), (x + w * .5, y), (x + w, y + 26), (x + w, base)]); c.fill()
        else: rect_redondo(c, x, y, w, h + 40, 7 if k != 3 else 22); c.fill()
        if azotea:
            q = r.randint(0, 5); c.set_line_width(4)
            if q == 0: c.move_to(x + w * .5, y); c.line_to(x + w * .5, y - 54); c.stroke(); [(c.move_to(x + w * .5 - 14 + i * 3, y - 20 - i * 14), c.line_to(x + w * .5 + 14 - i * 3, y - 20 - i * 14), c.stroke()) for i in range(3)]
            elif q == 1: rect_redondo(c, x + w * .25, y - 30, w * .4, 26, 5); c.fill(); poli(c, [(x + w * .22, y - 30), (x + w * .45, y - 46), (x + w * .68, y - 30)]); c.fill()
            elif q == 2: poli(c, [(x + w * .3, y - 8), (x + w * .3, y - 24), (x + w * .62, y - 42), (x + w * .62, y + 8)]); c.fill()
        if ventana:
            for wy in np.arange(y + 20, base - 12, 24):
                for wx in np.arange(x + 12, x + w - 16, 20):
                    if r.uniform() < prob: c.set_source_rgba(*ventana, r.uniform(.45, 1)); rect_redondo(c, wx, wy, 9, 13, 2); c.fill()
        x += w + r.uniform(0, 12)

def ondas(c, x, y, radios, col, g=7, a0=-PI, a1=0, al=.9):
    for i, r in enumerate(radios): c.set_source_rgba(*col, al * (1 - i / (len(radios) + 1))); c.set_line_width(g * (1 - .5 * i / len(radios))); c.arc(x, y, r, a0, a1); c.stroke()

def puntos_ruido(img, cx, cy, rmin, col1, col2, paso=30, ani=0.0, fuerza=1.0, cresta=190.0):
    """La textura de ruido del juego: puntos que crecen con cada cresta que sale de (cx, cy)."""
    def f(c):
        for j in range(-1, int(H / (paso * .866)) + 2):
            for i in range(XI // paso - 1, XF // paso + 2):
                x, y = i * paso + (j % 2) * paso / 2, j * paso * .866; d = np.hypot(x - cx, y - cy)
                if d < rmin: continue
                k = (.5 + .5 * np.cos(2 * PI * (d / cresta) - ani)) ** 2.2; fa = min(1, (d - rmin) / 70); r = (.07 + .36 * k) * paso * fa
                if r < 1: continue
                m = k; c.set_source_rgba(col1[0] + (col2[0] - col1[0]) * m, col1[1] + (col2[1] - col1[1]) * m, col1[2] + (col2[2] - col1[2]) * m, (.35 + .6 * k) * fuerza); circ(c, x, y, r); c.fill()
    ca = capa(f); return brillo(pon(img, ca), ca, 26, .35)

def roca(c, seed, techo, piso, col):
    """Bordes de cueva arriba y abajo."""
    r = np.random.RandomState(seed); c.set_source_rgb(*col)
    p = [(XI - 20, -20)] + [(x, techo + r.uniform(-34, 34) + 50 * np.sin(x / 210 + seed)) for x in range(XI - 20, XF + 60, 70)] + [(XF + 20, -20)]; curva(c, p, False); c.close_path(); c.fill()
    p = [(XI - 20, H + 20)] + [(x, piso + r.uniform(-26, 26) + 30 * np.sin(x / 170 + seed * 2)) for x in range(XI - 20, XF + 60, 70)] + [(XF + 20, H + 20)]; curva(c, p, False); c.close_path(); c.fill()

def maquina(img, pz, x, y, t, on=1.0, giro=0, base="7E879C", aspas="C9553A"):
    img = pegar(img, tenir(pz["Piezas/motor_base"], hexc(base)), x, y, t); img = pegar(img, tenir(pz["Piezas/motor_aspas"], hexc(aspas)), x, y, t, giro)
    if on > 0: img = pegar(img, tenir(pz["Piezas/corazon"], hexc("FF8A4C")), x, y, t * .95, 0, on); img = pegar(img, tenir(pz["Piezas/corazon"], (1, .95, .8)), x, y, t * .4, 0, on)
    return img

def nucleo(img, pz, x, y, t, on=1.0, petalos="8A47B8", anillo="FF8A5C", luzc="FF4F6A"):
    img = pegar(img, tenir(pz["Piezas/nucleo_petalos"], hexc(petalos)), x, y, t); img = pegar(img, tenir(pz["Piezas/nucleo_anillo"], hexc(anillo)), x, y, t * .92, 25)
    if on > 0: img = pegar(img, tenir(pz["Piezas/corazon"], hexc(luzc)), x, y, t * 1.15, 0, on); img = pegar(img, tenir(pz["Piezas/corazon"], (1, .9, .85)), x, y, t * .46, 0, on)
    return img

def velo(img, f=.55):
    """Oscurece un poco abajo, donde va el texto, y las orillas."""
    y = np.linspace(0, 1, H, dtype=np.float32)[:, None, None]; x = np.linspace(-1, 1, W, dtype=np.float32)[None, :, None]
    return img * (1 - f * suave(.66, 1.0, y)) * (1 - .22 * np.abs(x) ** 3)


# ================================================================ inicio
def h1(S, P):
    i = fondo("0A0E22", "5A2036", "2A1840"); i = pon(i, capa(lambda c: estrellas(c, 130, 2, .45))); i = sumar(i, 1230, 170, 210, hexc("FFE3B0"), .34)
    i = pon(i, capa(lambda c: (c.set_source_rgb(*hexc("FFEFD2")), circ(c, 1230, 170, 62), c.fill())))
    i = pon(i, capa(lambda c: ciudad(c, 720, 5, hexc("2B1B40"), (150, 330), None)))
    fuentes = [(250, 430), (610, 330), (980, 420), (1370, 380)]
    o = capa(lambda c: [ondas(c, x, y, [44 + 46 * k for k in range(6)], CORAL if n % 2 else AMBAR, 8, -PI * .93, -PI * .07, .85) for n, (x, y) in enumerate(fuentes)]); i = brillo(pon(i, o), o, 22, .8)
    i = pon(i, capa(lambda c: ciudad(c, 800, 11, hexc("181330"), (170, 400), AMBAR, .40)))
    def bocinas(c):
        for n, (x, y) in enumerate(fuentes):
            c.set_source_rgb(*hexc("0C0B1C")); rect_redondo(c, x - 5, y, 10, 420, 4); c.fill()
            for s in (-1, 1): poli(c, [(x, y - 12), (x + s * 20, y - 16), (x + s * 50, y - 40), (x + s * 50, y + 30), (x + s * 20, y + 12), (x, y + 10)]); c.set_line_width(8); c.stroke_preserve(); c.fill()
            c.set_source_rgb(*CORAL); [(circ(c, x + s * 50, y - 5, 7), c.fill()) for s in (-1, 1)]
    i = pon(i, capa(bocinas)); i = pon(i, capa(lambda c: ciudad(c, 905, 23, hexc("0C0B1C"), (70, 210), hexc("FF9A6B"), .30, (80, 170))))
    return velo(i, .5)

def h2(S, P):
    i = fondo("1A1230", "120A14", "2C1424")
    i = pon(i, capa(lambda c: ciudad(c, 156, 31, hexc("0D0B1C"), (50, 140), AMBAR, .45, (44, 92))))
    def tierra(c):
        cols = ["33222F", "2A1A28", "221421", "1A0F19"]; r = np.random.RandomState(4)
        for n, y0 in enumerate((150, 270, 410, 580)):
            c.set_source_rgb(*hexc(cols[n])); p = [(XI - 20, H + 20)] + [(x, y0 + 16 * np.sin(x / 130 + n * 2) + r.uniform(-7, 7)) for x in range(XI - 20, XF + 80, 80)] + [(XF + 20, H + 20)]; curva(c, p, False); c.close_path(); c.fill()
        for _ in range(88): x, y = r.uniform(XI, XF), r.uniform(195, 880); c.set_source_rgba(1, .8, .75, r.uniform(.03, .09)); c.save(); c.translate(x, y); c.rotate(r.uniform(-.5, .5)); rect_redondo(c, -26, -12, r.uniform(20, 60), r.uniform(12, 26), 9); c.restore(); c.fill()
        c.set_line_width(24)
        for x, y in ((150, 300), (1450, 340), (400, 220), (1210, 230)): c.set_source_rgb(*hexc("4A4254")); c.move_to(x, 155); c.line_to(x, y); c.line_to(800, y + 130); c.stroke()
    i = pon(i, capa(tierra)); i = sumar(i, 800, 455, 520, hexc("FF5A2C"), .42); i = sumar(i, 800, 455, 230, hexc("FFB060"), .30)
    o = capa(lambda c: ondas(c, 800, 455, [246 + 58 * k for k in range(9)], CORAL, 11, 0, 2 * PI, .8)); i = brillo(pon(i, o), o, 26, .8)
    def grietas(c):
        r = np.random.RandomState(8); c.set_source_rgba(1, .72, .36, .85)
        for a in np.linspace(0, 2 * PI, 13)[:-1]:
            x, y = 800 + 234 * np.cos(a), 455 + 234 * np.sin(a); c.set_line_width(7); c.move_to(x, y)
            for k in range(3): a2 = a + r.uniform(-.5, .5); x += 46 * np.cos(a2); y += 46 * np.sin(a2); c.line_to(x, y)
            c.stroke()
    g = capa(grietas); i = brillo(pon(i, g), g, 16, .9); i = maquina(i, P, 800, 455, 450, 1.0, 12); return velo(i, .42)

def _cueva(S, P, bur, tam, mir, seed, giro, ani, fuerza, oscuro="150B14"):
    i = fondo("2A0F1C", "1C0A16", "3A1420"); cx, cy = 800, 392
    i = puntos_ruido(i, cx, cy, bur * .96, hexc("7A2A2A"), hexc("FF9A5A"), 32, ani, fuerza); i = pon(i, capa(lambda c: roca(c, seed, 56, 742, hexc(oscuro))))
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); d = np.hypot(xx - DX - cx, yy - cy) / bur; m = suave(1.0, .985, d); c1, c2, c3 = np.array(hexc("C9FFEC")), np.array(hexc("3FC79E")), np.array(hexc("0D4A46"))
    q = np.clip(d, 0, 1)[..., None]; col = np.where(q < .5, c1 + (c2 - c1) * q * 2, c2 + (c3 - c2) * (q * 2 - 1)); i = i * (1 - m[..., None]) + col * m[..., None]
    o = capa(lambda c: (c.set_source_rgb(*hexc("D8FFF2")), c.set_line_width(6), circ(c, cx, cy, bur), c.stroke())); i = brillo(pon(i, o), o, 24, 1.0)
    i = pon(i, capa(lambda c: (c.set_source_rgba(0, .12, .12, .35), c.save(), c.translate(cx, cy + tam * .37), c.scale(1, .24), circ(c, 0, 0, tam * .24), c.restore(), c.fill())))
    return pegar(i, sil_armado(S, mirada=mir), cx, cy - tam * .05, tam, giro)

def h3(S, P): return velo(_cueva(S, P, 272, 372, "feliz", 3, 0, 0, .75), .5)
def h4(S, P):
    i = _cueva(S, P, 176, 300, "curiosa", 3, 6, 1.6, 1.25, "1E0A10"); o = capa(lambda c: [ondas(c, 800, 392, [214 + 42 * k for k in range(5)], AMBAR, 10, a - .34, a + .34, .9) for a in np.linspace(0, 2 * PI, 7)[:-1]])
    return velo(brillo(pon(i, o), o, 20, .8), .5)

def campo_real(em, tema, t, vw=16.0 * W / 1600, fase=0):
    """El campo del juego de verdad, con las mismas cuentas."""
    X, Y = np.meshgrid((np.arange(W, dtype=np.float32) + .5) / W * vw - vw / 2, vw * H / W / 2 - (np.arange(H, dtype=np.float32) + .5) / W * vw); sr = np.zeros_like(X); si = np.zeros_like(X)
    for x, y, h, p in em:
        a = 2 * PI * .35 * h * t + p * PI / 4 - 2 * PI * h / 6 * np.hypot(X - x, Y - y); sr += np.cos(a); si += np.sin(a)
    e = np.hypot(sr, si) / len(em); an = np.arctan2(si, sr); px = vw / W; gy, gx = np.gradient(e, px); g = np.hypot(gx, gy) + 1e-4; d = (e - .45) / g
    core, node, deep, edge = [np.array(hexc(k), np.float32) for k in tema[:4]]; mix = lambda a, b, k: a + (b - a) * k[..., None]
    q = np.clip(e / .45, 0, 1); c = mix(np.broadcast_to(core, X.shape + (3,)), node, suave(0, .42, q)); c = mix(c, deep, suave(.5, .62, q)); c = mix(c, edge, suave(.62, 1, q))
    n = np.clip((e - .45) / .55, 0, 1); cr = .5 + .5 * np.cos(an); dark, mid, hot, crest = [np.array(hexc(k), np.float32) for k in tema[4:8]]; b = mix(np.broadcast_to(dark, X.shape + (3,)), mid, (.18 + .55 * n) * (.55 + .45 * cr))
    s = .25; ux = (X * .866 + Y * .5) / s; uy = (-X * .5 + Y * .866) / s; ro = np.floor(uy); ox = ux + .5 * (ro % 2); fx = ox - np.floor(ox) - .5; fy = uy - ro - .5; rad = (.10 + .34 * cr ** 3) * suave(0, .22, n) + .02
    dot = np.clip((rad - np.hypot(fx, fy)) / (px / s) + .5, 0, 1); b = b + (mix(np.broadcast_to(hot, X.shape + (3,)), crest, cr ** 3 * n) - b) * (dot * (.35 + .65 * cr))[..., None]
    o = np.where((e < .45)[..., None], c, b); li = np.array(hexc(tema[8]), np.float32); gl = np.exp(-np.abs(d) / .09) * .55 + np.exp(-np.abs(d) / .3) * .22; o = o + li * gl[..., None] * .55; ln = np.clip(2.2 - np.abs(d) / px, 0, 1); return o + (li - o) * (ln * .95)[..., None]

TEMA0 = ["BEFFE4", "46D0A6", "0E5C54", "103438", "260C12", "962E1C", "FF843C", "FFD88C", "B0FFE4"]
def bocina(img, P, x, y, t, col="FFC857", cono="4FA3FF"):
    img = pegar(img, tenir(P["Piezas/bocina_marco"], hexc(col)), x, y, t); img = pegar(img, tenir(P["Piezas/bocina_cono"], hexc(cono)), x, y, t); return pegar(img, P["Piezas/bocina_tapa"], x, y, t)
def h5(S, P):
    i = campo_real([(-5.6, 2.2, 1, 0), (5.6, 2.2, 1, 4)], TEMA0, .3).astype(np.float32); esc = 100
    for x, y in ((-5.6, 2.2), (5.6, 2.2)): i = bocina(i, P, 800 + x * esc, H / 2 - y * esc, 230)
    i = sumar(i, 800, 420, 170, hexc("E8FFF6"), .35); return velo(pegar(i, sil_armado(S), 800, 410, 330), .5)

def h6(S, P):
    i = fondo("0C1020", "5A1420", "1C0F22"); i = sumar(i, 800, 800, 620, hexc("FF5A2C"), .75, 1.2); i = sumar(i, 800, 600, 250, hexc("FFC070"), .5)
    def pozo(c):
        r = np.random.RandomState(6)
        for n, (col, sep) in enumerate((("2E1626", 420), ("1E0F1E", 540), ("110914", 680))):
            c.set_source_rgb(*hexc(col))
            for s in (-1, 1): p = [(800 + s * 1000, -30)] + [(800 + s * (sep - y * .16 + r.uniform(-34, 34)), y) for y in range(-30, H + 80, 74)] + [(800 + s * 1000, H + 40)]; curva(c, p, False); c.close_path(); c.fill()
    i = pon(i, capa(pozo)); cam = [(600, 246), (980, 302), (650, 366), (926, 424), (722, 474), (822, 508)]
    def camino(c):
        for g, a, col in ((44, .22, MENTA2), (24, .9, hexc("46D0A6")), (8, 1, hexc("E2FFF5"))): c.set_source_rgba(*col, a); c.set_line_width(g); curva(c, cam, False); c.stroke()
        for k, (x, y) in enumerate(cam): c.set_source_rgb(*hexc("E2FFF5")); c.save(); c.translate(x, y); c.scale(1, .42); circ(c, 0, 0, 52 - k * 6); c.restore(); c.fill()
    o = capa(camino); i = brillo(pon(i, o), o, 26, .9); i = maquina(i, P, 800, 572, 196, .9, 20); return velo(pegar(i, sil_armado(S, mirada="valiente"), 600, 148, 230, -4), .34)

# ================================================================ intermedio
def h7(S, P):
    i = fondo("0D1722", "0A0E16", "12202A"); i = sumar(i, 800, 380, 620, hexc("2A8F80"), .32); i = pon(i, capa(lambda c: roca(c, 5, 40, 664, hexc("070B12"))))
    i = maquina(i, P, 780, 324, 500, 0, 12, "5B6678", "4E5768")
    def vapor(c):
        r = np.random.RandomState(3)
        for _ in range(26): c.set_source_rgba(.8, 1, .95, r.uniform(.03, .09)); circ(c, r.uniform(520, 1080), r.uniform(70, 330), r.uniform(24, 70)); c.fill()
    i = pon(i, capa(vapor))
    def grieta(c): poli(c, [(540, 654), (630, 640), (686, 660), (770, 636), (850, 662), (930, 642), (1030, 654), (960, 680), (880, 669), (780, 688), (680, 675), (600, 682)]); c.set_source_rgb(1, .25, .36); c.fill()
    g = capa(grieta); i = brillo(pon(i, g), g, 40, 1.9); return velo(pegar(i, sil_armado(S), 1190, 520, 272, 5), .30)

def h8(S, P):
    i = fondo("180A26", "2A0A24", "3A0E38"); i = sumar(i, 760, 372, 560, hexc("FF3F6A"), .5); o = capa(lambda c: (ondas(c, 760, 372, [272 + 62 * k for k in range(8)], hexc("FF5C8A"), 10, 0, 2 * PI, .75), ondas(c, 1250, 540, [120 + 40 * k for k in range(5)], AMBAR, 8, 0, 2 * PI, .7)))
    i = brillo(pon(i, o), o, 26, .8); i = pon(i, capa(lambda c: roca(c, 9, 40, 742, hexc("0E0614")))); i = nucleo(i, P, 760, 372, 540); i = nucleo(i, P, 1250, 540, 220, 1, "B0568A", "FFC15E", "FFA04A")
    return velo(pegar(i, sil_armado(S, mirada="valiente"), 280, 566, 262, 4), .34)

# ================================================================ final
def h9(S, P):
    i = fondo("081820", "0A141C", "0E2A30"); i = sumar(i, 800, 380, 640, hexc("35C9A4"), .40); i = pon(i, capa(lambda c: roca(c, 9, 40, 730, hexc("060D14")))); i = nucleo(i, P, 800, 296, 440, 0, "3E4A63", "5C6A84")
    i = pegar(i, tenir(P["Piezas/corazon"], hexc("7CF0C8")), 800, 296, 310, 0, .85); def_ = np.random.RandomState(5)
    m = capa(lambda c: [(c.set_source_rgba(*MENTA, def_.uniform(.25, .9)), circ(c, def_.uniform(0, 1600), def_.uniform(60, 680), def_.uniform(2, 6)), c.fill()) for _ in range(90)]); i = brillo(pon(i, m), m, 12, .8)
    return velo(pegar(i, sil_armado(S, mirada="feliz"), 800, 590, 236), .3)

def h10(S, P):
    i = fondo("101C34", "24405A", "182C48"); i = pon(i, capa(lambda c: ciudad(c, 600, 5, hexc("1B2F4A"), (150, 330)))); i = pon(i, capa(lambda c: ciudad(c, 680, 11, hexc("122238"), (170, 400), hexc("FFE2A0"), .62)))
    r = np.random.RandomState(12)
    def lluvia(c):
        for _ in range(650): x, y = r.uniform(XI - 60, XF), r.uniform(-40, H); c.set_source_rgba(.75, .95, 1, r.uniform(.10, .42)); c.set_line_width(r.uniform(1.2, 2.6)); L = r.uniform(18, 46); c.move_to(x, y); c.line_to(x + L * .22, y + L); c.stroke()
    i = pon(i, capa(lluvia)); i = pon(i, capa(lambda c: (c.set_source_rgb(*hexc("0A1424")), c.rectangle(XI, 612, W, 300), c.fill())))
    def gente(c):
        for n, (x, s, col) in enumerate(((250, 1.15, "FF7A59"), (450, .97, "FFC857"), (560, 1.04, "7CF0C8"), (900, 1.2, "B79CFF"), (1180, 1.0, "FF8FB1"), (1320, 1.13, "8BD3FF"))):
            c.save(); c.translate(x, 676); c.scale(s, s); c.set_source_rgb(*hexc("060C18")); rect_redondo(c, -20, -92, 40, 104, 18); c.fill(); circ(c, 0, -112, 20); c.fill(); c.set_line_width(5); c.move_to(26, -70); c.line_to(26, -168); c.stroke()
            c.set_source_rgb(*hexc(col)); c.move_to(-54, -150); c.curve_to(-40, -224, 92, -224, 106, -150); c.curve_to(80, -164, 52, -164, 26, -150); c.curve_to(0, -164, -28, -164, -54, -150); c.close_path(); c.fill(); c.restore()
    i = pon(i, capa(gente)); refl = capa(lambda c: [(c.set_source_rgba(*hexc("FFE2A0"), r.uniform(.05, .22)), rect_redondo(c, r.uniform(XI, XF), r.uniform(690, 890), r.uniform(20, 120), 4, 2), c.fill()) for _ in range(120)]); return velo(pon(i, refl), .2)

def h11(S, P):
    i = fondo("0A1226", "173A52", "10243E"); i = pon(i, capa(lambda c: estrellas(c, 220, 9, .62))); yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); xx -= DX
    for k, (y0, a, col, f) in enumerate(((210, 60, "46D0A6", .55), (300, 46, "7CF0C8", .42), (136, 40, "3FA0C8", .34))):
        c0 = y0 + a * np.sin(xx / 230 + k * 1.7) + 18 * np.sin(xx / 90 + k); d = yy - c0; v = np.where(d < 0, np.exp(-(d / 74) ** 2), np.exp(-(d / 15) ** 2)); i = i + (v * f)[..., None] * np.array(hexc(col), np.float32)
    i = pon(i, capa(lambda c: ciudad(c, 800, 41, hexc("0E1C30"), (90, 260), hexc("FFE2A0"), .30))); i = pon(i, capa(lambda c: (c.set_source_rgb(*hexc("070E1A")), rect_redondo(c, 560, 622, 480, 320, 20), c.fill(), rect_redondo(c, 530, 606, 540, 40, 12), c.fill())))
    i = sumar(i, 800, 520, 230, hexc("7CF0C8"), .22); return velo(pegar(i, sil_armado(S, mirada="feliz"), 800, 470, 350), .28)

LAMINAS = [("inicio_1", h1), ("inicio_2", h2), ("inicio_3", h3), ("inicio_4", h4), ("inicio_5", h5), ("inicio_6", h6), ("medio_1", h7), ("medio_2", h8), ("final_1", h9), ("final_2", h10), ("final_3", h11)]


if __name__ == "__main__":
    S, P = generar_sil(), generar_piezas(); os.makedirs(SAL, exist_ok=True)
    for n, f in LAMINAS:
        img = (np.clip(f(S, P), 0, 1) * 255 + .5).astype(np.uint8); cv2.imwrite(os.path.join(SAL, n + ".jpg"), img[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 90])
    print(len(LAMINAS), "láminas")
