"""Íconos, botones, paneles, sellos, logo e ícono de la app."""
from artlib import *
from arte_sil import generar as generar_sil

SAL = os.path.join(ARTE, "UI")
PI = np.pi
N = 256; H = 128      # los íconos se dibujan en 256 y se guardan en 160


def circ(c, x, y, r): c.new_sub_path(); c.arc(x, y, r, 0, 2 * PI)
def poli(c, pts, cerrar=True):
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]
    if cerrar: c.close_path()
def relleno(c, j=14): c.set_line_width(j); c.stroke_preserve(); c.fill()
def onda(c, x0, x1, y, amp, ciclos, fase=0.0, n=90):
    for i in range(n + 1):
        t = i / n; x = x0 + (x1 - x0) * t; v = y - amp * np.sin(2 * PI * ciclos * t + fase)
        (c.move_to if i == 0 else c.line_to)(x, v)


# ---------------------------------------------------------------- glifos blancos
def i_jugar(c): poli(c, [(88, 58), (204, 128), (88, 198)]); relleno(c, 26)
def i_pausa(c):
    for x in (78, 142): rect_redondo(c, x, 56, 38, 144, 16); c.fill()
def i_reiniciar(c):
    c.set_line_width(26); c.arc(H, H + 4, 66, -.62 * PI + .55, 1.42 * PI); c.stroke()
    poli(c, [(H + 6, 34), (H + 6, 96), (H + 62, 60)]); relleno(c, 12)
def i_casa(c):
    poli(c, [(128, 46), (212, 118), (44, 118)]); relleno(c, 18); rect_redondo(c, 74, 112, 108, 92, 14); c.fill()
    c.set_operator(cairo.OPERATOR_CLEAR); rect_redondo(c, 110, 146, 36, 62, 12); c.fill(); c.set_operator(cairo.OPERATOR_OVER)
def i_opciones(c):
    for i in range(8):
        c.save(); c.translate(H, H); c.rotate(i * PI / 4); rect_redondo(c, -17, -96, 34, 50, 9); c.fill(); c.restore()
    circ(c, H, H, 68); c.fill(); c.set_operator(cairo.OPERATOR_CLEAR); circ(c, H, H, 28); c.fill(); c.set_operator(cairo.OPERATOR_OVER)
def i_bitacora(c):
    for s in (-1, 1):
        c.move_to(H + s * 7, 74); c.curve_to(H + s * 40, 50, H + s * 70, 54, H + s * 94, 64); c.line_to(H + s * 94, 190); c.curve_to(H + s * 66, 178, H + s * 38, 178, H + s * 7, 198); c.close_path(); relleno(c, 8)
    c.set_operator(cairo.OPERATOR_CLEAR); c.set_line_width(10); onda(c, 50, 104, 122, 13, 1); c.stroke(); c.move_to(152, 122); c.line_to(206, 122); c.stroke(); c.set_operator(cairo.OPERATOR_OVER)
def i_mente(c):
    P = lambda r: [(H + r * np.cos(-PI / 2 + i * PI / 3), H + r * np.sin(-PI / 2 + i * PI / 3)) for i in range(6)]
    c.set_line_width(12); poli(c, P(96)); c.stroke()
    v = [.86, .6, .78, .5, .9, .64]; q = P(96); poli(c, [(H + (x - H) * k, H + (y - H) * k) for (x, y), k in zip(q, v)]); relleno(c, 10)
def i_taller(c):
    c.save(); c.translate(H, H); c.rotate(PI / 4); rect_redondo(c, -15, -108, 30, 118, 13); c.fill(); poli(c, [(-24, 18), (24, 18), (17, 52), (-17, 52)]); relleno(c, 6)
    curva(c, [(-26, 62), (26, 62), (30, 92), (0, 128), (-30, 92)]); c.fill(); c.restore()
    c.set_line_width(20); c.arc(H, H, 98, PI * 1.12, PI * 1.42); c.stroke(); c.arc(H, H, 98, PI * .08, PI * .40); c.stroke()
def i_calendario(c):
    rect_redondo(c, 46, 58, 164, 150, 24); c.fill()
    for x in (88, 168): rect_redondo(c, x - 9, 36, 18, 44, 9); c.fill()
    c.set_operator(cairo.OPERATOR_CLEAR); rect_redondo(c, 62, 96, 132, 96, 12); c.fill(); c.set_operator(cairo.OPERATOR_OVER)
    c.set_line_width(20); c.move_to(96, 144); c.line_to(120, 168); c.line_to(164, 120); c.stroke()
