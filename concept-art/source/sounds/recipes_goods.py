"""Bread, ale, wine, cloth and the tavern: work in the yards, loads that are put down, sheep, laughter, and the mood of a town. All notes belong to A minor, like everything else."""
from recipes_life import *

# ---------- at work ----------
def bake(r): return mix((wood(r, 210, .16, .06), 0, .5), (hp(lp(noise(.34, r), 2600), 500) * env(.34, .09, .05, .16), .01, 1.0), (wood(r, r.uniform(300, 360), .12, .05), .3, .8), (thud(r, 120, .1), .3, .5), (crackle(r, .9, 15), .1, .5), (flame(r, .9, .5) * env(.9, .1, .2, .4), .1, .4))
def knead(r): return mix((thud(r, r.uniform(92, 118), .2), 0, 1.2), (lp(noise(.2, r), 800) * env(.2, .012, .03, .1), 0, 1.4), (creak(r, .2, (150, 230), 1, (18, 40)), .02, .22), (rustle(r, .12, 9, 1, 900, 2600), .06, .25))
def stir(r): return mix((lp(hp(noise(.8, r), 180), 900) * env(.8, .22, .12, .3), 0, .8), (grains(r, .85, 13, lambda: bubble(r, r.uniform(150, 420), r.uniform(.05, .1)), .9), .02, .9), (wood(r, r.uniform(170, 220), .16, .06), r.uniform(.3, .5), .45), (splash(r, .35, 1, 420), .1, .22))
def tread(r): return mix((lp(noise(.2, r), 620) * env(.2, .016, .02, .1), 0, 1.5), (grains(r, .28, 15, lambda: bubble(r, r.uniform(210, 640), r.uniform(.03, .06)), 1.3), .01, 1), (thud(r, 84, .14), 0, .5))
def weave(r): return mix((wood(r, r.uniform(520, 600), .08, .03), 0, .5), (hp(noise(.22, r), 2300) * env(.22, .07, .03, .08), .02, .3), (wood(r, r.uniform(470, 540), .09, .035), .2, .7), *[(wood(r, 280 * r.uniform(.96, 1.05), .16, .06), .42 + .13 * i, .9 - .2 * i) for i in range(2)], (rattle(r, .3, 10, 1500), .43, .22))
def shear(r): return mix(*[(mix((hp(noise(.07, r), 2600) * env(.07, .012, .01, .04), 0, .7), (metal(r, r.uniform(3300, 4200), .1, .04), .05, .5), (crack(r, .012, 2200, 7000), .055, .7)), i * r.uniform(.15, .19), r.uniform(.7, 1)) for i in range(2)], (rustle(r, .3, 14, 1, 900, 2800), .05, .3))
def store_bread(r): return mix((thud(r, 130, .12), 0, .7), (rustle(r, .24, 24, 1, 700, 2400), .01, .7), *[(thud(r, r.uniform(180, 250), .07), .07 + .06 * i, .5) for i in range(3)], (creak(r, .2, (330, 520), 1, (30, 70)), .02, .3))
def store_ale(r): return mix((wood(r, r.uniform(118, 135), .34, .13), 0, 1.2), (thud(r, 74, .26), 0, .9), (grains(r, .55, 11, lambda: bubble(r, r.uniform(120, 260), .09), 1), .08, .9), (wood(r, 150, .24, .1), .24, .5), (metal(r, 620, .2, .07), .01, .18))
def store_cloth(r): return mix((lp(noise(.26, r), 700) * env(.26, .006, .02, .12), 0, 1.5), (thud(r, 100, .16), 0, .6), (hp(lp(noise(.3, r), 5200), 1500) * env(.3, .05, .04, .12), .05, .3))
def baa(r): p = r.uniform(.86, 1.2); return room(throat(r, r.uniform(.6, .9), [300 * p, 345 * p, 338 * p, 325 * p, 280 * p], ([560, 760, 800, 700, 520], [1500, 1750, 1800, 1700, 1500], [2700, 2900, 2900, 2800, 2700]), .03, .2, 11), .4, .1)

