"""Siege weapons with moving parts, and the weapons that stand on towers. The front looks towards -Y, the ground is z=0.
Bones: Wheel0..5 roll, Beam swings to and fro, Arm throws, Weight hangs at the arm, BowL and BowR bend, Load is what is thrown, Bridge falls down, Turn follows the target."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from fortress import *
from figures import STEEL, IRON
HIDE = ('#a07850', '#8d6843', '#b38a5e', '#7b5a3a'); OAK = ('#8a6238', '#7a5530', '#99703f'); OLIV = ('#b98d5c', '#a97d4c', '#c79c6a'); ROPE = '#dcc79c'; STONEB = '#a7a5a8'

def engine(f):
    def h(g): g.part('Hull').__enter__(); f(g)
    return h
def roll(g, spots, r, kind=solid, **k):
    for i, (x, y) in enumerate(spots):
        with g.at(x, y, r), g.part('Wheel%d' % i): kind(g, r, **k)
def axle(g, y, r, w, c): g.beam((-w, y, r), (w, y, r), .13, c, 7)
def lashing(g, p, q, r): g.beam(p, q, r, ROPE, 7)
def ramhead(g, y, z, c, s=1.):
    """A ram's head with curled horns at the end of a beam."""
    with g.at(0, y, z, sc=s):
        g.beam((0, .5, 0), (0, -.35, 0), .44, c[0], 8, .42); g.beam((0, -.3, .03), (0, -.95, -.14), .42, c[1], 7, .24); g.box(.36, .3, .26, c[2], (0, -1., -.3), .8)
        for sx in (-1, 1): P = [(.26, -.25, .3), (.55, .05, .42), (.72, .22, .1), (.66, .02, -.22), (.56, -.26, -.2), (.55, -.32, 0)]; [g.beam((sx*a[0], a[1], a[2]), (sx*b[0], b[1], b[2]), .17-.022*i, c[2], 6, .15-.022*i) for i, (a, b) in enumerate(zip(P, P[1:]))]; g.ico(.07, SLIT, (sx*.3, -.55, .1), sub=0)
def bolt(g, y, z, L=2.4, c=OLIV[2]):
    g.beam((0, y+L/2, z), (0, y-L/2, z), .06, c, 5); g.beam((0, y-L/2+.05, z), (0, y-L/2-.45, z), .13, STEEL, 4, .01); [g.face([(0, y+L/2, z), (.22*math.cos(a), y+L/2+.08, z+.22*math.sin(a)), (.2*math.cos(a), y+L/2-.45, z+.2*math.sin(a)), (0, y+L/2-.5, z)], TEAM) for a in (.5, 2.6, 4.7)]

# ---------- rams ----------
def g_ram(g):
    roll(g, [(s*1.45, y) for y in (-2., 2.) for s in (-1, 1)], .8); [axle(g, y, .8, 1.5, OAK[1]) for y in (-2., 2.)]; [g.beam((s*1.05, -3., 1.), (s*1.05, 3., 1.), .19, OAK[0], 4) for s in (-1, 1)]; [g.beam((-1.2, y, 1.05), (1.2, y, 1.05), .15, OAK[2], 4) for y in (-2.9, 0, 2.9)]
    for y in (-2.7, 0, 2.7): [g.beam((s*1.1, y, 1.), (s*.05, y, 4.05), .15, OAK[1], 5) for s in (-1, 1)]; g.beam((-.7, y, 2.4), (.7, y, 2.4), .1, OAK[2], 4)
    g.beam((0, -3.2, 4.02), (0, 3.2, 4.02), .17, OAK[0], 6)
    for s in (-1, 1):
        f = lambda u, v: (s*(.08+v*1.95), lerp(-3.4, 3.4, u), 4.3-v*2.75)
        for i in range(6): # planks with wet hides over them against fire
            for k in range(2): u, w, a, b = i/6, (i+1)/6-.008, k*.5, k*.5+.53; q = [f(u, a), f(w, a), f(w, b), f(u, b)]; g.face(q if s > 0 else q[::-1], g.r.choice(OAK if (i+k) % 3 else HIDE)); q = [(x, y, z-.12) for x, y, z in q]; g.face(q[::-1] if s > 0 else q, '#4a3426')
        for i in range(4): u = .1+.22*i; q = [f(u, -.01), f(u+.17, -.01), f(u+.19, .56+.08*(i % 2)), (f(u+.09, .66)), f(u-.01, .55)]; q = [(x+s*.06, y, z+.05) for x, y, z in q]; g.face(q if s > 0 else q[::-1], (TEAM, HIDE[0], TEAM, HIDE[2])[i])
        [g.beam(f(u, .02), f(u, 1.01), .07, IRONC, 4) for u in (.01, .34, .66, .99)]; g.beam(f(0, 1.), f(1, 1.), .09, IRONC, 4)
        [g.lathe([(.09, 0), (.01, .42)], 4, STEEL, (0, y, 4.3)) for y in (-3., -1.5, 0, 1.5, 3.)] if s > 0 else None
    shield(g, 0, -3.42, 3.1, .5); [g.beam((s*.9, 3., 1.1), (s*.9, 4.2, 1.35), .09, OAK[2], 6) for s in (-1, 1)]; g.beam((-1., 4.1, 1.33), (1., 4.1, 1.33), .08, OAK[1], 6)
    with g.part('Beam', (0, 0, 3.9)): g.beam((0, 3.1, 1.75), (0, -3.6, 1.75), .36, LOG[0], 9, .33); [_band(g, y, 1.75, .39) for y in (2.4, .8, -1., -2.7)]; ramhead(g, -3.7, 1.75, (IRONC, '#5b6168', IRON), 1.05); [g.beam((s*.3, y, 1.9), (0, y, 3.9), .045, ROPE, 4) for y in (-1.9, 1.9) for s in (-1, 1)]