def i_copia(c):
    c.set_line_width(30); onda(c, 44, 212, 166, 30, 1); c.stroke()
    c.set_line_width(12); c.set_dash([4, 24])
    onda(c, 44, 212, 74, 30, 1); c.stroke(); onda(c, 44, 212, 112, 30, 1); c.stroke(); c.set_dash([])
def i_ojo(c):
    c.move_to(30, 128); c.curve_to(70, 62, 186, 62, 226, 128); c.curve_to(186, 194, 70, 194, 30, 128); c.close_path(); relleno(c, 8)
    c.set_operator(cairo.OPERATOR_CLEAR); circ(c, H, H, 42); c.fill(); c.set_operator(cairo.OPERATOR_OVER); circ(c, H, H, 24); c.fill()
def i_adivina(c):
    c.set_line_width(15)
    for r in (52, 104): c.arc(40, 208, r, -PI / 2, 0); c.stroke(); c.arc(216, 208, r, PI, 1.5 * PI); c.stroke()
    circ(c, 40, 208, 17); c.fill(); circ(c, 216, 208, 17); c.fill()
    c.set_line_width(17); circ(c, H, 88, 48); c.stroke(); circ(c, H, 88, 17); c.fill()
def i_marea(c):
    c.move_to(34, 196); c.curve_to(34, 90, 120, 34, 196, 72); c.curve_to(226, 90, 226, 134, 190, 138); c.curve_to(204, 112, 176, 96, 154, 112); c.curve_to(126, 134, 140, 196, 222, 196); c.close_path(); relleno(c, 12)
def i_candado(c):
    c.set_line_width(24); c.arc(H, 104, 42, PI, 0); c.line_to(H + 42, 134); c.move_to(H - 42, 104); c.line_to(H - 42, 134); c.stroke()
    rect_redondo(c, 62, 118, 132, 96, 24); c.fill(); c.set_operator(cairo.OPERATOR_CLEAR); circ(c, H, 156, 14); c.fill(); rect_redondo(c, H - 7, 156, 14, 34, 7); c.fill(); c.set_operator(cairo.OPERATOR_OVER)
def i_izq(c): c.set_line_width(34); poli(c, [(156, 60), (88, 128), (156, 196)], False); c.stroke()
def i_der(c): c.set_line_width(34); poli(c, [(100, 60), (168, 128), (100, 196)], False); c.stroke()
def i_cerrar(c): c.set_line_width(34); c.move_to(76, 76); c.line_to(180, 180); c.move_to(180, 76); c.line_to(76, 180); c.stroke()
def i_ok(c): c.set_line_width(36); poli(c, [(62, 134), (110, 182), (198, 78)], False); c.stroke()
def i_sonido(c):
    poli(c, [(46, 104), (84, 104), (132, 62), (132, 194), (84, 152), (46, 152)]); relleno(c, 12); c.set_line_width(18)
    for r in (44, 82): c.arc(136, 128, r, -.72, .72); c.stroke()
def i_musica(c):
    circ(c, 84, 184, 32); c.fill(); circ(c, 184, 164, 32); c.fill(); c.set_line_width(18); c.move_to(108, 184); c.line_to(108, 68); c.move_to(208, 164); c.line_to(208, 48); c.stroke()
    poli(c, [(108, 62), (208, 42), (208, 78), (108, 98)]); relleno(c, 10)
def i_vibrar(c):
    rect_redondo(c, 88, 48, 80, 160, 18); c.fill(); c.set_line_width(15)
    for s in (-1, 1):
        for d in (62, 90): c.move_to(H + s * d, 128 - 34 + (d - 62)); c.line_to(H + s * d, 128 + 34 - (d - 62)); c.stroke()
def i_pista(c):
    circ(c, H, 108, 62); c.fill(); rect_redondo(c, 98, 152, 60, 40, 10); c.fill(); rect_redondo(c, 104, 202, 48, 18, 9); c.fill()
    c.set_operator(cairo.OPERATOR_CLEAR); c.set_line_width(12); poli(c, [(108, 104), (128, 124), (148, 104)], False); c.stroke(); c.move_to(128, 124); c.line_to(128, 160); c.stroke(); c.set_operator(cairo.OPERATOR_OVER)
