"""Ícono de la app (normal y adaptable), portada (1024 x 500) y capturas con título (1920 x 1080) para Google Play.

Las capturas se arman con: python arte_tienda.py capturas <carpeta con los PNG tomados en Unity>
"""
import arte_historia as H
from artlib import *
from arte_interfaz import pegar, sil_armado, logo
from arte_sil import generar as generar_sil
from arte_piezas import generar as generar_piezas

RAIZ = os.path.normpath(os.path.join(AQUI, ".."))
ICONOS = os.path.join(RAIZ, "Assets", "_Project", "Art", "Iconos")
TIENDA = os.path.join(RAIZ, "Tienda")
VIOLETA = ["ECFFBE", "96E254", "2C6834", "18362C", "1C0A30", "622496", "D65CFF", "FFC4FF", "E0FFAA"]


def campo(w, h, em, tema, t, vw):
    antes = H.W, H.H; H.W, H.H = w, h
    r = H.campo_real(em, tema, t, vw).astype(np.float32); H.W, H.H = antes; return r

def orillas(img, f=.45):
    h, w = img.shape[:2]; y, x = np.mgrid[0:h, 0:w].astype(np.float32); d = np.hypot((x - w / 2) / (w / 2), (y - h / 2) / (h / 2)); return img * (1 - f * suave(.55, 1.35, d))[..., None]

def halo(img, x, y, r, col, f):
    h, w = img.shape[:2]; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); d = np.hypot(xx - x, yy - y) / r; return img + (np.exp(-d * d * 1.5) * f)[..., None] * np.array(col, np.float32)

def fondo_icono(n): return orillas(campo(n, n, [(-7.2, 6.4, 1, 0), (7.4, -5.4, 1, 4)], H.TEMA0, .55, 8.4), .5)

def icono(S, n=1024, k=.92):
    i = halo(fondo_icono(n), n * .5, n * .55, n * .40, hexc("0B2A2A"), -.55); i = halo(np.clip(i, 0, 1), n * .5, n * .52, n * .36, hexc("7CF0C8"), .28)
    return pegar(np.clip(i, 0, 1), sil_armado(S), n * .5, n * .475, n * k)

def portada(S, P):
    w, h = 1024, 500; i = campo(w * 2, h * 2, [(-6.8, 5.6, 1, 0), (6.4, -6.0, 1, 3), (10.5, 5.0, 1, 5)], H.TEMA0, .35, 15.0); i = orillas(i, .35)
    yy, xx = np.mgrid[0:h * 2, 0:w * 2].astype(np.float32); i = i * (1 - .74 * np.exp(-(np.hypot((xx - 620) / 820, (yy - 520) / 560)) ** 2 * 1.3))[..., None]; i = np.clip(i, 0, 1)
    L = logo(sil=None); lw = 1240; L = np.concatenate([L[..., :3] * L[..., 3:], L[..., 3:]], -1); L = cv2.resize(L, (lw, int(lw * L.shape[0] / L.shape[1])), interpolation=cv2.INTER_AREA); L = np.concatenate([L[..., :3] / np.maximum(L[..., 3:], 1e-5), L[..., 3:]], -1)
    capa = np.zeros((h * 2, w * 2, 4), np.float32); y = 210; capa[y:y + L.shape[0], 20:20 + lw] = L; i = H.pon(i, capa)
    for t, yy in (("Encuentra el silencio.", 676), ("Apaga el ruido.", 764)): i = H.pon(i, letrero(w * 2, h * 2, t, 640, yy, 70, hexc("F6F1E6"), 9))
    for n, x, y, t, col, g in (("estatica", 1880, 210, 300, "FF6B4A", 8), ("medusa", 1290, 150, 210, "D65CFF", -8), ("mascara", 1900, 820, 250, "FF4F7B", -6)):
        i = halo(i, x, y, t * .6, hexc(col), .30); i = pegar(i, tenir(P["Ecos/eco_" + n], hexc(col)), x, y, t, g); i = pegar(i, P["Ecos/cara_" + n], x, y, t, g)
    i = halo(i, 1580, 560, 420, hexc("7CF0C8"), .42); i = pegar(np.clip(i, 0, 1), sil_armado(S), 1580, 500, 860, -4)
    for x, y, t in ((1330, 380, 110), (1820, 480, 90), (1390, 830, 80)): i = halo(i, x, y, t, hexc("FFE08A"), .4); i = pegar(i, tenir(P["Piezas/chispa"], hexc("FFE08A")), x, y, t, 12)
    return cv2.resize(np.clip(i, 0, 1).astype(np.float32), (w, h), interpolation=cv2.INTER_AREA)


