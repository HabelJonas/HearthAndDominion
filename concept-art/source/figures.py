"""People, animals and creatures with joints. Everything stands upright with hanging arms; the game bends it (Assets/Scripts/Runtime/Animation).
Each `part` is one bone. Limbs hang straight down from their pivot, so the game only needs the pivots. Looks towards -Y; the right hand is at -X."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from civ_buildings import *
SKIN = ('#e6b083', '#cf9468'); IRON, STEEL, BRONZE, LEATHER = '#8d979f', '#c3ccd2', '#c98f4a', '#6b4426'; GREEN = '#4f5a3a'; INK = '#231a16'

def ell(x, y, z, a, b, n=8, rot=0): return [(x+a*math.cos(2*PI*i/n+rot), y+b*math.sin(2*PI*i/n+rot), z) for i in range(n)]
def skin(g, rings, c, on, cap0=False, cap1=False):
    """A tube whose rings hang on different bones, so it stretches over a joint."""
    n = len(rings[0])
    for i in range(len(rings)-1):
        for j in range(n): k = (j+1) % n; g.face([rings[i][j], rings[i][k], rings[i+1][k], rings[i+1][j]], c(i, j) if callable(c) else c, on=[on[i], on[i], on[i+1], on[i+1]])
    if cap0: g.face(rings[0][::-1], c(0, 0) if callable(c) else c, on=[on[0]]*n)
    if cap1: g.face(rings[-1], c(len(rings)-2, 0) if callable(c) else c, on=[on[-1]]*n)

# ---------- people ----------
HIP, KNEE, ANKLE, SHO, ELB, HAND, NECK = .84, .47, .11, 1.47, 1.14, .81, 1.6; LX, AX = .155, .375
def limbs(g, hose, boot, skin_c, sleeve, cuff, arm=1., bare=False, legs=True, leg=1., tall=.2):
    for s, k in ((1, 'L'), (-1, 'R')):
        with g.part('Arm'+k, (s*AX, 0, SHO)): g.ico(.142*arm, sleeve, (s*AX*.97, 0, SHO), (1, 1, .95), .03, 1); g.beam((s*AX, 0, SHO), (s*AX, 0, ELB), .122*arm, sleeve, 6, .1*arm)
        with g.part('Fore'+k, (s*AX, 0, ELB)): g.ico(.1*arm, sleeve, (s*AX, 0, ELB), sub=0, jit=.03); g.beam((s*AX, 0, ELB), (s*AX, 0, HAND+.07), .1*arm, cuff or skin_c, 6, .074*arm)
        with g.part('Hand'+k, (s*AX, 0, HAND)): g.ico(.098*max(1, arm*.95), skin_c, (s*AX, 0, HAND), (.9, 1.05, 1.1), .03, 1); g.beam((s*AX-s*.05, -.06, HAND+.05), (s*AX-s*.09, -.1, HAND-.05), .032, skin_c, 4, .026)
        if not legs: continue
        with g.part('Thigh'+k, (s*LX, 0, HIP)): g.beam((s*LX, 0, HIP+.04), (s*LX, 0, KNEE), .165*leg, hose, 7, .125*leg)
        with g.part('Shin'+k, (s*LX, 0, KNEE)): g.ico(.122*leg, skin_c if bare else hose, (s*LX, 0, KNEE), sub=0, jit=.03); g.beam((s*LX, 0, KNEE), (s*LX, 0, ANKLE), .122*leg, skin_c if bare else hose, 7, .09*leg); g.cyl(.105*leg, .13*leg, tall, 7, boot, (s*LX, 0, ANKLE)) if not bare else [g.cyl(.108*leg, .108*leg, .035, 7, boot, (s*LX, 0, z)) for z in (.2, .3)]
        with g.part('Foot'+k, (s*LX, 0, ANKLE)): g.loft([ell(s*LX, -.055, 0, .105*leg, .2*leg, 7), ell(s*LX, -.05, .07, .1*leg, .185*leg, 7), ell(s*LX, .0, .15, .085*leg, .1*leg, 7)], boot, cap0=True, cap1=True)
def torso(g, c, belt='#3a2a1c', w=1., low=None, neck=None, buckle=GOLD):
    with g.part('Hips', (0, 0, HIP)): g.loft([ell(0, 0, .72, .27*w, .2*w), ell(0, 0, .84, .31*w, .225*w), ell(0, 0, 1., .295*w, .205*w)], low or c, cap0=True, cap1=True); g.loft([ell(0, 0, .93, .312*w, .222*w), ell(0, 0, 1.03, .306*w, .218*w)], belt, cap0=True, cap1=True); g.box(.1, .04, .09, buckle, (0, -.225*w, .935))
    with g.part('Chest', (0, 0, 1.)): g.loft([ell(0, 0, .97, .29*w, .2*w), ell(0, 0, 1.2, .335*w, .235*w), ell(0, 0, 1.42, .375*w, .24*w), ell(0, .01, 1.55, .27*w, .19*w), ell(0, .01, 1.6, .13*w, .12*w)], c, cap0=True, cap1=True)
def skirt(g, c, z=.5, r=.4, top=.95, n=9, trim=None):
    with g.part('Hips'): g.lathe([(r*1.02, z), (r*.95, z+.02), (.31, top)], n, (lambda i, j: trim if i == 0 and trim else (c if j % 2 else cmix(c, '#1a1010', .1)))); 
def face(g, skin_c=SKIN[0], hair='#6b4426', beard=None, long=False, brow=True):
    z = 1.86; g.cyl(.095, .1, .16, 7, skin_c, (0, .01, 1.55)); g.ico(.245, skin_c, (0, -.01, z), (.95, 1, 1.08), .02, 1); g.beam((0, -.2, z+.02), (0, -.31, z-.05), .045, cmix(skin_c, '#c05a3a', .12), 4, .04)
    for s in (-1, 1): g.box(.042, .02, .06, INK, (s*.092, -.238, z+.012)); g.ico(.05, skin_c, (s*.235, .02, z-.01), (.5, .9, 1.2), sub=0); (g.beam((s*.05, -.243, z+.1), (s*.15, -.226, z+.095), .017, hair or beard or '#4a3222', 4) if brow else None)
    if hair: g.ico(.262, hair, (0, .045, z+.06), (.98, .97, 1.0), .06, 1); (g.beam((0, .16, z+.02), (0, .24, z-.3), .14, hair, 6, .06) if long else None)
    if beard: g.ico(.17, beard, (0, -.13, z-.17), (1.05, .78, 1.0), .1, 1); g.beam((-.09, -.245, z-.075), (.09, -.245, z-.075), .028, beard, 4)
def head(g, *a, **k):
    with g.part('Head', (0, 0, NECK)): face(g, *a, **k)
def on_head(g, fn, *a, **k):
    with g.part('Head'): fn(g, *a, **k)
def on_chest(g, fn, *a, **k):
    with g.part('Chest'): fn(g, *a, **k)
def cape(g, c, top=1.53, low=.42, w=.3, y=.25, lining=None):
    """Hangs on the shoulders and swings in two halves."""
    mid = (top+low)/2
    with g.part('Cape', (0, y, top-.04)): pass
    with g.part('Cape2', (0, y+.07, mid)): pass
    R = [[(-w, y-.09, top), (-w*.45, y, top), (w*.45, y, top), (w, y-.09, top)], [(-w*1.25, y-.0, (top+mid)/2), (-w*.45, y+.07, (top+mid)/2), (w*.45, y+.07, (top+mid)/2), (w*1.25, y, (top+mid)/2)], [(-w*1.42, y+.03, mid), (-w*.5, y+.1, mid), (w*.5, y+.1, mid), (w*1.42, y+.03, mid)], [(-w*1.6, y+.07, low+.05), (-w*.55, y+.15, low), (w*.55, y+.15, low), (w*1.6, y+.07, low+.05)]]; on = ['Chest', 'Cape', 'Cape2', 'Cape2']
    for side, o in ((1, 0), (-1, -.025)):
        for i in range(3):
            for j in range(3): q = [(x, yy+o, z) for x, yy, z in (R[i][j], R[i][j+1], R[i+1][j+1], R[i+1][j])]; k = [on[i], on[i], on[i+1], on[i+1]]; col_ = c if side > 0 else (lining or cmix(c, '#1a1010', .25)); g.face(q[::side], cmix(col_, '#1a1010', .06*((i+j) % 2)) if j != 1 or side < 0 else col_, on=k[::side])
def quiver(g, c=LEATHER):
    with g.at(.12, .27, 1.02, ry=.4):
        g.cyl(.09, .115, .6, 7, c); g.cyl(.12, .12, .05, 7, GOLD, (0, 0, .55))
        for i in range(5): a = i*1.26; g.beam((.05*math.cos(a), .05*math.sin(a), .5), (.06*math.cos(a), .06*math.sin(a), .78), .012, '#d9b98a', 3); g.box(.05, .05, .12, ('#f1e6d2', TEAM)[i % 2], (.06*math.cos(a), .06*math.sin(a), .7))
def strap(g, c=LEATHER): g.loft([[(-.33, -.2, 1.02), (-.24, -.235, .99)], [(.02, -.262, 1.3), (.1, -.258, 1.26)], [(.3, -.14, 1.55), (.34, -.12, 1.5)]], c, closed=False); g.loft([[(-.24, .235, .99), (-.33, .2, 1.02)], [(.1, .258, 1.26), (.02, .262, 1.3)], [(.34, .12, 1.5), (.3, .14, 1.55)]], c, closed=False)
SH = (AX, -.16, HAND+.05) # the grip of a shield
def shield(g, fn):
    with g.part('Shield', SH):
        with g.at(*SH): fn(g)
def kite(g, c=TEAM):
    P = [(-.33, .42), (-.17, .52), (0, .55), (.17, .52), (.33, .42), (.31, .05), (.17, -.4), (0, -.74), (-.17, -.4), (-.31, .05)]; bow_ = lambda a: .5*a*a; g.poly(P, c, lambda a, b: (a, bow_(a), b)); g.poly([(a*1.07, b*1.06) for a, b in P][::-1], '#e8dfc8', lambda a, b: (a, bow_(a)+.035, b)); g.poly(P[::-1], LEATHER, lambda a, b: (a, bow_(a)+.075, b)); g.box(.07, .04, .92, '#f4ead2', (0, -.035, -.45)); g.box(.5, .04, .075, '#f4ead2', (0, -.0, .16)); g.ico(.075, STEEL, (0, -.05, .19), (1, .6, 1), .02, 1)
def hoplon(g, c=TEAM, r=.52):
    with g.at(rx=PI/2): g.lathe([(r, -.02), (r*1.03, .03), (r*.86, .12), (r*.45, .19), (.02, .21)], 14, lambda i, j: GOLD if i == 0 else c); g.cyl(r*.97, r*.97, .03, 14, LEATHER, (0, 0, -.05))
    with g.mat(metal=.3): g.poly([(.0, .3), (.27, -.24), (.17, -.24), (0, .1), (-.17, -.24), (-.27, -.24)], GOLD, lambda a, b: (a, -.225+.35*(a*a+b*b), b)) # a lambda
def hood(g, c='#6d5f4e', collar=TEAM): # the woollen hood of a farmer: open at the face, a collar over the shoulders, the tip hangs down behind
    R = lambda z, a, b, y, n=9: [(a*math.cos(PI*(-.5+.17)+2*PI*.83*i/(n-1)), y+b*math.sin(PI*(-.5+.17)+2*PI*.83*i/(n-1)), z) for i in range(n)]
    g.loft([R(1.6, .24, .235, .0), R(1.74, .285, .29, .01), R(1.93, .3, .315, .015), R(2.07, .245, .26, .02), R(2.17, .11, .13, .05)], c, closed=False, cap1=True); g.loft([R(1.6, .22, .215, .0), R(1.93, .27, .285, .015), R(2.07, .22, .23, .02)], cmix(c, '#1a1410', .55), closed=False)
    g.beam((0, .14, 2.12), (0, .36, 2.0), .1, c, 6, .07); g.beam((0, .36, 2.0), (.03, .4, 1.68), .07, cmix(c, '#1a1410', .2), 6, .03)
def collar(g, c=TEAM): g.lathe([(.44, 1.36), (.41, 1.45), (.25, 1.6), (.2, 1.64)], 11, lambda i, j: cmix(c, '#1a1010', .12) if i == 0 else c, (0, .01, 0))
def kettle(g, z=1.97):
    with g.mat(metal=.2): g.cyl(.43, .29, .1, 11, IRON, (0, 0, z)); g.lathe([(.285, .08), (.255, .24), (.12, .35), (.02, .38)], 11, STEEL, (0, 0, z))
def corinth(g, z=1.86, crest=TEAM, c=BRONZE, high=1.):
    with g.mat(metal=.35): g.ico(.3, c, (0, .01, z+.05), (1, 1.08, 1.12), .015, 1); g.box(.045, .08, .3, c, (0, -.305, z-.17)); [g.face([(s*.28, -.1, z+.02), (s*.12, -.31, z-.02), (s*.1, -.3, z-.32), (s*.23, -.16, z-.34)][::s], c) for s in (-1, 1)]
    for s in (-1, 1): g.box(.09, .02, .05, INK, (s*.1, -.31, z+.03))
    P = [(-.4, .3), (-.27, .3+.26*high), (0, .4+.3*high), (.32, .32+.28*high), (.52, .12+.1*high), (.6, -.32), (.42, -.12), (.3, .2), (0, .36), (-.28, .28)]
    g.poly(P, crest, lambda a, b: (.045, a, z+b)); g.poly(P[::-1], crest, lambda a, b: (-.045, a, z+b)); [g.face([(-.045, a, z+b), (.045, a, z+b), (.045, a2, z+b2), (-.045, a2, z+b2)], cmix(crest, '#1a1010', .15)) for (a, b), (a2, b2) in zip(P, P[1:])]

def villager_g(g):
    limbs(g, '#4a3a2e', LEATHER, SKIN[0], '#efe2c6', None, tall=.22); torso(g, TEAM, low='#4a3a2e', buckle='#c9a24a'); skirt(g, TEAM, .58, .37); head(g, SKIN[0], '#6b4a30', '#6b4a30'); on_head(g, hood); on_chest(g, collar)
    with g.part('Hips'): g.face([(-.2, -.335, .5), (.2, -.335, .5), (.17, -.25, .95), (-.17, -.25, .95)], '#e9dcc0'); g.box(.13, .1, .16, LEATHER, (.27, -.12, .8))
    on_chest(g, lambda g: (g.face([(-.17, -.235, 1.), (.17, -.235, 1.), (.15, -.25, 1.38), (-.15, -.25, 1.38)], '#e9dcc0'), [g.beam((s*.14, -.25, 1.37), (s*.2, -.08, 1.585), .024, '#e9dcc0', 4) for s in (-1, 1)], g.lathe([(.19, 1.52), (.15, 1.62)], 8, '#efe2c6')))
def villager_h(g):
    limbs(g, SKIN[1], LEATHER, SKIN[1], SKIN[1], None, bare=True); torso(g, WHITE[0], '#c79a3a'); skirt(g, WHITE[0], .5, .4, trim=TEAM); head(g, SKIN[1], '#2f2119', '#2f2119')
    on_head(g, lambda g: g.lathe([(.262, 1.96), (.27, 2.02), (.255, 2.03)], 10, '#6b7748', (0, .03, 0)))
    on_chest(g, lambda g: (g.loft([[(-.335, -.2, 1.01), (-.12, -.25, .98)], [(-.17, -.275, 1.14), (.04, -.285, 1.1)], [(-.02, -.285, 1.27), (.19, -.275, 1.23)], [(.12, -.255, 1.43), (.31, -.21, 1.37)], [(.2, -.2, 1.57), (.385, -.12, 1.5)]], TEAM, closed=False), g.loft([[(-.12, .225, .98), (-.32, .17, 1.)], [(.17, .25, 1.22), (-.02, .262, 1.26)], [(.36, .12, 1.48), (.2, .2, 1.55)]], TEAM, closed=False), g.ico(.05, GOLD, (.27, -.17, 1.51), sub=0)))
def hunter_g(g):
    limbs(g, '#5a4a34', LEATHER, SKIN[0], '#5d6343', LEATHER, tall=.27); torso(g, GREEN); skirt(g, '#404a30', .58, .38); on_chest(g, quiver); on_chest(g, strap); head(g, SKIN[0], '#6b4426', '#6b4426')
    on_head(g, lambda g: (g.cyl(.37, .3, .05, 9, '#404a30', (0, -.03, 1.99)), g.lathe([(.265, 2.02), (.22, 2.2), (.05, 2.3)], 9, '#465036', (0, .02, 0)), g.beam((.2, .02, 2.06), (.3, .22, 2.46), .03, TEAM, 4, .008))); cape(g, TEAM, 1.53, .8, .27)
def hunter_h(g):
    limbs(g, SKIN[1], LEATHER, SKIN[1], '#a87646', LEATHER, bare=True); torso(g, '#b98752', LEATHER); skirt(g, '#a87646', .52, .39); on_chest(g, quiver); on_chest(g, strap); head(g, SKIN[1], '#2f2119')
    on_head(g, lambda g: (g.cyl(.46, .4, .045, 11, '#c79a62', (0, 0, 1.99)), g.ico(.24, '#c79a62', (0, 0, 2.05), (1, 1, .7), .02, 1), g.cyl(.25, .245, .05, 9, TEAM, (0, 0, 2.03)))); cape(g, TEAM, 1.53, .75, .27)
def robe(g, c, trim, dark):
    torso(g, c, trim)
    with g.part('Hips'): g.lathe([(.47, .05), (.455, .1), (.4, .45), (.3, .95)], 11, lambda i, j: trim if i == 0 else (c if j % 2 else dark))
    for s, k in ((1, 'L'), (-1, 'R')):
        with g.part('Fore'+k): g.lathe([(.17, HAND+.1), (.11, ELB+.02)], 7, dark, (s*AX, 0, 0))
def monk_g(g):
    c, d = '#6f4c33', '#5f402b'; limbs(g, d, LEATHER, SKIN[0], c, c); robe(g, c, '#e6d8b8', d); head(g, SKIN[0], None); on_head(g, lambda g: (g.lathe([(.225, 1.8), (.268, 1.88), (.272, 1.97), (.225, 2.04)], 10, '#5a3c26', (0, .05, 0)), g.ico(.235, SKIN[0], (0, .02, 1.93), (1, 1, 1), .01, 1)))
    on_chest(g, lambda g: (g.ico(.27, d, (0, .2, 1.56), (1.05, .7, .65), .05, 1), g.loft([[(-.1, -.225, .98), (.1, -.225, .98)], [(-.1, -.265, 1.3), (.1, -.265, 1.3)], [(-.1, -.2, 1.54), (.1, -.2, 1.54)]], TEAM, closed=False), cross(g, 0, -.29, 1.16, .2)))
    with g.part('Hips'): g.loft([[(-.12, -.475, .14), (.12, -.475, .14)], [(-.11, -.405, .5), (.11, -.405, .5)], [(-.1, -.31, .95), (.1, -.31, .95)]], TEAM, closed=False); g.beam((.16, -.27, .96), (.2, -.36, .5), .02, '#e6d8b8', 4)
def monk_h(g):
    c, d = WHITE[0], WHITE[1]; limbs(g, d, LEATHER, SKIN[1], c, c); robe(g, c, GOLD, d); head(g, SKIN[1], '#d8d4cc', '#d8d4cc', True); cape(g, TEAM, 1.53, .2, .28)
    def crown(g): g.lathe([(.27, 1.97), (.275, 2.03)], 10, GOLD, (0, .02, 0)); [g.ico(.055, '#6b7748', (.28*math.cos(a), .02+.28*math.sin(a), 2.02), (.6, .6, 1.3), sub=0) for a in [i*PI/5 for i in range(10)]]
    on_head(g, crown); on_chest(g, lambda g: g.loft([[(-.335, -.2, 1.01), (-.12, -.25, .98)], [(-.17, -.275, 1.14), (.04, -.285, 1.1)], [(-.02, -.285, 1.27), (.19, -.275, 1.23)], [(.12, -.255, 1.43), (.31, -.21, 1.37)], [(.2, -.2, 1.57), (.385, -.12, 1.5)]], TEAM, closed=False))
def spear_g(g):
    limbs(g, IRON, '#3a3634', SKIN[0], IRON, IRON, 1.08, leg=1.08, tall=.26); torso(g, IRON, LEATHER, 1.05); skirt(g, TEAM, .52, .41); head(g, SKIN[0], None, '#8a5a30'); on_head(g, kettle); on_head(g, lambda g: g.lathe([(.24, 1.52), (.27, 1.66), (.262, 1.95)], 9, IRON, (0, .045, 0))); shield(g, kite)
    on_chest(g, lambda g: (g.loft([ell(0, 0, .98, .33, .235), ell(0, 0, 1.2, .37, .262), ell(0, 0, 1.45, .395, .262), ell(0, 0, 1.57, .28, .2)], TEAM), g.box(.09, .03, .42, '#f2c14a', (0, -.285, 1.03)), g.box(.3, .03, .085, '#f2c14a', (0, -.285, 1.24))))
def spear_h(g):
    limbs(g, SKIN[1], BRONZE, SKIN[1], SKIN[1], LEATHER, 1.05, leg=1.05, tall=.34); torso(g, BRONZE, LEATHER, 1.05); skirt(g, WHITE[1], .56, .37, trim=TEAM); head(g, SKIN[1], None, '#2f2119'); on_head(g, corinth); shield(g, hoplon); cape(g, TEAM, 1.53, .5, .28)
    with g.part('Hips'): [g.box(.12, .035, .27, ('#e8dcc0', TEAM)[i % 2], (.37*math.sin(a), -.37*math.cos(a), .58), rz=a) for i, a in enumerate([k*2*PI/14 for k in range(14)])]
    on_chest(g, lambda g: ([g.ico(.13, cmix(BRONZE, '#ffe0a0', .15), (s*.14, -.17, 1.36), (1, .6, .8), .02, 1) for s in (-1, 1)], [g.box(.14, .4, .06, BRONZE, (s*.27, 0, 1.55)) for s in (-1, 1)]))
def archer_g(g):
    limbs(g, '#4a3a2e', LEATHER, SKIN[0], '#c9b48a', LEATHER, 1.03, tall=.25); torso(g, '#c9b48a', LEATHER, 1.04); skirt(g, '#b8a378', .56, .38); head(g, SKIN[0], None); on_chest(g, quiver); on_chest(g, lambda g: (g.loft([ell(0, 0, 1.12, .36, .262), ell(0, 0, 1.45, .395, .265), ell(0, 0, 1.58, .25, .19)], TEAM), g.lathe([(.42, 1.42), (.3, 1.56), (.16, 1.66)], 10, TEAM, (0, .02, 0))))
    on_head(g, lambda g: (g.lathe([(.17, 1.6), (.262, 1.72), (.285, 1.9), (.25, 2.08), (.06, 2.18)], 10, TEAM, (0, .06, 0)), g.beam((0, .22, 2.1), (0, .5, 1.9), .09, TEAM, 5, .02)))
def archer_h(g):
    limbs(g, SKIN[1], LEATHER, SKIN[1], SKIN[1], LEATHER, bare=True); torso(g, TEAM, LEATHER); skirt(g, TEAM, .52, .39, trim=GOLD); head(g, SKIN[1], '#2f2119'); on_chest(g, lambda g: quiver(g, BRONZE)); on_chest(g, strap); on_chest(g, lambda g: g.loft([ell(0, 0, 1.44, .385, .25), ell(0, 0, 1.49, .36, .24)], GOLD))
    on_head(g, lambda g: (g.lathe([(.272, 1.93), (.265, 2.08), (.17, 2.26), (.05, 2.32)], 9, '#e6d8b8', (0, .02, 0)), g.ico(.09, '#e6d8b8', (0, -.1, 2.31), sub=0), g.lathe([(.28, 1.93), (.28, 1.98)], 9, TEAM, (0, .02, 0))))
def helm(g):
    with g.mat(metal=.25): g.lathe([(.25, 1.6), (.285, 1.7), (.29, 2.02), (.24, 2.14), (.03, 2.2)], 10, STEEL)
    g.box(.4, .05, .042, INK, (0, -.285, 1.9)); g.box(.055, .05, .42, GOLD, (0, -.295, 1.68)); g.box(.36, .05, .05, GOLD, (0, -.29, 1.845)); [g.ico(.016, INK, (s*.1, -.285, z), sub=0) for s in (-1, 1) for z in (1.7, 1.76)]
def knees(g):
    for s, k in ((1, 'L'), (-1, 'R')):
        with g.part('Shin'+k): g.ico(.14, STEEL, (s*LX, -.05, KNEE+.02), sub=1, jit=.02)
def plumed(g):
    with g.part('Head', (0, 0, NECK)): helm(g); g.beam((0, .02, 2.16), (0, .3, 2.44), .09, TEAM, 5, .02)
def knight_g(g):
    with g.mat(metal=.22): limbs(g, STEEL, IRON, IRON, STEEL, STEEL, 1.22, leg=1.2, tall=.3); torso(g, STEEL, LEATHER, 1.16); on_chest(g, lambda g: [g.ico(.2, STEEL, (s*.42, 0, 1.52), (1.05, 1.1, .75), .02, 1) for s in (-1, 1)]); knees(g)
    c = '#f4f0e6'; skirt(g, c, .44, .43); on_chest(g, lambda g: (g.loft([ell(0, 0, .98, .37, .262), ell(0, 0, 1.2, .405, .285), ell(0, 0, 1.42, .4, .28), ell(0, 0, 1.55, .3, .21)], c), g.box(.12, .03, .46, INK, (0, -.3, 1.)), g.box(.36, .03, .1, INK, (0, -.3, 1.24))))
    with g.part('Hips'): g.face([(-.08, -.45, .5), (.08, -.45, .5), (.07, -.335, .94), (-.07, -.335, .94)], INK)
    with g.part('Head', (0, 0, NECK)): helm(g); [g.beam((s*.22, 0, 2.08), (s*.5, .06, 2.5), .06, TEAM, 5, .012) for s in (-1, 1)]
    cape(g, TEAM, 1.58, .22, .36, .3)

# ---------- horses ----------
def leg4(g, k, x, y, top, knee, foot, r, c, hoof, hoof_h=.12):
    with g.part(k, (x, y, top)): g.beam((x, y, top+.12), (x, y, knee), r*1.75, c, 6, r*1.02)
    with g.part(k+'2', (x, y, knee)): g.ico(r*1.12, c, (x, y, knee), sub=0, jit=.03); g.beam((x, y, knee), (x, y, foot+hoof_h*.6), r*1.0, c, 6, r*.72); g.cyl(r*1.18, r*.85, hoof_h, 7, hoof, (x, y, foot-.08))
    with g.part(k+'3', (x, y, foot)): pass
def horse(g, c, cloth=True, mane='#33261c', armor=None, sock=None):
    d = cmix(c, '#1a1010', .18)
    with g.part('Body', (0, .05, 1.35)): skin(g, [[(a*math.cos(2*PI*i/10), y, z+b*math.sin(2*PI*i/10)) for i in range(10)] for y, z, a, b in ((-.95, 1.5, .12, .16), (-.82, 1.45, .3, .39), (-.45, 1.38, .37, .45), (0, 1.34, .385, .43), (.45, 1.38, .385, .43), (.82, 1.45, .34, .4), (1.02, 1.47, .13, .18))], lambda i, j: d if 5 <= j <= 9 else c, ['Body']*7, True, True)
    with g.part('Neck', (0, -.72, 1.6)): pass
    with g.part('Muzzle', (0, -1.2, 2.42)): pass
    up = Vector((0, -.5, .82)).normalized(); fr = Vector((0, -.82, -.5)).normalized(); ring = lambda p, a, b: [tuple(Vector(p)+Vector((1, 0, 0))*a*math.cos(2*PI*i/8)+fr*b*math.sin(2*PI*i/8)) for i in range(8)]
    skin(g, [ring((0, -.6, 1.5), .29, .42), ring((0, -.86, 1.9), .2, .29), ring((0, -1.1, 2.3), .15, .22), ring((0, -1.17, 2.44), .13, .16)], c, ['Body', 'Neck', 'Neck', 'Neck'], cap1=True)
    with g.part('Neck'):
        for i in range(7): t = i/6; y, z = lerp(-.42, -1.08, t), lerp(1.86, 2.6, t); g.beam((0, y-.06, z-.12), (0, y+.2, z-.16), .11, mane, 4, .02)
    with g.part('Muzzle'):
        g.loft([[(a*math.cos(2*PI*i/8), y+b*math.sin(2*PI*i/8)*.45, z+b*math.sin(2*PI*i/8)*.9) for i in range(8)] for y, z, a, b in ((-1.08, 2.5, .1, .12), (-1.2, 2.47, .155, .2), (-1.42, 2.33, .13, .165), (-1.68, 2.13, .1, .12), (-1.8, 2.04, .095, .1), (-1.86, 2.0, .05, .05))], lambda i, j: cmix(c, '#1a1010', .3) if i > 2 else c, cap0=True, cap1=True); g.beam((0, -1.12, 2.66), (0, -1.42, 2.52), .07, mane, 4, .02)
        for s in (-1, 1): g.beam((s*.09, -1.13, 2.62), (s*.11, -1.13, 2.82), .05, c, 4, .008); g.ico(.036, INK, (s*.138, -1.36, 2.44), sub=0); g.beam((s*.13, -1.2, 2.32), (s*.11, -1.66, 2.1), .016, LEATHER, 4)
        g.loft([ell(0, -1.6, 2.2, .135, .13), ell(0, -1.62, 2.15, .13, .13)], TEAM)
        if armor:
            with g.mat(metal=.3): g.loft([[(-.13, -1.2, 2.66), (.13, -1.2, 2.66)], [(-.12, -1.5, 2.47), (.12, -1.5, 2.47)], [(-.07, -1.74, 2.24), (.07, -1.74, 2.24)]], armor, closed=False)
    with g.part('Tail', (0, 1., 1.58)): g.loft([ell(0, 1.02, 1.6, .06, .06, 6), ell(0, 1.2, 1.45, .1, .1, 6), ell(0, 1.28, 1.05, .11, .1, 6), ell(0, 1.24, .7, .03, .03, 6)], mane, cap0=True, cap1=True)
    for k, x, y, r in (('FL', .23, -.62, .1), ('FR', -.23, -.62, .1), ('BL', .24, .72, .112), ('BR', -.24, .72, .112)): leg4(g, k, x, y, 1.2, .64, .08, r, sock or c, '#2b211a')
    with g.part('Body'):
        if cloth: g.loft([[(-.45, y, .72), (-.47, y, 1.3), (-.36, y, 1.7), (0, y, 1.84), (.36, y, 1.7), (.47, y, 1.3), (.45, y, .72)] for y in (-.84, -.3, .3, .98)], lambda i, j: TEAM if (i+j) % 2 or cloth == 1 else '#f2c14a', closed=False); [g.beam((s*.45, -.84, .74), (s*.45, .98, .74), .035, '#f2c14a', 4) for s in (-1, 1)]
        if armor:
            with g.mat(metal=.3): g.loft([[(-.36, -.86, 1.7), (.36, -.86, 1.7)], [(-.4, -1.0, 1.4), (.4, -1., 1.4)], [(-.3, -.95, 1.02), (.3, -.95, 1.02)]], armor, closed=False)
        g.loft([ell(0, .1, 1.76, .3, .4), ell(0, .1, 1.86, .24, .34)], LEATHER, cap1=True); g.box(.46, .1, .22, LEATHER, (0, .44, 1.8)); g.box(.2, .1, .17, LEATHER, (0, -.24, 1.8))
def seat(g, hose, boot):
    """The legs of a rider lie along the sides of the horse."""
    with g.part('Seat', (0, .1, 1.94)):
        for s in (-1, 1): g.beam((s*.17, .08, 1.92), (s*.5, -.24, 1.6), .15, hose, 6, .12); g.beam((s*.5, -.24, 1.6), (s*.53, -.04, 1.06), .115, hose, 6, .09); g.loft([ell(s*.53, -.1, .9, .085, .19, 7), ell(s*.53, -.06, 1.06, .09, .11, 7)], boot, cap0=True, cap1=True); g.beam((s*.53, -.06, .89), (s*.4, .06, 1.7), .018, LEATHER, 3)
def mounted(g, fn):
    with g.at(0, .1, 1.1): fn(g)
def rider_g(g):
    horse(g, '#6b4630', 1); seat(g, STEEL, IRON)
    def f(g): limbs(g, STEEL, IRON, IRON, STEEL, STEEL, 1.1, legs=False); torso(g, STEEL, LEATHER, 1.05); on_chest(g, lambda g: (g.loft([ell(0, 0, .98, .33, .235), ell(0, 0, 1.2, .37, .262), ell(0, 0, 1.45, .395, .262), ell(0, 0, 1.57, .28, .2)], TEAM), g.box(.09, .03, .42, '#f2c14a', (0, -.285, 1.03)), g.box(.3, .03, .085, '#f2c14a', (0, -.285, 1.24)))); plumed(g); shield(g, kite); cape(g, TEAM, 1.55, .72, .3)
    mounted(g, f)
def rider_h(g):
    horse(g, '#d8cbb4', 0, '#8a7458'); seat(g, SKIN[1], LEATHER)
    with g.part('Body'): g.loft([[(-.4, y, 1.25), (-.38, y, 1.66), (0, y, 1.82), (.38, y, 1.66), (.4, y, 1.25)] for y in (-.35, .6)], TEAM, closed=False)
    def f(g): limbs(g, SKIN[1], LEATHER, SKIN[1], WHITE[0], LEATHER, legs=False); torso(g, BRONZE, LEATHER); head(g, SKIN[1], '#2f2119'); on_head(g, lambda g: (g.ico(.285, BRONZE, (0, .03, 1.97), (1, 1.02, .85), .015, 1), g.cyl(.4, .33, .045, 11, BRONZE, (0, 0, 1.93)), g.beam((0, .1, 2.2), (0, .32, 2.3), .06, TEAM, 5, .02))); cape(g, TEAM, 1.53, .75, .28)
    mounted(g, f)
def companion(g):
    horse(g, '#33291f', 1, '#1c1512', BRONZE); seat(g, SKIN[1], BRONZE)
    def f(g): limbs(g, SKIN[1], BRONZE, SKIN[1], WHITE[0], BRONZE, 1.08, legs=False); torso(g, GOLD, LEATHER, 1.08); head(g, SKIN[1], None, '#2f2119'); on_head(g, lambda g: corinth(g, c=GOLD, high=1.35)); cape(g, TEAM, 1.55, .3, .32); shield(g, lambda g: hoplon(g, TEAM, .42))
    mounted(g, f)

# ---------- creatures ----------
def minotaur(g):
    F, D, H = '#7a4a2e', '#5d3822', '#efe3c4'
    with g.part('Hips', (0, 0, 1.04)): g.loft([ell(0, 0, .86, .4, .31, 9), ell(0, 0, 1.05, .46, .35, 9), ell(0, 0, 1.3, .45, .34, 9)], F, cap0=True, cap1=True); g.lathe([(.56, .62), (.52, .72), (.47, 1.22)], 10, lambda i, j: GOLD if i == 0 else TEAM); g.lathe([(.485, 1.18), (.485, 1.32)], 10, GOLD); g.ico(.12, GOLD, (0, -.47, 1.25), (1, .5, 1), .02, 1)
    with g.part('Chest', (0, 0, 1.3)): g.loft([ell(0, 0, 1.26, .44, .33, 9), ell(0, -.02, 1.6, .58, .42, 9), ell(0, -.04, 1.95, .76, .47, 9), ell(0, 0, 2.25, .72, .46, 9), ell(0, -.03, 2.5, .36, .32, 9)], lambda i, j: F if i % 2 else cmix(F, D, .35), cap0=True, cap1=True); [g.ico(.3, cmix(F, '#c08a60', .3), (s*.27, -.32, 1.98), (1, .5, .72), .03, 1) for s in (-1, 1)]; g.ico(.5, '#3a2418', (0, .1, 2.45), (1.15, .85, .8), .16, 1); g.loft([[(-.62, -.32, 1.5), (-.46, -.42, 1.44)], [(.0, -.53, 1.95), (.14, -.53, 1.86)], [(.55, -.34, 2.36), (.68, -.24, 2.26)]], LEATHER, closed=False)
    for s, k in ((1, 'L'), (-1, 'R')):
        x = s*.84; y = s*.29
        with g.part('Arm'+k, (x, 0, 2.18)): g.ico(.29, F, (x*.96, 0, 2.18), (1, 1, 1), .04, 1); g.beam((x, 0, 2.18), (x, 0, 1.62), .235, F, 7, .18); g.lathe([(.215, 1.84), (.22, 1.92)], 8, GOLD, (x, 0, 0))
        with g.part('Fore'+k, (x, 0, 1.62)): g.ico(.18, F, (x, 0, 1.62), sub=0, jit=.03); g.beam((x, 0, 1.62), (x, 0, 1.14), .195, F, 7, .14); g.lathe([(.18, 1.18), (.2, 1.38)], 8, GOLD, (x, 0, 0))
        with g.part('Hand'+k, (x, 0, 1.06)): g.ico(.175, D, (x, 0, 1.06), (.95, 1.05, 1.1), .04, 1)
        with g.part('Thigh'+k, (y, 0, 1.02)): g.beam((y, 0, 1.08), (y, 0, .56), .26, D, 7, .18)
        with g.part('Shin'+k, (y, 0, .56)): g.ico(.175, D, (y, 0, .56), sub=0, jit=.04); g.beam((y, 0, .56), (y, 0, .13), .17, D, 7, .12); g.ico(.17, '#3a2418', (y, .02, .24), (1, 1.05, .8), .12, 1)
        with g.part('Foot'+k, (y, 0, .13)): g.loft([ell(y, -.05, 0, .16, .2, 7), ell(y, -.02, .18, .12, .13, 7)], '#2b211a', cap0=True, cap1=True)
    with g.part('Head', (0, -.12, 2.5)):
        g.ico(.36, D, (0, -.28, 2.76), (.92, 1.05, .95), .04, 1); g.loft([[(a*math.cos(2*PI*i/8), y, z+b*math.sin(2*PI*i/8)) for i in range(8)] for y, z, a, b in ((-.42, 2.74, .25, .24), (-.75, 2.62, .2, .19), (-.92, 2.56, .19, .165), (-.98, 2.55, .1, .09))], lambda i, j: '#9a6a48' if i else D, cap1=True); g.lathe([(.1, 0), (.1, .03)], 8, GOLD, (0, -1.0, 2.42))
        for s in (-1, 1): g.beam((s*.24, -.22, 2.98), (s*.68, -.24, 3.08), .115, H, 7, .095); g.beam((s*.68, -.24, 3.08), (s*.88, -.36, 3.3), .095, H, 7, .06); g.beam((s*.88, -.36, 3.3), (s*.86, -.46, 3.62), .06, H, 7, .01); g.face([(s*.3, -.18, 2.84), (s*.66, -.1, 2.8), (s*.34, -.1, 2.7)][::s], D); g.box(.02, .02, .02, INK, (s*.1, -1., 2.58)); 
        with g.mat(emit=.8): [g.ico(.045, '#ff7a3a', (s*.2, -.56, 2.84), sub=0) for s in (-1, 1)]
SPINE = [(0, 3.5, .14, .05), (.35, 2.85, .19, .13), (.5, 2.2, .24, .2), (.35, 1.6, .33, .3), (0, 1.0, .47, .44), (-.12, .35, .62, .58), (0, -.35, .84, .66), (0, -.85, 1.34, .52), (0, -1.12, 1.9, .4), (0, -1.38, 2.42, .33)]
def lindworm(g):
    c, d, b = '#4f8a4a', '#35693f', '#d8c98a'; names = ['S%d' % i for i in range(len(SPINE))]; R = []
    for n, (x, y, z, r) in zip(names, SPINE):
        with g.part(n, (x, y, z)): pass
    for i, (x, y, z, r) in enumerate(SPINE):
        p, q = Vector(SPINE[max(0, i-1)][:3]), Vector(SPINE[min(len(SPINE)-1, i+1)][:3]); t = (q-p).normalized(); u = t.cross(Vector((0, 0, 1))).normalized(); w = u.cross(t); R.append([tuple(Vector((x, y, z))+u*r*math.cos(2*PI*k/10)+w*r*.95*math.sin(2*PI*k/10)) for k in range(10)])
    skin(g, R, lambda i, j: (b if (i+j) % 2 else cmix(b, d, .15)) if j in (6, 7, 8) else (c, d)[(i+j) % 2], names, True, True)
    for i in range(1, len(SPINE)):
        x, y, z, r = SPINE[i]; h = .2+r*.62; p, q = Vector(SPINE[i-1][:3]), Vector(SPINE[min(len(SPINE)-1, i+1)][:3]); t = (q-p).normalized(); w = t.cross(Vector((0, 0, 1))).normalized().cross(t); o = Vector((x, y, z))+w*r*.86
        with g.part(names[i]): [g.face([tuple(o+t*.26), tuple(o-t*.26), tuple(o+w*h-t*.2)][::k], TEAM) for k in (1, -1)]
    with g.part('Head', (0, -1.42, 2.52)):
        g.ico(.34, c, (0, -1.62, 2.66), (.95, 1.15, .8), .04, 1); g.loft([[(a*math.cos(2*PI*i/8), y, z+b_*math.sin(2*PI*i/8)) for i in range(8)] for y, z, a, b_ in ((-1.75, 2.66, .27, .2), (-2.2, 2.58, .2, .14), (-2.55, 2.54, .16, .12), (-2.64, 2.53, .07, .06))], lambda i, j: c if j % 2 else d, cap1=True)
        for s in (-1, 1): g.beam((s*.18, -1.5, 2.88), (s*.34, -1.05, 3.22), .085, b, 5, .045); g.beam((s*.34, -1.05, 3.22), (s*.32, -.75, 3.5), .045, b, 5, .008); g.face([(s*.32, -1.42, 2.62), (s*.82, -1.1, 2.9), (s*.7, -1.05, 2.55), (s*.34, -1.2, 2.45)][::s], TEAM); [g.beam((s*.13, -2.1-.14*k, 2.5), (s*.13, -2.12-.14*k, 2.36), .028, '#fbf5e4', 4, .004) for k in range(4)]; g.ico(.03, INK, (s*.06, -2.6, 2.6), sub=0)
        with g.mat(emit=1.1): [g.ico(.06, '#ffd23f', (s*.24, -1.84, 2.78), sub=0) for s in (-1, 1)]
    with g.part('Jaw', (0, -1.6, 2.5)): g.loft([[(-.2, -1.62, 2.5), (0, -1.62, 2.38), (.2, -1.62, 2.5)], [(-.16, -2.15, 2.44), (0, -2.15, 2.33), (.16, -2.15, 2.44)], [(-.09, -2.5, 2.42), (0, -2.5, 2.35), (.09, -2.5, 2.42)]], b, cap0=True, cap1=True); [g.beam((s*.11, -2.2-.13*k, 2.43), (s*.11, -2.22-.13*k, 2.54), .025, '#fbf5e4', 4, .004) for s in (-1, 1) for k in range(3)]; g.loft([[(-.05, -1.7, 2.47), (.05, -1.7, 2.47)], [(-.04, -2.4, 2.46), (.04, -2.4, 2.46)]], '#c23b4c', closed=False)
    for s, k in ((1, 'FL'), (-1, 'FR')):
        x = s*.66
        with g.part(k, (x, -.45, 1.)): g.ico(.25, d, (x*.95, -.45, 1.), sub=1, jit=.04); g.beam((x, -.45, 1.), (x, -.45, .52), .2, d, 6, .13)
        with g.part(k+'2', (x, -.45, .52)): g.ico(.13, d, (x, -.45, .52), sub=0); g.beam((x, -.45, .52), (x, -.45, .1), .125, d, 6, .085); g.loft([ell(x, -.5, .0, .14, .2, 6), ell(x, -.47, .13, .09, .12, 6)], d, cap0=True, cap1=True); [g.beam((x+.09*q, -.62, .06), (x+.13*q, -.84, .015), .042, b, 4, .008) for q in (-1, 0, 1)]
        with g.part(k+'3', (x, -.45, .08)): pass

# ---------- animals ----------
def beast(g, c, belly, body, neck, muzzle, legs, r, top, knee, hoof, tail):
    """body: rings (y, z, half width, half height); neck: base and top (y, z, w, h); legs: (x, front y, back y)."""
    d = cmix(c, '#1a1010', .15); m = body[len(body)//2]
    with g.part('Body', (0, m[0], m[1])): skin(g, [[(a*math.cos(2*PI*i/9), y, z+b*math.sin(2*PI*i/9)) for i in range(9)] for y, z, a, b in body], lambda i, j: belly if 5 <= j <= 7 else c if (i+j) % 3 else d, ['Body']*len(body), True, True)
    (y0, z0, w0, h0), (y1, z1, w1, h1) = neck; t = Vector((0, y1-y0, z1-z0)).normalized(); f = Vector((1, 0, 0)).cross(t); ring = lambda y, z, a, b: [tuple(Vector((0, y, z))+Vector((1, 0, 0))*a*math.cos(2*PI*i/8)+f*b*math.sin(2*PI*i/8)) for i in range(8)]
    with g.part('Neck', (0, y0, z0)): pass
    with g.part('Muzzle', (0, y1, z1)): pass
    skin(g, [ring(y0, z0, w0, h0), ring(lerp(y0, y1, .5), lerp(z0, z1, .5), lerp(w0, w1, .6), lerp(h0, h1, .6)), ring(y1, z1, w1, h1)], c, ['Body', 'Neck', 'Neck'], cap1=True)
    with g.part('Muzzle'): g.loft([[(a*math.cos(2*PI*i/8), y, z+b*math.sin(2*PI*i/8)) for i in range(8)] for y, z, a, b in muzzle], lambda i, j: c if i < len(muzzle)-3 else cmix(c, belly, .5), cap0=True, cap1=True)
    x, fy, by = legs
    for k, xx, yy in (('FL', x, fy), ('FR', -x, fy), ('BL', x, by), ('BR', -x, by)): leg4(g, k, xx, yy, top, knee, .06, r*(1.12 if k[0] == 'B' else 1), d, hoof, .1)
    with g.part('Tail', (0, *tail[0][:2])): g.loft([ell(0, y, z, q, q, 6) for y, z, q in tail], c, cap0=True, cap1=True)
def deer(g):
    c = '#a8703c'; beast(g, c, '#e0c49a', ((-.66, 1.3, .1, .14), (-.52, 1.27, .24, .29), (-.1, 1.24, .28, .29), (.35, 1.26, .28, .28), (.66, 1.32, .23, .25), (.84, 1.36, .08, .12)), ((-.5, 1.34, .17, .22), (-.92, 2.0, .1, .13)), ((-.84, 2.12, .08, .1), (-.95, 2.1, .125, .14), (-1.12, 2.05, .1, .11), (-1.32, 1.97, .07, .075), (-1.4, 1.95, .055, .05)), (.17, -.42, .6), .062, 1.12, .6, '#2b211a', ((.8, 1.42, .05), (.92, 1.4, .07), (.98, 1.26, .02)))
    with g.part('Muzzle'):
        g.ico(.045, INK, (0, -1.42, 1.97), sub=0)
        for s in (-1, 1):
            g.face([(s*.09, -.93, 2.2), (s*.36, -.86, 2.32), (s*.13, -.86, 2.1)][::s], c); g.ico(.027, INK, (s*.115, -1.06, 2.12), sub=0); P = [(s*.06, -.93, 2.2), (s*.2, -.84, 2.48), (s*.36, -.86, 2.72), (s*.34, -.98, 2.95)]; [g.beam(a, b, .032-.007*i, '#d8c6a2', 5, .025-.007*i) for i, (a, b) in enumerate(zip(P, P[1:]))]; g.beam(P[1], (s*.18, -1.08, 2.62), .024, '#d8c6a2', 4, .006); g.beam(P[2], (s*.52, -.88, 2.86), .02, '#d8c6a2', 4, .005)
    with g.part('Body'): g.ico(.15, '#f1e6d2', (0, .8, 1.3), (1, .5, 1.2), sub=0); [g.ico(.035, '#e8d0a8', (s*(.2+.05*(i % 2)), -.2+.2*i, 1.42+.04*(i % 2)), (.5, 1, 1), sub=0) for s in (-1, 1) for i in range(4)]
def boar(g):
    c = '#5d4636'; beast(g, c, '#463428', ((-.72, .95, .2, .24), (-.5, .98, .36, .42), (0, .94, .4, .4), (.45, .92, .36, .37), (.75, .92, .24, .27), (.86, .92, .08, .1)), ((-.6, .98, .27, .33), (-.86, .92, .21, .25)), ((-.8, .94, .14, .17), (-.92, .9, .22, .24), (-1.12, .82, .155, .165), (-1.36, .73, .105, .11), (-1.42, .72, .1, .105)), (.2, -.42, .5), .078, .72, .38, '#2b211a', ((.82, 1.08, .035), (.98, 1.1, .03), (1.06, .98, .02)))
    with g.part('Muzzle'): g.cyl(.09, .09, .02, 8, '#c08a76', (0, 0, 0)) if False else g.box(.19, .03, .17, '#c08a76', (0, -1.44, .635)); [(g.beam((s*.1, -1.22, .7), (s*.19, -1.36, .9), .036, '#f1e6d2', 5, .006), g.face([(s*.1, -.86, 1.08), (s*.28, -.82, 1.3), (s*.24, -.76, 1.05)][::s], '#463428'), g.ico(.024, INK, (s*.17, -1.04, .97), sub=0)) for s in (-1, 1)]
    with g.part('Body'): [g.face([(0, -.62+.17*i, 1.32-.02*abs(i-2)), (0, -.42+.17*i, 1.33-.02*abs(i-2)), (0, -.42+.17*i, 1.56-.025*abs(i-2))][::k], INK) for i in range(8) for k in (1, -1)]
def wolf(g):
    c = '#7d8187'; beast(g, c, '#b4b2ac', ((-.6, 1.08, .12, .16), (-.45, 1.07, .25, .3), (-.05, 1.05, .25, .27), (.35, 1.07, .21, .22), (.62, 1.1, .17, .19), (.74, 1.1, .06, .08)), ((-.46, 1.14, .2, .26), (-.8, 1.44, .15, .18)), ((-.72, 1.5, .1, .12), (-.84, 1.5, .165, .165), (-1., 1.46, .13, .13), (-1.2, 1.39, .075, .08), (-1.32, 1.36, .06, .06)), (.15, -.4, .52), .058, .95, .5, '#3a3d44', ((.7, 1.18, .05), (.95, 1.06, .1), (1.2, .84, .11), (1.38, .66, .02)))
    with g.part('Muzzle'): g.ico(.035, INK, (0, -1.34, 1.38), sub=0); [(g.face([(s*.04, -.86, 1.62), (s*.17, -.84, 1.58), (s*.12, -.83, 1.86)][::k], '#5a5e66'), g.ico(.024, '#ffcf3f', (s*.09, -1.02, 1.53), sub=0)) for s in (-1, 1) for k in (1, -1)]
    with g.part('Body'): g.ico(.29, '#5a5e66', (0, -.36, 1.22), (.85, 1.1, .75), .14, 1)

U = dict(GermanVillager=villager_g, GreekVillager=villager_h, GermanHunter=hunter_g, GreekHunter=hunter_h, GermanMonk=monk_g, GreekMonk=monk_h, GermanSpearman=spear_g, GreekSpearman=spear_h, GermanArcher=archer_g, GreekArcher=archer_h, GermanRider=rider_g, GreekRider=rider_h, GermanChampion=knight_g, GreekChampion=companion, GermanBeast=lindworm, GreekBeast=minotaur, Deer=deer, Boar=boar, Wolf=wolf)
HELD = dict(GermanSpearman='Spear', GreekSpearman='Dory', GermanRider='Lance', GreekRider='Spear', GreekChampion='Xyston', GermanChampion='Greatsword', GermanArcher='Crossbow', GreekArcher='Bow', GreekHunter='Bow', GermanHunter='Bow', GermanMonk='Crozier', GreekMonk='Thyrsos', GreekBeast='Labrys')
def bend(g, names, pivot, rx=0, ry=0, move=None):
    """Turns some bones for a still picture."""
    ids = {list(g.bones).index(n) for n in names if n in g.bones}; M = Matrix.Translation(pivot) @ Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ Matrix.Translation(-Vector(pivot)) if move is None else Matrix.Translation(move)
    for f, b in zip(g.f, g.b):
        for v, k in zip(f, b):
            if k in ids: g.v[v] = (M @ Vector(g.v[v]))[:]
    return M
def portrait(g, k, weapons):
    """Someone who stands at ease with the weapon in hand."""
    U[k](g); B = {n: Vector(p) for n, p in g.bones.items()}
    if 'HandR' not in B: return
    low = k in ('GermanArcher',); bend(g, ('ArmR', 'ForeR', 'HandR'), B['ArmR'], rx=.12); M = Matrix.Translation(B['ArmR']) @ Matrix.Rotation(.12, 4, 'X') @ Matrix.Translation(-B['ArmR']); e = M @ B['ForeR']; bend(g, ('ForeR', 'HandR'), e, rx=-1.35); h = Matrix.Translation(e) @ Matrix.Rotation(-1.35, 4, 'X') @ Matrix.Translation(-e) @ M @ B['HandR']
    bend(g, ('ForeL', 'HandL'), B['ForeL'], rx=-.9); hl = Matrix.Translation(B['ForeL']) @ Matrix.Rotation(-.9, 4, 'X') @ Matrix.Translation(-B['ForeL']) @ B['HandL']
    if 'Shield' in B: bend(g, ('Shield',), None, move=hl+Vector((.04, -.12, .06))-B['Shield'])
    if k in HELD:
        with g.at(*h):
            weapons[HELD[k]](g)
            if HELD[k] == 'Bow': g.beam((0, .28, -.8), (0, .28, .8), .008, '#f0ead8', 3)