def i_historia(c):
    c.set_line_width(20); c.move_to(56, 60); c.curve_to(150, 74, 60, 120, 128, 128); c.curve_to(196, 136, 106, 184, 200, 196); c.stroke()
    circ(c, 56, 60, 24); c.fill(); circ(c, 128, 128, 20); c.fill(); circ(c, 200, 196, 28); c.fill()
def i_trofeo(c):
    c.move_to(76, 50); c.line_to(180, 50); c.line_to(174, 110); c.curve_to(168, 150, 88, 150, 82, 110); c.close_path(); relleno(c, 12); c.set_line_width(14)
    c.arc(74, 82, 28, PI * .5, PI * 1.5); c.stroke(); c.arc(182, 82, 28, -PI * .5, PI * .5); c.stroke()
    rect_redondo(c, 118, 136, 20, 46, 6); c.fill(); rect_redondo(c, 82, 180, 92, 26, 12); c.fill()
def i_salir(c):
    c.set_line_width(20); c.move_to(128, 56); c.line_to(66, 56); c.line_to(66, 200); c.line_to(128, 200); c.stroke(); c.set_line_width(24); c.move_to(112, 128); c.line_to(200, 128); c.stroke(); poli(c, [(168, 88), (208, 128), (168, 168)], False); c.stroke()
def i_info(c): circ(c, H, 66, 20); c.fill(); rect_redondo(c, H - 18, 102, 36, 104, 18); c.fill()
def i_mano(c):
    rect_redondo(c, 104, 44, 34, 130, 17); c.fill(); rect_redondo(c, 72, 120, 128, 92, 40); c.fill()
    for x in (138, 168): rect_redondo(c, x, 100, 32, 60, 16); c.fill()
    c.set_line_width(12); c.arc(121, 60, 42, PI * 1.05, PI * 1.95); c.stroke()
def i_fase(c, s):
    c.set_line_width(26)
    if s > 0: c.arc(H, H, 72, -PI * .85, PI * .45); c.stroke(); a = PI * .45
    else: c.arc_negative(H, H, 72, -PI * .15, PI * .55); c.stroke(); a = PI * .55
    x, y = H + 72 * np.cos(a), H + 72 * np.sin(a)
    c.save(); c.translate(x, y); c.rotate(a + (PI / 2 if s > 0 else -PI / 2)); poli(c, [(40, 0), (-12, -34), (-12, 34)]); relleno(c, 10); c.restore()
    circ(c, H, H, 18); c.fill()
def tono(n):
    def f(c): c.set_line_width(24 if n < 4 else 20); onda(c, 40, 216, 112, 50, n * .5 + .5 if n > 1 else 1); c.stroke(); [circ(c, H + (i - (n - 1) / 2) * 34, 204, 12) or c.fill() for i in range(n)]
    return f
# habilidades
def h_espacial(c):
    c.set_line_width(16); P = [(H + 92 * np.cos(-PI / 2 + i * PI / 3), H + 92 * np.sin(-PI / 2 + i * PI / 3)) for i in range(6)]
    poli(c, P); c.stroke(); [(c.move_to(H, H), c.line_to(*P[i]), c.stroke()) for i in (1, 3, 5)]
    poli(c, [(H, H), P[5], P[4], P[3]]); c.fill()
def h_planeacion(c):
    c.set_line_width(15); c.set_dash([2, 25]); poli(c, [(48, 196), (104, 130), (146, 168), (196, 84)], False); c.stroke(); c.set_dash([])
    [(circ(c, x, y, 21), c.fill()) for x, y in ((48, 196), (104, 130), (146, 168))]
    rect_redondo(c, 186, 40, 14, 92, 7); c.fill(); poli(c, [(200, 46), (240, 66), (200, 88)]); relleno(c, 8)
def h_memoria(c):
    on = {(0, 0), (1, 1), (2, 1), (1, 2)}
    for j in range(3):
        for i in range(3):
            x, y = 44 + i * 60, 44 + j * 60
            if (i, j) in on: rect_redondo(c, x, y, 48, 48, 12); c.fill()
            else: c.set_line_width(10); rect_redondo(c, x + 5, y + 5, 38, 38, 9); c.stroke()
