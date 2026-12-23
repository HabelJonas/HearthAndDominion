"""What others left behind on the islands: ruins, graves, standing stones, wrecks and dead trees. Only to look at.
Everything stands on z=0 and reaches a little below. Names that start with "Old" are stone and wood, the dead trees are drawn together with the living ones."""
from nature import *; from nature import _made
GREY = ('#86827c', '#75716c', '#96918a'); PALE = ('#b3ac9d', '#a29b8d', '#c0b9ab'); WOOD = ('#6f6459', '#5e544b', '#7d7267'); EARTHY = '#54473a'; RUST = '#6a4a38'; BONE = '#b5ad9a'

def rubble(g, n, wide, c=GREY, r=(.14, .4), hole=0.):
    for i in range(n): a = g.r.random()*2*PI; d = lerp(hole, wide, math.sqrt(g.r.random())); q = g.r.uniform(*r); boulder(g, q, (d*math.cos(a), d*math.sin(a), q*.1), (1.1, 1, .7), 10, c[i % 3], top=MOSS if i % 3 == 0 else None)
def slabstone(g, x, y, h, w, rz=0., lean=(0., 0.), c=GREY[0], deep=.5): # a tall flat stone, set up by hand long ago
    with g.at(x, y, 0, rz=rz, rx=lean[0], ry=lean[1]): R = g.r; f = lambda z, k: [(a*w*k*R.uniform(.9, 1.1), b*w*.42*R.uniform(.85, 1.15), z+R.uniform(-.06, .06)) for a, b in ((-.5, -.5), (.1, -.62), (.5, -.4), (.5, .5), (-.45, .5))]; g.loft([f(-deep, 1.05), f(h*.45, 1.), f(h*.82, .84), f(h, .52)], c, cap0=True, cap1=True)
def stones(g):
    for i in range(5): a = i*2*PI/5+.3; slabstone(g, 2.5*math.cos(a), 2.5*math.sin(a), (2.7, 2.1, 0, 2.4, 1.6)[i], (1., .85, .8, .95, .8)[i], a+PI/2, (g.r.uniform(-.1, .1), g.r.uniform(-.14, .14)), GREY[i % 3]) if i != 2 else None
    with g.at(-2.2, .9, .22, rx=PI/2-.12, rz=.7): slabstone(g, 0, -1.2, 2.3, .85, c=GREY[1], deep=0)
    boulder(g, .75, (0, 0, .05), (1.3, 1, .55), 14, GREY[2], top=MOSS); rubble(g, 6, 3.2)
def cairn(g):
    for k in range(5):
        n = 7-k; q = 1.05-.2*k
        for i in range(n): a = i*2*PI/n+k*.5; boulder(g, .5-.04*k, (q*math.cos(a), q*math.sin(a), .1+.34*k), (1.15, 1, .62), 11, GREY[(i+k) % 3], top=MOSS if (i+k) % 4 == 0 else None)
    g.beam((.05, 0, 1.), (.32, .1, 4.1), .075, WOOD[1], 6, .05); g.beam((-.35, -.05, 3.35), (.85, .2, 3.5), .05, WOOD[0], 5, .035)
    for s in (1, -1): g.face([(-.3, 0, 3.36), (.2, .1, 3.43), (.12, .16, 2.5), (-.08, .02, 2.72), (-.22, .05, 2.3)][::s], '#5b4a44'); g.face([(.32, .12, 3.44), (.76, .19, 3.48), (.7, .3, 2.95), (.5, .2, 2.6), (.4, .16, 3.)][::s], '#51423d')
def marker(g, x, y, kind, h=1.25, lean=(0., 0.), rz=0.):
    with g.at(x, y, 0, rz=rz, rx=lean[0], ry=lean[1]):
        if kind == 'cross': g.box(.13, .1, h+.4, WOOD[0], (0, 0, -.4)); g.box(.72, .1, .12, WOOD[1], (0, -.03, h*.66))
        elif kind == 'board': g.box(.5, .1, h*.9+.4, WOOD[2], (0, 0, -.4), .9); g.box(.36, .05, .07, '#3b332c', (0, -.06, h*.55)); g.box(.36, .05, .07, '#3b332c', (0, -.06, h*.38))
        else: g.box(.09, .035, .85, '#7c7672', (0, 0, -.1), 1.15); g.box(.4, .08, .08, RUST, (0, 0, .75)); g.box(.07, .06, .26, '#3f3228', (0, 0, .82)); g.ico(.2, '#6d6b69', (.0, .02, 1.2), (1, 1.1, .85), .04, 1)
