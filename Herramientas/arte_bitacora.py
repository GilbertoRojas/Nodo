"""Las ilustraciones de las dieciséis tarjetas de la Bitácora. 800 x 500."""
from artlib import *
from arte_interfaz import pegar, sil_armado, circ, poli
from arte_sil import generar as generar_sil
from arte_piezas import generar as generar_piezas

W, H = 800, 500
PI = np.pi
SAL = os.path.join(ARTE, "Bitacora")
M, C, A, B, V, HUESO, GRIS = [hexc(k) for k in ("7CF0C8", "FF6B4A", "FFC857", "6FB8FF", "B79CFF", "F6F1E6", "5A6478")]


def base(c, a="1B2740", b="101827"):
    g = cairo.LinearGradient(0, 0, 0, H); g.add_color_stop_rgb(0, *hexc(a)); g.add_color_stop_rgb(1, *hexc(b)); c.set_source(g); c.paint()
    c.set_source_rgba(1, 1, 1, .035); c.set_line_width(2)
    for x in range(0, W, 50): c.move_to(x, 0); c.line_to(x, H); c.stroke()
    for y in range(0, H, 50): c.move_to(0, y); c.line_to(W, y); c.stroke()
def linea(c, xs, ys, col, g=9, a=1): c.set_source_rgba(*col, a); c.set_line_width(g); [(c.move_to if i == 0 else c.line_to)(x, y) for i, (x, y) in enumerate(zip(xs, ys))]; c.stroke()
def seno(c, x0, x1, y, amp, lam, col, g=9, f=0.0, a=1): xs = np.linspace(x0, x1, 300); linea(c, xs, y - amp * np.sin(2 * PI * (xs - x0) / lam + f), col, g, a)
def aro(c, x, y, r, col, g=6, a=1): c.set_source_rgba(*col, a); c.set_line_width(g); circ(c, x, y, r); c.stroke()
def bola(c, x, y, r, col, a=1): c.set_source_rgba(*col, a); circ(c, x, y, r); c.fill()
def caja(c, x, y, w, h, r, col, a=1): c.set_source_rgba(*col, a); rect_redondo(c, x, y, w, h, r); c.fill()
def flecha(c, x0, y0, x1, y1, col, g=9):
    a = np.arctan2(y1 - y0, x1 - x0); linea(c, [x0, x1 - 16 * np.cos(a)], [y0, y1 - 16 * np.sin(a)], col, g); poli(c, [(x1, y1), (x1 - 34 * np.cos(a - .5), y1 - 34 * np.sin(a - .5)), (x1 - 34 * np.cos(a + .5), y1 - 34 * np.sin(a + .5))]); c.set_line_width(6); c.stroke_preserve(); c.fill()

def b01(c):
    base(c); seno(c, 150, 700, 120, 52, 220, B); seno(c, 150, 700, 250, 52, 220, C, f=PI); linea(c, [150, 700], [395, 395], M, 14); linea(c, [150, 700], [395, 395], HUESO, 4)
    linea(c, [76, 116], [185, 185], HUESO, 10); linea(c, [96, 96], [165, 205], HUESO, 10); [linea(c, [76, 116], [y, y], HUESO, 10) for y in (385, 405)]
def b02(c):
    base(c); seno(c, 80, 720, 150, 70, 420, A, 12); seno(c, 80, 720, 370, 52, 105, V, 10)
    for x0, x1, y, col in ((80, 500, 250, A), (80, 185, 446, V)): linea(c, [x0, x1], [y, y], col, 6); [linea(c, [x, x], [y - 13, y + 13], col, 6) for x in (x0, x1)]
def b03(c):
    base(c)
    for s, col in ((170, B), (330, C)): [aro(c, 150, s, 34 + 44 * k, col, 6, .85 - .05 * k) for k in range(13)]; bola(c, 150, s, 17, HUESO)
    caja(c, 0, 0, 112, H, 0, hexc("0C1220")); caja(c, 690, 0, 110, H, 0, hexc("0C1220"))
    for y in range(20, 490, 6): k = .5 + .5 * np.cos((y - 250) / 26); caja(c, 706, y, 78, 7, 2, M if k < .22 else A, 1 if k < .22 else .15 + .85 * k)
def b04(c):
    base(c); r = np.random.RandomState(1); caja(c, 110, 20, 580, 34, 12, hexc("2B3854")); [bola(c, x, 37, 20, B) for x in (270, 530)]
    for j in range(8):
        for i in range(19):
            x, y = 60 + i * 38, 104 + j * 47; d = np.hypot(x - 270, y - 37) - np.hypot(x - 530, y - 37); k = abs(np.cos(d / 34)); col = M if k < .42 else C; caja(c, x - 13, y - 14, 28, 25, 8, col, 1 if k < .42 else .35 + .6 * k); caja(c, x - 9, y + 8, 20, 11, 5, col, .5)