def h_ritmo(c): c.set_line_width(20); poli(c, [(28, 134), (74, 134), (98, 74), (128, 194), (154, 96), (172, 134), (228, 134)], False); c.stroke()
def h_flexibilidad(c):
    c.set_line_width(22)
    c.move_to(50, 92); c.curve_to(110, 92, 146, 168, 196, 168); c.stroke(); c.move_to(50, 168); c.curve_to(110, 168, 146, 92, 196, 92); c.stroke()
    for y in (92, 168): poli(c, [(222, y), (182, y - 28), (182, y + 28)]); relleno(c, 10)
def h_reflejos(c): poli(c, [(146, 28), (62, 146), (122, 146), (104, 228), (196, 104), (134, 104)]); relleno(c, 14)

GLIFOS = dict(jugar=i_jugar, pausa=i_pausa, reiniciar=i_reiniciar, casa=i_casa, opciones=i_opciones, bitacora=i_bitacora, mente=i_mente, taller=i_taller,
              calendario=i_calendario, copia=i_copia, ojo=i_ojo, adivina=i_adivina, marea=i_marea, candado=i_candado, izq=i_izq, der=i_der, cerrar=i_cerrar, ok=i_ok,
              sonido=i_sonido, musica=i_musica, vibrar=i_vibrar, pista=i_pista, historia=i_historia, trofeo=i_trofeo, salir=i_salir, info=i_info, mano=i_mano,
              fase_mas=lambda c: i_fase(c, 1), fase_menos=lambda c: i_fase(c, -1), tono_1=tono(1), tono_2=tono(2), tono_3=tono(3), tono_4=tono(4),
              hab_espacial=h_espacial, hab_planeacion=h_planeacion, hab_memoria=h_memoria, hab_ritmo=h_ritmo, hab_flexibilidad=h_flexibilidad, hab_reflejos=h_reflejos)


# ---------------------------------------------------------------- cajas para estirar (nueve partes)
def caja(w, r, borde=0, relieve=0, grad=(1.0, .90), trazo=.0):
    """Rectángulo redondeado blanco. relieve: canto de abajo más oscuro, como tecla."""
    s, c = lienzo(w, w)
    if relieve:
        c.set_source_rgb(.60, .60, .66); rect_redondo(c, borde, borde, w - 2 * borde, w - 2 * borde, r); c.fill()
    g = cairo.LinearGradient(0, borde, 0, w - borde - relieve); g.add_color_stop_rgb(0, *(grad[0],) * 3); g.add_color_stop_rgb(1, *(grad[1],) * 3)
    c.set_source(g); rect_redondo(c, borde, borde, w - 2 * borde, w - 2 * borde - relieve, r); c.fill()
    if trazo > 0:
        c.set_source_rgba(1, 1, 1, trazo); c.set_line_width(3); rect_redondo(c, borde + 1.5, borde + 1.5, w - 2 * borde - 3, w - 2 * borde - 3 - relieve, r - 1); c.stroke()
    return a_numpy(s)

def sombra(w, r, s):
    m = np.zeros((w, w), np.float32); q = int(s * 2.2); m[q:w - q, q:w - q] = 1; m = cv2.GaussianBlur(m, (0, 0), s)
    return np.concatenate([np.zeros((w, w, 3), np.float32), m[..., None]], -1)

def degradado():
    a = suave(0.0, 0.80, np.linspace(1, 0, 128, dtype=np.float32)); m = np.repeat(a[:, None], 8, 1).astype(np.float32)
    return np.concatenate([np.ones((128, 8, 3), np.float32), m[..., None]], -1)


# ---------------------------------------------------------------- sellos, joystick, medidor
def sello(on):
    n = 512; c0 = 256
    def f(c):
        p = []
        for i in range(24):
            a = i * PI / 12; r = 236 if i % 2 == 0 else 214; p.append((c0 + r * np.cos(a), c0 + r * np.sin(a)))
        curva(c, p); c.fill()
    b, br = pieza(n, n, f, 40, 12, .45)
    b = tenir(b, hexc("FFC857") if on else hexc("4A5162"))
    s, c = lienzo(n, n)
    c.set_source_rgba(*(hexc("A85F12") if on else hexc("2B303C")), .9); c.set_line_width(14); circ(c, c0, c0, 168); c.stroke()
    c.set_source_rgb(*(hexc("7A3E08") if on else hexc("2B303C"))); c.set_line_width(40); onda(c, 134, 378, c0, 66, 1); c.stroke()
    c.set_source_rgb(*(hexc("FFF4D2") if on else hexc("6A7286"))); circ(c, c0, c0, 34); c.fill()
    r = encima(b, a_numpy(s)); return reducir(encima(r, br, .9 if on else .35), 256, 256)

