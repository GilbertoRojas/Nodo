"""Funciones de dibujo que usan todos los scripts de arte de Nodo.

Las figuras se dibujan con cairo como siluetas y el volumen se calcula solo:
se mide qué tan lejos está cada punto de la orilla, con eso se arma una superficie
"inflada" y se ilumina desde arriba a la izquierda. Así todas las piezas se ven del mismo juego.

Necesita: numpy, opencv-python, cairocffi y pillow.
"""
import os
import numpy as np
import cv2
import cairocffi as cairo

AQUI = os.path.dirname(os.path.abspath(__file__))
ARTE = os.path.normpath(os.path.join(AQUI, "..", "Assets", "_Project", "Art", "Resources"))
AUDIO = os.path.normpath(os.path.join(AQUI, "..", "Assets", "_Project", "Audio", "Resources"))

TINTA = (0.055, 0.062, 0.086)   # el color de los contornos


def hexc(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def lienzo(w, h):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)
    c = cairo.Context(s)
    c.set_antialias(cairo.ANTIALIAS_BEST)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    return s, c


def a_numpy(s):
    """Superficie de cairo a arreglo RGBA en flotante, sin premultiplicar."""
    w, h = s.get_width(), s.get_height()
    a = np.frombuffer(s.get_data(), np.uint8).reshape(h, s.get_stride() // 4, 4)[:, :w].astype(np.float32) / 255
    rgba = a[..., [2, 1, 0, 3]].copy()
    al = rgba[..., 3:4]
    rgba[..., :3] = np.where(al > 0, rgba[..., :3] / np.maximum(al, 1e-6), 0)
    return rgba


def silueta(w, h, dibujar):
    """Máscara (0 a 1) de lo que dibuja la función."""
    s, c = lienzo(w, h)
    c.set_source_rgba(1, 1, 1, 1)
    dibujar(c)
    return a_numpy(s)[..., 3]


def guardar(path, rgba):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = np.clip(rgba, 0, 1)
    # que lo transparente tenga el color de la orilla: así no salen bordes negros al filtrar
    if x.shape[2] == 4:
        a = x[..., 3]
        if a.min() < 0.01 and a.max() > 0.01:
            col = x[..., :3] * a[..., None]
            k = max(9, (min(a.shape) // 24) | 1)
            b = cv2.blur(col, (k, k)); ba = cv2.blur(a, (k, k))
            lleno = b / np.maximum(ba, 1e-4)[..., None]
            x = x.copy()
            x[..., :3] = np.where(a[..., None] < 0.004, np.clip(lleno, 0, 1), x[..., :3])
    y = (x * 255 + 0.5).astype(np.uint8)
    if y.shape[2] == 4:
        y = y[..., [2, 1, 0, 3]]
    else:
        y = y[..., ::-1]
    cv2.imwrite(path, y)


def reducir(rgba, w, h):
    """Reduce con promedio, cuidando la transparencia."""
    a = rgba[..., 3:4]
    p = np.concatenate([rgba[..., :3] * a, a], -1).astype(np.float32)
    p = cv2.resize(p, (w, h), interpolation=cv2.INTER_AREA)
    a = p[..., 3:4]
    return np.concatenate([np.where(a > 0, p[..., :3] / np.maximum(a, 1e-6), 0), a], -1)


def encima(base, capa, op=1.0):
    """Compone capa sobre base (las dos RGBA sin premultiplicar)."""
    a = capa[..., 3:4] * op
    b = base[..., 3:4]
    o = a + b * (1 - a)
    rgb = (capa[..., :3] * a + base[..., :3] * b * (1 - a)) / np.maximum(o, 1e-6)
    return np.concatenate([rgb, o], -1)


def tenir(rgba, color):
    """Lo mismo que hace SpriteRenderer.color: multiplica."""
    r = rgba.copy()
    r[..., :3] *= np.array(color[:3], np.float32)
    if len(color) > 3:
        r[..., 3] *= color[3]
    return r


def suave(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def volumen(mascara, radio, fuerza=1.0):
    """Normales de una superficie inflada a partir de la silueta. radio en pixeles."""
    m = (mascara > 0.5).astype(np.uint8)
    d = cv2.distanceTransform(m, cv2.DIST_L2, 5)
    t = np.clip(d / radio, 0, 1)
    alto = np.sqrt(np.maximum(0, 1 - (1 - t) ** 2)) * radio
    alto = cv2.GaussianBlur(alto, (0, 0), radio * 0.10 + 1)
    gy, gx = np.gradient(alto)
    nx, ny, nz = -gx * fuerza, -gy * fuerza, np.ones_like(gx)
    n = np.sqrt(nx * nx + ny * ny + nz * nz)
    return nx / n, ny / n, nz / n, d


def luz(nx, ny, nz, direccion=(-0.45, -0.75, 0.62)):
    l = np.array(direccion, np.float32)
    l /= np.linalg.norm(l)
    return np.clip(nx * l[0] + ny * l[1] + nz * l[2], 0, 1)


def pieza(w, h, dibujar, radio=90, contorno=11, sombra=0.46, detalle=None, brillo=True):
    """Una pieza que se tiñe en el juego. Regresa (base, brillo).

    base: gris claro con sombra suave y contorno oscuro. Al multiplicarla por un color queda pintada.
    brillo: reflejos blancos que no se tiñen.
    detalle: función opcional (cairo) que pinta detalles oscuros o claros encima de la base.
    """
    def solo(c):
        dibujar(c)
    m = silueta(w, h, solo)
    grande = m
    if contorno > 0:
        k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (contorno * 2 + 1, contorno * 2 + 1))
        grande = cv2.dilate(m, k)
        grande = cv2.GaussianBlur(grande, (0, 0), 1.1)
        grande = np.clip((grande - 0.5) * 2.4 + 0.5, 0, 1)
    nx, ny, nz, d = volumen(m, radio)
    l = luz(nx, ny, nz)
    tono = (1 - sombra) + sombra * (0.25 + 0.95 * l)
    # luz de rebote abajo a la derecha, para que la sombra no se apague
    rebote = luz(nx, ny, nz, (0.6, 0.8, 0.12)) ** 2 * 0.16
    tono = np.clip(tono + rebote, 0, 1)
    rgb = np.repeat(tono[..., None], 3, -1)
    if detalle is not None:
        s, c = lienzo(w, h)
        detalle(c)
        det = a_numpy(s)
        a = det[..., 3:4]
        rgb = rgb * (1 - a) + det[..., :3] * a
    tinta = np.array(TINTA, np.float32)
    rgb = rgb * m[..., None] + tinta * (1 - m[..., None])
    base = np.concatenate([rgb, np.maximum(grande, m)[..., None]], -1).astype(np.float32)
    if not brillo:
        return base, None
    # reflejo principal y filo de luz
    esp = np.clip(luz(nx, ny, nz, (-0.42, -0.62, 0.66)), 0, 1) ** 26 * 0.85
    k = max(contorno, 6)
    filo = np.exp(-((d - k * 0.75) / (k * 0.55)) ** 2) * np.clip(-ny * 0.9 - nx * 0.5, 0, 1) * 0.55
    al = np.clip(esp + filo, 0, 1) * m
    br = np.concatenate([np.ones((h, w, 3), np.float32), al[..., None]], -1).astype(np.float32)
    return base, br


def resplandor(mascara, sigma, color, fuerza=1.0):
    """Halo de color alrededor de una silueta."""
    b = cv2.GaussianBlur(mascara.astype(np.float32), (0, 0), sigma)
    a = np.clip(b * fuerza, 0, 1)
    rgb = np.ones(mascara.shape + (3,), np.float32) * np.array(color, np.float32)
    return np.concatenate([rgb, a[..., None]], -1)


def curva(c, pts, cerrada=True):
    """Curva suave (Catmull-Rom) que pasa por los puntos."""
    p = list(pts)
    n = len(p)
    seg = n if cerrada else n - 1
    c.move_to(*p[0])
    for i in range(seg):
        a, b, d, e = (p[(i - 1) % n], p[i % n], p[(i + 1) % n], p[(i + 2) % n]) if cerrada else (
            p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, n - 1)])
        c.curve_to(b[0] + (d[0] - a[0]) / 6, b[1] + (d[1] - a[1]) / 6, d[0] - (e[0] - b[0]) / 6, d[1] - (e[1] - b[1]) / 6, d[0], d[1])
    if cerrada:
        c.close_path()


def espejo_x(pts, cx):
    """Completa una mitad derecha (de arriba a abajo) con su espejo izquierdo."""
    izq = [(2 * cx - x, y) for x, y in reversed(pts) if abs(x - cx) > 0.01]
    return list(pts) + izq


def rect_redondo(c, x, y, w, h, r):
    r = min(r, w / 2, h / 2)
    c.new_sub_path()
    c.arc(x + w - r, y + r, r, -np.pi / 2, 0)
    c.arc(x + w - r, y + h - r, r, 0, np.pi / 2)
    c.arc(x + r, y + h - r, r, np.pi / 2, np.pi)
    c.arc(x + r, y + r, r, np.pi, 1.5 * np.pi)
    c.close_path()


def letrero(w, h, texto, cx, base, tam, color, borde=0, fuente="Fredoka-Bold.ttf"):
    """Una capa RGBA con texto centrado en cx y apoyado en base, con las letras del proyecto (no las del sistema)."""
    from PIL import Image, ImageDraw, ImageFont
    f = ImageFont.truetype(os.path.join(ARTE, "Fuentes", fuente), tam)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    if borde: d.text((cx, base), texto, font=f, anchor="ms", fill=(8, 10, 20, 235), stroke_width=borde, stroke_fill=(8, 10, 20, 235))
    d.text((cx, base), texto, font=f, anchor="ms", fill=tuple(int(v * 255 + .5) for v in color) + (255,))
    return np.asarray(im).astype(np.float32) / 255
