"""Música y efectos de Nodo, sintetizados desde cero con numpy.

Todo está afinado en La (110 Hz), igual que las bocinas del juego: tono 1 = 110, 2 = 220, 3 = 330 y 4 = 440 Hz.
Por eso la música y las bocinas suenan bien juntas.
Necesita numpy, scipy y ffmpeg (para guardar la música en .ogg).
"""
import os, subprocess, sys
import numpy as np
from scipy.signal import fftconvolve, butter, sosfilt
from scipy.io import wavfile
from artlib import AUDIO

SR = 44100
rng = np.random.RandomState(7)
NOTA = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(n):
    """'A2' -> 110.0"""
    return 440.0 * 2 ** ((NOTA[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)
def t_(d): return np.arange(int(d * SR)) / SR
def filtro(x, f, tipo="low", orden=2): return sosfilt(butter(orden, np.clip(np.array(f) / (SR / 2), 1e-4, .99), tipo, output="sos"), x)
def env(n, a, r):
    e = np.ones(n); a = max(1, int(a * SR)); r = max(1, int(r * SR)); a, r = min(a, n), min(r, n); e[:a] *= np.linspace(0, 1, a); e[-r:] *= np.linspace(1, 0, r) ** 1.5; return e


# ---------------------------------------------------------------- instrumentos
def colchon(f, d, brillo=5, des=.004):
    t = t_(d + .9); x = 0
    for k in (-1, 0, 1):
        for p in range(1, brillo + 1): x = x + np.sin(2 * np.pi * f * (1 + k * des) * p * t + rng.uniform(0, 6)) / p ** 1.5
    return x * env(len(t), .5, .9) * (1 + .12 * np.sin(2 * np.pi * .3 * t)) * .16
def kalimba(f, d=1.3, v=1.0):
    t = t_(d); x = np.sin(2 * np.pi * f * t) * np.exp(-t * 3.4) + .34 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * 6) + .16 * np.sin(2 * np.pi * f * 5.42 * t) * np.exp(-t * 16)
    return x * env(len(t), .002, .05) * v * .5
def diapason(f, d=2.6, v=1.0):
    t = t_(d); x = np.sin(2 * np.pi * f * t) * np.exp(-t * 1.5) + .22 * np.sin(2 * np.pi * f * 6.27 * t) * np.exp(-t * 11); return x * env(len(t), .003, .3) * v * .42
def marimba(f, d=.55, v=1.0):
    t = t_(d); x = np.sin(2 * np.pi * f * t) * np.exp(-t * 8) + .4 * np.sin(2 * np.pi * f * 3.93 * t) * np.exp(-t * 20); return x * env(len(t), .002, .04) * v * .55
def bajo(f, d, v=1.0, duro=1.5):
    t = t_(d); x = np.sin(2 * np.pi * f * t) + .42 * np.sin(4 * np.pi * f * t) + .16 * np.sin(6 * np.pi * f * t); return np.tanh(x * duro) * env(len(t), .006, min(.12, d * .4)) * np.exp(-t * .9) * v * .42
def pulso(f, d, v=1.0, corte=1400):
    t = t_(d); x = sum(np.sin(2 * np.pi * f * p * t) / p for p in range(1, 16, 2)) + .6 * sum(np.sin(2 * np.pi * f * 1.006 * p * t) / p for p in range(1, 12)); return filtro(x, corte) * env(len(t), .004, min(.09, d * .5)) * v * .22
def bombo(v=1.0): t = t_(.34); return np.sin(2 * np.pi * (46 * t + 78 * (1 - np.exp(-t * 34)) / 34)) * np.exp(-t * 11) * v * .95
def caja_(v=1.0): t = t_(.22); return (filtro(rng.randn(len(t)), [900, 7000], "band") * np.exp(-t * 22) * .5 + np.sin(2 * np.pi * 190 * t) * np.exp(-t * 28) * .4) * v
def plato(v=1.0, d=.06): t = t_(d); return filtro(rng.randn(len(t)), 7500, "high") * np.exp(-t * 60) * v * .30
def madera(v=1.0): t = t_(.09); return np.sin(2 * np.pi * 870 * t) * np.exp(-t * 60) * v * .4


class Pista:
    """Una pista que se repite: lo que se pasa del final cae otra vez al principio, así no se nota la costura."""
    def __init__(self, compases, bpm): self.b = 60 / bpm; self.n = int(round(compases * 4 * self.b * SR)); self.L = np.zeros(self.n); self.R = np.zeros(self.n); self.EL = np.zeros(self.n); self.ER = np.zeros(self.n)
    def pon(self, x, tiempo, pan=0.0, eco=.25):
        i = int(round(tiempo * self.b * SR)); l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4); k = (np.arange(len(x)) + i) % self.n
        for buf, g in ((self.L, l), (self.R, r), (self.EL, l * eco), (self.ER, r * eco)): np.add.at(buf, k, x * g) if len(x) > self.n else self._suma(buf, x * g, i % self.n)
    def _suma(self, buf, x, i): m = min(len(x), self.n - i); buf[i:i + m] += x[:m]; buf[:len(x) - m] += x[m:]
    def agacha(self, tiempos, f=.45, d=.22):
        g = np.ones(self.n); m = int(d * SR); c = 1 - f * (1 - np.linspace(0, 1, m)) ** 1.6
        for q in tiempos: i = int(q * self.b * SR) % self.n; h = min(m, self.n - i); g[i:i + h] = np.minimum(g[i:i + h], c[:h])
        return g
    def mezcla(self, cola=1.8, humedo=.9, corte=5200, ganancia=.78):
        m = int(cola * SR); d = np.exp(-np.linspace(0, 6.2, m)); out = []
        for seco, e in ((self.L, self.EL), (self.R, self.ER)): ir = filtro(rng.randn(m), corte) * d; ir /= np.sqrt((ir ** 2).sum()); w = fftconvolve(np.concatenate([e, e]), ir)[self.n:2 * self.n]; out.append(seco + w * humedo)
        x = np.stack(out, 1); x = x - x.mean(0); x = np.concatenate([x[-SR:], x]); x = (filtro(x.T, 55, "high") + 1.1 * filtro(x.T, 800, "high")).T[SR:]   # presencia, para bocinas de celular
        x = np.tanh(x / np.percentile(np.abs(x), 99.7) * .6); return x / np.abs(x).max() * ganancia