def joystick(perilla):
    n = 384; s, c = lienzo(n, n); h = n / 2
    if perilla:
        b, br = pieza(n, n, lambda c: (circ(c, h, h, 170), c.fill()), 120, 8, .35); return reducir(encima(b, br, .9), 192, 192)
    c.set_source_rgba(1, 1, 1, .14); circ(c, h, h, 178); c.fill(); c.set_source_rgba(1, 1, 1, .75); c.set_line_width(8); circ(c, h, h, 178); c.stroke()
    for i in range(4):
        c.save(); c.translate(h, h); c.rotate(i * PI / 2); poli(c, [(0, -156), (22, -128), (-22, -128)]); relleno(c, 6); c.restore()
    return a_numpy(s)

def medidor(g=34):
    n = 384; s, c = lienzo(n, n); c.set_source_rgb(1, 1, 1); c.set_line_width(g); circ(c, n / 2, n / 2, n / 2 - g / 2 - 6); c.stroke(); return a_numpy(s)


# ---------------------------------------------------------------- logo: letras hechas de canal de silencio
def logo(W=2010, HH=640, sil=None):
    gr = 92; y0, y1 = 186, 520; ym = (y0 + y1) / 2; R = (y1 - y0) / 2
    def letras(c):
        x = 150
        c.move_to(x, y1); c.line_to(x, y0); c.line_to(x + 262, y1); c.line_to(x + 262, y0); c.stroke()          # N
        x += 262 + 158; c.arc(x + R, ym, R, 0, 2 * PI); c.stroke()                                             # O
        x += 2 * R + 158; c.move_to(x, y0); c.line_to(x + 96, y0); c.arc(x + 96 + 40, ym, R, -PI / 2, PI / 2); c.line_to(x, y1); c.close_path(); c.stroke()   # D
        x += 96 + 40 + R + 158; c.arc(x + R, ym, R, 0, 2 * PI); c.stroke()                                     # O
    def trazo(g):
        def f(c): c.set_line_width(g); letras(c)
        return f
    m = silueta(W, HH, trazo(gr)); dentro = silueta(W, HH, trazo(gr - 30)); luzc = silueta(W, HH, trazo(20))
    out = resplandor(m, 34, hexc("35E0B0"), .60)
    base = np.ones((HH, W, 3), np.float32) * np.array(hexc("0D2B2D"), np.float32); b = np.concatenate([base, m[..., None]], -1); out = encima(out, b)
    y = np.linspace(0, 1, HH)[:, None]; g1, g2 = np.array(hexc("9BFFE0")), np.array(hexc("2FC79A")); k = suave(.28, .84, y)[..., None]
    col = np.broadcast_to(g1 * (1 - k) + g2 * k, (HH, W, 3)).astype(np.float32); out = encima(out, np.concatenate([col, dentro[..., None]], -1))
    lz = cv2.GaussianBlur(luzc, (0, 0), 7); out = encima(out, np.concatenate([np.ones((HH, W, 3), np.float32), (lz * .85)[..., None]], -1))
    # filo oscuro de afuera para que se lea en cualquier fondo
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (25, 25)); orilla = cv2.GaussianBlur(cv2.dilate(m, k), (0, 0), 1.2)
    fondo = np.concatenate([np.ones((HH, W, 3), np.float32) * np.array(hexc("081417"), np.float32), (orilla * .92)[..., None]], -1); out = encima(encima(resplandor(m, 34, hexc("35E0B0"), .60), fondo), out)
    if sil is not None:   # Sil asomado en la primera O
        s = 372; cx = 150 + 262 + 158 + R; p = cv2.resize(np.concatenate([sil[..., :3] * sil[..., 3:], sil[..., 3:]], -1), (s, s), interpolation=cv2.INTER_AREA)
        p = np.concatenate([p[..., :3] / np.maximum(p[..., 3:], 1e-5), p[..., 3:]], -1)
        capa = np.zeros((HH, W, 4), np.float32); x = int(cx - s / 2); yy = int(ym - s * .575); capa[yy:yy + s, x:x + s] = p; out = encima(out, capa)
    return out