def _band(g, y, z, r, c=IRONC, w=.22):
    with g.at(0, y, z, rx=PI/2): g.lathe([(r, -w/2), (r, w/2)], 9, c)
def h_ram(g):
    roll(g, [(s*1.5, y) for y in (-2.1, 0, 2.1) for s in (-1, 1)], .7, spoked, c='#a97d4c', rim='#7a5530', iron=BRONZ[1]); [axle(g, y, .7, 1.6, OLIV[1]) for y in (-2.1, 0, 2.1)]; [g.beam((s*1.1, -3., .95), (s*1.1, 3.1, .95), .17, OLIV[0], 4) for s in (-1, 1)]
    A = [PI*i/8 for i in range(9)]; Y = [-3.5, -2.3, -1., .3, 1.6, 2.9, 3.6]; k = lambda y: 1-.13*max(0, (abs(y)-1.8)/1.8)**2; P = lambda a, y, o=0: ((2.05+o)*math.cos(a)*k(y), y, 1.25+(2.75+o)*math.sin(a)*k(y)) # the shell of a tortoise
    for i in range(8):
        for j in range(6):
            c = BRONZ[(i+j) % 3] if (i+j) % 2 else HIDE[(i*2+j) % 4]; c = TEAM if i in (1, 6) and j % 2 else c
            with g.mat(metal=.3 if c in BRONZ else 0): g.face([P(A[i], Y[j], .05*((i+j) % 2)), P(A[i], Y[j+1]-.05, .05*((i+j) % 2)), P(A[i+1], Y[j+1]-.05, .05*((i+j) % 2)), P(A[i+1], Y[j], .05*((i+j) % 2))][::-1], c)
            g.face([P(A[i], Y[j], -.12), P(A[i], Y[j+1], -.12), P(A[i+1], Y[j+1], -.12), P(A[i+1], Y[j], -.12)], '#4a3426')
    with g.mat(metal=.3): [[g.beam(P(A[i], y, .06), P(A[i+1], y, .06), .1, BRONZ[0], 5) for i in range(8)] for y in (-3.5, 3.6)]; [g.beam((s*2.05*k(a), a, 1.25), (s*2.05*k(b), b, 1.25), .1, BRONZ[0], 5) for s in (-1, 1) for a, b in zip(Y, Y[1:])]
    [g.beam((s*1.1, y, 1.), (s*1.75, y, 1.4), .12, OLIV[1], 5) for s in (-1, 1) for y in (-2.6, 0, 2.6)]; g.beam((0, -3., 3.75), (0, 3., 3.75), .13, OLIV[0], 6); round_shield(g, 0, -3.5, 3.3, .55); [g.beam((s*.9, 3., 1.1), (s*.9, 4.3, 1.35), .09, OLIV[2], 6) for s in (-1, 1)]; g.beam((-1., 4.2, 1.33), (1., 4.2, 1.33), .08, OLIV[1], 6)
    with g.part('Beam', (0, 0, 3.7)):
        g.beam((0, 3.1, 1.75), (0, -3.7, 1.75), .34, OLIV[0], 9, .31); [_band(g, y, 1.75, .38, BRONZ[1]) for y in (2.4, .8, -1., -2.7)]
        with g.mat(metal=.4): ramhead(g, -3.8, 1.75, BRONZ, 1.08)
        [g.beam((s*.3, y, 1.9), (0, y, 3.7), .045, ROPE, 4) for y in (-1.9, 1.9) for s in (-1, 1)]

# ---------- bolt throwers ----------
def bow_arms(g, y, z, x, L, c, band, metal=0.):
    """Two arms in bundles of twisted rope. At rest they point out and a little back."""
    for s, n in ((-1, 'BowL'), (1, 'BowR')):
        g.cyl(.24, .24, 1.1, 8, ROPE, (s*x, y, z-.55))
        with g.mat(metal=metal): [g.cyl(.31, .31, .16, 8, band, (s*x, y, z+q)) for q in (-.68, .54)]
        with g.part(n, (s*x, y, z)): g.beam((s*x, y, z), (s*(x+L), y+.3, z), .13, c, 6, .07); g.ico(.1, band, (s*(x+L), y+.3, z), sub=0)
def carriage(g, c, r, band, y0=1.1, wood=None):
    roll(g, [(-1.15, 0), (1.15, 0)], r, spoked, c=c[2], rim=c[1], iron=band, w=.2); axle(g, 0, r, 1.2, c[1]); [g.beam((s*.5, -.9, r+.05), (s*.42, 3.1, .35), .13, c[0], 4) for s in (-1, 1)]; g.beam((-.6, 2.7, .42), (.6, 2.7, .42), .09, c[1], 5); [g.beam((s*.5, -.8, r+.05), (s*.45, -1., .05), .1, c[1], 5) for s in (-1, 1)]
