"""Buildings and landmarks of the civilizations. The front looks towards -Y, the ground is z=0, 1 unit is 1 m.
Germans: half-timbered walls, field stone and steep roofs in the team colour. Greeks: whitewashed cubes, marble columns, flat terracotta roofs and team-coloured domes."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import hd_ships, hd_world
if __name__ == '__main__': hd_ships.person = hd_world.person = hd_world.smoke = hd_ships.smoke = lambda *a, **k: None
from hd_kit import *; from hd_ships import *; from hd_world import *
TEAM, GOLD, TIM, DARK = '#c23b2c', '#e0a93c', '#5d3f28', '#33261c'
PLASTER = ('#f1e3c6', '#ead9b6', '#f5ead4'); WHITE = ('#f6f1e6', '#ece5d6', '#fbf7ee'); TERRA = '#cf7d4c'; SLATE = '#59616b'; BRICK = ('#a5573f', '#96503b', '#b06247')
AMBER = '#ffc56a'

# ---------- shared parts ----------
SMOKE = [] # where smoke rises, filled while a building is made; the game reads it from ModelPoints.cs
def slab(g, w, d, c=STONE[0], y=0, h=.2, deep=3.): g.box(w, d, deep+h, c, (0, y, -deep), .985)
def pole(g, x, y, z, h, L=3., H=1.3): g.beam((x, y, z), (x, y, z+h), .11, TIM, 6); g.ico(.2, GOLD, (x, y, z+h+.1), sub=0); flag(g, x, z+h-.9, L, H, TEAM, '#f2a63b', y)
def win(g, x, y, z, w=.8, h=1.1, rz=0, frame=TIM, shut=None, e=1.):
    """A lit window in a wall; rz=0 faces the front."""
    with g.at(x, y, z, rz=rz):
        g.box(w+.24, .12, h+.24, frame, (0, 0, -.12))
        with g.mat(emit=e): g.box(w, .2, h, AMBER)
        g.box(.07, .24, h, frame)
        if shut:
            for s in (-1, 1): g.box(w*.5, .16, h+.1, shut, (s*(w*.75+.12), -.02, -.05))
def door(g, x, y, z, w=1.3, h=2.2, rz=0, c='#6b4426', frame=TIM):
    with g.at(x, y, z, rz=rz): g.box(w+.4, .2, h+.2, frame); g.box(w, .32, h, c); g.box(w+.7, 1.1, .22, STONE[1], (0, -.55, -.2)); g.ico(.07, GOLD, (w*.3, -.2, h*.5), sub=0)
def arch_win(g, x, y, z, w=.9, h=2., rz=0, e=1., frame=STONE[1]):
    with g.at(x, y, z, rz=rz):
        P = [(-w/2, 0), (w/2, 0), (w/2, h*.65), (w*.3, h*.88), (0, h), (-w*.3, h*.88), (-w/2, h*.65)]; Q = [(a*1.32, b*1.1-.06) for a, b in P]
        g.face([(a, -.05, b) for a, b in Q], frame)
        with g.mat(emit=e): g.face([(a, -.12, b) for a, b in P], AMBER)
def sacks(g, x, y, z=.1):
    for i, (a, b, c) in enumerate(((0, 0, 0), (.7, .15, 0), (.32, .1, .5))): g.ico(.42, ('#d9c08a', '#cdb27a')[i % 2], (x+a, y+b, z+.3+c), (1, .8, .85), .08, 1, '#a8905e')
def shield(g, x, y, z, r=.55, rz=0, c=TEAM):
    with g.at(x, y, z, rz=rz, rx=PI/2): g.cyl(r, r, .1, 10, '#5d3c22'); g.cyl(r*.86, r*.8, .18, 10, c); g.ico(r*.26, GOLD, (0, 0, .18), sub=0)
def target(g, x, y, z=0, rz=0):
    with g.at(x, y, z, rz=rz):
        g.beam((-.6, .5, 0), (0, 0, 1.9), .08, TIM); g.beam((.6, .5, 0), (0, 0, 1.9), .08, TIM); g.beam((0, 1., 0), (0, .1, 1.8), .08, TIM)
        with g.at(0, -.1, 1.35, rx=PI/2): g.cyl(.85, .85, .22, 14, '#e8d29a'); g.cyl(.62, .62, .26, 14, TEAM); g.cyl(.36, .36, .3, 14, '#f4ead2'); g.cyl(.14, .14, .34, 8, TEAM)
def dummy(g, x, y, z=0): g.beam((x, y, z), (x, y, z+1.9), .1, TIM); g.beam((x-.8, y, z+1.35), (x+.8, y, z+1.35), .08, TIM); g.box(.7, .5, .95, '#d9b25a', (x, y, z+.75), .85); g.ico(.27, '#e2c67a', (x, y, z+2.05), sub=1)
def rack(g, x, y, z=0, rz=0, n=4):
    with g.at(x, y, z, rz=rz):
        for s in (-1, 1): g.beam((s*1.1, 0, 0), (s*1.1, 0, 1.3), .08, TIM)
        g.beam((-1.2, 0, 1.2), (1.2, 0, 1.2), .07, TIM)
        for i in range(n): a = -0.85+1.7*i/max(1, n-1); g.beam((a, -.35, 0), (a, .12, 2.5), .045, '#b98d5c'); g.beam((a, .12, 2.5), (a, .18, 2.95), .09, '#c3ccd2', 4, .01)
def anvil(g, x, y, z=0): g.box(.6, .5, .7, TIM, (x, y, z)); g.box(1., .34, .32, '#555b62', (x, y, z+.7), .85); g.beam((x+.45, y, z+.9), (x+.85, y, z+.92), .1, '#555b62', 5, .02)
def forge(g, x, y, z=0, stone=STONE):
    g.box(2.2, 1.8, 1.1, stone[0], (x, y, z)); g.box(1.3, 1.2, 5.6, stone[2 % len(stone)], (x, y+.5, z+1.1), .72); SMOKE.append((g.m @ Vector((x, y+.5, z+7)))[:])
    with g.mat(emit=1.7): g.box(1.3, .8, .25, '#ff9a3c', (x, y-.35, z+1.1))
def trough(g, x, y, z=0, rz=0):
    with g.at(x, y, z, rz=rz):
        g.box(2.6, .8, .7, '#8a6238', (0, 0, 0), 1.06); g.box(2.3, .55, .1, '#5f8994', (0, 0, .62))
def hay(g, x, y, z=0, s=1.): g.ico(1.1*s, '#dfb84e', (x, y, z+.4*s), (1.1, 1, .85), .12, 1, '#b08c34')
def fence(g, pts, h=1.2, c='#8a6238'):
    for a, b in zip(pts, pts[1:]):
        L = math.dist(a, b); n = max(1, round(L/2.2))
        for i in range(n+1): p = (lerp(a[0], b[0], i/n), lerp(a[1], b[1], i/n)); g.box(.2, .2, h, c, (*p, 0))
        for z in (h*.45, h*.85): g.beam((*a, z), (*b, z), .07, c)
def horse_head(g, x, y, z, rz=0, c='#7a4a2a'):
    with g.at(x, y, z, rz=rz): g.beam((0, .2, -.2), (0, -.35, .75), .24, c, 6, .17); g.beam((0, -.3, .72), (0, -.95, .42), .17, c, 6, .11); g.beam((0, .1, .15), (0, -.18, .95), .09, DARK, 4)
def pot(g, x, y, z=0, s=1., c='#c8703f'):
    g.lathe([(.18*s, 0), (.42*s, .35*s), (.44*s, .7*s), (.2*s, 1.05*s), (.16*s, 1.2*s), (.26*s, 1.32*s)], 9, lambda i, j: DARK if i == 1 and j % 2 else c, (x, y, z))
def olive(g, x, y, z=0, s=1.):
    g.beam((x, y, z), (x+.25*s, y, z+1.6*s), .22*s, '#8a7358', 6, .14*s)
    for a, b, c, r in ((0, 0, 2.3, 1.05), (.8, .3, 2., .75), (-.6, -.3, 2.05, .75)): g.ico(r*s, '#8ea36a', (x+a*s, y+b*s, z+c*s), (1.1, 1.1, .8), .16, 1, '#5f7a4c')
def cypr(g, x, y, z=0, s=1.): g.cyl(.14*s, .12*s, .6*s, 5, TIM, (x, y, z)); g.lathe([(.3*s, .5*s), (.62*s, 1.4*s), (.5*s, 3*s), (.26*s, 4.6*s), (.01, 5.8*s)], 7, '#3f7a4c', (x, y, z))
def spruce(g, x, y, z=0, s=1.):
    g.cyl(.16*s, .14*s, .7*s, 5, TIM, (x, y, z))
    for i in range(3): g.cyl((1.05-.25*i)*s, .05 if i == 2 else .35*s, 1.35*s, 7, ('#3f7f4a', '#478a50', '#529456')[i], (x, y, z+(.5+i*.85)*s), rot=i)
def lions(g, x, y, z, s=1., c='#d8cfbe'):
    with g.at(x, y, z, sc=s):
        g.ico(.7, c, (0, .1, .75), (.8, 1.4, .8), .05, 1); g.ico(.48, c, (0, -.95, 1.35), sub=1, jit=.05); g.ico(.62, '#c4b79e', (0, -.7, 1.3), sub=1, jit=.14)
        for a in (-.32, .32): g.beam((a, -.75, .7), (a, -1.15, 0), .16, c, 5); g.ico(.3, c, (a*1.3, .8, .3), sub=0)

# ---------- German kit ----------
def fach(g, w, d, floors=2, at=(0, 0, 0), rz=0, roof=TEAM, pitch=.78, stone=True, fh=2.7, over=.7, front_door=0., shut=TEAM, chim=None, wins=True, deep=2.8, step=.45):
    """A half-timbered house. The ridge runs along x. Returns the height of the ridge."""
    with g.at(*at, rz=rz):
        wall = g.r.choice(PLASTER); g.box(w+.5, d+.5, deep+.4, STONE[0], (0, 0, -deep), .985); z = .4
        for f in range(floors):
            W, D = w+step*f, d+step*f; low = stone and f == 0 and floors > 1
            if low:
                g.box(W, D, fh, STONE[2], (0, 0, z))
                for i in range(int(W*2)): g.box(.8, .1, .45, STONE[i % 3], (g.r.uniform(-W/2+.6, W/2-.6), (-1)**i*(D/2+.03), z+g.r.uniform(.1, fh-.6)))
            else:
                g.box(W, D, fh, wall, (0, 0, z)); n = max(2, round(W/2.2)); m = max(2, round(D/2.4))
                for s in (-1, 1):
                    for i in range(n+1): g.box(.24, .16, fh, TIM, (lerp(-W/2+.1, W/2-.1, i/n), s*(D/2+.03), z))
                    for i in range(m+1): g.box(.16, .24, fh, TIM, (s*(W/2+.03), lerp(-D/2+.1, D/2-.1, i/m), z))
                    for q in (.05, fh*.48, fh-.22): g.box(W+.1, .15, .2, TIM, (0, s*(D/2+.03), z+q)); g.box(.15, D+.1, .2, TIM, (s*(W/2+.03), 0, z+q))
                    for a in (-1, 1): x0, x1 = a*W/2*.97, a*(W/2-W/n); g.beam((x0, s*(D/2+.05), z+.2), (x1, s*(D/2+.05), z+fh-.2), .09, TIM)
            if wins:
                k = max(1, int(W/2.6))
                for i in range(k):
                    x = (i-(k-1)/2)*W/k
                    for s in (-1, 1):
                        if not (f == 0 and s < 0 and front_door is not None and abs(x-front_door) < 1.4): win(g, x, s*(D/2+.06), z+fh*.42, .72, .95, 0 if s < 0 else PI, TIM, None if low else shut)
                for s in (-1, 1): win(g, s*(W/2+.06), 0, z+fh*.42, .72, .95, s*PI/2, TIM, None if low else shut)
            z += fh
        W, D = w+step*(floors-1), d+step*(floors-1); h = D*pitch; g.gable(W, D, h, roof, (0, 0, z), over, wall, .28)
        for s in (-1, 1):
            x = s*(W/2+.05); g.beam((x, 0, z), (x, 0, z+h*.86), .1, TIM); g.beam((x, -D*.29, z+h*.4), (x, D*.29, z+h*.4), .1, TIM); g.beam((x, -D*.44, z+.08), (x, D*.44, z+.08), .12, TIM); g.beam((x, -D*.3, z+.1), (x, 0, z+h*.6), .08, TIM); g.beam((x, D*.3, z+.1), (x, 0, z+h*.6), .08, TIM)
            if h > 3.4: win(g, x+.02*s, 0, z+h*.42, .6, .7, s*PI/2, TIM)
        if front_door is not None: door(g, front_door, -d/2-.08, .4, 1.25, 2.1)
        if chim is not None: g.box(.95, .95, h*.75+1.2, BRICK[0], (chim, D*.2, z+h*.3)); g.box(1.2, 1.2, .25, STONE[2], (chim, D*.2, z+h*1.05+1.2)); SMOKE.append((g.m @ Vector((chim, D*.2, z+h*1.05+1.6)))[:])
        return z+h
def dormer(g, x, y, z, w=1.5, s=-1, roof=TEAM):
    with g.at(x, y, z, rz=0 if s < 0 else PI): g.box(w, 1.8, 1.3, PLASTER[0], (0, .5, 0)); win(g, 0, -.42, .3, .6, .7); g.gable(1.8, w, .85, roof, (0, .5, 1.3), .2, PLASTER[0], .16) if False else g.box(w+.4, 2.2, .18, roof, (0, .5, 1.3)); g.hip(w, 1.9, .8, roof, (0, .5, 1.45), .2)
def gtower(g, x, y, r=1.8, h=11, roof=TEAM, n=8, z=0, spire=2.6, sq=False, fl=False, c=STONE, deep=3):
    """A stone tower with a pointed roof."""
    with g.at(x, y, z):
        if sq:
            for i in range(4): g.box(2*r*(1.02-.01*i), 2*r*(1.02-.01*i), (h+deep*(i == 0))/4+.05+deep*.75*(i == 0), c[i % len(c)], (0, 0, h*i/4-deep*(i == 0)), .995)
            for i in range(int(h*1.2)): a = g.r.randrange(4)*PI/2; g.box(.8, .1, .42, c[i % len(c)], (0, 0, 0)) if False else None
            g.box(2*r+.5, 2*r+.5, .4, c[1 % len(c)], (0, 0, h-.2)); k = 1.42*r+.35; g.lathe([(k*1.05, h+.2), (k*.45, h+.2+r*spire*.5), (.03, h+.2+r*spire)], 4, roof, rot=PI/4)
            for a in range(4): win(g, math.sin(a*PI/2)*(r+.03), -math.cos(a*PI/2)*(r+.03), h*.72, .5, 1.2, a*PI/2, c[1 % len(c)])
        else:
            g.lathe([(r*1.1, -deep), (r*1.06, 0)]+[(r*(1.04-.03*i), h*i/4) for i in range(1, 5)], n, lambda i, j: c[(i*3+j*2) % len(c)]); g.lathe([(r*.98, h-.5), (r*1.2, h+.2), (r*1.2, h+.7)], n, c[1 % len(c)]); g.lathe([(r*1.42, h+.6), (r*.7, h+.6+r*spire*.45), (.03, h+.6+r*spire)], n, roof)
            for a in range(4): q = a*PI/2+.4; win(g, math.sin(q)*r*.98, -math.cos(q)*r*.98, h*.66, .4, 1.1, q, c[1 % len(c)])
        top = h+.4+r*spire; g.ico(.16, GOLD, (0, 0, top+.1), sub=0)
        if fl: g.beam((0, 0, top), (0, 0, top+2.6), .07, TIM); flag(g, 0, top+2.1, 2.6, 1., TEAM, '#f2a63b')
    return z+h+r*spire
def zinnen(g, x0, y0, x1, y1, z, c=STONE, w=.6):
    L = math.hypot(x1-x0, y1-y0); n = max(2, int(L/1.5)); rz = math.atan2(y1-y0, x1-x0)
    for i in range(n): t = (i+.5)/n; g.box(L/n*.55, w, .8, c[i % len(c)], (lerp(x0, x1, t), lerp(y0, y1, t), z), rz=rz)
def curtain(g, x0, y0, x1, y1, h=4.2, c=STONE, w=1.1):
    L = math.hypot(x1-x0, y1-y0); n = max(1, int(L/3)); rz = math.atan2(y1-y0, x1-x0)
    for i in range(n): t = (i+.5)/n; g.box(L/n+.02, w, h+3, c[i % len(c)], (lerp(x0, x1, t), lerp(y0, y1, t), -3), .98, rz=rz)
    zinnen(g, x0, y0, x1, y1, h, c, w*.7)
def cross(g, x, y, z, s=1., c=GOLD):
    with g.mat(metal=.5): g.box(.12*s, .12*s, 1.3*s, c, (x, y, z)); g.box(.75*s, .12*s, .14*s, c, (x, y, z+.78*s))

# ---------- Greek kit ----------
def cube(g, w, d, h, at=(0, 0, 0), rz=0, c=None, front_door=None, wins=1, roof='#dcc9a6', par=.45, shut=TEAM, back=True, deep=2.8):
    """A whitewashed house with a flat roof."""
    with g.at(*at, rz=rz):
        c = c or g.r.choice(WHITE); g.box(w, d, h+deep, c, (0, 0, -deep), .985); g.box(w-.5, d-.5, .1, roof, (0, 0, h))
        for s in (-1, 1): g.box(w, .28, par, c, (0, s*(d/2-.17), h)); g.box(.28, d, par, c, (s*(w/2-.17), 0, h))
        for i in range(wins):
            x = (i-(wins-1)/2)*w/max(1, wins)
            if front_door is None or abs(x-front_door) > 1.3: win(g, x, -d/2-.02, h*.42, .62, .85, 0, WHITE[1], shut)
            if back: win(g, x, d/2+.02, h*.42, .62, .85, PI, WHITE[1], shut)
        for s in (-1, 1): win(g, s*(w/2+.0), 0, h*.42, .62, .85, s*PI/2, WHITE[1], shut)
        if front_door is not None: door(g, front_door, -d/2-.02, 0.05, 1.15, 2., 0, TEAM, WHITE[1])
def dome(g, r, at, c=TEAM, drum=.6):
    with g.at(*at): g.cyl(r*1.02, r*1.02, drum, 12, WHITE[0]); g.lathe([(r*math.cos(a), drum+r*.95*math.sin(a)) for a in (0, .35, .7, 1.05, 1.35)]+[(.05, drum+r*.96)], 12, c); g.ico(.16, GOLD, (0, 0, drum+r+.12), sub=0)
def col(g, x, y, z, h, r=.38, c=MARB):
    k = 4; g.box(r*2.7, r*2.7, .25, c[1], (x, y, z)); g.lathe([(r*(1.05-.2*i/k), .25+(h-.65)*i/k) for i in range(k+1)], 9, lambda i, j: c[(i+j) % 3], (x, y, z)); g.cyl(r*.85, r*1.3, .22, 9, c[0], (x, y, z+h-.42)); g.box(r*2.9, r*2.9, .2, c[2], (x, y, z+h-.2))
def tiles(g, w, d, at, rz=0, pitch=.3, ped=TEAM, c=TERRA, over=.45):
    """A low roof with a painted pediment at both gable ends; the ridge runs along x."""
    with g.at(*at, rz=rz):
        h = d*pitch; g.gable(w, d, h, c, (0, 0, 0), over, MARB[0], .22)
        for s in (-1, 1): x = s*(w/2+.04); g.face([(x, -d*.36, .14), (x, d*.36, .14), (x, 0, h*.8)], ped); [g.ico(.2, GOLD, (s*(w/2+over), y, z), sub=0) for y, z in ((0, h+.35), (-d/2-over*.8, .1), (d/2+over*.8, .1))]
        return h
def stoa(g, w, d, h, n, at=(0, 0, 0), rz=0, steps=2, r=.36, m=0, cella=.6, ped=TEAM, roof=True, along=True):
    """A temple or hall with columns along the front. The ridge runs along x when 'along', else front to back."""
    with g.at(*at, rz=rz):
        for i in range(steps): q = (steps-i)*.7; g.box(w+q*2-.7, d+q*2-.7, .36 if i else 3.2, MARB[i % 3], (0, 0, i*.36 if i else -2.84))
        z = steps*.36
        for i in range(n):
            x = lerp(-w/2+r*1.6, w/2-r*1.6, i/(n-1)); col(g, x, -d/2+r*1.6, z, h, r);
            if m: col(g, x, d/2-r*1.6, z, h, r)
        for i in range(1, m+1):
            for s in (-1, 1): col(g, s*(w/2-r*1.6), lerp(-d/2+r*1.6, d/2-r*1.6, i/(m+1)), z, h, r)
        if cella: D = d*cella; y = 0 if m else d/2-D/2-.1; W = w-(3.2 if m else .3)*(1 if w > 6 else .7); g.box(W, D, h, WHITE[1], (0, y, z)); door(g, 0, y-D/2-.04, z, 1.5, h*.7, 0, TEAM, MARB[2])
        g.box(w+.3, d+.3, .5, MARB[2], (0, 0, z+h)); g.box(w+.34, d+.34, .16, TEAM, (0, 0, z+h+.16)); z += h+.5
        if roof: z += tiles(g, w, d, (0, 0, z), 0, .3, ped) if along else tiles(g, d, w, (0, 0, z), PI/2, .3, ped)
        return z
def awning(g, x, y, z, w=3., L=1.8, rz=0, c=TEAM):
    with g.at(x, y, z, rz=rz):
        with g.mat(trans=.2):
            n = max(3, int(w/.6))
            for i in range(n): a, b = lerp(-w/2, w/2, i/n), lerp(-w/2, w/2, (i+1)/n); g.face([(a, 0, 0), (b, 0, 0), (b, -L, -.55), (a, -L, -.55)], c if i % 2 == 0 else WHITE[0])
        for s in (-1, 1): g.beam((s*(w/2-.05), -L+.05, -z), (s*(w/2-.05), -L+.05, -.55), .06, '#8a6238')
def bronze(g, x, y, z, s=1., arm=True, c='#b98a4a'):
    """A standing statue."""
    with g.at(x, y, z, sc=s):
        g.box(1.3, 1.3, 1.2, MARB[1], (0, 0, 0)); g.lathe([(.34, 1.2), (.4, 1.9), (.3, 2.6), (.42, 3.2), (.2, 3.55)], 7, c); g.ico(.24, c, (0, -.02, 3.8), sub=1, jit=.04); g.beam((-.36, 0, 3.25), (-.62, -.3, 2.5), .11, c, 5)
        g.beam((.36, 0, 3.25), (.75, -.25, 4.1), .11, c, 5) if arm else g.beam((.36, 0, 3.25), (.62, -.3, 2.5), .11, c, 5)

# ================= Germans =================
def g_hearth1(g):
    slab(g, 25, 21, '#a9a198'); fach(g, 11, 7, 1, (-3, 4.4, 0), stone=False, fh=3.2, chim=3.4, over=.9); bowl(g, 5.8, -3.4, .2, 1.15); jetty(g, -2.5, 24, 5); pole(g, -10.5, -8.4, .2, 9)
    for q in ((-8.6, -2, 1.3, .2), (-7.1, -2.6, 1.1, .7), (-8.3, -1.8, .9, .4)): crate(g, q[0], q[1], .2+(1.3 if q[2] == .9 else 0), q[2], q[3])
    for x, y in ((8.6, 3.4), (9, 4.8), (7.8, 4.4)): barrel(g, x, y, .2, 1.15)
    for i in range(6): g.beam((5.8+.45*(i % 3), 6, .45+.42*(i//3)), (5.8+.45*(i % 3), 9, .45+.42*(i//3)), .22, '#b07c44', 6)
    sacks(g, 2.8, -.2, .2)
def g_hearth2(g):
    slab(g, 25, 21, STONE[1]); fach(g, 12, 7.6, 2, (-3.6, 4.6, 0), chim=3.8, fh=3.); fach(g, 5.4, 5, 1, (-8.6, -2.4, 0), PI/2, stone=False, fh=2.6, front_door=None); bowl(g, 5.6, -3.4, .2, 1.45); jetty(g, -2.5, 28, 6); jetty(g, 7.5, 18, 4)
    gtower(g, 8.4, 5.6, 2.6, 11, spire=3., fl=True); curtain(g, -12, 9.9, 12, 9.9, 3.); pole(g, -11.4, -9.4, .2, 10)
    for q in ((1.6, -6.6, 1.2, .4), (3, -7.4, 1., .1), (-4, -7.6, 1.1, .3)): crate(g, *q[:2], .2, *q[2:])
    for x, y in ((9.8, -.6), (10.4, .8), (-11, 2.2)): barrel(g, x, y, .2, 1.2)
def g_hearth3(g):
    slab(g, 25, 21, STONE[1]); g.box(13, 9, 11, STONE[0], (-3, 4.6, 0), .985); zinnen(g, -9.4, .2, 3.4, .2, 11); zinnen(g, -9.4, 9, 3.4, 9, 11); zinnen(g, -9.4, .2, -9.4, 9, 11); zinnen(g, 3.4, .2, 3.4, 9, 11); fach(g, 9.5, 6, 1, (-3, 4.6, 10.6), stone=False, front_door=None, deep=.2, fh=2.8)
    for i in range(4):
        for z in (3.4, 7.2): arch_win(g, -7.6+i*3.06, .02, z, .9, 2.)
    door(g, -3, 0, .2, 2.4, 3.2); [g.box(1.3, .1, 4.6, TEAM, (x, -.12, 5.2)) for x in (-5.9, -.1)]; bowl(g, 5.8, -3.6, .2, 1.75); jetty(g, -2.5, 30, 6.5); jetty(g, 7.5, 20, 4.5)
    for x, y, h in ((-9.8, .2, 14), (3.8, 9.2, 15), (-9.8, 9.2, 13)): gtower(g, x, y, 1.6, h, spire=3.4)
    gtower(g, 9., 6., 2.8, 18, spire=3.2, fl=True); curtain(g, -12, -9.6, -12, 9.9, 3.6); curtain(g, 3.8, 9.9, 12, 9.9, 3.6); gtower(g, -11.6, -9.4, 1.4, 6, spire=2.6)
    for q in ((1.6, -6.6, 1.2, .4), (3, -7.4, 1., .1)): crate(g, *q[:2], .2, *q[2:])
def g_house1(g): slab(g, 8, 7, '#a08a68', h=.05); fach(g, 6.6, 5.2, 1, (0, .3, 0), stone=False, fh=2.6, chim=1.9, front_door=-.9, over=.8); [g.beam((3.9, -1.6+.36*i, .25+.34*k), (3.9, -1.2+.36*i, .25+.34*k), .16, '#b07c44', 6) for k in range(3) for i in range(7-k)]; barrel(g, -3.6, -2.6, .05, .9)
def g_house2(g):
    slab(g, 8, 7, STONE[1], h=.1); fach(g, 6.8, 5.4, 2, (0, .3, 0), chim=1.9, front_door=-.9, fh=2.6); dormer(g, 1.2, -1.75, 7.35, 1.5); g.box(1.8, .5, .35, TIM, (1.5, -2.95, 3.6)); [g.ico(.24, ('#9a4a4c', '#a88a4c')[i % 2], (.9+i*.4, -3., 4.05), sub=0) for i in range(4)]; barrel(g, -3.6, -2.6, .1, .9); g.box(.5, .1, .9, TEAM, (-2.7, -3.2, 2.7))
def g_well(g):
    ring(g); tim = '#6b4a30'
    for s in (-1, 1): g.box(.28, .28, 3.1, tim, (s*1.62, 0, 1.3)); g.beam((s*1.62, 0, 3.4), (s*.9, 0, 4.2), .09, tim)
    g.beam((-1.75, 0, 2.95), (1.95, 0, 2.95), .17, '#8a6238', 8); g.beam((1.95, 0, 2.95), (1.95, -.55, 2.7), .06, '#555b62'); g.beam((1.95, -.55, 2.7), (2.35, -.55, 2.7), .07, '#caa06a'); g.gable(3.9, 2.9, 1.6, TEAM, (0, 0, 4.1), .35, PLASTER[0], .2); pail(g, 2.4, 1.2, .1); pail(g, -2.35, -1.5, .1)
def g_store(g):
    slab(g, 11, 9, '#a08a68', h=.1); fach(g, 9, 6.4, 1, (0, .8, 0), stone=False, fh=3.3, front_door=None, shut=None, pitch=.7, wins=False); g.box(3.4, .3, 2.9, '#6b4426', (0, -2.5, .4)); g.beam((-1.7, -2.7, .5), (1.7, -2.7, 3.2), .1, TIM); g.beam((1.7, -2.7, .5), (-1.7, -2.7, 3.2), .1, TIM)
    g.box(1.6, 1., 1.6, '#6b4426', (0, -2.6, 4.6)); g.beam((0, -2.2, 7.2), (0, -4.2, 7.2), .13, TIM); g.beam((0, -4., 7.2), (0, -4., 4.6), .03, '#d9c79a'); crate(g, 0, -4., 3.6, .95, .2)
    for q in ((-3.6, -3.5, 1.2, .1), (-2.4, -3.8, .9, .5), (3.7, -3.4, 1.3, .2), (3.6, -3.5, .9, .5)): crate(g, *q[:2], .1+(1.3 if q[0] == 3.6 else 0), *q[2:])
    sacks(g, 1.8, -3.7); barrel(g, -4.8, -2.7, .1, 1.1)
def g_farm(g):
    import plots; beds(g, '#e8c04a', '#dcae3c', '#8fbf45'); fach(g, 5, 3.8, 1, (5.3, 4.3, .1), stone=False, fh=2.3, shut=None, front_door=0, deep=1); fence(g, ((-8.8, -7.3), (8.8, -7.3), (8.8, 7.3), (-8.8, 7.3), (-8.8, -7.3))); scare(g, -5.4, 4.6); hay(g, 1.3, 5.6); plots.tufts(g, (-8.3, 3., .8, True, .2), (-8.3, -1.6, .7, True, .2), (8.2, 1.4, .8, True, .2), (8.3, -3.6, .7, True, .2), (-1.2, 6.8, .8, True, .2)); plots.bed(g, -5., 6.6, 4.4, .8, 'cabbage')
def g_fisher(g):
    g.box(7.4, 6, 3, STONE[1], (0, 1.6, -2.8), .98); fach(g, 5.8, 4., 1, (0, 2.3, 0), stone=False, fh=2.4, shut=None, front_door=0); planks(g)
    for s in (-1, 1): fishrack(g, s*2.5, -.8)
    barrel(g, 3.3, 1., .2, 1.1); crate(g, -3.3, 1.2, .2, 1., .3); crate(g, .7, -9.6, .26, .8, .3)
def g_forester(g):
    slab(g, 8, 6.6, '#8d8272', .4, .1)
    for i in range(6):
        z = .45+i*.46; c = ('#8a5a34', '#7d5030')[i % 2]
        for y in (-1.6, 2.8): g.beam((-3.1, y, z), (3.1, y, z), .26, c, 7)
        for x in (-2.8, 2.8): g.beam((x, -2., z+.2), (x, 3.2, z+.2), .26, c, 7)
    g.gable(6.4, 5., 3.6, TEAM, (0, .6, 3.2), .7, '#a87a4c', .28); door(g, .6, -1.9, .3, 1.3, 2.1); win(g, -1.4, -1.9, 1.4, .7, .8); g.box(.9, .9, 4.4, STONE[2], (2.2, 2.2, 3.4)); logpile(g, -3., -2.7); stump(g, 2.6, -2.7)
    for x, y in ((-3.5, .6), (3.5, 1.2)): spruce(g, x, y, .1, .55)
def g_hunter(g):
    slab(g, 8.4, 7, '#8d7f68', 0, .1); fach(g, 6., 4.6, 1, (.3, .8, 0), stone=False, fh=2.5, shut=None, front_door=-.8, pitch=.95, roof='#7a5a38'); g.box(3.4, .2, .7, TEAM, (.3, -1.75, 2.3))
    antlers(g, .3, -2.1, 4.); rack(g, -3.2, -1.4, .1, .5, 3); hide(g, 3.2, -2.6, .3); hide(g, -3., 2.7, 2.6)
    with g.mat(emit=.9): g.ico(.3, '#ff9a3c', (1.7, -2.9, .35), sub=0)
    for i in range(6): a = i*PI/3; g.ico(.2, STONE[i % 3], (1.7+.5*math.cos(a), -2.9+.5*math.sin(a), .15), sub=0)
def g_workshop(g):
    slab(g, 9, 7.6, STONE[1], .2, .1); fach(g, 4.6, 5.6, 2, (2., .7, 0), front_door=0, stone=True, fh=2.5, pitch=.72)
    for x in (-4., -.6):
        for y in (-2.2, 3.4): g.box(.32, .32, 3.1, TIM, (x, y, .1))
    with g.at(-2.2, .6, 3.1, rx=0): g.gable(4, 6.2, 1.9, TEAM, (0, 0, 0), .3, '#c79a62', .22)
    g.box(2.6, 1., 1., '#a87a4c', (-2.4, 1.6, .1)); g.box(.24, .5, .1, '#8d979f', (-2.9, 1.5, 1.1)); g.box(.8, .5, .3, '#caa06a', (-1.9, 1.6, 1.1)); wheel(g, -3.6, -1.6, .1); wheel(g, -1.4, -2.5, .1, .5); logpile(g, -3.2, 2.9); crate(g, 3.8, -3., .1, 1., .2); barrel(g, -4.2, -2.9, .1, 1.1)
def g_lookout(g):
    slab(g, 5.4, 5.4, STONE[2], 0, .1); g.box(3.8, 3.8, 6.4, STONE[0], (0, 0, 0), .93); [g.box(.9, .1, .45, STONE[i % 3], (g.r.uniform(-1.3, 1.3), -1.9+.02*i*0, .5+i*.6)) for i in range(9)]; door(g, 0, -1.92, .1, 1., 1.9)
    fach(g, 4.2, 4.2, 1, (0, 0, 6.2), stone=False, fh=2.6, front_door=None, deep=.1, pitch=1.05, over=.5); [g.beam((x*1.75, y*1.75, 5.2), (x*2.1, y*2.1, 6.4), .12, TIM) for x in (-1, 1) for y in (-1, 1)]; g.beam((0, 0, 13), (0, 0, 15.6), .07, TIM); flag(g, 0, 15., 2.2, .9, TEAM, '#f2a63b')
def g_barracks(g):
    slab(g, 14, 11, '#a08a68', 0, .1); fach(g, 11, 5.4, 2, (-.6, 2.4, 0), fh=2.8, front_door=0, chim=-3.6); gtower(g, 5.6, 2.4, 1.7, 9, spire=3., fl=True); [g.box(1.1, .1, 2.8, TEAM, (x, -.62, 3.2)) for x in (-3.4, 2.2)]
    fence(g, ((-6.6, -.8), (-6.6, -5.1), (-1.6, -5.1))); fence(g, ((1.6, -5.1), (6.6, -5.1), (6.6, -.2)), 1.2); dummy(g, -4.4, -2.7, .1); dummy(g, -2.2, -3.2, .1); rack(g, 4., -2.4, .1); [shield(g, -4.4+i*1.5, -.65, 1.6) for i in range(2)]; barrel(g, 5.6, -4.2, .1, 1.)
def g_archery(g):
    slab(g, 14, 11, '#8fa45c', 0, .05); fach(g, 7.4, 4.8, 1, (-2.6, 2.8, 0), stone=False, fh=3., front_door=1.6, chim=-2.2); fach(g, 3.8, 3.8, 2, (3.4, 3.2, 0), fh=2.7, front_door=None, pitch=1.1);
    for i, x in enumerate((-4.6, -1.8, 1.)): target(g, x, -3.6+.3*(i % 2), .05, .1*(i-1))
    fence(g, ((-6.6, 0), (-6.6, -5.1), (6.6, -5.1), (6.6, 1)), 1.); rack(g, 4.6, -1.8, .1, -.5, 3); hay(g, 5.4, -3.8, 0, .7); g.box(.9, .1, 2., TEAM, (3.4, 1., 3.4))
def g_stable(g):
    slab(g, 14, 11, '#a58a62', 0, .05); fach(g, 11.6, 5., 1, (0, 2.8, 0), stone=False, fh=3.4, front_door=None, wins=False, pitch=.8);
    for i, x in enumerate((-4., -1.35, 1.35, 4.)): g.box(1.7, .2, 2.6, DARK, (x, .24, .4)); g.box(1.8, .3, 1.3, '#8a6238', (x, .16, .4)); horse_head(g, x, .1, 1.9, 0, ('#7a4a2a', '#4a3226', '#a87a4c', '#d8cbb4')[i]) if i != 2 else None
    fence(g, ((-6.6, 0), (-6.6, -5.1), (6.6, -5.1), (6.6, 0)), 1.4); trough(g, -3.8, -2.6, .05, .2); hay(g, 4.6, -2.6, 0, .95); hay(g, 3.4, -3.6, 0, .6); g.box(3.6, .16, .9, TEAM, (0, .02, 3.)); pole(g, 6.2, -4.7, 0, 5.4, 2.2, 1.)
def g_smithy(g):
    slab(g, 10, 8.4, STONE[1], 0, .1); fach(g, 5., 5.8, 2, (2.2, .8, 0), front_door=0, fh=2.6); forge(g, -2.6, 2.2, .1)
    for x in (-4.4, -.6):
        for y in (-2.4, 3.6): g.box(.34, .34, 3.1, TIM, (x, y, .1))
    g.gable(4.4, 6.8, 1.7, SLATE, (-2.5, .6, 3.1), .3, '#c79a62', .22) if False else g.hip(4.4, 6.6, 1.5, TEAM, (-2.5, .6, 3.2), .35, 0); anvil(g, -2.6, -.9, .1); rack(g, 3., -3.4, .1, 0, 4); barrel(g, -4.4, -3.3, .1, 1.1); [shield(g, 4.6-i*1.2, -2.2, 1.6, .5) for i in (0,)]; g.box(1.6, .9, .6, '#3a3634', (-.9, -3.4, .1), .8)
def g_temple(g):
    slab(g, 11, 14, STONE[1], 0, .15); W = '#e9e0cc'; g.box(6.4, 9.4, 6, W, (0, 1.6, 0), .99); g.gable(9.6, 6.6, 4.6, TEAM, (0, 0, 0), .5, W, .28) if False else None
    with g.at(0, 1.6, 6, rz=PI/2): g.gable(9.4, 6.4, 4.8, TEAM, (0, 0, 0), .45, W, .28)
    gtower(g, 0, -4.4, 1.75, 12, sq=True, spire=4.4, c=(W, '#ddd3bd', '#f1e9d8')); cross(g, 0, -4.4, 20.1, 1.1); door(g, 0, -6.2, .15, 1.8, 2.9); g.lathe([(.9, 0), (.9, .12)], 12, GOLD) if False else None
    for s in (-1, 1):
        for i in range(3): arch_win(g, s*3.22, -1.4+i*2.9, 1.8, 1., 2.8, s*PI/2); g.box(.7, .5, 4.6, STONE[0], (s*3.5, -2.8+i*2.9, 0), .7)
        g.box(.7, .5, 4.6, STONE[0], (s*3.5, 5.9, 0), .7)
    g.lathe([(2.4, 0), (2.4, 4.4), (2.7, 4.4), (.05, 7.4)], 8, lambda i, j: TEAM if i == 2 else W, (0, 6., 0)); spruce(g, 4.6, -5.4, .1, .7); spruce(g, -4.6, -5.4, .1, .7)
    for i, (x, y) in enumerate(((4.4, 4.6), (4.8, 2.6), (-4.6, 4.4))): g.box(.6, .16, .9, STONE[i % 3], (x, y, .1), .8)
def g_dock(g):
    g.box(12, 7.6, 3, STONE[1], (0, 1.8, -2.8), .98); fach(g, 6.4, 4.6, 2, (-2.4, 2.9, 0), fh=2.5, front_door=1.); slip(g); crane(g, 3.6, .6, .2); crate(g, 4.8, 3.6, .2, 1.3, .2); crate(g, 3.4, 4.2, .2, 1.1, .6); barrel(g, 1.8, 4.4, .2, 1.1); logpile(g, 4.4, 5., .2); pole(g, -5.6, -1.4, .2, 6.5, 2.4, 1.)

def g_palatinate(g):
    slab(g, 22, 15, STONE[1], 0, .2); g.box(17, 7.6, 8, STONE[0], (0, 2.6, 0), .99); g.gable(17, 7.6, 5.4, TEAM, (0, 2.6, 8), .7, STONE[1], .32)
    with g.at(0, 1.2, 0): g.box(5.2, 7, 9.4, STONE[2], (0, 0, 0), .99)
    with g.at(0, .9, 9.4, rz=PI/2): g.gable(7.6, 5.2, 4.4, TEAM, (0, 0, 0), .5, STONE[1], .3)
    for x in (-7., -5., -3.6, 3.6, 5., 7.): arch_win(g, x, -1.24, 4.3, 1., 2.6); win(g, x, -1.24, 1.5, .7, .9, 0, STONE[1])
    for x in (-1.3, 0, 1.3): arch_win(g, x, -2.34, 5., .9, 3.2)
    door(g, 0, -2.3, 1.6, 1.8, 2.7); [g.box(4.6-.0*i, .8, 1.6-.27*i, STONE[i % 3], (0, -2.9-.55*i, 0)) for i in range(6)]
    for s in (-1, 1): gtower(g, s*9.2, 2.4, 1.9, 13, spire=3.2, fl=s > 0); bronze(g, s*4., -5.2, .2, 1., True, '#7f9a8a'); spruce(g, s*9.4, -5., .1, .9); g.box(1.2, .1, 3.6, TEAM, (s*8.6, -1.3, 2.6)) if False else None
def g_corvey(g):
    slab(g, 16, 20, STONE[1], 0, .2); c = ('#c98f6c', '#bd8462', '#d39b78'); g.box(7.4, 12, 7.6, c[0], (0, 2.6, 0), .99)
    with g.at(0, 2.6, 7.6, rz=PI/2): g.gable(12, 7.4, 4.8, TEAM, (0, 0, 0), .45, c[2], .3)
    g.box(10, 4.4, 11, c[1], (0, -5.6, 0), .99); [arch_win(g, x, -7.84, 7., .8, 2.) for x in (-1.6, 0, 1.6)]; [arch_win(g, x, -7.84, 3.6, .8, 1.8) for x in (-1.6, 0, 1.6)]; door(g, 0, -7.8, .2, 1.8, 2.7)
    for s in (-1, 1):
        gtower(g, s*3.7, -5.6, 1.9, 16, sq=True, spire=3.6, c=c); cross(g, s*3.7, -5.6, 23., .9)
        for i in range(4): arch_win(g, s*3.72, -1.6+i*2.9, 2.6, 1., 2.8, s*PI/2)
        fach(g, 6, 3, 1, (s*5.9, 4.6, 0), PI/2, stone=False, fh=2.4, front_door=None)
    for x, y in ((-6.6, -1.6), (6.6, -1.6)): spruce(g, x, y, .1, .8)
    g.lathe([(2.6, 0), (2.6, 5), (2.9, 5), (.05, 8.4)], 8, lambda i, j: TEAM if i == 2 else c[j % 3], (0, 8.6, 0))
def g_marksburg(g):
    g.lathe([(12.4, -3), (11.6, .5), (10.4, 1.8), (9.6, 2.2)], 11, lambda i, j: ('#8d8478', '#9a9184', '#a39a8c')[(i+j) % 3])
    with g.at(0, 0, 2.):
        g.box(6, 6, 15, STONE[0], (-1, 2.4, 0), .96); zinnen(g, -4., -.5, 2., -.5, 15); zinnen(g, -4., 5.3, 2., 5.3, 15); zinnen(g, -4, -.5, -4, 5.3, 15); zinnen(g, 2, -.5, 2, 5.3, 15); g.box(3.8, 3.8, 3.4, STONE[2], (-1, 2.4, 15)); g.lathe([(3.1, 18.4), (1.2, 20.6), (.05, 23.4)], 4, TEAM, (-1, 2.4, 0), PI/4); g.beam((-1, 2.4, 23), (-1, 2.4, 26.4), .09, TIM); flag(g, -1, 25.6, 3.4, 1.3, TEAM, '#f2a63b', 2.4)
        for z in (4.6, 8.4, 12): arch_win(g, -1, -.52, z, .7, 1.7)
        fach(g, 7, 4.4, 1, (4.6, 3.4, 2.4), PI/2, stone=False, fh=3., front_door=None, deep=3.4); P = [(-7.4, -4.8), (-7.4, 6.2), (3.4, 8.), (7.6, 4.), (7.2, -4.4)]
        for a, b in zip(P, P[1:]): curtain(g, *a, *b, 4.4)
        curtain(g, *P[0], -2.2, -6.6, 4.4); curtain(g, 2.2, -6.6, *P[-1], 4.4); g.box(4.6, 2.6, 6.2, STONE[1], (0, -6.4, -1)); zinnen(g, -2.2, -7.5, 2.2, -7.5, 5.2); door(g, 0, -7.7, -.4, 2.2, 3.2)
        for x, y in (P[0], P[1], P[-1]): gtower(g, x, y, 1.7, 6.6, spire=2.8)
    g.box(3., 3.4, 2., STONE[2], (0, -9.4, -.6), .9)
def stepgable(g, x, y, w, h, d, c=BRICK, z=0, arch=True):
    with g.at(x, y, z):
        g.box(w, d, h, c[0], (0, 0, 0)); H = w*.95; g.gable(d, w, H, TEAM, (0, 0, h), 0, c[1], .22) if False else None
        with g.at(0, .3, h, rz=PI/2): g.gable(d-.6, w-.2, H*.86, TEAM, (0, 0, 0), .2, c[1], .24)
        n = 5
        for i in range(n): q = w*(1-i/n); g.box(q, .5, H/n+.06, c[i % 3], (0, -d/2+.1, h+i*H/n)); g.box(q+.12, .6, .14, WHITE[1], (0, -d/2+.1, h+(i+1)*H/n-.05))
        for i in range(3):
            for k in range(2): win(g, (i-1)*w*.29, -d/2-.03, 3.4+k*2.4, .7, 1.2, 0, WHITE[1]) if 3.4+k*2.4 < h-.6 else None
        for i in (-.5, .5): arch_win(g, i*w*.32, -d/2-.16, h+.5, .7, 1.6, frame=WHITE[1])
        if arch: door(g, 0, -d/2-.04, .1, 1.5, 2.4, 0, '#4a5a4a', WHITE[1])
def g_kontor(g):
    slab(g, 20, 15, STONE[1], 0, .2); stepgable(g, -5.6, 2.2, 5.6, 7.4, 9); stepgable(g, .2, 2.4, 5.8, 8.6, 9, ('#8f4a38', '#9c5440', '#84442f')); stepgable(g, 6., 2.2, 5.6, 7., 9, ('#b87a4c', '#ac7044', '#c4865a')); crane(g, 7.6, -5., .2)
    for q in ((-7.6, -5, 1.4, .2), (-6., -5.4, 1.2, .5), (-7.4, -5, 1., .4), (3., -5.4, 1.3, .1), (1.5, -5.8, 1.1, .6)): crate(g, q[0], q[1], .2+(1.4 if q[2] == 1. else 0), q[2], q[3])
    for i in range(5): barrel(g, -3.6+.9*i, -4.4-(i % 2)*.9, .2, 1.15)
    sacks(g, 4.4, -4.6, .2); pole(g, -9.2, -6.6, .2, 9)
def g_zeughaus(g):
    slab(g, 21, 16, STONE[1], 0, .2); g.box(16.4, 9.6, 6.6, '#c9a27c', (0, 2., 0), .995); g.gable(16.4, 9.6, 9.6, TEAM, (0, 2., 6.6), .6, '#d3ad86', .34)
    for k in range(3):
        for i in range(5-k): dormer(g, (i-(4-k)/2)*2.9, -1.5+k*1.45, 7.4+k*2.55, 1.3)
    for x in (-6.6, -4.4, 4.4, 6.6): win(g, x, -2.84, 1.6, .9, 1.2, 0, STONE[1]); win(g, x, -2.84, 4.2, .9, 1.2, 0, STONE[1])
    g.box(5, 2.6, 6.8, STONE[0], (0, -3.6, 0)); door(g, 0, -4.94, .2, 2.4, 3.4); shield(g, 0, -5., 5.3, .8); zinnen(g, -2.4, -4.8, 2.4, -4.8, 6.8)
    for s in (-1, 1): gtower(g, s*3.7, -4., 1.7, 9, spire=3.4, fl=s > 0); rack(g, s*7.6, -5.2, .2, s*.2, 5)
    for x in (-5.4, 5.8): # two field guns of their time: ballistae
        with g.at(x, -6.6, .2): g.beam((0, 1., .3), (0, -1.4, .8), .14, TIM); g.beam((-1.1, -1., 1.1), (0, -1.2, .8), .09, '#8a6238'); g.beam((1.1, -1., 1.1), (0, -1.2, .8), .09, '#8a6238'); wheel(g, -.6, .2, 0, .5); wheel(g, .6, .2, 0, .5)
def spire(g, x, y, z, w, h, c):
    g.box(w, w, h*.4, c[0], (x, y, z), .94); [arch_win(g, x+math.sin(a)*w*.49, y-math.cos(a)*w*.49, z+h*.08, w*.42, h*.26, a, frame=c[2]) for a in (0, PI/2, PI, -PI/2)]
    for a in (-1, 1):
        for b in (-1, 1): g.lathe([(w*.12, 0), (w*.12, h*.12), (.02, h*.26)], 5, c[1], (x+a*w*.43, y+b*w*.43, z+h*.36))
    g.lathe([(w*.52, 0), (w*.26, h*.3), (.04, h*.62)], 8, lambda i, j: c[(i+j) % 3], (x, y, z+h*.39)); cross(g, x, y, z+h*1.0, .9)
def g_cologne(g):
    c = ('#8f8a84', '#a39e96', '#b7b1a6'); slab(g, 17, 23, STONE[1], 0, .2); g.box(6.4, 16, 10, c[1], (0, 2.4, 0)); g.box(10.4, 14, 5.4, c[0], (0, 3., 0)); g.box(15, 4.6, 10, c[1], (0, 4., 0))
    with g.at(0, 2.4, 10, rz=PI/2): g.gable(16, 6.4, 5, TEAM, (0, 0, 0), .3, c[2], .3)
    g.gable(15, 4.6, 3.9, TEAM, (0, 4., 10), .3, c[2], .3)
    for s in (-1, 1):
        g.box(4.2, 4.2, 13, c[1], (s*2.9, -7.4, 0), .97); [arch_win(g, s*2.9, -9.5, z, 1.1, 2.8, frame=c[2]) for z in (4.6, 8.8)]; [arch_win(g, s*4.98, -7.4, z, 1.1, 2.8, s*PI/2, frame=c[2]) for z in (1.4, 5, 9)]; spire(g, s*2.9, -7.4, 13, 3.6, 16, c)
        for i in range(4):
            if i == 2: continue
            y = -3.4+i*3.6; g.box(.6, .7, 7.6, c[2], (s*5.6, y, 0), .8); g.beam((s*5.5, y, 7), (s*3.2, y, 9.2), .2, c[2]); g.lathe([(.3, 0), (.02, 1.6)], 5, c[2], (s*5.6, y, 7.6)); arch_win(g, s*5.24, y+1.8, 1.4, 1.2, 3., s*PI/2, frame=c[2]) if y+1.8 < 1 or y > 5 else None
        arch_win(g, s*7.54, 4., 2., 2., 6., s*PI/2, 1.3, c[2])
    arch_win(g, 0, -8.4, 5., 1.6, 4.4, 0, 1.4, c[2]); g.box(1.8, 2., 10, c[1], (0, -7.2, 0)); door(g, 0, -8.4, .2, 1.6, 3.2); g.lathe([(3.6, 0), (3.5, 8.6), (3.8, 8.6), (.05, 12.6)], 8, lambda i, j: TEAM if i == 2 else c[(i+j) % 3], (0, 10., 0)); g.lathe([(.7, 0), (.4, 1.6), (.03, 5)], 6, SLATE, (0, 4, 14.4)); cross(g, 0, 4, 19.2, .7)
def g_aachen(g):
    c = ('#cfc3ac', '#bfb299', '#ddd2bd'); slab(g, 17, 23, STONE[1], 0, .2); g.lathe([(6.6, 0), (6.5, 7)], 8, lambda i, j: c[j % 3], (0, 0, 0), PI/8); g.lathe([(6.9, 7), (4.6, 8.8)], 8, SLATE, (0, 0, 0), PI/8); g.lathe([(4.6, 8.4), (4.5, 13)], 8, lambda i, j: c[(j+1) % 3], (0, 0, 0), PI/8)
    g.lathe([(5., 13), (4.8, 14.6), (3.6, 16.8), (1.6, 18.2), (.9, 19.4), (.9, 20.6), (1.2, 20.8), (.05, 23.4)], 8, TEAM, (0, 0, 0), PI/8)
    for i in range(8):
        a = i*PI/4; arch_win(g, 4.22*math.sin(a), -4.22*math.cos(a), 9.4, 1.2, 2.8, a, frame=c[2]); arch_win(g, 6.06*math.sin(a), -6.06*math.cos(a), 2.6, 1.3, 3., a, frame=c[2]) if i not in (0, 4) else None
        with g.at(0, 0, 13.4, rz=a): g.gable(1.4, 2.2, 1.6, GOLD, (0, -4.4, 0), .05, c[2], .1) if False else g.face([(-1.3, -4.75, 0), (1.3, -4.75, 0), (0, -4.6, 2.1)], GOLD)
    with g.mat(metal=.6): g.ico(.42, GOLD, (0, 0, 23.6), sub=1, jit=.03)
    cross(g, 0, 0, 24, 1.1); gtower(g, 0, -8.4, 2., 15, sq=True, spire=4.6, c=c); door(g, 0, -10.5, .2, 1.8, 3.); cross(g, 0, -8.4, 24.2, 1.); g.box(5.6, 7, 10.4, c[1], (0, 7.6, 0))
    with g.at(0, 7.4, 10.4, rz=PI/2): g.gable(7, 5.6, 4.6, TEAM, (0, 0, 0), .4, c[2], .3)
    for s in (-1, 1): [arch_win(g, s*2.84, 5.8+i*2.2, 2.4, 1.2, 7., s*PI/2, 1.4, c[2]) for i in range(3)]; bronze(g, s*5.4, -8.6, .2, 1., True, GOLD); spruce(g, s*7., 5., .1, .9)
def g_swan(g):
    W = ('#f1ede4', '#e4dfd3', '#faf7f0'); g.lathe([(13, -3), (12.2, .6), (10.6, 2.2), (9.8, 2.6)], 12, lambda i, j: ('#8d8478', '#9a9184', '#a39a8c')[(i+j) % 3])
    with g.at(0, 0, 2.4):
        g.box(6.4, 12, 13, W[0], (-3, 2.4, 0), .99)
        with g.at(-3, 2.4, 13, rz=PI/2): g.gable(12, 6.4, 5.4, TEAM, (0, 0, 0), .4, W[2], .3)
        for z in (3, 6.2, 9.4): [arch_win(g, x, -3.64, z, .8, 2.) for x in (-4.6, -3, -1.4)]; [arch_win(g, -6.22, -1.6+i*2.6, z, .8, 2., -PI/2) for i in range(4)]
        g.box(8, 5, 8, W[1], (3.6, 4.6, 0), .99); g.gable(8, 5, 4, TEAM, (3.6, 4.6, 8), .4, W[2], .3); [arch_win(g, 1.6+i*2, 2.06, 4, .8, 2.) for i in range(3)]
        gtower(g, .9, .2, 1.7, 21, spire=4.4, c=W, fl=True); gtower(g, -6.2, -3.6, 1.2, 15, spire=4.2, c=W); gtower(g, .1, -3.6, 1.2, 14, spire=4.2, c=W); gtower(g, 7.6, 6.8, 1.5, 13, spire=4., c=W); gtower(g, -6.2, 8.4, 1.3, 16, spire=4.2, c=W)
        P = [(.6, -7.2), (7.8, -5.4), (8., 2.4)]; [curtain(g, *a, *b, 3.4, W, .9) for a, b in zip(P, P[1:])]; g.box(3.8, 2.4, 6.4, BRICK[2], (4.4, -6.6, -1)); door(g, 4.4, -7.84, -.6, 1.8, 2.8); [gtower(g, 4.4+s*2., -6.6, .8, 6.2, spire=3.8, c=W) for s in (-1, 1)]
    g.box(2.6, 4., 2.4, STONE[2], (4.4, -10., -.8), .9); [spruce(g, x, y, 1.4, .9) for x, y in ((-8.6, -6.4), (-10, .6), (9.6, 5))]

# ================= Greeks =================
def h_hearth1(g):
    slab(g, 25, 21, '#d8ccb4'); cube(g, 7, 6, 4, (-5, 5, .2), front_door=0, wins=2); cube(g, 5, 5, 3.2, (1.6, 5.6, .2), wins=1); awning(g, 1.6, 3.1, 2.9, 4, 2); bowl(g, 5.8, -3.4, .2, 1.15, MARB); jetty(g, -2.5, 24, 5); pole(g, -10.5, -8.4, .2, 9); olive(g, 9, 6, .2, 1.2)
    for q in ((-8.6, -2, 1.3, .2), (-7.1, -2.6, 1.1, .7), (-8.3, -1.8, .9, .4)): crate(g, q[0], q[1], .2+(1.3 if q[2] == .9 else 0), q[2], q[3])
    for i, (x, y) in enumerate(((8.4, 1.4), (9.2, .8), (9, 2), (-1.2, 1.6), (-.4, 1.2))): pot(g, x, y, .2, 1.1, ('#c8703f', '#b8623a')[i % 2])
def h_hearth2(g):
    slab(g, 25, 21, MARB[1]); stoa(g, 13, 7.4, 5, 7, (-4, 5, .2), cella=.55); cube(g, 5.2, 5.2, 6.4, (6.6, 6.2, .2), wins=1); dome(g, 2.3, (6.6, 6.2, 6.6)); bowl(g, 5.8, -3.6, .2, 1.5, MARB); jetty(g, -2.5, 28, 6); jetty(g, 7.5, 18, 4); cube(g, 4.6, 5, 3.4, (-9.4, -2.6, .2), wins=1, front_door=None); awning(g, -9.4, -5.1, 3., 3.6, 1.8)
    bronze(g, 1.6, -7.6, .2, 1.1); pole(g, -11.4, -9.4, .2, 10); [cypr(g, x, 9.2, .2, .9) for x in (3, 10.6, 11.6)]; [pot(g, 9.4+.8*(i % 2), .4+.8*i, .2, 1.1) for i in range(3)]; crate(g, 3.4, -7.6, .2, 1.2, .3)
def h_hearth3(g):
    slab(g, 25, 21, MARB[1]); g.box(16, 10, 3.6, MARB[0], (-3.4, 4.8, 0), .97); stoa(g, 13.6, 7.4, 5.6, 7, (-3.4, 5, 3.6), steps=1, m=2, cella=.5, r=.42); [g.box(6-.5*i, .8, 3.6-.6*i, MARB[i % 3], (-3.4, -.6-.6*i, 0)) for i in range(6)]; bowl(g, 5.8, -4., .2, 1.8, MARB); jetty(g, -2.5, 30, 6.5); jetty(g, 7.5, 20, 4.5)
    cube(g, 5.4, 5.4, 9, (8.4, 6.6, .2), wins=1); dome(g, 2.5, (8.4, 6.6, 9.2)); cube(g, 4, 4, 5.4, (8.4, 1.4, .2), wins=1); dome(g, 1.7, (8.4, 1.4, 5.6)); [bronze(g, x, -3.6, .2, 1.4, True, GOLD) for x in (-9, 1.6)]; [cypr(g, x, y, .2, 1.1) for x, y in ((-11.6, 9), (-11.6, 6), (-11.6, 3), (4.6, 9.4))]; pole(g, -11.4, -9.4, .2, 11)
    curtain(g, -12, 9.9, 12, 9.9, 2.6, MARB, .8); [pot(g, 10.6, -2+.9*i, .2, 1.2) for i in range(3)]
def h_house1(g): slab(g, 8, 7, '#d8ccb4', h=.05); cube(g, 5.4, 4.8, 3, (-.8, .7, .05), front_door=0, wins=1); cube(g, 2.6, 3.4, 2.4, (3., 1.2, .05), wins=1); awning(g, 3., -.5, 2.1, 2.2, 1.4); pot(g, -3.3, -2.5, .05, .9); pot(g, -2.6, -2.8, .05, .7); olive(g, 3.1, -2.4, .05, .7)
def h_house2(g):
    slab(g, 8, 7, MARB[1], h=.1); cube(g, 6.2, 5.2, 3.1, (-.4, .5, .1), front_door=-1.2, wins=2); cube(g, 3.8, 4., 2.7, (-1.4, .9, 3.2), wins=1, deep=.1); dome(g, 1.5, (-1.4, .9, 6.)); [g.box(1., .7, .55*(i+1), WHITE[1], (3.2, -2.6+.65*i, .1)) for i in range(5)]
    for x in (1., 2.4): g.beam((x, -1.7, 3.3), (x, -1.7, 5.2), .08, '#8a6238'); g.beam((x, 2.7, 3.3), (x, 2.7, 5.2), .08, '#8a6238'); g.beam((x, -1.9, 5.2), (x, 2.9, 5.2), .07, '#8a6238')
    [g.ico(.42, ('#c86aa0', '#d884b4', '#6f9a4c')[i % 3], (1.+.35*(i % 5), -1.6+1.05*i*.7, 5.35), sub=0) for i in range(6)]; pot(g, -3.3, -2.8, .1, .9)
def h_well(g):
    ring(g, MARB);
    for i in range(4): a = PI/4+i*PI/2; col(g, 1.75*math.cos(a), 1.75*math.sin(a), .1, 3.3, .2)
    g.box(3.5, 3.5, .3, MARB[2], (0, 0, 3.4)); g.box(3.56, 3.56, .12, TEAM, (0, 0, 3.5)); dome(g, 1.5, (0, 0, 3.7), TEAM, .2); pail(g, 2.4, 1.2, .1); pot(g, -2.35, -1.5, .1, .9); pot(g, -2.45, -.6, .1, .7)
def h_store(g):
    slab(g, 11, 9, '#d8ccb4', h=.1); stoa(g, 9.4, 6.4, 3.4, 5, (0, .9, .1), steps=1, cella=.55, r=.32); [pot(g, x, y, .1, s) for x, y, s in ((-4.6, -3.4, 1.3), (-3.7, -3.7, 1.1), (-4.2, -2.7, 1.), (-2.9, -3.3, 1.2))]; crate(g, 3.8, -3.4, .1, 1.3, .2); crate(g, 2.4, -3.7, .1, 1., .5); crate(g, 3.7, -3.4, 1.4, .9, .5); sacks(g, .2, -3.6)
def h_farm(g):
    g.box(17.95, 14.95, 3.2, '#a8784a', (0, 0, -3), .998); import plots; plots.tufts(g, (-8.2, 3., .8, True, .2), (-8.2, -1.6, .7, True, .2), (8.2, 1.4, .8, True, .2), (8.2, -3.6, .7, True, .2))
    for i in range(8): y = -5.7+i*1.42; g.beam((-7.7, y, .16), (7.7 if i < 5 else 2.4, y, .16), .26, '#a06f42' if i % 2 else '#936338', 5) # furrows; the game plants them
    for k in range(3): olive(g, -6.6+k*3., 5.3, .2, .8)
    cube(g, 4.4, 3.6, 2.7, (5.5, 4.4, .1), front_door=0, wins=1); W = WHITE[1]
    for a, b in (((-8.75, -7.25), (8.75, -7.25)), ((8.75, -7.25), (8.75, 7.25)), ((8.75, 7.25), (-8.75, 7.25)), ((-8.75, 7.25), (-8.75, -7.25))): d = math.dist(a, b); g.box(d if a[1] == b[1] else .4, .4 if a[1] == b[1] else d, .75, '#d6c8ac', ((a[0]+b[0])/2, (a[1]+b[1])/2, 0))
    [pot(g, 3.4+.8*i, 1.6, .2, .9) for i in range(3)]
def h_fisher(g):
    g.box(7.4, 6, 3, MARB[1], (0, 1.6, -2.8), .98); cube(g, 4.6, 3.8, 2.9, (-.9, 2.5, .2), front_door=.9, wins=1); cube(g, 2.2, 3., 2.2, (2.5, 2.8, .2), wins=1); planks(g); awning(g, 2.5, 1.2, 2.1, 2.1, 1.4); fishrack(g, -2.6, -.8); pot(g, 3.3, -.4, .2, .9); pot(g, 2.6, -.8, .2, .7); crate(g, .7, -9.6, .26, .8, .3)
def h_forester(g): slab(g, 8, 6.6, '#cfc0a0', .4, .1); cube(g, 5., 3.8, 2.8, (-.4, 1.4, .1), front_door=.6, wins=2); awning(g, -.4, -.5, 2.6, 4.6, 1.5); logpile(g, -3., -2.7); stump(g, 2.7, -2.6); [cypr(g, x, y, .1, .62) for x, y in ((3.2, 2.8), (3.3, 1.2), (3.2, -.4))]; [pot(g, -.6+.7*i, -2.7, .1, .55, '#b8623a') for i in range(3)]; [g.ico(.24, '#7fae48', (-.6+.7*i, -2.7, .95), sub=0) for i in range(3)]
def h_hunter(g):
    slab(g, 8.4, 7, '#cfc0a0', 0, .1); cube(g, 5.4, 4.2, 2.9, (.4, 1., .1), front_door=-.9, wins=2, c='#e8d9bb'); tiles(g, 5.6, 4.4, (.4, 1., 3.3), 0, .28); antlers(g, 1.2, -1.2, 2.9); rack(g, -3.2, -1.4, .1, .5, 3); hide(g, 3.2, -2.4, .3); hide(g, -3.2, 2., 1.9); olive(g, 3.6, 2.8, 0, .8)
    with g.mat(emit=.9): g.ico(.3, '#ff9a3c', (1.2, -2.9, .35), sub=0)
    for i in range(6): a = i*PI/3; g.ico(.2, MARB[i % 3], (1.2+.5*math.cos(a), -2.9+.5*math.sin(a), .15), sub=0)
def h_workshop(g):
    slab(g, 9, 7.6, '#d8ccb4', .2, .1); cube(g, 4.4, 5.4, 3.4, (2.1, .8, .1), front_door=0, wins=1); cube(g, 3., 3., 2.4, (2.4, 1.6, 3.5), wins=1, deep=.1); [col(g, x, y, .1, 3., .26) for x in (-4., -.7) for y in (-2.2, 3.2)]; g.box(4.1, 6.2, .3, MARB[2], (-2.3, .5, 3.1)); g.box(4.16, 6.26, .12, TEAM, (-2.3, .5, 3.2)); tiles(g, 6.2, 4.1, (-2.3, .5, 3.4), PI/2, .26)
    bronze(g, -2.6, 1.6, .1, .8, True, MARB[1]); g.box(1.4, 1.2, 1.1, MARB[0], (-3.2, -1.2, .1)); g.box(1., .9, .8, MARB[2], (-1.6, -2.4, .1), rz=.4); wheel(g, -4.1, -2.8, .1, .5); pot(g, 4.1, -2.9, .1, 1.); crate(g, .4, -3.1, .1, .9, .2)
def h_lookout(g):
    slab(g, 5.4, 5.4, MARB[1], 0, .1); g.lathe([(2.2, 0), (2., 4), (1.85, 8)], 10, lambda i, j: WHITE[(i+j) % 3]); g.cyl(2.5, 2.5, .4, 10, MARB[2], (0, 0, 8)); [col(g, 1.95*math.cos(a), 1.95*math.sin(a), 8.4, 2.5, .17) for a in [i*PI/3 for i in range(6)]]; g.cyl(2.35, 2.35, .3, 10, MARB[2], (0, 0, 10.9)); g.cyl(2.4, 2.4, .14, 10, TEAM, (0, 0, 11.)); g.cyl(2.6, .05, 1.5, 10, TERRA, (0, 0, 11.2)); door(g, 0, -2.18, .1, 1., 1.9, 0, TEAM, WHITE[1])
    [win(g, 1.98*math.sin(a), -1.98*math.cos(a), 5, .4, .8, a, WHITE[1]) for a in (0, PI/2, PI, -PI/2)]; g.beam((0, 0, 12.6), (0, 0, 15.2), .07, TIM); flag(g, 0, 14.6, 2.2, .9, TEAM, '#f2a63b')
def h_barracks(g):
    slab(g, 14, 11, '#d6bf96', 0, .1); stoa(g, 11.4, 5., 4., 7, (0, 2.6, .1), steps=2, cella=.6, r=.34); [shield(g, -5.+i*2., .02, 3.7, .5) for i in range(0)]; fenceW(g, ((-6.6, -.6), (-6.6, -5.1), (-1.8, -5.1))); fenceW(g, ((1.8, -5.1), (6.6, -5.1), (6.6, -.6))); dummy(g, -4.4, -2.7, .1); dummy(g, -2.2, -3.2, .1); rack(g, 4., -2.4, .1); bronze(g, 0, -4.4, .1, .9, True); [shield(g, 5.4-i*1.3, -4.7, .7, .55) for i in range(2)]; pole(g, 6.2, .2, 0, 7.5, 2.4, 1.)
def h_archery(g):
    slab(g, 14, 11, '#a9ab6a', 0, .05); cube(g, 6.2, 4.4, 3.6, (-3, 2.9, .05), front_door=1.4, wins=2); stoa(g, 5.4, 4., 3., 4, (3.2, 3., .05), steps=1, cella=0, r=.26);
    for i, x in enumerate((-4.6, -1.8, 1.)): target(g, x, -3.6+.3*(i % 2), .05, .1*(i-1))
    fenceW(g, ((-6.6, 0), (-6.6, -5.1), (6.6, -5.1), (6.6, .4))); rack(g, 4.6, -1.8, .1, -.5, 3); cypr(g, -5.9, 4.6, 0, .9); cypr(g, 5.9, -3.8, 0, .8); pot(g, 5, -3.8, 0, .8)
def h_stable(g):
    slab(g, 14, 11, '#cdb084', 0, .05); g.box(12, 4.8, 6.6, WHITE[1], (0, 2.9, -2.8), .99); tiles(g, 12, 4.8, (0, 2.9, 3.9), 0, .28)
    for i, x in enumerate((-4., -1.35, 1.35, 4.)): g.box(1.7, .2, 2.6, DARK, (x, .46, .1)); g.box(1.8, .3, 1.3, TEAM, (x, .4, .1)); horse_head(g, x, .3, 1.7, 0, ('#d8cbb4', '#7a4a2a', '#4a3226', '#a87a4c')[i]) if i != 1 else None
    [col(g, x, .2, .05, 3.6, .24) for x in (-5.5, -2.7, 0, 2.7, 5.5)]; g.box(12, .8, .3, MARB[2], (0, .3, 3.6)); fenceW(g, ((-6.6, 0), (-6.6, -5.1), (6.6, -5.1), (6.6, 0))); trough(g, -3.8, -2.6, .05, .2); hay(g, 4.6, -2.6, 0, .95); lions(g, 0, -4.6, .05, .0001) if False else None; pole(g, 6.2, -4.7, 0, 5.4, 2.2, 1.)
def h_smithy(g):
    slab(g, 10, 8.4, '#cbb893', 0, .1); cube(g, 4.8, 5.6, 3.6, (2.4, .9, .1), front_door=0, wins=1); dome(g, 1.7, (2.4, 1.3, 3.7)); forge(g, -2.6, 2.2, .1, MARB); [col(g, x, y, .1, 3.1, .26) for x in (-4.4, -.6) for y in (-2.4, 3.6)]; g.box(4.6, 6.6, .3, MARB[2], (-2.5, .6, 3.2)); g.box(4.66, 6.66, .12, TEAM, (-2.5, .6, 3.3)); anvil(g, -2.6, -.9, .1); rack(g, 3., -3.4, .1, 0, 4); [shield(g, 4.4-i*3.9, -2.05, 2.4, .5) for i in range(2)]; pot(g, -4.4, -3.3, .1, 1.)
def h_temple(g):
    slab(g, 11, 14, MARB[1], 0, .15); z = stoa(g, 8.6, 11.4, 5.6, 4, (0, .8, .15), steps=3, r=.46, m=4, cella=.62, along=False)
    with g.mat(emit=1.2): g.ico(.4, '#ffb03a', (0, -6.3, 1.2), sub=1)
    g.lathe([(.5, 0), (.3, .5), (.6, 1.)], 8, GOLD, (0, -6.3, .15)); [cypr(g, s*4.9, -5.6, .1, .8) for s in (-1, 1)]; [pot(g, s*2.6, -6.2, .15, 1.) for s in (-1, 1)]
def h_dock(g):
    g.box(12, 7.6, 3, MARB[1], (0, 1.8, -2.8), .98); cube(g, 5., 4.6, 3.6, (-2.9, 3., .2), front_door=1., wins=1); dome(g, 1.6, (-2.9, 3., 3.8)); slip(g); crane(g, 3.6, .6, .2); [pot(g, 4.2+.8*(i % 2), 3.+.8*i, .2, 1.2) for i in range(3)]; crate(g, 2., 4.6, .2, 1.1, .3); awning(g, -5.4, 3., 2.8, 3., 1.2, -PI/2) if False else None; pole(g, -5.6, -1.4, .2, 6.5, 2.4, 1.)

def h_agora(g):
    slab(g, 22, 18, MARB[1], 0, .2); stoa(g, 19, 5., 4.6, 10, (0, 5.8, .2), steps=2, cella=.5, r=.36); stoa(g, 9., 4., 3.8, 5, (-8.2, -1.6, .2), PI/2, steps=1, cella=.45, r=.3); stoa(g, 9., 4., 3.8, 5, (8.2, -1.6, .2), -PI/2, steps=1, cella=.45, r=.3); bronze(g, 0, -1.2, .2, 1.7, True, GOLD)
    g.lathe([(2.4, 0), (2.3, .5), (2., .5)], 12, MARB[2], (0, -1.2, .2)); [mstall(g, x, y, r) for x, y, r in ((-3.4, -5.6, 0), (3.4, -5.6, 0), (3.6, .8, .4))]; [olive(g, x, -7.6, .1, .9) for x in (-9.6, 9.6)]; [pot(g, -4.6+.8*i, 1.4, .2, 1.) for i in range(3)]
def h_delphi(g):
    g.lathe([(11.6, -3), (10.8, .3), (9.2, 1.6), (8.4, 1.9)], 11, lambda i, j: ('#b3a58c', '#bfb298', '#a89a80')[(i+j) % 3])
    with g.at(0, 1.2, 1.8):
        for i in range(3): g.cyl(6.2-.5*i, 6.2-.5*i, .4, 16, MARB[i % 3], (0, 0, .4*i))
        [col(g, 4.6*math.cos(a), 4.6*math.sin(a), 1.2, 5.4, .42) for a in [2*PI*(i+.5)/12 for i in range(12)]]; g.cyl(3.2, 3.2, 5.4, 14, WHITE[1], (0, 0, 1.2)); door(g, 0, -3.2, 1.2, 1.5, 3.4, 0, TEAM, MARB[2]); g.cyl(5.2, 5.2, .6, 16, MARB[2], (0, 0, 6.6)); g.cyl(5.26, 5.26, .2, 16, TEAM, (0, 0, 6.8)); g.lathe([(5.4, 7.2), (3.4, 8.2), (3.3, 8.8), (3., 10.2), (1.7, 11.5), (.05, 12)], 16, lambda i, j: TERRA if i == 0 else TEAM if i > 1 else MARB[0]); g.ico(.3, GOLD, (0, 0, 12.2), sub=1)
    with g.at(0, -7.4, 1.6): # the tripod over the crack in the earth
        for i in range(3): a = i*2*PI/3; g.beam((.8*math.cos(a), .8*math.sin(a), 0), (.4*math.cos(a), .4*math.sin(a), 1.7), .07, GOLD)
        g.lathe([(.3, 1.5), (.75, 1.8), (.85, 2.2)], 9, GOLD)
        with g.mat(emit=1.3): g.ico(.55, '#7ff0dc', (0, 0, 2.4), (1, 1, 1.3), .15, 1)
    [cypr(g, x, y, 1.2, 1.) for x, y in ((-7.8, 3), (7.8, 3), (-7, -4.6), (7, -4.6))]; [g.box(2.6-.2*i, .7, 1.7-.4*i, MARB[i % 3], (0, -8.8-.6*i, 0)) for i in range(4)]
def h_lion(g):
    c = ('#c8b48c', '#b9a57e', '#d6c39c'); slab(g, 20, 16, c[1], 0, .2)
    def cyclo(x0, y0, x1, y1, h, w=2.):
        L = math.hypot(x1-x0, y1-y0); rz = math.atan2(y1-y0, x1-x0); n = max(1, round(L/2.2))
        for k in range(int(h/1.3)):
            for i in range(n): t = (i+.5+.25*(k % 2)*(1 if i < n-1 else 0))/n; g.box(L/n*1.0, w-g.r.random()*.25, 1.28, c[(i*2+k) % 3], (lerp(x0, x1, t), lerp(y0, y1, t), k*1.3-.1), .985, rz=rz)
        g.box(L, w*.9, 2.8, c[1], ((x0+x1)/2, (y0+y1)/2, -2.7), rz=rz); zinnen(g, x0, y0, x1, y1, int(h/1.3)*1.3, c, .9)
    cyclo(-9, -5, -2.6, -5, 7); cyclo(2.6, -5, 9, -5, 7); cyclo(-8.8, 6.8, 8.8, 6.8, 5.6); cyclo(-8.8, -4, -8.8, 6.8, 5.6); cyclo(8.8, -4, 8.8, 6.8, 5.6); [g.box(1.5, 2.6, 5.4, c[2], (s*2., -5, 0), .96) for s in (-1, 1)]; g.box(6.4, 2.6, 1.5, c[0], (0, -5, 5.3)); g.face([(-2.6, -6.36, 6.8), (2.6, -6.36, 6.8), (0, -6.2, 10.4)], c[2]); g.face([(2.6, -3.7, 6.8), (-2.6, -3.7, 6.8), (0, -3.8, 10.4)], c[1]); g.box(2.4, .3, 4.6, '#5a4030', (0, -4.6, .2))
    [lions(g, s*1.05, -6.4, 6.8, .8, '#f0e2bf') for s in (-1, 1)]; col(g, 0, -6.5, 6.8, 2.6, .2); [lions(g, s*4.4, -7.2, .2, 1.3) for s in (-1, 1)]; stoa(g, 8, 6., 4.4, 5, (0, 2.6, .2), steps=2, r=.34)
    for s in (-1, 1): g.box(3.6, 3.6, 10, c[0], (s*8.6, -4.8, 0), .94); zinnen(g, s*8.6-1.7, -6.4, s*8.6+1.7, -6.4, 10, c); zinnen(g, s*8.6-1.7, -3.2, s*8.6+1.7, -3.2, 10, c); g.box(1.3, .1, 3.8, TEAM, (s*8.6, -6.62, 4.4)); pole(g, s*8.6, -4.8, 10, 4.4, 2.4, 1.)
def h_pharos(g):
    slab(g, 16, 16, MARB[1], 0, .2); g.box(13.6, 13.6, 3.6, '#d9ccb2', (0, 0, 0), .97); [cube(g, 2.6, 2.6, 5, (a*5.8, b*5.8, .2), wins=0) for a in (-1, 1) for b in (-1, 1)]; g.box(8, 8, 15, WHITE[1], (0, 0, 3.4), .84); g.box(7.4, 7.4, .7, MARB[2], (0, 0, 18.2)); g.box(7.5, 7.5, .24, TEAM, (0, 0, 18.4)); g.cyl(2.9, 2.6, 7, 8, WHITE[0], (0, 0, 18.8)); g.cyl(3.1, 3.1, .5, 8, MARB[2], (0, 0, 25.6)); [col(g, 2.2*math.cos(a), 2.2*math.sin(a), 26, 3., .2) for a in [i*PI/3 for i in range(6)]]; g.cyl(2.7, 2.7, .4, 10, MARB[2], (0, 0, 29)); g.lathe([(2.6, 29.4), (1.8, 30.6), (.05, 31.4)], 10, TEAM)
    with g.mat(emit=2.2): g.lathe([(.8, 26.1), (1.2, 27), (.7, 28), (.03, 28.9)], 7, '#ffb43a')
    [win(g, 0, -3.9+.0*z-.07*z*-.6, z, .7, 1.4, 0, MARB[2]) for z in (7, 11, 15)]; [arch_win(g, s*(3.86-.05*z), 0, z, .7, 1.6, s*PI/2, frame=MARB[2]) for s in (-1, 1) for z in (7, 11)]; door(g, 0, -6.72, .2, 2., 2.9, 0, TEAM, MARB[2]); bronze(g, 0, 0, 31., .55, True, GOLD); [bronze(g, s*4.4, -7.2, .2, .9, True) for s in (-1, 1)]
def h_parthenon(g):
    slab(g, 20, 24, MARB[1], 0, .2)
    with g.at(0, 0, .2): stoa(g, 13.6, 20, 8, 8, (0, .4, 0), steps=4, r=.58, m=7, cella=.66, along=False)
    with g.mat(metal=.4): [g.ico(.42, GOLD, (x, -9.9, 11.7), (1, .5, 1), .05, 1) for x in (-3, 0, 3)]
    [bronze(g, s*8.6, -9.6, .2, 1.4, True, GOLD) for s in (-1, 1)]; [olive(g, s*9., y, .1, .9) for s in (-1, 1) for y in (9.6,)]
def h_theatre(g):
    slab(g, 23, 18, MARB[1], 0, .2); n = 14
    for k in range(7):
        r0, r1 = 4.6+k*.95, 5.55+k*.95; z = .6+k*.85
        for i in range(n):
            a, b = PI*i/n, PI*(i+1)/n; c = TEAM if (i in (4, 9) and k % 2) else MARB[(i+k) % 3]
            P = lambda r, q, h: (r*math.cos(q), r*math.sin(q)-3.4, h); g.face([P(r0, a, z), P(r1, a, z), P(r1, b, z), P(r0, b, z)], c); g.face([P(r0, a, z-.85), P(r0, a, z), P(r0, b, z), P(r0, b, z-.85)], MARB[1])
    R = 5.55+6*.95; top = .6+6*.85
    for i in range(n): a, b = PI*i/n, PI*(i+1)/n; g.face([(R*math.cos(a), R*math.sin(a)-3.4, -2.8), (R*math.cos(b), R*math.sin(b)-3.4, -2.8), (R*math.cos(b), R*math.sin(b)-3.4, top+.8), (R*math.cos(a), R*math.sin(a)-3.4, top+.8)], '#d2c3a4'); col(g, (R-.35)*math.cos((a+b)/2), (R-.35)*math.sin((a+b)/2)-3.4, top, 2.2, .2)
    for s in (-1, 1): g.face([(s*4.6, -3.4, -.2), (s*R, -3.4, -.2), (s*R, -3.4, top), (s*4.6, -3.4, .6)][::s], '#d2c3a4')
    g.cyl(4.2, 4.2, .25, 20, '#e0c79a', (0, -3.4, .2)); stoa(g, 12, 3.2, 4., 7, (0, -6.6, .2), steps=2, cella=.4, r=.3); [bronze(g, s*7.6, -6.6, .2, 1.2) for s in (-1, 1)]
def h_colossus(g):
    slab(g, 18, 18, MARB[1], 0, .2); [g.box(14-2.4*i, 14-2.4*i, 1.4, MARB[i % 3], (0, 0, 1.4*i)) for i in range(3)]; B = ('#c98f4a', '#b97f3e', '#d9a05a')
    with g.at(0, 0, 4.2, sc=1.12):
        with g.mat(metal=.35):
            for s in (-1, 1): g.beam((s*1.25, -.2*s, 0), (s*1.05, 0, 5), 1.0, B[0], 8, .8); g.beam((s*1.05, 0, 5), (s*.75, 0, 9.4), .85, B[2], 8, 1.); g.box(1.4, 2.6, .7, B[1], (s*1.25, -.6-.2*s, 0), .9)
            g.loft([[(a*math.cos(2*PI*i/10), b*math.sin(2*PI*i/10), z) for i in range(10)] for a, b, z in ((1.9, 1.3, 8.8), (1.6, 1.15, 10.6), (2.2, 1.4, 13), (2.6, 1.5, 14.6), (1.2, .9, 15.6))], lambda i, j: B[(i+j) % 3], cap1=True); g.cyl(.55, .5, 1., 8, B[0], (0, 0, 15.4)); g.ico(1., B[2], (0, -.05, 17.1), (.85, .95, 1.1), .03, 2)
            g.beam((2.3, 0, 14.4), (3.6, -.3, 17.6), .55, B[0], 7, .45); g.beam((3.6, -.3, 17.6), (3.2, -.6, 21.2), .45, B[2], 7, .32); g.beam((-2.3, 0, 14.4), (-3.2, -.2, 11.4), .55, B[0], 7, .42); g.beam((-3.2, -.2, 11.4), (-2.9, -1., 8.6), .42, B[2], 7, .3); g.lathe([(.3, 21), (.9, 22), (1.05, 22.6)], 9, GOLD, (3.2, -.6, 0))
            for i in range(9): a = PI*(i-4)/9; g.beam((.8*math.sin(a), 0, 17.8+.5*math.cos(a)), (1.75*math.sin(a), 0, 18.+1.7*math.cos(a)), .16, GOLD, 4, .02)
        fire(g, 3.2, -.6, 22.3, 1.7); g.loft([[(-1.9, -1.35, 10.2), (1.9, -1.35, 10.2)], [(-2.1, -1.5, 8.9), (2.1, -1.5, 8.9)], [(-1.7, -1.7, 6.6), (1.5, -1.7, 6.2)]], TEAM, closed=False); g.loft([[(-2.5, .9, 14.8), (2.5, .9, 14.8)], [(-2.4, 1.7, 10), (2.4, 1.7, 10)], [(-2.6, 2.4, 3), (2.6, 2.4, 3)]], TEAM, closed=False); g.loft([[(2.5, .95, 14.8), (-2.5, .95, 14.8)], [(2.4, 1.75, 10), (-2.4, 1.75, 10)], [(2.6, 2.45, 3), (-2.6, 2.45, 3)]], TEAM, closed=False)
    [cube(g, 2.4, 2.4, 2.6, (a*7.4, b*7.4, .2), wins=0) for a in (-1, 1) for b in (-1, 1)]; [dome(g, .9, (a*7.4, b*7.4, 2.8), TEAM, .2) for a in (-1, 1) for b in (-1, 1)]
def h_zeus(g):
    slab(g, 20, 22, MARB[1], 0, .2); [g.box(17-1.4*i, 19-1.4*i, .6, MARB[i % 3], (0, 0, .2+.6*i)) for i in range(3)]; z = 2.
    for i in range(6): y = -7+2.7*i; [col(g, s*6.4, y, z, 11, .62) for s in (-1, 1)]
    [col(g, x, 6.5, z, 11, .62) for x in (-3.2, 0, 3.2)]; [g.box(1.8, 15.4, .8, MARB[2], (s*6.4, -.25, z+11)) for s in (-1, 1)]; g.box(14.6, 1.8, .8, MARB[2], (0, 6.5, z+11)); [g.box(1.84, 15.5, .24, TEAM, (s*6.4, -.25, z+11.2)) for s in (-1, 1)]; [g.gable(15.4, 3.2, 1.2, TERRA, (s*6.4, -.25, z+11.8), .1, MARB[0], .2) if False else g.hip(3., 16, 1., TERRA, (s*6.4, -.25, z+11.8), .1) for s in (-1, 1)]
    I = ('#f3ead6', '#e6dac0', '#faf4e6')
    with g.at(0, 2.4, z):
        g.box(6, 5.4, 1.4, '#4a3a34', (0, 0, 0)); g.box(5., 4., 3.4, GOLD, (0, .5, 1.4)); g.box(5., .8, 8.6, GOLD, (0, 2.4, 1.4)); [g.box(.7, 3.4, 1.4, GOLD, (s*2.4, .4, 4.8)) for s in (-1, 1)]; [g.ico(.5, GOLD, (s*2.2, 2.4, 10.4), sub=1) for s in (-1, 1)]
        for s in (-1, 1): g.beam((s*.9, .4, 5.2), (s*1.1, -2.1, 5.1), .85, TEAM, 7, .7); g.beam((s*1.1, -2.1, 5.2), (s*1.1, -2.3, 1.5), .62, I[0], 7, .42); g.box(.9, 1.5, .45, GOLD, (s*1.1, -2.7, 1.4))
        g.loft([[(a*math.cos(2*PI*i/10), 1.+b*math.sin(2*PI*i/10), q) for i in range(10)] for a, b, q in ((1.8, 1.3, 4.8), (1.5, 1.1, 6.6), (2.1, 1.3, 8.8), (1., .8, 9.8))], lambda i, j: I[(i+j) % 3], cap1=True); g.ico(.95, I[2], (0, .9, 11), (.9, .95, 1.1), .03, 1); g.ico(.7, '#d8cbb0', (0, .35, 10.4), (.95, .7, 1.1), .08, 1); g.lathe([(.98, 0), (1.02, .3)], 10, GOLD, (0, .9, 11.3))
        g.beam((2., 1., 8.8), (3.2, -.4, 7.4), .45, I[0], 7, .36); g.beam((3.2, -.4, 7.4), (3.3, -1.6, 8.8), .34, I[2], 7, .28); g.beam((-2., 1., 8.8), (-3., .2, 6.8), .45, I[0], 7, .36); g.beam((-3., .2, 6.8), (-2.9, -1.6, 6.6), .34, I[2], 7, .28)
        with g.mat(emit=1.6): P = [(3.3, -1.7, 12.4), (2.7, -1.7, 10.4), (3.4, -1.7, 10.2), (2.9, -1.7, 7.8), (4., -1.7, 10.8), (3.4, -1.7, 11), (4.1, -1.7, 12.4)]; g.face(P[:3]+[P[5], P[6]], '#fff0a0'); g.face([P[2], P[3], P[4], P[5]], '#fff0a0')
    [bronze(g, s*4., -8.6, .8, 1.2, True, GOLD) for s in (-1, 1)]
    with g.mat(emit=1.2): [g.ico(.45, '#ffb03a', (s*2.4, -8.8, 2.4), (1, 1, 1.4), .1, 1) for s in (-1, 1)]
    [g.lathe([(.4, 0), (.25, .6), (.6, 1.4)], 8, GOLD, (s*2.4, -8.8, .8)) for s in (-1, 1)]

# ---------- parts used by both ----------
def bowl(g, x, y, z, s=1., c=STONE):
    with g.at(x, y, z, sc=s): g.lathe([(2.2, 0), (2.1, .5), (1.6, .6)], 9, lambda i, j: c[(i+j) % 3]); g.lathe([(.9, .5), (1.5, 1.2), (1.7, 1.9)], 9, '#2b2624' if c is STONE else GOLD); fire(g, 0, 0, 1.5, 2.1); SMOKE.append((g.m @ Vector((0, 0, 4.6)))[:])
def jetty(g, x, L, w=5.):
    with g.at(0, 0, -2): pier(g, x, -9, L, -PI/2, 1.75, w)
def ring(g, c=STONE):
    for r, n, z in ((2.52, 13, .05), ):
        for i in range(n): a = 2*PI*(i+.5)/n; g.box(1.05, .68, .2, c[(i*2) % 3], (r*math.cos(a), r*math.sin(a), z-.1), .86, a+PI/2)
    g.cyl(2.1, 2.1, .1, 14, '#8d8272')
    for k in range(3):
        for i in range(11): a = 2*PI*(i+.5*(k % 2))/11; g.box(.94, .5, .44, c[(i+k*2) % 3], (1.55*math.cos(a), 1.55*math.sin(a), k*.42), .95, a+PI/2)
    for i in range(11): a = 2*PI*i/11; g.box(1., .66, .16, c[1], (1.55*math.cos(a), 1.55*math.sin(a), 1.26), .97, a+PI/2)
    g.cyl(1.3, 1.3, .08, 11, '#1d4654', (0, 0, .55))
def pail(g, x, y, z, s=1.):
    with g.at(x, y, z, sc=s):
        g.cyl(.3, .4, .62, 9, '#a87a4c', cap=False); g.cyl(.37, .39, .08, 9, '#4a4f55', (0, 0, .14), cap=False); g.cyl(.4, .41, .08, 9, '#4a4f55', (0, 0, .46), cap=False)
        g.cyl(.37, .37, .05, 9, '#5b8793', (0, 0, .5))
def beds(g, a, b, c):
    g.box(17.95, 14.95, 3.2, '#8a6238', (0, 0, -3), .998)
    for i in range(8):
        y = -5.7+i*1.42
        g.beam((-7.7, y, .16), (7.7 if i < 5 else 2.4, y, .16), .26, '#7a5532' if i % 2 else '#6e4b2c', 5) # furrows; the game plants them
def scare(g, x, y): g.beam((x, y, 0), (x, y, 2.6), .1, '#7a5638'); g.beam((x-1, y, 1.9), (x+1, y, 1.9), .09, '#7a5638'); g.box(.9, .3, .9, TEAM, (x, y, 1.2), .8); g.ico(.36, '#e8c98a', (x, y, 2.8), sub=1); g.cyl(.6, .1, .5, 7, '#c79a3a', (x, y, 3.))
def planks(g):
    for i in range(11): g.box(2.6, .92, .16, ('#a87a4c', '#96693e')[i % 2], (0, -1.6-i, .1))
    for y in (-3, -7, -11):
        for x in (-1.25, 1.25): g.beam((x, y, -4.5), (x, y, .75), .17, '#5d4028', 6)
def fishrack(g, x, y):
    for s in (-.85, .85): g.beam((x+s, y, 0), (x+s, y, 2.2), .08, '#7a5638')
    g.beam((x-1, y, 2.05), (x+1, y, 2.05), .07, '#7a5638')
    for i in range(4):
        with g.at(x-.6+i*.4, y, 1.55, ry=PI/2): g.ico(.3, '#9fb4bf', (0, 0, 0), (1.35, .4, .55), .05, 1, '#6d8694'); g.face([(-.36, 0, 0), (-.62, 0, .2), (-.62, 0, -.2)], '#7f97a3')
def logpile(g, x, y, z=.1):
    for a, b in ((-.6, 0), (0, 0), (.6, 0), (-.3, .52), (.3, .52), (0, 1.04)): g.beam((x+a, y-.8, z+.28+b), (x+a, y+.8, z+.28+b), .29, '#8a5a34', 7); g.beam((x+a, y-.83, z+.28+b), (x+a, y-.8, z+.28+b), .24, '#ecc68c', 7)
def stump(g, x, y): g.cyl(.5, .46, .7, 9, '#8a5a34', (x, y, .1), top='#e2b77c'); g.beam((x, y, .75), (x+.6, y-.1, 1.6), .06, '#caa06a'); g.box(.5, .1, .32, '#8d979f', (x-.08, y+.02, .72))
def antlers(g, x, y, z):
    g.box(.7, .12, .8, '#6b4426', (x, y+.1, z)); g.ico(.2, '#f1e6d2', (x, y-.05, z+.35), (.8, 1.2, 1.2), .04, 1)
    for s in (-1, 1): g.beam((x+s*.1, y-.05, z+.5), (x+s*.65, y-.2, z+1.15), .06, '#e6d8b8', 4, .03); g.beam((x+s*.35, y-.1, z+.8), (x+s*.3, y-.3, z+1.3), .045, '#e6d8b8', 4, .02); g.beam((x+s*.65, y-.2, z+1.15), (x+s*.6, y-.3, z+1.6), .04, '#e6d8b8', 4, .015)
def hide(g, x, y, rz=0):
    with g.at(x, y, 0, rz=rz):
        for s in (-1, 1): g.beam((s*.9, 0, 0), (s*.75, .1, 2.1), .07, TIM)
        g.beam((-.95, .1, 2.), (.95, .1, 2.), .06, TIM); g.beam((-.9, .02, .35), (.9, .02, .35), .06, TIM); g.poly([(-.6, .5), (-.3, .62), (.3, .62), (.6, .5), (.45, 1.1), (.62, 1.75), (.2, 1.65), (0, 1.85), (-.2, 1.65), (-.62, 1.75), (-.45, 1.1)], '#b07a48', lambda a, b: (a, -.0+.03*b, b)); g.poly([(-.6, .5), (-.45, 1.1), (-.62, 1.75), (-.2, 1.65), (0, 1.85), (.2, 1.65), (.62, 1.75), (.45, 1.1), (.6, .5), (.3, .62), (-.3, .62)], '#d9b98a', lambda a, b: (a, .06+.03*b, b))
def wheel(g, x, y, z=0, r=.8):
    with g.at(x, y, z+r, rx=PI/2, rz=.3):
        g.lathe([(r, -.08), (r, .08)], 12, '#6b4a30'); g.lathe([(r*.78, -.1), (r*.78, .1)], 12, '#c79a62'); g.lathe([(r*.2, -.16), (r*.2, .16)], 7, '#4a3020'); [g.beam((0, 0, -.12), (r*.9*math.cos(a), r*.9*math.sin(a), -.12), .05, '#4a3020') for a in [i*PI/3 for i in range(6)]]
def crane(g, x, y, z):
    with g.at(x, y, z):
        g.box(1.6, 1.6, .4, TIM); g.beam((0, 0, 0), (0, 0, 5.4), .22, TIM, 6); g.beam((0, .8, 3.6), (0, -3.6, 6.2), .17, '#8a6238', 5); g.beam((0, 0, 3.), (0, -1.8, 5.1), .1, '#8a6238'); g.beam((0, -3.5, 6.1), (0, -3.5, 3.2), .035, '#d9c79a'); crate(g, 0, -3.5, 2.2, 1., .2); wheel(g, .4, .2, .5, .7)
def slip(g):
    for i in range(12): g.box(4.2, .92, .18, ('#a87a4c', '#96693e')[i % 2], (-1.6, -2.4-i, .1))
    for y in (-3, -7.6, -13):
        for x in (-3.6, .4): g.beam((x, y, -4.5), (x, y, 1.), .2, '#5d4028', 6)
    with g.at(4., -6.4, -1.3): # a hull on the stocks
        T = [(-3.6, .5), (-2, 1.1), (0, 1.3), (2, 1.05), (3.6, .1)]
        for s in (-1, 1):
            for (a, p), (b, q) in zip(T, T[1:]): g.face([(p*.4*s, a, 0), (q*.4*s, b, 0), (q*s, b, 1.4), (p*s, a, 1.4)][::s], '#a8713c'); g.beam((p*s, a, 1.4), (q*s, b, 1.4), .08, TEAM)
            for y in (-2, 0, 2): g.beam((1.9*s, y, -3), (1.1*s, y, .9), .12, TIM)
def mstall(g, x, y, rz=0):
    with g.at(x, y, .2, rz=rz):
        [g.box(.14, .14, 2.3, '#8a6238', (a, b, 0)) for a in (-1.4, 1.4) for b in (-.8, .8)]; g.box(3., 1.2, .9, '#b98d5c', (0, -.2, 0))
        with g.mat(trans=.2): [g.face([(-1.6+i*.64, -1.2, 2.1), (-.96+i*.64, -1.2, 2.1), (-.96+i*.64, 1., 2.7), (-1.6+i*.64, 1., 2.7)], TEAM if i % 2 == 0 else WHITE[0]) for i in range(5)]
        [g.ico(.2, ('#d9482f', '#e8a52e', '#7fb648', '#f0d060')[i % 4], (-1.1+.3*i, -.2+.2*(i % 2), 1.), sub=0) for i in range(8)]
def fenceW(g, pts, h=.9, c='#e0d4ba'):
    for a, b in zip(pts, pts[1:]): d = math.dist(a, b); flat = abs(a[1]-b[1]) < .1; g.box(d+.4 if flat else .42, .42 if flat else d+.4, h, c, ((a[0]+b[0])/2, (a[1]+b[1])/2, 0)); [g.box(.6, .6, h+.25, WHITE[2], (*p, 0)) for p in (a, b)]

KINDS = ('Hearth1', 'Hearth2', 'Hearth3', 'House1', 'House2', 'Well', 'Storehouse', 'Farm', 'FisherHut', 'ForesterLodge', 'HunterLodge', 'Workshop', 'Lookout', 'Barracks', 'ArcheryRange', 'Stable', 'Smithy', 'Temple', 'Dock')
GERMAN = dict(zip(KINDS, (g_hearth1, g_hearth2, g_hearth3, g_house1, g_house2, g_well, g_store, g_farm, g_fisher, g_forester, g_hunter, g_workshop, g_lookout, g_barracks, g_archery, g_stable, g_smithy, g_temple, g_dock)))
GREEK = dict(zip(KINDS, (h_hearth1, h_hearth2, h_hearth3, h_house1, h_house2, h_well, h_store, h_farm, h_fisher, h_forester, h_hunter, h_workshop, h_lookout, h_barracks, h_archery, h_stable, h_smithy, h_temple, h_dock)))
LANDMARKS = dict(Palatinate=g_palatinate, Corvey=g_corvey, Marksburg=g_marksburg, Kontor=g_kontor, Armoury=g_zeughaus, CologneCathedral=g_cologne, AachenCathedral=g_aachen, SwanCastle=g_swan,
    Agora=h_agora, Delphi=h_delphi, LionGate=h_lion, Pharos=h_pharos, Parthenon=h_parthenon, Theatre=h_theatre, Colossus=h_colossus, ZeusOlympia=h_zeus)
def build(fn, name, seed=3): # on the squares of its plot, see plots.py
    import plots; g = Geo(seed, .06); plots.place(g, fn, name); return g.obj(name, False)
def buildings(): return {**{'German'+k: build(f, 'German'+k) for k, f in GERMAN.items()}, **{'Greek'+k: build(f, 'Greek'+k) for k, f in GREEK.items()}, **{k: build(f, k) for k, f in LANDMARKS.items()}}

if __name__ == '__main__': # contact sheet: blender -b --factory-startup -P civ_buildings.py -- out.png german|greek|landmarks
    out, which = sys.argv[sys.argv.index('--')+1:][:2]; reset(); look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7)
    S = {'german': GERMAN, 'greek': GREEK, 'landmarks': LANDMARKS}[which]; n = 5 if which != 'landmarks' else 4; W = 30 if which == 'landmarks' else 27
    for i, (k, f) in enumerate(S.items()): o = build(f, k); bpy.context.scene.collection.objects.link(o); o.location = ((i % n)*W, -(i//n)*W*1.15, 0); print('MODEL', k, sum(len(p.vertices)-2 for p in o.data.polygons), [round(v, 1) for v in o.dimensions])
    rows = (len(S)+n-1)//n; s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 48; s.cycles.use_denoising = True; s.render.resolution_x = 1900; s.render.resolution_y = int(1900*rows/n*1.02); s.view_settings.view_transform = 'Standard'; s.render.film_transparent = False
    bpy.ops.mesh.primitive_plane_add(size=900, location=(0, 0, -.02)); pl = bpy.context.object; m = bpy.data.materials.new('gr'); m.diffuse_color = (.2, .3, .1, 1); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.17, .26, .08, 1); pl.data.materials.append(m)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); s.collection.objects.link(cam); s.camera = cam; v = Vector((.35, -1, .95)).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); c = Vector(((n-1)*W/2, -(rows-1)*W*1.15/2, 3)); cam.location = c+v*400; cd.clip_end = 1200; cd.ortho_scale = n*W*1.03; s.render.filepath = out; bpy.ops.render.render(write_still=True)