def b05(c):
    base(c)
    for n in range(1, 5):
        y = 74 + (n - 1) * 116; xs = np.linspace(130, 720, 300); s = np.sin(PI * n * (xs - 130) / 590)
        for k in (1, .5, -.5, -1): linea(c, xs, y - 42 * k * s, M if abs(k) == 1 else V, 7 if abs(k) == 1 else 3, 1 if abs(k) == 1 else .5)
        [bola(c, 130 + 590 * i / n, y, 9, A) for i in range(n + 1)]; [bola(c, 40 + 20 * (i % 2), y - 10 + 20 * (i // 2), 7, HUESO) for i in range(n)]
def b06(c):
    base(c); aro(c, 190, 250, 122, GRIS, 12)
    for i in range(8): a = i * PI / 4; linea(c, [190 + 102 * np.cos(a), 190 + 140 * np.cos(a)], [250 + 102 * np.sin(a), 250 + 140 * np.sin(a)], HUESO, 7)
    linea(c, [190, 190 + 86 * np.cos(-PI / 4)], [250, 250 + 86 * np.sin(-PI / 4)], A, 14); bola(c, 190, 250, 19, A); c.set_source_rgba(*A, .28); c.move_to(190, 250); c.arc(190, 250, 86, -PI / 2, -PI / 4); c.fill()
    seno(c, 390, 740, 160, 54, 175, B); seno(c, 390, 740, 340, 54, 175, C, f=PI / 4 * 3); c.set_dash([4, 16]); linea(c, [434, 434], [90, 420], HUESO, 4, .7); linea(c, [500, 500], [90, 420], HUESO, 4, .7); c.set_dash([]); flecha(c, 434, 440, 506, 440, A, 8)
def b07(c):
    base(c); seno(c, 50, 750, 90, 38, 34, B, 4); seno(c, 50, 750, 90, 38, 38, C, 4, 0, .8); xs = np.linspace(50, 750, 900); e = np.cos(2 * PI * (xs - 50) / 700 * 1.5)
    linea(c, xs, 320 - 120 * e * np.sin((xs - 50) / 5.7), M, 5); [linea(c, xs, 320 - s * 126 * np.abs(e), A, 6) for s in (-1, 1)]
def b08(c):
    base(c); seno(c, 60, 400, 120, 46, 150, C); seno(c, 60, 400, 250, 46, 150, M, f=PI); linea(c, [60, 400], [390, 390], HUESO, 10); c.set_source_rgb(*HUESO); c.set_line_width(26); c.arc(610, 260, 118, PI, 0); c.stroke()
    for s in (-1, 1): caja(c, 610 + s * 118 - 38, 236, 76, 134, 32, hexc("3C4A68")); caja(c, 610 + s * 98 - 20, 250, 40, 106, 18, M)
    [aro(c, 610, 300, 200 + 34 * k, C, 6, .6 - .16 * k) for k in range(3)]
def b09(c):
    base(c)
    for k in range(8): r = 40 + 46 * k; aro(c, 400 + 190 - k * 30, 250, r, C if k % 2 else A, 7, .95 - .08 * k)
    caja(c, 520, 206, 150, 74, 16, HUESO); caja(c, 632, 190, 60, 90, 16, HUESO); caja(c, 640, 204, 40, 32, 8, B); caja(c, 556, 184, 40, 24, 8, C); [bola(c, x, 284, 19, hexc("0C1220")) or bola(c, x, 284, 8, GRIS) for x in (556, 646)]; caja(c, 560, 226, 40, 12, 3, C); caja(c, 574, 212, 12, 40, 3, C)
    flecha(c, 540, 370, 680, 370, M, 12)
def b10(c):
    base(c, "2A2140", "171226"); caja(c, 200, 50, 400, 400, 26, hexc("44507A")); r = np.random.RandomState(4); n = 0
    while n < 3600:
        x, y = r.uniform(-1, 1), r.uniform(-1, 1); v = np.cos(3 * PI * x / 2) * np.cos(PI * y / 2) - np.cos(PI * x / 2) * np.cos(3 * PI * y / 2) + .55 * (np.cos(2 * PI * x) - np.cos(2 * PI * y))
        if r.uniform() < np.exp(-(v / .10) ** 2): bola(c, 400 + x * 190, 250 + y * 190, r.uniform(1.4, 3), hexc("FFE8B0"), r.uniform(.5, 1)); n += 1
    linea(c, [640, 740], [120, 420], hexc("C98A4B"), 14); linea(c, [628, 726], [126, 424], HUESO, 4)
def b11(c):
    base(c); caja(c, 90, 90, 150, 250, 70, HUESO); [linea(c, [116, 214], [y, y], GRIS, 7) for y in range(140, 300, 30)]; c.set_source_rgb(*A); c.set_line_width(14); c.arc(165, 270, 112, .12 * PI, .88 * PI); c.stroke(); linea(c, [165, 165], [384, 440], A, 14); linea(c, [110, 220], [440, 440], A, 14)
    xs = np.linspace(300, 560, 200); e = np.where(xs < 420, 1.0, .12); linea(c, xs, 210 - 80 * e * np.sin((xs - 300) / 8), C, 6); c.set_dash([4, 16]); linea(c, [290, 570], [120, 120], HUESO, 4, .7); linea(c, [290, 570], [300, 300], HUESO, 4, .7); c.set_dash([]); flecha(c, 440, 380, 570, 380, M, 11)
    caja(c, 610, 90, 130, 320, 14, hexc("0C1220")); caja(c, 610, 90, 52, 320, 10, M); bola(c, 646, 256, 7, hexc("0C1220"))
def b12(c):
    base(c); g = cairo.LinearGradient(400, 0, 440, 0); g.add_color_stop_rgb(0, .85, .96, 1); g.add_color_stop_rgb(1, .45, .56, .68); c.set_source(g); c.rectangle(396, 0, 34, H); c.fill(); c.save(); c.rectangle(0, 0, 396, H); c.clip()
    [aro(c, 180, 250, 40 + 46 * k, B, 7, .95 - .07 * k) for k in range(9)]; [aro(c, 646, 250, 40 + 46 * k, C, 6, .85 - .06 * k) for k in range(3, 13)]; c.restore(); c.set_dash([6, 16]); [aro(c, 646, 250, 40 + 46 * k, V, 5, .45) for k in range(4)]; c.set_dash([])
    bola(c, 180, 250, 30, HUESO); bola(c, 180, 250, 13, B); bola(c, 646, 250, 30, V, .5); bola(c, 646, 250, 13, HUESO, .7)
def _rana(c, x, y, s, col):
    c.save(); c.translate(x, y); c.scale(s, 1); caja(c, -78, -50, 156, 96, 46, col); [bola(c, q, -52, 25, col) or bola(c, q, -54, 13, HUESO) or bola(c, q + 3, -54, 7, hexc("0C1220")) for q in (-36, 40)]; caja(c, -96, 14, 56, 34, 16, col); caja(c, 44, 14, 56, 34, 16, col); linea(c, [-38, -10, 20, 44], [-6, 6, 6, -6], hexc("0C1220"), 6); c.restore()
def b13(c):
    base(c, "12302E", "0B1A20"); bola(c, 660, 70, 34, hexc("FFF0C8")); _rana(c, 180, 380, 1, hexc("58C47A")); _rana(c, 620, 380, -1, hexc("E0A83C"))
    for i in range(6): x = 110 + i * 100; y = 130 if i % 2 == 0 else 225; col = hexc("7BE39A") if i % 2 == 0 else A; xs = np.linspace(x - 40, x + 48, 90); linea(c, xs, y - 34 * np.hanning(90) * np.sin((xs - x) / 3.4), col, 5)
    [linea(c, [60, 740], [y, y], HUESO, 3, .3) for y in (130, 225)]
def b14(c):
    base(c, "141B38", "0A0F20"); bola(c, 690, 80, 42, hexc("FFF0C8")); [aro(c, 210, 220, 0, B)]
    for k in range(5): c.set_source_rgba(*M, .95 - .15 * k); c.set_line_width(8); c.arc(210, 220, 96 + 58 * k, -.42, .62); c.stroke()
    for k in range(3): c.set_source_rgba(*A, .9 - .2 * k); c.set_line_width(6); c.arc(620, 330, 70 + 52 * k, PI * .92, PI * 1.24); c.stroke()
    c.set_source_rgb(*hexc("3A3F66"))
    for s in (-1, 1): c.move_to(210, 196); c.curve_to(210 + s * 60, 120, 210 + s * 130, 130, 210 + s * 176, 190); c.curve_to(210 + s * 140, 186, 210 + s * 130, 216, 210 + s * 118, 236); c.curve_to(210 + s * 90, 216, 210 + s * 70, 226, 210 + s * 58, 256); c.curve_to(210 + s * 40, 236, 210 + s * 20, 240, 210, 262); c.close_path(); c.fill()
    c.save(); c.translate(210, 218); c.scale(.8, 1.1); circ(c, 0, 0, 40); c.restore(); c.fill(); [(poli(c, [(210 + s * 8, 186), (210 + s * 34, 134), (210 + s * 36, 192)]), c.fill()) for s in (-1, 1)]; [bola(c, 210 + s * 13, 206, 7, A) for s in (-1, 1)]
    c.save(); c.translate(620, 330); c.scale(1.4, .7); circ(c, 0, 0, 26); c.restore(); c.set_source_rgb(*HUESO); c.fill(); [(c.save(), c.translate(610 + s * 6, 306), c.rotate(s * .5), c.scale(.6, 1.6), circ(c, 0, 0, 18), c.restore(), c.set_source_rgba(1, 1, 1, .5), c.fill()) for s in (-1, 1)]
def b15(c):
    base(c, "274A7A", "101E38"); [aro(c, 640 - k * 62, 220, 8 + 33 * k, HUESO, 5, .85 - .06 * k) for k in range(11)]
    for s in (-1, 1): linea(c, [690, 60], [220, 220 + s * 395], C, 11)
    poli(c, [(742, 220), (640, 198), (560, 204), (520, 160), (500, 160), (512, 220), (500, 262), (524, 262), (566, 236), (640, 242)]); c.set_source_rgb(*HUESO); c.set_line_width(6); c.stroke_preserve(); c.fill(); poli(c, [(640, 226), (570, 300), (546, 300), (584, 228)]); c.set_source_rgb(*hexc("9FB2CC")); c.fill(); bola(c, 692, 214, 8, B); caja(c, 0, 440, W, 60, 0, hexc("0C1628"))
def b16(c):
    base(c, "3A1838", "180A20"); xs = np.linspace(60, 420, 200); u = (xs - 60) / 360; linea(c, xs, 410 - 300 / np.sqrt(1 + ((u - .62) / .055) ** 2) - 14, A, 9); linea(c, [60, 420], [420, 420], HUESO, 6); linea(c, [60, 60], [60, 420], HUESO, 6); c.set_dash([4, 16]); linea(c, [283, 283], [90, 420], M, 5); c.set_dash([])
    c.set_source_rgba(.85, .97, 1, .34); c.move_to(520, 90); c.curve_to(520, 260, 570, 280, 610, 284); c.curve_to(650, 280, 700, 260, 700, 90); c.close_path(); c.fill_preserve(); c.set_source_rgb(*HUESO); c.set_line_width(8); c.stroke(); linea(c, [610, 610], [284, 410], HUESO, 9); linea(c, [550, 670], [414, 414], HUESO, 11); linea(c, [560, 596, 580, 626, 604], [110, 150, 186, 214, 262], C, 7); linea(c, [580, 640], [186, 170], C, 6); [linea(c, [q + s * 14, q + s * 32], [y, y], M, 6) for q, s in ((516, -1), (704, 1)) for y in (110, 150, 190)]
def bloqueada(c):
    base(c, "1A2132", "121826"); [aro(c, 400, 250, 70 + 62 * k, GRIS, 4, .5 - .06 * k) for k in range(7)]; c.set_source_rgb(*GRIS); c.set_line_width(24); c.arc(400, 226, 42, PI, 0); c.line_to(442, 254); c.move_to(358, 226); c.line_to(358, 254); c.stroke(); caja(c, 334, 242, 132, 98, 24, GRIS); bola(c, 400, 284, 15, hexc("121826")); caja(c, 393, 284, 14, 34, 7, hexc("121826"))

NOMBRES = ["silencio", "longitud", "interferencia", "zonas_muertas", "armonicos", "fase", "latido", "cancelacion", "doppler", "chladni", "microfono", "espejo", "ranas", "murcielago", "supersonico", "resonancia"]


if __name__ == "__main__":
    import glob
    [os.remove(f) for f in glob.glob(SAL + "/*.png")]
    for i, n in enumerate(NOMBRES):
        s, c = lienzo(W, H); globals()["b%02d" % (i + 1)](c); a = (a_numpy(s)[..., :3] * 255 + .5).astype(np.uint8); cv2.imwrite(os.path.join(SAL, "bit_%02d_%s.png" % (i + 1, n)), a[..., ::-1])
    s, c = lienzo(W, H); bloqueada(c); cv2.imwrite(os.path.join(SAL, "bit_bloqueada.png"), (a_numpy(s)[..., [2, 1, 0]] * 255).astype(np.uint8))
    print(len(NOMBRES) + 1, "tarjetas")