def g_ballista(g):
    carriage(g, OAK, .78, IRONC); z = 2.15; [g.beam((s*.5, y, .85), (s*.22, y*.6, z-.25), .12, OAK[1], 5) for s in (-1, 1) for y in (-.8, 1.)]; g.box(.5, 3.9, .22, OAK[0], (0, .55, z-.3)); g.box(.16, 3.7, .12, IRONC, (0, .55, z-.08)); [g.box(2.3, .34, .24, OAK[1], (0, -1.15, z+q)) for q in (-.82, .62)]; [g.box(.2, .36, 1.3, OAK[2], (s*.5, -1.15, z-.65)) for s in (-1, 1)]; [g.box(.22, .36, 1.3, OAK[2], (s*1.12, -1.15, z-.65)) for s in (-1, 1)]
    bow_arms(g, -1.15, z, .81, 1.35, OAK[0], IRONC); g.beam((-.5, 2.3, z-.2), (.5, 2.3, z-.2), .13, OAK[1], 7); [g.beam((s*.5, 2.3, z-.2), (s*.5, 2.3+.5*math.cos(a), z-.2+.5*math.sin(a)), .05, OAK[2], 4) for s in (-1, 1) for a in (.4, 1.97, 3.54, 5.1)]
    with g.part('Load', (0, .4, z+.1)): bolt(g, -.1, z+.13)
    for s in (-1, 1): g.face([(s*1.25, -1.36, z+.62), (s*.35, -1.36, z+.62), (s*.35, -1.36, z-.5), (s*.8, -1.36, z-.95), (s*1.25, -1.36, z-.5)][::s], TEAM); g.box(.1, .06, .8, '#f4ead2', (s*.8, -1.38, z-.45)); g.box(.6, .06, .1, '#f4ead2', (s*.8, -1.38, z+.08))
    [bolt_rest(g, s) for s in (-1, 1)]
def bolt_rest(g, s): [g.beam((s*(.75+.1*i), .5, 1.02+.1*(i % 2)), (s*(.72+.1*i), 2.5, .72+.1*(i % 2)), .04, OLIV[2], 4) for i in range(3)]
def h_ballista(g):
    carriage(g, OLIV, .72, BRONZ[1]); z = 2.2; g.cyl(.26, .2, 1.2, 8, OLIV[1], (0, 0, .85)); [g.beam((.7*math.cos(a), .7*math.sin(a), .8), (0, 0, z-.4), .09, OLIV[0], 5) for a in (.5, 2.6, 4.7)]; g.box(.42, 4.1, .2, OLIV[0], (0, .6, z-.3)); g.box(.14, 3.9, .12, BRONZ[1], (0, .6, z-.1))
    with g.mat(metal=.35): [g.box(.95, .16, 1.42, BRONZ[i % 2], (s*.82, -1.32, z-.7), .96) for i, s in enumerate((-1, 1))]; [g.ico(.2, BRONZ[2], (s*.82, -1.42, z), (1, .5, 1), .02, 1) for s in (-1, 1)]; [g.box(2.6, .4, .16, BRONZ[1], (0, -1.15, z+q)) for q in (-.78, .66)]
    [g.box(.16, .34, 1.4, OLIV[2], (s*x, -1.12, z-.7)) for s in (-1, 1) for x in (.42, 1.24)]; bow_arms(g, -1.15, z, .82, 1.4, OLIV[1], BRONZ[0], .3); g.box(.12, .1, .42, TEAM, (0, -1.4, z+.84)); g.face([(-.45, -1.3, z+1.9), (.45, -1.3, z+1.9), (.45, -1.3, z+1.1), (0, -1.3, z+.85), (-.45, -1.3, z+1.1)][::-1], TEAM); g.face([(-.45, -1.27, z+1.9), (.45, -1.27, z+1.9), (.45, -1.27, z+1.1), (0, -1.27, z+.85), (-.45, -1.27, z+1.1)], TEAM); g.beam((0, -1.25, z+.7), (0, -1.25, z+2.05), .045, GOLD, 5); g.beam((-.52, -1.28, z+1.9), (.52, -1.28, z+1.9), .04, GOLD, 5)
    g.beam((-.45, 2.45, z-.2), (.45, 2.45, z-.2), .12, OLIV[1], 7); [g.beam((s*.45, 2.45, z-.2), (s*.45, 2.45+.45*math.cos(a), z-.2+.45*math.sin(a)), .045, OLIV[2], 4) for s in (-1, 1) for a in (.4, 1.97, 3.54, 5.1)]
    with g.part('Load', (0, .4, z+.1)): bolt(g, -.1, z+.11)
    [bolt_rest(g, s) for s in (-1, 1)]