ACORDES = {"Am9": ["A2", "E3", "C4", "B4"], "Fmaj": ["F2", "C3", "A3", "E4"], "C": ["C3", "G3", "E4", "D4"], "G": ["G2", "D3", "B3", "A4"], "Em": ["E2", "B2", "G3", "D4"], "Dm": ["D3", "A3", "F4", "E4"], "E7": ["E2", "B2", "G#3", "D4"], "Am": ["A2", "E3", "C4", "A4"], "A#": ["A#2", "F3", "D4", "A4"]}


# ---------------------------------------------------------------- canciones
def menu():
    p = Pista(16, 84); prog = ["Am9", "Fmaj", "C", "G", "Am9", "Fmaj", "Em", "G"] * 2
    mel = {0: [("E5", 0), ("C5", 1.5), ("B4", 2), ("A4", 3)], 1: [("C5", .5), ("E5", 2)], 2: [("G5", 0), ("E5", 1), ("D5", 2.5)], 3: [("D5", 0), ("B4", 1.5), ("A4", 2.5)], 4: [("E5", 0), ("A5", 1.5), ("G5", 2), ("E5", 3)], 5: [("C5", .5), ("D5", 1.5), ("E5", 2.5)], 6: [("B4", 0), ("D5", 1), ("G5", 2)], 7: [("A4", 0)]}
    for c, a in enumerate(prog):
        q = c * 4; notas = ACORDES[a]
        for k, n in enumerate(notas): p.pon(colchon(hz(n), 4 * p.b, 6 if k else 4) * .62, q, (k - 1.5) * .35, .5)
        p.pon(bajo(hz(notas[0]) / (2 if hz(notas[0]) > 90 else 1), 1.9 * p.b, .8), q, 0, .05); p.pon(bajo(hz(notas[0]) / (2 if hz(notas[0]) > 90 else 1), .8 * p.b, .55), q + 2.5, 0, .05)
        arp = [notas[1], notas[2], notas[3], notas[2]]
        for k in range(8): p.pon(kalimba(hz(arp[k % 4]) * (2 if k % 4 == 3 else 1), 1.2, .30 + .10 * (k % 2 == 0)), q + k * .5, .5 * (-1) ** k, .45)
        for n, d in mel[c % 8]: p.pon(diapason(hz(n), 2.6, .62 if c >= 8 else .46), q + d, .15, .6)
        if c >= 4: [p.pon(plato(.22 + .16 * (k % 2)), q + k * .5 + .02 * (k % 2), .3, .15) for k in range(8)]
        if c >= 8: p.pon(bombo(.42), q, 0, .05); p.pon(bombo(.30), q + 2.5, 0, .05); p.pon(madera(.35), q + 1, -.3, .4); p.pon(madera(.35), q + 3, -.3, .4)
    return p.mezcla(2.4, 1.0)

