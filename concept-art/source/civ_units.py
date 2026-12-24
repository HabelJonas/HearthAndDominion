"""Weapons, tools, props and ships. People and animals are in figures.py."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from figures import *; import folk, troops; U.update(folk.FOLK); U.update(troops.TROOPS); EDGE = '#a4adb3'; DARK = folk.DARK

# ---------- weapons: the grip is the origin, the tip points up, the edge towards -Y ----------
def shaft(g, a, b, r=.028, c='#7d5f3d'): g.beam((0, 0, a), (0, 0, b), r, c, 6)
def blade(g, z, L=.4, w=.058, c=EDGE, t=.017, neck=.022): # like a leaf, with a ridge on both sides
    cut = lambda z, y, x: [(x, 0, z), (0, y, z), (-x, 0, z), (0, -y, z)]; g.loft([cut(z, neck, t), cut(z+L*.3, w, t), cut(z+L*.7, w*.6, t*.8), cut(z+L, .002, .002)], lambda i, j: c if j % 2 else cmix(c, DARK, .22)); g.lathe([(.036, -.12), (.031, .02)], 6, cmix(c, DARK, .4), (0, 0, z))
def spear(g): shaft(g, -.95, 1.72); blade(g, 1.72); g.beam((0, -.095, 1.66), (0, .095, 1.66), .013, cmix(EDGE, DARK, .25), 4); g.cyl(.03, .034, .1, 6, IRON, (0, 0, -.98)) # the wings below the blade are German
def dory(g): shaft(g, -1.02, 1.72, .027, '#8a6a40'); blade(g, 1.72, .42, .062, '#b08a4c'); g.lathe([(.004, -1.3), (.03, -1.12), (.033, -1.)], 4, '#93672f'); g.cyl(.036, .036, .34, 6, '#4a3020', (0, 0, -.16))
def lance(g): # with the pennon of its lord
    g.loft([ell(0, 0, z, r, r, 6) for z, r in ((-.88, .036), (-.2, .042), (-.12, .028), (.12, .028), (.2, .044), (2.42, .025))], lambda i, j: '#4a3020' if i == 2 else '#6d4f33', cap0=True, cap1=True); blade(g, 2.42, .34, .05); Y = lambda y, z: (.02*math.sin(y*9), y, z)
    for z0, z1, c in ((2.34, 2.18, folk.T1), (2.18, 2.1, '#d3c9b3'), (2.1, 1.94, folk.T2)): t0, t1 = (2.34-z0)/.4, (2.34-z1)/.4; e = lambda t: .56-.2*(1-abs(2*t-1)); g.face([Y(.02, z0), Y(.02, z1), Y(.3, z1), Y(.3, z0)], c); g.face([Y(.3, z0), Y(.3, z1), Y(e(t1), z1), Y(e(t0), z0)], c)
def xyston(g): shaft(g, -1.2, 2.72, .026, '#7a5a35'); blade(g, 2.72, .44, .056, '#b08a4c'); g.lathe([(.004, -1.5), (.034, -1.36), (.03, -1.2)], 4, '#93672f'); g.cyl(.036, .036, .36, 6, '#4a3020', (0, 0, -.18)); [g.face([(0, .02, 2.6), (0, .03, 2.54), (s*.05, .26, 2.36), (s*.06, .24, 2.44)], c) for s, c in ((-1, folk.T1), (1, folk.T2))]
def sword(g): g.box(.09, .035, .95, STEEL, (0, 0, .12), .6); g.box(.36, .07, .07, GOLD, (0, 0, .08)); g.box(.06, .06, .24, LEATHER, (0, 0, -.14)); g.ico(.06, GOLD, (0, 0, -.17), sub=0)
def greatsword(g):
    cut = lambda z, y, x=.016: [(x, 0, z), (0, y, z), (-x, 0, z), (0, -y, z)]; g.loft([cut(.13, .062), cut(1.3, .046, .013), cut(1.5, .03, .01), cut(1.62, .002, .002)], lambda i, j: EDGE if j % 2 else cmix(EDGE, DARK, .2)); [g.face([(s*.0175, -.013, .16), (s*.0175, .013, .16), (s*.0145, .009, 1.05), (s*.0145, -.009, 1.05)], '#59626a') for s in (-1, 1)]
    [g.beam((0, s*.02, .12), (0, s*.24, .165), .021, IRON, 4, .015) for s in (-1, 1)]; g.beam((0, 0, -.33), (0, 0, .13), .021, '#4a3020', 6, .026); [g.cyl(.027, .027, .02, 6, '#a98444', (0, 0, z)) for z in (-.3, -.1, .08)]; g.lathe([(.02, -.44), (.05, -.41), (.05, -.36), (.02, -.33)], 8, '#a98444')
def bow(g): # its ends bend forward, the string is drawn by the game
    P = [(0, .28, .8), (0, .235, .74), (0, .06, .56), (0, -.07, .36), (0, -.12, .12), (0, -.12, -.12), (0, -.07, -.36), (0, .06, -.56), (0, .235, -.74), (0, .28, -.8)]; R = [.012, .02, .024, .027, .025]; [g.beam(a, b, r, '#6b4a2b' if i % 8 else '#c0ae88', 5, q) for i, (a, b, r, q) in enumerate(zip(P, P[1:], R+R[::-1][1:], R[1:]+R[::-1][1:]))]; g.cyl(.034, .034, .17, 6, folk.T1, (0, -.12, -.085))
def crossbow(g): # spanned, with a bolt in the groove
    w = '#6b4a2b'; g.beam((0, .46, -.035), (0, .1, .0), .03, w, 5, .036); g.beam((0, .1, .0), (0, -.52, .012), .036, w, 5, .032); Q = [(0, -.46, .03), (.17, -.45, .032), (.33, -.38, .034), (.44, -.27, .036)]
    for s in (-1, 1): [g.beam((s*a[0], *a[1:]), (s*b[0], *b[1:]), r, '#4b3b2b', 5, q) for a, b, r, q in zip(Q, Q[1:], (.03, .027, .021), (.027, .021, .012))]; g.beam((s*.44, -.27, .036), (0, -.05, .045), .007, '#d9d0bc', 3); g.beam((s*.045, -.5, .02), (s*.055, -.62, .015), .011, IRON, 4)
    g.beam((-.055, -.62, .015), (.055, -.62, .015), .011, IRON, 4); g.beam((-.05, -.46, .03), (.05, -.46, .03), .04, '#8a7a5a', 5); g.beam((0, .06, -.04), (0, .33, -.1), .01, IRON, 4); g.cyl(.022, .022, .03, 6, '#c0ae88', (0, -.05, .025)); g.beam((0, -.05, .052), (0, -.6, .052), .011, '#b8986a', 4); g.beam((0, -.6, .052), (0, -.68, .052), .02, EDGE, 4, .003); [g.face([(0, -.07, .056), (0, -.2, .056), (s*.028, -.09, .066)], folk.T1) for s in (-1, 1)]
def crozier(g): # the staff of an abbot
    shaft(g, -1.08, .98, .024, '#553a25'); B = '#a98444'; g.cyl(.026, .03, .1, 6, IRON, (0, 0, -1.12)); g.lathe([(.026, .96), (.05, 1.), (.05, 1.03), (.028, 1.07), (.026, 1.2)], 7, B)
    P = [(-(.14-.013*i)*math.cos(i*.52)+.14, 1.24+(.14-.013*i)*math.sin(i*.52)*1.12) for i in range(10)]; [g.beam((a, 0, z), (b, 0, q), .027-.0014*i, B, 5, .0256-.0014*i) for i, ((a, z), (b, q)) in enumerate(zip([(0, 1.18)]+P, P))]; [g.ico(.022, B, (x, 0, z), sub=0) for x, z in ((.05, 1.43), (.2, 1.42), (-.03, 1.32))]
def thyrsos(g): # a stalk of fennel with the cone of a pine, ivy and ribbons
    shaft(g, -1.08, 1.06, .023, '#a08c5c'); [g.cyl(.027, .027, .018, 6, '#7f6d44', (0, 0, z)) for z in (-.6, -.15, .3, .72)]; g.lathe([(.03, 0), (.075, .05), (.088, .12), (.066, .21), (.03, .28), (.004, .31)], 7, lambda i, j: ('#7a5a30', '#8f6c3a', '#66491f')[(i+j) % 3], (0, 0, 1.06))
    [g.face([(.03*math.cos(a), .03*math.sin(a), z), (.1*math.cos(a+.35), .1*math.sin(a+.35), z+.035), (.125*math.cos(a), .125*math.sin(a), z-.03), (.1*math.cos(a-.35), .1*math.sin(a-.35), z-.01)], ('#5b6a3c', '#6f7c48')[i % 2]) for i, (a, z) in enumerate((k*1.9, 1.04-.035*k) for k in range(6))]; g.cyl(.034, .034, .05, 6, folk.T1, (0, 0, .8)); [g.face([(0, .03, .84), (0, .035, .8), (s*.07, .09, .5), (s*.1, .06, .47), (s*.045, .06, .62)], c) for s, c in ((-1, folk.T1), (1, folk.T2))]
def labrys(g): # the double axe, large enough for a creature
    shaft(g, -.9, 1.32, .05, '#553a25'); [g.cyl(.056, .056, .05, 7, '#4a3020', (0, 0, z)) for z in (-.8, -.45, -.1, .2)]; g.cyl(.075, .075, .34, 7, '#93672f', (0, 0, .88)); g.lathe([(.056, 1.3), (.07, 1.36), (.004, 1.52)], 6, '#93672f')
    for s in (-1, 1):
        I, M, O = [(.06, .94), (.06, 1.05), (.06, 1.16)], [(.36, .68), (.44, 1.05), (.36, 1.42)], [(.45, .55), (.585, .8), (.62, 1.05), (.585, 1.3), (.45, 1.55)]; q = lambda p, x: (x, s*p[0], p[1])
        for k in (-1, 1): g.face([q(I[0], k*.035), q(I[1], k*.045), q(M[1], k*.02), q(M[0], k*.016)], '#6f787e'); g.face([q(I[1], k*.045), q(I[2], k*.035), q(M[2], k*.016), q(M[1], k*.02)], '#7d868c'); [g.face([q(a, x), q(b, y_), q(c, 0), q(d, 0)], EDGE) for a, x, b, y_, c, d in ((M[0], k*.016, M[1], k*.02, O[1], O[0]), (M[1], k*.02, M[2], k*.016, O[4], O[3]))]; g.face([q(M[1], k*.02), q(O[3], 0), q(O[2], 0), q(O[1], 0)], EDGE)
        g.face([q(I[2], .035), q(I[2], -.035), q(M[2], -.016), q(M[2], .016)], '#8b949a'); g.face([q(I[0], .035), q(I[0], -.035), q(M[0], -.016), q(M[0], .016)], '#59626a')
def knife(g): g.box(.07, .025, .4, STEEL, (0, 0, .06), .5); g.box(.06, .06, .16, LEATHER, (0, 0, -.1))
def arrow(g): g.beam((0, .5, 0), (0, -.5, 0), .028, '#d9b98a', 4); g.beam((0, -.48, 0), (0, -.68, 0), .06, STEEL, 4, .005); [g.face([(0, .5, 0), (.12*math.cos(a), .56, .12*math.sin(a)), (.1*math.cos(a), .3, .1*math.sin(a)), (0, .26, 0)], TEAM) for a in (0, 2.1, 4.2)]
def ballista_bolt(g): 
    with g.at(sc=1.7): arrow(g)
# ---------- props ----------
def relic(g):
    with g.mat(metal=.5): g.box(1.2, .8, .7, GOLD, (0, 0, .3), 1.05); g.gable(1.26, .84, .4, '#f0c860', (0, 0, 1.), .06, GOLD, .06); [g.beam((a, b, 0), (a, b, .32), .07, GOLD) for a in (-.5, .5) for b in (-.3, .3)]
    with g.mat(emit=1.2): [g.ico(.12, c, (x, -.43, .66), sub=0) for x, c in ((-.35, '#7ff0dc'), (0, '#ff7a5a'), (.35, '#7ff0dc'))]; g.ico(.14, '#fff0b0', (0, 0, 1.5), sub=0)
def shrine(g): g.box(2.6, 2.2, .5, MARB[1], (0, 0, -.1), .95); g.box(1.9, 1.5, .4, MARB[0], (0, 0, .4), .95); [g.lathe([(.22, 0), (.18, 1.2*h)], 7, MARB[i % 3], (x, y, .1)) for i, (x, y, h) in enumerate(((-1.5, 1., 1.6), (1.5, 1., .8), (-1.6, -1., .5)))]; g.ico(.5, '#74a850', (1.4, -.9, .1), (1.2, 1, .5), .2, 1)
def gold_ore(g):
    for x, y, r in ((0, 0, 1.7), (1.9, .7, 1.1), (-1.5, 1.1, 1.05), (.6, -1.6, .9)): g.ico(r, '#8f8272', (x, y, r*.35), (1.1, 1, .95), .2, 1, '#6d6256')
    with g.mat(emit=.12, metal=.6): [g.ico(.34+.1*(i % 3), '#f2bf3a', (1.75*math.cos(a)*(.6+.4*(i % 2)), 1.6*math.sin(a)*(.6+.4*(i % 2)), .7+.5*((i*7) % 3)), (1, 1, 1.2), .2, 0) for i, a in enumerate([k*.75 for k in range(9)])]
def load_gold(g): g.box(.72, .56, .1, '#8a6238'); [g.ico(r, '#f2bf3a', (x, y, z), (1.1, 1, .9), .18, 0) for x, y, z, r in ((-.17, 0, .24, .2), (.2, .06, .22, .18), (.02, -.05, .44, .16))]
def rubble(g): [g.ico(g.r.uniform(.5, 1.3), ('#8f877c', '#a39b8f', '#5d4a3a')[i % 3], (g.r.uniform(-3.4, 3.4), g.r.uniform(-3, 3), .1), (1.2, 1, .7), .25, 0) for i in range(16)]; [g.beam((g.r.uniform(-3, 3), g.r.uniform(-3, 3), .3), (g.r.uniform(-3, 3), g.r.uniform(-3, 3), g.r.uniform(.6, 2)), .14, '#3a2a1f') for _ in range(7)]
def flame(g): fire(g, 0, 0, 0, 1.)
def banner_g(g): g.beam((0, 0, 0), (0, 0, 5.4), .09, TIM, 6); g.beam((-.7, -.05, 5.), (.7, -.05, 5.), .06, TIM); P = [(-.6, 5), (.6, 5), (.6, 2.9), (.3, 2.5), (0, 2.9), (-.3, 2.5), (-.6, 2.9)]; g.poly(P, TEAM, lambda a, b: (a, -.1, b)); g.poly(P[::-1], TEAM, lambda a, b: (a, -.02, b)); g.box(.14, .06, 1.1, '#22201f', (0, -.12, 3.5)); g.box(.62, .06, .14, '#22201f', (0, -.12, 4.1)); g.ico(.16, GOLD, (0, 0, 5.55), sub=0)
def banner_h(g):
    col(g, 0, 0, 0, 3.4, .22); g.beam((-.6, -.3, 3.), (.6, -.3, 3.), .05, GOLD); P = [(-.5, 3), (.5, 3), (.5, 1.5), (0, 1.1), (-.5, 1.5)]; g.poly(P, TEAM, lambda a, b: (a, -.34, b)); g.poly(P[::-1], TEAM, lambda a, b: (a, -.27, b)); g.lathe([(.26, -.03), (.26, .03)], 9, GOLD, (0, -.36, 2.3)) if False else g.box(.5, .05, .1, GOLD, (0, -.37, 1.75)); g.lathe([(.12, 0), (.34, .3), (.4, .5)], 8, GOLD, (0, 0, 3.4))
    with g.mat(emit=1.2): g.ico(.24, '#ffb03a', (0, 0, 4.), (1, 1, 1.4), .1, 1)

# ---------- ships: the bow looks along +x while modelling and is turned afterwards ----------
def hullset(L, B, sheer=1.6, low=1.5):
    K = lambda t: -1.4+1.8*max(0, (t-.75)/.25)**2+1.2*max(0, (.2-t)/.2)**2; G = lambda t: low+sheer*max(0, (.32-t)/.32)**1.8+sheer*1.15*max(0, (t-.66)/.34)**1.8; W = lambda t: max(.04, (lerp(.5, 1, math.sin(PI/2*clamp(t/.4))) if t < .4 else 1 if t < .58 else max(0, 1-((t-.58)/.42)**2.2)**.8)); return Hull(L, B, K, G, W, 2.2, 1.)
def cog(war=False):
    g = Geo(4, .06); g.part('Hull').__enter__(); L, B = (22, 3.5) if war else (19, 3.9); H = hullset(L, B, 1.5, 1.9); w = ['#3a2a22', '#5a3d28', '#8f5d31', '#a56d3a', TEAM if war else '#b47a42', '#8f5d31']; H.shell(g, w, 16); D = lambda t: H.G(t)-.75; dc = ['#c79a62', '#b98a52', '#d0a56e']; H.deck(g, .03, .97, D, dc, n=8, planks=6); H.wall(g, 0, .97, lambda t: H.G(t)-.8, lambda t: H.G(t)+.02, '#8a5a30', 14, k0=.97, rail='#e2b65a', rr=.1); X = lambda t: -L/2+L*t
    for a, b in ((.0, .2), (.8, .96)):
        c0 = lambda t: H.G(t)+1.5; H.wall(g, a, b, H.G, c0, lambda i: '#9a6536' if i % 2 else '#a8713c', 4, 1.06); H.deck(g, a, b, c0, dc, 1.02, 3, 5); H.wall(g, a, b, c0, lambda t: c0(t)+.7, TEAM, 4, 1.14, k0=1.06, rail='#e2b65a')
        t = b if a < .5 else a; p, q = H.edge(t, D(t)), H.edge(t, c0(t), 1.06); g.face([(p[0], -p[1], p[2]), (p[0], p[1], p[2]), (q[0], q[1], q[2]), (q[0], -q[1], q[2])], '#8f5d31'); g.beam((q[0], -q[1], q[2]), q, .12, '#e2b65a')
    mx = X(.5); mast(g, mx, 1, 17 if war else 15.4, .34); sail(g, mx+.4, 15 if war else 13.6, 8.6, 10, 8.4, 2.4, lambda u, v: (TEAM if int(u*6) % 2 == 0 else '#f3e6c8') if war else (TEAM if .38 < u < .62 or .38 < v < .6 else '#f3e6c8'), 12, 8, -.3); nest(g, mx, 15.6 if war else 14.2, .9); flag(g, mx, 18.6 if war else 17, 3.8, 1.1, TEAM, '#f2a63b'); [g.beam((mx, 0, 14), H.edge(t, None, 1., s), .05, '#3a2b1e', 3) for t in (.36, .44, .56) for s in (-1, 1)]
    if war:
        for s in (-1, 1): [shield2(g, H.edge(t, H.G(t)-.3, 1.03, s), s) for t in (.27, .35, .43, .51, .59, .67, .75)]
        with g.at(X(.88), 0, H.G(.88)+1.6): g.box(.5, .5, .9, TIM); g.beam((-1, 0, 1.), (1.1, 0, 1.1), .1, '#8a6238'); [g.beam((.8, 0, 1.1), (.3, s*1.2, 1.1), .08, IRON) for s in (-1, 1)]
        with g.at(X(.1), 0, H.G(.1)+1.6): g.box(.5, .5, .9, TIM); g.beam((-1, 0, 1.), (1.1, 0, 1.1), .1, '#8a6238'); [g.beam((.8, 0, 1.1), (.3, s*1.2, 1.1), .08, IRON) for s in (-1, 1)]
    else: [crate(g, mx+x, y, D(.5), 1., r) for x, y, r in ((-3, 1.2, .2), (-2, 1.6, .5), (3, -1.3, .1))]; [barrel(g, mx+x, y, D(.5), 1.) for x, y in ((2.4, 1.6), (3.2, 1.3), (-2.6, -1.6))]
    g.box(.9, .16, 3.2, '#5a3a24', (X(0)-.8, 0, -1.4)); lantern(g, X(0)-.6, 0, H.G(0)+2.6, 1.1); return g
def shield2(g, e, s):
    with g.at(*e, rx=-PI/2*s): g.cyl(.5, .5, .12, 9, '#5d3c22'); g.cyl(.42, .38, .2, 9, TEAM); g.ico(.13, GOLD, (0, 0, .2), sub=0)
def galley(war=False):
    g = Geo(6, .06); g.part('Hull').__enter__(); L, B = (27, 2.5) if war else (20, 3.4); H = hullset(L, B, 1.9 if not war else 1.3, 1.4); w = ['#3a2a22', '#6e4526', '#a56d3a', TEAM, '#e6d8b8', '#8f5d31']; H.shell(g, w, 18); D = lambda t: H.G(t)-.6; dc = ['#d0a56e', '#c79a62', '#dab27c']; H.deck(g, .03, .97, D, dc, n=9, planks=6); H.wall(g, 0, .97, lambda t: H.G(t)-.65, lambda t: H.G(t)+.02, '#8a5a30', 14, k0=.97, rail=GOLD, rr=.08); X = lambda t: -L/2+L*t
    P = [(X(0)-.6, 0, H.G(0)-.2), (X(0)-1.6, 0, H.G(0)+1.3), (X(0)-1.3, 0, H.G(0)+2.6), (X(0)-.2, 0, H.G(0)+3.2)]; [g.beam(a, b, .3-.05*i, '#a56d3a', 6) for i, (a, b) in enumerate(zip(P, P[1:]))]; [g.beam(P[2], (P[2][0]+.9*math.cos(a), 0, P[2][2]+1.1*math.sin(a)), .12, TEAM, 4, .03) for a in (.3, .8, 1.3)]
    for s in (-1, 1): e = H.p(.92, .72, s); g.ico(.36, '#f6f1e6', (e[0], e[1]+.04*s, e[2]), (1.3, .3, .8), .02, 1); g.ico(.17, '#1c2a4a', (e[0]+.05, e[1]+.12*s, e[2]), (1, .4, 1), .02, 1)
    mx = X(.5); mast(g, mx, .6, 12.6 if war else 14, .28); sail(g, mx+.4, 11.8 if war else 13, 8.4, 8.8, 6.4 if war else 8.2, 1.9, lambda u, v: TEAM if (v > .82 or v < .12) else '#f7efdc', 12, 8, -.3, emblem=[(DISC, GOLD, 1.7, (0, 0)), (SUNR, TEAM, 1., (0, 0))] if war else [(FLAME, TEAM, 1.7, (0, 0)), (INNER, GOLD, 1.7, (0, 0))]); flag(g, mx, 13.6 if war else 15, 3., .9, TEAM, '#f2a63b'); [g.beam((mx, 0, 11.4), H.edge(t, None, 1., s), .045, '#3a2b1e', 3) for t in (.38, .6) for s in (-1, 1)]
    n = 12 if war else 5
    for i in range(n):
        t = lerp(.2, .78, i/(n-1))
        for s in (-1, 1):
            e = H.edge(t, H.G(t)-.35, 1., s); o = (e[0]-.4, e[1]+3.3*s, -.45)
            with g.part('Oar%d%s' % (i, 'L' if s > 0 else 'R'), e): g.beam((e[0]+.1, e[1]-.9*s, e[2]+.45), o, .06, '#d9b98a', 5); g.beam(o, (o[0]-.1, o[1]+1.05*s, o[2]-.55), .17, '#e6cfa2', 4, .12)
    if war:
        with g.mat(metal=.4): [g.beam((X(1)+1., 0, z), (X(1)+4.2, 0, z-.1), .24, BRONZE, 6, .1) for z in (-.1, .35)]
        g.box(3, 3.6, .3, '#8a6238', (X(.86), 0, H.G(.86)+.7)); [g.box(3, .14, .7, TEAM, (X(.86), s*1.75, H.G(.86)+1.)) for s in (-1, 1)]; [shield2(g, H.edge(t, H.G(t)+.1, 1.03, s), s) for t in (.24, .34, .44, .54, .64, .74) for s in (-1, 1)]; g.box(2.4, 2.4, 1.6, '#e6d8b8', (X(.1), 0, H.G(.1)-.3)); g.box(2.7, 2.7, .2, TEAM, (X(.1), 0, H.G(.1)+1.3))
    else: [pot(g, mx+x, y, D(.5), 1.2) for x, y in ((-3, 1.2), (-2.2, 1.6), (3, -1.3), (2.2, -1.5), (2.8, 1.4))]; [crate(g, mx-2.6, -1.4, D(.5), 1., .3)]
    return g
def turned(o): o.data.transform(Matrix.Rotation(-PI/2, 4, 'Z')); o['bones'] = repr({k: (y, -x, z) for k, (x, y, z) in eval(o['bones']).items()}); return o
def ships(): return dict(GermanTransport=turned(cog().obj('a', False)), GermanWarship=turned(cog(True).obj('a', False)), GreekTransport=turned(galley().obj('a', False)), GreekWarship=turned(galley(True).obj('a', False)))
WEAPONS = dict(Spear=spear, Dory=dory, Lance=lance, Xyston=xyston, Sword=sword, Greatsword=greatsword, Bow=bow, Crossbow=crossbow, Crozier=crozier, Thyrsos=thyrsos, Labrys=labrys, ToolKnife=knife, Arrow=arrow, BallistaBolt=ballista_bolt)
def rope(g): g.cyl(.022, .022, 1, 5, '#d9c79a')
def bowstring(g): g.cyl(.009, .009, 1, 3, '#f0ead8')
def fish(g): g.ico(.2, '#7fb4c8', (0, 0, 0), (.45, 1.6, .75), .03, 1, '#dfe9ea'); [g.face([(0, .28, 0), (0, .5, .16), (0, .5, -.16)][::k], '#5f94a8') for k in (1, -1)]
def plant(ripe):
    def f(g):
        r = g.r; tall = 1.05 if ripe else .8
        for i in range(11):
            a = r.random()*6.28; d = .3*math.sqrt(r.random()); x, y = d*math.cos(a)*1.3, d*math.sin(a); l = Vector((r.uniform(-.16, .16), r.uniform(-.16, .16), 0)); w = Vector((math.cos(a*3), math.sin(a*3), 0))*.032; b = Vector((x, y, -.05)); t = b+l+Vector((0, 0, tall*r.uniform(.8, 1.1))); c = cmix('#d9b04a', '#b98f35', r.random()*.6) if ripe else cmix('#7fae48', '#5c9140', r.random())
            g.face([b-w, b+w, t+w*.6, t-w*.6], c)
            if ripe: g.beam(t-Vector((0, 0, .06)), t+l*.5+Vector((0, 0, .24)), .055, '#f0c850', 4, .02)
            else: q = b.lerp(t, .5); g.face([q-w, q+w, q+Vector((l.y, -l.x, 0))*1.6+Vector((0, 0, .22))], cmix(c, '#a6cc5c', .4))
    return f
def sheaf(g): g.cyl(.17, .1, .45, 8, '#d9b04a'); g.cyl(.1, .27, .45, 8, '#e8c052', (0, 0, .42)); g.cyl(.125, .125, .08, 8, '#a87a44', (0, 0, .4)); [g.ico(.07, '#f4d06a', (.2*math.cos(i*.9), .2*math.sin(i*.9), .92), (1, 1, 1.4), sub=0) for i in range(7)]
PROPS = dict(Rope=rope, BowString=bowstring, Fish=fish, CropRipe=plant(True), CropGreen=plant(False), Sheaf=sheaf, Relic=relic, Shrine=shrine, LoadGold=load_gold, Rubble=rubble, Flame=flame, GermanBanner=banner_g, GreekBanner=banner_h)

if __name__ == '__main__': # contact sheet: blender -b --factory-startup -P civ_units.py -- out.png
    out = sys.argv[sys.argv.index('--')+1]; reset(); look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7)
    for i, k in enumerate(U): g = Geo(3, .06); portrait(g, k, WEAPONS); o = g.obj(k); o.location = ((i % 7)*3.6, -(i//7)*4.6, 0); print('MODEL', k, sum(len(p.vertices)-2 for p in o.data.polygons), 'bones', len(g.bones))
    s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 48; s.cycles.use_denoising = True; s.render.resolution_x = 2100; s.render.resolution_y = 1250; s.view_settings.view_transform = 'Standard'
    bpy.ops.mesh.primitive_plane_add(size=900, location=(0, 0, -.02)); pl = bpy.context.object; m = bpy.data.materials.new('gr'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.17, .26, .08, 1); pl.data.materials.append(m)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); s.collection.objects.link(cam); s.camera = cam; v = Vector((.35, -1, .5)).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.location = Vector((11, -4.6, 1.1))+v*300; cd.clip_end = 900; cd.ortho_scale = 25; s.render.filepath = out; bpy.ops.render.render(write_still=True)