# ---------- stone throwers ----------
def g_catapult(g):
    """The Blide: a heavy box pulls the short arm down, and the long one throws. At rest the arm lies level along y."""
    roll(g, [(s*1.9, y) for y in (-2.1, 2.1) for s in (-1, 1)], .8); [axle(g, y, .8, 1.95, OAK[1]) for y in (-2.1, 2.1)]; [g.beam((s*1.35, -3.5, .95), (s*1.35, 3.7, .95), .24, OAK[0], 4) for s in (-1, 1)]; [g.beam((-1.6, y, 1.), (1.6, y, 1.), .2, OAK[2], 4) for y in (-3.3, -1., 1.2, 3.5)]; H = 5.9
    for s in (-1, 1): g.beam((s*1.35, -2.7, 1.), (s*1.2, 0, H), .22, OAK[1], 5, .17); g.beam((s*1.35, 2.7, 1.), (s*1.2, 0, H), .22, OAK[1], 5, .17); g.beam((s*1.35, 0, 1.), (s*1.2, 0, H-.1), .15, OAK[2], 5); g.beam((s*1.31, -1.5, 3.1), (s*1.31, 1.5, 3.1), .13, OAK[0], 5); [g.beam((s*1.28, q*.75, 4.5), (s*1.35, q*.1, 2.9), .07, OAK[2], 4) for q in (-1, 1)]; g.box(.5, .75, .5, IRONC, (s*1.2, 0, H-.25)); g.beam((s*1.38, .3, H+.2), (s*1.38, .3, H+2.3), .06, TIM, 5); flag(g, s*1.38, H+1.6, 1.7, .75, TEAM, '#f2a63b', .3)
    g.beam((-1.45, 0, H), (1.45, 0, H), .16, IRONC, 8); shield(g, -1.5, -.6, 3.15, .5, -PI/2); shield(g, 1.5, -.6, 3.15, .5, PI/2); g.beam((-1.2, 2.9, 1.5), (1.2, 2.9, 1.5), .2, OAK[1], 8); [g.beam((s*1.3, 2.9, 1.5), (s*1.3, 2.9+.75*math.cos(a), 1.5+.75*math.sin(a)), .06, OAK[2], 4) for s in (-1, 1) for a in (.4, 1.97, 3.54, 5.1)]; [g.ico(.42, STONEB, (s*.75, -2.4+.2*s, 1.45), sub=1, shade='#77757c') for s in (-1, 1)]
    with g.part('Arm', (0, 0, H)):
        g.beam((0, -1.9, H), (0, 6.4, H), .27, LOG[0], 7, .13); [_band(g, y, H, lerp(.27, .13, (y+1.9)/8.3)+.05) for y in (-1.5, -.5, .6, 1.8, 3.1, 4.6)]; [g.beam((s*.14, 0, H+.2), (s*.1, 3.4, H+.16), .06, OAK[2], 4) for s in (-1, 1)]; g.beam((0, 6.35, H), (0, 6.75, H+.12), .05, IRONC, 4)
    with g.part('Weight', (0, -1.75, H)):
        [g.beam((s*.42, -1.75, H), (s*.62, -1.75, H-1.3), .09, IRONC, 5) for s in (-1, 1)]; g.beam((-.5, -1.75, H), (.5, -1.75, H), .1, IRONC, 6); g.box(1.75, 1.7, 1.5, OAK[1], (0, -1.75, H-2.8), 1.06); [g.box(1.95, 1.9, .16, IRONC, (0, -1.75, H-2.8+q)) for q in (.1, 1.22)]; [g.ico(.42, STONEB, (x, -1.75+y, H-1.25), sub=1, shade='#77757c') for x, y in ((-.42, .3), (.4, .35), (0, -.35))]; g.box(1.3, .06, .85, TEAM, (0, -2.7, H-2.45)); g.box(.12, .06, .65, '#f4ead2', (0, -2.74, H-2.35)); g.box(.5, .06, .12, '#f4ead2', (0, -2.74, H-1.98))
    with g.part('Load', (0, 6.55, H)): [g.beam((0, 6.55, H), (s*.24, 4.9, H-.5), .035, ROPE, 4) for s in (-1, 1)]; g.ico(.3, HIDE[3], (0, 4.65, H-.66), (1.3, 1.5, .55), .05, 1)
    with g.part('Stone', (0, 4.65, H-.45)): g.ico(.5, STONEB, (0, 4.65, H-.4), (1, 1, 1), .14, 1, '#77757c')