def capitulo1():
    p = Pista(24, 98); prog = ["Am", "Fmaj", "C", "G", "Am", "Fmaj", "Dm", "Em"] * 3; gol = []
    esc = ["A3", "C4", "D4", "E4", "G4", "A4", "C5", "D5", "E5"]; pat = [0, 3, 5, 3, 6, 5, 3, 1]
    for c, a in enumerate(prog):
        q = c * 4; notas = ACORDES[a]; sec = c // 8; raiz = hz(notas[0]) / (2 if hz(notas[0]) > 90 else 1)
        for k, n in enumerate(notas): p.pon(colchon(hz(n), 4 * p.b, 4) * .42, q, (k - 1.5) * .4, .45)
        for d, l in ((0, .9), (1.5, .4), (2, .9), (3.5, .4)): p.pon(bajo(raiz, l * p.b, .74), q + d, 0, .04)
        for k in range(8):
            i = (pat[k] + [0, 1, 2, 1, 0, 1, 3, 2][c % 8]) % 9
            if sec != 1 or k % 2 == 0: p.pon(marimba(hz(esc[i]), .5, .46 if k % 2 == 0 else .32), q + k * .5, .45 * (-1) ** k, .32)
            if sec == 2 and k % 4 == 2: p.pon(marimba(hz(esc[i]) * 2, .5, .24), q + k * .5 + .25, .5, .4)
        if sec == 1: [p.pon(diapason(hz(n), 2.4, .5), q + d, -.1, .55) for n, d in {0: [("E5", 0), ("G5", 2)], 1: [("A5", 0), ("G5", 1.5), ("E5", 3)], 2: [("D5", 0), ("E5", 2)], 3: [("B4", 0), ("D5", 2)], 4: [("E5", 0), ("A5", 1), ("C6", 2)], 5: [("A5", 0), ("G5", 2)], 6: [("F5", 0), ("E5", 1), ("D5", 2)], 7: [("E5", 0)]}[c % 8]]
        for k in range(4): p.pon(bombo(.62), q + k, 0, .03); gol.append(q + k)
        for k in (1, 3): p.pon(caja_(.30), q + k, .05, .25)
        for k in range(8): p.pon(plato(.34 if k % 2 else .16), q + k * .5, .35, .08)
        if c % 4 == 3: p.pon(madera(.5), q + 3.5, -.4, .4); p.pon(madera(.4), q + 3.75, .4, .4)
    g = p.agacha(gol, .28); p.L *= g; p.R *= g; return p.mezcla(1.5, .7)