def graves(g):
    for i, (x, y, k) in enumerate(((-1.9, .1, 'cross'), (-.55, -.2, 'sword'), (.85, .15, 'board'), (2.2, -.1, 'cross'), (-1.2, 3., 'cross'), (.5, 3.2, 'board'))):
        R = g.r; g.ico(1., EARTHY if i % 2 else '#5c5140', (x, y, -.12), (.48, 1.05, .36), .1, 1, '#463b30'); marker(g, x+R.uniform(-.08, .08), y+1.05, k, R.uniform(1.05, 1.4), (R.uniform(-.14, .1), R.uniform(-.16, .16)), R.uniform(-.15, .15))
        for j in range(4): boulder(g, .15, (x+R.uniform(-.5, .5), y+R.uniform(-1, .8), .05), (1.2, 1, .7), 8, GREY[j % 3])
    for i in range(5): a = -3.1+1.55*i; g.beam((a, 4.9, -.2), (a+g.r.uniform(-.15, .15), 4.9+g.r.uniform(-.1, .1), g.r.uniform(.55, 1.15)), .07, WOOD[i % 3], 5, .05)
    g.beam((-3.1, 4.85, .62), (-.1, 4.85, .3), .05, WOOD[1], 5)
def courses(g, a, b, tops, c, h=.52, d=.72, window=None):
    """A wall of blocks from a to b. tops: how many courses still stand, from one end to the other."""
    a, b = Vector((*a, 0)), Vector((*b, 0)); L = (b-a).length; rz = math.atan2(b.y-a.y, b.x-a.x); n = len(tops); w = L/n
    for i in range(n):
        for k in range(-2, tops[i]):
            if window and i == window[0] and window[1] <= k < window[1]+3: continue
            p = a+(b-a)*((i+.5+(.25 if k % 2 else -.25)*(0 < i < n-1))/n); g.box(w*g.r.uniform(.93, 1.04), d*g.r.uniform(.92, 1.08), h*.98, c[(i*2+k) % 3], (p.x, p.y, k*h), .97, rz+g.r.uniform(-.03, .03), top=MOSS if k == tops[i]-1 and (i+k) % 2 else None)
def ruin(g): # the corner of a burnt house
    courses(g, (-3.2, 1.9), (3., 1.9), (7, 7, 6, 5, 5, 3, 2), GREY, window=(2, 2)); courses(g, (-3.2, 1.6), (-3.2, -3.), (7, 5, 4, 2, 1), GREY); courses(g, (3., -2.2), (3., -3.), (2,), GREY)
    g.beam((-2.7, 1.5, 3.1), (1.2, -1.9, .1), .16, '#2f2824', 5, .12); g.beam((-.6, 1.6, 2.5), (2.2, -.6, .1), .13, '#352d28', 5, .1); g.beam((-2.8, -.6, .12), (.4, -2.6, .16), .14, '#3a312b', 5)
    rubble(g, 15, 3.6, r=(.18, .46)); [g.box(.8, .6, .45, GREY[i % 3], (x, y, -.08), .95, z) for i, (x, y, z) in enumerate(((1.6, .7, .4), (-1.1, -1.7, 1.1), (3.9, .8, .8), (.4, .5, 2.), (-4.3, -1.4, .3)))]