def h_catapult(g):
    """The Lithobolos: two arms in thick bundles of sinew drive a stone along a groove."""
    roll(g, [(s*1.75, y) for y in (-1.5, 1.9) for s in (-1, 1)], .8, spoked, c=OLIV[2], rim=OLIV[1], iron=BRONZ[1], w=.26); [axle(g, y, .8, 1.8, OLIV[1]) for y in (-1.5, 1.9)]; [g.beam((s*1.2, -2.5, 1.), (s*1.2, 3., 1.), .2, OLIV[0], 4) for s in (-1, 1)]; [g.beam((-1.4, y, 1.), (1.4, y, 1.), .17, OLIV[2], 4) for y in (-2.3, .2, 2.8)]
    for s in (-1, 1): g.beam((s*1.2, -1.9, 1.), (s*.5, -1.3, 2.9), .16, OLIV[1], 5); g.beam((s*1.2, .6, 1.), (s*.45, -.6, 2.75), .15, OLIV[1], 5); g.beam((s*1.2, 2.6, 1.), (s*.35, 2.5, 1.9), .14, OLIV[1], 5)
    with g.at(0, -1., 3.05, rx=-.2):
        g.box(.8, 6.2, .26, OLIV[0], (0, 1.1, -.32)); [g.box(.12, 6.2, .22, OLIV[2], (s*.34, 1.1, -.08)) for s in (-1, 1)]; [g.box(.95, .2, .36, BRONZ[1], (0, y, -.36)) for y in (-1.9, 0, 1.9, 4.)]
        for q in (-1.05, .85): g.box(3.9, .7, .3, OLIV[1], (0, -.7, q)); g.box(4., .8, .1, BRONZ[1], (0, -.7, q+.1))
        for s in (-1, 1): [g.box(.22, .7, 1.7, OLIV[2], (s*x, -.7, -.8)) for x in (.62, 1.85)]; g.cyl(.4, .4, 1.8, 10, ROPE, (s*1.23, -.7, -.85)); round_shield(g, s*1.23, -1.12, .02, .52)
        with g.mat(metal=.35): [g.cyl(.48, .48, .2, 10, BRONZ[0], (s*1.23, -.7, q)) for s in (-1, 1) for q in (-1.26, 1.16)]
        for s, n in ((-1, 'BowL'), (1, 'BowR')):
            with g.part(n, (s*1.23, -.7, .05)): g.beam((s*1.23, -.7, .05), (s*3.15, -.2, .05), .17, OLIV[1], 6, .1); g.ico(.14, BRONZ[0], (s*3.15, -.2, .05), sub=0)
        with g.part('Stone', (0, .6, .32)): g.ico(.42, '#d9d3c6', (0, .6, .32), (1, 1, 1), .12, 1, '#a8a092')
        g.beam((-.75, 3.9, -.2), (.75, 3.9, -.2), .16, OLIV[1], 8); [g.beam((s*.75, 3.9, -.2), (s*.75, 3.9+.6*math.cos(a), -.2+.6*math.sin(a)), .055, OLIV[2], 4) for s in (-1, 1) for a in (.4, 1.97, 3.54, 5.1)]
        g.beam((0, -.7, 1.1), (0, -.7, 2.4), .06, GOLD, 5); g.beam((-.7, -.72, 2.25), (.7, -.72, 2.25), .05, GOLD, 5); [g.face([(-.6, -.72-o, 2.25), (.6, -.72-o, 2.25), (.6, -.72-o, 1.4), (0, -.72-o, 1.15), (-.6, -.72-o, 1.4)][::k], TEAM) for o, k in ((.03, -1), (-.03, 1))]
    [g.ico(.36, '#d9d3c6', (x, y, 1.42), sub=1, shade='#a8a092') for x, y in ((-.8, 1.6), (.8, 1.5), (.75, 2.2))]

# ---------- siege towers ----------
def g_siegetower(g):
    w, d = 4.2, 4.6; roll(g, [(s*2.15, y) for y in (-1.6, 1.6) for s in (-1, 1)], .85); [axle(g, y, .85, 2.2, OAK[1]) for y in (-1.6, 1.6)]; g.box(w+.3, d+.3, .4, OAK[0], (0, 0, 1.1)); L = [1.5, 3.9, 6.4, 8.9]; K = lambda z: 1-.022*(z-1.5)
    for sx in (-1, 1):
        for sy in (-1, 1): g.beam((sx*w/2, sy*d/2, 1.2), (sx*w/2*K(10.6), sy*d/2*K(10.6), 10.6), .2, OAK[1], 4)
    for k, (a, b) in enumerate(zip(L, L[1:])):
        for q, W, D in ((0, w, d), (PI, w, d), (PI/2, d, w), (-PI/2, d, w)):
            with g.at(rz=q):
                n = 4; back = q == PI
                for i in range(n):
                    if back and i in (1, 2) and k == 0 or q == 0 and k == 2 and i in (1, 2): continue
                    x0, x1 = -W/2+W*i/n, -W/2+W*(i+1)/n; c = g.r.choice(HIDE if (k+i) % 2 else OAK); g.face([(x0*K(a), -D/2*K(a)-.05, a), (x1*K(a), -D/2*K(a)-.05, a), (x1*K(b), -D/2*K(b)-.05, b), (x0*K(b), -D/2*K(b)-.05, b)], c)
                g.beam((-W/2*K(b), -D/2*K(b)-.05, b), (W/2*K(b), -D/2*K(b)-.05, b), .14, OAK[1], 4)
                if q % PI: slit(g, 0, -D/2*K(a)-.05, a+.8, 0, .9, OAK[0]); g.beam((-W*.42*K(a), -D/2*K(a)-.12, a+.2), (W*.42*K(b), -D/2*K(b)-.12, b-.2), .07, OAK[2], 4)
        floor4(g, w*K(b)-.2, b+.05, LOG, d*K(b)-.2, 5)
    for q, W, D in ((0, w, d), (PI, w, d), (PI/2, d, w), (-PI/2, d, w)):
        with g.at(rz=q): [g.box(W/4*.62, .16, 1.15, OAK[i % 3], ((i-1.5)*W/4*K(9), -D/2*K(9), 8.95)) for i in range(4)]; g.box(W*K(9), .14, .5, OAK[1], (0, -D/2*K(9), 8.95))
    g.box(w*.8, .2, .3, OAK[1], (0, -d/2*K(6.4), 6.4)); [hang(g, 0, y, 5.9, 1.9, 3.4, q, 'cross') for y, q in ((-d/2-.02, 0),)]; [hang(g, s*(w/2-.02), 0, 8.3, 1.5, 2.4, s*PI/2, 'cross') for s in (-1, 1)]; g.beam((0, 1.6, 9.), (0, 1.6, 13.2), .09, TIM); flag(g, 0, 12.4, 3., 1.2, TEAM, '#f2a63b', 1.6); [g.beam((-.35+.7*i, 2.35, 1.3), (-.35+.7*i, 1.4, 6.3), .07, OAK[2], 4) for i in (0, 1)]; [g.beam((-.35, 2.35-.95*t, 1.3+5*t), (.35, 2.35-.95*t, 1.3+5*t), .05, OAK[2], 4) for t in [i/9 for i in range(10)]]
    with g.part('Bridge', (0, -d/2*K(6.5)-.15, 6.5)): y = -d/2*K(6.5)-.15; [g.box(.44, .14, 3.1, LOG[i % 4], ((i-2)*.46, y, 6.5)) for i in range(5)]; [g.box(2.3, .22, .2, IRONC, (0, y, 6.5+q)) for q in (.4, 2.5)]; [g.lathe([(.1, 0), (.01, .4)], 4, IRONC, ((i-2)*.46, y, 9.6)) for i in range(5)]