def capitulo2():
    p = Pista(24, 110); prog = ["Am", "Am", "Fmaj", "Fmaj", "Dm", "Dm", "E7", "E7"] * 3; gol = []
    for c, a in enumerate(prog):
        q = c * 4; notas = ACORDES[a]; sec = c // 8; raiz = hz(notas[0]) / (2 if hz(notas[0]) > 90 else 1)
        for k, n in enumerate(notas[1:]): p.pon(colchon(hz(n), 4 * p.b, 6, .006) * .40, q, (k - 1) * .6, .4)
        for k in range(16):
            if k % 4 != 0 or sec == 0: p.pon(pulso(raiz * (2 if k % 8 == 6 else 1), .22 * p.b, .50 if k % 4 == 2 else .34, 500 + 500 * sec + 260 * np.sin(c * .8)), q + k * .25, 0, .05)
        mel = [notas[2], notas[3], notas[1], notas[2], notas[3], notas[2]]
        for k, d in enumerate((0, .75, 1.5, 2, 2.75, 3.5)): p.pon(kalimba(hz(mel[k]) * (2 if (c + k) % 3 == 0 else 1), .9, .44), q + d, .55 * (-1) ** k, .45)
        if sec >= 1: [p.pon(diapason(hz(notas[3]) * m, 2.2, .36), q + d, .1, .6) for m, d in ((1, 0), (1.5 if a != "E7" else 1.0, 2))]
        for k in range(4): p.pon(bombo(.78), q + k, 0, .03); gol.append(q + k)
        for k in (1, 3): p.pon(caja_(.44), q + k, 0, .22)
        for k in range(16): p.pon(plato(.30 if k % 4 == 2 else .13), q + k * .25, .3 * (-1) ** k, .06)
    g = p.agacha(gol, .42); p.L *= g; p.R *= g; return p.mezcla(1.4, .6)

def jefe():
    p = Pista(24, 128); prog = ["Am", "Am", "A#", "A#", "Am", "Am", "Fmaj", "E7"] * 3; gol = []
    for c, a in enumerate(prog):
        q = c * 4; notas = ACORDES[a]; sec = c // 8; raiz = hz(notas[0]) / (2 if hz(notas[0]) > 90 else 1)
        for k, n in enumerate(notas[1:]): p.pon(colchon(hz(n), 4 * p.b, 8, .008) * .36, q, (k - 1) * .6, .35)
        for k in range(16): p.pon(pulso(raiz * [1, 1, 2, 1, 1, 2, 1, 1.5 if a != "E7" else 1.0][k % 8], .2 * p.b, .60 if k % 4 == 0 else .42, 900 + 420 * sec), q + k * .25, 0, .04)
        for k, d in enumerate((0, 1.5, 3) if c % 2 == 0 else (.5, 2, 2.5, 3.5)): p.pon(pulso(hz(notas[1 + (k + c) % 3]) * 2, .3 * p.b, .44, 2600), q + d, .5 * (-1) ** k, .5)
        if sec == 2: [p.pon(diapason(hz(notas[1 + k % 3]) * 2, 1.4, .34), q + k, .3 * (-1) ** k, .5) for k in range(4)]
        for d in (0, .75, 1.5, 2, 2.75, 3.25): p.pon(bombo(.86), q + d, 0, .02)
        gol += [q, q + 1.5, q + 2]
        for k in (1, 3): p.pon(caja_(.62), q + k, 0, .25)
        if c % 8 == 7: [p.pon(caja_(.3 + .05 * k), q + 2 + k * .25, 0, .2) for k in range(8)]
        for k in range(16): p.pon(plato(.36 if k % 2 == 0 else .2), q + k * .25, .25, .05)
    g = p.agacha(gol, .4); p.L *= g; p.R *= g; return p.mezcla(1.2, .5)

def final():
    p = Pista(12, 66); prog = ["Am9", "Fmaj", "C", "G", "Fmaj", "C", "Dm", "Em", "Fmaj", "G", "Am9", "Am9"]
    mel = [[("E5", 0), ("C5", 2)], [("A4", 0), ("C5", 1), ("E5", 2)], [("G5", 0), ("E5", 2)], [("D5", 0), ("B4", 2)], [("A4", 0), ("C5", 1.5), ("F5", 2.5)], [("E5", 0), ("G5", 2)], [("F5", 0), ("E5", 1), ("D5", 2)], [("B4", 0), ("E5", 2)], [("A5", 0), ("G5", 1), ("E5", 2)], [("D5", 0), ("G5", 2)], [("E5", 0), ("A5", 2)], [("A4", 0)]]
    for c, a in enumerate(prog):
        q = c * 4; notas = ACORDES[a]
        for k, n in enumerate(notas): p.pon(colchon(hz(n), 4 * p.b, 4) * .6, q, (k - 1.5) * .4, .6); p.pon(kalimba(hz(n) * 2, 1.6, .28), q + k * .5 + 1, .4 * (-1) ** k, .6)
        for n, d in mel[c]: p.pon(diapason(hz(n), 3.4, .72), q + d, 0, .7)
        p.pon(bajo(hz(notas[0]) / (2 if hz(notas[0]) > 90 else 1), 3 * p.b, .5), q, 0, .1)
    lluvia = filtro(rng.randn(p.n), [1400, 9000], "band") * .035; p.L += lluvia; p.R += np.roll(lluvia, 9000); return p.mezcla(3.0, 1.1)


