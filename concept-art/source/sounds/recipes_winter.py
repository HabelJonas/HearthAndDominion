"""The winter: ice that sings, cracks and breaks, snow under many feet, the storm of the great winter, and a sign for every season. All notes belong to A minor, like everything else."""
from recipes_life import *

# ---------- ice ----------
def ring(r, d, f0, f1, fast=10.0):
    """a crack runs through the ice: the high tones arrive before the low ones, so one hears a falling whistle"""
    t = T(d); return np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t * fast)) / SR) * env(d, .0008, .004, d * .55)
def icesong(r):
    d = r.uniform(1.3, 2.1); y = [(ring(r, d, r.uniform(2400, 4200), r.uniform(95, 170), r.uniform(8, 13)), 0, .55), (ring(r, d * .8, r.uniform(1300, 2300), r.uniform(62, 105), r.uniform(6, 10)), r.uniform(.02, .07), .6), (lp(noise(d, r), 130) * env(d, .004, .06, d * .5), .01, 1.5)]
    if r.random() < .7: y.append((ring(r, 1.1, r.uniform(1800, 3000), r.uniform(80, 140), 9), r.uniform(.5, .9), .3))
    return room(mix(*y), 2.4, .5, bright=3200)
def icecrack(r): return room(mix((crack(r, .03, 1100, 8000), 0, 1.1), (grains(r, r.uniform(.35, .7), 24, lambda: crack(r, .009, 1600, 8500), 1.4), .012, .8), (ring(r, .5, 3300, 190, 16), .004, .3), (thud(r, 64, .4), 0, 1.2), (lp(noise(.8, r), 240) * env(.8, .002, .03, .35), .01, 1.3), (creak(r, .5, (210, 420), 1, (30, 90)), .1, .25)), 1.1, .26)
def floes(r, d): return creak(r, d, (70, 150), 1, (7, 22)) * .8 + creak(r, d, (180, 330), 1, (12, 34)) * .4
def icebreak(r):
    d = 4.6; hits = sorted(r.uniform(0, 2.6, 9)); return room(mix((lp(noise(d, r), 170) * np.interp(T(d), [0, .1, 1.6, 2.6, d], [0, 1, .8, .6, 0]) * 2.2, 0, 1.2), *[(icecrack(rng(int(r.integers(1, 9999))))[:int(1.3 * SR)], t, r.uniform(.45, 1)) for t in hits], (splash(r, 1.6, 1, 380), .7, .8), (splash(r, 1.8, 1, 320), 1.7, .9), (floes(r, 2.8), 1.2, .6), (grains(r, 2.6, 70, lambda: bubble(r, r.uniform(150, 520), r.uniform(.06, .14)), 1.0), 1.6, .6)), 1.6, .3)
def drown(r): return room(mix((icecrack(r)[:int(.8 * SR)], 0, .6), (splash(r, 1.0, 1, 430), .12, 1), (splash(r, .5, 1, 700), .55, .5), (splash(r, .45, 1, 760), .85, .4), (grains(r, 1.7, 60, lambda: bubble(r, r.uniform(190, 620), r.uniform(.05, .12)), 1.1), .5, .9)), .7, .2)