def h_siegetower(g):
    w, d = 4.6, 4.8; roll(g, [(s*2.3, y) for y in (-1.7, 0, 1.7) for s in (-1, 1)], .75, spoked, c=OLIV[2], rim=OLIV[1], iron=BRONZ[1], w=.3); [axle(g, y, .75, 2.35, OLIV[1]) for y in (-1.7, 0, 1.7)]; g.box(w+.4, d+.4, .4, OLIV[0], (0, 0, 1.)); L = [1.4, 3.9, 6.4, 8.7, 10.6]; K = lambda z: 1-.034*(z-1.4)
    for k, (a, b) in enumerate(zip(L, L[1:])):
        for q, W, D in ((0, w, d), (PI, w, d), (PI/2, d, w), (-PI/2, d, w)):
            with g.at(rz=q):
                for i in range(4):
                    if q == PI and i in (1, 2) and k == 0 or q == 0 and k == 2 and i in (1, 2): continue
                    x0, x1 = -W/2+W*i/4, -W/2+W*(i+1)/4; m = (a+b)/2
                    for lo, hi, c in ((a, m, BRONZ[(i+k) % 3]), (m, b, BRONZ[(i+k+1) % 3] if (i+k) % 2 else OLIV[(i+k) % 3])):
                        with g.mat(metal=.28 if c in BRONZ else 0): g.face([(x0*K(lo), -D/2*K(lo), lo), (x1*K(lo), -D/2*K(lo), lo), (x1*K(hi), -D/2*K(hi), hi), (x0*K(hi), -D/2*K(hi), hi)], c)
                g.box(W*K(b)+.36, .3, .2, OLIV[2], (0, -D/2*K(b)-.03, b-.1)); g.box(W*K(b)+.1, .12, .26, TEAM, (0, -D/2*K(b)-.02, b-.42))
                if q % PI and k < 3: [(g.box(.62, .12, .8, OLIV[1], (x, -D/2*K(a+.9)-.02, a+.7)), g.box(.42, .18, .6, SLIT, (x, -D/2*K(a+.9)-.02, a+.8))) for x in (-1., 1.)]
        floor4(g, w*K(b)-.1, b+.06, OLIV, d*K(b)-.1, 5)
    for q in range(4):
        with g.at(rz=q*PI/2): W = w*K(10.6); [g.box(.8, .18, .9, OLIV[i % 3], ((i-1)*1.15, -W/2-.02, 10.6)) for i in range(3)]
    round_shield(g, 0, -d/2*K(4.5)-.1, 4.9, .95); [round_shield(g, s*w/2*K(7.5), 0, 7.6, .7, s*PI/2) for s in (-1, 1)]; g.beam((0, .9, 10.6), (0, .9, 14.2), .08, '#8a6238'); flag(g, 0, 13.4, 3., 1.2, TEAM, GOLD, .9); g.ico(.16, GOLD, (0, .9, 14.25), sub=0); [g.beam((-.35+.7*i, 2.5, 1.3), (-.35+.7*i, 1.5, 6.3), .07, OLIV[2], 4) for i in (0, 1)]; [g.beam((-.35, 2.5-t, 1.3+5*t), (.35, 2.5-t, 1.3+5*t), .05, OLIV[2], 4) for t in [i/9 for i in range(10)]]
    y = -d/2*K(6.5)-.12
    with g.part('Bridge', (0, y, 6.5)): [g.box(.46, .14, 3.1, OLIV[i % 3], ((i-2)*.48, y, 6.5)) for i in range(5)]; [g.box(2.4, .22, .2, BRONZ[1], (0, y, 6.5+q)) for q in (.4, 2.5)]; [g.lathe([(.1, 0), (.01, .4)], 4, BRONZ[0], ((i-2)*.48, y, 9.6)) for i in range(5)]

# ---------- weapons on towers ----------
def turning(f):
    def h(g): g.part('Turn').__enter__(); f(g)
    return h