# ---------------------------------------------------------------- efectos
def sala(x, cola=.9, humedo=.35):
    m = int(cola * SR); ir = filtro(rng.randn(m), 5000) * np.exp(-np.linspace(0, 6.5, m)); ir /= np.sqrt((ir ** 2).sum()); y = np.concatenate([x, np.zeros(m)]); w = fftconvolve(x, ir); y[:len(w)] += w * humedo; return y
def barrido(f0, f1, d, k=1.0): t = t_(d); return np.sin(2 * np.pi * np.cumsum(f0 * (f1 / f0) ** ((t / d) ** k)) / SR)
def ruido(d, f, tipo="band"): return filtro(rng.randn(int(d * SR)), f, tipo)
def capas(*xs):
    n = max(int(o * SR) + len(x) for x, o in xs); y = np.zeros(n)
    for x, o in xs: i = int(o * SR); y[i:i + len(x)] += x
    return y
def bucle(x, cruce=.35):
    m = int(cruce * SR); y = x[:-m].copy(); r = np.linspace(0, 1, m); y[:m] = y[:m] * np.sqrt(r) + x[-m:] * np.sqrt(1 - r); return y

def efectos():
    e = {}; T = lambda d, k: np.exp(-t_(d) * k)
    e["paso"] = ruido(.09, [500, 2400]) * T(.09, 60) * .5 + np.sin(2 * np.pi * 220 * t_(.09)) * T(.09, 55) * .3
    e["boton"] = marimba(hz("E5"), .22, .8); e["volver"] = marimba(hz("A4"), .22, .8); e["panel"] = capas((marimba(hz("A4"), .3, .5), 0), (marimba(hz("E5"), .3, .6), .06))
    e["error"] = capas((pulso(160, .1, .9), 0), (pulso(120, .16, .9), .12))
    e["agarrar"] = ruido(.06, [900, 5000]) * T(.06, 60) * .4 + np.sin(2 * np.pi * 330 * t_(.06)) * T(.06, 50) * .4; e["riel"] = ruido(.03, [1800, 6000]) * T(.03, 150) * .6
    for h in range(1, 5): e["tono_%d" % h] = sala(sum(np.sin(2 * np.pi * 110 * h * p * t_(.5)) / p ** 1.6 for p in (1, 2, 3)) * T(.5, 6) * env(int(.5 * SR), .004, .1) * .5, .4, .2)
    e["fase"] = capas((madera(.9), 0), (np.sin(2 * np.pi * 660 * t_(.12)) * T(.12, 30) * .3, .01))
    e["chispa"] = sala(capas((diapason(hz("E5"), .7, .7), 0), (diapason(hz("A5"), .8, .7), .06), (diapason(hz("C6"), 1.0, .7), .12)), 1.0, .5)
    e["compuerta_abre"] = sala(barrido(90, 180, .34) * env(int(.34 * SR), .03, .1) * .6 + ruido(.34, [300, 1800]) * .2, .5, .3); e["compuerta_cierra"] = sala(capas((barrido(180, 80, .24) * env(int(.24 * SR), .01, .05) * .6, 0), (bombo(.8), .2)), .5, .3)
    e["muerte"] = sala(capas((ruido(.5, [200, 5000]) * T(.5, 7) * .8, 0), (barrido(520, 60, .5, .7) * T(.5, 5) * .7, 0)), .7, .35); e["renace"] = sala(barrido(220, 660, .22) * env(int(.22 * SR), .02, .12) * .4, .6, .5)
    e["eco_revienta"] = sala(capas((ruido(.3, [500, 7000]) * T(.3, 13) * .8, 0), (barrido(900, 120, .28) * T(.28, 9) * .6, 0)), .6, .35); e["eco_hambre"] = sala(barrido(420, 150, .5) * env(int(.5 * SR), .02, .3) * .35, .7, .5)
    e["sello"] = sala(capas((bombo(.7), 0), (diapason(hz("A5"), .8, .7), .01)), .7, .3); e["desbloqueo"] = sala(capas(*[(diapason(hz(n), 1.0, .55), i * .08) for i, n in enumerate(("A4", "C5", "E5", "A5", "C6"))]), 1.2, .5)
    e["ganar"] = sala(capas(*[(kalimba(hz(n), 1.4, .9), i * .11) for i, n in enumerate(("A4", "C5", "E5", "G5", "A5"))], (colchon(hz("A3"), 1.2, 5) * 1.2, .44), (colchon(hz("E4"), 1.2, 5), .44), (colchon(hz("C5"), 1.2, 4), .44)), 1.4, .5)
    e["sonar"] = sala(np.sin(2 * np.pi * 880 * t_(1.0)) * T(1.0, 5) * env(int(SR), .004, .2) * .5, 1.8, .8); e["cuenta"] = madera(.8)
    e["etapa"] = sala(capas((barrido(50, 130, 1.2) * env(int(1.2 * SR), .3, .4) * .9, 0), (ruido(1.2, [80, 900]) * env(int(1.2 * SR), .5, .3) * .9, 0), (pulso(55, .7, 1.4, 700), .9)), 1.0, .4)
    e["apagado"] = sala(capas((barrido(240, 28, 2.4, .8) * env(int(2.4 * SR), .02, .8) * .8, 0), (ruido(2.0, [60, 700]) * T(2.0, 2) * .7, 0)), 1.6, .5); e["comprar"] = sala(capas((madera(.7), 0), (diapason(hz("G5"), .6, .6), .05), (diapason(hz("C6"), .9, .6), .13)), .9, .45)
    t = t_(2.6); e["eco_bucle"] = bucle((np.sin(2 * np.pi * 92 * t) + .6 * np.sin(2 * np.pi * 138 * t + 3 * np.sin(2 * np.pi * 5 * t))) * (.55 + .45 * np.sin(2 * np.pi * 7 * t)) * .5 + ruido(2.6, [300, 1200]) * .12)
    t = t_(4.4); e["ola_bucle"] = bucle(filtro(rng.randn(len(t)), 420) * 2.2 * (.8 + .2 * np.sin(2 * np.pi * .9 * t)) + np.sin(2 * np.pi * 41 * t) * .6); e["motor_bucle"] = bucle((np.sin(2 * np.pi * 55 * t) + .5 * np.sin(2 * np.pi * 110 * t + 2 * np.sin(2 * np.pi * 9 * t))) * .5 + filtro(rng.randn(len(t)), 260) * 1.3)
    t = t_(2.4); e["centinela_bucle"] = bucle(np.sin(2 * np.pi * 330 * t + 4 * np.sin(2 * np.pi * 2.5 * t)) * .25 + np.sin(2 * np.pi * 165 * t) * .3)
    return e