# ---------- the tavern ----------
def clink(r): f = r.uniform(900, 1300); return mix((modes(.5, [(f, .8, .2), (f * 2.7, .5, .13), (f * 4.4, .3, .08)], r), 0, .8), (wood(r, 420, .1, .04), 0, .5))
def laugh(r, p, n=5): d = .13; return mix(*[(throat(r, d, [p * (1.25 - .06 * i), p * (1.05 - .06 * i)], ([700, 620], [1300, 1150], [2500, 2400]), .05, .35), i * .165, 1 - i * .13) for i in range(n)])
TUNES = (['A3', 'C4', 'E4', 'D4', 'C4', 'E4', 'A4', 'G4', 'E4', 'D4', 'C4', 'B3', 'A3'], ['E4', 'E4', 'G4', 'A4', 'G4', 'E4', 'D4', 'E4', 'C4', 'D4', 'B3', 'A3'], ['A4', 'G4', 'E4', 'G4', 'A4', 'E4', 'D4', 'C4', 'D4', 'E4', 'C4', 'A3'], ['C4', 'D4', 'E4', 'A4', 'E4', 'D4', 'C4', 'A3', 'C4', 'B3', 'G3', 'A3'])
def lute(r, k, gap=.21): n = TUNES[k % 4]; bass = [('A2', 0), ('E3', 4), ('A2', 8), ('A2', 12)]; return mix((tune(pluck, n, gap, .55, d=.9, soft=.5, r=r), 0, 1), *[(pluck(b, 1.1, .4, r), i * gap, .5) for b, i in bass])
def tavern(r): d = 3.2; return room(mix((lute(r, int(r.integers(0, 4)), r.uniform(.2, .23)), .1, .75), (murmur(r, d) * env(d, .5, 1.4, 1.2, 2.5), 0, .8), (clink(r), r.uniform(.3, 1.2), .22), (clink(r), r.uniform(1.6, 2.6), .2), (laugh(r, r.uniform(120, 190), int(r.integers(4, 7))), r.uniform(.8, 1.8), .3)), .8, .24)
def merry(r): return room(mix((lute(r, 2, .13), 0, .9), (reed('A3', .3), 0, .14), (laugh(r, 150), .55, .22), (laugh(r, 235, 4), .72, .15), (clink(r), .3, .2), (clink(r), .38, .2)), 1.0, .28)
def sigh(r, p): return throat(r, .95, [p * 1.12, p * 1.1, p * .92, p * .78], ([640, 600, 480, 380], [1150, 1080, 950, 850], [2400, 2350, 2300, 2300]), .03, .55)
def sullen(r): return room(mix((murmur(r, 1.7) * env(1.7, .3, .5, .7, 2.5), 0, .7), (sigh(r, 118), .1, .3), (sigh(r, 175), .3, .2), (pluck('E3', 1.6, .3, r), 0, .5), (pluck('C3', 1.6, .3, r), .36, .5), (pluck('A2', 2.2, .3, r), .72, .7)), 1.0, .28)

# ---------- when one clicks on them ----------
def b_bakery(r): return mix((knead(r), 0, .9), (knead(r), .34, .8), (bake(r), .66, 1))
def b_brewery(r): return mix((stir(r), 0, .9), (store_ale(r), .62, .9), (grains(r, .9, 16, lambda: bubble(r, r.uniform(240, 520), .06), 1), .8, .6))
def b_weaver(r): return mix((weave(r), 0, 1), (baa(r), .62, .45), (weave(r), .8, .8))
def b_tavern(r): return room(mix((clink(r), 0, .5), (lute(r, 0, .15)[:int(1.9 * SR)] * env(1.9, .01, 1.2, .6, 2), .12, .9), (laugh(r, 140), .5, .3), (murmur(r, 1.8) * env(1.8, .2, .8, .6, 2), 0, .5)), .7, .2)

GOODS = dict(bake=(bake, 4), knead=(knead, 4), stir=(stir, 4), tread=(tread, 5), weave=(weave, 4), shear=(shear, 4), storebread=(store_bread, 3), storeale=(store_ale, 3), storecloth=(store_cloth, 3), baa=(baa, 4), tavern=(tavern, 4), merry=(merry, 1), sullen=(sullen, 1))
BUILDINGS.update(bakery=b_bakery, brewery=b_brewery, weaver=b_weaver, tavern=b_tavern)