def towerbow(c, band, metal):
    def f(g):
        z = 1.75; g.cyl(.85, .7, .3, 10, c[1]); g.cyl(.24, .2, 1.3, 8, c[1], (0, 0, .2)); [g.beam((.75*math.cos(a), .75*math.sin(a), .25), (0, 0, z-.35), .09, c[0], 5) for a in (.5, 2.1, 3.7, 5.2)]; g.box(.44, 3.8, .22, c[0], (0, .5, z-.3)); g.box(.15, 3.6, .12, band, (0, .5, z-.08))
        with g.mat(metal=metal): [g.box(2.6, .4, .2, band, (0, -1., z+q)) for q in (-.8, .62)]; [g.box(.8, .14, 1.3, band if metal else TEAM, (s*.85, -1.22, z-.65)) for s in (-1, 1)]
        [g.box(.17, .34, 1.4, c[2], (s*x, -1., z-.7)) for s in (-1, 1) for x in (.44, 1.26)]; bow_arms(g, -1., z, .85, 1.35, c[1], band, metal); g.beam((-.45, 2.2, z-.2), (.45, 2.2, z-.2), .12, c[1], 7); [g.beam((s*.45, 2.2, z-.2), (s*.45, 2.2+.45*math.cos(a), z-.2+.45*math.sin(a)), .05, c[2], 4) for s in (-1, 1) for a in (.4, 1.97, 3.54, 5.1)]; [shield(g, s*.85, -1.32, z, .34) for s in (-1, 1)] if not metal else [round_shield(g, s*.85, -1.3, z, .36) for s in (-1, 1)]
        with g.part('Load', (0, .3, z+.1)): bolt(g, -.1, z+.12, 2.2)
    return f
def towerthrower(c, band, stone, dark, metal):
    def f(g): # the arm lies back along +y at rest and stands up when it throws
        [g.beam((s*.95, -1.6, .3), (s*.95, 2.1, .3), .2, c[0], 4) for s in (-1, 1)]; [g.beam((-1.1, y, .3), (1.1, y, .3), .16, c[2], 4) for y in (-1.5, .3, 2.)]
        for s in (-1, 1): g.beam((s*.95, -1.4, .4), (s*.95, -.45, 2.5), .15, c[1], 5); g.beam((s*.95, .9, .4), (s*.95, -.35, 2.5), .15, c[1], 5)
        g.beam((-1.15, -.42, 2.45), (1.15, -.42, 2.45), .2, c[2], 6); g.beam((-.7, -.62, 2.45), (.7, -.62, 2.45), .17, HIDE[1], 6); g.beam((-1.1, -.3, .75), (1.1, -.3, .75), .3, ROPE, 9); g.beam((-1., 1.75, .7), (1., 1.75, .7), .13, c[1], 7)
        with g.mat(metal=metal):
            for s in (-1, 1): _hub(g, s*1.12, -.3, .75, band)
        with g.part('Arm', (0, -.3, .75)): g.beam((0, -.3, .75), (0, 2.5, .95), .17, c[2], 6, .12); g.lathe([(.2, -.12), (.46, .02), (.5, .2), (.38, .12)], 9, c[1], (0, 2.75, .95))
        with g.part('Stone', (0, 2.75, 1.3)): g.ico(.42, stone, (0, 2.75, 1.3), (1, 1, 1), .14, 1, dark)
        g.face([(-.5, -1.5, 2.2), (.5, -1.5, 2.2), (.5, -1.5, 1.2), (0, -1.5, .9), (-.5, -1.5, 1.2)][::-1], TEAM); g.face([(-.5, -1.46, 2.2), (.5, -1.46, 2.2), (.5, -1.46, 1.2), (0, -1.46, .9), (-.5, -1.46, 1.2)], TEAM); g.beam((-1., -1.48, 2.2), (1., -1.48, 2.2), .05, GOLD, 5)
    return f
def _hub(g, x, y, z, c):
    with g.at(x, y, z, ry=PI/2): g.cyl(.42, .42, .16, 9, c, (0, 0, -.08)); g.cyl(.16, .16, .3, 6, IRONC, (0, 0, -.15))
def g_towerfire(g): # a cauldron of burning pitch in a tilting frame
    g.cyl(1.05, .95, .25, 10, '#5b5148'); [g.beam((s*1.25, 0, 0), (s*1.25, 0, 2.), .17, OAK[1], 5) for s in (-1, 1)]; [g.beam((s*1.25, q*.9, 0), (s*1.25, 0, 1.5), .11, OAK[0], 4) for s in (-1, 1) for q in (-1, 1)]; [g.beam((.6*math.cos(a), .6*math.sin(a), .25), (.2*math.cos(a+2), .2*math.sin(a+2), .55), .09, LOG[3], 5) for a in (0, 1.2, 2.5, 3.8, 5)]
    with g.mat(emit=1.4): g.ico(.42, '#ff8a2c', (0, 0, .55), (1.3, 1.3, .8), .2, 1)
    with g.part('Arm', (0, 0, 1.85)):
        g.beam((-1.35, 0, 1.85), (1.35, 0, 1.85), .08, IRONC, 6); g.lathe([(.35, .95), (.85, 1.15), (1.02, 1.6), (.95, 2.05), (1.06, 2.15), (.96, 2.18)], 10, '#3b3f44'); g.box(.5, .5, .12, '#3b3f44', (0, -1.05, 2.03))
        with g.mat(emit=1.3): g.cyl(.93, .93, .06, 10, '#ff7a24', (0, 0, 2.06)); [g.ico(r, '#ffb04a', (x, y, 2.14), (1, 1, .5), .1, 0) for x, y, r in ((.3, .2, .22), (-.35, -.1, .18), (.05, -.45, .16))]