def sil_armado(pz, cuerpo="gota", antena="diapason", mirada="curiosa", c1="F6F1E6", c2="FF7A59"):
    x = np.zeros((512, 512, 4), np.float32)
    if antena != "audifonos": x = encima(x, tenir(pz["antena_" + antena], hexc(c2)))
    x = encima(x, tenir(pz["cuerpo_" + cuerpo], hexc(c1))); x = encima(x, pz["cuerpo_" + cuerpo + "_luz"], .9)
    if antena == "audifonos": x = encima(x, tenir(pz["antena_" + antena], hexc(c2)))
    return encima(x, pz["mirada_" + mirada])


def pegar(base, pieza_, cx, cy, tam, giro=0.0, op=1.0):
    """Pone una pieza RGBA centrada en (cx, cy) con cierto tamaño y giro."""
    h, w = pieza_.shape[:2]; k = tam / w
    M = cv2.getRotationMatrix2D((w / 2, h / 2), giro, k); M[0, 2] += cx - w / 2; M[1, 2] += cy - h / 2
    p = np.concatenate([pieza_[..., :3] * pieza_[..., 3:], pieza_[..., 3:]], -1).astype(np.float32)
    if k < .5: p = cv2.GaussianBlur(p, (0, 0), .35 / k)
    q = cv2.warpAffine(p, M, (base.shape[1], base.shape[0]), flags=cv2.INTER_LINEAR)
    q = np.concatenate([q[..., :3] / np.maximum(q[..., 3:], 1e-5), q[..., 3:]], -1)
    if base.shape[2] == 3: return base * (1 - q[..., 3:] * op) + q[..., :3] * q[..., 3:] * op
    return encima(base, q, op)


def generar():
    o = {}
    for k, f in GLIFOS.items():
        s, c = lienzo(N, N); c.set_source_rgb(1, 1, 1); f(c); o["ic_" + k if not k.startswith("hab") else k] = reducir(a_numpy(s), 160, 160)
    o["caja_panel"] = caja(128, 40, 2, 0, (1, .86), .55); o["caja_boton"] = caja(128, 44, 2, 12, (1, .88), 0); o["caja_plana"] = caja(96, 40, 1, 0, (1, 1), 0)
    o["caja_linea"] = None
    s, c = lienzo(128, 128); c.set_source_rgb(1, 1, 1); c.set_line_width(6); rect_redondo(c, 5, 5, 118, 118, 38); c.stroke(); o["caja_linea"] = a_numpy(s)
    o["caja_sombra"] = sombra(160, 30, 18); o["degradado"] = degradado()
    s, c = lienzo(256, 256); c.set_source_rgb(1, 1, 1); circ(c, 128, 128, 126); c.fill(); o["circulo"] = a_numpy(s)
    o["sello_on"] = sello(True); o["sello_off"] = sello(False); o["joystick_base"] = joystick(False); o["joystick_perilla"] = joystick(True); o["medidor"] = medidor()
    n = 640; s, c = lienzo(n, n); c.set_source_rgba(1, 1, 1, .8)
    for r in (.25, .5, .75, 1): c.set_line_width(3 if r < 1 else 6); poli(c, [(n / 2 + 300 * r * np.cos(-PI / 2 + i * PI / 3), n / 2 + 300 * r * np.sin(-PI / 2 + i * PI / 3)) for i in range(6)]); c.stroke()
    c.set_line_width(3)
    for i in range(6): c.move_to(n / 2, n / 2); c.line_to(n / 2 + 300 * np.cos(-PI / 2 + i * PI / 3), n / 2 + 300 * np.sin(-PI / 2 + i * PI / 3)); c.stroke()
    o["radar_fondo"] = a_numpy(s)
    return o


if __name__ == "__main__":
    o = generar()
    for k, v in o.items(): guardar(os.path.join(SAL, k + ".png"), v)
    pz = generar_sil(); guardar(os.path.join(ARTE, "Marca", "logo_nodo.png"), reducir(logo(sil=sil_armado(pz)), 1408, 448))
    print(len(o) + 1, "imágenes de interfaz")