def temple(g):
    g.box(8.6, 5.8, 1.6, PALE[1], (0, 0, -1.3), .985); g.box(7.6, 4.8, .3, PALE[0], (0, 0, .3), .985); D = lambda x, y, h, z=.6, r=.46: (g.lathe([(r*1.45, 0), (r*1.45, .16), (r*1.1, .28)], 10, PALE[2], (x, y, z)), g.lathe([(r, .28), (r*.93, .28+h*.5), (r*.86, .28+h)], 10, lambda i, j: PALE[(i+j) % 2], (x, y, z)))
    for x, y, h in ((-2.9, -1.7, 4.2), (-.95, -1.7, 4.2), (1., -1.7, 2.3), (2.95, -1.7, .9), (-2.9, 1.7, 2.9), (2.95, 1.7, 1.5)): D(x, y, h)
    for x in (-2.9, -.95): g.lathe([(.42, 0), (.66, .22), (.66, .4)], 10, PALE[2], (x, -1.7, 5.05))
    g.box(3.3, .95, .62, PALE[0], (-1.95, -1.7, 5.45), .985); g.box(2.2, .7, .4, PALE[1], (-2.3, -1.65, 6.07), .8)
    for x, y, rz in ((1.9, .3, .5), (.4, 1.2, 1.2), (4.9, -2.3, 2.1)):
        with g.at(x, y, .95 if abs(x) < 4 else .32, rz=rz, ry=PI/2): g.lathe([(.44, -.65), (.42, .65)], 10, lambda i, j: PALE[j % 2])
    with g.at(1.6, -3.7, .1, rz=.35, rx=.5): g.box(2.3, .8, .6, PALE[2], (0, 0, -.2), .97)
    rubble(g, 11, 5.2, PALE, (.16, .42), 2.); boulder(g, .5, (-3.6, .2, .5), (1.4, 1, .5), 12, '#5e6644')
def wreck(g): # lies on its side in the sand, the bow towards -Y
    def P(t, v, s): w = 2.35*max(.05, 1-abs(t)**2.6)**.7; return (s*w*math.sin(v*PI/2)**.8, 7*t, .1+2.7*v**1.7+.5*max(0, -t)**2)
    with g.at(0, 0, -.62, ry=.3, rz=0):
        K = [(-1.06, 2.9), (-.9, 1.), (-.6, .2), (0, 0), (.5, .05), (.95, .5)]; [g.beam((0, 7*a, b), (0, 7*c, d), .2, WOOD[1], 6, .18) for (a, b), (c, d) in zip(K, K[1:])]
        for i in range(12):
            t = -.84+1.62*i/11
            for s in (-1, 1): top = g.r.uniform(.45, 1.) if s > 0 else g.r.uniform(.72, 1.); Q = [P(t, top*j/4, s) for j in range(5)]; [g.beam(a, b, .105, WOOD[i % 3], 4, .085) for a, b in zip(Q, Q[1:])]
        for v, a, b in ((.3, -.8, .7), (.42, -.8, .5), (.54, -.62, .72), (.66, -.8, -.1), (.8, -.55, .35)):
            m = int((b-a)/.147)
            for j in range(m): q, r = lerp(a, b, j/m), lerp(a, b, (j+.96)/m); p1, p2, p3, p4 = P(q, v, -1), P(r, v, -1), P(r, v+.1, -1), P(q, v+.1, -1); g.face([p1, p2, p3, p4], WOOD[(j+int(v*10)) % 3], .1); g.face([p4, p3, p2, p1], WOOD[1], .1)
        for t in (-.3, .12, .5): g.beam(P(t, .7, -1), P(t, .55, 1), .1, WOOD[1], 5)
    g.beam((1.2, -2.2, .1), (6.2, 1.6, .22), .2, WOOD[2], 7, .12); g.beam((3.5, .8, .15), (4.7, -1.1, .3), .09, WOOD[0], 5, .06); g.face([(3., -.6, .12), (4.6, .6, .16), (5.1, -.7, .06), (3.9, -1.9, .06)], '#8f887a'); crate_ = [g.box(.7, .7, .6, WOOD[i], (x, y, -.15), 1, z) for i, (x, y, z) in enumerate(((3.1, 2.9, .4), (-3.4, -2.1, 1.)))]
def bones(g): # of something large that nobody has seen alive
    N = 9; S = [(0, -2.6+.62*i, .16+.5*math.sin(PI*i/(N-1))) for i in range(N)]; [g.beam(a, b, .13, BONE, 5, .12) for a, b in zip(S, S[1:])]
    for i in range(1, N-1):
        for s in (-1, 1):
            if (i, s) in ((3, 1), (6, -1)): continue
            x, y, z = S[i]; q = 1.05*math.sin(PI*(i+.6)/N); R = [(0, y, z), (s*.75*q, y-.05, z+.55*q), (s*1.15*q, y-.1, z+.1), (s*.95*q, y-.12, -.15)]; [g.beam(a, b, .06, BONE, 4, .05) for a, b in zip(R, R[1:])]
    with g.at(.25, -3.6, .22, rz=.35): g.ico(.42, BONE, (0, 0, 0), (.85, 1.25, .75), .06, 1); g.box(.46, .75, .26, BONE, (0, -.72, -.2), .75); [g.ico(.12, '#2d2722', (s*.2, -.28, .16), sub=0) for s in (-1, 1)]; [(g.beam((s*.3, .15, .15), (s*.95, .1, .4), .1, '#8a8271', 5, .07), g.beam((s*.95, .1, .4), (s*1.2, -.35, .75), .07, '#8a8271', 5, .015)) for s in (-1, 1)]
