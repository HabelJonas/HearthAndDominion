"""The people of the towns: farmers, craftsmen, their wives and daughters, and the hunters, in the clothes of their land. Several looks for each people, the game picks one for everybody.
A limb is one skin whose rings hang on different bones, and hems hang on the legs, so cloth moves with every step. Looks towards -Y, the right hand is at -X, like everyone in figures.py."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from figures import *

DARK = '#1a1410'
def dim(c, k): return cmix(c, DARK, k)
T1, T2, T3 = TEAM, dim(TEAM, .2), dim(TEAM, .4) # the colour of the owner in the light, in a fold and as a hem
LINEN, WOOL, UMBER, MOSS, SLATE, STRAW, HIDE = '#d6c8a8', '#8d7855', '#5f4631', '#565b3c', '#5d5c58', '#c4a057', '#6a4529'
BROWN, BLOND, GINGER, BLACK, GREY, SNOW = '#4a3021', '#b48f4e', '#8a4c26', '#251a15', '#8d877c', '#cfc9bc'
FAIR, TAN, OLIVE, RUDDY = '#dba883', '#c08a60', '#b98459', '#d0936c'

class Body:
    """The measures of one person in metres. wide: how strong, belly: how well fed, k: how tall."""
    def __init__(s, woman=False, k=1., wide=1., belly=0., collar=False):
        s.woman, s.k, s.w, s.belly, s.top = woman, k, wide, belly, .84 if collar else 1; # the arms end lower when something lies over the shoulders
        s.hip, s.knee, s.ankle = .9*k, .485*k, .1; s.sho = (1.4 if woman else 1.445)*k; s.elb = s.sho-.285*k; s.hand = s.elb-.3*k; s.neck = s.sho+.085; s.waist = (1.03 if woman else 1.02)*k; s.ax = (.194 if woman else .234)*wide; s.lx = .092 if woman else .102
        a, b, y = (.125, .1, .004) if woman else (.15+.03*belly, .115+.05*belly, .004-.035*belly); w = wide; ch = s.waist+(s.sho-s.waist)*.6
        s.trunk = [(s.hip-.08, .15*w, .125*w, 0, 'Hips'), (s.hip, .168*w, .135*w, 0, 'Hips'), (s.waist, a*w, b*w, y, 'Hips'), (s.waist+.1, (a+.016)*w, (b+.012)*w, y*.6, 'Chest'), (ch, (.163 if woman else .194)*w, (.137 if woman else .14)*w, -.018 if woman else -.004, 'Chest'), (s.sho-.03, s.ax-.012, .12*w, .004, 'Chest'), (s.sho+.025, s.ax-.055, .1*w, .01, 'Chest'), (s.sho+.062, .098, .078, .014, 'Chest'), (s.sho+.09, .062, .06, .014, 'Chest')]
    def at(s, z):
        """Half width, half depth and middle of the body at this height."""
        R = s.trunk
        for p, q in zip(R, R[1:]):
            if z <= q[0]: t = clamp((z-p[0])/(q[0]-p[0])); return lerp(p[1], q[1], t), lerp(p[2], q[2], t), lerp(p[3], q[3], t)
        return R[-1][1:4]

def bones(g, B):
    for s, k in ((1, 'L'), (-1, 'R')):
        for n, x, z in (('Arm', B.ax, B.sho), ('Fore', B.ax, B.elb), ('Hand', B.ax, B.hand), ('Thigh', B.lx, B.hip), ('Shin', B.lx, B.knee), ('Foot', B.lx, B.ankle)):
            with g.part(n+k, (s*x, 0, z)): pass
    for n, z in (('Hips', B.hip), ('Chest', B.waist+.03), ('Head', B.neck)):
        with g.part(n, (0, 0, z)): pass
def cloth(g, rings, c, on, closed=True):
    """A skin where every corner may hang on a bone of its own."""
    n = len(rings[0]); on = [[o]*n if isinstance(o, str) else o for o in on]
    for i in range(len(rings)-1):
        for j in range(n if closed else n-1): # every layer is cut along the same diagonal, so one never comes through another when they twist
            k = (j+1) % n; q = [rings[i][j], rings[i][k], rings[i+1][k], rings[i+1][j]]; o = [on[i][j], on[i][k], on[i+1][k], on[i+1][j]]; w = 1+(g.r.random()-.5)*2*g.jit; cc = tuple(min(4, x*w) for x in cmix(*[c(i, j) if callable(c) else c]*2, 0)); [g.face([q[a] for a in t], cc, 0, [o[a] for a in t]) for t in ((0, 1, 2), (0, 2, 3))]
def ring(z, a, b, y=0, n=10, wave=0., drop=0., x=0): return [(x+a*(1+wave*(1 if j % 2 else -1))*math.sin(2*PI*j/n), y-b*(1+wave*(1 if j % 2 else -1))*math.cos(2*PI*j/n), z-(drop if j % 2 else 0)) for j in range(n)] # the first corner is in front
def arc(z, a, b, y, gap, n=12, x=0): return [(x+a*math.sin(t), y-b*math.cos(t), z) for t in [gap+(2*PI-2*gap)*i/(n-1) for i in range(n)]] # open in front, for hair and hoods. gap: half of the opening, in radians
def bib(z, a, b, y, half, n=5, x=0): return [(x+a*math.sin(t), y-b*math.cos(t), z) for t in [-half+2*half*i/(n-1) for i in range(n)]] # only in front, for aprons and beards
def leg(pts, k): return ['Hips' if abs(p[0]) < .025 or k == 'Hips' else k+('L' if p[0] > 0 else 'R') for p in pts]
def skirts(g, B): # a wide skirt has bones of its own: front and back on each side, above and below the knee. The game swings them ahead of the legs.
    for y, f in ((-1, 'F'), (1, 'B')):
        for x, k in ((1, 'L'), (-1, 'R')):
            with g.part('Skirt'+f+k, (x*B.lx, 0, B.hip)): pass
    if B.low:
        for y, f in ((-1, 'F'), (1, 'B')):
            for x, k in ((1, 'L'), (-1, 'R')):
                with g.part('Hem'+f+k, (x*B.lx, y*.12, B.knee)): pass
def drape(g, B, p): # the bone that holds this corner of a skirt, a cloak or an apron. All layers use it, so none comes through another one.
    if p[2] > B.hip-.06: return 'Hips'
    return ('Skirt' if p[2] > B.knee-.03 or not B.low else 'Hem')+('F' if p[1] < 0 else 'B')+('L' if p[0] > 0 else 'R')
def round_(row, n, folds): # a ring of a skirt. No corner is exactly in front, so its left and its right half are the same.
    z, a, b, y, f = row; w = [1+folds*f*(1 if min(j, n-1-j) % 2 else -1) for j in range(n)]; return [(a*w[j]*math.sin(2*PI*(j+.5)/n), y-b*w[j]*math.cos(2*PI*(j+.5)/n), z) for j in range(n)]
def wear(g, B, rows, n, folds, c, hidden=0): # hidden: so many rows from the top lie below something else and are left out
    B.low = rows[-1][0] < B.knee; B.skirt = rows, n, folds; skirts(g, B); R = [round_(r, n, folds) for r in rows][hidden:]; cloth(g, R, lambda i, j: c(i+hidden, j), [[drape(g, B, p) for p in r] for r in R])
def over(B, z, out): # the skirt at this height, a little further out: for everything that is worn above it
    rows, n, folds = B.skirt; p, q = next(((p, q) for p, q in zip(rows, rows[1:]) if q[0] <= z+1e-6), rows[-2:]); t = max(0, (z-p[0])/(q[0]-p[0])); r = [lerp(u, v, t) for u, v in zip(p, q)]; r[0] = z; r[1] += out; r[2] += out; return round_(r, n, folds)
def grow(g, bone, f, at): # makes everything on a bone larger, so faces and hands can be seen from where the player looks
    k = list(g.bones).index(bone)
    for face, on in zip(g.f, g.b):
        for v, b in zip(face, on):
            if b == k: g.v[v] = tuple(p+(q-p)*f for p, q in zip(at, g.v[v]))

# ---------- the body ----------
def hand(g, B, x, s, c):
    z = B.hand
    g.loft([ell(x, 0, z+.075, .034, .03, 6), ell(x, -.004, z+.03, .045, .036, 6), ell(x, -.012, z-.025, .047, .041, 6), ell(x, -.02, z-.07, .038, .04, 6), ell(x, -.022, z-.092, .02, .026, 6)], c, cap0=True, cap1=True); g.beam((x-s*.026, -.03, z+.035), (x-s*.022, -.066, z-.03), .018, c, 4, .013)
def arms(g, B, sleeve, skin_c, style='rolled', cuff=None, under=LINEN):
    """long: to the wrist. rolled: turned up below the elbow. short: open above the elbow. wide: a hanging sleeve over a tight one. bare: none."""
    q = B.w*(.86 if B.woman else 1); e, h, top = B.elb, B.hand, B.sho; u = B.top
    for s, k in ((1, 'L'), (-1, 'R')):
        x = s*B.ax; A, F = 'Arm'+k, 'Fore'+k; t = lambda z, r, on, dx=0: (ell(x-s*dx, 0, z, r*q, r*q*1.04, 7, .2), on)
        def tube(rows, c, cap0=False, cap1=False): skin(g, [r for r, _ in rows], c, [o for _, o in rows], cap0, cap1)
        head_ = ([t(top+.042, .04, A, .05), t(top+.022, .068, A, .024), t(top-.03, .082, A, .004)] if u == 1 else [t(top-.012, .03, A, .03), t(top-.022, .056, A, .015), t(top-.05, .07, A)])+[t(top-.1, .083 if u == 1 else .076, A), t(e+.07, .071, A)]
        bare = lambda *o: tube([*o, t(e-.02, .054, F), t(e-.1, .057, F), t(h+.065, .037, F)], skin_c)
        if style == 'long': tube([*head_, t(e-.02, .07, F), t(e-.12, .066, F), t(h+.095, .05, F)], sleeve, True); tube([t(h+.125, .058, F), t(h+.07, .056, F), t(h+.07, .03, F)], cuff or dim(sleeve, .2), True)
        elif style == 'rolled': tube([*head_, t(e-.02, .07, F), t(e-.06, .07, F)], sleeve, True); tube([t(e-.035, .06, F), t(e-.045, .083, F), t(e-.1, .08, F), t(e-.105, .05, F)], cuff or dim(sleeve, .12)); bare(t(e+.02, .05, F))
        elif style == 'short': tube([*head_[:4], t(e+.09, .092, A)], sleeve, True); tube([t(e+.11, .094, A), t(e+.075, .096, A), t(e+.08, .06, A)], cuff or dim(sleeve, .2)); bare(t(top-.1, .058, A), t(e+.05, .055, A))
        elif style == 'wide': tube([*head_[:4], t(e+.06, .083, A), t(e-.04, .1, F), t(e-.13, .125, F)], sleeve, True); tube([t(e-.115, .127, F), t(e-.145, .13, F), t(e-.14, .07, F)], cuff or dim(sleeve, .25)); tube([t(e+.04, .05, F), t(e-.1, .055, F), t(h+.06, .045, F)], under)
        else: tube([*([t(top+.038, .036, A, .05), t(top+.018, .06, A, .024), t(top-.035, .072, A, .004)] if u == 1 else [t(top-.012, .03, A, .03), t(top-.022, .05, A, .015), t(top-.05, .064, A)]), t(top-.1, .07, A), t(top-.17, .06, A), t(e+.05, .053, A)], skin_c, True); bare(t(e+.05, .053, A))
        with g.part('Hand'+k): hand(g, B, x, s, skin_c)
def legs(g, B, hose, shoe=HIDE, kind='shoe', wraps=None, skin_c=None):
    """kind: shoe, boot, sandal or clog. wraps: bands of linen from the ankle to the knee."""
    q = B.w*(.94 if B.woman else 1); h, k_, a = B.hip, B.knee, B.ankle; c = skin_c or hose
    for s, k in ((1, 'L'), (-1, 'R')):
        x = s*B.lx; T, S = 'Thigh'+k, 'Shin'+k; t = lambda z, r, on, y=0: (ell(x, y, z, r*q, r*q*1.05, 7, .2), on); rows = [t(h+.03, .07, T), t(h-.06, .084, T), t(h-.18, .084, T), t(k_+.07, .067, T), t(k_-.02, .064, S), t(k_-.13, .069, S, .012), t(a+.13, .05, S, .004), t(a+.02, .044, S)]
        skin(g, [r for r, _ in rows], lambda i, j: c if i > 2 or not skin_c else hose, [o for _, o in rows], True)
        if wraps:
            n = 6; z0, z1 = a+.05, k_-.045; r = lambda z: .066 if z > k_-.16 else lerp(.05, .066, (z-z0)/(k_-.16-z0))
            for i in range(n): z = lerp(z0, z1, i/n); d = (z1-z0)/n; rows = [t(z, r(z)+.012, S, .008), t(z+d*1.05, r(z+d)+.005, S, .008)]; skin(g, [r_ for r_, _ in rows], dim(wraps, .16*(i % 2)), [S, S])
        if kind == 'boot': rows = [t(a+.02, .06, S), t(a+.12, .062, S, .004), t(a+.24, .076, S, .008), t(a+.27, .086, S, .008), t(a+.21, .09, S, .008)]; skin(g, [r for r, _ in rows], lambda i, j: dim(shoe, -.12) if i > 2 else shoe, [S]*5)
        with g.part('Foot'+k):
            if kind == 'sandal':
                g.loft([ell(x, -.055, 0, .054, .135, 8), ell(x, -.055, .026, .056, .137, 8)], shoe, cap0=True, cap1=True); g.loft([ell(x, -.06, .024, .042, .118, 8), ell(x, -.045, .06, .042, .1, 8), ell(x, -.004, .11, .04, .05, 8), ell(x, 0, .14, .042, .044, 8)], c, cap1=True); [g.beam((x-.046, y, .03), (x+.046, y, .045+.02*i), .013, shoe, 4) for i, y in enumerate((-.12, -.07))]; g.loft([ell(x, -.012, .085, .048, .06, 8), ell(x, -.008, .105, .047, .056, 8)], shoe)
            elif kind == 'clog': g.loft([ell(x, -.055, 0, .05, .13, 8), ell(x, -.058, .035, .06, .145, 8), ell(x, -.055, .085, .052, .125, 8)], shoe, cap0=True, cap1=True); g.beam((x, -.17, .06), (x, -.215, .1), .03, shoe, 5, .012); g.loft([ell(x, .0, .07, .046, .06, 7), ell(x, 0, .14, .046, .048, 7)], c, cap1=True)
            else: g.loft([ell(x, -.052, 0, .053, .135, 8), ell(x, -.055, .03, .058, .142, 8), ell(x, -.045, .072, .051, .118, 8), ell(x, -.008, .118, .049, .062, 8), ell(x, 0, .155, .054, .056, 8), ell(x, 0, .165, .044, .046, 8)], lambda i, j: dim(shoe, .45) if i == 0 else shoe, cap0=True, cap1=True)
def trunk(g, B, c, grow=.0): cloth(g, [ring(z, a+grow, b+grow, y) for z, a, b, y, _ in B.trunk], c, [o for *_, o in B.trunk])
def nape(g, B, c):
    with g.part('Head'): g.loft([ell(0, .012, B.neck-.05, .058, .056, 7), ell(0, .004, B.neck+.09, .053, .055, 7)], c)
def belt(g, B, c=HIDE, buckle='#a98a4c', z=None, h=.05, grow=.014):
    z = B.waist if z is None else z; a, b, y = B.at(z)
    with g.part('Hips'):
        g.loft([ring(z-h/2, a+grow, b+grow, y), ring(z-h/2, a+grow+.012, b+grow+.012, y), ring(z+h/2, a+grow+.012, b+grow+.012, y), ring(z+h/2, a+grow-.01, b+grow-.01, y)], c)
        if buckle: g.box(.05, .02, h*1.25, buckle, (0, y-b-grow-.016, z-h*.62))
def pouch(g, B, c=HIDE, t=.75, z=None): # hangs on the belt, t: how far around
    z = (z or B.waist)-.03; a, b, y = B.at(z); x, yy = (a+.045)*math.sin(t), y-(b+.045)*math.cos(t)
    with g.part('Hips'):
        with g.at(x, yy, z, rz=t): g.loft([[(-.045, -.02, 0), (.045, -.02, 0), (.045, .03, 0), (-.045, .03, 0)], [(-.056, -.042, -.055), (.056, -.042, -.055), (.056, .03, -.055), (-.056, .03, -.055)], [(-.038, -.03, -.11), (.038, -.03, -.11), (.038, .02, -.11), (-.038, .02, -.11)]], c, cap0=True, cap1=True); g.face([(-.05, -.045, -.004), (.05, -.045, -.004), (.05, -.052, -.05), (0, -.056, -.075), (-.05, -.052, -.05)], dim(c, .25)); g.ico(.009, '#a98a4c', (0, -.057, -.052), sub=0)
def knife(g, B, t=-.95):
    z = B.waist-.01; a, b, y = B.at(z); x, yy = (a+.035)*math.sin(t), y-(b+.035)*math.cos(t)
    with g.part('Hips'): g.beam((x, yy, z), (x*1.06, yy*1.04, z-.17), .019, dim(HIDE, .3), 4, .008); g.beam((x, yy, z), (x*.985, yy, z+.07), .013, '#b99a6c', 4)
def toolbelt(g, B): # a hammer and a chisel in a loop
    a, b, y = B.at(B.waist); x = -a-.03
    with g.part('Hips'): g.beam((x, -.045, B.waist+.05), (x-.012, -.05, B.waist-.2), .012, '#b08a58', 5); g.box(.036, .105, .036, '#7d848a', (x, -.045, B.waist+.045)); g.beam((x+.012, -.09, B.waist+.04), (x+.004, -.095, B.waist-.1), .01, '#9aa2a8', 4, .006)
def kittel(g, B, c, hem=.6, flare=1., trim=None, n=12, folds=.05, top=None, hidden=0):
    """The skirt of a tunic."""
    top = top or B.waist; a, b, y = B.at(top); wear(g, B, [(top+.01, a+.008, b+.008, y, 0), (B.hip+.01, .19*B.w+B.belly*.02, .156*B.w+B.belly*.03, y*.5, .3), (lerp(B.hip, hem, .5), .205*B.w*flare, .178*B.w*flare, 0, .7), (hem+.035, .228*B.w*flare, .205*B.w*flare, 0, 1), (hem, .234*B.w*flare, .211*B.w*flare, 0, 1)], n, folds, lambda i, j: (trim or dim(c, .22)) if i == 3 else dim(c, .05+.13*(j % 2)), hidden)
def gown(g, B, c, hem=.09, flare=1., trim=None, n=14, folds=.055, mid=.28): # mid: a row of corners at this height, where an apron ends
    """A long dress."""
    a, b, y = B.at(B.waist); wear(g, B, [(B.waist+.01, a+.006, b+.006, y, 0), (B.hip, .186*B.w, .158*B.w, 0, .3), (.7*B.k, .212*B.w*flare, .188*B.w*flare, 0, .7), (B.knee+.01, .238*B.w*flare, .214*B.w*flare, 0, .9), (mid, lerp(.284, .238, (mid-hem-.05)/(B.knee-hem-.04))*B.w*flare, lerp(.262, .214, (mid-hem-.05)/(B.knee-hem-.04))*B.w*flare, .004, 1), (hem+.05, .284*B.w*flare, .262*B.w*flare, .008, 1), (hem, .29*B.w*flare, .268*B.w*flare, .008, 1)], n, folds, lambda i, j: (trim or dim(c, .22)) if i == 5 else dim(c, .04+.14*(j % 2)))
def apron(g, B, c, low=.36, half=.85, up=None, strings=True, out=.022):
    """Hangs in front of the skirt. up: it also covers the chest up to this height."""
    a, b, y = B.at(B.waist); rows, n, _ = B.skirt; step = 2*PI/n; zs = [r[0] for r in rows if r[0] > low+.02]+[low]; R = []
    for i, z in enumerate(zs): # its corners lie on the edges of the skirt, its sides somewhere between them
        r = over(B, z, out); e = half*(1-.05*i)/step-.5; k = int(half*(1-.05*(len(zs)-1))/step-.5); side = [tuple(lerp(u, v, e-k) for u, v in zip(r[k], r[k+1]))]+[r[j] for j in range(k, -1, -1)]; R.append([(-x, y_, z_) for x, y_, z_ in side]+side[::-1])
    cloth(g, R, lambda i, j: dim(c, .02+.1*(j % 2)), [[drape(g, B, p) for p in r] for r in R], False)
    if up:
        zs = [B.waist, B.waist+.1, lerp(B.waist, up, .6), up]; R = [bib(z, B.at(z)[0]+out, B.at(z)[1]+out, B.at(z)[2], .8-.12*i, 5) for i, z in enumerate(zs)]; cloth(g, R, lambda i, j: dim(c, .02+.07*(j % 2)), ['Hips', 'Chest', 'Chest', 'Chest'], False)
        with g.part('Chest'): [g.beam(R[-1][0 if s < 0 else -1], (s*.075, -.02, B.sho+.085), .012, dim(c, .3), 4) for s in (-1, 1)]
    if strings: belt(g, B, dim(c, .18), None, h=.032, grow=.022); g.part('Hips').__enter__(); y0 = y+b+.04; [g.beam((s*.012, y0, B.waist), (s*.05, y0+.03, B.waist-.15), .016, dim(c, .1), 4, .01) for s in (-1, 1)]; [g.beam((0, y0, B.waist), (s*.05, y0+.012, B.waist+.03), .017, dim(c, .1), 4, .012) for s in (-1, 1)]

# ---------- heads: z counts from the neck ----------
SKULL = [(.03, .042, .044, -.052), (.052, .066, .074, -.044), (.104, .09, .106, -.022), (.165, .104, .121, -.01), (.225, .107, .127, 0), (.285, .103, .125, .006), (.338, .08, .1, .012), (.366, .036, .05, .014)]
def skull(z, grow=0): # the measures of the head at this height
    for p, q in zip(SKULL, SKULL[1:]):
        if z <= q[0]: t = clamp((z-p[0])/(q[0]-p[0])); return lerp(p[1], q[1], t)+grow, lerp(p[2], q[2], t)+grow, lerp(p[3], q[3], t)
    return SKULL[-1][1]+grow, SKULL[-1][2]+grow, SKULL[-1][3]
def visage(g, B, skin_c, brow=BROWN, lips=None):
    N = B.neck; f = .95 if B.woman else 1; Z = lambda z: N+z*f; nape(g, B, skin_c)
    with g.part('Head'):
        g.loft([ring(Z(z), a*f*(.93 if B.woman and z < .11 else 1), b*f, y) for z, a, b, y in SKULL], skin_c, cap0=True, cap1=True); w = .68 if B.woman else 1
        a, b, c, d = (0, -.124*f, Z(.238 if w == 1 else .225)), (0, -.1315*f-.038*w, Z(.152 if w == 1 else .158)), (.022*w, -.121*f, Z(.146 if w == 1 else .15)), (-.022*w, -.121*f, Z(.146 if w == 1 else .15)); dark = cmix(skin_c, '#a8583c', .16); g.face([a, d, b], dark); g.face([a, b, c], cmix(skin_c, '#ffe0c0', .06)); g.face([d, c, b], dim(skin_c, .25))
        for s in (-1, 1):
            q = lambda x, z, o=.003: (s*x*f, (-.127+.377*x)*f-o, Z(z)); g.face(([q(.026, .206), q(.055, .208), q(.06, .222), q(.05, .23), q(.028, .227)] if B.woman else [q(.026, .205), q(.056, .206), q(.056, .223), q(.027, .225)])[::s], INK); g.beam(q(.021, .2595 if B.woman else .2525, .003), q(.068, .256 if B.woman else .2505, -.002), .0055 if B.woman else .0095, brow, 4, .004)
            g.ico(.03, skin_c, (s*.107*f, .014, Z(.188)), (.42, .9, 1.25), .02, 0)
        q = lambda x, z: (x, -.1325*f+abs(x)*.38, Z(z)); g.face([q(-.026, .1), q(0, .09), q(.026, .1), q(.012, .111), q(0, .107), q(-.012, .111)] if B.woman else [q(-.026, .094), q(.026, .094), q(.021, .106), q(0, .103), q(-.021, .106)], lips or cmix(skin_c, '#7a3a2a', .5))
def hair(g, B, c, low=.1, line=.292, side=1.15, grow=.014, n=12, crown=True):
    """Covers the head down to the neck. line: where it begins above the face, side: how far back it stays from the eyes, in radians. No crown: a hat sits on it, or there is none left."""
    N = B.neck; f = .95 if B.woman else 1; rows = [(low, side+.75), (.16, side+.3), (.215, side), (.262, side-.18), (line, side-.42), (line+.032, .0), (.366, 0)][:None if crown else 4]
    with g.part('Head'): g.loft([arc(N+z*f, *(lambda a, b, y: (a*f, b*f, y))(*skull(z, grow+.004*(i % 2))), gap, n) for i, (z, gap) in enumerate(rows)]+([arc(N+.39*f, .03, .04, .014, 0, n)] if crown else [arc(N+.28*f, .098, .12, .006, side-.1, n)]), lambda i, j: dim(c, .1*((i+j) % 2)), closed=False, cap1=crown)
def beard(g, B, c, long=.02, wide=1.75, grow=.013, lip=True):
    N = B.neck; R = [bib(N+z, *skull(max(z, .03), gr), w, 9) for z, gr, w in ((.172, .004, wide), (.118, grow, wide*.96), (.07, grow+.006, wide*.86), (.026, grow+.004, wide*.7))]
    R[0] = [p if abs(i-4) > 1 else (p[0], p[1], N+.112) for i, p in enumerate(R[0])]; R[1] = [p if abs(i-4) > 1 else (p[0], p[1]-.004, N+.09) for i, p in enumerate(R[1])] # leaves the mouth open
    with g.part('Head'): g.loft(R+[[(p[0]*.45, -.09-.02*(1-abs(i-4)/4), N+.03-long-.03*(1-abs(i-4)/4)) for i, p in enumerate(R[-1])]], lambda i, j: dim(c, .12*((i+j) % 2)), closed=False, cap1=True); lip and [g.beam((s*.004, -.14, N+.128), (s*.05, -.124, N+.112), .014, c, 4, .006) for s in (-1, 1)]
def braid(g, B, c, s=1, tie=T1, front=True, long=.3): # over the shoulder
    N = B.neck; y = -1 if front else 1; P = [(s*.085, .05, N+.06), (s*.115, .02*y, N-.03), (s*.112, .115*y-.01, N-.1), (s*.105, .15*y-.012, N-.1-long*.5), (s*.095, .15*y-.012, N-.1-long)]
    with g.part('Chest'):
        for i, (a, b) in enumerate(zip(P, P[1:])): m = tuple((u+v)/2 for u, v in zip(a, b)); g.beam(a, m, .026, c, 5, .032); g.beam(m, b, .032, dim(c, .1), 5, .024)
        g.ico(.024, tie, P[-1], sub=0); g.beam(P[-1], (P[-1][0], P[-1][1], P[-1][2]-.07), .02, c, 5, .008)
def coif(g, B, c=LINEN): # the linen cap of craftsmen, tied under the chin
    N = B.neck; rows = [(.085, 1.62), (.15, 1.42), (.215, 1.2), (.27, .95), (.312, .55), (.345, 0)]
    with g.part('Head'): g.loft([arc(N+z, *skull(z, .015), gap, 12) for z, gap in rows]+[arc(N+.388, .035, .045, .014, 0, 12)], lambda i, j: dim(c, .07*((i+j) % 2)), closed=False, cap1=True); [g.beam((s*.1, -.012, N+.1), (s*.03, -.09, N+.022), .008, dim(c, .1), 4) for s in (-1, 1)]
def gugel(g, B, c=T1, lining=None, tail=True, dags=True):
    """The hood of the German farmers with its collar over the shoulders and a long tip at the back."""
    N = B.neck; d = lambda i, j: dim(c, .16*((i+j) % 2)); lining = lining or dim(c, .45)
    mantle(g, B, c, dags)
    rows = [(-.045, .1, .1, .012, .3), (.03, .112, .122, .002, .62), (.1, .127, .142, 0, .8), (.18, .137, .156, .004, .86), (.26, .135, .157, .012, .78), (.325, .116, .144, .022, .55), (.392, .08, .11, .04, 0), (.418, .034, .05, .066, 0)]; R = [arc(N+z, a, b, y, gap, 12) for z, a, b, y, gap in rows]
    with g.part('Head'):
        g.loft(R, d, closed=False, cap1=True); [g.beam(p[e], q[e], .013, dim(c, .3), 4) for p, q in zip(R[:-2], R[1:-1]) for e in (0, -1)] # the edge around the face
        if tail: P = [(0, .1, N+.4), (0, .185, N+.335), (.012, .205, N+.2), (.02, .2, N+.05), (.028, .215, N-.1)]; [g.beam(a, b, .052-.009*i, d(i, 0), 5, .043-.009*i) for i, (a, b) in enumerate(zip(P, P[1:]))]
def mantle(g, B, c=T1, dags=True, low=.12, n=14): # a collar that lies on the shoulders
    R = [ring(B.sho-low+.01, B.ax+.122, .188*B.w, .004, n, 0, .05 if dags else 0), ring(B.sho-.05, B.ax+.11, .176*B.w, .006, n), ring(B.sho+.02, B.ax+.068, .155*B.w, .01, n), ring(B.sho+.07, B.ax-.005, .13*B.w, .012, n), ring(B.sho+.094, .112, .102, .014, n), ring(B.neck+.035, .082, .082, .012, n)]
    cloth(g, R, lambda i, j: dim(c, (.2 if i == 0 else .02)+.12*(j % 2)), [['Chest' if i > 2 or abs(p[0]) < B.ax*.95 else 'ArmL' if p[0] > 0 else 'ArmR' for p in r] for i, r in enumerate(R)]) # over the arms it moves with them
def strawhat(g, B, c=STRAW, band=T1, r=.3, tall=.11, droop=.035, tip=-.13): # tipped back, so the face can be seen from above
    N = B.neck+.262; n = 14; w = lambda j: .012*math.sin(j*2.4)
    with g.part('Head'):
        with g.at(0, .012, N, rx=tip): o = lambda rr, z: [(rr*math.sin(2*PI*j/n), -rr*1.04*math.cos(2*PI*j/n), z+(w(j) if rr > .2 else 0)) for j in range(n)]; f = lambda i, j: dim(c, .02+.1*((i+j) % 2)); g.loft([o(.12, .012), o(r*.75, -droop*.45), o(r, -droop)], lambda i, j: dim(c, .3)); g.loft([o(r, -droop+.006), o(r*.75, -droop*.4+.018), o(.128, .03), o(.122, .03+tall*.6), o(.092, .03+tall*.95), o(.04, .034+tall)], f, cap1=True); g.loft([o(.133, .032), o(.129, .068)], band)
def kerchief(g, B, c=LINEN, knot=True, long=.12, n=12):
    """A cloth over the hair, tied at the neck, its corner hangs down the back."""
    N = B.neck; f = .95; rows = [(.02, 1.95, .016, .012), (.09, 1.6, .022, .006), (.16, 1.38, .026, 0), (.225, 1.14, .026, 0), (.275, .86, .024, 0), (.31, .46, .022, 0), (.34, 0, .022, 0)]
    with g.part('Head'):
        R = [arc(N+z*f, *(lambda a, b, y: (a*f, b*f, y+dy))(*skull(z, gr)), gap, n) for z, gap, gr, dy in rows]; g.loft(R+[arc(N+.392*f, .034, .046, .016, 0, n)], lambda i, j: dim(c, .02+.1*((i+j) % 2)), closed=False, cap1=True); [g.beam(p[e], q[e], .01, dim(c, .14), 4) for p, q in zip(R[1:-1], R[2:]) for e in (0, -1)]
        if knot: g.ico(.03, dim(c, .1), (0, .125, N+.045), (1.2, .8, .9), sub=0); g.face([(-.07, .12, N+.06), (.07, .12, N+.06), (.045, .15, N-.03), (0, .165, N-long), (-.045, .15, N-.03)], dim(c, .06)); [g.beam((0, .13, N+.045), (s*.035, .155, N-.06), .014, dim(c, .16), 4, .008) for s in (-1, 1)]
def shawl(g, B, c=T1, trim=None): # crossed over the chest
    mantle(g, B, c, False, .15); a, b, y = B.at(B.waist+.12)
    with g.part('Chest'):
        for s in (-1, 1): g.loft([[(s*.1, -.112, B.sho+.07), (s*.17, -.13, B.sho-.0)], [(s*.03, y-b-.052, B.sho-.1), (s*.1, y-b-.045, B.sho-.17)], [(-s*.05, y-b-.032, B.waist+.13), (s*.0, y-b-.034, B.waist+.06)]], dim(c, .08 if s > 0 else .2), closed=False)
def bodice(g, B, c, blouse=LINEN, lace='#d8c79c'):
    """A tight bodice over a blouse that shows at the neck."""
    n = 10; Z = [z for z, *_ in B.trunk]; trunk(g, B, lambda i, j: blouse if i >= 5 or i == 4 and j in (0, n-1) else dim(c, .1*(j % 2)), .004); a, b, y = B.at(B.waist+.1)
    with g.part('Chest'):
        z0, z1 = B.waist+.05, B.trunk[4][0]-.01
        for i in range(3): u, v = lerp(z0, z1, i/3), lerp(z0, z1, (i+1)/3); f = lambda z: B.at(z)[2]-B.at(z)[1]-.012; [g.beam((-s*.03, f(u), u), (s*.03, f(v), v), .006, lace, 3) for s in (-1, 1)]

# ---------- Germans ----------
def bauer(g): # the farmer: hood, belted tunic of plain wool, linen bands around the legs
    B = Body(k=1., wide=1.03, collar=True); bones(g, B); legs(g, B, UMBER, HIDE, 'shoe', '#b9aa88'); arms(g, B, LINEN, RUDDY, 'rolled'); trunk(g, B, lambda i, j: dim(WOOL, .09*(j % 2)), .006); kittel(g, B, WOOL, .57, trim=T2); belt(g, B); pouch(g, B); knife(g, B); visage(g, B, RUDDY, BROWN); hair(g, B, BROWN); beard(g, B, BROWN, .03); gugel(g, B)
def schnitter(g): # the reaper: straw hat, tunic in the colours of the town, sleeves turned up
    B = Body(k=1.02, wide=.98); bones(g, B); legs(g, B, '#6b5a42', HIDE, 'boot'); arms(g, B, LINEN, FAIR, 'rolled'); trunk(g, B, lambda i, j: LINEN if i >= 5 or i == 4 and j in (0, 9) else dim(T1, .1*(j % 2)), .008); kittel(g, B, T1, .62, trim=LINEN); belt(g, B, dim(HIDE, .2)); pouch(g, B, '#7d5a38', -.8); visage(g, B, FAIR, BLOND); hair(g, B, BLOND, .05, crown=False); strawhat(g, B, r=.285)
def meister(g): # the craftsman: older, linen cap, leather apron, a collar of felt on the shoulders
    B = Body(k=.98, wide=1.1, belly=.75, collar=True); bones(g, B); legs(g, B, SLATE, dim(HIDE, .25), 'boot'); arms(g, B, '#7c7466', RUDDY, 'long', LINEN); trunk(g, B, lambda i, j: dim('#7c7466', .09*(j % 2)), .006); kittel(g, B, '#7c7466', .62); apron(g, B, '#7a4f2e', .47, .84, B.sho-.13); pouch(g, B, dim(HIDE, .1), 1.35); toolbelt(g, B); visage(g, B, RUDDY, GREY); beard(g, B, GREY, .06); coif(g, B); mantle(g, B, T1)
def baeuerin(g): # the farmer's wife: white kerchief, bodice and skirt in the colours of the town, apron
    B = Body(True, 1., 1.04); bones(g, B); legs(g, B, '#8a7a5e', '#a07c4e', 'clog'); arms(g, B, LINEN, FAIR, 'rolled'); bodice(g, B, T1); gown(g, B, T1, .1, trim=T3); apron(g, B, '#cdbf9f', .28); visage(g, B, FAIR, BROWN, '#a4553f'); hair(g, B, BROWN, .13, .3, 1.05, .006); kerchief(g, B)
def magd(g): # the maid: kerchief and shawl in the colours of the town, brown dress
    B = Body(True, .98, .97, collar=True); bones(g, B); legs(g, B, '#7a6a50', HIDE); c = '#6d5138'; arms(g, B, c, FAIR, 'rolled', LINEN); trunk(g, B, lambda i, j: dim(c, .1*(j % 2)), .004); gown(g, B, c, .13, trim='#a48a5a', mid=.36); apron(g, B, '#97907c', .36, .7); shawl(g, B); visage(g, B, FAIR, GINGER, '#a4553f'); hair(g, B, GINGER, .13, .3, 1.05, .006); kerchief(g, B, T1, long=.1)
def tochter(g): # the daughter: a crown of braids, white blouse, sleeveless dress
    B = Body(True, 1.01, .94); bones(g, B); legs(g, B, '#8a7a5e', HIDE); arms(g, B, LINEN, FAIR, 'long', T2); bodice(g, B, T1); gown(g, B, '#7d7a58', .1, trim=T1); belt(g, B, T1, None, h=.06); pouch(g, B, HIDE, 1.1); visage(g, B, FAIR, BLOND, '#b0604a'); hair(g, B, BLOND, .08, .285); mane(g, B, BLOND); [braid(g, B, BLOND, s, T1, True, .22) for s in (-1, 1)]; N = B.neck
    with g.part('Head'): n = 14; P = [(.112*math.sin(2*PI*j/n), .008-.128*math.cos(2*PI*j/n), N+.285+.035*math.cos(2*PI*j/n)) for j in range(n)]; [g.beam(P[j], P[(j+1) % n], .031, dim(BLOND, .14*(j % 2)), 5, .024) for j in range(n)]; [g.ico(.022, c, (.11*math.sin(t), .0-.13*math.cos(t), N+.34), sub=0) for t, c in ((-.5, T1), (.0, LINEN), (.5, T1))]

def quiver_(g, B, c=HIDE, trim='#a98a4c'): # arrows on the back and the strap that holds them
    with g.part('Chest'):
        with g.at(.05, .19, B.waist+.0, ry=.38):
            g.cyl(.062, .078, .44, 7, c); g.cyl(.082, .082, .035, 7, trim, (0, 0, .4))
            for i in range(5): a = i*1.26; x, y = .04*math.cos(a), .04*math.sin(a); g.beam((x, y, .36), (x*1.1, y*1.1, .58), .009, '#d0b083', 3); g.box(.036, .036, .09, ('#d9d0bc', T1)[i % 2], (x*1.1, y*1.1, .53))
        P = lambda t, z, o=.02: (lambda a, b, y: ((a+o)*math.sin(t), y-(b+o)*math.cos(t), z))(*B.at(z)); ch = B.trunk[4][0]; Q = [(-PI/2, B.waist+.06), (-.7, ch-.06), (0, B.sho-.09), (.55, B.sho+.02), (PI*.5, B.sho+.09), (PI-.55, B.sho+.02), (PI, B.sho-.09), (PI+.7, ch-.06), (PI*1.5, B.waist+.06)]; Q = [P(t, z) if i != 4 else (.1, .01, B.sho+.085) for i, (t, z) in enumerate(Q)]
        g.loft([[(x, y, z+.024), (x, y, z-.024)] for x, y, z in Q], c, closed=False)
def bycocket(g, B, c=MOSS, feather=T1): # the hat of hunters: a beak in front, turned up behind
    N = B.neck; n = 12
    with g.part('Head'):
        base = [ring(N+z, *skull(min(z, .33), .024), n) for z in (.262, .3)]; brim = []
        for j in range(n): t = 2*PI*j/n; f = max(0, math.cos(t)); r = .185+.12*f**3; brim.append((r*math.sin(t)*.86, -r*math.cos(t)-.005, N+.33-.075*f**.6 if f else N+.335+.045*max(0, -math.cos(t))))
        g.loft([base[0], brim], lambda i, j: dim(c, .22+.1*(j % 2))); g.loft([base[0], base[1], ring(N+.36, .098, .122, .014, n), ring(N+.415, .062, .085, .02, n), ring(N+.44, .02, .03, .025, n)], lambda i, j: dim(c, .02+.1*((i+j) % 2)), cap1=True); g.loft([ring(N+.278, *skull(.278, .03), n), ring(N+.31, *skull(.31, .031), n)], HIDE)
        P = [(.115, -.02, N+.3), (.15, .06, N+.42), (.165, .17, N+.5), (.16, .27, N+.52)]; [g.face([(P[i][0], P[i][1], P[i][2]+w), (P[i][0], P[i][1], P[i][2]-w), (P[i+1][0], P[i+1][1], P[i+1][2]-v), (P[i+1][0], P[i+1][1], P[i+1][2]+v)], dim(feather, .1*i)) for i, (w, v) in enumerate(((.012, .032), (.032, .03), (.03, .004)))]
def jerkin(g, B, c, low=.74): # a sleeveless coat of leather over the tunic
    f = lambda i, j: dim(c, .04+.12*(j % 2)); Z = [(z, a+.018, b+.018, y, o) for z, a, b, y, o in B.trunk[2:6]]; cloth(g, [ring(*r[:4], 10) for r in Z], f, [r[4] for r in Z]); R = [over(B, z, .02) for z in (B.waist, B.hip+.01, (B.hip+low)/2, low)]; cloth(g, R, f, [[drape(g, B, p) for p in r] for r in R])
def jaeger(g): # the hunter: green tunic, leather coat, hat with a feather
    B = Body(k=1.02, wide=1., collar=True); bones(g, B); legs(g, B, '#5c4a35', dim(HIDE, .1), 'boot'); arms(g, B, MOSS, FAIR, 'long', HIDE); trunk(g, B, lambda i, j: dim(MOSS, .1*(j % 2)), .004); kittel(g, B, MOSS, .6); jerkin(g, B, '#6d4a2e'); belt(g, B, dim(HIDE, .35), grow=.034); knife(g, B); visage(g, B, FAIR, GINGER); hair(g, B, GINGER, .07, crown=False); beard(g, B, GINGER, .0, 1.65, .009); mantle(g, B, T1, True, .1); quiver_(g, B); bycocket(g, B)

# ---------- Greeks ----------
CLOTH, OCHRE, SEA, FELT = '#d9d0bc', '#b58a48', '#5f6e66', '#a8946c'
def exomis(g, B, c, skin_c, grow=.006): # a tunic that is pinned on the left shoulder only: the edge runs along the diagonal of the faces
    n = 10; R = [ring(z, a+grow, b+grow, y) for z, a, b, y, _ in B.trunk]; on = [o for *_, o in B.trunk]; naked = {(4, 6), (4, 7), (4, 8), *[(5, j) for j in range(5, 10)], *[(i, j) for i in (6, 7) for j in range(n)]}; split = {(4, 9): 1, (4, 5): 0, (5, 0): 1, (5, 4): 0}
    for i in range(len(R)-1):
        for j in range(n):
            k = (j+1) % n; a, b, d, e = R[i][j], R[i][k], R[i+1][k], R[i+1][j]; A, D = on[i], on[i+1]; cl = dim(c, .1*(j % 2))
            if (i, j) in split: s = split[i, j]; g.face([a, b, d] if s else [a, b, e], cl, on=[A, A, D]); g.face([a, d, e] if s else [b, d, e], skin_c, on=[A, D, D])
            else: g.face([a, b, d, e], skin_c if (i, j) in naked else cl, on=[A, A, D, D])
def border(g, B, c=LINEN, out=.016): # its edge, from the shoulder to below the right arm
    ch = B.trunk[4][0]; P = lambda t, z: (lambda a, b, y: ((a+out)*math.sin(t), y-(b+out)*math.cos(t), z))(*B.at(z))
    with g.part('Chest'):
        for sg in (1, -1): Q = [(.12, .012, B.sho+.075), P(.55 if sg > 0 else PI-.55, B.sho+.02), P(.0 if sg > 0 else PI, B.sho-.05), P(-.65 if sg > 0 else -PI+.65, ch), P(-PI/2, ch-.07)]; [g.beam(a, b, .014, c, 4) for a, b in zip(Q, Q[1:])]
        g.ico(.024, GOLD, (.135, -.03, B.sho+.075), (1, 1, 1), .02, 0)
def himation(g, B, c=T1, trim=None, low=.42, knee=False):
    """The great cloak, worn for work: over the left shoulder, below both arms, across the chest and down to the shins. From the hips down it has the folds of the tunic below it, so the two never come through each other."""
    rows, n, _ = B.skirt
    key = [(-PI, B.sho-.1), (-2.3, B.trunk[4][0]-.03), (-PI/2, B.waist+.03), (-.85, B.trunk[4][0]-.09), (-.3, B.sho-.13), (.1, B.sho-.045), (.5, B.sho+.01), (.85, B.sho-.02), (PI/2, B.sho-.14), (2.3, B.sho-.02), (2.65, B.sho+.01), (PI, B.sho-.1)]
    top = lambda t: next(lerp(p[1], q[1], (t-p[0])/(q[0]-p[0])) for p, q in zip(key, key[1:]) if t <= q[0]+1e-6); end = lambda t: low+.17*max(0, math.sin(t))+.02*math.sin(t*3); cols = []
    for i in range(n+1):
        j = (i+n//2) % n; t = -PI+2*PI*((i % n)+.5)/n; z0, z1 = top(t), end(t); fold = 1+.045*(1 if min(j, n-1-j) % 2 else -1); col = []
        for z in (z0, lerp(z0, B.waist, .5), B.waist-.01, rows[2][0], *([lerp(rows[2][0], z1+.03, .5)] if knee else []), z1+.03, z1): # it hangs freely from the waist, so a raised knee stays below it
            if z > B.hip+.02: a, b, y = B.at(z); k = min(1, (z0-z)*6); p = ((a+.03)*(1+(fold-1)*k)*math.sin(t), y-(b+.034)*(1+(fold-1)*k)*math.cos(t), z); o = 'Chest' if z > B.waist+.03 else 'Hips'
            else: p = over(B, z, .034+.03*(B.hip-z))[j]; o = drape(g, B, p)
            col.append((p, o))
        cols.append(col)
    for i in range(n):
        for k in range(len(cols[0])-1): q = [cols[i][k], cols[i+1][k], cols[i+1][k+1], cols[i][k+1]]; g.face([p for p, _ in q], trim if k == len(cols[0])-2 and trim else dim(c, .03+.15*(i % 2)), on=[o for _, o in q])
    for i in range(n): a, b = cols[i][0], cols[i+1][0]; skin(g, [[(p[0]*w, p[1]*w+u, p[2]+v) for w, u, v in ((1.03, 0, .016), (1.07, 0, -.012), (.98, 0, -.02))] for p in (a[0], b[0])], dim(c, .1+.12*(i % 2)), [a[1], b[1]]) # the rolled edge
    P = lambda t, z, o=.034: (lambda a, b, y: ((a+o)*math.sin(t), y-(b+o)*math.cos(t), z))(*B.at(z))
    with g.part('Chest'): g.loft([[P(.18, B.sho-.05), P(.52, B.sho+.005), P(.9, B.sho-.03)], [(.045, -.085, B.sho+.075), (.1, -.085, B.sho+.07), (.17, -.075, B.sho+.045)], [(.05, .02, B.sho+.108), (.11, .015, B.sho+.1), (.185, .01, B.sho+.075)], [(.045, .105, B.sho+.075), (.1, .105, B.sho+.07), (.17, .095, B.sho+.045)], [P(PI-.18, B.sho-.05), P(PI-.52, B.sho+.005), P(PI-.9, B.sho-.03)]], lambda i, j: dim(c, .02+.15*j), closed=False)
def chlamys(g, B, c=T1, low=.62): # a short cloak, pinned at the right shoulder; it flies behind
    cape(g, c, B.sho+.075, low, B.ax*.92, .15*B.w); mantle(g, B, c, False, .1, 12)
    with g.part('Chest'): g.ico(.03, GOLD, (-.1, -.115, B.sho+.055), (1, .6, 1), .02, 0)
def peplos(g, B, c, over=None, trim=LINEN, hem=.09, flare=.95):
    """The dress of the Greek women: long folds, and a second layer that falls from the shoulders to the hips."""
    trunk(g, B, dim(c, .1), .002); gown(g, B, c, hem, flare, trim, 18, .075); over = over or c; n = 16; ch = B.trunk[4]
    rows = [(B.sho+.066, .13, .085, .012, 'Chest', 0), (B.sho+.01, B.ax-.0, .125*B.w, .004, 'Chest', .2), (ch[0], ch[1]+.022, ch[2]+.022, ch[3], 'Chest', .5), (B.waist+.03, .145*B.w, .125*B.w, 0, 'Hips', .5), (B.waist-.05, .192*B.w, .168*B.w, 0, 'Hips', 1), (B.waist-.085, .202*B.w, .178*B.w, 0, 'Hips', 1)]
    cloth(g, [ring(z, a, b, y, n, .06*f, .035 if i > 3 else 0) for i, (z, a, b, y, _, f) in enumerate(rows)], lambda i, j: trim if i == 4 else dim(over, .03+.14*(j % 2)), [o for *_, o, _ in rows])
    with g.part('Chest'): [g.ico(.022, GOLD, (s*.118, -.07, B.sho+.055), (1, .7, 1), .02, 0) for s in (-1, 1)]
def tainia(g, B, c=T1, z=.262, out=.022, tail=False): # a ribbon around the hair
    N = B.neck; f = .95 if B.woman else 1; a, b, y = skull(z, out)
    with g.part('Head'): g.loft([ring(N+(z-.014)*f, a*f, b*f, y, 12), ring(N+(z+.016)*f, a*f, b*f, y, 12)], c); tail and [g.beam((s*.015, y+b, N+z), (s*.045, y+b+.04, N+z-.15), .013, c, 4, .008) for s in (-1, 1)]
def bun(g, B, c): # hair gathered at the back of the head
    N = B.neck
    with g.part('Head'): g.ico(.066, c, (0, .15, N+.23), (1.05, .95, .95), .06, 1, dim(c, .25)); [g.beam((s*.09, -.055, N+.2), (s*.075, .07, N+.1), .02, dim(c, .1), 5, .014) for s in (-1, 1)]
def curls(g, B, c):
    N = B.neck
    with g.part('Head'):
        for i, (t, z) in enumerate([(t, .315) for t in (-1.0, -.35, .35, 1.0)]+[(t, .27) for t in (-1.65, 1.65, 2.4, -2.4, PI)]+[(t, .19) for t in (-2.0, 2.0, 2.7, -2.7)]): a, b, y = skull(z, .012); g.ico(.044, dim(c, .1*(i % 2)), (a*math.sin(t), y-b*math.cos(t), N+z), (1, 1, .95), .1, 0)
        g.ico(.1, c, (0, .015, N+.33), (1, 1.15, .6), .08, 1)
def mane(g, B, c, low=.3): # open hair down the back
    N = B.neck; rows = [(.13, *skull(.13, .018), 1.45, 'Head'), (.02, .1, .1, .02, 1.6, 'Head'), (-.1, .125, .115, .035, 1.75, 'Chest'), (-low*.7, .115, .125, .04, 2., 'Chest'), (-low, .07, .118, .045, 2.35, 'Chest')]; cloth(g, [arc(N+z, a, b, y, gap, 9) for z, a, b, y, gap, _ in rows], lambda i, j: dim(c, .04+.14*(j % 2)), [o for *_, o in rows], False)
def pilos(g, B, c=FELT, band=T1): # the felt cap of craftsmen and sailors
    N = B.neck; rows = [(.235, .024, .0), (.27, .024, 0), (.315, .02, 0)]
    with g.part('Head'): g.loft([ring(N+z, *skull(z, gr), 12) for z, gr, _ in rows]+[ring(N+.375, .075, .088, .02, 12), ring(N+.425, .036, .042, .028, 12), ring(N+.45, .01, .012, .032, 12)], lambda i, j: dim(c, .02+.1*((i+j) % 2)), cap1=True); g.loft([ring(N+.226, *skull(.226, .03), 12), ring(N+.262, *skull(.262, .03), 12)], band)
def veil(g, B, c=T1, trim=None): # the cloak drawn over the head
    N = B.neck; f = .95; rows = [(.352, .036, 0, 'Head'), (.3, .03, .5, 'Head'), (.235, .034, .95, 'Head'), (.15, .036, 1.2, 'Head')]; R = [arc(N+z*f, *(lambda a, b, y: (a*f, b*f, y))(*skull(z, gr)), gap, 12) for z, gr, gap, _ in rows]+[arc(N+.03, .13, .135, .02, 1.25, 12), arc(B.sho+.02, B.ax+.055, .165*B.w, .02, .95, 12), arc(B.sho-.1, B.ax+.105, .19*B.w, .015, .9, 12), arc(B.sho-.24, B.ax+.1, .2*B.w, .015, 1.05, 12), arc(B.sho-.34, B.ax+.04, .205*B.w, .02, 1.5, 12)]
    cloth(g, R, lambda i, j: trim if trim and i == len(R)-2 else dim(c, .03+.13*(j % 2)), ['Head']*5+['Chest']*4, False)
    with g.part('Head'): g.loft([R[0], arc(N+.412*f, .045, .062, .016, 0, 12)], c, closed=False, cap1=True); [g.beam(p[e], q[e], .01, trim or dim(c, .2), 4) for p, q in zip(R[:4], R[1:5]) for e in (0, -1)] # the border runs across the forehead and down on both sides
def georgos(g): # the farmer: a tunic in the colours of the town that leaves the right arm free, felt cap
    B = Body(k=1., wide=1.02); bones(g, B); legs(g, B, OLIVE, HIDE, 'sandal'); arms(g, B, None, OLIVE, 'bare'); exomis(g, B, T1, OLIVE); border(g, B, CLOTH); kittel(g, B, T1, .56, 1.04, CLOTH, 16, .075); belt(g, B, '#8a5d34'); pouch(g, B, HIDE, .9); visage(g, B, OLIVE, BLACK); hair(g, B, BLACK, crown=False); beard(g, B, BLACK, .01); pilos(g, B, '#b7a47c')
def theristes(g): # the reaper: straw hat, white tunic, a short cloak
    B = Body(k=1.02, wide=.97, collar=True); bones(g, B); legs(g, B, TAN, HIDE, 'sandal'); arms(g, B, CLOTH, TAN, 'short', T2); trunk(g, B, lambda i, j: dim(CLOTH, .09*(j % 2)), .006); kittel(g, B, CLOTH, .55, 1.02, T1, 16, .075); belt(g, B, HIDE); visage(g, B, TAN, BROWN); hair(g, B, BROWN, .09, crown=False); beard(g, B, BROWN, -.02, 1.55, .006); strawhat(g, B, '#b99a5c', T1, .27, .085, .012); chlamys(g, B)
def geron(g): # the old man: white beard, the great cloak
    B = Body(k=.97, wide=1.); bones(g, B); legs(g, B, OLIVE, HIDE, 'sandal'); arms(g, B, CLOTH, OLIVE, 'short'); trunk(g, B, lambda i, j: dim(CLOTH, .09*(j % 2)), .004); kittel(g, B, CLOTH, .34, 1.08, OCHRE, 16, .07, hidden=2); himation(g, B, T1, T3); visage(g, B, OLIVE, SNOW); hair(g, B, SNOW, .05, .24, 1.35, crown=False); beard(g, B, SNOW, .09)
def gyne(g): # the farmer's wife: white dress, the upper layer in the colours of the town, hair tied up
    B = Body(True, 1., 1.03); bones(g, B); legs(g, B, TAN, HIDE, 'sandal'); arms(g, B, None, TAN, 'bare'); peplos(g, B, CLOTH, T1, OCHRE); belt(g, B, OCHRE, None, h=.035, grow=.03); visage(g, B, TAN, BLACK, '#9c4a38'); hair(g, B, BLACK, .1); bun(g, B, BLACK); tainia(g, B, CLOTH)
def hydrophoros(g): # she who carries the water: dress of saffron, the cloak drawn over the head
    B = Body(True, .98, .98); bones(g, B); legs(g, B, OLIVE, HIDE, 'sandal'); arms(g, B, OCHRE, OLIVE, 'short', CLOTH); trunk(g, B, lambda i, j: dim(OCHRE, .1*(j % 2)), .003); gown(g, B, OCHRE, .1, .95, CLOTH, 18, .07); belt(g, B, HIDE, None, h=.04); visage(g, B, OLIVE, BROWN, '#94483a'); hair(g, B, BROWN, .13, .3, 1.05, .006); veil(g, B, T1, CLOTH)
def kore(g): # the daughter: dress in the colours of the town with a white border, open hair, ribbon
    B = Body(True, 1.01, .93); bones(g, B); legs(g, B, TAN, HIDE, 'sandal'); arms(g, B, None, TAN, 'bare'); peplos(g, B, T1, T1, CLOTH, .1); belt(g, B, CLOTH, None, h=.035, grow=.03); visage(g, B, TAN, BROWN, '#a8543f'); hair(g, B, BROWN, .08, .285); mane(g, B, BROWN, .34); tainia(g, B, GOLD, tail=False)

def kynegos(g): # the hunter: bare arm, short cloak, broad hat, high boots
    B = Body(k=1.02, wide=.99, collar=True); bones(g, B); c = '#9a7448'; legs(g, B, OLIVE, '#7a5232', 'boot', skin_c=OLIVE); arms(g, B, None, OLIVE, 'bare'); exomis(g, B, c, OLIVE); border(g, B, HIDE); kittel(g, B, c, .58, 1., T2, 14, .07); belt(g, B, HIDE); knife(g, B); visage(g, B, OLIVE, BLACK); hair(g, B, BLACK, .08, crown=False); quiver_(g, B, '#7a5232', BRONZE); strawhat(g, B, '#a5814e', T1, .26, .08, .0); chlamys(g, B, T1, .78)

def person(fn):
    def made(g):
        fn(g); at = dict(g.bones); grow(g, 'Head', 1.15, at['Head']); [(grow(g, 'Hand'+k, 1.2, (at['Hand'+k][0], 0, at['Hand'+k][2]+.07)), grow(g, 'Foot'+k, 1.1, (at['Foot'+k][0], 0, 0))) for k in 'LR']
    return made
FOLK = dict(GermanHunter=jaeger, GreekHunter=kynegos, GermanVillager=bauer, GermanVillager2=baeuerin, GermanVillager3=schnitter, GermanVillager4=magd, GermanVillager5=meister, GermanVillager6=tochter,
    GreekVillager=georgos, GreekVillager2=gyne, GreekVillager3=theristes, GreekVillager4=hydrophoros, GreekVillager5=geron, GreekVillager6=kore)
FOLK = {k: person(f) for k, f in FOLK.items()}
