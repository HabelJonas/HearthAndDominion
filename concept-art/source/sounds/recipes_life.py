"""Creatures, nature, instruments, the interface and one sound for every building. All notes belong to A minor, like the theme of the game."""
from recipes_action import *
NOTE = {n: i for i, n in enumerate(['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B'])}
def hz(n): return 440 * 2 ** ((NOTE[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)

# ---------- instruments ----------
def pluck(n, d=1.4, soft=.45, r=None):
    """a gut string: noise that runs around in a loop and loses its edge"""
    r = r or rng(3); f = hz(n) if isinstance(n, str) else n; p = SR / f; N = int(p); x = lp(r.uniform(-1, 1, N), 900 + 5200 * soft); buf = x.tolist(); out = [0.0] * int(d * SR); keep = .5 ** (1 / (f * min(d, 2.2) * .28)); i = 0; frac = p - N; last = 0.0
    for k in range(len(out)): v = buf[i]; w = buf[(i + 1) % N]; out[k] = v; buf[i] = keep * ((1 - .5 * (1 - frac)) * v * .5 + (1 + .5 * (1 - frac)) * w * .5); i = (i + 1) % N
    y = np.array(out); return norm(y - lp(y, 40), 1) * env(d, .001, d * .5, d * .5, 3)
def bell(n, d=3.2, strike=1.0):
    f = hz(n) if isinstance(n, str) else n; return modes(d, [(f * .5, .5, d * 1.3), (f, .8, d), (f * 1.19, .55, d * .8), (f * 1.5, .3, d * .6), (f * 2, .75, d * .55), (f * 2.51, .3, d * .35), (f * 3.01, .28, d * .3), (f * 4.17, .2 * strike, d * .18), (f * 5.43, .13 * strike, d * .12), (f * 6.8, .08 * strike, d * .08)], rng(int(f)), .0012)
def swell(d, a=.07, rel=.2): t = T(d); return np.interp(t, [0, a, a * 2.2, d - rel, d], [0, 1, .86, .8, 0])
def horn(n, d=.8, bright=1.0, a=.06, rel=.18, vib=4.6):
    f = hz(n) if isinstance(n, str) else n; t = T(d); e = swell(d, a, rel); w = f * (1 - .035 * np.exp(-t * 32)) * (1 + .004 * np.sin(2 * np.pi * vib * t) * np.clip(t * 3 - .5, 0, 1)); ph = 2 * np.pi * np.cumsum(w) / SR; y = np.zeros_like(t)
    for k in range(1, 18):
        if f * k > 9000: break
        y += np.sin(ph * k + k) * e ** (1 + k * .22 / bright) / k ** (1.0 / bright) * np.exp(-((f * k - 700) / 2600) ** 2 * .5)
    return y + lp(noise(d, rng(int(f))), 1500) * e * .02
def reed(n, d=.6, a=.03, rel=.09):
    """the aulos of the Greeks: a double reed with a nasal tone"""
    f = hz(n) if isinstance(n, str) else n; t = T(d); e = swell(d, a, rel); w = f * (1 + .012 * np.sin(2 * np.pi * 5.8 * t) * np.clip(t * 4, 0, 1) - .03 * np.exp(-t * 45)); ph = 2 * np.pi * np.cumsum(w) / SR; y = sum(np.sin(ph * k) * (1 if k % 2 else .55) / k ** .75 for k in range(1, 14) if f * k < 9000); return shape(y, {60: -14, 300: -3, 1100: 4, 2600: 5, 5000: -8, 12000: -24}) * e
def choir(n, d=1.8, vowel='a', a=.35, rel=.6, seed=2):
    f = hz(n) if isinstance(n, str) else n; t = T(d); r = rng(seed + int(f)); y = np.zeros_like(t)
    for v in range(5): w = f * 2 ** (r.uniform(-.13, .13) / 12) * (1 + .006 * np.sin(2 * np.pi * r.uniform(4.6, 5.8) * t + r.uniform(0, 6))); ph = 2 * np.pi * np.cumsum(w) / SR + r.uniform(0, 6); y += sum(np.sin(ph * k) / k for k in range(1, 26) if f * k < 7000)
    bands = {'a': ((750, 5, 1), (1200, 6, .6), (2650, 9, .22)), 'o': ((430, 5, 1), (820, 6, .5), (2500, 9, .1)), 'u': ((330, 5, 1), (720, 6, .22), (2300, 9, .06))}[vowel]; return norm(sum(bp(y, q, w * .5) * g for q, w, g in bands), 1) * swell(d, a, rel)
def organ(n, d=2.0): f = hz(n); t = T(d); return sum(np.sin(2 * np.pi * f * k * t + k) * g for k, g in ((1, 1), (2, .7), (3, .28), (4, .42), (6, .16), (8, .2))) * swell(d, .05, .35)
def drum(r, f=88, d=.45, skin=1.0): return mix((sweep(d, f * 1.5, f * .92, .3) * env(d, .001, .005, d * .8), 0, 1.2), (bp(noise(.05, r), 900, .7) * env(.05, .0005, 0, .02), 0, .6 * skin), (lp(noise(.14, r), 420) * env(.14, .001, 0, .06), 0, .7))
def tune(play, notes, gap, g=1.0, **k): return mix(*[(play(n, **k), i * gap, g) for i, n in enumerate(notes) if n])

# ---------- creatures: a throat with a moving mouth ----------
def throat(r, d, pitch, mouth, rough=.02, breath=.12, growl=0):
    """pitch and mouth are given as lists over the time of the sound; the mouth has three resonances"""
    t = T(d); k = t / d; f = np.interp(k, np.linspace(0, 1, len(pitch)), pitch) * (1 + rough * np.interp(k, np.linspace(0, 1, max(4, int(d * 45))), r.standard_normal(max(4, int(d * 45))))); ph = 2 * np.pi * np.cumsum(f) / SR; y = np.zeros_like(t); top = max(pitch)
    for h in range(1, 40):
        if top * h > 10000: break
        y += np.sin(ph * h) / h ** .85
    if growl: y *= 1 - .75 * (.5 + .5 * np.sin(2 * np.pi * np.cumsum(growl * (1 + .2 * np.interp(k, np.linspace(0, 1, 30), r.standard_normal(30)))) / SR))
    y = y / 3 + noise(d, r) * breath; out = np.zeros_like(t); steps = 12; n = len(t); win = np.hanning(2 * n // steps + 2)
    for s in range(steps + 1):
        c = s * n // steps; a, b = max(0, c - n // steps), min(n, c + n // steps); m = [np.interp(s / steps, np.linspace(0, 1, len(q)), q) for q in mouth]; seg = np.zeros(n); w = win[a - c + n // steps:b - c + n // steps]; seg[a:b] = y[a:b] * w; e = min(n, b + 2000); piece = seg[a:e]; out[a:e] += bp(piece, m[0], 4) + bp(piece, m[1], 6) * .7 + bp(piece, m[2], 8) * .35
    return out * np.interp(k, [0, .06, .8, 1], [0, 1, .8, 0])
def whinny(r): d = r.uniform(1.15, 1.4); t = T(d); p = [r.uniform(620, 720), r.uniform(1050, 1250), 1020, 900, 760, 640, 520, 430]; y = throat(r, d, p, ([900, 1300, 1100, 900], [2100, 2500, 2300, 1900], [3600, 3800, 3500, 3200]), .02, .14); return room(y * (1 - .55 * np.clip(t * 4 - .8, 0, 1) * (.5 + .5 * np.sin(2 * np.pi * 11.5 * t))), .3, .12)
def snort(r): d = .5; t = T(d); return bp(noise(d, r), 620, .7) * (1 - .8 * (.5 + .5 * np.sin(2 * np.pi * 27 * t))) * env(d, .03, .1, .25) * 2 + hp(noise(d, r), 2600) * env(d, .02, .05, .2) * .2
def grunt(r): return mix(*[(throat(r, .2, [r.uniform(75, 95), 118, 80], ([330, 480, 360], [900, 1150, 950], [2300, 2500, 2300]), .06, .5, 33), i * .27, r.uniform(.6, 1)) for i in range(r.integers(2, 4))])
def growl(r): return throat(r, 1.1, [70, 84, 92, 74], ([420, 620, 700, 480], [1050, 1350, 1450, 1100], [2500, 2700, 2700, 2500]), .05, .5, 28)
def howl(r): p = r.uniform(.94, 1.08); return room(throat(r, 2.6, [300 * p, 470 * p, 600 * p, 622 * p, 618 * p, 610 * p, 560 * p, 400 * p], ([420, 640, 700, 620, 460], [900, 1200, 1250, 1150, 950], [2500, 2600, 2700, 2600, 2500]), .004, .035), .9, .5)
def bark(r, p=1.0): return throat(r, .16, [r.uniform(230, 270) * p, 330 * p, 170 * p], ([620, 900, 560], [1500, 1900, 1400], [2900, 3100, 2800]), .05, .5)
def bite(r): return mix((growl(r)[:int(.35 * SR)] * env(.35, .01, .2, .1), 0, .8), (bark(r, .8), .2, 1.1), (crack(r, .015, 1500, 6000), .3, .6))
def bleat(r): return throat(r, .42, [430, 470, 440, 390], ([700, 850, 650], [1700, 1900, 1650], [3000, 3100, 2900]), .02, .16, 17)
def cluck(r): return mix(*[(throat(r, .07, [r.uniform(620, 760), 980, 700], ([950, 1300, 900], [2200, 2600, 2100], [3800, 4000, 3700]), .02, .1), i * .15 + r.uniform(0, .03), 1) for i in range(3)], (throat(r, .34, [760, 1150, 1320, 900], ([1000, 1500, 1100], [2300, 2800, 2300], [3900, 4100, 3800]), .02, .1), .5, 1))
def moo(r): return throat(r, 1.35, [128, 158, 172, 166, 122], ([280, 420, 620, 560, 320], [760, 900, 1100, 1000, 780], [2200, 2300, 2400, 2300, 2200]), .012, .08)
def roar(r): a = throat(r, 1.9, [58, 92, 104, 90, 50], ([360, 720, 860, 640, 380], [980, 1500, 1700, 1300, 1000], [2400, 2900, 3000, 2700, 2400]), .07, .9, 24); b = throat(r, 1.9, [41, 63, 70, 60, 38], ([210, 330, 380, 300, 210], [640, 900, 950, 800, 640], [1700, 1900, 2000, 1800, 1700]), .06, .7, 19); return room(sat(norm(mix((a, 0, 1), (b, 0, 1.1)), 1), 2.2), .8, .35)
def bellow(r): return room(sat(norm(mix((throat(r, 1.5, [82, 126, 134, 118, 70], ([300, 560, 640, 520, 300], [820, 1050, 1150, 1000, 800], [2200, 2400, 2500, 2300, 2200]), .035, .35, 21), 0, 1), (throat(r, 1.5, [55, 84, 89, 79, 47], ([200, 330, 380, 320, 200], [600, 760, 800, 740, 600], [1700, 1800, 1900, 1800, 1700]), .03, .4), 0, .8)), 1), 1.8), .6, .3)
def lion(r): return room(sat(norm(throat(r, 1.7, [74, 118, 126, 96, 58], ([340, 620, 680, 480, 330], [900, 1250, 1300, 1050, 880], [2300, 2600, 2700, 2400, 2300]), .08, 1.0, 26), 1), 2), .7, .3)
def horsefall(r): return mix((whinny(r)[:int(.7 * SR)] * env(.7, .01, .4, .2), 0, .8), (thud(r, 74, .35), .55, 1.3), (rustle(r, .3, 30, 1, 900, 4000), .55, .4))

# ---------- nature ----------
def bird(r):
    kind = r.integers(0, 4); y = []; f0 = r.uniform(2700, 4600)
    if kind == 0: y = [(sweep(.07, f0, f0 * r.uniform(1.2, 1.5)) * env(.07, .01, .02, .03), i * .13, 1) for i in range(r.integers(3, 6))]
    elif kind == 1: y = [(sweep(.11, f0 * 1.35, f0 * .85) * env(.11, .01, .03, .05), i * .21, 1) for i in range(r.integers(2, 4))]
    elif kind == 2: t = T(.6); y = [(np.sin(2 * np.pi * np.cumsum(f0 * (1 + .09 * np.sin(2 * np.pi * 27 * t))) / SR) * np.sin(np.pi * t / .6), 0, 1)]
    else: y = [(sweep(.05 + .03 * (i % 2), f0 * (1 + .18 * (i % 3)), f0 * (1.1 + .1 * (i % 2))) * env(.05 + .03 * (i % 2), .006, .02, .02), i * .1, 1) for i in range(r.integers(5, 9))]
    return room(mix(*y), .5, .25)
def gull(r): p = r.uniform(.9, 1.12); return room(mix(*[(throat(r, .34, [1150 * p, 1750 * p, 1600 * p, 1080 * p], ([1400, 2100, 1500], [2900, 3500, 2900], [4800, 5200, 4800]), .02, .06), i * .42, 1 - i * .2) for i in range(r.integers(2, 4))]), .4, .15)
def crow(r): p = r.uniform(.88, 1.1); n = r.integers(2, 5); return room(mix(*[(sat(norm(throat(r, .31, [395 * p, 505 * p, 490 * p, 380 * p], ([880, 1180, 1120, 900], [1500, 1850, 1750, 1500], [2600, 2900, 2800, 2600]), .06, .5, 62), 1), 1.7), i * r.uniform(.43, .5), 1 - .13 * i) for i in range(n)]), 1.3, .34)
def loop(x, cross=1.2): n = int(cross * SR); k = np.linspace(0, 1, n); y = x[:-n].copy(); y[:n] = y[:n] * np.sqrt(k) + x[-n:] * np.sqrt(1 - k); return y
def waves(r): d = 13.2; t = T(d); y = np.zeros_like(t); base = lp(noise(d, r), 420) * .8; \
    e = sum(np.exp(-((t - c) / w) ** 2) * g for c, w, g in ((1.4, 1.5, .9), (5.3, 1.7, 1), (9.4, 1.6, .85), (12.6, 1.5, .9))); return loop(base * (.35 + .65 * e) + bp(noise(d, r), 1500, .5) * e ** 1.6 * .8 + hp(noise(d, r), 4200) * e ** 2.4 * .22)
def wind(r): d = 11.2; t = T(d); k = lambda n: np.interp(t, np.linspace(0, d, n), r.uniform(.25, 1, n)); return loop(bp(noise(d, r), 330, .8) * k(9) * 1.3 + bp(noise(d, r), 760, 1.6) * k(11) ** 2 * .6 + lp(noise(d, r), 160) * k(6) * .8)
def fire(r): d = 6.2; t = T(d); k = np.interp(t, np.linspace(0, d, 40), r.uniform(.6, 1, 40)); return loop(lp(noise(d, r), 260) * k * 1.9 + bp(noise(d, r), 850, .6) * k ** 2 * .3 + crackle(r, d, 15) * 1.1)
def thunder(r): t = T(3.4); return mix((crack(r, .12, 500, 7000), 0, 1.3), (sat(lp(noise(3.4, r), 190) * np.interp(t, [0, .03, .5, .8, 1.4, 1.7, 3.4], [0, 1, .5, .8, .35, .5, 0]) * 3.4, 1.6), .02, 1.3), (rubble(r, 1.4, 26), .05, .5), (lp(noise(1.6, r), 900) * env(1.6, .01, .1, .7), .02, .8))
def gust(r): d = 2.6; t = T(d); return (bp(noise(d, r), 420, 1.0) * 1.4 + bp(noise(d, r), 1250, 2.2) * .7) * np.sin(np.pi * t / d) ** 1.4
def murmur(r, d=1.5): return sum(throat(r, d, r.uniform(100, 230, 6).tolist(), (r.uniform(300, 750, 8).tolist(), r.uniform(900, 1900, 8).tolist(), [2500, 2600]), .02, .06, r.uniform(3, 6)) for _ in range(7)) / 4
def clapping(r, d=1.4): return grains(r, d, 150, lambda: bp(noise(.02, r), r.uniform(900, 2300), 1.3) * env(.02, .0005, 0, .008), 1.0)

# ---------- the interface ----------
def ui_click(r): return mix((wood(r, 880, .05, .02), 0, 1), (crack(r, .006, 2000, 6000), 0, .3))
def ui_place(r): return mix((thud(r, 92, .22), 0, 1.2), (wood(r, 240, .16, .07), 0, .7), (rustle(r, .16, 20, 1, 1500, 5000), .01, .35))
def ui_no(r): return mix((pluck('A2', .3, .25, r) * env(.3, .001, .05, .08), 0, 1), (pluck('G2', .4, .25, r) * env(.4, .001, .06, .1), .13, 1), (wood(r, 170, .1, .05), .0, .3))
def ui_queue(r): return mix((drum(r, 130, .18), 0, .6), (pluck('E4', .5, .4, r), .0, .5))
def ui_ready(r): return room(mix((pluck('E3', .9, .45, r), 0, .8), (pluck('A3', 1.1, .45, r), .12, 1)), .5, .18)
def ui_built(r): return room(mix((hammer(r), 0, .5), (hammer(r), .16, .7), (tune(pluck, ['A2', 'E3', 'A3'], .13, d=1.4, soft=.45, r=r), .32, .8)), .6, .2)
def ui_better(r): return room(mix((tune(pluck, ['A3', 'C4', 'D4', 'E4'], .1, .6, d=1.3, soft=.6, r=r), 0, 1), (bell('A3', 2.2, .5), .4, .22), (pluck('A2', 1.5, .4, r), 0, .6)), .8, .27)
def ui_notice(r): return room(mix((pluck('E4', .7, .35, r), 0, .6), (pluck('A3', .9, .35, r), .1, .6)), .4, .15)
def ui_trade(r): return mix((store_gold(r), 0, 1), (store_gold(r), .16, .6))
def ui_crate(r): return mix((creak(r, .3, (260, 420), 1, (30, 80)), 0, .5), (wood(r, 260, .16, .07), .26, 1), (store_gold(r), .34, .5), (tune(pluck, ['E3', 'A3', 'C4'], .09, .5, d=1.0, r=r), .4, 1))
def ui_hungry(r): return room(mix((bell('A3', 2.2, .4), 0, .7), (bell('A3', 2.2, .4), .7, .5)), .6, .2)
def ui_relic(r): return room(mix((choir('A3', 2.2, 'a'), 0, .5), (choir('E4', 2.2, 'a'), .1, .5), (choir('C5', 2.0, 'a'), .2, .35), (tune(pluck, ['A3', 'E4', 'A4'], .14, .4, d=1.5, soft=.6, r=r), .3, 1)), 1.2, .38)
def alarm_de(r): return room(mix((horn('E3', .32, 1.15, .035, .08), 0, 1), (horn('A3', .62, 1.2, .035, .2), .32, 1.1), (horn('E3', .3, 1.15, .035, .08), 1.05, 1), (horn('A3', .85, 1.2, .035, .3), 1.36, 1.1), (horn('A2', .85, 1, .05, .3), 1.36, .6), (drum(r, 80), .32, .7), (drum(r, 80), 1.36, .8)), .9, .3)
def alarm_gr(r): return room(mix(*[(horn(n, d, 1.5, .018, .06, 5.5), t, 1) for n, t, d in (('A3', 0, .13), ('A3', .15, .13), ('E4', .3, .42), ('A3', .85, .13), ('A3', 1.0, .13), ('E4', 1.15, .7))], (drum(r, 100), 0, .5), (drum(r, 100), .3, .7), (drum(r, 100), .85, .5), (drum(r, 100), 1.15, .8)), .8, .28)
def fire_de(r): return room(mix(*[(bell('A4', 1.5), i * .2 + r.uniform(0, .024), .75 if i % 2 else 1) for i in range(9)], (bell('A3', 2.6, .6), 0, .35)), .9, .26)
def fire_gr(r): return room(mix(*[(metal(r, 760, .9, .5, 1, 1.6), i * .19 + r.uniform(0, .028), .7 if i % 2 else 1) for i in range(9)], *[(drum(r, 104, .3), i * .38, .6) for i in range(5)]), .8, .24)
def age_de(r):
    p = [(horn(n, d, .92), t, g) for n, t, d, g in (('A2', 0, .4, .8), ('A3', 0, .4, .6), ('E3', .38, .4, .8), ('E4', .38, .4, .5), ('A3', .76, .8, .95), ('C4', .76, .8, .5), ('G3', 1.54, .4, .85), ('B3', 1.54, .4, .45), ('A3', 1.92, 1.9, .95), ('E4', 1.92, 1.9, .55), ('E3', 1.92, 1.9, .6), ('A2', 1.92, 1.9, .8))]
    return room(mix(*p, *[(drum(r, 62, .6), t, 1) for t in (0, .38, .76, 1.54, 1.92, 2.7)], *[(bell('A2', 3.4, .7), 1.92 + i * .8, .34) for i in range(2)], (choir('A2', 2.0, 'o', .3), 1.92, .4)), 1.7, .36)
def age_gr(r):
    p = [(reed(n, d), t, g) for n, t, d, g in (('A3', 0, .3, .55), ('A#3', .28, .24, .5), ('C4', .5, .3, .55), ('E4', .78, .56, .6), ('D4', 1.3, .26, .5), ('E4', 1.54, 1.6, .6), ('A3', 1.54, 1.6, .5))]
    return room(mix(*p, *[(drum(r, 82, .45), t, .9) for t in (0, .26, .39, .78, 1.04, 1.17, 1.54)], *[(tune(pluck, ['A2', 'E3', 'A3', 'C4', 'E4'], .08, .5, d=1.8, soft=.5, r=r), t, g) for t, g in ((.0, .7), (1.54, 1))], (choir('A2', 2.1, 'o'), 1.54, .4), (choir('E3', 2.1, 'o'), 1.54, .35)), 1.4, .34)
def patron_de(r): return room(mix(*[(bell(n, 3.4, .55), i * .62, g) for i, (n, g) in enumerate((('A2', .8), ('E3', .6), ('A2', .75), ('C4', .5), ('A2', .7)))], (organ('A2', 3.6), .2, .16), (organ('E3', 3.4), .5, .12), (choir('A3', 3.0, 'a', .8, 1.1), .5, .42), (choir('E4', 2.8, 'a', .9, 1.1), .8, .34), (choir('C5', 2.4, 'a', .8, 1.0), 1.4, .24)), 1.9, .42)
def patron_gr(r): return room(mix((tune(pluck, ['A2', 'E3', 'A3', 'C4', 'E4', 'A4', 'E4', 'C5', 'A4', 'E5'], .17, .62, d=2.4, soft=.55, r=r), 0, 1), (reed('E4', .5), .9, .3), (reed('D4', .3), 1.4, .28), (reed('E4', 1.3, .05, .5), 1.7, .32), (choir('A2', 2.8, 'o', .7, 1.1), .6, .42), (choir('E3', 2.7, 'o', .8, 1.1), .8, .36), (drum(r, 82, .5), 0, .5), (drum(r, 82, .5), 1.7, .5)), 1.5, .38)
def victory(r):
    c = [(('F2', 'C3', 'F3', 'A3'), 0, .85), (('G2', 'D3', 'G3', 'B3'), .85, .85), (('A2', 'E3', 'A3', 'C4'), 1.7, 1.0), (('F2', 'C3', 'F3', 'A3'), 2.7, .6), (('G2', 'D3', 'G3', 'B3'), 3.3, .6), (('A2', 'E3', 'A3', 'E4'), 3.9, 2.6)]
    return room(mix(*[(horn(n, d * 1.05, 1.05), t, .5) for ns, t, d in c for n in ns], *[(drum(r, 62, .6), t, 1) for t in (0, .42, .85, 1.27, 1.7, 2.2, 2.7, 3.0, 3.3, 3.6, 3.9)], *[(bell(n, 3.6, .7), 3.9 + i * .6, .3) for i, n in enumerate(('A2', 'E3', 'A2', 'E3'))], (choir('A2', 2.7, 'o'), 3.9, .5), (choir('E3', 2.7, 'a'), 3.9, .45)), 1.9, .36)
def defeat(r): return room(mix(*[(horn(n, d, .75, .12, .3), t, .8) for n, t, d in (('A3', 0, .9), ('G3', .85, .9), ('F3', 1.7, .9), ('E3', 2.55, 2.2), ('E2', 2.55, 2.2), ('C4', 0, .9), ('B3', .85, .9), ('A3', 1.7, .9), ('G#3', 2.55, 2.2))], *[(drum(r, 60, .7), t, 1) for t in (0, .85, 1.7, 2.55, 3.3)], (choir('E3', 2.4, 'o'), 2.55, .4), (bell('A2', 3.5, .3), 2.55, .3)), 1.8, .38)

# ---------- blessings ----------
def harvest(r): return room(mix((tune(pluck, ['A2', 'C3', 'E3', 'G3', 'A3', 'C4', 'E4'], .1, .6, d=1.6, soft=.55, r=r), 0, 1), (rustle(r, 1.4, 170), .1, .35), (choir('A3', 2.0), .2, .4)), .9, .3)
def healing(r): return room(mix((choir('A3', 2.3), 0, .5), (choir('C4', 2.3), .08, .4), (choir('E4', 2.3), .16, .45), (bell('A4', 2.4, .3), .3, .14), (bell('E4', 2.4, .3), .6, .12), (tune(pluck, ['E4', 'A4', 'C5'], .18, .25, d=1.3, soft=.7, r=r), .3, 1)), 1.4, .42)
def wrath(r): return room(mix(*[(drum(r, 62, .6), t, 1.2) for t in (0, .3, .6)], (choir('A2', 2.0, 'o', .1), .55, .8), (choir('E3', 2.0, 'o', .1), .55, .6), (horn('A2', 1.6, 1.3, .05), .6, .8), (flame(r, 1.7, .6), .6, .7), (bell('A2', 2.4), .6, .3)), 1.1, .32)
def gift(r): return room(mix((ui_trade(r), .1, .7), (tune(pluck, ['A3', 'C4', 'E4', 'A4'], .11, .55, d=1.4, soft=.6, r=r), 0, 1), (choir('A3', 1.8), .1, .35)), .9, .3)
def storm(r): return mix((gust(r), 0, 1), (thunder(r), .7, .9), (shipsplash(r), .9, .5), (gust(r), 1.4, .8))
def prayer(r): n = [('A3', 'E4'), ('G3', 'D4'), ('F3', 'C4')][r.integers(0, 3)]; return room(mix((choir(n[0], 1.9, 'o', .4, .8), 0, .7), (choir(n[1], 1.9, 'u', .4, .8), .05, .5)), 1.4, .5)
def heal(r): return room(mix((bell('E4', 1.7, .3), 0, .4), (bell('A4', 1.6, .3), .12, .35), (choir('A4', 1.0, 'a', .15, .4), 0, .3)), .7, .3)
def convert(r): return room(mix((choir('A2', 1.8, 'o', .1, .5), 0, .8), (choir('E3', 1.8, 'a', .3, .5), .25, .6), (choir('A3', 1.4, 'a', .3, .5), .55, .5), (bell('A4', 1.8, .4), .7, .2)), 1.2, .4)

# ---------- one sound for every building ----------
def ticks(r, n=7, gap=.07, f=700): return mix(*[(wood(r, f * r.uniform(.95, 1.05), .05, .02), i * gap, .7) for i in range(n)])
def b_hearth(r): return mix((flame(r, 1.7, .8), 0, .9), (bell('A2', 2.2, .4), .0, .3), (metal(r, 940, .4, .2), .35, .22), (pluck('E3', 1.3, .4, r), .1, .5), (pluck('A3', 1.4, .4, r), .26, .5))
def b_house(r): return mix((wood(r, 235, .15, .06), 0, 1), (wood(r, 228, .15, .06), .17, .9), (wood(r, 240, .15, .06), .34, 1), (metal(r, 1500, .12, .05), .68, .3), (creak(r, .5, (260, 420), 1, (18, 58)), .7, .7))
def b_well(r): return mix((creak(r, .7, (380, 560), 1, (20, 56)), 0, .45), (splash(r, .7, 1, 460), .62, 1), (grains(r, .8, 24, lambda: bubble(r, r.uniform(280, 760), .06), 1.2), .75, .7))
def b_store(r): return mix((store_wood(r), 0, .9), (store_food(r), .36, .9), (creak(r, .3, (220, 330)), .1, .3), (store_gold(r), .62, .35))
def b_fisher(r): return mix((splash(r, .8, 1, 380), 0, .5), (gull(r), .1, .5), (cast(r), .55, .6), (creak(r, .5, (170, 260), 1, (10, 24)), .2, .3))
def b_forester(r): return mix((chop(r), 0, .9), (chop(r), .5, 1), (bird(r), .15, .22), (bird(r), .75, .25), (rustle(r, .6, 60), .5, .25))
def b_hunter(r): return room(mix((horn('A3', .3, .9), 0, .7), (horn('E4', .62, .95), .27, .8), (bark(r), 1.0, .6), (bark(r, 1.1), 1.24, .7)), .7, .22)
def b_workshop(r): return mix((saw(r), 0, .8), (hammer(r), .86, 1), (hammer(r), 1.08, .9))
def b_lookout(r): return room(mix((gust(r)[:int(1.6 * SR)] * env(1.6, .3, .6, .5), 0, .5), (horn('E4', .8, .8, .1, .4), .2, .6), (gull(r), .9, .2)), 1.0, .3)
def b_farm(r): return mix((scythe(r), 0, .7), (scythe(r), .42, .6), (cluck(r), .3, .55), (moo(r), .85, .5) if r.random() < .5 else (rustle(r, .8, 90), .8, .4))
def b_barracks(r): return mix(*[(drum(r, 92, .3), t, g) for t, g in ((0, 1), (.18, .6), (.27, .6), (.36, 1), (.54, .7), (.72, 1.1))], (sword(r), .74, .7), (sword(r), 1.02, .55))
def b_archery(r): return mix((bow(r), 0, .9), (arrowhit(r), .3, .8), (bow(r), .52, .8), (arrowhit(r), .84, .9))
def b_dock(r): return room(mix((bell('A4', 1.2), 0, .5), (bell('A4', 1.4), .24, .5), (shipsplash(r), .1, .5), (creak(r, .9, (110, 190), 1, (9, 26)), .4, .5)), .4, .12)
def b_smithy(r): return mix((anvil(r, 1210), 0, .8), (anvil(r, 1210), .3, .55), (anvil(r, 1210), .44, .8), (flame(r, 1.4, .5), .1, .4), (whoosh(r, .5, 250, 700, .6), .7, .4))
def b_stable(r): return mix((whinny(r), 0, .7), (hoof(r), .95, .8), (hoof(r), 1.18, .7), (snort(r), 1.25, .5))
def b_temple_de(r): return room(mix((bell('A3', 3.4), 0, .7), (bell('E4', 2.8), .42, .45), (bell('A3', 3.4), .84, .6), (choir('A3', 2.2, 'o'), .3, .25)), 1.3, .28)
def b_temple_gr(r): return room(mix((tune(pluck, ['A3', 'E4', 'A4', 'B4', 'E5'], .13, .7, d=1.8, soft=.55, r=r), 0, 1), (choir('A3', 2.2, 'a'), .2, .35), (choir('E4', 2.2, 'a'), .35, .25)), 1.2, .32)
def b_siege(r): return mix((ticks(r, 9, .06, 560), 0, .7), (creak(r, .7, (110, 190), 1, (20, 72)), .1, .9), (thud(r, 74, .3), .78, 1.1), (wood(r, 135, .3, .13), .78, 1), (hammer(r), 1.12, .6))
def b_castle(r): return room(mix((horn('A2', 1.3, 1.1), 0, .9), (horn('E3', 1.3, 1.1), .02, .6), (drum(r, 66, .6), 0, 1), (drum(r, 66, .6), .5, .8), (gate_close(r), .55, .6)), 1.0, .28)
def b_palisade(r): return mix((wood(r, 178, .2, .08), 0, 1), (wood(r, 200, .2, .08), .15, .85), (wood(r, 165, .2, .09), .31, 1), (thud(r, 100, .14), .31, .6))
def b_palisadegate(r): return mix((creak(r, .55, (180, 300), 1, (18, 62)), 0, .9), (wood(r, 170, .22, .09), .56, 1), (thud(r, 88, .2), .56, .8))
def b_wall(r): n = int(.5 * SR); return mix((bp(noise(.5, r), 420, .8) * env(.5, .06, .22, .14) * (.6 + .4 * np.sin(2 * np.pi * 31 * T(.5))) * 1.5, 0, .9), (thud(r, 68, .32), .44, 1.4), (rubble(r, .3, 6), .45, .6), (chisel(r), .8, .35), (chisel(r), .98, .4))
def b_gate(r): return mix((rattle(r, .7, 32, 1500), 0, .5), (creak(r, .7, (95, 160), 1, (22, 60)), .02, .6), (thud(r, 64, .38), .72, 1.4), (metal(r, 720, .4, .2), .725, .3))
def b_arrowtower(r): return mix((bow(r), 0, .8), (bow(r), .11, .7), (bow(r), .24, .8), (arrowhit(r), .48, .5), (arrowhit(r), .6, .6))
def b_ballistatower(r): return mix((ticks(r, 10, .055, 640), 0, .7), (creak(r, .5, (190, 300), 1, (30, 80)), .05, .5), (ballista(r), .66, 1))
def b_catapulttower(r): return mix((ticks(r, 6, .07, 430), 0, .7), (catapult(r), .3, 1))
def b_firetower(r): return mix((whoosh(r, .4, 240, 900, .7), 0, .9), (flame(r, 1.8, 1), .22, 1), (bubble(r, 240, .1), .8, .4), (bubble(r, 300, .1), 1.05, .4))
def l_palatinate(r): return room(mix((horn('A3', .28, 1.1), 0, .8), (horn('A3', .28, 1.1), .3, .8), (horn('E4', 1.1, 1.1), .6, .9), (horn('A3', 1.1, 1.0), .6, .6), (drum(r, 78), 0, .8), (drum(r, 78), .3, .8), (drum(r, 78), .6, 1)), 1.0, .3)
def l_corvey(r): return room(mix((tune(choir, ['A2', 'C3', 'D3', 'A2'], .5, .8, d=.85, vowel='o', a=.12, rel=.3), 0, 1), (tune(choir, ['E3', 'G3', 'A3', 'E3'], .5, .5, d=.85, vowel='o', a=.12, rel=.3), 0, 1), (bell('A4', 2.2, .5), 0, .25)), 1.6, .45)
def l_marksburg(r): return room(mix((horn('E3', 1.2, 1.1), 0, .9), (gate_open(r), .1, .6), (gust(r)[:int(1.2 * SR)] * env(1.2, .2, .5, .3), .2, .3)), .9, .28)
def l_kontor(r): return mix((ui_trade(r), 0, .7), (ticks(r, 6, .08, 900), .34, .5), (bell('A4', 1.3), .75, .4), (store_wood(r), .55, .4), (ui_trade(r), 1.05, .5))
def l_armoury(r): return mix((anvil(r, 1210), 0, .7), (scrape(r), .35, .8), (sword(r), .62, .7), (sword(r), .84, .7), (march(r, 2), .3, .4))
def l_cologne(r): return room(mix((bell('A2', 4.2), 0, .8), (bell('E3', 3.8), .5, .6), (bell('C4', 3.4), .85, .45), (bell('A2', 4.2), 1.3, .7), (bell('E3', 3.8), 1.75, .5)), 2.0, .32)
def l_aachen(r): return room(mix(*[(organ(n, 2.3), t, g) for n, t, g in (('A2', 0, .6), ('E3', 0, .4), ('A3', 0, .4), ('C4', .35, .35), ('E4', .7, .35), ('A4', 1.05, .3))], (bell('A3', 2.6), 1.05, .2)), 2.0, .4)
def l_swan(r): return room(mix((tune(pluck, ['A2', 'E3', 'A3', 'B3', 'C4', 'E4', 'A4'], .1, .6, d=2.0, soft=.55, r=r), 0, 1), (horn('A2', 1.4, .75, .2, .6), .5, .5), (horn('E3', 1.4, .75, .2, .6), .5, .4)), 1.6, .38)
def l_agora(r): return mix((murmur(r, 1.7), 0, .7), (ui_trade(r), .35, .6), (tune(pluck, ['E4', 'A4', 'G4', 'A4'], .16, .4, d=1.0, r=r), .5, 1))
def l_delphi(r): return room(mix((gust(r)[:int(2.2 * SR)] * env(2.2, .4, .9, .5), 0, .5), (choir('A2', 2.3, 'u', .5, .9), 0, .8), (choir('E3', 2.3, 'o', .7, .9), .2, .5), (bell('A2', 3.4, .3), .3, .4)), 1.8, .5)
def l_liongate(r): return mix((lion(r), 0, 1), (b_wall(r), .9, .5))
def l_pharos(r): return room(mix((flame(r, 1.9, .8), 0, .7), (shipsplash(r), .3, .5), (horn('A2', 1.4, .8, .15, .5), .2, .7)), .9, .25)
def l_theatre(r): return room(mix((tune(reed, ['A4', 'B4', 'C5', 'A4', 'E5'], .17, .5, d=.24), 0, 1), (drum(r, 104, .3), 0, .7), (drum(r, 104, .3), .34, .7), (drum(r, 104, .3), .68, .8), (clapping(r, 1.2), .95, .55)), .8, .25)
def l_parthenon(r): return room(mix((tune(pluck, ['A3', 'E4', 'A4', 'C5', 'E5', 'A5'], .11, .65, d=2.0, soft=.6, r=r), 0, 1), *[(choir(n, 2.4, 'a'), .3, .4) for n in ('A3', 'E4', 'A4')], (drum(r, 80), 0, .5)), 1.5, .4)
def l_colossus(r): return room(mix((modes(3.4, [(82, 1, 3), (131, .8, 2.6), (207, .7, 2.2), (318, .6, 1.8), (466, .5, 1.3), (702, .35, .9), (1090, .25, .5), (1700, .15, .3)], r, .002), 0, .9), (thud(r, 52, .6), 0, 1), (thud(r, 52, .6), 1.0, .8), (metal(r, 420, .9, .5), 1.0, .3)), 1.3, .3)
def l_zeus(r): return room(mix((thunder(r), 0, .9), (choir('A3', 2.4, 'a', .2), .3, .5), (choir('E4', 2.4, 'a', .2), .3, .4), (horn('A2', 1.8, 1.1), .3, .6)), 1.2, .28)
LIFE = dict(whinny=(whinny, 3), snort=(snort, 2), grunt=(grunt, 3), growl=(growl, 2), howl=(howl, 2), bite=(bite, 2), bleat=(bleat, 2), hen=(cluck, 3), cow=(moo, 2), roar=(roar, 2), bellow=(bellow, 2), horsefall=(horsefall, 2), bird=(bird, 8), gull=(gull, 4), crow=(crow, 4), waves=(waves, 1), wind=(wind, 1), fire=(fire, 1), thunder=(thunder, 3), gust=(gust, 1),
    click=(ui_click, 2), place=(ui_place, 2), no=(ui_no, 1), queue=(ui_queue, 1), ready=(ui_ready, 1), built=(ui_built, 1), better=(ui_better, 1), notice=(ui_notice, 1), trade=(ui_trade, 2), crate=(ui_crate, 1), hungry=(ui_hungry, 1), relic=(ui_relic, 1), alarmgermans=(alarm_de, 1), alarmgreeks=(alarm_gr, 1), firebellgermans=(fire_de, 1), firebellgreeks=(fire_gr, 1), agegermans=(age_de, 1), agegreeks=(age_gr, 1), patrongermans=(patron_de, 1), patrongreeks=(patron_gr, 1), victory=(victory, 1), defeat=(defeat, 1),
    harvest=(harvest, 1), healing=(healing, 1), wrath=(wrath, 1), gift=(gift, 1), storm=(storm, 1), prayer=(prayer, 3), heal=(heal, 1), convert=(convert, 1))
# names on the command line: only those sounds are made
BUILDINGS = dict(hearth=b_hearth, house=b_house, well=b_well, storehouse=b_store, fisherhut=b_fisher, foresterlodge=b_forester, hunterlodge=b_hunter, workshop=b_workshop, lookout=b_lookout, farm=b_farm, barracks=b_barracks, archeryrange=b_archery, dock=b_dock, smithy=b_smithy, stable=b_stable, templegermans=b_temple_de, templegreeks=b_temple_gr, siegeworkshop=b_siege, castle=b_castle,
    palisade=b_palisade, palisadegate=b_palisadegate, wall=b_wall, gate=b_gate, arrowtower=b_arrowtower, ballistatower=b_ballistatower, catapulttower=b_catapulttower, firetower=b_firetower, palatinate=l_palatinate, corvey=l_corvey, marksburg=l_marksburg, kontor=l_kontor, armoury=l_armoury, colognecathedral=l_cologne, aachencathedral=l_aachen, swancastle=l_swan, agora=l_agora, delphi=l_delphi, liongate=l_liongate, pharos=l_pharos, theatre=l_theatre, parthenon=l_parthenon, colossus=l_colossus, zeusolympia=l_zeus)
LOOPS = {'waves', 'wind', 'fire', 'blizzard'}
def seed(name, i): return sum(ord(c) * (k + 3) for k, c in enumerate(name)) * 31 + i
def make(job):
    group, name, i = job; r = rng(seed(name, i))
    if group == 'action': x = room(ACTION[name][0](r), .18, .1); f = f'{name}-{i + 1}'
    elif group == 'life': x = LIFE[name][0](r); f = f'{name}-{i + 1}'
    elif group == 'winter': from recipes_winter import WINTER; x = WINTER[name][0](r); f = f'{name}-{i + 1}'
    elif group == 'goods': from recipes_goods import GOODS; x = GOODS[name][0](r); f = f'{name}-{i + 1}'
    else: import recipes_goods; x = room({**BUILDINGS, **recipes_goods.BUILDINGS}[name](r), .22, .08); f = f'at-{name}'
    if name in LOOPS: x = norm(x, .8); p = save(f, x); import wave as w; o = w.open(p, 'wb'); o.setnchannels(1); o.setsampwidth(2); o.setframerate(SR); o.writeframes((x * 32767).astype('<i2').tobytes()); o.close()
    else: save(f, x)
    return f
if __name__ == '__main__':
    import sys, time, multiprocessing as mp; from recipes_winter import WINTER; from recipes_goods import GOODS, BUILDINGS as MORE; BUILDINGS.update(MORE); t0 = time.time(); jobs = [('action', n, i) for n, (_, c) in ACTION.items() for i in range(c)] + [('life', n, i) for n, (_, c) in LIFE.items() for i in range(c)] + [('winter', n, i) for n, (_, c) in WINTER.items() for i in range(c)] + [('goods', n, i) for n, (_, c) in GOODS.items() for i in range(c)] + [('building', n, 0) for n in BUILDINGS]; jobs = [j for j in jobs if not sys.argv[1:] or j[1] in sys.argv[1:]]
    with mp.Pool(6) as pool: done = pool.map(make, jobs, chunksize=2)
    print(len(done), 'sounds in', round(time.time() - t0, 1), 's')