def battle(g): # nobody came back to clean up
    for i in range(8): a = i*2.4; d = .5+.33*i; x, y = d*math.cos(a), d*math.sin(a); l = V3(g.r.uniform(-.3, .3), g.r.uniform(-.3, .3), 0); b, t = V3(x, y, -.1), V3(x, y, .85)+l; g.beam(b, t, .022, WOOD[2], 4); [g.face([t, t+V3(.1*math.cos(q), .1*math.sin(q), .02), t+V3(.1*math.cos(q), .1*math.sin(q), -.2)-l*.2, t-V3(0, 0, .24)-l*.25][::k], '#a49b8b') for q in (0, 2.1, 4.2) for k in (1, -1)]
    for x, y, rx, ry, c in ((-1.7, .4, .16, .1, '#5e3a32'), (1.6, -1.2, .5, -.3, '#3b4552')):
        with g.at(x, y, .1, rx=rx, ry=ry): g.cyl(.56, .56, .07, 11, '#4a3b2f'); g.cyl(.49, .46, .12, 11, c); g.ico(.14, '#77716b', (0, 0, .13), sub=0)
    g.beam((.4, 1.5, -.2), (1.3, .8, 3.3), .06, WOOD[1], 5, .045); [g.face([(1.02, 1.02, 2.2), (1.28, .8, 3.2), (.75, .25, 2.75), (.95, .5, 2.3), (.6, .3, 1.9)][::k], '#5a342d') for k in (1, -1)]
    g.beam((-.9, -1.9, .06), (1.1, -2.5, .1), .045, WOOD[0], 5); g.beam((1.1, -2.5, .1), (1.45, -2.6, .1), .08, '#77726e', 4, .01); marker(g, -.5, -.9, 'sword', 1.1, (.3, .15), .6)
    with g.at(2.5, 1.2, .05, rx=.22, ry=.12): [g.beam((.72*math.cos(a), .72*math.sin(a), .05), (.72*math.cos(a+PI/5), .72*math.sin(a+PI/5), .05), .07, WOOD[1], 4) for a in [i*PI/5 for i in range(8)]]; [g.beam((0, 0, .05), (.7*math.cos(a), .7*math.sin(a), .05), .045, WOOD[0], 4) for a in [i*PI/3 for i in range(5)]]; g.cyl(.16, .16, .22, 7, WOOD[1], (0, 0, -.05))
def snag(seed): # what a storm left of a spruce
    g = Geo(seed, .07); r = g.r; c = '#6a635d'; roots(g, .34, c, 5, .8); P = [(0, 0, -.1), (.1, .05, 2.6), (.05, .2, 5.1), (.22, .25, 7.2)]; [g.beam(P[i], P[i+1], .36-.09*i, c, 6, .27-.09*i) for i in range(3)]; g.beam(P[3], (.5, .2, 8.1), .09, '#8b8179', 4, .01)
    for i in range(15): z = 1.7+.4*i; a = i*2.4+r.random()*.6; L = (1.25-.05*i)*r.uniform(.35, 1.1); g.beam((.08, .1, z), (.08+L*math.cos(a), .1+L*math.sin(a), z-r.uniform(-.05, .3)*L), .055, c, 3, .012)
    return g.obj('Snag', False)

def remains(): return dict(OldStones=_made(stones, 'a'), OldCairn=_made(cairn, 'a'), OldGraves=_made(graves, 'a'), OldWall=_made(ruin, 'a'), OldTemple=_made(temple, 'a'), OldWreck=_made(wreck, 'a'), OldBones=_made(bones, 'a'), OldBattle=_made(battle, 'a'), DeadTree=bare(41, '#6c645d', h=.92, limbs=4), DeadTree2=bare(57, '#5f5750', h=1.05, limbs=3), DeadPine=snag(5))
