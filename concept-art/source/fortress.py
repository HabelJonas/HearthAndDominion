"""Walls, gates, towers and castles of both peoples. A wall piece runs along x and is 6 m long, its walk is WALK m high; both ends stand on a round post, so that corners at any angle are closed.
Germans: field stone, timber hoardings and steep roofs. Greeks: pale squared limestone on huge old blocks, tiled copings, bronze and columns."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import hd_ships, hd_world
if __name__ == '__main__': hd_ships.person = hd_world.person = hd_world.smoke = hd_ships.smoke = lambda *a, **k: None
from civ_buildings import *
WALK, OVER, TOP = 5., 7.2, 9.6 # the walk on a wall, above a gate, and on a tower
LIME = ('#e6d9bb', '#d9caa8', '#efe5cc'); CYC = ('#bba784', '#a99573', '#cab896'); LOG = ('#9a6a3e', '#8a5c34', '#ab7a48', '#7d5230'); EARTH = ('#7a6242', '#6d583a', '#86a04e'); BRONZ = ('#c98f4a', '#b07a3a', '#dba65e'); SLIT = '#231b17'; MOSS = ('#6f8f45', '#5d7d3b', '#83a352')

# ---------- shared parts ----------
def both(f): [f(s) for s in (-1, 1)]
def sides(g, L, y0, y1, z0, z1, c, n=3, x=0):
    """The two long faces of a wall, from y0 at the bottom to y1 at the top."""
    for s in (-1, 1):
        for i in range(n): a, b = x-L/2+L*i/n, x-L/2+L*(i+1)/n; g.face([(a, s*y0, z0), (b, s*y0, z0), (b, s*y1, z1), (a, s*y1, z1)][::-s], g.r.choice(c))
def stones(g, L, y0, y1, z0, z1, c, n=9, x=0, big=1.):
    """Single stones that stand out a little."""
    for s in (-1, 1):
        for i in range(n):
            t = g.r.random(); z = lerp(z0, z1, t); w = g.r.uniform(.55, 1.05)*big; g.box(w, .22, g.r.uniform(.3, .46)*big, g.r.choice(c), (x+lerp(-L/2+w/2, L/2-w/2, (i+g.r.random())/n), s*(lerp(y0, y1, t)-.02), z), .92)
def slit(g, x, y, z, rz=0, h=1.1, c=STONE[1]):
    with g.at(x, y, z, rz=rz): g.box(.5, .1, h+.3, c, (0, 0, -.15)); g.box(.15, .16, h, SLIT)
def torch(g, x, y, z, rz=0):
    with g.at(x, y, z, rz=rz):
        g.beam((0, .05, -.5), (0, -.4, 0), .06, IRONC, 5); g.lathe([(.08, -.05), (.17, .2)], 6, '#4a3626', (0, -.42, 0))
        with g.mat(emit=1.5): g.ico(.2, '#ffa63c', (0, -.42, .36), (1, 1, 1.5), .15, 1)
IRONC = '#4a4f55'
def hang(g, x, y, z, w=1.2, h=2.6, rz=0, sign=None):
    """A long banner on a wall."""
    with g.at(x, y, z, rz=rz):
        g.beam((-w/2-.15, -.1, 0), (w/2+.15, -.1, 0), .05, GOLD, 5); P = [(-w/2, 0), (w/2, 0), (w/2, -h*.82), (0, -h), (-w/2, -h*.82)]; g.face([(a, -.1, b) for a, b in P][::-1], TEAM)
        if sign == 'cross': g.box(.14, .05, h*.5, '#f4ead2', (0, -.12, -h*.7)); g.box(w*.6, .05, .14, '#f4ead2', (0, -.12, -h*.38))
        elif sign == 'sun': [g.beam((0, -.13, -h*.42), (w*.36*math.cos(a), -.13, -h*.42+w*.36*math.sin(a)), .035, GOLD, 4) for a in [k*PI/4 for k in range(8)]]; g.box(w*.3, .05, w*.3, GOLD, (0, -.12, -h*.42-w*.15))
        elif sign == 'key': [g.box(w*.8, .05, .1, GOLD, (0, -.12, q)) for q in (-h*.16, -h*.68)]
def ringzinnen(g, r, z, c, n=10, h=.85, w=.5, low=.45):
    """A round parapet with battlements."""
    for i in range(n):
        a, b = 2*PI*i/n, 2*PI*(i+1)/n; m = (a+b)/2; L = 2*r*math.sin(PI/n)
        with g.at(r*math.cos(m)*.96, r*math.sin(m)*.96, z, rz=m+PI/2): g.box(L*1.04, w, low, c[i % len(c)]); g.box(L*.58, w, h, c[(i+1) % len(c)], (0, 0, low-.02)); g.box(L*.66, w*1.15, .14, c[(i+2) % len(c)], (0, 0, low+h-.04))
def zinne4(g, w, z, c, h=.85, low=.45, t=.5, n=3, cap=None, d=None):
    """A square parapet with battlements and corner stones."""
    d = d or w
    for a, b, q in ((w, d, 0), (w, d, PI), (d, w, PI/2), (d, w, -PI/2)):
        with g.at(rz=q):
            y = -b/2+t/2; g.box(a, t, low, c[1 % len(c)], (0, y, z))
            for i in range(n): x = (i-(n-1)/2)*(a-t)/(n) if n > 1 else 0; g.box((a-t)/n*.5, t, h, c[i % len(c)], (x, y, z+low-.02)); g.box((a-t)/n*.5+.12, t+.12, .14, cap or c[2 % len(c)], (x, y, z+low+h-.04))
    for sx in (-1, 1):
        for sy in (-1, 1): g.box(t*1.25, t*1.25, low+h, c[0], (sx*(w/2-t/2), sy*(d/2-t/2), z)); g.box(t*1.25+.14, t*1.25+.14, .16, cap or c[2 % len(c)], (sx*(w/2-t/2), sy*(d/2-t/2), z+low+h-.02))
def shaft4(g, w0, w1, z1, c, plinth=None, rows=4, blocks=22, deep=4., d0=None):
    """A square tower shaft, course on course, a little narrower at the top."""
    d0 = d0 or w0; k = lambda z: lerp(1, w1/w0, z/z1); p = plinth or c; z = [-deep, 1.5]+[1.5+(z1-1.5)*(i+1)/rows for i in range(rows)]
    for i, (a, b) in enumerate(zip(z, z[1:])):
        e = .5 if i == 0 else 0; f = .3 if i == 0 else 0; wa, wb, da, db = w0*k(max(0, a))+e, w0*k(b)+f, d0*k(max(0, a))+e, d0*k(b)+f; q = p if i == 0 else c
        for r, A, B, C, D in ((0, wa, wb, da, db), (PI, wa, wb, da, db), (PI/2, da, db, wa, wb), (-PI/2, da, db, wa, wb)):
            with g.at(rz=r):
                for j in range(2): u, v = (j-1)/2, j/2; g.face([(u*A, -C/2, a), (v*A, -C/2, a), (v*B, -D/2, b), (u*B, -D/2, b)], g.r.choice(q))
        if i == 0: g.face([(-wb/2, -db/2, b), (wb/2, -db/2, b), (wb/2, db/2, b), (-wb/2, db/2, b)], q[2 % len(q)])
    for i in range(blocks):
        t = g.r.random(); h = lerp(.2, z1-.8, t); r = g.r.randrange(4)*PI/2; W, D = (w0, d0) if r % PI < .1 else (d0, w0); m = g.r.uniform(.55, 1.05)
        with g.at(rz=r): g.box(m, .22, g.r.uniform(.3, .48), g.r.choice(p if h < 1.4 else c), (g.r.uniform(-.5, .5)*(W*k(h)-m-.7), -D*k(h)/2-(.13 if h < 1.4 else 0)+.02, h), .92)
    for sx in (-1, 1): # long and short stones at the corners
        for sy in (-1, 1): [g.box(.62 if (i+(sx > 0)) % 2 else .95, .95 if (i+(sx > 0)) % 2 else .62, .52, c[2 % len(c)], (sx*(w0*k(1.6+i*1.05)/2-.27), sy*(d0*k(1.6+i*1.05)/2-.27), 1.6+i*1.05), .97) for i in range(int((z1-2)/1.05))]
def floor4(g, w, z, c, d=None, n=6):
    d = d or w; [g.box(w/n-.03, d, .24, g.r.choice(c), ((i-(n-1)/2)*w/n, 0, z-.24)) for i in range(n)]
def arch(g, w, spring, top, high, y0, y1, c, vault, frame, n=8, dy=.16):
    """A wall with a round passage: straight up to spring, the arch up to top, stone above it up to high."""
    P = [(-w/2*math.cos(PI*i/n), spring+(top-spring)*math.sin(PI*i/n)) for i in range(n+1)]
    for y, s in ((y0, -1), (y1, 1)):
        for (a, b), (e, f) in zip(P, P[1:]): g.face([(a, y, b), (e, y, f), (e, y, high), (a, y, high)][::-s], g.r.choice(c))
        for i in range(n): # wedge stones around the arch
            t = PI*(i+.5)/n; q = 1.1; x, z = -w/2*math.cos(t), spring+(top-spring)*math.sin(t)
            with g.at(x, y+s*dy*.3, z, ry=t-PI/2): g.box(PI*w/2/n*1.02, dy*2.4, .62, frame[i % len(frame)], (0, 0, -.06), 1.06)
    Q = [(-w/2, -.2)]+P+[(w/2, -.2)]
    for (a, b), (e, f) in zip(Q, Q[1:]): g.face([(a, y0, b), (a, y1, b), (e, y1, f), (e, y0, f)], g.r.choice(vault))

def lion(g, x, y, z, s=1., rz=0, c=BRONZ):
    """A sitting lion of bronze with a great mane."""
    with g.at(x, y, z, rz=rz, sc=s), g.mat(metal=.35):
        g.ico(.62, c[0], (0, .5, .55), (.85, 1.1, .95), .04, 1); g.beam((0, .45, .75), (0, -.25, 1.35), .5, c[0], 8, .42); g.ico(.62, c[1], (0, -.3, 1.72), (1, .72, 1.08), .1, 1); g.ico(.38, c[2], (0, -.66, 1.8), (.95, .95, 1), .03, 1); g.box(.34, .34, .26, c[2], (0, -1., 1.58), .85); g.box(.14, .1, .1, SLIT, (0, -1.17, 1.74))
        for a in (-1, 1): g.beam((a*.27, -.42, 1.2), (a*.27, -.6, .1), .17, c[2], 6, .14); g.box(.32, .46, .17, c[2], (a*.27, -.7, 0)); g.ico(.36, c[0], (a*.46, .5, .4), (.7, 1.15, 1), .03, 1); g.box(.28, .6, .16, c[2], (a*.5, -.02, 0)); g.ico(.11, c[2], (a*.3, -.5, 2.18), sub=0); g.ico(.05, SLIT, (a*.16, -.99, 1.92), sub=0)
        g.beam((.1, 1.1, .2), (.55, 1.25, .5), .07, c[0], 5); g.ico(.13, c[1], (.6, 1.25, .58), sub=0)

# ================= Germans =================
def g_joint(g, x, k=1.):
    g.lathe([(2.05*k, -4), (1.98*k, 0), (1.78*k, 1.35), (1.66*k, 1.45), (1.6*k, WALK-.55), (1.84*k, WALK-.4), (1.84*k, WALK+.02*k)], 9, lambda i, j: STONE[(i*2+j*(3 if i % 2 else 1)) % len(STONE)], (x, 0, 0), PI/9)
def g_wallof(look):
    def f(g):
        g_joint(g, -3, 1.02); g_joint(g, 3); sides(g, 6, 1.95, 1.62, -4, 1.4, STONE, 4); [g.box(6, .2, .16, STONE[2], (0, s*1.55, 1.36)) for s in (-1, 1)]; sides(g, 6, 1.48, 1.4, 1.4, 3., STONE, 3); sides(g, 6, 1.4, 1.36, 3., WALK-.45, STONE, 4)
        stones(g, 5.4, 1.66, 1.62, .1, 1., STONE, 4, big=1.2); stones(g, 5.2, 1.46, 1.38, 1.7, 4., STONE, 7); [g.box(6, .42, .3, STONE[1], (0, s*1.42, WALK-.5)) for s in (-1, 1)] # the ledge under the parapet
        [g.box(.3, .5, .5, STONE[2], (x, s*1.5, WALK-.95), .8) for s in (-1, 1) for x in (-2.1, -.7, .7, 2.1)]; floor4(g, 6, WALK, ('#a89d90', '#b5ab9d', '#9b9184'), 2.6, 5)
        for s in (-1, 1):
            g.box(6, .38, .55, STONE[0], (0, s*1.44, WALK-.22))
            for i in range(4): x = -2.25+1.5*i; g.box(.88, .4, .82, STONE[(i+1) % 3], (x, s*1.44, WALK+.3)); g.box(1., .54, .14, STONE[2], (x, s*1.44, WALK+1.1)); g.box(.1, .44, .5, SLIT, (x, s*1.44, WALK+.46)) if i % 2 == (s > 0) else None
        if look == 0: [slit(g, x, s*1.42, 2.3, 0 if s < 0 else PI) for x in (-1.5, 1.5) for s in (-1, 1)]
        if look == 1:
            for s in (-1, 1): q = 0 if s < 0 else PI; hang(g, 0, s*1.62, WALK-.35, 1.3, 3., q, 'cross'); [torch(g, x, s*1.46, 3., q) for x in (-1.7, 1.7)]
        if look == 2:
            for s in (-1, 1):
                slit(g, .4*s, s*1.42, 2.4, 0 if s < 0 else PI)
                for i in range(9): t = i/8; g.ico(g.r.uniform(.35, .62)*(1.25-t*.5), g.r.choice(MOSS), (s*(-1.9+.55*math.sin(i*1.7)), s*(1.72-.28*t), .1+t*3.7), (1.15, .42, 1), .16, 1, '#48632f')
                for i in range(4): g.ico(.4, g.r.choice(MOSS), (s*(1.2+.45*i), s*1.8, .1), (1.2, .7, .7), .16, 1, '#48632f')
    return f
def log(g, x, y, h, r=.3, c=None, z=-1.6, n=6): g.lathe([(r, z), (r*.98, h-.62), (r*.9, h-.55), (.02, h)], n, lambda i, j: (c or g.r.choice(LOG)) if i < 2 else '#e2bd86', (x, y, 0), g.r.random())
def g_palisade(g, L=6., x0=0., posts=True):
    n = round(L/.5)
    for s in (-1, 1): g.face([(x0-L/2, s*1.35, -1.6), (x0+L/2, s*1.35, -1.6), (x0+L/2, s*.2, .55), (x0-L/2, s*.2, .55)][::-s], EARTH[0]); [g.ico(g.r.uniform(.24, .42), g.r.choice(EARTH), (x0+g.r.uniform(-L/2+.2, L/2-.2), s*g.r.uniform(.5, .95), .08), (1.3, 1, .7), .2, 0) for _ in range(5)]
    for i in range(n): log(g, x0-L/2+(i+.5)*L/n, g.r.uniform(-.05, .05), 3.7+g.r.uniform(-.22, .28), .27)
    for z in (1.25, 2.75): [g.beam((x0-L/2, s*.32, z), (x0+L/2, s*.32, z+g.r.uniform(-.05, .05)), .12, LOG[1], 6) for s in (-1, 1)]; [g.box(.1, .86, .34, '#cdb488', (x0+x, 0, z-.17)) for x in (-L*.3, 0, L*.3)]
    if posts: [(log(g, x0+x, 0, 4.35, .46*k, LOG[3], -1.8, 8), [g.cyl(.5*k, .5*k, .14, 8, IRONC, (x0+x, 0, z)) for z in (1.2, 3.1)]) for x, k in ((-L/2, 1.03), (L/2, 1.))]
    [g.beam((x0+x, s*1.15, 0), (x0+x, s*.3, 2.6), .12, LOG[2], 6) for x in (-L/4, L/4) for s in (-1, 1)]
def g_palisade_b(g): g_palisade(g); [shield(g, x, s*.42, 2.05, .62, 0 if s < 0 else PI) for x in (-1.5, 0, 1.5) for s in (-1, 1)]
def g_woodgate(g):
    for s in (-1, 1):
        with g.at(s*4.6, 0, 0):
            for i in range(6): [log(g, -1.3+i*.52, y, 6.1, .28) for y in (-1.9, 1.9)]; [log(g, x, -1.4+i*.56, 6.1, .28) for x in (-1.45, 1.45)]
            [g.box(3.7, 4.6, .22, LOG[1], (0, 0, z)) for z in (3.2, 5.7)]; [g.box(.32, .32, 3.4, LOG[3], (x, y, 5.9)) for x in (-1.5, 1.5) for y in (-1.95, 1.95)]; [g.box(3.5, .18, 1., TEAM if y < 0 else LOG[2], (0, y, 5.9)) for y in (-2.05, 2.05)]; [g.box(.18, 4., 1., LOG[2], (x, 0, 5.9)) for x in (-1.6, 1.6)]; g.hip(3.5, 4.5, 2.5, TEAM, (0, 0, 9.2), .5, 0); g.ico(.17, GOLD, (0, 0, 11.75), sub=0); shield(g, 0, -2.25, 4.1, .7); shield(g, 0, 2.25, 4.1, .7, PI)
        g.beam((s*2.95, -1.2, 0), (s*2.95, -1.2, 5.4), .3, LOG[3], 7); g.beam((s*2.95, 1.2, 0), (s*2.95, 1.2, 5.4), .3, LOG[3], 7); torch(g, s*2.95, -1.55, 3.3); torch(g, s*2.95, 1.55, 3.3, PI)
    [g.beam((-3.3, y, 5.), (3.3, y, 5.), .28, LOG[1], 7) for y in (-1.2, 1.2)]; floor4(g, 6.2, 5.5, LOG, 3., 9); [(g.box(6.2, .16, .95, LOG[2], (0, y, 5.5)), [g.lathe([(.16, 6.3), (.16, 6.7), (.01, 7.05)], 5, LOG[0], (x, y, 0)) for x in (-2.4, -1.2, 0, 1.2, 2.4)]) for y in (-1.45, 1.45)]; [shield(g, x, y+(-.12 if y < 0 else .12), 6., .52, 0 if y < 0 else PI) for x in (-1.9, 0, 1.9) for y in (-1.45, 1.45)]; [g.beam((-1.2+2.4*(i > 0), y, 4.9), (-1.7+3.4*(i > 0), y, 4.), .04, '#cdb488', 4) for i in (0, 1) for y in (-1.2, 1.2)]
def g_rtower(g, x, y, r, h, spire, flagged=False, c=STONE, wins=True, deep=4.):
    """A round tower with a crown of timber and a steep roof."""
    with g.at(x, y, 0):
        z = [-deep, .2, 1.5]+[1.5+(h-1.5)*(i+1)/4 for i in range(4)]; R = [r*1.16, r*1.13, r*1.03]+[r*(1-.012*i) for i in range(1, 5)]; g.lathe(list(zip(R, z)), 11, lambda i, j: c[(i*3+j*2+(i*j) % 2) % len(c)]); [g.lathe([(r*1.04, 1.45), (r*1.09, 1.55), (r*1.04, 1.7)], 11, c[2])]
        for i in range(12): a = g.r.random()*6.28; q = g.r.uniform(1.9, h-1); _stone(g, a, r, q, c)
        g.lathe([(r*.98, h-.7), (r*1.2, h-.05), (r*1.2, h+.1)], 11, c[1]); g.lathe([(r*1.17, h+.1), (r*1.17, h+1.7)], 11, lambda i, j: PLASTER[j % 3]); [_post(g, 2*PI*i/11, r*1.17, h+.1, 1.6) for i in range(11)]; g.lathe([(r*1.22, h+.1), (r*1.22, h+.3)], 11, TIM); g.lathe([(r*1.2, h+1.55), (r*1.2, h+1.75)], 11, TIM)
        for i in range(0, 11, 2):
            a = 2*PI*(i+.5)/11
            with g.at(rz=a), g.mat(emit=.9): g.box(.42, .12, .62, AMBER, (0, -r*1.14, h+.6))
        g.lathe([(r*1.5, h+1.55), (r*1.02, h+1.75+spire*.3), (r*.42, h+1.75+spire*.7), (.03, h+1.75+spire)], 11, TEAM); top = h+1.75+spire; g.ico(.18, GOLD, (0, 0, top), sub=0)
        if wins: [slit(g, math.sin(a)*r*1., -math.cos(a)*r*1., q, a, 1.1, c[1]) for a, q in ((0, h*.62), (PI, h*.62), (PI/2, h*.45), (-PI/2, h*.45))]
        if flagged: g.beam((0, 0, top), (0, 0, top+2.4), .07, TIM); flag(g, 0, top+1.9, 2.5, 1., TEAM, '#f2a63b')
def _stone(g, a, r, z, c):
    with g.at(rz=a): g.box(g.r.uniform(.5, .85), .24, g.r.uniform(.3, .45), g.r.choice(c), (0, -r*.96, z), .92)
def _post(g, a, r, z, h):
    with g.at(rz=a): g.box(.16, .14, h, TIM, (0, -r*.99, z))
def g_gate(g):
    for s in (-1, 1): g_rtower(g, s*5., -.9, 2.1, 9.4, 5.2, s > 0); g.box(4.2, 5., 11.2, STONE[1], (s*5., .6, -4), .985); g.box(4.5, 5.3, .3, STONE[2], (s*5., .6, 7.05)); stones(g, 3.4, 3.15, 3.1, .3, 6.2, STONE, 6, x=s*5.)
    [(g.box(.5, 5., 8., STONE[(s > 0)+0], (s*3.05, .35, -4), 1.), g.box(.7, 5.2, .24, STONE[2], (s*3.05, .35, 3.0))) for s in (-1, 1)]
    arch(g, 5.7, 3., 4.75, OVER-.3, -2.15, 2.85, STONE, ('#8f8578', '#857b6f', '#9a9083'), (STONE[2], '#c9bda9')); g.box(6.2, 5.5, .34, STONE[2], (0, .35, OVER-.4)); floor4(g, 6.4, OVER, ('#a89d90', '#b5ab9d', '#9b9184'), 5., 6)
    for y, s in ((-2.3, -1), (3., 1)):
        g.box(6.2, .42, .5, STONE[0], (0, y, OVER-.1)); [(g.box(.86, .44, .85, STONE[i % 3], (-2.1+1.4*i, y, OVER+.36)), g.box(1., .58, .15, STONE[2], (-2.1+1.4*i, y, OVER+1.18))) for i in range(4)]; [g.box(.32, .55, .55, STONE[1], (x, y+.2*-s, OVER-.62), .8) for x in (-2.4, -1.2, 0, 1.2, 2.4)]
    with g.at(0, -2.42, 5.55): # the arms of the house above the arch
        P = [(-.75, 1.05), (.75, 1.05), (.75, .3), (0, -.55), (-.75, .3)]; g.poly([(a*1.2, b*1.2-.02) for a, b in P][::-1], GOLD, lambda a, b: (a, -.02, b)); g.poly(P[::-1], TEAM, lambda a, b: (a, -.1, b)); g.box(.2, .06, 1.2, '#f4ead2', (0, -.13, -.25)); g.box(1.2, .06, .2, '#f4ead2', (0, -.13, .42))
    for s in (-1, 1): hang(g, s*5., -3.12, 6.6, 1.3, 3.6, 0, 'cross'); torch(g, s*3.15, -2.3, 3.6); torch(g, s*3.15, 3., 3.6, PI); hang(g, s*5., 3.16, 6.4, 1.3, 3.2, PI, 'cross')
    [g.box(5.6, 1.3, .3, g.r.choice(STONE), (0, y, -.22)) for y in (-1.6, -.2, 1.2, 2.5)]
def g_towerbase(g, w=5.6, z=8.1): shaft4(g, w, w*.93, z, STONE, rows=4); [slit(g, math.sin(a)*w*.475, -math.cos(a)*w*.475, q, a) for a in (0, PI/2, PI, -PI/2) for q in (2.6, 5.4)]
def g_arrowtower(g):
    g_towerbase(g); W = 6.5; z = 8.
    for s in (-1, 1): [g.beam((s*2.55, y, z-1.5), (s*3.15, y, z), .16, TIM) for y in (-2.1, 0, 2.1)]; [g.beam((x, s*2.55, z-1.5), (x, s*3.15, z), .16, TIM) for x in (-2.1, 0, 2.1)]
    g.box(W+.2, W+.2, .3, TIM, (0, 0, z)); g.box(W, W, 2.7, PLASTER[1], (0, 0, z+.3))
    for r in range(4):
        with g.at(rz=r*PI/2):
            y = -W/2-.04; [g.box(.24, .14, 2.7, TIM, (x, y, z+.3)) for x in (-W/2+.12, -1.1, 1.1, W/2-.12)]; g.box(W, .14, .2, TIM, (0, y, z+1.55)); g.box(W+.1, .2, .26, TIM, (0, y, z+2.8)); [g.beam((s*3., y, z+.4), (s*1.25, y, z+1.5), .1, TIM) for s in (-1, 1)]; win(g, 0, y+.04, z+1.75, .75, .85); [(g.box(.5, .1, .85, TIM, (s*2.1, y, z+1.75)), g.box(.16, .16, .75, SLIT, (s*2.1, y, z+1.8))) for s in (-1, 1)]; g.box(1.5, .08, 1.3, TEAM, (0, y-.03, z+.32))
    g.lathe([(5.25, z+2.7), (3.5, z+4.7), (1.5, z+7.4), (.04, z+9.4)], 4, TEAM, (0, 0, 0), PI/4); g.lathe([(5.27, z+2.6), (5.27, z+2.75)], 4, '#4a3426', (0, 0, 0), PI/4); g.ico(.22, GOLD, (0, 0, z+9.4), sub=0); g.beam((0, 0, z+9.4), (0, 0, z+11.9), .07, TIM); flag(g, 0, z+11.3, 2.8, 1.1, TEAM, '#f2a63b')
    for r in range(4):
        with g.at(rz=r*PI/2): g.box(1.2, 1.5, .95, PLASTER[0], (0, -2.35, z+3.5)); win(g, 0, -3.12, z+3.7, .5, .55); g.hip(1.3, 1.8, 1.1, TEAM, (0, -2.4, z+4.45), .22)
def g_ballistatower(g):
    r = 2.95; z = TOP-.1; g.lathe([(r*1.14, -4), (r*1.1, .2), (r*1.02, 1.5)]+[(r*(1-.012*i), 1.5+(z-2.6)*(i+1)/4) for i in range(4)], 12, lambda i, j: STONE[(i*3+j*2+(i*j) % 2) % len(STONE)]); g.lathe([(r*1.04, 1.4), (r*1.1, 1.55), (r*1.04, 1.7)], 12, STONE[2]); [_stone(g, g.r.random()*6.28, r, g.r.uniform(2, z-2), STONE) for _ in range(20)]
    g.lathe([(r*.96, z-1.5), (r*1.17, z-.6), (r*1.17, z)], 12, lambda i, j: STONE[(i+j) % 3]); [_corbel(g, 2*PI*(i+.5)/12, r*1.08, z-1.35) for i in range(12)]; g.cyl(r*1.12, r*1.12, .1, 12, '#b5ab9d', (0, 0, z-.02)); ringzinnen(g, r*1.17, z-.05, STONE, 12)
    for i, a in enumerate((0, PI/2, PI, -PI/2)): slit(g, math.sin(a)*r*.99, -math.cos(a)*r*.99, 3., a); hang(g, math.sin(a)*(r+.45), -math.cos(a)*(r+.45), z-.7, 1.35, 3.4, a, 'cross'); torch(g, math.sin(a+.6)*r*1.17, -math.cos(a+.6)*r*1.17, z+.2, a+.6)
def _corbel(g, a, r, z):
    with g.at(rz=a): g.box(.4, .6, .75, STONE[2], (0, -r+.05, z), .85)
def g_catapulttower(g):
    w = 6.3; z = TOP-.6; shaft4(g, w, w*.96, z-.9, STONE, rows=4, blocks=30)
    for sx in (-1, 1):
        for sy in (-1, 1): g.box(1.5, 1.5, 9, STONE[1], (sx*2.9, sy*2.9, -4), .82); g.hip(1.35, 1.35, .7, STONE[2], (sx*2.9, sy*2.9, 5.), .04)
    for r in range(4):
        with g.at(rz=r*PI/2): [g.beam((x, -3., z-1.9), (x, -3.75, z-.35), .17, TIM) for x in (-2.4, -.8, .8, 2.4)]; slit(g, 0, -3.1, 3.2); slit(g, 0, -3.06, 6.2)
    g.box(7.9, 7.9, .3, TIM, (0, 0, z-.4)); floor4(g, 7.8, z, LOG, 7.8, 10); hang(g, 0, -4.02, z+.7, 1.7, 3.2, 0, 'cross'); hang(g, 0, 4.02, z+.7, 1.7, 3.2, PI, 'cross')
    for r in range(4):
        with g.at(rz=r*PI/2): g.box(7.8, .2, 1., LOG[2], (0, -3.85, z)); [g.box(.24, .3, 1.7, TIM, (x, -3.85, z)) for x in (-3.8, -1.9, 1.9, 3.8)]; g.box(2.2, .24, .75, LOG[0], (-2.85, -3.85, z+1.)); g.box(2.2, .24, .75, LOG[1], (2.85, -3.85, z+1.))
    for x, y in ((2.7, 2.7), (3., 1.9), (2.2, 3.1)): g.ico(.42, '#a7a5a8', (x, y, z+.35), sub=1, shade='#77757c')
    g.ico(.4, '#a7a5a8', (2.65, 2.55, z+.95), sub=1, shade='#77757c')
def pan(g, x, y, z, s=1.):
    g.lathe([(.35*s, 0), (.8*s, .3*s), (.95*s, .85*s), (.85*s, .95*s)], 9, '#3b3f44', (x, y, z))
    with g.mat(emit=1.1): g.cyl(.82*s, .82*s, .06, 9, '#ff8a2c', (x, y, z+.86*s))
def g_firetower(g):
    g_towerbase(g, 5.6, 8.2); z = TOP-.5; SMOKE.append((0., 0., z+2.6))
    for r in range(4):
        with g.at(rz=r*PI/2):
            [g.beam((x, -2.55, z-2.2), (x, -3.55, z-.4), .16, TIM) for x in (-2.2, 0, 2.2)]; g.box(7.2, .16, 1.25, '#3f3029', (0, -3.6, z-.1)); [g.box(.2, .26, 1.6, TIM, (x, -3.62, z-.2)) for x in (-3.5, -1.2, 1.2, 3.5)]; g.box(7.4, .3, .2, IRONC, (0, -3.62, z+1.1)); [g.box(.7, .1, .8, SLIT, (x, -3.7, z+.1)) for x in (-2.3, 2.3)]
            pan(g, 0, -3.95, z-.15, .62); [g.beam((s*.5, -3.95, z+.35), (s*.5, -3.5, z+1.1), .035, IRONC, 4) for s in (-1, 1)]
            with g.mat(emit=.8): g.face([(-.25, -2.72, 1.6), (.3, -2.72, 1.2), (.2, -2.75, z-2.4), (-.2, -2.75, z-2.2)], '#e8662a')
    floor4(g, 7.1, z, ('#4a3a30', '#54433a', '#3f322a'), 7.1, 8); [g.box(.34, .34, 3.2, TIM, (x, y, z)) for x in (-3., 3.) for y in (-3., 3.)]; [pole(g, 3., 3., z+3., 2.6, 2.4, 1.)]; [(g.box(.7, .7, .5, IRONC, (x, y, z+3.1)), torch(g, x, y-.1, z+3.5)) for x, y in ((-3., -3.), (3., -3.), (-3., 3.))]
def g_hall(g, w, d, floors, at, rz=0, roof=1.05):
    fach(g, w, d, floors, at, rz, fh=2.9, front_door=None, pitch=roof, over=.7)
def g_castle(g):
    """The Kaiserburg: a ring of walls with four round towers, a gatehouse, a great hall and the keep high above all."""
    slab(g, 24.6, 24.6, STONE[1], 0, .15, 4.); R = 10.6; h = 6.4
    for a, b in (((-R, R), (R, R)), ((-R, -R), (-R, R)), ((R, -R), (R, R)), ((-R, -R), (-3.4, -R)), ((3.4, -R), (R, -R))):
        L = math.dist(a, b); m = ((a[0]+b[0])/2, (a[1]+b[1])/2)
        with g.at(*m, 0, rz=math.atan2(b[1]-a[1], b[0]-a[0])):
            sides(g, L, 1.5, 1.2, -4, 1.4, STONE, max(2, int(L/2.4))); sides(g, L, 1.1, 1.05, 1.4, h, STONE, max(2, int(L/3))); stones(g, L-3, 1.12, 1.08, 1.8, h-1, STONE, int(L*.8)); g.box(L, 2.9, .3, STONE[2], (0, 0, h-.3)); zinnen(g, -L/2+1, -1.25, L/2-1, -1.25, h, STONE, .4); zinnen(g, -L/2+1, 1.25, L/2-1, 1.25, h, STONE, .4)
    for x, y, r, H, f in ((-R, -R, 2.5, 9., 1), (R, -R, 2.5, 9., 0), (R, R, 2.7, 11.5, 1), (-R, R, 2.3, 8.6, 0)): g_rtower(g, x, y, r, H, 6., f)
    with g.at(0, -R-.2, 0): # the gate
        arch(g, 3.6, 2.7, 4.3, 8.6, -1.9, 1.9, STONE, ('#5c4a3c', '#6b5646'), (STONE[2], '#c9bda9'), 8); [g.box(1.7, 3.8, 12.6, STONE[s > 0], (s*2.6, 0, -4)) for s in (-1, 1)]; g.box(7., 4., .3, STONE[2], (0, 0, 8.5)); g.box(3.5, .3, 4., '#4a3626', (0, .6, 0)); [g.beam((x, .4, 0), (x, .4, 3.9), .06, IRONC, 4) for x in (-1.2, -.6, 0, .6, 1.2)]; [g.beam((-1.7, .4, q), (1.7, .4, q), .06, IRONC, 4) for q in (.8, 1.6, 2.4, 3.2)]
        fach(g, 7.4, 4.4, 1, (0, 0, 8.8), stone=False, fh=2.6, front_door=None, deep=.1, pitch=1., over=.5); [g_turret(g, s*3.5, -1.8, 5.4, 6.8) for s in (-1, 1)]; hang(g, 0, -2.05, 8.2, 1.7, 2.9, 0, 'cross'); [torch(g, s*2.2, -1.95, 3.4) for s in (-1, 1)]
    with g.at(2.6, 3.4, 0): # the keep
        w = 6.4; shaft4(g, w, w*.94, 18., STONE, rows=6, blocks=46); g.box(w+.9, w+.9, .5, STONE[2], (0, 0, 17.6)); [_c4(g, r, w, 16.9) for r in range(4)]; zinne4(g, w+1., 18.1, STONE, n=4); [arch_win(g, math.sin(a)*w*.48, -math.cos(a)*w*.48, q, .8, 1.9, a) for a in (0, PI/2, PI, -PI/2) for q in (7.6, 11.4, 15.)]
        [g_turret(g, sx*3.3, sy*3.3, 15.6, 5.2) for sx in (-1, 1) for sy in (-1, 1)]; g.box(4.2, 4.2, 2.6, STONE[0], (0, 0, 18.1)); g.lathe([(3.7, 20.7), (2.2, 22.6), (.05, 27)], 4, TEAM, (0, 0, 0), PI/4); g.ico(.24, GOLD, (0, 0, 27), sub=0); g.beam((0, 0, 27), (0, 0, 30.6), .09, TIM); flag(g, 0, 29.8, 4., 1.5, TEAM, '#f2a63b'); hang(g, 0, -w*.5-.02, 14.6, 2., 5., 0, 'cross'); hang(g, -w*.5-.02, 0, 14.6, 2., 5., -PI/2, 'cross')
    with g.at(-5.4, 3.6, 0): # the great hall
        g.box(6.8, 10.4, 7.4, STONE[0], (0, 0, 0), .99); g.box(7.2, 10.8, .3, STONE[2], (0, 0, 7.2)); [arch_win(g, s*3.42, y, 3.9, 1., 2.6, s*PI/2) for s in (-1, 1) for y in (-3.6, -1.2, 1.2, 3.6)]
        with g.at(0, 0, 7.5, rz=PI/2): g.gable(10.4, 6.8, 5.6, TEAM, (0, 0, 0), .55, STONE[1], .3)
        arch_win(g, 0, -5.25, 8., 1.1, 2.6); door(g, 0, -5.22, .2, 1.7, 2.8); [dormer2(g, s, y) for s in (-1, 1) for y in (-2.6, 1.2)]; [g.box(.8, .8, 3.4, BRICK[0], (1.4, y, 11.)) for y in (-3.4, 3.6)]; SMOKE.append((-4., 7.2, 14.8))
    with g.at(6.2, -3.6, 0): fach(g, 5.4, 4.6, 2, (0, 0, 0), PI/2, fh=2.6, front_door=0., pitch=.95, chim=1.2)
    with g.at(-2.2, -4.6, 0): g.cyl(1.1, 1.05, .9, 9, STONE[0], (0, 0, 0)); g.cyl(.8, .8, .1, 9, '#567f8c', (0, 0, .85)); [g.beam((s*.95, 0, .8), (s*.95, 0, 2.4), .08, TIM) for s in (-1, 1)]; g.hip(2.2, 1.6, .9, TEAM, (0, 0, 2.4), .2)
    [spruce(g, x, y, .1, q) for x, y, q in ((-8.4, -4.4, .9), (-8.2, -7.4, .7), (8.4, 7.6, .8))]; rack(g, 3.4, -7.6, .15, 0, 4); dummy(g, .9, -6.8, .15); hay(g, 8.2, -7.6, .1, .7); barrel(g, 6.4, -7.8, .15, 1.1); crate(g, 7., 1., .15, 1.1, .3)
def _c4(g, r, w, z):
    with g.at(rz=r*PI/2): [g.box(.45, .6, .8, STONE[1], (x, -w/2-.05, z), .8) for x in (-2.4, -1.2, 0, 1.2, 2.4)]
def g_turret(g, x, y, z, h, r=.95): # a small round turret that grows out of a corner
    with g.at(x, y, z): g.lathe([(.12, -1.5), (r*.75, -.6), (r, 0), (r*.97, h), (r*1.18, h+.15), (r*1.18, h+.4)], 8, lambda i, j: STONE[(i+j) % 3]); g.lathe([(r*1.45, h+.35), (r*.7, h+1.7), (.03, h+3.8)], 8, TEAM); g.ico(.12, GOLD, (0, 0, h+3.8), sub=0); slit(g, 0, -r*.97, h*.5, 0, .8)
def dormer2(g, s, y):
    with g.at(s*2.35, y, 8.6, rz=s*PI/2): g.box(1.4, 1.6, 1.5, PLASTER[0], (0, .3, 0)); win(g, 0, -.52, .35, .65, .8); g.hip(1.5, 2., 1.2, TEAM, (0, .3, 1.5), .22)

# ================= Greeks =================
def ashlar(g, L, y, z0, z1, c, rows, x=0, n=3, gap=.05):
    """Squared stone: long blocks, each course shifted against the one below."""
    h = (z1-z0)/rows
    for k in range(rows):
        cut = [-L/2]+[(-L/2+(i+(.5 if k % 2 else 1))*L/n) for i in range(n) if (i+(.5 if k % 2 else 1))*L/n < L-.2]+[L/2]
        for a, b in zip(cut, cut[1:]): g.box(b-a-gap, 2*(y+.02*(k % 2)), h-gap*.8, g.r.choice(c), (x+(a+b)/2, 0, z0+k*h))
def h_joint(g, x, k=1.):
    g.lathe([(2.05*k, -4), (2.*k, .1), (1.86*k, 1.5), (1.7*k, 1.55), (1.64*k, WALK-.5), (1.86*k, WALK-.35), (1.86*k, WALK+.02*k)], 8, lambda i, j: (CYC if i < 2 else LIME)[(i*2+j) % 3], (x, 0, 0), PI/8); g.lathe([(1.69*k, WALK-1.05), (1.69*k, WALK-.75)], 8, TEAM, (x, 0, 0), PI/8)
def meander(g, x0, x1, y, z, s, c=GOLD, h=.34): # a running key pattern
    n = max(1, round((x1-x0)/.75)); w = (x1-x0)/n; f = lambda a, b, u, v: g.box(abs(u-a)+.07, .06, abs(v-b)+.07, c, ((a+u)/2, y, min(b, v)))
    for i in range(n): x = x0+i*w; f(x, z, x, z+h); f(x, z+h, x+w*.62, z+h); f(x+w*.62, z+h*.35, x+w*.62, z+h); f(x+w*.3, z+h*.35, x+w*.62, z+h*.35)
def h_wallof(look):
    def f(g):
        h_joint(g, -3, 1.02); h_joint(g, 3)
        for s in (-1, 1): # huge old blocks at the foot
            for k in range(2):
                n = 3+k; x = -3
                for i in range(n): w = 6/n*g.r.uniform(.82, 1.18) if i < n-1 else 3-x; g.box(w-.07, .7, (5.05 if k == 0 else .74), g.r.choice(CYC), (x+w/2, s*(1.42-.12*k), -4.3 if k == 0 else .78), .985); x += w
        ashlar(g, 6, 1.42, 1.5, WALK-.55, LIME, 5, n=4); g.box(6, 2.6, 1.6, CYC[1], (0, 0, 0)); [g.box(6, .1, .34, TEAM, (0, s*1.44, WALK-1.08)) for s in (-1, 1)]; g.box(6, 3.3, .22, MARB[2], (0, 0, WALK-.55)); g.box(6, 3.5, .16, MARB[0], (0, 0, WALK-.34)); floor4(g, 6, WALK, ('#d8c9a8', '#e3d6b8', '#cfbf9c'), 2.6, 4)
        for s in (-1, 1):
            g.box(6, .36, .62, LIME[1], (0, s*1.45, WALK-.2))
            for i in range(3): x = -2+2*i; g.box(1.22, .4, .8, LIME[(i+1) % 3], (x, s*1.45, WALK+.4)); g.gable(1.3, .5, .3, TERRA, (x, s*1.45, WALK+1.2), .08, LIME[0], .1)
        if look == 0: [slit(g, x, s*1.45, 2.4, 0 if s < 0 else PI, 1., MARB[2]) for x in (-1.5, 1.5) for s in (-1, 1)]
        if look == 1:
            for s in (-1, 1): q = 0 if s < 0 else PI; hang(g, 0, s*1.66, WALK-.5, 1.4, 2.7, q, 'sun'); [round_shield(g, x, s*1.5, 3., .62, q) for x in (-1.75, 1.75)]
        if look == 2:
            for s in (-1, 1):
                q = 0 if s < 0 else PI; [torch(g, x, s*1.44, 3.1, q) for x in (-1.1, 1.1)]
                for i in range(7): t = i/6; g.ico(g.r.uniform(.3, .5)*(1.2-t*.5), g.r.choice(('#7d9a4c', '#93ad5c', '#6b8742')), (s*(1.7+.4*math.sin(i*2.1)), s*(1.62-.12*t), .2+t*2.9), (1.15, .42, 1), .16, 1, '#50682f')
                for i in range(5): g.ico(.12, '#8a4a63', (s*(1.7+g.r.uniform(-.5, .5)), s*1.85, .6+i*.6), sub=0)
    return f
def round_shield(g, x, y, z, r=.6, rz=0):
    with g.at(x, y, z, rz=rz, rx=PI/2):
        with g.mat(metal=.35): g.cyl(r, r*.94, .12, 12, BRONZ[0])
        g.cyl(r*.76, r*.66, .19, 12, TEAM); g.ico(r*.24, BRONZ[2], (0, 0, .19), sub=0)
def h_palisade(g, L=6., x0=0., posts=True):
    for s in (-1, 1): [g.box(L/4-.06, .5, 2.75, g.r.choice(CYC), (x0-L/2+(i+.5)*L/4, s*.42, -1.9), .97) for i in range(4)] # a low socle of field stones
    n = round(L/.46); [log(g, x0-L/2+(i+.5)*L/n, g.r.uniform(-.04, .04), 3.55+g.r.uniform(-.16, .2), .24, g.r.choice(('#b98d5c', '#a97d4c', '#c79c6a', '#9c7243'))) for i in range(n)]
    for z in (1.35, 2.7): [g.box(L, .16, .26, '#8a6238', (x0, s*.34, z)) for s in (-1, 1)]
    if posts:
        for x, k in ((-L/2, 1.03), (L/2, 1.)): g.box(1.05*k, 1.05*k, 5.9, WHITE[0], (x0+x, 0, -1.9), .94); g.box(1.2*k, 1.2*k, .2, MARB[2], (x0+x, 0, 3.98*k)); g.hip(1.05*k, 1.05*k, .55, TERRA, (x0+x, 0, 4.16*k), .1); g.box(1.06*k, 1.06*k, .24, TEAM, (x0+x, 0, 3.3))
def h_palisade_b(g): h_palisade(g); [round_shield(g, x, s*.42, 2., .62, 0 if s < 0 else PI) for x in (-1.5, 0, 1.5) for s in (-1, 1)]
def h_woodgate(g):
    for s in (-1, 1):
        with g.at(s*4.6, 0, 0):
            [g.box(3.3, 4., .95, g.r.choice(CYC), (0, 0, -2.+.96*k), .985) for k in range(3)]; g.box(3., 3.7, 5., WHITE[0], (0, 0, .9), .97); g.box(3.2, 3.9, .26, MARB[2], (0, 0, 5.8)); g.box(3.06, 3.76, .3, TEAM, (0, 0, 5.2)); [g.box(.3, .3, 2.1, '#8a6238', (x, y, 6.)) for x in (-1.3, 1.3) for y in (-1.6, 1.6)]; [g.box(2.9, .14, .8, '#b98d5c', (0, y, 6.)) for y in (-1.65, 1.65)]; g.hip(3., 3.7, 1.2, TERRA, (0, 0, 8.1), .4, 0); g.ico(.17, GOLD, (0, 0, 9.35), sub=0); win(g, 0, -1.86, 3., .6, .9, 0, WHITE[1], TEAM); round_shield(g, 0, 1.88, 3.4, .7, PI)
        [g.box(.5, .5, 5.2, '#8a6238', (s*2.95, y, -.2)) for y in (-1.2, 1.2)]; torch(g, s*2.95, -1.45, 3.2); torch(g, s*2.95, 1.45, 3.2, PI)
    [g.box(6.6, .5, .5, '#8a6238', (0, y, 4.75)) for y in (-1.2, 1.2)]; floor4(g, 6.2, 5.5, ('#b98d5c', '#a97d4c', '#c79c6a'), 3., 8); [g.box(6.2, .14, .95, '#c79c6a', (0, y, 5.5)) for y in (-1.45, 1.45)]; [round_shield(g, x, y+(-.1 if y < 0 else .1), 6., .52, 0 if y < 0 else PI) for x in (-1.9, 0, 1.9) for y in (-1.45, 1.45)]
def h_stower(g, x, y, w, h, top='roof', flagged=False, blocks=14, band=True, d=None, deep=4.):
    """A square tower of squared stone with a cornice and a low tiled roof."""
    with g.at(x, y, 0):
        shaft4(g, w, w*.93, h, LIME, CYC, rows=4, blocks=blocks, deep=deep, d0=d); D = d or w; g.box(w*.97+.1, D*.97+.1, .36, TEAM, (0, 0, h-.9)) if band else None; g.box(w+.35, D+.35, .26, MARB[2], (0, 0, h-.3)); g.box(w+.6, D+.6, .2, MARB[0], (0, 0, h-.05))
        if top == 'roof':
            n = 3; e = w/2-.3; f = D/2-.3; [col(g, sx*(e if k else e*(2*i/(n-1)-1)), sy*(f if not k else f*(2*i/(n-1)-1)), h+.12, 2.3, .2) for sx, sy, k, i in [(1, s, 0, i) for s in (-1, 1) for i in range(n)]+[(s, 1, 1, 1) for s in (-1, 1)]]; g.box(w*.62, D*.62, 2.3, WHITE[1], (0, 0, h+.1)); [win(g, math.sin(a)*w*.31, -math.cos(a)*D*.31, h+.8, .6, 1.1, a, MARB[2]) for a in (0, PI/2, PI, -PI/2)]
            g.box(w+.3, D+.3, .34, MARB[2], (0, 0, h+2.4)); g.box(w+.34, D+.34, .12, TEAM, (0, 0, h+2.5)); g.hip(w+.2, D+.2, w*.3, TERRA, (0, 0, h+2.74), .35, 0); g.ico(.24, GOLD, (0, 0, h+2.9+w*.3), sub=0); t = h+2.9+w*.3
            if flagged: g.beam((0, 0, t), (0, 0, t+2.6), .07, '#8a6238'); flag(g, 0, t+2.1, 2.6, 1., TEAM, GOLD)
        else: zinne4(g, w+.5, h+.12, LIME, n=3, cap=TERRA, d=D+.5)
def h_gate(g):
    for s in (-1, 1):
        h_stower(g, s*5.05, .3, 4.3, 9.2, 'roof', s > 0, 16, d=5.6); [arch_win(g, s*5.05, y, 5.4, .8, 1.8, q, frame=MARB[2]) for y, q in ((-2.42, 0), (3.02, PI))]; round_shield(g, s*5.05, -2.55, 3.4, .85); round_shield(g, s*5.05, 3.15, 3.4, .85, PI)
        g.box(.5, 5., 8.2, LIME[1], (s*3.02, .3, -4)); col(g, s*2.72, -2.7, 0, 5.05, .36); col(g, s*2.72, 3.3, 0, 5.05, .36)
    g.box(6.6, 5.2, .95, LIME[2], (0, .3, 5.05)); [g.box(6.7, .5, .5, MARB[2], (0, y, 5.05)) for y in (-2.75, 3.35)]; [g.box(6.7, .56, .24, TEAM, (0, y, 5.5)) for y in (-2.75, 3.35)]; meander(g, -3.1, 3.1, -3.06, 5.13, -1, GOLD, .28); g.box(6.6, 6.3, .3, MARB[0], (0, .3, 5.74)); g.box(6.4, 5.8, OVER-6.2, LIME[0], (0, .3, 6.)); g.box(6.6, 6.2, .24, MARB[2], (0, .3, OVER-.28)); floor4(g, 6.3, OVER, ('#d8c9a8', '#e3d6b8', '#cfbf9c'), 5.4, 5)
    for y, s in ((-2.66, -1), (3.26, 1)): g.box(6.3, .4, .55, LIME[1], (0, y, OVER-.1)); [(g.box(1.1, .44, .75, LIME[i % 3], (-2.1+2.1*i, y, OVER+.4)), g.gable(1.2, .56, .3, TERRA, (-2.1+2.1*i, y, OVER+1.14), .08, LIME[0], .1)) for i in range(3)]
    [lion(g, s*2.6, -4., .3, .8) for s in (-1, 1)] # two lions of bronze guard the way, a shield hangs above it
    [g.box(1.5, 1.6, .5, MARB[1], (s*2.6, -4., -.2)) for s in (-1, 1)]; round_shield(g, 0, -2.76, 6.55, .72); round_shield(g, 0, 3.36, 6.55, .72, PI)
    [g.box(5.6, 1.3, .3, g.r.choice(CYC), (0, y, -.22)) for y in (-1.8, -.4, 1., 2.4)]; g.face([(-2.8, -2.2, 5.04), (-2.8, 2.8, 5.04), (2.8, 2.8, 5.04), (2.8, -2.2, 5.04)], '#a08a68')
def h_arrowtower(g):
    h_stower(g, 0, 0, 5.7, 9., 'roof', True, 24); [slit(g, math.sin(a)*2.76, -math.cos(a)*2.76, z, a, 1., MARB[2]) for a in (0, PI/2, PI, -PI/2) for z in (2.8, 5.6)]
    for a in (0, PI/2, PI, -PI/2): round_shield(g, math.sin(a)*2.72, -math.cos(a)*2.72, 7.4, .6, a)
    [g.box(5.2, .12, .9, LIME[1], (0, y, 9.1)) for y in (-2.75, 2.75)]; [g.box(.12, 5.2, .9, LIME[1], (x, 0, 9.1)) for x in (-2.75, 2.75)]
def h_ballistatower(g):
    z = TOP-.15; h_stower(g, 0, 0, 5.8, z-.1, 'open', False, 26); floor4(g, 5.9, z+.05, ('#d8c9a8', '#e3d6b8', '#cfbf9c'), 5.9, 5)
    for a in (0, PI/2, PI, -PI/2):
        with g.at(rz=a): slit(g, 0, -2.86, 2.8, 0, 1., MARB[2]); hang(g, 0, -2.98, z-1.1, 1.5, 3.2, 0, 'sun'); [g.box(.3, .34, .3, MARB[1], (x, -3.05, z-.7)) for x in (-2.6, -1.8, 1.8, 2.6)]
def h_catapulttower(g):
    z = TOP-.6; w = 6.7; shaft4(g, w, w*.92, z-.5, LIME, CYC, rows=4, blocks=28); g.box(w+.1, w+.1, .34, TEAM, (0, 0, z-1.)); g.box(w+.7, w+.7, .3, MARB[2], (0, 0, z-.66)); g.box(w+1.1, w+1.1, .3, MARB[0], (0, 0, z-.36)); floor4(g, w+.9, z, ('#d8c9a8', '#e3d6b8', '#cfbf9c'), w+.9, 6)
    for r in range(4):
        with g.at(rz=r*PI/2): [g.box(.95, .6, 4.8+4, LIME[i % 3], (x, -3.45, -4), .93) for i, x in enumerate((-2.4, 0, 2.4))]; [g.hip(.95, .7, .4, TERRA, (x, -3.4, 4.7), .1) for x in (-2.4, 0, 2.4)]; g.box(w+1., .4, .5, LIME[1], (0, -3.65, z)); [g.box(1.7, .44, 1.3, LIME[i % 3], (x, -3.65, z)) for i, x in enumerate((-3., 3.))]; [g.gable(1.8, .56, .32, TERRA, (x, -3.65, z+1.3), .08, LIME[0], .1) for x in (-3., 3.)]; meander(g, -2.9, 2.9, -3.42, z-.96, -1, GOLD, .26)
    for x, y in ((2.6, 2.6), (2.9, 1.8), (2.1, 2.95)): g.ico(.42, '#d9d3c6', (x, y, z+.35), sub=1, shade='#a8a092')
    g.ico(.4, '#d9d3c6', (2.55, 2.45, z+.95), sub=1, shade='#a8a092')
def h_firetower(g):
    z = TOP-.15; h_stower(g, 0, 0, 5.7, z-.1, 'open', False, 24); floor4(g, 5.8, z+.05, ('#b9a27c', '#a8926d', '#c7b18a'), 5.8, 5)
    for a in (0, PI/2, PI, -PI/2):
        with g.at(rz=a):
            slit(g, 0, -2.84, 2.8, 0, 1., MARB[2])
            with g.mat(metal=.4): g.lathe([(.35, 0), (.62, .3), (.72, .75), (.6, .8)], 9, BRONZ[0], (2.75, -2.75, z+1.35)); g.box(1.5, .3, 1.5, BRONZ[1], (0, -2.86, 5.4), .94); g.ico(.5, BRONZ[2], (0, -3., 6.1), (1, .6, 1.1), .06, 1); [g.ico(.13, '#ff9a3c', (s*.19, -3.28, 6.3), sub=0) for s in (-1, 1)]; [g.beam((s*.2, -2.95, 6.5), (s*.55, -3., 7.05), .13, BRONZ[0], 5, .03) for s in (-1, 1)]
            with g.mat(emit=1.5): g.ico(.42, '#ff9a3c', (2.75, -2.75, z+2.35), (1, 1, 1.5), .15, 1); g.ico(.16, '#ffc46a', (0, -3.32, 5.78), (1.3, .6, .7), .1, 0)
def h_castle(g):
    """The acropolis: old walls of giants, square towers, a gate with columns, and the hall of the king high on its terrace."""
    slab(g, 24.6, 24.6, CYC[1], 0, .15, 4.); R = 10.4; h = 6.2
    for a, b in (((-R, R), (R, R)), ((-R, -R), (-R, R)), ((R, -R), (R, R)), ((-R, -R), (-3.6, -R)), ((3.6, -R), (R, -R))):
        L = math.dist(a, b); m = ((a[0]+b[0])/2, (a[1]+b[1])/2)
        with g.at(*m, 0, rz=math.atan2(b[1]-a[1], b[0]-a[0])):
            n = max(2, round(L/2.1)); [g.box(L/n-.06, 2.7-.1*k, 5.1 if k == 0 else 1.05, g.r.choice(CYC), (-L/2+(i+.5)*L/n+(.4 if k % 2 and 0 < i < n-1 else 0), 0, -4 if k == 0 else 1.12+(k-1)*1.08), .985) for k in range(3) for i in range(n)]; ashlar(g, L, 1.15, 3.2, h-.7, LIME, 3, n=max(2, round(L/2))); g.box(L, 2.42, .3, TEAM, (0, 0, h-1.1)); g.box(L, 2.8, .3, MARB[2], (0, 0, h-.7)); g.box(L, 3., .4, MARB[0], (0, 0, h-.4))
            k = max(2, int(L/2)); [(g.box(1., .4, .9, LIME[i % 3], (-L/2+1+(i+.5)*(L-2)/k, s*1.2, h)), g.gable(1.1, .5, .28, TERRA, (-L/2+1+(i+.5)*(L-2)/k, s*1.2, h+.9), .08, LIME[0], .1)) for i in range(k) for s in (-1, 1)]
    for x, y, w, H, f in ((-R, -R, 4.6, 8.6, 1), (R, -R, 4.6, 8.6, 1), (R, R, 4.4, 9.6, 0), (-R, R, 4.4, 9.6, 0)): h_stower(g, x, y, w, H, 'roof', f, 12)
    with g.at(0, -R-.3, 0): # the propylon
        [g.box(1.8, 3.6, 9.4, LIME[s > 0], (s*3., 0, -4)) for s in (-1, 1)]; g.box(4.4, .5, 4.9, BRONZ[1], (0, .9, 0)); [g.box(1.9, .2, 4.4, BRONZ[0], (s*1.02, .6, .1)) for s in (-1, 1)]; [g.ico(.13, BRONZ[2], (s*(.45+.55*i), .45, .8+.9*k), sub=0) for s in (-1, 1) for i in range(3) for k in range(4)]; [col(g, x, -1.9, .1, 5.1, .4) for x in (-3.3, -1.5, 1.5, 3.3)]; g.box(8., 4.8, .6, MARB[2], (0, -.2, 5.2)); g.box(8.1, 4.9, .24, TEAM, (0, -.2, 5.45)); meander(g, -3.8, 3.8, -2.68, 5.46, -1)
        with g.at(0, -.2, 5.8, rz=PI/2): tiles(g, 4.8, 8., (0, 0, 0), 0, .24)
        [(g.box(1.6, 2.2, .7, MARB[1], (s*5.2, -2.6, 0)), lion(g, s*5.2, -2.6, .7, 1.05)) for s in (-1, 1)]
    with g.at(1.2, 3.4, 0): # the terrace with the king's hall
        for k in range(3): W, D = 13.4-.9*k, 10.4-.9*k; n = 5; [g.box(W/n-.06, D, 1.32 if k else 5.3, g.r.choice(CYC if k < 2 else LIME), (-W/2+(i+.5)*W/n, 0, 1.3*k if k else -4), .985) for i in range(n)]
        g.box(12., 9.2, .24, MARB[0], (0, 0, 3.86)); [g.box(3.4, .7, 3.9-.43*i, MARB[i % 3], (0, -5.4-.55*i, 0)) for i in range(8)]
        with g.at(0, .4, 4.1): stoa(g, 10.4, 7.4, 5.4, 6, (0, 0, 0), steps=2, r=.42, m=2, cella=.62)
        with g.mat(emit=1.4): [g.ico(.4, '#ffae48', (s*2.4, -4.3, 5.75), (1, 1, 1.4), .12, 1) for s in (-1, 1)]
        [g.lathe([(.3, 0), (.2, .7), (.55, 1.25), (.6, 1.4)], 8, GOLD, (s*2.4, -4.3, 4.1)) for s in (-1, 1)]
    h_stower(g, -6.6, 4.8, 5.2, 16.5, 'roof', True, 30); [arch_win(g, -6.6+math.sin(a)*2.52, 4.8-math.cos(a)*2.52, z, .8, 1.9, a, frame=MARB[2]) for a in (0, PI/2, PI, -PI/2) for z in (6.6, 10., 13.)]
    with g.at(-5.6, -4.6, .1):
        g.cyl(1.7, 1.6, .7, 12, MARB[1]); g.cyl(1.2, 1.2, .5, 12, MARB[0], (0, 0, .7))
        with g.mat(metal=.35): bronze(g, 0, 0, 1.1, 1.35, True, BRONZ[2]); shield(g, -.95, -.35, 3.4, .75)
    cube(g, 4.4, 3.8, 3.4, (6.6, -5.2, .1), front_door=0, wins=1); dome(g, 1.3, (6.6, -5.2, 3.6), TEAM, .3); [cypr(g, x, y, .1, q) for x, y, q in ((-8., -1., .9), (8.4, -1.6, .8), (-8.2, -7., .7), (3.2, -7.4, .6))]; olive(g, 8., 8., .1, .8); [pot(g, x, y, .1, 1.1) for x, y in ((3.8, -4.2), (4.2, -3.4), (-2.8, -7.6))]; rack(g, -2.8, -4.4, .15, 0, 4)

# ---------- workshops for siege weapons ----------
def spoked(g, r=.8, c='#8a6238', w=.22, n=6, rim='#6b4426', iron=IRONC): # a wheel around the x axis
    with g.at(ry=PI/2): g.lathe([(r*.8, -w/2), (r, -w/2), (r, w/2), (r*.8, w/2)], 12, lambda i, j: rim if i != 1 else iron); g.lathe([(r*.8, w/2), (r*.8, -w/2)], 12, rim); g.cyl(r*.22, r*.22, w*1.7, 7, c, (0, 0, -w*.85))
    [g.beam((0, 0, 0), (0, r*.85*math.cos(a), r*.85*math.sin(a)), r*.08, c, 4) for a in [2*PI*i/n for i in range(n)]]
def solid(g, r=.75, w=.34, c=LOG): # a wheel of planks
    with g.at(ry=PI/2): g.cyl(r, r, w, 12, c[0], (0, 0, -w/2)); g.lathe([(r*1.04, -w*.36), (r*1.04, w*.36)], 12, IRONC); g.cyl(r*.26, r*.24, w*1.6, 7, c[3], (0, 0, -w*.8)); [g.box(.1, r*1.6, .06, c[1], (x, 0, z)) for x in (-r*.4, r*.4) for z in (-w/2-.05, w/2)]
def g_siegeworks(g):
    slab(g, 16, 13, '#a08a68', 0, .1)
    for x in (-6.6, -2.2, 2.2, 6.6):
        for y in (-1., 5.4): g.box(.44, .44, 5., TIM, (x, y, 0)); [g.beam((x+s*.1, y, 3.6), (x+s*1.2, y, 5.), .12, TIM) for s in (-1, 1) if abs(x+s*1.2) < 7]
    [g.box(14, .36, .4, TIM, (0, y, 4.9)) for y in (-1., 5.4)]; g.gable(14, 6.8, 4.6, TEAM, (0, 2.2, 5.2), .8, '#c79a62', .26); g.box(13.4, .3, 4.6, LOG[2], (0, 5.5, .1)); [g.box(.2, .4, 4.6, TIM, (x, 5.45, .1)) for x in (-5, -3, -1, 1, 3, 5)]
    fach(g, 4.2, 4.6, 2, (5.4, 3.2, 0), fh=2.7, front_door=0, pitch=1., chim=1.2)
    with g.at(-3.6, 2.4, 0): # a ram under construction
        for sx in (-1, 1): [_w(g, sx*1.5, y, .8) for y in (-1.6, 1.6)]; g.beam((sx*1.2, -2.6, 1.), (sx*1.2, 2.6, 1.), .16, LOG[1]); g.beam((sx*1.2, -2.2, 1.), (0, -2.2, 3.4), .13, LOG[2]); g.beam((sx*1.2, 2.2, 1.), (0, 2.2, 3.4), .13, LOG[2])
        g.beam((0, -2.4, 3.4), (0, 2.4, 3.4), .14, LOG[1]); g.beam((0, -3.8, 1.7), (0, 3., 1.7), .34, LOG[0], 9); g.beam((0, -3.7, 1.7), (0, -4.5, 1.7), .42, IRONC, 8, .24)
    crane(g, 1.2, -2.4, .1); logpile(g, -6.2, -3.6, .1); logpile(g, -4., -4.6, .1); anvil(g, 4.4, -2.2, .1); [_w(g, 7.3, y, .85, .3) for y in (-3., -2.4)]; [g.ico(.5, '#a7a5a8', (x, y, z), sub=1, shade='#77757c') for x, y, z in ((2.6, -4.8, .4), (3.7, -4.7, .4), (3.1, -4., .4), (3.15, -4.5, 1.1))]; rack(g, 6., -4.8, .1, 0, 4); pole(g, -7.4, -5.6, 0, 7, 2.8, 1.2); barrel(g, -1., -4.9, .1, 1.1); hang(g, -4.4, -1.24, 5.1, 1.5, 1.7, 0, 'cross'); hang(g, 0, -1.24, 5.1, 1.5, 1.7, 0, 'cross')
def _w(g, x, y, z, tilt=0, r=.8):
    with g.at(x, y, z, ry=tilt): spoked(g, r)
def h_siegeworks(g):
    slab(g, 16, 13, '#cfc0a0', 0, .1); g.box(14.6, 7.6, .4, MARB[1], (0, 2.2, .05)); [col(g, x, -1.2, .4, 4.6, .36) for x in (-6.6, -3.3, 0, 3.3, 6.6)]; [g.box(.8, .8, 4.6, WHITE[1], (x, 5.4, .4)) for x in (-6.6, -2.2, 2.2, 6.6)]; g.box(14., .36, 4.2, WHITE[0], (0, 5.5, .4)); g.box(14.4, 7.6, .5, MARB[2], (0, 2.1, 5.)); g.box(14.5, 7.7, .2, TEAM, (0, 2.1, 5.15)); tiles(g, 14.4, 7.6, (0, 2.1, 5.5), 0, .3); meander(g, -6.8, 6.8, -1.78, 5.02, -1, GOLD, .3)
    with g.at(-3.4, 1.8, .4): # the frame of a stone thrower
        [_w(g, sx*1.5, y, .75, 0, .75) for sx in (-1, 1) for y in (-1.5, 1.5)]; [g.beam((sx*1.1, -2.3, .9), (sx*1.1, 2.3, .9), .16, '#8a6238') for sx in (-1, 1)]; g.beam((0, -2.6, 2.7), (0, 2.8, 1.5), .22, '#a97d4c', 4); [g.beam((sx*1.1, -1.4, .9), (0, -1.6, 2.5), .13, '#8a6238') for sx in (-1, 1)]; [(g.cyl(.34, .34, 1.5, 9, '#e6d8b8', (sx*.95, -2., 2.)), g.cyl(.42, .42, .2, 9, BRONZ[0], (sx*.95, -2., 3.4)), g.cyl(.42, .42, .2, 9, BRONZ[0], (sx*.95, -2., 1.9)), g.beam((sx*1.1, -2., 2.8), (sx*2.6, -1.3, 2.7), .1, '#6b4426', 5)) for sx in (-1, 1)]; g.box(2.6, .3, .26, '#8a6238', (0, -2., 3.6)); g.box(2.6, .3, .26, '#8a6238', (0, -2., 1.7))
    with g.at(3.6, 2.6, .4): [g.box(2.8-.35*k, 2.8-.35*k, 1.35, '#c79c6a' if k % 2 else '#b98d5c', (0, 0, .5+1.35*k), .95) for k in range(3)]; [_w(g, sx*1.4, y, .55, 0, .55) for sx in (-1, 1) for y in (-1., 1.)]
    crane(g, 1.4, -3., .1); [g.beam((-6.6+i*.45, -5.2, .35), (-6.6+i*.45, -2.6, .35), .2, '#b98d5c', 6) for i in range(5)]; [g.ico(.5, '#d9d3c6', (x, y, z), sub=1, shade='#a8a092') for x, y, z in ((3.6, -4.8, .4), (4.7, -4.7, .4), (4.1, -4., .4), (4.15, -4.5, 1.1))]; [_w(g, 7.2, y, .8, .3, .75) for y in (-3.2, -2.6)]; [pot(g, x, y, .1, 1.1) for x, y in ((6., -4.9), (6.7, -4.4))]; pole(g, -7.4, -5.6, 0, 7, 2.8, 1.2); round_shield(g, -3.3, -1.62, 3.4, .7); round_shield(g, 3.3, -1.62, 3.4, .7); anvil(g, -1.4, -4., .1)

# ---------- parts that move ----------
def portcullis(g): # the upper edge is the origin
    [g.box(.17, .17, 4.7, '#5b4a3c', (x, 0, -4.7)) for x in (-2.5, -1.8, -1.1, -.37, .37, 1.1, 1.8, 2.5)]; [g.box(5.6, .12, .17, '#5b4a3c', (0, -.08, z)) for z in (-.5, -1.3, -2.1, -2.9, -3.7)]; [g.lathe([(.12, 0), (.01, -.4)], 4, IRONC, (x, 0, -4.7)) for x in (-2.5, -1.8, -1.1, -.37, .37, 1.1, 1.8, 2.5)]; [g.box(.24, .3, .24, IRONC, (x, -.02, z-.03)) for x in (-1.8, -.37, .37, 1.8) for z in (-1.3, -2.9)]
def leaf(kind): # one wing of a gate: the hinge is the origin, it reaches towards +x
    def f(g):
        w = 2.85; h = 4.6
        if kind == 'wood': [g.box(w/6-.02, .24, h+g.r.uniform(-.1, .12), g.r.choice(LOG), ((i+.5)*w/6, 0, 0)) for i in range(6)]; [g.box(w-.1, .34, .3, LOG[3], (w/2, 0, z)) for z in (.7, 3.4)]; g.beam((.2, -.2, .9), (w-.2, -.2, 3.5), .1, LOG[3]); g.beam((.2, .2, .9), (w-.2, .2, 3.5), .1, LOG[3]); [g.box(.9, .38, .12, IRONC, (.45, 0, z+.1)) for z in (.7, 3.4)]
        elif kind == 'bronze':
            h = 5.; g.box(w, .22, h, '#8a5c34', (w/2, 0, 0))
            with g.mat(metal=.4): [g.box(w-.1, .3, .24, BRONZ[1], (w/2, 0, z)) for z in (.05, 1.6, 3.2, h-.3)]; [g.box(.18, .3, h, BRONZ[1], (x, 0, 0)) for x in (.1, w-.1)]; [g.ico(.13, BRONZ[2], (.65+i*.52, s*.16, .85+k*.75+(.1 if k > 1 else 0)), sub=0) for i in range(4) for k in range(5) for s in (-1, 1)]
        else: [g.box(w/5-.03, .2, h, ('#b98d5c', '#a97d4c', '#c79c6a')[i % 3], ((i+.5)*w/5, 0, 0)) for i in range(5)]; [g.box(w-.1, .3, .28, '#8a6238', (w/2, 0, z)) for z in (.6, 2.2, 3.8)]; round_shield(g, w/2, -.14, 3.1, .55); round_shield(g, w/2, .14, 3.1, .55, PI)
    return f
def ladder(g): # leans against a wall whose walk is WALK high; the foot stands towards -y
    for s in (-1, 1): g.beam((s*.36, -1.25, -.4), (s*.36, .12, WALK+.5), .07, '#a97848', 5)
    [g.beam((-.36, lerp(-1.25, .12, (z+.4)/(WALK+.9)), z), (.36, lerp(-1.25, .12, (z+.4)/(WALK+.9)), z), .045, '#c79a62', 5) for z in [.1+.5*i for i in range(11)]]
def boulder(c, d): return lambda g: g.ico(.55, c, (0, 0, 0), (1, 1, 1), .14, 1, d)
def firepot(g):
    g.lathe([(.12, -.34), (.34, -.1), (.34, .14), (.16, .34)], 8, '#8a4a2a')
    with g.mat(emit=1.6): g.ico(.3, '#ff9a3c', (0, .1, .36), (1, 1, 1.3), .16, 1); g.ico(.2, '#ffd06a', (0, .34, .3), (1, 1.5, 1), .16, 0)

GERMAN_WALLS = dict(Palisade=g_palisade, PalisadeB=g_palisade_b, PalisadeGate=g_woodgate, Wall=g_wallof(0), WallB=g_wallof(1), WallC=g_wallof(2), Gate=g_gate, ArrowTower=g_arrowtower, BallistaTower=g_ballistatower, CatapultTower=g_catapulttower, FireTower=g_firetower, SiegeWorkshop=g_siegeworks, Castle=g_castle)
GREEK_WALLS = dict(Palisade=h_palisade, PalisadeB=h_palisade_b, PalisadeGate=h_woodgate, Wall=h_wallof(0), WallB=h_wallof(1), WallC=h_wallof(2), Gate=h_gate, ArrowTower=h_arrowtower, BallistaTower=h_ballistatower, CatapultTower=h_catapulttower, FireTower=h_firetower, SiegeWorkshop=h_siegeworks, Castle=h_castle)
PARTS = dict(GermanPortcullis=portcullis, GermanLeaf=leaf('wood'), GreekLeaf=leaf('pale'), GreekDoor=leaf('bronze'), Ladder=ladder, Boulder=boulder('#a7a5a8', '#77757c'), FirePot=firepot)

if __name__ == '__main__': # pictures: blender -b --factory-startup -P fortress.py -- out.png german|greek|castles
    out, which = sys.argv[sys.argv.index('--')+1:][:2]; reset(); look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7); import time
    link = bpy.context.scene.collection.objects.link; made = {}
    def put(name, f, x, y, rz=0, sx=1):
        if name not in made: made[name] = build(f, name); print('MODEL', name, sum(len(p.vertices)-2 for p in made[name].data.polygons), [round(v, 1) for v in made[name].dimensions])
        o = bpy.data.objects.new(name, made[name].data); link(o); o.location = (x, y, 0); o.rotation_euler[2] = rz; o.scale = (sx, 1, 1); return o
    def scene(W, pre, X=0):
        P = lambda k, x, y, rz=0: put(pre+k, W[k], X+x, y, rz); D = PARTS
        for i, k in enumerate(('WallB', 'Wall')): P(k, -9-6*i, 0)
        P('Gate', 0, 0); P('WallC', 9, 0); P('Wall', 15, 0); P('ArrowTower', -18, 0); a = PI/2; P('Wall', -18, 3, a); P('WallB', -18, 9, a); P('BallistaTower', 18, 0); [P(k, 18+6*(i+.5)*math.cos(.9), 6*(i+.5)*math.sin(.9), .9) for i, k in enumerate(('Wall', 'WallC', 'WallB'))]; P('CatapultTower', 18+18*math.cos(.9), 18*math.sin(.9)); P('FireTower', -18, 12)
        for i, k in enumerate(('Palisade', 'PalisadeB')): P(k, -9-6*i, -17); P(k, 9+6*i, -17)
        P('PalisadeGate', 0, -17); P('SiegeWorkshop', 0, 15)
        if pre == 'German': o = put('Portcullis', portcullis, X, .2); o.location[2] = 4.72; [put('Leaf', leaf('wood'), X+s*2.85, -17, 0 if s < 0 else PI) for s in (-1, 1)]
        else: [put('Door', leaf('bronze'), X+s*2.8, .6, .5 if s < 0 else PI-.5) for s in (-1, 1)]; [put('Leaf', leaf('pale'), X+s*2.8, -17, 0 if s < 0 else PI) for s in (-1, 1)]
    if which == 'castles': [put(n, f, x, 0) for n, f, x in (('a', g_castle, -17), ('b', h_castle, 17))]; c, size, v = Vector((0, 0, 8)), 66, (.32, -1, .75)
    else: scene(GERMAN_WALLS if which == 'german' else GREEK_WALLS, which.title()); c, size, v = Vector((2, -2, 3)), 62, (.3, -1, .8)
    s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 40; s.cycles.use_denoising = True; s.render.resolution_x = 1900; s.render.resolution_y = 1250 if which != 'castles' else 1100; s.view_settings.view_transform = 'Standard'
    bpy.ops.mesh.primitive_plane_add(size=900, location=(0, 0, -.02)); pl = bpy.context.object; m = bpy.data.materials.new('gr'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.17, .26, .08, 1); pl.data.materials.append(m)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); link(cam); s.camera = cam; v = Vector(v).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.location = c+v*300; cd.clip_end = 900; cd.ortho_scale = size; s.render.filepath = out; bpy.ops.render.render(write_still=True)
