"""Where bread, ale, wine and cloth are made, and the taverns. The house stands in the back, the work is done in the yard before it: people stand at the places in Entities/ShopPlaces.cs (x and z there are -x and -y here).
People are 2.6 m tall in the game, so a table is 1.3 m high. Contact sheet: blender -b --factory-startup -P civ_goods.py -- out.png"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import civ_buildings
from civ_buildings import *
WOOD, PLANK, IRONC, COPPER = '#8a6238', '#a87a4c', '#4a4f55', '#a9643c'; CRUST = ('#b8742f', '#a8642a', '#c58539'); LEAF = ('#5f7f3c', '#6f8f45', '#4f6e34')

# ---------- small things ----------
def loaf(g, x, y, z, s=1., long=False, rz=0):
    with g.at(x, y, z, rz=rz):
        g.ico(.26*s, CRUST[int(abs(x*7+y*3)) % 3], (0, 0, .1*s), (1.75, .8, .7) if long else (1.05, 1.05, .72), .05, 1, '#8a4f22'); [g.beam((-.13*s+k*.13*s-.04*s, -.1*s, .28*s if not long else .27*s), (-.13*s+k*.13*s+.04*s, .1*s, .28*s if not long else .27*s), .02*s, '#e6c38a', 4) for k in range(3)]
def table(g, x, y, w, d, h=1.3, rz=0, c=PLANK):
    with g.at(x, y, 0, rz=rz):
        n = max(2, round(d/.42)); [g.box(w, d/n*.95, .13, ('#a87a4c', '#96693e', '#b0855a')[i % 3], (0, -d/2+(i+.5)*d/n, h-.13)) for i in range(n)]
        for s in (-1, 1): g.beam((s*w*.4, -d*.38, 0), (s*w*.4, d*.2, h-.12), .07, WOOD); g.beam((s*w*.4, d*.38, 0), (s*w*.4, -d*.2, h-.12), .07, WOOD)
        g.beam((-w*.4, 0, h*.42), (w*.4, 0, h*.42), .05, WOOD)
def bench(g, x, y, w, rz=0):
    with g.at(x, y, 0, rz=rz): g.box(w, .42, .12, '#96693e', (0, 0, .66)); [g.box(.12, .38, .68, WOOD, (s*w*.38, 0, 0)) for s in (-1, 1)]
def mug(g, x, y, z, c='#8f8a80'): g.cyl(.11, .1, .24, 7, c, (x, y, z)); g.ico(.1, '#efe6cf', (x, y, z+.25), (1, 1, .5), .05, 1); g.beam((x+.1, y, z+.06), (x+.17, y, z+.17), .025, c, 4)
def cup(g, x, y, z): g.lathe([(.07, 0), (.03, .08), (.14, .2), (.15, .24)], 7, '#b8623a', (x, y, z)); g.cyl(.12, .12, .02, 7, '#6a2438', (x, y, z+.2))
def tub(g, x, y, r, h, fill, z=0, c=WOOD, level=.8, hoops=2):
    """A vat of staves with iron hoops."""
    with g.at(x, y, z):
        n = 13; g.lathe([(r*1.03, 0), (r*1.06, h*.5), (r*.98, h), (r*.86, h), (r*.86, h*level-.02)], n, lambda i, j: (c, cmix(c, '#1a1410', .16), cmix(c, '#e8c890', .1))[(i > 1)*0+(j % 3)]); g.cyl(r*.88, r*.88, .05, n, fill, (0, 0, h*level-.04))
        [g.cyl(r*1.09, r*1.09, .1, n, IRONC, (0, 0, h*(.16+.62*k/max(1, hoops-1))), cap=False) for k in range(hoops)]
def lantern(g, x, y, z, s=1.):
    with g.mat(emit=1.3): g.box(.2*s, .2*s, .3*s, '#ffb04a', (x, y, z))
    g.box(.28*s, .28*s, .06*s, IRONC, (x, y, z-.05*s)); g.cyl(.2*s, .03, .16*s, 4, IRONC, (x, y, z+.3*s), rot=PI/4); g.beam((x, y, z+.42*s), (x, y, z+.62*s), .02, IRONC, 4)
def sign(g, x, y, z, fn, L=1.7, h=1.1):
    """A beam that sticks out of the wall towards the front, with the mark of the house hanging from it."""
    g.beam((x, y+.1, z), (x, y-L, z), .09, TIM); g.beam((x, y+.05, z-.7), (x, y-.7, z-.04), .06, TIM); [g.beam((x, y-L*q, z), (x, y-L*q, z-.26), .025, IRONC, 4) for q in (.42, .88)]
    with g.at(x, y-L*.65, z-.26-h, rz=PI/2): fn(g)
def ring_(g, x, z, r, c, t=.09, a0=0., a1=2*PI, n=12, y=0.): [g.beam((x+r*math.cos(a0+(a1-a0)*i/n), y, z+r*math.sin(a0+(a1-a0)*i/n)), (x+r*math.cos(a0+(a1-a0)*(i+1)/n), y, z+r*math.sin(a0+(a1-a0)*(i+1)/n)), t, c, 5) for i in range(n)]
def pretzel(g):
    with g.mat(metal=.35): ring_(g, -.27, .5, .26, GOLD, .075, .1, 4.2, 9); ring_(g, .27, .5, .26, GOLD, .075, PI-.1, PI-4.2, 9); g.beam((-.4, 0, .28), (.24, 0, .06), .075, GOLD, 5); g.beam((.4, 0, .28), (-.24, 0, .06), .075, GOLD, 5); ring_(g, 0, .62, .5, GOLD, .07, PI*1.12, PI*1.88, 7)
def jug(g):
    with g.mat(metal=.35): g.lathe([(.26, .1), (.36, .3), (.34, .55), (.22, .78), (.26, .95)], 9, GOLD); ring_(g, .38, .52, .18, GOLD, .05, -1.4, 1.4, 6); g.ico(.24, '#efe6cf', (0, 0, .98), (1.05, 1.05, .5), .06, 1)
def grapes(g, x, y, z, s=1., c=('#5a2a4c', '#6b3358', '#4a2240')): [g.ico(.105*s, c[(i*3+k) % 3], (x+.13*s*math.cos(i*2.1+k), y+.13*s*math.sin(i*2.1+k), z-.15*s*k), sub=0) for k, n in enumerate((3, 3, 2, 1)) for i in range(n)]
def hops(g, x, y, h=4.4):
    """A pole with hops winding up."""
    g.beam((x, y, 0), (x, y, h), .06, '#7a5638', 5)
    for i in range(15): t = i/14; a = i*1.9; r = .3-.1*t; g.ico(.27-.07*t, LEAF[i % 3], (x+r*math.cos(a), y+r*math.sin(a), .35+t*(h-.4)), (1, 1, .8), .2, 0); i % 2 and g.ico(.11, '#b8c06a', (x+r*1.7*math.cos(a+.5), y+r*1.7*math.sin(a+.5), .2+t*(h-.4)), (1, 1, 1.4), .05, 0)
def casks(g, x, y, r=.42, n=3, L=1.1, rz=0):
    """Barrels lying in a pile, their heads towards the front."""
    with g.at(x, y, 0, rz=rz):
        for k in range(n):
            for i in range(n-k):
                with g.at((i-(n-k-1)/2)*r*2.08, 0, r+k*r*1.78, rx=PI/2):
                    g.lathe([(r*.8, -L/2), (r, -L*.16), (r, L*.16), (r*.8, L/2)], 9, lambda a, b: ('#8a5a30', '#7c4f29')[b % 2]); [g.cyl(r*.99, r*.99, .08, 9, '#3a302a', (0, 0, q), cap=False) for q in (-L*.33, L*.25)]; g.cyl(r*.76, r*.76, .03, 9, '#b98d5c', (0, 0, L/2-.01)); g.beam((0, -r*.3, L/2), (0, -r*.3, L/2+.12), .045, WOOD, 5)
def linden(g, x, y, s=1.):
    g.beam((x, y, 0), (x+.1*s, y, 2.7*s), .28*s, '#5f4a36', 7, .18*s); [g.beam((x, y, 2.*s), (x+a*s, y+b*s, 3.2*s), .12*s, '#5f4a36', 5, .06*s) for a, b in ((.8, .2), (-.7, .4), (.1, -.8))]
    for a, b, c, r in ((0, 0, 4.2, 1.35), (1., .2, 3.5, .95), (-.95, .3, 3.6, 1.), (.1, -.9, 3.5, .95), (0, .9, 3.6, .9)): g.ico(r*s, '#6d8a42', (x+a*s, y+b*s, c*s), (1.1, 1.1, .82), .15, 1, '#47602f')
def pergola(g, x0, y0, x1, y1, h=2.9, white=True, fruit=True, nx=3):
    """Vines on beams that rest on pillars."""
    for i in range(nx):
        x = lerp(x0, x1, i/(nx-1))
        for y in (y0, y1): g.cyl(.17, .15, h, 7, WHITE[0], (x, y, 0)) if white else g.box(.2, .2, h, TIM, (x, y, 0))
        g.beam((x, y0-.4, h+.06), (x, y1+.4, h+.06), .08, WOOD)
    [g.beam((x0-.4, y, h+.2), (x1+.4, y, h+.2), .06, PLANK) for y in [lerp(y0, y1, k/3) for k in range(4)]]
    for i in range(int(abs(x1-x0)*8)): a, b = g.r.uniform(x0-.2, x1+.2), g.r.uniform(y0-.2, y1+.2); g.ico(.36, LEAF[i % 3], (a, b, h+.34), (1.2, 1.1, .5), .22, 0); fruit and i % 3 == 0 and grapes(g, a, b, h+.02, 1.2)
def loom(g, x, y, c, done=.45, frame=WOOD):
    """An upright loom: warp hangs down with weights, the finished cloth hangs above. The weaver stands towards -Y."""
    with g.at(x, y, 0, rx=.07):
        for s in (-1, 1): g.box(.17, .2, 3.1, frame, (s*.98, 0, 0)); g.beam((s*.98, .05, 1.9), (s*.98, .95, 0), .07, frame)
        g.beam((-1.15, -.05, 3.), (1.15, -.05, 3.), .13, PLANK, 7); g.beam((-1.05, -.1, .95), (1.05, -.1, .95), .06, PLANK); g.beam((-1.05, -.16, 1.55), (1.05, -.16, 1.55), .04, '#d8b888', 5)
        z = 3.-2.*done; g.box(1.66, .06, 3.-z, c, (0, -.12, z)); [g.box(1.67, .07, .1, cmix(c, '#f1e6cc', .6), (0, -.12, z+(3.-z)*q)) for q in (.2, .5, .8)]
        [g.beam((-.8+i*.16, -.12, .42), (-.8+i*.16, -.12, z), .012, '#e6dcc4', 4) for i in range(11)]; [g.ico(.07, '#b8a48c', (-.8+i*.16, -.12, .38), sub=0) for i in range(0, 11, 1)]
def cloths(g, x0, x1, y, z, cs, drop=1.7):
    """Lengths of cloth over a pole."""
    g.beam((x0-.15, y, z), (x1+.15, y, z), .06, WOOD, 5); n = len(cs); w = (x1-x0)/n
    for i, c in enumerate(cs):
        a, b = x0+i*w+.05, x0+(i+1)*w-.05; d = drop*(1-.16*(i % 3)); m = (a+b)/2
        for s, e in ((-1, d), (1, d*.7)): [g.face([(p, y+s*.08, z+.05), (q, y+s*.08, z+.05), (q, y+s*(.14+.05*(k % 2)), z-e), (p, y+s*(.14+.05*((k+1) % 2)), z-e)][::(-s)], c if k == 0 else cmix(c, '#1a1410', .12)) for k, (p, q) in enumerate(((a, m), (m, b)))]
def wool(g, x, y, z=0, s=1.): [g.ico(.34*s, ('#f3e8cf', '#e9dcbf', '#fbf3df')[i % 3], (x+a*s, y+b*s, z+c*s), (1.1, 1, .85), .07, 1) for i, (a, b, c) in enumerate(((0, 0, .25), (.5, .1, .24), (.2, -.35, .22), (.25, 0, .62)))]
def sheep(g, graze=False, s=1.):
    """Looks towards -Y."""
    W = '#f4e9d2'; g.ico(.6*s, W, (0, 0, .86*s), (.86, 1.2, .82), .06, 1, '#d8c8a4'); [g.ico(.3*s, W, (a*s, b*s, 1.08*s), sub=1, jit=.05) for a, b in ((.2, .3), (-.2, .1), (.1, -.35))]
    for x in (-.24, .24):
        for y in (-.4, .4): g.beam((x*s, y*s, .5*s), (x*s, y*s, 0), .075*s, '#3a302a', 5, .055*s)
    hy, hz = (-.92, .42) if graze else (-.94, 1.16); g.beam((0, -.55*s, .98*s), (0, hy*s+.1*s, hz*s), .2*s, W, 6, .15*s)
    with g.at(0, hy*s, hz*s, rx=.75 if graze else .25): g.box(.27*s, .4*s, .27*s, '#41352d', (0, -.08*s, -.14*s), .86); g.ico(.17*s, W, (0, .06*s, .16*s), sub=0); [g.beam((a*.12*s, .06*s, .07*s), (a*.32*s, .1*s, .0), .05*s, '#41352d', 4, .02*s) for a in (-1, 1)]
def dome_oven(g, x, y, brick, dome_c, base):
    """The mouth looks towards the front. Bread goes in at a height of 1.5 m."""
    with g.at(x, y, 0):
        g.box(2.9, 2.7, 1.32, base[0], (0, 0, 0), .97); [g.box(.7, .1, .34, base[i % 3], ((-1.05, .1, 1., -.5, .55)[i], -1.36, (.2, .3, .2, .8, .82)[i])) for i in range(5)]; g.box(3.05, 2.85, .14, base[1], (0, 0, 1.3))
        g.lathe([(1.36, 1.42), (1.33, 1.9), (1.05, 2.45), (.6, 2.8), (.05, 2.92)], 11, dome_c); A = [(-.52, 0), (.52, 0), (.52, .45), (.33, .74), (0, .86), (-.33, .74), (-.52, .45)]
        with g.at(0, -1.33, 1.44):
            for p, q in zip(A[1:], A[2:]+A[:1]): g.beam((p[0]*1.12, 0, p[1]*1.08), (q[0]*1.12, 0, q[1]*1.08), .13, brick) if not (p[1] == 0 and q[1] == 0) else None
            g.face([(a, -.03, b) for a, b in A], '#1d120c')
            with g.mat(emit=1.5): g.face([(a*.8, -.05, b*.62) for a, b in A], '#ff8a34')
            g.box(1.5, .5, .1, base[1], (0, -.2, -.1))
        g.box(.86, .86, 3.4, brick, (0, .95, 1.6), .86); g.box(1., 1., .2, base[1], (0, .95, 4.95)); SMOKE.append((g.m @ Vector((0, .95, 5.4)))[:])

# ---------- Germans ----------
def g_bakery(g):
    slab(g, 10.4, 11.8, STONE[1], -.3, .08); fach(g, 6.6, 4.9, 1, (.9, 2.6, 0), stone=False, fh=2.9, front_door=-.9, pitch=1.02, over=.75); dormer(g, .9, .75, 5., 1.5)
    dome_oven(g, -3.1, -1.9, BRICK[1], lambda i, j: BRICK[(i+j*2) % 3], STONE); g.gable(3.2, 2.6, 1., TEAM, (-3.25, 2.6, 3.1), .35, PLASTER[0], .18); g.box(2.4, 3.6, 3.1, STONE[2], (-3.2, 2.7, 0))
    table(g, 2.7, -3.55, 3.7, 1.5); g.box(2.9, 1.1, .02, '#e9e2d0', (2.7, -3.55, 1.3)); [g.ico(.24, '#e6d3ac', (x, -4., 1.42), (1.2, 1, .62), .05, 1) for x in (1.9, 3.5)]; [loaf(g, 1.35+.62*i, -3.12, 1.32, .8) for i in range(5)]
    for k in range(3): g.box(2., .7, .08, PLANK, (3., -.45, .7+.62*k)); [loaf(g, 2.3+.36*i, -.55, .78+.62*k, .62, True, PI/2) for i in range(5)]
    [g.box(.1, .7, 2.2, TIM, (x, -.45, 0)) for x in (1.96, 4.04)]; sign(g, -.9, -.2, 3.6, pretzel); sacks(g, -.9, -1.5, .1); sacks(g, -4.7, .2, .1); logpile(g, -4.9, -3.6); [g.beam((-1.45+i*.16, -1.05, .1), (-1.3+i*.16, -.5, 2.6), .035, '#c9a56a', 4) for i in range(2)]; [g.box(.36, .06, .5, '#c9a56a', (-1.3+i*.17, -.48, 2.45)) for i in range(2)]
    barrel(g, 4.7, -1.6, .08, 1.1); [(g.cyl(.3, .42, .4, 9, '#c79a5a', (x, -5.55, .08), cap=False), [loaf(g, x-.14+.24*(q % 2), -5.66+.2*(q//2), .36, .62) for q in range(4)]) for x in (.35, )]
def kettle(g, x, y): # copper on a stove of bricks
    with g.at(x, y, 0):
        g.lathe([(1.22, 0), (1.2, .95), (1.05, 1.)], 11, lambda i, j: BRICK[(i+j) % 3]); g.box(.75, .3, .5, '#1d120c', (0, -1.1, .12))
        with g.mat(emit=1.5): g.box(.6, .32, .3, '#ff8a34', (0, -1.12, .12))
        with g.mat(metal=.45): g.lathe([(1., .95), (1.12, 1.2), (1.08, 1.55), (1.18, 1.6), (1.02, 1.62), (.98, 1.4)], 13, COPPER)
        g.cyl(1., 1., .05, 13, '#c08a3a', (0, 0, 1.38)); [g.ico(.16, '#efe2c2', (.62*math.cos(a), .62*math.sin(a), 1.42), (1.3, 1.2, .4), .1, 0) for a in (0, 1.2, 2.9, 4.4, 5.3)]
def g_brewery(g):
    slab(g, 12.2, 13, STONE[1], -.1, .08); fach(g, 6.8, 5.4, 2, (1.5, 3.3, 0), stone=True, fh=2.6, front_door=0, pitch=.8, chim=1.6); W = BRICK
    g.lathe([(1.75, -2.8), (1.72, 0), (1.62, 3.4), (1.5, 5.4)], 10, lambda i, j: W[(i*2+j) % 3], (-3.6, 3.1, 0)); g.lathe([(1.95, 5.3), (.95, 7.6), (.42, 9.1)], 10, TEAM, (-3.6, 3.1, 0)); g.lathe([(.4, 9.), (.5, 9.6), (.05, 10.2)], 8, WHITE[1], (-3.6, 3.1, 0)); SMOKE.append((g.m @ Vector((-3.6, 3.1, 10.3)))[:]); door(g, -3.6, 1.4, .1, 1., 2.); win(g, -3.6, 1.45, 3.4, .55, .8)
    kettle(g, -3.3, -3.4); tub(g, -.6, -3.4, 1.12, 1.5, '#b98a45', level=.88, hoops=3); [g.ico(.15, '#efe2c2', (-.6+.6*math.cos(a), -3.4+.6*math.sin(a), 1.34), (1.3, 1.2, .4), .1, 0) for a in (.6, 2., 3.7, 5.)]
    [hops(g, x, y, 4.3+.4*((i*7) % 3)/2) for i, (x, y) in enumerate(((2.6, -2.7), (4., -2.5), (5.3, -2.8), (3.2, -4.4), (4.7, -4.5)))]; g.beam((2.4, -2.6, 4.4), (5.5, -2.7, 4.4), .035, '#c9a56a', 4)
    casks(g, 1.2, -.55, .46, 3, 1.15); sign(g, -.9, .45, 4.6, jug); sacks(g, -5.3, .2, .1); barrel(g, -5.4, -1.3, .08, 1.15); barrel(g, -1.9, -.4, .08, 1.15); pail(g, -1.9, -5.4, .08, 1.3)
def g_weaver(g):
    slab(g, 11.8, 12.6, '#a08a68', -.1, .06); fach(g, 7.6, 5.2, 2, (.3, 3.2, 0), stone=False, fh=2.6, front_door=0, pitch=.74, chim=2.4, shut=TEAM); dormer(g, -1.9, 1.35, 6.8, 1.5); g.box(3., 3.6, 2.6, PLASTER[1], (-4.1, 3.5, 0)) if False else None
    loom(g, 3., -3.15, TEAM); loom(g, .6, -3.15, '#4c6076', .6); cloths(g, 1.6, 4.9, -.5, 2.5, (TEAM, '#d8c9a4', '#4c6076', '#8a7a4a'), 1.6); [g.beam((x, -.5, 0), (x, -.5, 2.55), .08, TIM) for x in (1.45, 5.05)]
    tub(g, -1.4, -.9, .72, 1., '#2f4d6e', level=.85); tub(g, -2.9, -.7, .62, .9, '#8f2e28', level=.85); [g.beam((-1.6, -.9, .8), (-1.2, -1.25, 1.9), .035, '#c9a56a', 4)]
    fence(g, ((-5.7, .1), (-5.7, -2.9)), 1.05); fence(g, ((-5.7, -6.1), (-3.9, -6.1)), 1.05); wool(g, -1.6, -5.3, .06, .8); [g.cyl(.3, .42, .42, 9, '#c79a5a', (x, y, .06), cap=False) or wool(g, x-.2, y, .2, .7) for x, y in ((5.1, -3.9), )]
    with g.at(4.8, -5.4, .06): g.box(1.5, .8, .5, WOOD); [g.box(1.3, .62, .16, c, (0, 0, .5+.16*i)) for i, c in enumerate((TEAM, '#d8c9a4', '#4c6076'))]
    g.beam((-2.4, .48, 3.2), (-2.4, -.9, 3.2), .09, TIM); g.box(.06, 1.1, 1.5, TEAM, (-2.4, -.35, 1.7)); g.box(.08, 1.1, .16, GOLD, (-2.4, -.35, 1.7))
def g_tavern(g):
    slab(g, 11.6, 13, STONE[1], -.4, .08); fach(g, 8., 5.8, 2, (.4, 2.3, 0), stone=True, fh=2.7, front_door=1.1, pitch=.86, chim=2.6); fach(g, 3.4, 3.4, 2, (-2.6, -.4, 0), PI/2, stone=True, fh=2.7, front_door=None, pitch=1.05); dormer(g, 2.2, .35, 7.6, 1.6)
    g.box(3.4, 1.5, .2, PLANK, (2.5, -1.4, 2.95)); [g.box(.2, .2, 2.95, TIM, (x, -2., 0)) for x in (.95, 4.05)]; g.box(3.4, .1, .75, WOOD, (2.5, -2.1, 3.15)); [g.ico(.22, ('#9a4a4c', '#a88a4c', '#7f3f44')[i % 3], (1.1+i*.47, -2.2, 3.95), sub=0) for i in range(7)]
    sign(g, -.55, -.6, 4.3, jug, 2.); lantern(g, .3, -1.05, 2.2, 1.2); lantern(g, 4.05, -2.25, 2.3, 1.2); lantern(g, -4.35, -2.35, 2.5, 1.2)
    for x, y, r in ((-2.9, -4.7, .1), (1.7, -4.9, -.08)):
        table(g, x, y, 2.9, 1.15, 1.2, r); bench(g, x+.08, y-1.05, 2.7, r); bench(g, x-.08, y+1.05, 2.7, r); [mug(g, x-1.+.5*i, y+(-.28 if i % 2 else .25), 1.2) for i in range(5)]
    loaf(g, 2.4, -4.8, 1.2, .9); g.ico(.24, '#a8642f', (-3.6, -4.8, 1.32), (1.4, 1, .8), .1, 1); linden(g, 4.9, -4.5, 1.02); casks(g, 4.9, -1.2, .44, 2, 1.1); barrel(g, -5.1, -2.8, .08, 1.2); barrel(g, -5.3, -.6, .08, 1.2)

# ---------- Greeks ----------
def h_bakery(g):
    slab(g, 10.4, 11.8, '#d8ccb4', -.3, .08); cube(g, 5.8, 4.8, 3.3, (1.3, 2.5, .05), front_door=-1.3, wins=2); cube(g, 3., 3.2, 2.5, (2.4, 2.9, 3.4), wins=1, deep=.1); cube(g, 2.6, 3.6, 2.7, (-3.1, 2.4, .05), wins=1); dome_oven(g, -3.1, -1.9, WHITE[1], lambda i, j: WHITE[(i+j) % 3], ('#d8ccb4', '#cbbd9f', '#e2d8c2'))
    table(g, 2.7, -3.55, 3.7, 1.5); g.box(2.9, 1.1, .02, '#e9e2d0', (2.7, -3.55, 1.3)); [g.ico(.24, '#e6d3ac', (x, -4., 1.42), (1.2, 1, .62), .05, 1) for x in (1.9, 3.5)]; [loaf(g, 1.35+.62*i, -3.12, 1.32, .8) for i in range(5)]
    awning(g, 2.7, .1, 2.75, 3.6, 1.7); g.box(3., .8, .9, WHITE[1], (2.8, -.75, 0)); [loaf(g, 1.65+.46*i, -.75+.14*(i % 2), .9, .8) for i in range(6)]
    [pot(g, x, y, .08, s) for x, y, s in ((-.6, -.7, 1.2), (.2, -.9, .95), (-4.9, .3, 1.3), (-5., -.8, 1.))]; sacks(g, .3, -5.6, .08); logpile(g, -4.9, -3.6); olive(g, 4.6, -5.2, .05, .72)
def basin(g, x, y, r=1.36): # stand in it: the grapes are ankle deep
    with g.at(x, y, 0):
        g.lathe([(r*1.06, 0), (r*1.1, .5), (r*1.06, .86), (r*.9, .86), (r*.88, .25)], 13, lambda i, j: MARB[(i+j) % 3]); g.cyl(r*.92, r*.92, .05, 13, '#4d2038', (0, 0, .26))
        for i in range(34): a = i*2.4; q = r*.86*math.sqrt((i+.5)/34); g.ico(.13, ('#5a2a4c', '#6b3358', '#4a2240')[i % 3], (q*math.cos(a), q*math.sin(a), .32), (1.1, 1.1, .8), .1, 0)
        g.box(.4, .7, .14, MARB[1], (r*1.1, 0, .3)); g.cyl(.42, .36, .5, 9, '#b8623a', (r*1.1+.5, 0, 0)); g.cyl(.34, .34, .04, 9, '#6a2438', (r*1.1+.5, 0, .44))
def pithos(g, x, y, fill='#6a2438', r=.74, h=1.45):
    with g.at(x, y, 0): g.lathe([(r*.7, 0), (r*1.02, h*.35), (r*1.04, h*.7), (r*.86, h*.94), (r*.98, h), (r*.8, h), (r*.78, h*.82)], 11, lambda i, j: ('#b8623a', '#c8703f')[(i+j) % 2] if i != 2 else '#a5552f'); g.cyl(r*.8, r*.8, .05, 11, fill, (0, 0, h*.84))
def h_brewery(g):
    slab(g, 12.2, 13, '#d8ccb4', -.1, .08); stoa(g, 7.2, 5.4, 3.7, 5, (1.5, 3.1, .08), steps=1, cella=.6, r=.32); cube(g, 3.6, 4.6, 4.7, (-3.7, 3.2, .05), front_door=0, wins=1); dome(g, 1.45, (-3.7, 3.2, 4.8)); basin(g, -3., -3.3); pithos(g, .6, -3.95); pithos(g, -.9, -3.95, '#7a2c40')
    pergola(g, 2.5, -4.6, 5.3, -2.3, 2.9); [g.beam((x, y, 0), (x+.1, y+.1, 2.9), .06, '#6b5138', 5) for x, y in ((2.7, -2.5), (5.1, -4.4), (3.9, -2.4))]
    [pot(g, x, y, .08, s, c) for x, y, s, c in ((1.5, -.3, 1.3, '#c8703f'), (2.4, -.5, 1.15, '#b8623a'), (3.3, -.3, 1.3, '#c8703f'), (4.2, -.5, 1.1, '#b8623a'), (-5.3, -.3, 1.4, '#b8623a'), (-5.4, -1.5, 1.1, '#c8703f'))]
    with g.at(-1.6, -.5, .08): g.box(1.5, 1.2, .5, MARB[1]); g.cyl(.5, .5, .5, 10, '#6b3358', (0, 0, .5)); g.cyl(.56, .56, .14, 10, WOOD, (0, 0, 1.)); g.beam((-1.4, .5, 1.8), (1.2, -.2, 1.2), .11, WOOD, 6); g.box(.24, .24, 1.9, TIM, (-1.3, .5, 0)) # the press
    for x, y in ((-4.9, -5.3), (1.9, -5.6)): g.cyl(.3, .42, .42, 9, '#c79a5a', (x, y, .08), cap=False); grapes(g, x, y, .75, 1.7); grapes(g, x+.15, y+.1, .68, 1.4)
def h_weaver(g):
    slab(g, 11.8, 12.6, '#d8ccb4', -.1, .06); cube(g, 6.8, 5.2, 3.3, (1., 3.1, .05), front_door=-1.6, wins=3); cube(g, 4.2, 3.8, 2.7, (1.8, 3.4, 3.4), wins=2, deep=.1); cube(g, 2.8, 4., 2.6, (-3.8, 3.2, .05), wins=1); loom(g, 3., -3.15, TEAM); loom(g, .6, -3.15, '#c2a14e', .6)
    cloths(g, 1.4, 5., -.5, 2.5, (TEAM, '#e2d8c2', '#c2a14e', '#6d5a78'), 1.6); [g.cyl(.15, .13, 2.6, 7, WHITE[0], (x, -.5, 0)) for x in (1.2, 5.2)]
    for x, c in ((-1.2, '#6d3a5c'), (-2.6, '#c2a14e'), (-4., '#8f2e28')): g.lathe([(.5, 0), (.66, .4), (.6, .95), (.5, .95), (.48, .7)], 10, '#c8703f', (x, -.6, .06)); g.cyl(.5, .5, .05, 10, c, (x, -.6, .76))
    g.box(2.2, .06, 1.25, '#6d5a78', (1.8, 1.42, 4.4)); g.box(2.2, .08, .16, GOLD, (1.8, 1.4, 4.4)); fenceW(g, ((-5.7, .2), (-5.7, -2.8)), .7); fenceW(g, ((-5.7, -6.1), (-3.9, -6.1)), .7); wool(g, -1.6, -5.3, .06, .8)
    with g.at(4.8, -5.4, .06): g.box(1.5, .8, .5, WHITE[1]); [g.box(1.3, .62, .16, c, (0, 0, .5+.16*i)) for i, c in enumerate((TEAM, '#e2d8c2', '#c2a14e'))]
    cypr(g, 5.4, .8, .05, .75); pot(g, 5.2, -3.7, .06, 1.1)
def h_tavern(g):
    slab(g, 11.6, 13, MARB[1], -.4, .08); cube(g, 7.6, 5.4, 3.5, (.3, 2.5, .05), front_door=.6, wins=3); cube(g, 4., 4., 2.9, (-1.3, 2.8, 3.6), wins=1, deep=.1); dome(g, 1.5, (-1.3, 2.8, 6.6)); [col(g, x, -1.9, .08, 2.9, .24) for x in (-3.4, -1.1, 1.7, 4.)]; g.box(8., .5, .3, MARB[2], (.3, -1.9, 2.98)); g.box(8.06, .56, .12, TEAM, (.3, -1.9, 3.08))
    [g.beam((-3.3+i*.8, -2.2, 3.34), (-3.3+i*.8, 0, 3.4), .06, WOOD) for i in range(10)]; [(g.ico(.4, LEAF[i % 3], (-3.4+i*.42, -1.2+.6*math.sin(i*1.7), 3.5), (1.2, 1.1, .5), .22, 0), i % 3 == 0 and grapes(g, -3.4+i*.42, -1.6+.4*math.sin(i*1.7), 3.2, 1.2)) for i in range(18)]
    for x, y, r in ((-2.9, -4.7, .1), (1.7, -4.9, -.08)):
        table(g, x, y, 2.9, 1.15, 1.2, r); bench(g, x+.08, y-1.05, 2.7, r); bench(g, x-.08, y+1.05, 2.7, r); [cup(g, x-1.+.5*i, y+(-.28 if i % 2 else .25), 1.2) for i in range(5)]
    pot(g, 2.7, -4.8, 1.2, .5); [g.ico(.1, ('#6d7a3a', '#4a2240')[i % 2], (-3.5+.14*(i % 3), -4.8+.12*(i//3), 1.26), sub=0) for i in range(6)]; olive(g, 4.8, -4.4, .05, 1.12); [pot(g, x, y, .08, s, c) for x, y, s, c in ((-4.9, -1.2, 1.4, '#c8703f'), (-5.2, -2.3, 1.15, '#b8623a'), (4.9, -.6, 1.3, '#b8623a'), (5.1, -1.7, 1., '#c8703f'))]
    with g.at(.4, -2.7, .08): g.lathe([(.4, 0), (.2, .3), (.62, .9), (.7, 1.25)], 10, '#b8623a'); g.cyl(.62, .62, .04, 10, '#6a2438', (0, 0, 1.18)); ring_(g, 0, 1., .69, '#1d1612', .03, 0, 2*PI, 10) if False else None
    lantern(g, -3.4, -2.25, 2.1, 1.2); lantern(g, 4., -2.25, 2.1, 1.2); SMOKE.append((g.m @ Vector((3.2, 3.6, 4.6)))[:]); g.box(.8, .8, 1.1, WHITE[1], (3.2, 3.6, 3.5))

NAMES = ('Bakery', 'Brewery', 'Weaver', 'Tavern')
GERMAN_GOODS = dict(zip(NAMES, (g_bakery, g_brewery, g_weaver, g_tavern))); GREEK_GOODS = dict(zip(NAMES, (h_bakery, h_brewery, h_weaver, h_tavern)))
def goods(): return {**{'German'+k: build(f, 'German'+k) for k, f in GERMAN_GOODS.items()}, **{'Greek'+k: build(f, 'Greek'+k) for k, f in GREEK_GOODS.items()}}

# ---------- what people carry and hold, in the measures of a person of 1.75 m ----------
def load_bread(g):
    g.cyl(.24, .36, .5, 9, '#c79a5a', cap=False); g.cyl(.36, .38, .07, 9, '#a87a44', (0, 0, .46)); [loaf(g, .19*math.cos(a)*(i > 0), .19*math.sin(a)*(i > 0), .44+.07*(i % 2)+.06*(i == 0), .66, i % 2 == 1, a) for i, a in enumerate((0, .4, 1.7, 2.9, 4.1, 5.3))]
def load_ale(g):
    with g.at(0, 0, .02): g.lathe([(.17, 0), (.225, .18), (.225, .34), (.17, .52)], 9, lambda i, j: ('#8a5a30', '#7c4f29')[j % 2]); [g.cyl(.222, .222, .05, 9, '#3a302a', (0, 0, z), cap=False) for z in (.09, .38)]; g.cyl(.16, .16, .02, 9, '#b98d5c', (0, 0, .5))
def load_wine(g): g.lathe([(.05, 0), (.14, .1), (.21, .32), (.18, .48), (.075, .58), (.07, .72), (.11, .76)], 9, lambda i, j: '#2a1a14' if i == 2 and j % 2 else '#c8703f'); [g.beam((s*.07, 0, .7), (s*.18, 0, .5), .022, '#b8623a', 4) for s in (-1, 1)]
def load_cloth(g): # rolls over the shoulder, like the logs
    for y, z, c, d in ((-.13, 0, TEAM, '#7a2a20'), (.13, 0, '#d8c9a4', '#a89a78'), (0, .21, '#4c6076', '#33445a')): g.beam((-.56, y, z), (.56, y, z), .125, c, 8); [g.beam((s*.565, y, z), (s*.572, y, z), .085, d, 8) for s in (-1, 1)]; g.beam((-.18, y, z), (-.12, y, z), .132, '#c9b48a', 8)
def peel(g): g.beam((0, 0, -.4), (0, 0, .86), .032, '#c9a56a', 5); g.box(.36, .035, .46, '#b98d5c', (0, 0, .8), .84); g.box(.3, .04, .05, '#a87a4c', (0, 0, .78))
def paddle(g): g.beam((0, 0, -.32), (0, 0, 1.), .038, '#c9a56a', 5); g.box(.21, .045, .42, '#b98d5c', (0, 0, .82), .9)
def shears(g):
    for s in (-1, 1): g.face([(s*.012, .03, .1), (s*.012, -.05, .1), (0, -.01, .42)][::s], '#c3ccd2'); g.face([(s*.03, .035, .1), (s*.012, -.05, .1), (0, -.01, .42)][::-s], '#8d979f'); g.beam((s*.02, 0, .12), (s*.05, 0, -.04), .016, '#6d767d', 4)
    g.beam((-.05, 0, -.04), (0, 0, -.1), .016, '#6d767d', 4); g.beam((.05, 0, -.04), (0, 0, -.1), .016, '#6d767d', 4)
LOADS = dict(LoadBread=load_bread, LoadAle=load_ale, LoadWine=load_wine, LoadCloth=load_cloth, ToolPeel=peel, ToolPaddle=paddle, ToolShears=shears, Sheep=lambda g: sheep(g), SheepGrazing=lambda g: sheep(g, True))

# ---------- pictures for the display ----------
def i_bread(g): loaf(g, 0, 0, 0, 3.6); loaf(g, .5, -.95, 0, 2.7, True, .35)
def i_ale(g):
    n = 11; g.lathe([(1., 0), (1.05, .9), (.95, 1.9)], n, lambda i, j: ('#8a5a30', '#7c4f29', '#96693e')[j % 3]); [g.cyl(1.08, 1.08, .17, n, '#8f8a80', (0, 0, z), cap=False) for z in (.25, 1.4)]; [g.ico(r, '#efe6cf', (x, y, z), (1, 1, .8), .08, 1) for x, y, z, r in ((0, 0, 1.95, .8), (.5, -.4, 2.05, .46), (-.5, -.3, 2.1, .5), (.1, .5, 2.15, .5), (.75, -.75, 1.72, .28))]
    ring_(g, 1.25, .95, .5, '#8a5a30', .15, -1.5, 1.5, 7)
def i_wine(g):
    g.lathe([(.16, 0), (.42, .3), (.78, 1.1), (.7, 1.75), (.24, 2.15), (.2, 2.7), (.38, 2.85)], 11, lambda i, j: '#2a1a14' if i == 2 and j % 2 else '#c8703f'); [(g.beam((s*.24, 0, 2.6), (s*.62, 0, 2.45), .075, '#b8623a', 5), g.beam((s*.62, 0, 2.45), (s*.66, 0, 1.85), .075, '#b8623a', 5)) for s in (-1, 1)]
    grapes(g, 1., -.75, .95, 2.9); g.ico(.3, LEAF[1], (1., -.75, 1.35), (1.3, 1, .4), .2, 0)
def i_cloth(g):
    for k, c in enumerate((TEAM, '#d8c9a4', '#4c6076')): g.box(2.5, 1.7, .4, c, (0, .2, k*.42), .97); g.beam((-1.24, .2, k*.42+.2), (1.24, .2, k*.42+.2), .2, c, 7) if False else g.beam((-1.23, -.64, k*.42+.2), (1.23, -.64, k*.42+.2), .2, cmix(c, '#f1e6cc', .12), 7)
    g.beam((-1.2, .1, 1.6), (1.2, .3, 1.6), .38, '#8a7a4a', 10); [g.beam((s*1.21, .2+s*.1, 1.6), (s*1.22, .2+s*.1, 1.6), .26, '#6a5c36', 10) for s in (-1, 1)]; g.box(1.1, .5, .02, '#8a7a4a', (0, -.45, 1.29))
def i_ovens(g): dome_oven(g, 0, 0, BRICK[1], lambda i, j: BRICK[(i+j*2) % 3], STONE); loaf(g, -.75, -1.75, 0, 1.6); loaf(g, .7, -1.8, 0, 1.6)
def i_vats(g):
    tub(g, 0, 0, 1.3, 1.9, '#b98a45', level=.9, hoops=3); [g.ico(.2, '#efe2c2', (.7*math.cos(a), .7*math.sin(a), 1.76), (1.3, 1.2, .5), .1, 0) for a in (.2, 1.9, 3.3, 4.8)]
    with g.at(.2, 0, 1.2, ry=.4, rx=-.15): g.beam((0, 0, 0), (0, 0, 2.6), .1, '#c9a56a', 6)
def i_looms(g): loom(g, 0, 0, TEAM, .55)
def i_minstrels(g): # a lute
    with g.at(0, 0, .2, ry=.5):
        with g.at(0, 0, 1.): g.lathe([(.05, -1.05), (.62, -.85), (.9, -.3), (.8, .25), (.42, .85), (.14, 1.2)], 12, lambda i, j: ('#8a5630', '#a06a3c')[j % 2]); g.poly([(.86*math.sin(a)*(1 if math.cos(a) < 0 else 1-.45*math.cos(a)), -.12+.98*math.cos(a)*(1.12 if math.cos(a) > 0 else .9)) for a in [i*PI/8 for i in range(16)]], '#d8b070', lambda a, b: (a, -.9, b))
        g.cyl(.2, .2, .02, 10, '#2a1a12', (0, 0, 0)) if False else g.poly([(.2*math.cos(a), .1+.2*math.sin(a)) for a in [i*PI/5 for i in range(10)]], '#2a1a12', lambda a, b: (a, -.93, 1.+b)); g.box(.24, .16, 1.75, '#5d3a22', (0, -.62, 1.95)); g.box(.3, .2, .6, '#4a2e1c', (0, -.45, 3.55), .8); g.box(.5, .1, .1, '#4a2e1c', (0, -.93, .4)); [g.beam((x, -.97, .45), (x*.75, -.76, 3.6), .014, '#efe6cf', 4) for x in (-.09, -.03, .03, .09)]; [g.beam((s*.1, -.5, 3.7+.16*k), (s*.34, -.5, 3.7+.16*k), .035, '#d8b070', 4) for s in (-1, 1) for k in range(3)]
def i_grief(g):
    g.ico(1.2, '#5f5140', (0, 0, 0), (1.15, 1.35, .42), .14, 1, '#4a4a32'); g.box(.22, .18, 2.3, '#6a4e36', (0, .8, 0)); g.box(1.35, .2, .22, '#6a4e36', (0, .78, 1.45)); [g.ico(.17, ('#6f7a4c', '#8a8f5c', '#c9bfa8')[i % 3], (.42*math.cos(a), .62, 1.52+.42*math.sin(a)), sub=0) for i, a in enumerate([k*PI/6 for k in range(12)])]
    with g.mat(emit=1.6): g.ico(.12, '#ffc060', (.75, -.75, .68), (1, 1, 1.7), .05, 0)
    g.cyl(.13, .12, .42, 7, '#d8ccb0', (.75, -.75, .2))
def face(k):
    """A mask of wood, from angry (1) to cheerful (5)."""
    skin = ('#8a4a36', '#94664a', '#b08a56', '#c79a4a', '#dcae48')[k-1]; dark = '#2a1a12'
    def f(g):
        with g.at(0, 0, 1.3, rx=PI/2):
            g.lathe([(1.3, -.18), (1.3, .02), (1.06, .22), (.02, .36)], 18, skin); g.lathe([(1.42, -.2), (1.42, .1), (1.28, .12)], 18, cmix(skin, dark, .45))
        def at(x, z): return (x, -.40+.12*(x*x+z*z), 1.3+z)
        for s in (-1, 1):
            if k == 5: [g.beam(at(s*.45+.2*math.cos(a), .22+.2*math.sin(a)), at(s*.45+.2*math.cos(b), .22+.2*math.sin(b)), .075, dark, 5) for a, b in ((q*PI/4, (q+1)*PI/4) for q in range(4))]
            else: g.ico(.17, dark, at(s*.45, .24), (1, .45, 1.15 if k != 2 else .85), .02, 1)
            up = (-.2, .1, .02, .05, .1)[k-1]; g.beam(at(s*.22, .56+(up if k == 1 else up*.5 if k > 2 else .16)), at(s*.68, .6 if k == 1 else .56-(.1 if k == 2 else -.02)), .06, dark, 5)
        bend = (-.34, -.2, .03, .24, .4)[k-1]; w = (.5, .42, .4, .5, .62)[k-1]; P = [at(-w+2*w*i/8, -.42+(0 if k > 2 else -.12)-bend*(1-(2*i/8-1)**2)+bend*.45) for i in range(9)]; [g.beam(a, b, .085, dark, 5) for a, b in zip(P, P[1:])]
        if k == 5: Q = [at(-w+2*w*i/8, -.36+bend*.45) for i in range(9)]; g.face([(x, y-.03, z) for x, y, z in P[1:-1]]+[(Q[7][0], Q[7][1]-.03, Q[7][2]), (Q[1][0], Q[1][1]-.03, Q[1][2])], '#5a1f1a')
        if k == 1: g.beam(at(-.12, .36), at(-.06, .56), .035, dark, 4); g.beam(at(.12, .36), at(.06, .56), .035, dark, 4)
    return f
ICONS = {**dict(bread=i_bread, ale=i_ale, wine=i_wine, cloth=i_cloth, ovens=i_ovens, vats=i_vats, looms=i_looms, minstrels=i_minstrels, grief=i_grief), **{'mood%d' % k: face(k) for k in range(1, 6)}}

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--')+1]; reset(); look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7); W = 17; n = 4; ONE = sys.argv[-1] if len(sys.argv) > sys.argv.index('--')+2 else ''
    def person_(g): g.box(.9, .5, 1.3, '#8a7a5c', (0, 0, 1.2), .8); g.box(.7, .4, 1.2, '#4a3a2e', (0, 0, 0)); g.ico(.34, '#dba883', (0, 0, 2.55), sub=1)
    import re; spots = re.findall(r'\["(\w+)"\] = new\[\] \{(.*?)\},\n', open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Scripts', 'Runtime', 'Entities', 'ShopPlaces.cs')).read()); spots = {k: [(-float(a), -float(b)) for a, b in re.findall(r'\(At\(([-.\d]+)f?, ([-.\d]+)f?\)', v)] for k, v in spots}
    S = {**{'German'+k: f for k, f in GERMAN_GOODS.items()}, **{'Greek'+k: f for k, f in GREEK_GOODS.items()}}; S = {k: f for k, f in S.items() if ONE in k}; n = min(n, len(S))
    for i, (k, f) in enumerate(S.items()):
        def whole(g): f(g); [g.at(x, y).__enter__() and None for x, y in ()]; [person_at(g, x, y) for x, y in spots.get(k, ())]; ('Weaver' in k) and sheep_at(g)
        def person_at(g, x, y):
            with g.at(x, y, 0): person_(g)
        def sheep_at(g):
            with g.at(-3.4, -4.1, 0, rz=PI/2): sheep(g, False, 1.25)
        o = build(whole, k); bpy.context.scene.collection.objects.link(o); o.location = ((i % n)*W, -(i//n)*W*1.2, 0); print('MODEL', k, sum(len(p.vertices)-2 for p in build(f, k+'x').data.polygons), [round(v, 1) for v in o.dimensions])
    rows = (len(S)+n-1)//n; s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 48; s.cycles.use_denoising = True; s.render.resolution_x = 1900; s.render.resolution_y = int(1900*rows/n*1.05); s.view_settings.view_transform = 'Standard'
    bpy.ops.mesh.primitive_plane_add(size=900, location=(0, 0, -.02)); pl = bpy.context.object; m = bpy.data.materials.new('gr'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.12, .15, .07, 1); pl.data.materials.append(m)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); s.collection.objects.link(cam); s.camera = cam; v = Vector((.35, -1, .95)).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); c = Vector(((n-1)*W/2, -(rows-1)*W*1.2/2, 2.4)); cam.location = c+v*400; cd.clip_end = 1200; cd.ortho_scale = n*W*1.03; s.render.resolution_y = int(1900*rows/n*(1.05 if n > 2 else .62)); s.render.filepath = out; bpy.ops.render.render(write_still=True)