def h_towerfire(g): # the mouth of a bronze dragon spits Greek fire
    with g.mat(metal=.4):
        g.cyl(.95, .8, .35, 10, BRONZ[1]); g.cyl(.3, .26, 1., 8, BRONZ[0], (0, 0, .3)); g.lathe([(.3, .0), (.72, .2), (.8, .9), (.6, 1.25), (.2, 1.4)], 10, lambda i, j: BRONZ[(i+j) % 3], (0, 1.1, .3)); g.beam((0, 1.1, 1.3), (0, .2, 1.5), .16, BRONZ[1], 7); P = [(0, .2, 1.35), (0, -.5, 1.62), (0, -1.15, 1.95), (0, -1.75, 1.95)]; [g.beam(a, b, .27-.03*i, BRONZ[i % 3], 8, .25-.03*i) for i, (a, b) in enumerate(zip(P, P[1:]))]
        g.beam((0, -1.65, 2.02), (0, -2.55, 1.98), .32, BRONZ[0], 7, .2); g.beam((0, -1.7, 1.78), (0, -2.35, 1.62), .22, BRONZ[1], 7, .13); [g.beam((s*.2, -1.65, 2.2), (s*.5, -1.1, 2.7), .11, BRONZ[2], 5, .02) for s in (-1, 1)]; [g.face([(0, -1.5+i*.45, 2.2-.14*i), (0, -1.2+i*.45, 2.6-.14*i), (0, -1.05+i*.45, 2.1-.14*i)][::k], BRONZ[2]) for i in range(3) for k in (1, -1)]
    with g.mat(emit=1.5): [g.ico(.07, '#ffd06a', (s*.23, -1.95, 2.2), sub=0) for s in (-1, 1)]; g.ico(.17, '#ff9a3c', (0, -2.45, 1.8), (1, 1.4, .8), .1, 1)
    [g.beam((s*.35, 1.1, 1.4), (s*.35, 1.9, 1.75), .05, OLIV[1], 5) for s in (-1, 1)]; g.beam((-.4, 1.9, 1.75), (.4, 1.9, 1.75), .06, OLIV[2], 5); g.box(.1, .5, .5, TEAM, (.8, 1.1, .7)); g.box(.1, .5, .5, TEAM, (-.8, 1.1, .7))
    with g.part('Arm', (0, 1.9, 1.75)): g.beam((0, 1.1, 1.55), (0, 2.1, 1.8), .06, IRONC, 5)

ENGINES = dict(GermanRam=engine(g_ram), GermanBallista=engine(g_ballista), GermanCatapult=engine(g_catapult), GermanSiegeTower=engine(g_siegetower), GreekRam=engine(h_ram), GreekBallista=engine(h_ballista), GreekCatapult=engine(h_catapult), GreekSiegeTower=engine(h_siegetower),
    GermanTowerBallista=turning(towerbow(OAK, IRONC, 0)), GermanTowerCatapult=turning(towerthrower(OAK, IRONC, STONEB, '#77757c', 0)), GermanTowerFire=turning(g_towerfire), GreekTowerBallista=turning(towerbow(OLIV, BRONZ[1], .35)), GreekTowerCatapult=turning(towerthrower(OLIV, BRONZ[0], '#d9d3c6', '#a8a092', .35)), GreekTowerFire=turning(h_towerfire))

if __name__ == '__main__': # a picture: blender -b --factory-startup -P siege.py -- out.png [front|back]
    out = sys.argv[sys.argv.index('--')+1]; way = -1 if 'back' in sys.argv else 1; reset(); look(sun=(-.5, -.6*way, .7), sky_e=1., light_e=1., fog=1e-7); link = bpy.context.scene.collection.objects.link
    X = dict(Ram=-14, Ballista=-6.5, Catapult=3, SiegeTower=13); T = dict(TowerBallista=-12, TowerCatapult=-5, TowerFire=1)
    for k, f in ENGINES.items():
        german = k.startswith('German'); n = k[6 if german else 5:]; o = build(f, k); link(o); o.location = (X.get(n, 0) if n in X else T[n]+(0 if german else 19), (0 if german else 13) if n in X else -8, 0); print('MODEL', k, sum(len(p.vertices)-2 for p in o.data.polygons), [round(v, 1) for v in o.dimensions], 'bones', len(eval(o['bones'])))
    s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 40; s.cycles.use_denoising = True; s.render.resolution_x = 1900; s.render.resolution_y = 1350; s.view_settings.view_transform = 'Standard'
    bpy.ops.mesh.primitive_plane_add(size=900, location=(0, 0, -.02)); pl = bpy.context.object; m = bpy.data.materials.new('gr'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.17, .26, .08, 1); pl.data.materials.append(m)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); link(cam); s.camera = cam; v = Vector((-.45*way, -1*way, .62)).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.location = Vector((1.5, 3, 3))+v*300; cd.clip_end = 900; cd.ortho_scale = 41; s.render.filepath = out; bpy.ops.render.render(write_still=True)