def guarda_wav(ruta, x, pico=.85): x = np.nan_to_num(x); x = x / max(np.abs(x).max(), 1e-6) * pico; wavfile.write(ruta, SR, (x * 32767).astype(np.int16))

if __name__ == "__main__":
    solo = sys.argv[1:]; os.makedirs(AUDIO + "/Sfx", exist_ok=True); os.makedirs(AUDIO + "/Musica", exist_ok=True)
    PICOS = {"paso": .35, "boton": .5, "volver": .5, "panel": .5, "riel": .3, "agarrar": .5, "fase": .5, "cuenta": .5, "renace": .45, "error": .5}
    if not solo or "sfx" in solo:
        for k, x in efectos().items(): guarda_wav(AUDIO + "/Sfx/sfx_%s.wav" % k, x, PICOS.get(k, .8))
    for n, f in (("menu", menu), ("capitulo1", capitulo1), ("capitulo2", capitulo2), ("jefe", jefe), ("final", final)):
        if solo and n not in solo: continue
        x = f(); w = "/tmp/%s.wav" % n; wavfile.write(w, SR, (x * 32767).astype(np.int16))
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", w, "-c:a", "libvorbis", "-q:a", "4", AUDIO + "/Musica/mus_%s.ogg" % n], check=True); print(n, round(len(x) / SR, 1), "s")