CAPTURAS = [
    ("El camino lo haces tú", "FFC857"), ("Mueve, afina y desfasa", "7CF0C8"), ("Los ecos te oyen", "FF7A59"), ("Todo tiene su reflejo", "C6F26A"),
    ("Memoriza y camina a oscuras", "FFD682"), ("Aguanta la marea", "8BD3FF"), ("Calla al núcleo", "FF8FB1"), ("Arma tu propio Sil", "B79CFF")]

def captura(img, texto, color):
    """La captura entera, enmarcada, con un título corto arriba."""
    w, h = 1920, 1080; f = cv2.resize(cv2.GaussianBlur(cv2.resize(img, (480, 270), interpolation=cv2.INTER_AREA), (0, 0), 14), (w, h)) * .42; f = f * .6 + np.array(hexc("0B0F1C"), np.float32) * .4
    e = .835; cw, ch = int(w * e), int(h * e); x0, y0 = (w - cw) // 2, h - ch - 26
    s, c = lienzo(w, h); rect_redondo(c, x0 - 5, y0 - 5, cw + 10, ch + 10, 30); c.set_source_rgb(*hexc(color)); c.fill(); marco = a_numpy(s); luz = cv2.GaussianBlur(marco[..., 3], (0, 0), 22)[..., None]
    f = f + luz * np.array(hexc(color), np.float32) * .35; f = H.pon(f, marco)
    s, c = lienzo(w, h); rect_redondo(c, x0, y0, cw, ch, 26); c.set_source_rgb(1, 1, 1); c.fill(); m = a_numpy(s)[..., 3:]
    dentro = f.copy(); dentro[y0:y0 + ch, x0:x0 + cw] = cv2.resize(img, (cw, ch), interpolation=cv2.INTER_AREA); f = f * (1 - m) + dentro * m
    return np.clip(H.pon(f, letrero(w, h, texto, w // 2, 108, 88, hexc("F6F1E6"), 8)), 0, 1)


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 2 and sys.argv[1] == "capturas":
        for k, (texto, color) in enumerate(CAPTURAS):
            a = cv2.imread(os.path.join(sys.argv[2], "tienda_%d.png" % (k + 1)))[..., 2::-1].astype(np.float32) / 255
            cv2.imwrite(os.path.join(TIENDA, "captura_%d.jpg" % (k + 1)), (captura(a, texto, color)[..., ::-1] * 255 + .5).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 92])
        print(len(CAPTURAS), "capturas"); sys.exit()
    S, P = generar_sil(), generar_piezas(); os.makedirs(ICONOS, exist_ok=True); os.makedirs(TIENDA, exist_ok=True)
    ic = np.clip(icono(S), 0, 1); guardar(os.path.join(ICONOS, "icono.png"), ic); chico = cv2.resize(ic.astype(np.float32), (512, 512), interpolation=cv2.INTER_AREA)
    guardar(os.path.join(TIENDA, "icono_512.png"), np.concatenate([chico, np.ones((512, 512, 1), np.float32)], -1))   # la tienda lo pide con canal alfa
    guardar(os.path.join(ICONOS, "icono_fondo.png"), np.clip(halo(fondo_icono(432), 216, 216, 170, hexc("7CF0C8"), .22), 0, 1))
    guardar(os.path.join(ICONOS, "icono_figura.png"), pegar(np.zeros((432, 432, 4), np.float32), sil_armado(S), 216, 208, 432 * .60))
    guardar(os.path.join(TIENDA, "portada_1024x500.png"), portada(S, P)); print("íconos y portada")
