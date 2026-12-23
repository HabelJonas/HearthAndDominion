"""Work, weapons, siege and destruction. Every function gets a random generator, so each call sounds a little different."""
from synth import *

# ---------- small building blocks ----------
def crack(r, d=.02, lo=900, hi=5200, g=1.0): return bp(noise(d, r), (lo * hi) ** .5, .6) * env(d, .0004, 0, d * .8) * g
def thud(r, f=90, d=.22, drop=.55, g=1.0): return (sweep(d, f * 1.6, f * drop, .35) * env(d, .002, .01, d * .75) + lp(noise(d, r), f * 3.2) * env(d, .001, 0, d * .35) * .9) * g
def wood(r, f=310, d=.14, ring=.07, g=1.0): k = r.uniform(.93, 1.07); return modes(d, [(f * k, 1, ring), (f * k * 1.62, .6, ring * .8), (f * k * 2.41, .42, ring * .6), (f * k * 3.7, .22, ring * .4), (f * k * .52, .5, ring * 1.3)], r) * g
def metal(r, f=2100, d=.5, ring=.3, g=1.0, rough=1.0): k = r.uniform(.94, 1.06); return modes(d, [(f * k * m, a, ring * q) for m, a, q in ((1, .8, 1), (1.47, .55, .8), (2.09, .7, .9), (2.56, .4, .7), (3.41, .45, .6), (4.23, .3, .45), (5.6, .2 * rough, .3))], r, .0003) * g
def whoosh(r, d=.25, lo=600, hi=2600, peak=.5, g=1.0):
    n = noise(d, r); t = np.linspace(0, 1, len(n)); a = bp(n, lo, 1.2); b = bp(n, hi, 1.1); k = np.interp(t, [0, peak, 1], [0, 1, .15]); e = np.interp(t, [0, peak, 1], [0, 1, 0]) ** 1.7; return (a * (1 - k) + b * k) * e * g