# ---------- snow and storm ----------
def crunch(r, d=.13): return grains(r, d, 34, lambda: bp(noise(.012, r), r.uniform(900, 3400), 1.2) * env(.012, .001, 0, .006), .8) + lp(noise(d + .02, r), 700)[:int(d * SR)].sum() * 0
def snowmarch(r, steps=4): return mix(*[(mix(*[(mix((crunch(r), 0, 1), (lp(noise(.07, r), 520) * env(.07, .004, 0, .04), 0, .7)), r.uniform(0, .06), r.uniform(.4, .85)) for _ in range(4)]), i * .42, 1) for i in range(steps)], (rattle(r, steps * .42, steps * 4, 2600), 0, .07))
def howl_(r, d, lo, hi, q=9, n=9):
    """a whistling wind: many narrow bands, and the loud one among them wanders up and down"""
    t = T(d); f = np.geomspace(lo, hi, n); at = np.interp(t, np.linspace(0, d, 11), r.uniform(0, n - 1, 11)); at = np.convolve(at, np.ones(SR // 2) / (SR // 2), 'same'); x = noise(d, r); return sum(bp(x, f[i], q) * np.exp(-((at - i) / .85) ** 2) for i in range(n))
def blizzard(r): d = 13.2; t = T(d); k = lambda n, lo=.3: np.interp(t, np.linspace(0, d, n), r.uniform(lo, 1, n)); return loop(howl_(r, d, 380, 1350) * k(8, .2) * 1.5 + howl_(r, d, 240, 620, 6) * k(7) * 1.6 + bp(noise(d, r), 420, .7) * k(9) * .7 + lp(noise(d, r), 150) * k(6) * .8 + hp(noise(d, r), 3800) * k(12, .1) ** 2 * .05)

# ---------- the seasons ----------
def drip(r, d=1.6, n=9): return grains(r, d, n, lambda: bubble(r, r.uniform(900, 1900), .045), .6)
def breeze(r, d): return (bp(noise(d, r), 520, .9) + bp(noise(d, r), 1300, 1.6) * .5) * np.sin(np.pi * T(d) / d) ** 1.5
def autumn(r): return room(mix((reed('E4', .62, .06, .2), 0, .42), (reed('D4', .5, .05, .16), .6, .38), (reed('A3', 1.7, .06, .6), 1.08, .46), (pluck('A2', 2.2, .35, r), 1.08, .6), (pluck('E3', 1.8, .3, r), 1.2, .4), (breeze(r, 2.6), .1, .22), (rustle(r, 2.2, 110, 1, 2200, 7000), .3, .22)), 1.4, .34)
def glass(n, d=2.4): f = hz(n); return modes(d, [(f, 1, d), (f * 2.76, .32, d * .45), (f * 5.4, .1, d * .22)], strike=.012)
def winter(r): return room(mix((glass('E5'), 0, .34), (glass('C5'), .34, .32), (glass('A4', 3.0), .72, .4), (glass('E4', 3.0), .84, .24), (choir('A2', 3.0, 'u', .7, 1.4), .25, .5), (choir('E3', 2.8, 'u', .8, 1.4), .45, .42), (breeze(r, 3.0), .2, .4), (icesong(r)[:int(1.8 * SR)], 1.3, .2)), 2.2, .42)
def greatwinter(r): return room(mix((drum(r, 48, 1.0), 0, 1.1), (drum(r, 48, 1.0), 1.5, 1.1), (drum(r, 48, 1.0), 3.0, 1.2), (horn('A2', 1.5, .8, .2, .5), 0, .75), (horn('E2', 1.5, .8, .2, .5), 0, .6), (horn('F2', 1.6, .85, .2, .5), 1.5, .75), (horn('C3', 1.6, .8, .2, .5), 1.5, .5), (horn('E2', 2.6, .95, .2, .9), 3.0, .9), (horn('B2', 2.6, .8, .25, .9), 3.0, .5), (choir('A2', 5.0, 'u', 1.0, 1.8), .5, .5), (choir('E3', 4.6, 'o', 1.4, 1.8), .9, .42), (breeze(r, 5.2), .2, .55), (icecrack(r), 3.0, .5), (icesong(r), 3.5, .4), (glass('E5', 2.6), 3.3, .14)), 2.6, .42)
def spring(r): return room(mix((tune(pluck, ['A3', 'C4', 'E4', 'A4', 'G4', 'E4'], .19, .6, d=1.8, soft=.55, r=r), 0, 1), (pluck('A2', 2.0, .35, r), 0, .5), (reed('E4', 1.1, .06, .35), .76, .2), (bird(r), .5, .16), (bird(r), 1.35, .13), (drip(r, 1.9, 12), .1, .22)), 1.1, .3)
def martinssummer(r): return room(mix((bell('A3', 3.0, .4), 0, .4), (bell('E4', 2.6, .3), .36, .3), (organ('A2', 2.6), .1, .12), (choir('A3', 2.5, 'a', .6, 1.0), .3, .42), (choir('E4', 2.4, 'a', .7, 1.0), .5, .36), (choir('A4', 2.0, 'a', .7, .9), .9, .22), (bird(r), 1.2, .12), (drip(r, 1.8, 11), .4, .2)), 1.7, .4)
def persephone(r): return room(mix((tune(pluck, ['A2', 'E3', 'A3', 'C4', 'E4', 'A4', 'C5', 'E5'], .13, .62, d=2.2, soft=.58, r=r), 0, 1), (reed('C4', .4), .95, .24), (reed('D4', .3), 1.3, .24), (reed('E4', 1.2, .05, .45), 1.6, .28), (choir('A3', 2.3, 'a', .6, 1.0), .5, .36), (bird(r), 1.4, .13), (drip(r, 1.8, 11), .3, .2)), 1.5, .38)
def fadingfire(r): return room(mix((hp(noise(1.6, r), 2400) * env(1.6, .03, .1, 1.0), 0, .3), (flame(r, 1.4, .8) * np.linspace(1, .1, int(1.4 * SR)), 0, .7), (bell('A2', 3.0, .3), .1, .6), (bell('G2', 3.2, .3), 1.0, .6), (choir('E3', 2.2, 'u', .4, 1.1), .5, .35)), 1.5, .36)

WINTER = dict(icesong=(icesong, 5), icecrack=(icecrack, 4), icebreak=(icebreak, 1), drown=(drown, 2), snowmarch=(snowmarch, 2), blizzard=(blizzard, 1), autumn=(autumn, 1), winter=(winter, 1), greatwinter=(greatwinter, 1), spring=(spring, 1), martinssummer=(martinssummer, 1), persephone=(persephone, 1), fadingfire=(fadingfire, 1))