def grains(r, d, count, make, falling=2.0, loud=(.25, 1)):
    """many small sounds, dense at the start and thinning out"""
    y = np.zeros(int(d * SR) + SR // 2)
    for _ in range(count): at = d * r.random() ** falling; x = make(); i = int(at * SR); y[i:i + len(x)] += x[:len(y) - i] * r.uniform(*loud) * (1 - .6 * at / d)
    return y
def creak(r, d=.5, f=(170, 320), g=1.0, rate=(26, 60)):
    """wood or rope under load: a stick-slip chain of tiny knocks through a resonance"""
    y = np.zeros(int(d * SR) + 4000); t = 0.0; a, b = r.uniform(*f), r.uniform(*f)
    while t < d: k = t / d; i = int(t * SR); p = np.zeros(900); p[:30] = r.standard_normal(30) * np.linspace(1, 0, 30); y[i:i + 900] += p * (.5 + .5 * np.sin(np.pi * k)) * r.uniform(.5, 1); t += 1 / np.interp(k, [0, .5, 1], [rate[0], rate[1], rate[0]]) * r.uniform(.85, 1.15)
    c = (a + b) / 2; return (bp(y, c, 9) * 4 + bp(y, c * 2.3, 8) * 2.4 + bp(y, c * 4.1, 6) * 1.3)[:int(d * SR)] * env(d, .03, d * .6, d * .3) * g
def pebbles(r, d=.7, count=26, lo=1100, hi=3800, g=1.0): return grains(r, d, count, lambda: modes(.05, [(r.uniform(lo, hi), 1, r.uniform(.012, .04)), (r.uniform(lo, hi) * 1.7, .5, .015)], r)) * g
def rubble(r, d=1.2, count=20, g=1.0): return grains(r, d, count, lambda: lp(noise(.09, r), r.uniform(300, 1100)) * env(.09, .001, 0, .05) * 2.2 + modes(.09, [(r.uniform(160, 520), .9, .04)], r)) * g
def rustle(r, d=.3, count=40, g=1.0, lo=2800, hi=9000): return grains(r, d, count, lambda: bp(noise(.018, r), r.uniform(lo, hi), 1.4) * env(.018, .003, 0, .01), 1.2) * g
def rattle(r, d=.5, count=16, f=2600, g=1.0): return grains(r, d, count, lambda: metal(r, r.uniform(f * .7, f * 1.5), .06, .035), 1.0) * g
def splash(r, d=.6, g=1.0, body=700):
    drops = grains(r, d, 34, lambda: bubble(r, r.uniform(500, 2200), r.uniform(.02, .06)), 1.7); return (hp(lp(noise(d, r), 5200), 500) * env(d, .012, .02, d * .45) * .5 + bp(noise(d, r), body, .8) * env(d, .006, .01, d * .3) * .8 + drops[:int(d * SR)] * .8) * g
def bubble(r, f=700, d=.05): return sweep(d, f, f * r.uniform(1.3, 1.9), 1.4) * env(d, .002, 0, d * .6)
def flame(r, d=1.0, g=1.0, roar=240):
    t = T(d); slow = np.interp(t, np.linspace(0, d, max(4, int(d * 9))), r.uniform(.55, 1, max(4, int(d * 9)))); return (lp(noise(d, r), roar) * 2.6 * slow + bp(noise(d, r), 900, .6) * .35 * slow + crackle(r, d)) * np.interp(t, [0, d * .06, d * .55, d], [0, 1, .8, 0]) * g
def crackle(r, d=1.0, per=16, g=1.0): return grains(r, d, max(2, int(d * per)), lambda: bp(noise(.012, r), r.uniform(1400, 6500), 1.1) * env(.012, .0003, 0, .005) * r.uniform(.6, 2.4), 1.0)[:int(d * SR)] * g

# ---------- work ----------
def chop(r): return mix((wood(r, r.uniform(205, 265), .2, .085), .0, 1), (crack(r, .03, 1000, 4600), 0, 1.1), (thud(r, 105, .13), 0, .55), (crack(r, .012, 3000, 9000), .001, .5), (grains(r, .13, 7, lambda: crack(r, .008, 2200, 7000)), .02, .3))
def treefall(r): return mix((creak(r, .75, (140, 230), 1, (16, 70)), 0, .8), (grains(r, .65, 11, lambda: crack(r, .03, 700, 4200)), .25, 1), (whoosh(r, .9, 300, 1500, .8), .5, .9), (rustle(r, .85, 150), .62, .9), (thud(r, 62, .5), 1.33, 1.5), (rustle(r, .8, 130), 1.34, 1.0), (grains(r, .4, 9, lambda: crack(r, .02, 800, 4000)), 1.34, .8))
def pick(r): return mix((blades(r, 1700, 7600, 9, .075), 0, .32), (crack(r, .02, 1500, 7000), 0, 1), (thud(r, 130, .1), 0, .5), (pebbles(r, .3, 11), .02, .3))
def gold(r): return mix((blades(r, 2500, 8800, 8, .14), 0, .3), (metal(r, r.uniform(2700, 3300), .4, .2, 1, .8), 0, .3), (crack(r, .015, 2000, 8000), 0, .8), (thud(r, 140, .09), 0, .35), (pebbles(r, .28, 9, 2600, 6000), .02, .28), (metal(r, 5200, .3, .2), .03, .14))
def hammer(r): return mix((wood(r, r.uniform(360, 470), .11, .05), 0, 1), (metal(r, 3100, .08, .04), 0, .35), (crack(r, .012, 1800, 6000), 0, .8), (thud(r, 150, .07), 0, .4))
def chisel(r): return mix((metal(r, r.uniform(3300, 4100), .16, .075), 0, .7), (crack(r, .01, 2400, 8000), 0, .9), (pebbles(r, .16, 6, 1700, 4200), .015, .25))
def anvil(r, f=None): f = f or r.uniform(1180, 1260); return mix((modes(1.1, [(f, .8, .9), (f * 1.004, .5, .8), (f * 2.02, .75, .6), (f * 2.74, .5, .5), (f * 3.93, .42, .35), (f * 5.38, .25, .22), (f * 6.9, .16, .14)], r, .0003), 0, .8), (crack(r, .012, 2500, 9000), 0, .7), (thud(r, 170, .07), 0, .35))
def scythe(r): return mix((whoosh(r, .34, 1700, 5200, .55), 0, 1), (rustle(r, .26, 55, 1, 3000, 8500), .1, .7))
def hoe(r): return mix((thud(r, 118, .12), 0, 1), (rustle(r, .2, 26, 1, 900, 3600), .008, .7), (pebbles(r, .2, 5, 900, 2600), .02, .25))
def cut(r): return mix((lp(noise(.09, r), 1500) * env(.09, .002, 0, .05), 0, 1.4), (crack(r, .01, 1600, 5200), 0, .4), (rustle(r, .12, 10, 1, 900, 2600), .03, .5))
def firearrow(r): return mix((whoosh(r, .5, 300, 1500, .25), 0, 1), (flame(r, .6, .8), .02, .9))
def berries(r): return mix((rustle(r, .32, 36), 0, .9), (bubble(r, 900, .03), .17, .3), (rustle(r, .16, 14), .22, .5))
def bucket(r): return mix((creak(r, .35, (420, 640), 1, (30, 80)), 0, .3), (splash(r, .55), .3, 1), (grains(r, .5, 12, lambda: bubble(r, r.uniform(380, 900), .05)), .42, .5))
def cast(r): return mix((whoosh(r, .28, 900, 3600, .7), 0, .6), (bubble(r, 480, .09), .5, .9), (splash(r, .3), .5, .5))
def ignite(r): return mix((lp(noise(1.5, r), 420) * env(1.5, .09, .12, 1.0), 0, 2.2), (whoosh(r, .9, 220, 1300, .35), 0, 1.2), (flame(r, 1.6, 1.1), .12, 1), (grains(r, .9, 26, lambda: crack(r, .014, 1200, 6500)), .1, .5))
def dip(r): return mix((thud(r, 150, .1), 0, .35), (splash(r, .45, 1, 620), .02, .8), (grains(r, .55, 18, lambda: bubble(r, r.uniform(260, 620), .07), 1.2), .1, .9), (creak(r, .2, (480, 700), 1, (40, 90)), .42, .18))
def douse(r): return mix((whoosh(r, .26, 700, 3000, .7), 0, .5), (splash(r, .8, 1.2, 640), .16, 1.1), (hp(noise(1.5, r), 2600) * env(1.5, .05, .1, 1.1), .24, .5), (grains(r, .8, 16, lambda: crack(r, .01, 2200, 8000)), .22, .35))
def saw(r):
    y = []
    for i in range(3): d = .24; t = T(d); y.append((bp(noise(d, r) * (.55 + .45 * np.sign(np.sin(2 * np.pi * (95 if i % 2 else 120) * t))), 2100 if i % 2 else 1650, .9) * np.sin(np.pi * t / d) ** .7, i * .27, 1 if i % 2 else .8))
    return mix(*y)
def store_wood(r): return mix(*[(wood(r, r.uniform(230, 420), .16, .07), i * .075 + r.uniform(0, .03), r.uniform(.5, 1)) for i in range(4)], (thud(r, 95, .14), .02, .6))
def store_stone(r): return mix((thud(r, 85, .2), 0, 1), (rubble(r, .35, 7), .01, .9), (pebbles(r, .35, 9, 800, 2400), .03, .4))
def store_gold(r): return mix(*[(metal(r, r.uniform(3400, 5600), .22, .12), i * .045 + r.uniform(0, .02), r.uniform(.35, .8)) for i in range(7)], (thud(r, 140, .08), 0, .4))
def store_food(r): return mix((thud(r, 110, .16), 0, 1), (rustle(r, .22, 40, 1, 1600, 5200), .01, .7))
def store_water(r): return mix((splash(r, .7, 1, 520), 0, .9), (grains(r, .6, 22, lambda: bubble(r, r.uniform(300, 820), .06), 1.0), .08, .7))

# ---------- weapons ----------
def blades(r, lo=1150, hi=8800, n=15, ring=.17): return modes(.6, [(lo * (hi / lo) ** r.random(), r.uniform(.25, 1), ring * r.uniform(.25, 1.5)) for _ in range(n)], r, .0002)
def sword(r): d = r.uniform(.018, .045); return mix((whoosh(r, .12, 900, 3300, .8), 0, .3), (blades(r), .06, .34), (blades(r, 1500, 9500, 11, .1), .06 + d, .22), (bp(noise(.09, r), r.uniform(3000, 5200), 1.4) * env(.09, .002, .01, .05), .062, .75), (crack(r, .014, 2200, 9500), .06, 1.1), (thud(r, 210, .06), .06, .25))
def scrape(r): t = T(.3); return mix((bp(noise(.3, r), 4200, 2.2) * np.sin(np.pi * t / .3) * 1.4, 0, .6), (blades(r, 1700, 8000, 10, .16), .03, .25), (crack(r, .012, 2600, 9000), .02, .7))
def shield(r): return mix((wood(r, 190, .2, .09), .05, 1), (thud(r, 98, .16), .05, .8), (metal(r, 980, .25, .11), .05, .3), (whoosh(r, .1, 700, 2200, .8), 0, .25), (crack(r, .015, 900, 4200), .05, .8))
def bronze(r): f = r.uniform(620, 760); return mix((modes(.6, [(f, .9, .34), (f * 1.52, .7, .28), (f * 2.29, .55, .2), (f * 3.4, .35, .14), (f * 4.9, .2, .08)], r, .0004), .04, .8), (crack(r, .014, 1700, 7200), .04, .8), (thud(r, 120, .1), .04, .5))
def hit(r): return mix((thud(r, r.uniform(95, 130), .13), .03, 1), (lp(noise(.07, r), 1600) * env(.07, .001, 0, .035), .03, 1), (whoosh(r, .09, 600, 1900, .8), 0, .35), (crack(r, .01, 1500, 5000), .03, .3))
def lance(r): return mix((wood(r, 260, .25, .1), .04, .9), (crack(r, .05, 800, 5200), .04, 1.2), (thud(r, 80, .24), .04, 1), (metal(r, 1500, .35, .2), .045, .35), (grains(r, .2, 9, lambda: crack(r, .012, 1500, 6000)), .06, .5))
def string(r, f, d, bright=1.0):
    t = T(d); y = np.zeros_like(t)
    for k in range(1, 9): y += np.sin(2 * np.pi * f * k * (1 + .0007 * k * k) * t * (1 + .05 * np.exp(-t * 30))) * np.exp(-t * (12 + 9 * k)) * bright ** (k - 1) / k ** .7
    return y
def bow(r): return mix((string(r, r.uniform(118, 160), .24, .8), 0, .8), (crack(r, .012, 900, 4200), 0, .7), (whoosh(r, .3, 1500, 4300, .22), .015, .55), (wood(r, 420, .06, .03), 0, .25))
def crossbow(r): return mix((wood(r, r.uniform(430, 520), .1, .045), 0, 1), (string(r, r.uniform(170, 205), .2, .85), .004, .7), (crack(r, .012, 1500, 6500), 0, .9), (whoosh(r, .24, 1900, 5000, .2), .012, .5), (metal(r, 2700, .08, .04), .002, .2))
def arrowhit(r): t = T(.22); buzz = np.sin(2 * np.pi * r.uniform(75, 105) * t) * np.exp(-t * 20); return mix((wood(r, r.uniform(330, 520), .1, .04), 0, 1), (crack(r, .01, 1500, 6500), 0, .8), (lp(np.sign(buzz) * np.abs(buzz) ** .5, 1400), .008, .22))
def ballista(r): return mix((string(r, r.uniform(68, 82), .45, .86), 0, 1), (wood(r, 160, .3, .12), 0, 1), (thud(r, 78, .22), 0, .9), (crack(r, .02, 1000, 5200), 0, .9), (whoosh(r, .5, 900, 3400, .2), .02, .7), (rattle(r, .3, 5, 1900), .1, .16))
def catapult(r): return mix((thud(r, 66, .4), 0, 1.3), (wood(r, 120, .4, .17), 0, 1.1), (string(r, 52, .4, .8), 0, .6), (whoosh(r, .8, 260, 1300, .3), .02, 1.1), (creak(r, .6, (100, 170), 1, (18, 40)), .34, .35))
def boulder(r): return mix((thud(r, r.uniform(52, 62), .75, .45), 0, 1.7), (sat(lp(noise(.5, r), 420) * env(.5, .002, .02, .3), 2), 0, 1.1), (crack(r, .05, 500, 3800), 0, 1.2), (rubble(r, 1.1, 22), .03, .8), (pebbles(r, 1.2, 30, 900, 3300), .08, .35), (hp(noise(.9, r), 2500) * env(.9, .05, .05, .5), .02, .08))
def firepot(r): return mix((pebbles(r, .28, 22, 2100, 6200), 0, .8), (crack(r, .02, 1600, 8000), 0, 1), (lp(noise(1.1, r), 520) * env(1.1, .07, .1, .75), .01, 1.7), (flame(r, 1.2, .7), .05, .7))
def breath(r): t = T(1.5); return mix((lp(noise(1.5, r), 900) * np.sin(np.pi * np.clip(t / 1.5, 0, 1)) ** .6 * 1.6, 0, 1), (flame(r, 1.5, 1), 0, .8), (sat(saw_growl(r, 1.3, 62), 2), 0, .5))
def saw_growl(r, d, f): t = T(d); w = f * (1 + .06 * np.interp(t, np.linspace(0, d, 24), r.standard_normal(24))); return lp(np.sum([np.sin(2 * np.pi * np.cumsum(w * k) / SR) / k for k in range(1, 15)], axis=0), 900) * env(d, .08, d * .5, d * .3)
def ram(r): return mix((thud(r, r.uniform(48, 58), .5), 0, 1.8), (wood(r, r.uniform(105, 130), .45, .2), 0, 1.5), (crack(r, .05, 400, 2800), 0, 1), (creak(r, .4, (130, 210)), .12, .3), (rubble(r, .5, 8), .03, .5), (metal(r, 620, .3, .14), 0, .25))

# ---------- things that break or move ----------
def collapse(r, stone=True):
    parts = [(lp(noise(2.6, r), 170) * env(2.6, .12, .5, 1.2), 0, 2.2), (rubble(r, 2.2, 60), .05, 1.3), (hp(noise(2.2, r), 1800) * env(2.2, .25, .3, 1.0), .1, .1)]; parts += [(thud(r, r.uniform(48, 80), .5), r.uniform(.05, 1.6), r.uniform(.7, 1.4)) for _ in range(5)]
    if stone: parts += [(pebbles(r, 2.2, 80, 700, 2800), .2, .5)]
    else: parts += [(grains(r, 1.6, 26, lambda: crack(r, .035, 600, 4200)), .02, .9), (grains(r, 1.8, 16, lambda: wood(r, r.uniform(150, 420), .2, .08)), .1, .8), (creak(r, .7, (140, 240), 1, (20, 80)), 0, .6)]
    return mix(*parts)
def shatter(r): return mix((grains(r, .8, 20, lambda: wood(r, r.uniform(180, 520), .2, .08), 1.8), 0, 1), (grains(r, .5, 14, lambda: crack(r, .03, 700, 4600)), 0, 1), (thud(r, 72, .4), 0, 1.2), (rattle(r, .6, 8, 1700), .1, .2))
def bridge(r): return mix((rattle(r, 1.2, 60, 1700), 0, .4), (creak(r, 1.2, (110, 190), 1, (24, 70)), 0, .6), (thud(r, 58, .5), 1.24, 1.7), (wood(r, 115, .5, .2), 1.24, 1.4), (crack(r, .04, 500, 3000), 1.24, .9), (rattle(r, .4, 12, 1500), 1.27, .3))
def gate_open(r): return mix((rattle(r, .55, 28, 1500), 0, .45), (creak(r, .6, (100, 170), 1, (20, 62)), .02, .9), (thud(r, 82, .25), .58, .7), (wood(r, 150, .25, .1), .58, .5))
def gate_close(r): return mix((rattle(r, .95, 42, 1500), 0, .4), (creak(r, 1.0, (90, 150), 1, (26, 60)), 0, .7), (thud(r, 62, .4), 1.05, 1.5), (wood(r, 125, .4, .16), 1.05, 1.2), (metal(r, 760, .4, .2), 1.055, .3))
def sink(r): return mix((creak(r, 1.4, (80, 150), 1, (12, 44)), 0, .9), (splash(r, 1.6, 1, 380), .4, 1), (grains(r, 2.4, 80, lambda: bubble(r, r.uniform(160, 620), r.uniform(.06, .14)), 1.0), .6, .9), (lp(noise(2.6, r), 260) * env(2.6, .5, .6, 1.1), .3, 1.2))
def shipsplash(r): return mix((splash(r, 1.1, 1, 420), 0, 1), (lp(noise(1.2, r), 700) * env(1.2, .25, .1, .6), 0, .9))
def wheels(r): t = T(1.4); return mix((lp(noise(1.4, r), 260) * np.sin(np.pi * t / 1.4) * (1 + .5 * np.sin(2 * np.pi * 5.2 * t)), 0, 1.2), (creak(r, 1.3, (150, 260), 1, (9, 22)), .05, .6), (grains(r, 1.2, 9, lambda: wood(r, r.uniform(120, 220), .15, .07), 1.0), .05, .5))
def hoof(r, f=None): f = f or r.uniform(170, 230); return mix((thud(r, f * .62, .09), 0, 1), (wood(r, f * 2.1, .06, .028), 0, .6), (crack(r, .012, 700, 3000), 0, .45))
def gallop(r, beats=2, tempo=.42, hard=1.0): return mix(*[(hoof(r), b * tempo + o + r.uniform(0, .012), g * hard) for b in range(beats) for o, g in ((0, .8), (.095, .65), (.19, 1))])
def march(r, steps=4): return mix(*[(mix(*[(mix((lp(noise(.06, r), 900) * env(.06, .003, 0, .03), 0, 1), (thud(r, 105, .07), 0, .7)), r.uniform(0, .05), r.uniform(.4, .8)) for _ in range(4)]), i * .42, 1) for i in range(steps)], (rattle(r, steps * .42, steps * 5, 2600), 0, .1))
ACTION = dict(chop=(chop, 5), treefall=(treefall, 2), pick=(pick, 5), gold=(gold, 4), hammer=(hammer, 5), chisel=(chisel, 4), scythe=(scythe, 4), berries=(berries, 3), hoe=(hoe, 4), cut=(cut, 3), flame=(firearrow, 3), anvil=(lambda r: anvil(r, 1210), 3), saw=(saw, 2), bucket=(bucket, 3), dip=(dip, 3), douse=(douse, 4), ignite=(ignite, 3), cast=(cast, 3), storewood=(store_wood, 3), storestone=(store_stone, 3), storegold=(store_gold, 3), storefood=(store_food, 3), storewater=(store_water, 3),
    sword=(sword, 7), scrape=(scrape, 3), shield=(shield, 4), bronze=(bronze, 4), hit=(hit, 5), lance=(lance, 3), bow=(bow, 5), crossbow=(crossbow, 4), arrowhit=(arrowhit, 5), ballista=(ballista, 3), catapult=(catapult, 3), boulder=(boulder, 4), firepot=(firepot, 3), breath=(breath, 2), ram=(ram, 4),
    fallstone=(lambda r: collapse(r, True), 3), fallwood=(lambda r: collapse(r, False), 3), shatter=(shatter, 3), bridge=(bridge, 1), gateopen=(gate_open, 2), gateclose=(gate_close, 2), sink=(sink, 2), splash=(shipsplash, 3), wheels=(wheels, 3), gallop=(gallop, 3), march=(march, 2))
def run(job): name, i, make = job[0], job[1], ACTION[job[0]][0]; save(f'{name}-{i + 1}', room(make(rng(sum(map(ord, name)) * 31 + i)), .18, .1)); return name
if __name__ == '__main__':
    import time, multiprocessing as mp; t0 = time.time(); jobs = [(n, i) for n, (_, c) in ACTION.items() for i in range(c)]
    with mp.Pool(6) as pool: done = pool.map(run, jobs)
    print(len(done), 'sounds in', round(time.time() - t0, 1), 's')
