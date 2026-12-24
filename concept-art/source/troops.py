"""Soldiers, monks, riders and the creatures of the old tales: armour, helmets, shields and cloaks on the bodies of folk.py.
The same rules as there: looks towards -Y, the right hand is at -X, limbs hang straight down and the game bends them."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from folk import *

MAIL, PLATE, BRASS, COPPER, SOOT, BONE_, PAD = '#5f676b', '#8b949a', '#a98444', '#93672f', '#231d1a', '#d3c9b3', '#a08e6c'
def links(c=MAIL): return lambda i, j: dim(c, .04+.16*((i+j) % 2)) # rings of iron, seen from far away
def plain(c, k=.1): return lambda i, j: dim(c, k*(j % 2))

# ---------- armour: plate shines, mail and linen do not ----------
def armed(g, B, upper, lower, glove, deep=.05):
    """The arms of soldiers: a wide sleeve down to the elbow over a tight one, and gloves."""
    q, e, h, top = B.w, B.elb, B.hand, B.sho
    for s, k in ((1, 'L'), (-1, 'R')):
        x = s*B.ax; A, F = 'Arm'+k, 'Fore'+k; t = lambda z, r, on, dx=0: (ell(x-s*dx, 0, z, r*q, r*q*1.04, 7, .2), on)
        def tube(rows, c, cap=False): skin(g, [r for r, _ in rows], c, [o for _, o in rows], cap)
        tube([t(e+.12, .058, A), t(e+.04, .063, A), t(e-.02, .066, F), t(e-.12, .063, F), t(h+.09, .046, F)], lower); tube([t(top-.01, .03, A, .03), t(top-.02, .06, A, .015), t(top-.05, .079, A), t(top-.13, .088, A), t(e+deep+.06, .085, A), t(e+deep, .092, A), t(e+deep+.006, .05, A)], upper, True)
        with g.part('Hand'+k): hand(g, B, x, s, glove); g.loft([ell(x, 0, h+.15, .05, .05, 7, .2), ell(x, 0, h+.152, .066, .068, 7, .2), ell(x, 0, h+.06, .046, .044, 7, .2)], dim(glove, .12))
def shells(g, B, limb, rows, c, n=8, metal=.3): # plates around both arms or both legs. rows: height, radius, how far in front
    for s, k in ((1, 'L'), (-1, 'R')):
        x = s*(B.lx if limb in ('Thigh', 'Shin', 'Foot') else B.ax)
        with g.part(limb+k), g.mat(metal=metal): g.loft([ell(x, -y, z, r*B.w, r*B.w*1.06, n, .2) for z, r, y in rows], c)
def knobs(g, B, limb, z, r, c, y=.0, sc=(1, 1, 1), sub=1): # caps for knees, elbows and shoulders
    for s, k in ((1, 'L'), (-1, 'R')):
        with g.part(limb+k), g.mat(metal=.3): g.ico(r*B.w, c, (s*(B.lx if limb == 'Shin' else B.ax), -y, z), sc, .02, sub)
def spaulders(g, B, c=PLATE, r=.105): # three plates over each shoulder
    for s, k in ((1, 'L'), (-1, 'R')):
        x = s*B.ax; q = B.w
        with g.part('Arm'+k), g.mat(metal=.3):
            for i, (z0, z1, a, b) in enumerate(((.005, -.105, .088, r), (.045, -.05, .066, r+.006), (.075, .0, .0, r+.004))): p = lambda z, w, o: ell(x-s*o, 0, B.sho+z, w*q, w*q*1.05, 9, .2); g.loft([p(z0, max(a, .02), .02-.004*i), p((z0+z1)/2, lerp(a, b, .75), .008), p(z1, b, 0), p(z1-.012, b-.008, 0)], dim(c, .16*(i % 2)), cap0=True)
def greaves(g, B, c=PLATE, knee=True):
    a, k = B.ankle, B.knee; shells(g, B, 'Shin', [(k-.035, .05, .004), (k-.03, .071, .004), (k-.13, .078, -.008), (a+.13, .057, .0), (a+.035, .053, .002), (a+.03, .04, .0)], c)
    if knee: knobs(g, B, 'Shin', k+.012, .061, dim(c, -.08), .032, (1, .85, 1.12))
def patch(g, B, P, z0, c, out=.03, bone='Chest', x0=0): # a flat sign on the front of the body
    def f(x, z): a, b, y = B.at(z0+z); u = clamp((x+x0)/(a+out), -.98, .98); return (x+x0, y-(b+out)*math.sqrt(1-u*u), z0+z)
    with g.part(bone): g.poly(P, c, f)
def cross_(w=.1, h=.13, low=.17, t=.017, e=.034): # a cross whose arms grow wider towards their ends
    return [(-e, h), (e, h), (t, t), (w, e), (w, -e), (t, -t), (e*.9, -low), (-e*.9, -low), (-t, -t), (-w, -e), (-w, e), (-t, t)]
def coat(g, B, c, low=.6, trim=None, out=.02): # without sleeves, worn over mail
    Z = [(z, a+out, b+out, y, o) for z, a, b, y, o in B.trunk[2:7]]; f = lambda i, j: dim(c, .02+.12*(j % 2)); cloth(g, [ring(*r[:4], 10) for r in Z], f, [r[4] for r in Z])
    R = [over(B, z, out) for z in (B.waist, B.hip+.01, (B.hip+low)/2, low+.03, low)]; cloth(g, R, lambda i, j: trim if trim and i == 3 else f(i, j), [[drape(g, B, p) for p in r] for r in R])
def scabbard(g, B, s=1, L=.6, c=dim(HIDE, .35), hilt=PLATE):
    a, b, y = B.at(B.waist); p = Vector((s*(a+.055), -.07, B.waist-.03)); d = Vector((s*.12, .5, -.86)).normalized(); e = Vector((0, .86, .5)).normalized()
    with g.part('Hips'):
        g.beam(p, p+d*L, .03, c, 4, .016); g.beam(p-d*.02, p-d*.15, .015, dim(HIDE, .1), 5); g.beam(p+d*(L-.05), p+d*(L+.02), .022, hilt, 4, .008)
        with g.mat(metal=.3): g.beam(p-e*.075, p+e*.075, .014, hilt, 4); g.ico(.024, hilt, p-d*.165, sub=0)
def cloak(g, B, c, low=.3, hem=None, clasp=BRASS, n=9, wide=1.):
    """Hangs from the shoulders down the back, in folds. The lower half lags behind the upper one."""
    top = B.sho+.03; mid = (top+low)/2; y0 = .14*B.w
    with g.part('Cape', (0, y0, top-.03)): pass
    with g.part('Cape2', (0, y0+.07, mid)): pass
    rows = [(B.sho+.085, .1, .075, .02, 1.3, 'Chest', 0), (B.sho+.045, B.ax-.045, .12*B.w, .022, 1.35, 'Chest', .2), (B.sho-.05, B.ax+.012, .165*B.w, .03, 1.85, 'Chest', .4), (lerp(top, mid, .55), B.ax+.02, .19*B.w, .045, 1.98, 'Cape', .8), (mid, (B.ax+.04)*wide, .205*B.w, .07, 1.95, 'Cape2', 1), (lerp(mid, low, .5), (B.ax+.075)*wide, .225*B.w, .1, 1.92, 'Cape2', 1.2), (low+.035, (B.ax+.105)*wide, .24*B.w, .125, 1.9, 'Cape2', 1.35), (low, (B.ax+.11)*wide, .243*B.w, .128, 1.9, 'Cape2', 1.35)]
    R = [[(x*(1+w*.05*(1 if j % 2 else -1)), yy+w*.022*(1 if j % 2 else -1), zz) for j, (x, yy, zz) in enumerate(arc(z, a, b, y, gap, n))] for z, a, b, y, gap, _, w in rows]; cloth(g, R, lambda i, j: hem if hem and i == 6 else dim(c, .03+.15*(j % 2)), [o for *_, o, _ in rows], False)
    if clasp:
        with g.part('Chest'): P = [R[1][0], R[1][-1]]; [g.ico(.026, clasp, (p[0], p[1]-.012, p[2]), (1, .7, 1), .02, 0) for p in P]
def ptery(g, B, c, low, tip=None, z=None, n=16, out=.03, w=.8): # strips of leather that hang from the waist
    z = z or B.waist-.03; R = [over(B, q, out) for q in (z, (z+low)/2, low)]
    def at(r, t): k = int(t) % len(r); return tuple(lerp(u, v, t-int(t)) for u, v in zip(r[k], r[(k+1) % len(r)]))
    for i in range(n):
        a, b = [(i+.5+o*w/2)/n*len(R[0]) for o in (-1, 1)]
        for k in (0, 1): q = [at(R[k], a), at(R[k], b), at(R[k+1], b), at(R[k+1], a)]; g.face(q, dim(c, .16*(i % 2)), on=[drape(g, B, p) for p in q])
        if tip: q = [at(R[1], a), at(R[1], b), at(R[2], b), at(R[2], a)]; m = [tuple(lerp(u, v, .72) for u, v in zip(q[x], q[y])) for x, y in ((0, 3), (1, 2))]; o = lambda p: (p[0]*1.03, p[1]*1.03, p[2]); f = [o(m[0]), o(m[1]), o(q[2]), o(q[3])]; g.face(f, tip, on=[drape(g, B, p) for p in q])

# ---------- shields: the origin is the grip, they look towards -Y ----------
def shield_(g, B, fn, away=.11): # away: how far in front of the hand. The hand becomes a fist, so no finger comes through the board
    p = (B.ax, -away, B.hand+.03); k = list(g.bones).index('HandL'); top = B.hand+.05+g.m.translation.z
    for v, b in enumerate(b for f in g.b for b in f):
        if b == k and g.v[v][2] < top: x, y, z = g.v[v]; g.v[v] = (x, y, top+(z-top)*.52)
    with g.part('Shield', p):
        with g.at(*p): fn(g)
def board(g, P, c, bow, rim, back=dim(HIDE, .2), edge=1.07): # a bent board with a rim
    o = lambda k: [(a*k, b*k) for a, b in P]; g.poly(P, c, lambda a, b: (a, bow(a, b), b)); g.poly(P[::-1], back, lambda a, b: (a, bow(a, b)+.03, b)); n = len(P)
    for i in range(n): p, q = P[i], P[(i+1) % n]; f = lambda s, k, d: (s[0]*k, bow(s[0]*k, s[1]*k)+d, s[1]*k); g.face([f(p, .955, -.014), f(q, .955, -.014), f(q, edge, .0), f(p, edge, .0)], rim); g.face([f(p, edge, .0), f(q, edge, .0), f(q, .97, .034), f(p, .97, .034)], dim(rim, .25))
def sign(g, P, c, bow, out=.012): g.poly(P, c, lambda a, b: (a, bow(a, b)-out, b))
KITE = [(-.27, .33), (-.15, .4), (0, .425), (.15, .4), (.27, .33), (.285, .1), (.235, -.17), (.13, -.42), (0, -.6), (-.13, -.42), (-.235, -.17), (-.285, .1)]
def kite_(g, field=T1, sign_c=BONE_, rim='#7b7466'):
    bow = lambda a, b: .75*a*a+.05*b*b; board(g, KITE, field, bow, rim); sign(g, [(-.045, .37), (.045, .37), (.026, .13), (.24, .155), (.24, .045), (.026, .07), (.036, -.46), (0, -.52), (-.036, -.46), (-.026, .07), (-.24, .045), (-.24, .155), (-.026, .13)], sign_c, bow)
    with g.mat(metal=.3): g.ico(.062, PLATE, (0, -.02, .1), (1, .6, 1), .02, 1)
def hoplon_(g, field=T1, sign_c='#c79a4e', r=.44):
    n = 16; at = lambda k, y: [(r*k*math.sin(2*PI*i/n), y, r*k*math.cos(2*PI*i/n)) for i in range(n)]
    with g.mat(metal=.3): g.loft([at(1.0, .035), at(1.03, .012), at(.985, -.012), at(.87, -.02), at(.86, -.03)], lambda i, j: dim(COPPER, (.3, -.1, .05, .25)[i]))
    R = [at(.87, -.024), at(.72, -.076), at(.42, -.116), at(.14, -.13)]; g.loft(R, lambda i, j: dim(field, .05+.05*((i+j) % 2)), cap1=True); g.poly([(p[0], p[2]) for p in at(.97, 0)][::-1], dim(HIDE, .3), lambda a, b: (a, .02, b))
    y = lambda a, b: -.152+.112*((a*a+b*b)/(r*r))**1.3; L = [(.0, .3), (.045, .3), (.25, -.21), (.165, -.21), (0, .16), (-.165, -.21), (-.25, -.21), (-.045, .3)]
    with g.mat(metal=.3): g.poly(L[1:], sign_c, lambda a, b: (a, y(a, b)-.004, b), 1)
    with g.mat(metal=.3): g.beam((0, .035, .16), (0, .085, 0), .02, COPPER, 4); g.beam((0, .085, 0), (0, .035, -.16), .02, COPPER, 4)
TOWER = [ # the arms of a town: a castle with three battlements
    (-.13, -.17), (-.13, .06), (-.165, .06), (-.165, .2), (-.105, .2), (-.105, .15), (-.03, .15), (-.03, .2), (.03, .2), (.03, .15), (.105, .15), (.105, .2), (.165, .2), (.165, .06), (.13, .06), (.13, -.17), (.05, -.17), (.05, -.06), (0, -.015), (-.05, -.06), (-.05, -.17)]
def pavise(g, B, field=T1): # the great shield of the crossbowmen, carried on the back
    P = [(-.2, .36), (-.1, .43), (0, .45), (.1, .43), (.2, .36), (.235, 0), (.225, -.43), (0, -.46), (-.225, -.43), (-.235, 0)]; bow = lambda a, b: .5*a*a
    with g.part('Chest'):
        with g.at(0, .235, B.waist+.13, rz=PI, rx=-.06): board(g, P, field, bow, '#7b7466', dim(HIDE, .2), 1.05); g.poly([(-.035, .43), (.035, .43), (.035, -.45), (-.035, -.45)], dim(field, .12), lambda a, b: (a, -.035, b)); [g.face([(s*.035, -.035, .43), (s*.035, -.035, -.45), (s*.065, .0, -.45), (s*.065, .0, .43)], dim(field, .25)) for s in (-1, 1)]; sign(g, [(x*1., z*1.05-.02) for x, z in TOWER], BONE_, lambda a, b: min(bow(a, b), -.03))
        for s in (-1, 1): a, b, y = B.at(B.sho-.12); g.loft([[(s*.1, -.02, B.sho+.1), (s*.14, -.02, B.sho+.09)], [(s*.13, y-b-.03, B.sho-.1), (s*.17, y-b*.85-.03, B.sho-.1)], [(s*(a+.02), 0, B.waist+.1), (s*(a+.02), .02, B.waist+.13)]], HIDE, closed=False)

# ---------- helmets: z counts from the neck ----------
def aventail(g, B, c=MAIL, low=.08): # a hood of mail that lies on the shoulders and leaves the face open
    N = B.neck; f = links(c); n = 12
    R = [ring(B.sho-low, B.ax+.096, .18*B.w, .004, n), ring(B.sho-.03, B.ax+.088, .168*B.w, .006, n), ring(B.sho+.035, B.ax+.045, .15*B.w, .01, n), ring(B.sho+.085, .15, .125, .012, n), ring(B.neck+.03, .088, .088, .012, n)]
    cloth(g, R, f, [['Chest' if i > 1 or abs(p[0]) < B.ax*.95 else 'ArmL' if p[0] > 0 else 'ArmR' for p in r] for i, r in enumerate(R)])
    with g.part('Head'): H = [arc(N+z, a, b, y, gap, n) for z, a, b, y, gap in ((-.04, .098, .1, .012, .25), (.03, .108, .122, .0, .55), (.09, .121, .139, -.004, .78), (.17, .129, .15, .0, .86), (.25, .126, .15, .006, .8), (.3, .115, .138, .01, .6), (.35, .085, .105, .014, .0))]; g.loft(H, f, closed=False, cap1=True); [g.beam(p[e], q[e], .009, dim(c, .3), 4) for p, q in zip(H[:-1], H[1:-1]) for e in (0, -1)]
def kettle_(g, B, c=PLATE): # the iron hat of foot soldiers
    n = 12; R = lambda r, z, q=1.1: ring(z, r, r*q, 0, n)
    with g.part('Head'), g.mat(metal=.3):
        with g.at(0, .006, B.neck+.275, rx=-.1): g.loft([R(.14, .01), R(.228, -.05)], dim(c, .5)); g.loft([R(.228, -.05), R(.233, -.044), R(.186, -.004), R(.152, .028), R(.147, .078), R(.12, .124), R(.065, .15), R(.02, .155)], lambda i, j: dim(c, (.3, .06, .16, .28, .03, .0, .05)[i]+.07*(j % 2)), cap1=True); g.loft([R(.156, .026), R(.154, .046)], dim(c, .4)); [g.beam((0, y0, z0), (0, y1, z1), .01, dim(c, .2), 4) for (y0, z0), (y1, z1) in zip(((-.163, .055), (-.133, .124), (-.07, .154), (.07, .154), (.133, .124)), ((-.133, .124), (-.07, .154), (.07, .154), (.133, .124), (.163, .055)))]
def topf(g, B, c=PLATE, brass=BRASS): # the great helm, with a cross of brass over the eyes
    N = B.neck; n = 10; rows = [(-.045, .116, .132, -.004), (.0, .125, .146, -.006), (.1, .134, .158, -.006), (.205, .138, .164, -.004), (.21, .131, .157, -.004), (.31, .126, .15, 0), (.375, .108, .128, .004), (.4, .04, .05, .006)]; R = [ring(N+z, a, b, y, n) for z, a, b, y in rows]
    with g.part('Head'), g.mat(metal=.3):
        g.loft(R, lambda i, j: dim(c, (.12, .06, .0, .3, .04, .1, .02)[i]+.08*((i+j) % 2)), cap0=True, cap1=True)
        y = lambda z: next(lerp(p[3]-p[2], q[3]-q[2], clamp((z-p[0])/(q[0]-p[0]))) for p, q in zip(rows, rows[1:]) if z <= q[0]); g.beam((0, y(-.02)-.003, N-.02), (0, y(.2)-.003, N+.2), .012, brass, 4); g.beam((0, y(.2)-.003, N+.2), (0, y(.34)-.003, N+.34), .012, brass, 4)
        for s in (-1, 1): F = lambda x, z, o: (s*x, y(z)+abs(x)*.31-o, N+z); g.face([F(.014, .176, .008), F(.118, .172, .01), F(.118, .194, .01), F(.014, .2, .008)], INK); g.beam(F(.0, .208, .006), F(.128, .203, .002), .01, brass, 4); [g.face([F(x, z, .006), F(x+.012, z, .006), F(x+.006, z+.02, .006)], INK) for x, z in ((.03, .11), (.056, .11), (.082, .11), (.043, .075), (.069, .075), (.03, .04), (.056, .04))]
def wings(g, B, c=T1): # the crest of the order knights: two wings with four feathers each
    N = B.neck+.33
    with g.part('Head'):
        for s in (-1, 1):
            f = lambda x, z, y=0: (s*(.07+x), .015+x*.35+y, N+z); [g.face([f(*p, .006*i) for p in P], dim(c, k)) for i, (P, k) in enumerate((([(.0, .0), (.045, .02), (.12, .22), (.195, .36), (.15, .345), (.06, .25), (.012, .12)], 0), ([(.045, .02), (.08, .03), (.165, .17), (.235, .27), (.19, .275), (.12, .22)], .14), ([(.08, .03), (.1, .025), (.175, .1), (.245, .17), (.205, .185), (.165, .17)], .04), ([(.09, .01), (.105, .0), (.17, .035), (.225, .08), (.19, .1), (.16, .088)], .18)))]
            with g.mat(metal=.3): g.ico(.03, BRASS, (s*.082, .01, N+.035), (1, 1, 1), .02, 0)
def horsehair(g, B, c=T1, z=.4, high=.13, tail=.22, holder=COPPER, w=.022): # a crest from the brow to the back
    N = B.neck; key = [(-.13, z-.105), (-.1, z-.03), (-.04, z+.012), (.03, z+.018), (.095, z-.012), (.145, z-.075), (.168, z-.16)]; out = [(-.215, z+.0), (-.165, z+high*.72), (-.07, z+high*1.12), (.045, z+high*1.16), (.15, z+high*.86), (.225, z+high*.25), (.255, z-tail*.55)]; n = len(key)
    with g.part('Head'):
        for i in range(n-1):
            a, b, d, e = key[i], key[i+1], out[i+1], out[i]; [g.face([(s*w, a[0], N+a[1]), (s*w, b[0], N+b[1]), (s*w*.8, d[0], N+d[1]), (s*w*.8, e[0], N+e[1])], dim(c, .02+.15*(i % 2))) for s in (-1, 1)]; g.face([(-w*.8, e[0], N+e[1]), (w*.8, e[0], N+e[1]), (w*.8, d[0], N+d[1]), (-w*.8, d[0], N+d[1])], dim(c, .08+.12*(i % 2))) if i < n-1 else None
        a, e = key[0], out[0]; g.face([(-w, a[0], N+a[1]), (w, a[0], N+a[1]), (w*.8, e[0], N+e[1]), (-w*.8, e[0], N+e[1])], dim(c, .1)); q, r = key[-1], out[-1]; T = (.235, z-tail-.08)
        [g.face([(s*w, q[0], N+q[1]), (s*w*.8, r[0], N+r[1]), (0, T[0], N+T[1])], dim(c, .1)) for s in (-1, 1)]; g.face([(-w*.8, r[0], N+r[1]), (w*.8, r[0], N+r[1]), (0, T[0], N+T[1])], dim(c, .18))
        with g.mat(metal=.3): [g.beam((0, a[0], N+a[1]-.004), (0, b[0], N+b[1]-.004), w*1.25, holder, 4) for a, b in zip(key, key[1:])]
def corinthian(g, B, c=COPPER): # the helmet of the hoplites: only the eyes and the mouth stay open
    N = B.neck; n = 14; rows = [(-.05, .118, .142, .018), (.0, .112, .13, .008), (.07, .117, .139, -.002), (.15, .122, .146, -.004), (.225, .126, .149, 0), (.29, .122, .146, .006), (.345, .1, .121, .012), (.385, .06, .075, .016), (.4, .015, .02, .018)]; R = [ring(N+z, a, b, y, n) for z, a, b, y in rows]; hi = dim(c, -.16)
    with g.part('Head'), g.mat(metal=.3):
        g.loft(R, lambda i, j: dim(c, .02+.09*((i+j) % 2)+(.12 if i == 0 else 0)), cap1=True)
        def y(x, z): p, q = next(((p, q) for p, q in zip(rows, rows[1:]) if z <= q[0]), rows[-2:]); t = clamp((z-p[0])/(q[0]-p[0])); a, b, m = [lerp(u, v, t) for u, v in zip(p[1:], q[1:])]; return m-b*math.sqrt(max(0, 1-(x/a)**2))
        F = lambda x, z, o=.012: (x, y(x, z)-o, N+z)
        for s in (-1, 1): # the cheeks end in points, the eyes are long and dark
            g.face([F(s*.013, .148, .014), F(s*.012, -.055, .016), F(s*.03, -.06, .014), F(s*.02, .06, .012)][::s], INK); g.face([F(s*.02, .192, .01), F(s*.036, .17, .01), F(s*.066, .175, .01), F(s*.09, .198, .008), F(s*.062, .212, .01), F(s*.034, .21, .01)], INK); g.beam(F(s*.012, .222, .012), F(s*.098, .214, .008), .009, hi, 4); g.beam(F(s*.026, .15, .012), F(s*.034, -.06, .014), .01, hi, 4); g.beam(F(s*.034, -.06, .014), (s*.1, -.02, N-.045), .009, hi, 4)
        g.face([F(-.013, .235, .014), F(.013, .235, .014), F(.017, .09, .034), F(0, .075, .036), F(-.017, .09, .034)], hi); g.face([F(-.017, .09, .034), F(0, .075, .036), F(.017, .09, .034), F(0, .1, .01)], dim(c, .3))
def phrygian(g, B, c=FELT, band=T1): # the soft cap whose tip falls forward, with flaps over the neck
    N = B.neck; n = 12; f = lambda i, j: dim(c, .03+.1*((i+j) % 2))
    with g.part('Head'):
        g.loft([ring(N+z, a, b, y, n) for z, a, b, y in ((.235, .128, .15, .002), (.285, .128, .149, .004), (.345, .112, .13, .0), (.4, .092, .1, -.02), (.45, .07, .07, -.05))]+[[(x, -.115+(yy+.055)*.5, N+.475+(yy+.055)*.8) for x, yy, _ in ring(0, .052, .055, -.055, n)], [(x, -.165+(yy+.055)*.1, N+.455+(yy+.055)*.95) for x, yy, _ in ring(0, .036, .036, -.055, n)], [(x*.4, -.195, N+.425+(yy+.055)*.4) for x, yy, _ in ring(0, .036, .03, -.055, n)]], f, cap1=True)
        g.loft([ring(N+.222, .13, .152, .002, n), ring(N+.262, .134, .156, .003, n)], band); g.loft([arc(N+.235, .124, .146, .004, 1.35, 9), arc(N+.13, .126, .148, .01, 1.45, 9), arc(N+.02, .125, .145, .03, 1.7, 9), arc(N-.04, .115, .135, .045, 2.1, 9)], f, closed=False)

# ---------- the foot soldiers of the Germans ----------
def spiess(g): # the spearman: iron hat, mail, a coat in the colours of the town and a long shield
    B = Body(k=1.01, wide=1.08, collar=True); bones(g, B); legs(g, B, '#4f4536', dim(HIDE, .25), 'boot'); armed(g, B, links(), PAD, '#5d4028')
    kittel(g, B, MAIL, .5, .98, dim(MAIL, .3)); trunk(g, B, links(), .004)
    coat(g, B, T1, .59, BONE_); belt(g, B, HIDE, BRASS, grow=.036); scabbard(g, B, 1, .52); visage(g, B, RUDDY, BROWN); beard(g, B, BROWN, -.01, 1.6, .006); aventail(g, B); kettle_(g, B); shield_(g, B, kite_, .15)
def schuetze(g): # the crossbowman: quilted coat, hood, iron cap, the great shield on his back
    B = Body(k=1., wide=1.04, collar=True); bones(g, B); legs(g, B, UMBER, dim(HIDE, .15), 'boot'); arms(g, B, PAD, '#5d4028', 'long', HIDE); trunk(g, B, lambda i, j: dim(PAD, .04+.2*(j % 2)), .014); kittel(g, B, PAD, .56, 1., HIDE, 16, .05); belt(g, B, HIDE, PLATE, grow=.026); a, b, y = B.at(B.waist)
    with g.part('Hips'): # bolts in a box of fur, and the hook for the string
        with g.at(-a-.07, .03, B.waist-.27, ry=-.12, rx=.12): g.box(.09, .15, .27, '#4a3423', taper=.8); [g.beam((x, y_, .24), (x*1.1, y_*1.1, .37), .009, '#cbb083', 3) for x in (-.02, .02) for y_ in (-.035, 0, .035)]; [g.box(.02, .03, .05, (T1, BONE_)[i % 2], (x*1.1, y_*1.1, .33)) for i, (x, y_) in enumerate([(x, y_) for x in (-.02, .02) for y_ in (-.035, 0, .035)])]
        with g.mat(metal=.3): g.beam((.05, y-b-.045, B.waist-.02), (.055, y-b-.06, B.waist-.13), .012, PLATE, 4); g.beam((.055, y-b-.06, B.waist-.13), (.055, y-b-.1, B.waist-.1), .01, PLATE, 4)
    scabbard(g, B, 1, .44); visage(g, B, FAIR, BROWN); hair(g, B, BROWN, .07, crown=False); gugel(g, B, T1, tail=False); N = B.neck; pavise(g, B)
    with g.part('Head'), g.mat(metal=.3): g.loft([ring(N+z, a, b, y, 12) for z, a, b, y in ((.268, .144, .167, .01), (.292, .15, .173, .011), (.345, .137, .16, .014), (.4, .108, .128, .02), (.435, .06, .075, .024), (.447, .015, .02, .025))], lambda i, j: dim(PLATE, (.35, .05, 0, .03, .05)[i]+.08*(j % 2)), cap1=True)
def ritter(g): # the order knight: plate from head to foot, the black cross on white, a great helm with two wings
    B = Body(k=1.02, wide=1.16, collar=True); bones(g, B); legs(g, B, MAIL, dim(PLATE, .1), 'shoe'); shells(g, B, 'Thigh', [(B.hip-.12, .08, 0), (B.hip-.125, .097, 0), (B.knee+.1, .083, .004), (B.knee+.06, .075, .006)], PLATE); greaves(g, B); armed(g, B, links(), links(), dim(PLATE, .15))
    shells(g, B, 'Fore', [(B.elb-.045, .05, 0), (B.elb-.05, .075, 0), (B.hand+.13, .058, 0), (B.hand+.125, .046, 0)], PLATE); knobs(g, B, 'Fore', B.elb, .066, PLATE, -.012, (1, 1.1, 1)); spaulders(g, B); w = '#d8d0bf'
    trunk(g, B, plain(w), .024); kittel(g, B, w, .53, 1.03, dim(w, .3), 14, .06); patch(g, B, cross_(.105, .13, .2, .021, .042), B.sho-.17, SOOT, .04); belt(g, B, dim(HIDE, .3), BRASS, grow=.04); belt(g, B, HIDE, None, B.waist-.075, .035, .055)
    with g.part('Head'): g.loft([ring(B.neck-.06, .11, .115, .008, 8), ring(B.neck+.02, .1, .115, 0, 8)], MAIL)
    aventail_low(g, B); topf(g, B); wings(g, B); cloak(g, B, T1, .24, BONE_, n=11, wide=1.06)
def aventail_low(g, B, c=MAIL): # only the collar of mail below a closed helmet
    n = 12; R = [ring(B.sho-.05, B.ax+.03, .168*B.w, .004, n), ring(B.sho+.03, B.ax-.01, .148*B.w, .01, n), ring(B.sho+.085, .15, .13, .012, n), ring(B.neck+.03, .1, .105, .008, n)]
    cloth(g, R, links(c), ['Chest']*4)

# ---------- the foot soldiers of the Greeks ----------
def linothorax(g, B, c='#cfc3a6', trim=COPPER, scales=COPPER): # armour of glued linen with a belt of scales and flaps over the shoulders
    o = .02; Z = [(z, a+o, b+o, y, k) for z, a, b, y, k in B.trunk[2:7]]; cloth(g, [ring(*r[:4], 10) for r in Z], plain(c, .08), [r[4] for r in Z]); a, b, y = B.at(B.waist+.02)
    with g.mat(metal=.3): cloth(g, [ring(B.waist-.05, a+.034, b+.034, y, 14), ring(B.waist+.005, a+.036, b+.036, y, 14), ring(B.waist+.06, a+.04, b+.038, y, 14)], lambda i, j: dim(scales, .02+.22*((i+j) % 2)), ['Hips', 'Hips', 'Hips'])
    P = lambda t, z, q=.036: (lambda a, b, y: ((a+q)*math.sin(t), y-(b+q)*math.cos(t), z))(*B.at(z))
    with g.part('Chest'):
        for s in (-1, 1): # the flaps are tied on the chest
            R = [[P(s*u, B.trunk[4][0]+.0), P(s*v, B.trunk[4][0]+.0)] for u, v in ((.32, .75),)]+[[P(s*.42, B.sho-.05), P(s*.95, B.sho-.07)], [(s*.095, -.05, B.sho+.092), (s*.185, -.045, B.sho+.052)], [(s*.095, .07, B.sho+.092), (s*.185, .07, B.sho+.052)], [P(s*(PI-.42), B.sho-.05), P(s*(PI-.95), B.sho-.07)], [P(s*(PI-.3), B.sho-.16), P(s*(PI-.8), B.sho-.16)]]; g.loft(R, lambda i, j: dim(c, .06+.05*(i % 2)), closed=False); [g.beam(p[e], q[e], .008, T1, 4) for p, q in zip(R, R[1:]) for e in (0, 1)]; g.beam(R[0][0], R[0][1], .008, T1, 4)
            with g.mat(metal=.3): g.ico(.018, trim, tuple((u+v)/2 for u, v in zip(*R[0])), sub=0)
            g.beam(tuple((u+v)/2 for u, v in zip(*R[0])), (s*.02, y-b-.055, B.waist+.13), .006, T2, 3)
def hoplites(g): # the spearman: Corinthian helmet, armour of linen, bronze on the shins, the round shield
    B = Body(k=1.02, wide=1.08); bones(g, B); legs(g, B, OLIVE, HIDE, 'sandal', skin_c=OLIVE); greaves(g, B, COPPER); arms(g, B, T1, OLIVE, 'short', BONE_); shells(g, B, 'Fore', [(B.elb-.1, .05, 0), (B.elb-.105, .066, 0), (B.hand+.1, .05, 0), (B.hand+.095, .04, 0)], COPPER, 7)
    kittel(g, B, T1, .56, 1., BONE_, 16, .07); trunk(g, B, plain(T1), .004); ptery(g, B, '#cfc3a6', B.hip-.16, COPPER, B.waist-.04, 14, .036); linothorax(g, B); visage(g, B, OLIVE, BLACK); beard(g, B, BLACK, .04, 1.5, .006, False); corinthian(g, B); horsehair(g, B); cloak(g, B, T1, .52, BONE_, None, 9); shield_(g, B, hoplon_)
def toxotes(g): # the archer: a short tunic, a jacket of leather, the soft cap with its tip in front
    B = Body(k=1., wide=.98); bones(g, B); legs(g, B, OLIVE, '#7a5232', 'boot', skin_c=OLIVE); arms(g, B, T1, OLIVE, 'short', BONE_); c = '#75502f'
    kittel(g, B, T1, .55, 1.02, BONE_, 16, .075); trunk(g, B, plain(T1), .004); Z = [(z, a+.018, b+.018, y, k) for z, a, b, y, k in B.trunk[2:7]]; cloth(g, [ring(*r[:4], 10) for r in Z], lambda i, j: dim(c, .04+.14*(j % 2)), [r[4] for r in Z]); ptery(g, B, c, B.hip-.05, None, B.waist-.02, 12, .026, .82); belt(g, B, dim(HIDE, .3), COPPER, grow=.032)
    shells(g, B, 'Fore', [(B.elb-.07, .05, 0), (B.elb-.075, .066, 0), (B.hand+.09, .05, 0), (B.hand+.085, .04, 0)], '#7a5232', 7, 0); visage(g, B, OLIVE, BLACK); hair(g, B, BLACK, .05, crown=False); beard(g, B, BLACK, -.03, 1.5, .004); quiver_(g, B, '#7a5232', COPPER); phrygian(g, B, '#c0ae88', T1)

# ---------- the servants of the faith ----------
def panel(g, B, c, low, half=.62, back=False, trim=None, out=.026): # a strip of cloth in front of a gown or behind it, from the chest to the shins. It has the folds of the gown.
    rows, n, _ = B.skirt; I = (lambda j: n//2-1-j) if back else (lambda j: j); w = -1 if back else 1; e = half/(2*PI/n)-.5; k = int(e); R = []
    for z in [B.waist]+[r[0] for r in rows if low+.06 < r[0] < B.waist]+[low+.035, low]: r = over(B, z, out); side = [tuple(lerp(u, v, e-k) for u, v in zip(r[I(k)], r[I(k+1)]))]+[r[I(j)] for j in range(k, -1, -1)]; R.append([(-x, y, z_) for x, y, z_ in side]+side[::-1])
    cloth(g, R, lambda i, j: trim if trim and i == len(R)-2 else dim(c, .02+.12*(j % 2)), [[drape(g, B, p) for p in r] for r in R], False); U_ = []
    for z in (B.waist, B.waist+.1, B.trunk[4][0], B.sho-.03, B.sho+.03): a, b, y = B.at(z); U_.append([(x, y+(p-y)*w, z_) for x, p, z_ in bib(z, a+out, b+out, y, half*.78, 5)])
    cloth(g, U_, lambda i, j: dim(c, .02+.08*(j % 2)), ['Hips']+['Chest']*4, False)
def cowl(g, B, c): # a hood that lies on the shoulders, its tip hangs down the back
    z = B.sho; n = 12; f = lambda i, j: dim(c, .05+.13*((i+j) % 2))
    with g.part('Chest'): g.loft([ring(z+.075, .088, .08, .01, n), ring(z+.135, .125, .12, .018, n), ring(z+.125, .16, .165, .03, n), ring(z+.06, .185, .185, .034, n), ring(z+.02, .17, .16, .02, n)], f); g.loft([[(x*w, y0+d*(1-(x/.13)**2), z+h) for x in (-.13, -.075, 0, .075, .13)] for w, y0, d, h in ((1, .1, .08, .13), (1.12, .13, .11, .06), (1., .145, .1, -.04), (.62, .15, .06, -.14), (.12, .15, .0, -.24))], f, closed=False)
def tonsure(g, B, c): # a ring of hair around a shaven crown
    N = B.neck; rows = [(.1, 1.85, .012), (.16, 1.42, .016), (.215, 1.14, .02), (.256, .9, .022), (.262, .0, .02), (.305, .0, .024), (.326, .0, .006)]
    with g.part('Head'): g.loft([arc(N+z, *skull(z, gr), gap, 13) for z, gap, gr in rows], lambda i, j: dim(c, .04+.12*((i+j) % 2)), closed=False)
def monk(g): # the monk: habit of brown wool, scapular in the colours of the town, a rope for a belt, his book at his side
    B = Body(k=1., wide=1.06, belly=.35, collar=True); bones(g, B); c = '#5a4030'; legs(g, B, '#3d2c20', HIDE, 'sandal', skin_c=RUDDY); arms(g, B, c, RUDDY, 'wide', dim(c, .3), '#3a2a1f'); trunk(g, B, plain(c), .006); gown(g, B, c, .085, 1.02, dim(c, .3), 14, .06, .3); belt(g, B, '#b9a67c', None, h=.034, grow=.016); a, b, y = B.at(B.waist)
    panel(g, B, T1, .2, .6, False, BONE_); panel(g, B, T1, .2, .6, True, BONE_); mantle(g, B, c, False, .1); cowl(g, B, c); visage(g, B, RUDDY, '#5d4a38'); tonsure(g, B, '#5d4a38'); o = y-b-.06
    with g.part('Hips'):
        P = [(-a*.86, y-b*.72, B.waist), (-a*.9, y-b*.98, B.waist-.16), (-a*.93, y-b*1.1, B.waist-.36)]; [g.beam(p, q, .011, '#b9a67c', 4) for p, q in zip(P, P[1:])]; [g.ico(.021, '#b9a67c', tuple(lerp(u, v, t) for u, v in zip(P[1], P[2])), sub=0) for t in (.2, .6, 1)]
        with g.at(a+.065, -.035, B.waist-.26, rz=-.75, ry=.0): g.box(.055, .15, .2, '#4a2a20'); g.box(.045, .14, .19, '#cdbf9f', (0, -.012, .005)); g.beam((0, 0, .2), (-.03, 0, .27), .012, HIDE, 4); [g.box(.062, .02, .02, BRASS, (0, yy, zz)) for yy in (-.07, .06) for zz in (.02, .16)]
    patch(g, B, cross_(.05, .07, .1, .012, .017), B.sho-.21, BRASS, .038)
    with g.part('Chest'): [g.beam((0, y-b-.045, B.sho-.145), (s*.085, -.105*B.w, B.sho+.045), .006, '#3a2a1f', 3) for s in (-1, 1)]
def wreath(g, B, c='#a8894a', ribbon=T1): # laurel, tied at the back of the head
    N = B.neck; n = 9
    with g.part('Head'):
        for s in (-1, 1):
            for i in range(n):
                t = .16+i*.31; a, b, y = skull(.296, .02); p = Vector((s*a*math.sin(t), y-b*math.cos(t), N+.296-.012*i*.4)); u = Vector((s*math.cos(t), math.sin(t), 0)); o = Vector((s*math.sin(t), -math.cos(t), 0)); [g.face([tuple(p-u*.004), tuple(p-u*.03+o*.014+Vector((0, 0, w*.026))), tuple(p-u*.078+o*.02+Vector((0, 0, w*.034))), tuple(p-u*.045+o*.022+Vector((0, 0, w*.004)))][::int(w)], dim(c, .12*((i+(w > 0)) % 2))) for w in (-1, 1)]
        g.loft([ring(N+.286, *skull(.286, .016), 12), ring(N+.3, *skull(.3, .016), 12)], dim(c, .35)); a, b, y = skull(.25, .02); g.ico(.026, ribbon, (0, y+b, N+.25), (1.3, .7, .8), sub=0); [g.loft([[(s*.012, y+b, N+.25), (s*.034, y+b+.004, N+.245)], [(s*.03, y+b+.035, N+.13), (s*.058, y+b+.035, N+.14)], [(s*.028, y+b+.045, N-.02), (s*.062, y+b+.04, N-.0)]], dim(ribbon, .1*(s > 0)), closed=False) for s in (-1, 1)]
def hiereus(g): # the priest: a white robe to the feet, the great cloak with its border of gold, laurel on white hair
    B = Body(k=1.01, wide=1.); bones(g, B); w = '#d9d1bf'; legs(g, B, OLIVE, HIDE, 'sandal'); arms(g, B, w, OLIVE, 'short', OCHRE); trunk(g, B, plain(w, .09), .004); gown(g, B, w, .08, 1., OCHRE, 16, .065, .27); himation(g, B, T1, '#a8894a', .33, True); visage(g, B, OLIVE, SNOW); hair(g, B, SNOW, .06); mane(g, B, SNOW, .16); beard(g, B, SNOW, .15, 1.75, .016); wreath(g, B)
    with g.part('ForeR'): x = -B.ax; g.loft([ell(x, 0, B.elb-.17, .056, .058, 7, .2), ell(x, 0, B.elb-.2, .055, .057, 7, .2)], '#a8894a')

# ---------- horses ----------
def vine(g, P, R, c, n=7, on=None, ref=(0, 1, 0), cap0=True, cap1=True, flat=1.): # a skin along a line of points
    P = [Vector(p) for p in P]; rings = []
    for i, p in enumerate(P): t = (P[min(i+1, len(P)-1)]-P[max(i-1, 0)]).normalized(); u = t.cross(Vector(ref)).normalized(); w = u.cross(t); rings.append([tuple(p+u*R[i]*math.cos(2*PI*k/n)+w*R[i]*flat*math.sin(2*PI*k/n)) for k in range(n)])
    skin(g, rings, c, on, cap0, cap1) if on else g.loft(rings, c, cap0=cap0, cap1=cap1); return rings
BARREL = [(-.81, 1.27, .09, .1), (-.75, 1.255, .17, .2), (-.62, 1.24, .245, .3), (-.42, 1.245, .28, .36), (-.2, 1.24, .285, .365), (.1, 1.225, .295, .345), (.4, 1.245, .285, .325), (.64, 1.275, .27, .315), (.82, 1.26, .2, .245), (.92, 1.25, .08, .12)] # y, z, half width, half height
def flank(y, t, out=0.): # a point on the body of the horse, t: angle, a quarter turn is the top
    p, q = next(((p, q) for p, q in zip(BARREL, BARREL[1:]) if y <= q[0]), BARREL[-2:]); k = clamp((y-p[0])/(q[0]-p[0])); _, z, a, b = [lerp(u, v, k) for u, v in zip(p, q)]; return ((a+out)*math.cos(t), y, z+(b+out)*math.sin(t))
CREST = [((-.18, 1.61), (-.76, 1.2), .2), ((-.37, 1.86), (-.88, 1.5), .135), ((-.56, 2.06), (-.94, 1.74), .105), ((-.77, 2.19), (-.99, 1.93), .09), ((-.93, 2.23), (-1.06, 2.06), .07)] # the neck: crest, throat, half width
def neck_(i, t, out=0.): (y0, z0), (y1, z1), a = CREST[i]; m = Vector((0, (y0+y1)/2, (z0+z1)/2)); f = Vector((0, y0-y1, z0-z1))/2; k = 1+out/f.length; return tuple(m+Vector(((a+out)*math.cos(t), 0, 0))+f*k*math.sin(t))
FACE_ = [(0, .075, .09), (.12, .1, .155), (.26, .095, .135), (.42, .068, .093), (.56, .07, .085), (.63, .052, .055)] # how far along the head, half width, half height
def breast(x, z, out=0.): # a point on the chest of the horse, seen from the front
    lo, hi = -.8, -.3
    for _ in range(18): y = (lo+hi)/2; a, _, b = flank(y, 0)[0], 0, flank(y, PI/2)[2]; c = flank(y, 0)[2]; inside = (x/a)**2+((z-c)/(b-c))**2 < 1; lo, hi = (lo, y) if inside else (y, hi)
    return (x*(1+out), lo-out, z)
def snout(s, t, out=0.): p, q = next(((p, q) for p, q in zip(FACE_, FACE_[1:]) if s <= q[0]), FACE_[-2:]); k = clamp((s-p[0])/(q[0]-p[0])); a, b = lerp(p[1], q[1], k)+out, lerp(p[2], q[2], k)+out; return (a*math.cos(t), -.93-.683*s-.731*b*math.sin(t), 2.16-.731*s+.683*b*math.sin(t))
def steed(g, c, mane, points=None, style='long', bridle=HIDE, hidden=False):
    """The horse of a rider. points: the colour of its lower legs. hidden: a cloth lies over its neck. In the game its legs are bent, so it stands with straight ones."""
    points = points or c; f = lambda i, j: dim(c, .02+.1*((i+j) % 2)); n = 10; A = [2*PI*i/n for i in range(n)]
    with g.part('Body', (0, .02, 1.25)): g.loft([[flank(y, t) for t in A] for y, *_ in BARREL], lambda i, j: dim(c, .03+.09*((i+j) % 2)+(.16 if 5 <= j <= 9 else 0)), cap0=True, cap1=True)
    for k, y, z in (('Neck', -.5, 1.48), ('Muzzle', -.96, 2.13), ('Tail', .84, 1.44)):
        with g.part(k, (0, y, z)): pass
    A = [2*PI*i/8 for i in range(8)]; skin(g, [[neck_(i, t) for t in A] for i in range(5)], f, ['Body']+['Neck']*4, cap1=True)
    with g.part('Muzzle'):
        g.loft([[snout(s, t) for t in A] for s, *_ in FACE_], lambda i, j: dim(c, (.04 if i < 3 else .3)+.08*((i+j) % 2)), cap0=True, cap1=True)
        for s in (-1, 1): g.beam((s*.05, -.925, 2.23), (s*.062, -.95, 2.375), .034, c, 4, .006); e = Vector(snout(.2, .55, .004)); e.x *= s; g.ico(.026, INK, e[:], (.6, 1, 1), .02, 0); g.beam((e+Vector((0, .03, .034)))[:], (e+Vector((-s*.004, -.05, .012)))[:], .014, dim(c, .18), 4); q = Vector(snout(.575, .5, .002)); q.x *= s; g.ico(.017, INK, q[:], (.6, 1, 1.2), .02, 0)
        if bridle: # noseband, cheeks and brow
            [g.loft([[snout(s0, t, .008) for t in A], [snout(s0+.03, t, .008) for t in A]], bridle) for s0 in (.36,)]
            for s in (-1, 1): P = [snout(.375, .1, .014), snout(.2, .16, .014), snout(.04, .5, .014)]; [g.beam((s*a[0], *a[1:]), (s*b[0], *b[1:]), .011, bridle, 4) for a, b in zip(P, P[1:])]; b_ = snout(.5, -.35, .01); g.beam((s*P[0][0], *P[0][1:]), (s*b_[0], *b_[1:]), .01, bridle, 4); g.ico(.018, BRASS, (s*b_[0], *b_[1:]), sub=0)
            g.beam(snout(.09, .75, .012), snout(.09, PI-.75, .012), .011, bridle, 4)
        if style == 'long': [g.face([(x-.028, -.93, 2.27), (x+.028, -.93, 2.27), (x*1.3+.004, -1.115-.02*abs(x)*9, 2.12)], dim(mane, .1*(x > 0))) for x in (-.025, .025)] # the forelock
    if bridle:
        for s in (-1, 1): b_ = snout(.5, -.35, .012); P = [((s*b_[0], *b_[1:]), 'Muzzle'), ((s*.135, -.82, 1.66), 'Neck'), ((s*.045, -.32, 1.84), 'Body')]; [g.face([p, (p[0], p[1], p[2]-.024), (q[0], q[1], q[2]-.024), q], dim(bridle, .15), on=[a, a, b, b]) for (p, a), (q, b) in zip(P, P[1:])]
    if not hidden: # the mane falls to one side, or stands short and stiff
        K = []; m = 9
        for i in range(m): u = i/(m-1)*4; k = min(3, int(u)); a, b = Vector(neck_(k, PI/2)), Vector(neck_(k+1, PI/2)); K.append((a.lerp(b, u-k), Vector((0, a.y-b.y, a.z-b.z)).normalized(), lerp(CREST[k][2], CREST[k+1][2], u-k)))
        with g.part('Neck'):
            for i in range(m-1):
                (p, d, w), (q, _, v) = K[i], K[i+1]; up = Vector((0, -d.z, d.y)); up = up if up.z > 0 else -up
                if style == 'long': o = p.lerp(q, .5); low = .24+.07*math.sin(i*2.1); a, b = p+up*.03, q+up*.03; e = Vector((w*.86+.02, o.y+.05, o.z-low*.55)); t = Vector((w*1.02+.02, o.y+.1, o.z-low)); [g.face([tuple(x) for x in P], dim(mane, .05+.15*(i % 2))) for P in ([a, b, Vector((v*.75+.02, q.y+.02, q.z-.09)), e, Vector((w*.75+.02, p.y+.02, p.z-.09))], [Vector((v*.75+.02, q.y+.02, q.z-.09)), t, Vector((w*.75+.02, p.y+.02, p.z-.09))])]; g.face([tuple(a), tuple(b), (-.03, q.y+.01, q.z-.01), (-.03, p.y+.01, p.z-.01)], dim(mane, .2))
                else: [g.face([(s*.026, *p.yz), (s*.026, *q.yz), (s*.008, *(q+up*.085).yz), (s*.008, *(p+up*.085).yz)], dim(mane, .04+.16*(i % 2))) for s in (-1, 1)]; g.face([(-.008, *(p+up*.085).yz), (.008, *(p+up*.085).yz), (.008, *(q+up*.085).yz), (-.008, *(q+up*.085).yz)], mane)
    with g.part('Tail'): vine(g, [(0, .84, 1.46), (0, .95, 1.44), (0, 1.03, 1.26), (0, 1.045, .96), (0, 1.02, .7), (0, .99, .52)], [.045, .062, .085, .1, .072, .012], lambda i, j: dim(mane, .05+.15*((i+j) % 2)), 6, ref=(1, 0, 0))
    for k, s in (('FL', 1), ('FR', -1), ('BL', 1), ('BR', -1)):
        front = k[0] == 'F'; x, y = s*(.16 if front else .165), -.46 if front else .6; [g.part(k+e, (x, y, z)).__enter__() for e, z in (('', 1.), ('2', .54 if front else .62), ('3', .08))]; g.bone = 0
        rows = [(1.22, .075, .17, 0, 0), (1.04, .085, .135, 0, 1), (.84, .068, .092, 0, 1), (.64, .048, .06, 0, 1), (.55, .056, .064, -.006, 2), (.47, .04, .046, 0, 2), (.26, .034, .04, .004, 2), (.17, .044, .052, .006, 2), (.115, .036, .042, -.012, 2), (.08, .046, .056, -.024, 2)] if front else [(1.34, .1, .2, 0, 0), (1.1, .115, .215, 0, 1), (.92, .088, .15, -.01, 1), (.76, .06, .088, .045, 1), (.64, .05, .07, .085, 2), (.55, .042, .054, .08, 2), (.32, .036, .042, .05, 2), (.18, .045, .054, .035, 2), (.12, .037, .043, .01, 2), (.08, .046, .056, -.004, 2)]
        skin(g, [ell(x, y+dy, z, a, b, 6, PI/6) for z, a, b, dy, _ in rows], lambda i, j: dim(points if i >= 4 else cmix(c, points, .6) if i == 3 else c, .03+.1*((i+j) % 2)), [('Body', k, k+'2')[o] for *_, o in rows]); dy = rows[-1][3]
        with g.part(k+'2'): g.loft([ell(x, y+dy-.002, .088, .05, .06, 6, PI/6), ell(x, y+dy-.02, 0, .062, .082, 6, PI/6)], '#2a231d', cap0=True, cap1=True)
def blanket(g, c, y0, y1, low=.05, rim=None, out=.022, rows=None, n=7): # a cloth on the back of the horse. low: how far it hangs down on both sides, as an angle
    Y = rows or [y0, lerp(y0, y1, .33), lerp(y0, y1, .67), y1]; T = [lerp(low, PI-low, i/(n-1)) for i in range(n)]
    with g.part('Body'): g.loft([[flank(y, t, out) for t in T] for y in Y], lambda i, j: dim(c, .02+.09*((i+j) % 2)), closed=False); rim and [g.beam(flank(a[0], a[1], out), flank(b[0], b[1], out), .016, rim, 4) for a, b in [((y, low), (z, low)) for y, z in zip(Y, Y[1:])]+[((y, PI-low), (z, PI-low)) for y, z in zip(Y, Y[1:])]+[((y, t), (y, u)) for y in (y0, y1) for t, u in zip(T, T[1:])]]
def girth(g, y, c=HIDE, w=.05, out=.012):
    with g.part('Body'): A = [2*PI*i/10 for i in range(10)]; g.loft([[flank(y-w/2, t, out) for t in A], [flank(y+w/2, t, out) for t in A]], c)
def saddle(g, c=HIDE, trim=BRASS): # the war saddle: high in front and behind, so the shock of the lance does not throw the rider
    with g.part('Body'):
        blanket(g, dim(c, .15), -.3, .34, .62, None, .035); T = [.75, 1.1, PI/2, PI-1.1, PI-.75]
        for y, lean, high in ((-.27, -.07, .17), (.3, .09, .23)): lo = [flank(y, t, .03) for t in T]; hi = [(p[0]*.95, p[1]+lean, p[2]+high*(1-.35*abs(math.cos(t))**2)) for p, t in zip(lo, T)]; g.loft([lo, hi, [(p[0]*.95, p[1]+.035, p[2]) for p in hi], [(p[0], p[1]+.05, p[2]) for p in lo]], lambda i, j: (dim(c, .05), dim(c, .4), dim(c, .25))[i], closed=False)
def caparison(g, c=T1, hem=BONE_):
    """The great cloth of a knight's horse, in two halves. Its lower corners hang on bones of their own, the legs push them along."""
    for k, x, y in (('ClothFL', .34, -.5), ('ClothFR', -.34, -.5), ('ClothBL', .34, .55), ('ClothBR', -.34, .55)):
        with g.part(k, (x, y, 1.14)): pass
    n = 15; f = lambda i, j: hem if i == 4 else dim(c, .02+.14*(j % 2)); on = lambda F, row, w: ['Body' if row < 3 or abs(p[0]) < .03 else 'Cloth'+F+('L' if p[0] > 0 else 'R') for p in w]
    def half(F, top, rows, y0, w): # w: -1 in front, 1 behind
        P = lambda v: math.copysign(abs(v)**.72, v) if abs(v) > 1e-6 else 0; R = [top]+[[(W*(1+q*(j % 2))*P(math.cos(PI*j/(n-1))), y0+w*D*(1+q*(j % 2))*P(math.sin(PI*j/(n-1))), z+(d if j % 2 else 0)) for j in range(n)] for z, W, D, q, d in rows]; cloth(g, R, f, [on(F, i, r) for i, r in enumerate(R)], False)
    half('F', [tuple(Vector(neck_(0, t, .03)).lerp(Vector(neck_(1, t, .04)), .75*max(0, -math.sin(t)))) for t in [PI/2-2*PI*j/(n-1) for j in range(n)]], [(1.36, .305, .7, 0, 0), (1.14, .33, .745, .02, 0), (.84, .355, .78, .06, 0), (.62, .375, .81, .09, 0), (.55, .38, .815, .09, .05)], -.12, -1)
    half('B', [(.15*math.cos(PI*j/(n-1)), .3+.42*math.sin(PI*j/(n-1)), 1.612-.03*abs(math.cos(PI*j/(n-1)))) for j in range(n)], [(1.4, .3, .65, 0, 0), (1.14, .325, .69, .02, 0), (.84, .35, .72, .06, 0), (.62, .37, .75, .09, 0), (.55, .375, .755, .09, .05)], .26, 1)
    A = [2*PI*i/10 for i in range(10)]; skin(g, [[neck_(i, t, .02+.012*(j % 2)) for j, t in enumerate(A)] for i in range(4)], lambda i, j: dim(c, .02+.14*(j % 2)), ['Body', 'Neck', 'Neck', 'Neck'])
    with g.part('Neck'): g.loft([[neck_(3, t, .034) for t in A], [tuple(Vector(neck_(3, t, .034)).lerp(Vector(neck_(4, t, .034)), .3)) for t in A]], hem)
def chamfron(g, c=PLATE, plume=None): # armour for the head of the horse
    with g.part('Muzzle'):
        with g.mat(metal=.3): T = [.45, 1.05, PI/2, PI-1.05, PI-.45]; g.loft([[snout(s, PI/2+(t-PI/2)*w, .014) for t in T] for s, w in ((-.0, .8), (.12, 1.), (.24, .85), (.4, .8), (.52, .5))], lambda i, j: dim(c, .02+.12*((i+j) % 2)), closed=False); g.ico(.035, dim(c, -.1), snout(.17, PI/2, .02), (1, 1, 1), .02, 0)
        if plume: p = Vector(snout(.02, PI/2, .02)); [g.face([tuple(p+Vector((s*.012, 0, 0))), tuple(p+Vector((s*.02+.0, .05, .12))), tuple(p+Vector((s*.05, .15, .17))), tuple(p+Vector((s*.02, .09, .03)))], dim(plume, .12*(s > 0))) for s in (-1, 1)]

# ---------- riders ----------
RISE = .8 # so much higher than on foot sits a rider
def astride(g, B, hose, boot, high=.42, greave=None, stirrup=True): # the legs of a rider lie along the sides of the horse
    with g.part('Seat', (0, 0, B.hip)):
        for s in (-1, 1):
            K = [(s*.07, .02, .9), (s*.21, -.12, .8), (s*.342, -.28, .635), (s*.362, -.262, .5), (s*.366, -.19, .2)]; q = B.w; vine(g, K, [.1*q, .1*q, .078*q, .075*q, .046*q], hose, 7)
            at = lambda z: tuple(lerp(u, v, clamp((.635-z)/.435)) for u, v in zip((s*.35, -.285, .635), (s*.366, -.19, .2))); bow_ = lambda z: Vector(at(z))+Vector((0, -.012*math.sin(PI*clamp((.635-z)/.435)), 0))
            vine(g, [bow_(z) for z in (.19, .3, high, high+.02, high-.04)], [.056*q, .064*q, .083*q, .092*q, .094*q], lambda i, j: dim(boot, -.12) if i > 1 else boot, 7, cap0=False, cap1=False)
            if greave:
                with g.mat(metal=.3): vine(g, [bow_(z)+Vector((s*.004, -.006, 0)) for z in (.2, .34, .5, .6, .605)], [.06*q, .078*q, .087*q, .08*q, .06*q], greave, 8, cap0=False, cap1=False); g.ico(.078*q, dim(greave, -.08), (s*.35, -.3, .645), (1, .95, 1.05), .02, 1)
            x = s*.368; g.loft([ell(x, -.245, .095, .05, .13, 8), ell(x, -.25, .125, .055, .137, 8), ell(x, -.235, .165, .048, .112, 8), ell(x, -.19, .215, .047, .06, 8), ell(x, -.188, .24, .044, .048, 8)], dim(greave, .1) if greave else boot, cap0=True, cap1=True)
            if stirrup: g.box(.11, .05, .018, IRON, (x, -.27, .072)); [g.beam((x+w*.055, -.27, .085), (x+w*.03, -.245, .22), .009, IRON, 4) for w in (-1, 1)]; g.beam((x+s*.01, -.245, .22), (s*.33, -.08, .74), .012, dim(HIDE, .3), 4)
def lap(g, B, c, trim=None, low=.55, n=14, folds=.05): # the skirt of somebody in the saddle: it lies on the thighs
    a, b, y = B.at(B.waist); w = lambda j: 1+folds*(1 if min(j, n-1-j) % 2 else -1); T = [2*PI*(j+.5)/n for j in range(n)]; R = [[((a+.01)*math.sin(t), y-(b+.01)*math.cos(t), B.waist+.01) for t in T], [(.2*B.w*math.sin(t), -.17*B.w*math.cos(t), B.hip+.02) for t in T]]
    for A, D, top, end in ((.33, .27, .865, .73), (.415, .33, .84, low+.045), (.42, .335, .835, low)): R.append([(A*w(j)*math.sin(t), -.0-D*w(j)*math.cos(t), top-(top-end)*abs(math.sin(t))**1.4) for j, t in enumerate(T)])
    cloth(g, R, lambda i, j: trim if trim and i == 3 else dim(c, .03+.13*(j % 2)), ['Hips', 'Hips', 'Seat', 'Seat', 'Seat'])
def hundsgugel(g, B, c=PLATE): # the helmet with the pointed visor
    N = B.neck; n = 12
    with g.part('Head'), g.mat(metal=.3):
        g.loft([ring(N+z, a, b, y, n) for z, a, b, y in ((-.03, .116, .13, .006), (.08, .124, .145, .004), (.2, .13, .153, .004), (.29, .121, .144, .01), (.365, .09, .108, .024), (.42, .045, .055, .044), (.455, .008, .01, .058))], lambda i, j: dim(c, .04+.1*((i+j) % 2)), cap1=True)
        E = [(-.115, -.07, .2), (-.075, -.125, .245), (0, -.15, .26), (.075, -.125, .245), (.115, -.07, .2), (.115, -.07, .09), (.08, -.115, .02), (0, -.14, -.01), (-.08, -.115, .02), (-.115, -.07, .09)]; M = [(x*.62, y*.5-.125, .105+(z-.105)*.62) for x, y, z in E]; T = [(x*.12, y*.12-.285, .095+(z-.105)*.12) for x, y, z in E]; up = lambda P: [(x, y, N+z) for x, y, z in P]; g.loft([up(E), up(M), up(T)], lambda i, j: dim(c, -.04+.12*((i+j) % 2)), closed=True, cap1=True)
        for s in (-1, 1): g.beam((s*.02, -.158, N+.232), (s*.088, -.118, N+.212), .012, INK, 4); g.ico(.026, dim(c, .2), (s*.122, -.03, N+.2), (.5, 1, 1), .02, 0); [g.ico(.008, INK, (s*x, y, N+z), sub=0) for x, y, z in ((.03, -.215, .09), (.045, -.19, .065), (.05, -.19, .11))]
def camail(g, B, c=MAIL, low=.08): # a collar of mail below a helmet
    n = 12; R = [ring(B.sho-low, B.ax+.096, .18*B.w, .004, n), ring(B.sho-.03, B.ax+.088, .168*B.w, .006, n), ring(B.sho+.035, B.ax+.045, .15*B.w, .01, n), ring(B.sho+.085, .15, .13, .012, n), ring(B.neck+.03, .1, .105, .008, n)]
    cloth(g, R, links(c), [['Chest' if i > 1 or abs(p[0]) < B.ax*.95 else 'ArmL' if p[0] > 0 else 'ArmR' for p in r] for i, r in enumerate(R)])
def eagle_(g, field=BONE_, bird=SOOT, rim=T1): # the shield of a knight
    P = [(-.25, .27), (-.12, .3), (.12, .3), (.25, .27), (.255, .04), (.2, -.17), (.1, -.33), (0, -.43), (-.1, -.33), (-.2, -.17), (-.255, .04)]; bow = lambda a, b: .75*a*a+.05*b*b; board(g, P, field, bow, rim, edge=1.09)
    sign(g, [(-.035, .1), (-.03, .19), (-.065, .185), (-.025, .235), (.02, .235), (.035, .19), (.035, .1), (.05, -.08), (.03, -.13), (.075, -.24), (.025, -.22), (0, -.29), (-.025, -.22), (-.075, -.24), (-.03, -.13), (-.05, -.08)], bird, bow)
    for s in (-1, 1): [sign(g, [(s*x, z) for x, z in W][::s], bird, bow) for W in ([(.035, .11), (.12, .16), (.2, .22), (.205, .12), (.13, .06), (.045, .03)], [(.045, .03), (.13, .06), (.2, .09), (.195, .0), (.12, -.03), (.05, -.03)], [(.05, -.03), (.12, -.03), (.18, -.03), (.165, -.11), (.1, -.1), (.05, -.08)])]; g.beam((s*.04, bow(.04, .1)-.012, -.1), (s*.12, bow(.12, .1)-.012, -.17), .011, BRASS, 4)
def knecht(g): # the knight: pointed visor, mail, coat and great horse cloth in the colours of the town, a black eagle on white
    steed(g, '#4a3022', '#1f1815', '#241b17', hidden=True); caparison(g); saddle(g, dim(HIDE, .1)); chamfron(g)
    with g.at(0, 0, RISE):
        B = Body(k=1., wide=1.1, collar=True); bones_up(g, B); astride(g, B, MAIL, dim(PLATE, .2), .3, PLATE); armed(g, B, links(), links(), dim(PLATE, .15)); shells(g, B, 'Fore', [(B.elb-.045, .05, 0), (B.elb-.05, .075, 0), (B.hand+.13, .058, 0), (B.hand+.125, .046, 0)], PLATE); knobs(g, B, 'Fore', B.elb, .066, PLATE, -.012, (1, 1.1, 1))
        trunk(g, B, plain(T1), .02); lap(g, B, T1, BONE_, .56); belt(g, B, dim(HIDE, .3), BRASS, grow=.034); patch(g, B, [(-.02, .1), (.02, .1), (.02, .03), (.085, .03), (.085, -.01), (.02, -.01), (.02, -.15), (-.02, -.15), (-.02, -.01), (-.085, -.01), (-.085, .03), (-.02, .03)], B.sho-.2, BONE_, .034); camail(g, B); hundsgugel(g, B); shield_(g, B, eagle_, .13); scabbard_up(g, B)
def bones_up(g, B): # a rider has no bones in the legs
    for s, k in ((1, 'L'), (-1, 'R')):
        for n, z in (('Arm', B.sho), ('Fore', B.elb), ('Hand', B.hand)):
            with g.part(n+k, (s*B.ax, 0, z)): pass
    for n, z in (('Hips', B.hip), ('Chest', B.waist+.03), ('Head', B.neck)):
        with g.part(n, (0, 0, z)): pass
def scabbard_up(g, B, hilt=PLATE): # along the side of the saddle
    p = Vector((B.at(B.waist)[0]+.1, .02, B.waist-.1)); d = Vector((.22, .8, -.42)).normalized(); e = Vector((0, .46, .88)).normalized()
    with g.part('Hips'): g.beam(p, p+d*.62, .03, dim(HIDE, .35), 4, .016); g.beam(p-d*.02, p-d*.16, .015, dim(HIDE, .1), 5); g.mat(metal=.3).__enter__(); g.beam(p-e*.08, p+e*.08, .014, hilt, 4); g.ico(.024, hilt, p-d*.175, sub=0); g.att = (0, 0, 0)
def boeotian(g, B, c=COPPER, tail=T1): # the open helmet of the horsemen: its brim is folded like a felt hat
    N = B.neck+.262; n = 14; brim = lambda r, z: [((r+.05*max(0, -math.cos(2*PI*j/n)))*math.sin(2*PI*j/n), -(r*1.12+.03*max(0, -math.cos(2*PI*j/n)))*math.cos(2*PI*j/n), z-.055*abs(math.sin(2*PI*j/n))**2+.012*math.cos(4*PI*j/n)-.045*max(0, -math.cos(2*PI*j/n))) for j in range(n)]
    with g.part('Head'):
        with g.at(0, .008, N, rx=-.08), g.mat(metal=.3): g.loft([ring(.0, .132, .152, 0, n), brim(.215, -.012)], dim(c, .45)); g.loft([brim(.215, -.012), brim(.218, -.004), ring(.03, .142, .164, 0, n), ring(.085, .134, .156, 0, n), ring(.14, .1, .118, .004, n), ring(.175, .045, .055, .008, n), ring(.182, .012, .014, .008, n)], lambda i, j: dim(c, (.3, .06, .14, .0, .04, .0)[i]+.09*(j % 2)), cap1=True); g.loft([ring(.03, .147, .169, 0, n), ring(.052, .145, .167, 0, n)], dim(c, .35))
        P = [(0, -.01, N+.175), (0, .055, N+.2), (0, .135, N+.15), (0, .195, N+.0), (0, .2, N-.13), (0, .19, N-.25)]; vine(g, P, [.02, .038, .046, .046, .038, .006], lambda i, j: dim(tail, .04+.15*((i+j) % 2)), 5, ref=(1, 0, 0))
def hippeus(g): # the horseman: open helmet, short white tunic, the short cloak in the colours of the town, a grey horse without a saddle
    steed(g, '#a89c88', '#4c433a', '#6d6457', 'short', '#5d4028'); blanket(g, T1, -.34, .42, .12, BONE_); girth(g, -.12, dim(HIDE, .2), .05, .03)
    with g.at(0, 0, RISE-.03):
        B = Body(k=1., wide=1.); bones_up(g, B); c = '#d3c8b0'; astride(g, B, OLIVE, '#7a5232', .44, None, False); arms(g, B, c, OLIVE, 'short', T2); trunk(g, B, plain(c, .09), .004); lap(g, B, c, T2, .6, 14, .07); Z = [(z, a+.016, b+.016, y, k) for z, a, b, y, k in B.trunk[2:7]]; cloth(g, [ring(*r[:4], 10) for r in Z], lambda i, j: dim('#7a5232', .04+.14*(j % 2)), [r[4] for r in Z]); belt(g, B, dim(HIDE, .3), COPPER, grow=.028)
        visage(g, B, OLIVE, BLACK); hair(g, B, BLACK, .07, crown=False); beard(g, B, BLACK, -.02, 1.55, .005); boeotian(g, B); cloak(g, B, T1, .74, BONE_, COPPER, 9, 1.12)
def attic(g, B, c='#b08d4e'): # the helmet of the companions: open face, plates over the cheeks, a high crest
    N = B.neck; n = 14
    with g.part('Head'), g.mat(metal=.3):
        g.loft([ring(N+z, a, b, y, n) for z, a, b, y in ((.232, .127, .15, .002), (.29, .125, .15, .004), (.34, .106, .127, .008), (.385, .066, .08, .014), (.402, .015, .02, .016))], lambda i, j: dim(c, .02+.1*((i+j) % 2)), cap1=True); g.loft([arc(N+.24, .126, .148, .004, 1.5, 9), arc(N+.12, .125, .147, .01, 1.62, 9), arc(N+.02, .125, .148, .03, 1.8, 9), arc(N-.05, .135, .165, .05, 2., 9)], lambda i, j: dim(c, .06+.1*((i+j) % 2)), closed=False)
        P = [skull(.232, .03), skull(.272, .032)]; g.loft([arc(N+.23, P[0][0], P[0][1], P[0][2], -.0, 13), arc(N+.262, P[1][0], P[1][1]+.012, P[1][2], 0, 13)], dim(c, -.14)); b = P[0][1]; g.face([(-.07, -b*.86-.01, N+.262), (.07, -b*.86-.01, N+.262), (0, -b-.026, N+.31)], dim(c, -.1))
        for s in (-1, 1): F = lambda t, z, o=.012: (lambda a, b_, y: ((a+o)*math.sin(t)*s, y-(b_+o)*math.cos(t), N+z))(*skull(max(z, .05), .0)); g.face([F(1.5, .24), F(1.06, .235), F(.98, .17), F(.78, .1), F(.86, .045), F(1.24, .08), F(1.52, .14)][::s], dim(c, .05)); g.beam(F(1.06, .235, .018), F(.98, .17, .018), .008, dim(c, -.14), 4); g.beam(F(.98, .17, .018), F(.78, .1, .018), .008, dim(c, -.14), 4)
def cuirass(g, B, c='#a98a50'): # armour in the shape of a strong chest
    o = .024; Z = [(z, a+o, b+o, y, k) for z, a, b, y, k in B.trunk[1:7]]; P = lambda x, z, q=.0: (lambda a, b, y: (x, y-(b+o+q)*math.sqrt(max(0, 1-(x/(a+o))**2)), z))(*B.at(z)); hi, lo = dim(c, -.12), dim(c, .22); ch = B.trunk[4][0]
    with g.mat(metal=.3):
        cloth(g, [ring(*r[:4], 12) for r in Z], lambda i, j: dim(c, .04+.09*((i+j) % 2)), [r[4] for r in Z])
        with g.part('Chest'):
            for s in (-1, 1): g.face([P(s*.012, ch+.08, .012), P(s*.1, ch+.085, .014), P(s*.155, ch+.03, .012), P(s*.13, ch-.045, .02), P(s*.06, ch-.06, .024), P(s*.012, ch-.035, .014)][::s], hi); g.face([P(s*.13, ch-.045, .02), P(s*.06, ch-.06, .024), P(s*.012, ch-.035, .014), P(s*.012, ch-.055, .003), P(s*.065, ch-.085, .002), P(s*.14, ch-.065, .002)][::s], lo); [g.face([P(s*.01, z+.0, .008), P(s*.058, z+.003, .008), P(s*.055, z-.042, .008), P(s*.01, z-.045, .008)][::s], dim(c, -.04)) for z in (ch-.1, ch-.152)]
            g.ico(.024, hi, P(0, ch+.05, .02), (1, .5, 1), .02, 0)
def hetairos(g): # the companion of the king: high crest, gilded armour, the skin of a panther on a black horse
    steed(g, '#362c27', '#15110f', '#1f1916', 'short', '#6b4a2b'); c, m = '#a5803f', '#2b1f16'; blanket(g, c, -.4, .52, -.02, None, .024, [-.4, -.2, .0, .2, .38, .52], 9)
    with g.part('Body'): # its spots, its paws and its tail
        for i in range(26): y, t = -.36+.84*((i*.377) % 1), .1+(PI-.2)*((i*.618) % 1); w = .022+.012*((i*.31) % 1); g.face([flank(y+w*math.cos(a), t+w*3.1*math.sin(a), .029) for a in (0, 1.05, 2.1, 3.14, 4.2, 5.25)], m)
        for y, s in ((-.33, 1), (-.33, -1), (.45, 1), (.45, -1)): g.face([flank(y-.07, PI/2-s*(PI/2+.0), .026), flank(y+.07, PI/2-s*(PI/2+.0), .026), flank(y+.05, PI/2-s*(PI/2+.62), .03), flank(y, PI/2-s*(PI/2+.72), .03), flank(y-.05, PI/2-s*(PI/2+.62), .03)], dim(c, .12)); g.face([flank(y+.045, PI/2-s*(PI/2+.62), .032), flank(y, PI/2-s*(PI/2+.76), .032), flank(y-.045, PI/2-s*(PI/2+.62), .032)], m)
        X = (-1, -.72, -.4, 0, .4, .72, 1); Q = lambda x, z, w=.22: breast(x*w, z+.07*x*x, .02)
        with g.mat(metal=.3): g.loft([[Q(x, z) for x in X] for z in (1.335, 1.275, 1.2)], lambda i, j: dim(COPPER, .02+.12*((i+j) % 2)), closed=False)
        for s in (-1, 1): g.beam(Q(s, 1.28), flank(-.12, PI/2-s*(PI/2-.12), .034), .02, dim(HIDE, .2), 4)
    girth(g, -.12, dim(HIDE, .2), .05, .034); chamfron(g, COPPER, T1); g.bone = 0
    with g.at(0, 0, RISE-.02):
        B = Body(k=1.02, wide=1.06); gold = '#b08d4e'; bones_up(g, B); astride(g, B, OLIVE, '#5d3c25', .47, None, False); arms(g, B, T1, OLIVE, 'short', '#d3c9b3'); shells(g, B, 'Fore', [(B.elb-.1, .05, 0), (B.elb-.105, .066, 0), (B.hand+.1, .05, 0), (B.hand+.095, .04, 0)], gold, 7)
        trunk(g, B, plain(T1), .004); lap(g, B, T1, BONE_, .54, 14, .06); cuirass(g, B); a, b, y = B.at(B.waist); n = 14
        for i in range(n): # strips of leather over the thighs
            T = [2*PI*(i+.5+e*.4)/n for e in (-1, 1)]; P = lambda t, A, D, top, end: (A*math.sin(t), -D*math.cos(t), top-(top-end)*abs(math.sin(t))**1.4); R = [[((a+.035)*math.sin(t), y-(b+.035)*math.cos(t), B.waist-.02) for t in T], [P(t, .3, .25, .89, .79) for t in T], [P(t, .395, .32, .865, .68) for t in T]]; [g.face([p[0], p[1], q[1], q[0]], dim('#cdbf9f', .14*(i % 2)), on=[u, u, v, v]) for p, q, u, v in ((R[0], R[1], 'Hips', 'Seat'), (R[1], R[2], 'Seat', 'Seat'))]
        belt(g, B, T3, gold, B.waist-.02, .04, .034); visage(g, B, OLIVE, BROWN); hair(g, B, BROWN, .05, crown=False); attic(g, B); horsehair(g, B, T1, .4, .16, .3, gold, .026); cloak(g, B, T1, .72, gold, gold, 9, 1.2)
def rider(fn): # like person(), but the feet belong to the saddle
    def made(g):
        fn(g); at = dict(g.bones); grow(g, 'Head', 1.15, at['Head']); [grow(g, 'Hand'+k, 1.2, (at['Hand'+k][0], at['Hand'+k][1], at['Hand'+k][2]+.07)) for k in 'LR']
    return made

# ---------- the creatures of the old tales ----------
WORM, WORM2, BELLY, HORN = '#4d5744', '#343d33', '#a8987a', '#b5a88c'
SPINE = [(0, 3.5, .14, .05), (.35, 2.85, .19, .13), (.5, 2.2, .24, .2), (.35, 1.6, .33, .3), (0, 1.0, .47, .44), (-.12, .35, .62, .58), (0, -.35, .84, .66), (0, -.85, 1.34, .52), (0, -1.12, 1.9, .4), (0, -1.38, 2.42, .33)] # the joints of the lindworm from its tail to its neck
def winding(P, R, n, flat=1.): # rings around a line of points, for bodies that wind through the air
    P = [Vector(p) for p in P]; out = []
    for i, p in enumerate(P): t = (P[min(i+1, len(P)-1)]-P[max(i-1, 0)]).normalized(); u = t.cross(Vector((0, 0, 1))).normalized(); w = u.cross(t); out.append((p, t, u, w, [tuple(p+u*R[i]*math.cos(2*PI*k/n)+w*R[i]*flat*math.sin(2*PI*k/n)) for k in range(n)]))
    return out
def lindwurm(g):
    """The dragon without wings from the songs: a long body on two legs, armour of scales, a crest in the colours of its master."""
    names = ['S%d' % i for i in range(len(SPINE))]; n = 12
    for k, (x, y, z, r) in zip(names, SPINE):
        with g.part(k, (x, y, z)): pass
    P, R, on = [], [], []; thick = [.03, .1, .17, .26, .37, .5, .55, .42, .33, .29]
    for i in range(len(SPINE)-1):
        p0, p1, p2, p3 = [Vector(SPINE[clamp(k, 0, len(SPINE)-1)][:3]) for k in (i-1, i, i+1, i+2)]; r0, r1, r2, r3 = [thick[clamp(k, 0, len(SPINE)-1)] for k in (i-1, i, i+1, i+2)]
        for t in (0, .5): f = lambda a, b, c, d: .5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3); q = Vector([f(*v) for v in zip(p0, p1, p2, p3)]); r = f(r0, r1, r2, r3); q.z = max(q.z, r*.94); P.append(q); R.append(r); on.append(names[i] if t < .25 or i+1 >= len(names) else names[i+(1 if t > .5 else 0)])
    P.append(Vector(SPINE[-1][:3])); R.append(thick[-1]); on.append(names[-1]); W = winding(P, R, n)
    skin(g, [w[4] for w in W], lambda i, j: dim(BELLY, .04+.2*(i % 2)) if 7 <= j <= 10 else dim((WORM, WORM2)[(i+j) % 2] if 1 <= j <= 4 else cmix(WORM, BELLY, .22 if (i+j) % 2 else .08), .05), on, True, True)
    for i in range(1, len(W)): # plates along the back, and the crest between them
        p, t, u, w, _ = W[i]; r = R[i]; h = .1+r*.62; o = p+w*r*.93; L = min(.34, .1+r*.5)
        with g.part(on[i]):
            for s in (-1, 1): g.face([tuple(o+t*L*.62), tuple(o-t*L*.5+u*s*.045), tuple(o+w*h-t*L*1.05)][::s], dim(T1, .06+.16*(i % 2)+.1*(s > 0))); q = p+(w*.8+u*s*.6)*r*.99; g.face([tuple(q+t*L*.5), tuple(q-t*L*.55+u*s*.03), tuple(q-t*L*.7+(w*.7+u*s*.7)*(.05+r*.17)), tuple(q+t*L*.1+w*.03)][::s], dim(WORM2, .25))
            if i > 7:
                for s in (-1, 1): q = p+(w*.12+u*s)*r*.98; g.face([tuple(q+t*.13+w*.1), tuple(q+t*.13-w*.1), tuple(q-t*.15-w*.06), tuple(q-t*.15+(w*.06)+u*s*.05)][::s], dim(WORM2, .1*(i % 2)))
    with g.part(names[0]): p, t, u, w, _ = W[1]; q = p-t*.25; [g.face([tuple(q+t*.3), tuple(q+u*s*.24+t*.02), tuple(q-t*.36)][::s], dim(T1, .1+.15*(s > 0))) for s in (-1, 1)] # the end of the tail is a blade
    dragon_head(g)
    for s, k in ((1, 'FL'), (-1, 'FR')):
        x = s*.66; y = -.45
        for e, z in (('', 1.), ('2', .52), ('3', .08)):
            with g.part(k+e, (x, y, z)): pass
        q = lambda dx, dy, z, a, b: ell(x+s*dx, y+dy, z, a, b, 7, .3); f = lambda i, j: dim((WORM, WORM2)[(i+j) % 2], .04*i % .2)
        skin(g, [q(-.2, .06, 1.2, .16, .24), q(-.06, .04, 1.08, .2, .27), q(.02, .02, .86, .17, .23), q(.03, .05, .66, .115, .15), q(.02, .06, .54, .105, .125), q(.0, .03, .4, .085, .1), q(.0, .0, .22, .07, .08), q(.0, -.02, .12, .085, .1)], f, ['S6', k, k, k, k+'2', k+'2', k+'2', k+'2'], True, True)
        with g.part(k): [g.face([(x+s*.18, y+.16-.1*i, 1.1-.12*i), (x+s*.2, y-.06-.1*i, 1.04-.12*i), (x+s*.215, y+.06-.1*i, .9-.12*i)][::s], dim(WORM2, .2+.1*i)) for i in range(2)]
        with g.part(k+'2'):
            g.beam((x, y+.14, .56), (x+s*.02, y+.33, .66), .055, HORN, 5, .006); g.loft([ell(x, y-.05, 0, .13, .17, 7), ell(x, y-.05, .06, .13, .17, 7), ell(x, y-.02, .15, .08, .1, 7)], WORM2, cap0=True, cap1=True)
            for a in (-.62, 0, .62): d = Vector((math.sin(a), -math.cos(a), 0)); o = Vector((x, y-.06, .055)); g.beam(tuple(o+d*.1), tuple(o+d*.24+Vector((0, 0, .015))), .05, WORM, 5, .038); g.beam(tuple(o+d*.23+Vector((0, 0, .015))), tuple(o+d*.38-Vector((0, 0, .05))), .036, HORN, 4, .004)
            g.beam((x, y+.08, .05), (x, y+.24, .01), .035, HORN, 4, .004)
def dragon_head(g):
    A = [2*PI*i/8 for i in range(8)]; S_ = lambda y, z, a, b, low=1.: [(a*math.cos(t), y, z+b*math.sin(t)*(low if math.sin(t) < 0 else 1)) for t in A]; f = lambda i, j: dim((WORM, WORM2)[(i+j) % 2], .05)
    with g.part('Head', (0, -1.42, 2.52)):
        g.loft([S_(-1.28, 2.55, .25, .26), S_(-1.45, 2.64, .29, .25, .8), S_(-1.68, 2.66, .285, .2, .7), S_(-1.92, 2.61, .2, .145, .6), S_(-2.2, 2.56, .16, .115, .55), S_(-2.42, 2.545, .155, .115, .55), S_(-2.54, 2.53, .1, .07, .6)], f, cap0=True, cap1=True)
        for s in (-1, 1):
            m = lambda P: [(s*x, y, z) for x, y, z in P][::s]
            g.face(m([(.05, -1.5, 2.87), (.2, -1.42, 2.84), (.31, -1.68, 2.76), (.2, -1.9, 2.72), (.07, -1.86, 2.76)]), dim(WORM2, .1)); g.face(m([(.31, -1.68, 2.76), (.2, -1.9, 2.72), (.2, -1.88, 2.67), (.285, -1.7, 2.68)]), dim(WORM2, .45)) # the brow over the eye
            vine(g, [(s*.17, -1.44, 2.8), (s*.27, -1.2, 2.95), (s*.33, -.92, 3.0), (s*.3, -.66, 3.12), (s*.24, -.5, 3.32)], [.085, .075, .058, .036, .005], lambda i, j: dim(HORN, .35-.09*i+.08*(j % 2)), 6, ref=(1, 0, 0)); vine(g, [(s*.25, -1.42, 2.6), (s*.36, -1.24, 2.62), (s*.42, -1.02, 2.7)], [.05, .036, .004], dim(HORN, .2), 5, ref=(1, 0, 0))
            for i, (a, b, c_) in enumerate((((.27, -1.4, 2.72), (.62, -1.0, 2.96), (.55, -.98, 2.72)), ((.28, -1.38, 2.62), (.55, -.98, 2.72), (.48, -1.0, 2.5)), ((.26, -1.36, 2.52), (.48, -1.0, 2.5), (.38, -1.06, 2.34)))): g.face(m([a, b, c_]), dim(T1, .08+.12*i)) # its ears are fins
            [g.beam((s*x0, y, 2.5), (s*x0*1.02, y-.015, 2.5-h), .022, '#d8cfb8', 4, .003) for x0, y, h in ((.15, -2.0, .07), (.145, -2.12, .085), (.14, -2.24, .075), (.135, -2.35, .11), (.09, -2.47, .09))]; g.ico(.03, INK, (s*.07, -2.5, 2.585), (1, .7, .8), .02, 0); g.face(m([(.04, -2.4, 2.655), (.12, -2.38, 2.63), (.1, -2.5, 2.61)]), dim(WORM, .3))
            with g.mat(emit=.9): g.face(m([(.262, -1.72, 2.675), (.238, -1.82, 2.655), (.216, -1.885, 2.665), (.232, -1.83, 2.705), (.262, -1.74, 2.715)]), '#e0902c')
        for i in range(4): y = -1.86-.16*i; g.face([(0, y-.09, 2.735-.045*i), (.028, y+.03, 2.72-.03*i), (0, y+.1, 2.8-.04*i)], dim(WORM2, .15)); g.face([(0, y-.09, 2.735-.045*i), (0, y+.1, 2.8-.04*i), (-.028, y+.03, 2.72-.03*i)], dim(WORM2, .3))
        g.face([(-.24, -1.5, 2.36), (.24, -1.5, 2.36), (.27, -1.5, 2.6), (-.27, -1.5, 2.6)], '#4a211c'); g.face([(-.17, -1.6, 2.5), (.17, -1.6, 2.5), (.1, -2.42, 2.485), (-.1, -2.42, 2.485)], '#6b2f28')
        with g.mat(emit=1.1): g.face([(-.11, -1.52, 2.51), (.11, -1.52, 2.51), (.09, -1.62, 2.41), (-.09, -1.62, 2.41)], '#d8541c')
    with g.part('Jaw', (0, -1.55, 2.48)):
        J = [(-1.45, 2.46, .22, .13), (-1.7, 2.46, .19, .12), (-2.0, 2.455, .145, .09), (-2.3, 2.455, .12, .075), (-2.44, 2.46, .06, .04)]; g.loft([[(-a, y, z), (-a*.7, y, z-b*.75), (0, y, z-b), (a*.7, y, z-b*.75), (a, y, z)] for y, z, a, b in J], lambda i, j: dim(BELLY, .1+.16*((i+j) % 2)), closed=False, cap0=True, cap1=True); g.loft([[(-a*.96, y, z), (a*.96, y, z)] for y, z, a, b in J], '#5e2a24', closed=False)
        for s in (-1, 1): [g.beam((s*x0, y, 2.455), (s*x0*1.02, y-.01, 2.455+h), .02, '#d8cfb8', 4, .003) for x0, y, h in ((.145, -1.95, .06), (.13, -2.08, .07), (.12, -2.2, .06), (.105, -2.32, .1))]; vine(g, [(s*.14, -1.66, 2.38), (s*.17, -1.56, 2.26), (s*.16, -1.42, 2.16)], [.035, .024, .003], dim(HORN, .25), 4, ref=(1, 0, 0))
        g.loft([[(-.055, -1.62, 2.468), (0, -1.62, 2.485), (.055, -1.62, 2.468)], [(-.05, -2.0, 2.475), (0, -2.0, 2.495), (.05, -2.0, 2.475)], [(-.015, -2.28, 2.5), (0, -2.28, 2.505), (.015, -2.28, 2.5)]], '#8a3a30', closed=False)

FUR, FUR2, MANE = '#6b4630', '#4c3122', '#2c1f18'
def bull(g):
    """The minotaur: half bull, half man, with the double axe of his island. He broke his chains."""
    f = lambda i, j: dim(FUR, .02+.11*((i+j) % 2)); X, Y, UP = .84, .3, .2; hipz, knee, foot, sho, elb, hnd = 1.02+UP, .64, .13, 2.18+UP, 1.62+UP, 1.06+UP
    for s, k in ((1, 'L'), (-1, 'R')):
        for nme, x, z in (('Arm', X, sho), ('Fore', X, elb), ('Hand', X, hnd), ('Thigh', Y, hipz), ('Shin', Y, knee), ('Foot', Y, foot)):
            with g.part(nme+k, (s*x, 0, z)): pass
    for nme, y, z in (('Hips', 0, hipz), ('Chest', 0, 1.34+UP), ('Head', -.1, 2.5+UP)):
        with g.part(nme, (0, y, z)): pass
    for f_ in 'FB': # the cloth around his hips swings ahead of the legs, like every skirt in folk.py
        for s, k in ((1, 'L'), (-1, 'R')):
            with g.part('Skirt'+f_+k, (s*Y, 0, hipz)): pass
    kilt = lambda p, z=1.: 'Hips' if p[2] > z else 'Skirt'+('F' if p[1] < 0 else 'B')+('L' if p[0] > 0 else 'R')
    ground = g.m; g.m = ground @ Matrix.Translation((0, 0, UP)) # the trunk
    T = [(.84, .34, .28, .0, 'Hips'), (1.02, .43, .33, .0, 'Hips'), (1.22, .4, .3, -.0, 'Hips'), (1.42, .41, .3, -.02, 'Chest'), (1.64, .53, .36, -.04, 'Chest'), (1.88, .68, .42, -.05, 'Chest'), (2.08, .74, .42, -.02, 'Chest'), (2.26, .66, .38, .03, 'Chest'), (2.42, .44, .33, .06, 'Chest'), (2.56, .3, .27, .02, 'Chest')]; cloth(g, [ring(z, a, b, y, 14) for z, a, b, y, _ in T], f, [r[4] for r in T])
    def P(x, z, q=.02): p, r = next(((p, r) for p, r in zip(T, T[1:]) if z <= r[0]), T[-2:]); t = clamp((z-p[0])/(r[0]-p[0])); a, b, y = [lerp(u, v, t) for u, v in zip(p[1:4], r[1:4])]; return (x, y-(b+q)*math.sqrt(max(.02, 1-(x/a)**2)), z)
    hi, lo = cmix(FUR, '#a8795a', .26), dim(FUR, .24)
    with g.part('Chest'): # the muscles of chest and belly
        for s in (-1, 1):
            m = lambda V: [P(s*x, z, q) for x, z, q in V][::s]; g.face(m([(.02, 2.16, .03), (.24, 2.2, .05), (.52, 2.12, .03), (.56, 1.94, .03), (.4, 1.8, .07), (.16, 1.77, .085), (.02, 1.84, .05)]), hi); g.face(m([(.56, 1.94, .03), (.4, 1.8, .07), (.16, 1.77, .085), (.02, 1.84, .05), (.02, 1.79, .0), (.17, 1.71, .0), (.42, 1.73, .0), (.58, 1.88, .0)]), lo)
            for z0, z1, w in ((1.73, 1.6, .17), (1.59, 1.47, .16), (1.46, 1.34, .14)): g.face(m([(.0, z0-.012, .006), (w*.6, z0+.004, .024), (w, z0-.01, .006), (w*.96, z1+.022, .006), (w*.55, z1+.006, .022), (.0, z1+.012, .006)]), dim(cmix(FUR, hi, .55), .03))
            g.face(m([(.26, 1.68, .02), (.42, 1.76, .02), (.44, 1.6, .02), (.33, 1.45, .015)]), dim(FUR, .06))
        for i in range(34): # the mane: locks of dark hair around the neck and down the back
            a = i*2.4; u = (i % 17)/16; t = (.45+1.1*((i*.618) % 1))*(1 if i % 2 else -1)+PI*(u > .3)*(1 if i % 2 else -1)*.55; z = 2.6-.52*u; a_, b_, y_ = [lerp(v, w, clamp((z-2.42)/.14)) for v, w in zip((.44, .33, .06), (.3, .27, .02))] if z > 2.42 else [lerp(v, w, clamp((z-2.08)/.34)) for v, w in zip((.72, .42, -.02), (.46, .34, .06))]; o = Vector(((a_+.02)*math.sin(t), y_-(b_+.03)*math.cos(t), z)); d = Vector((math.sin(t), -math.cos(t), 0)); r = Vector((math.cos(t), math.sin(t), 0)); h = .3+.1*math.sin(i*1.7); g.face([tuple(o+r*.13+Vector((0, 0, .06))), tuple(o-r*.13+Vector((0, 0, .06))), tuple(o-r*.03+d*.11-Vector((0, 0, h*.55))), tuple(o+d*.06-Vector((0, 0, h)))], dim(MANE, .22*((i*.37) % 1)))
        g.loft([ring(2.34, .56, .39, .05, 12), ring(2.52, .42, .36, .02, 12), ring(2.7, .3, .29, -.03, 12), ring(2.8, .16, .17, -.06, 12)], lambda i, j: dim(MANE, .12*((i+j) % 2)), cap1=True)
        S_ = [(-.43, 1.5), (-.24, 1.72), (.05, 1.97), (.36, 2.2), (.56, 2.34)]; g.loft([[P(x-.045, z+.055, .075), P(x+.045, z-.055, .075)] for x, z in S_], dim(HIDE, .12), closed=False); g.mat(metal=.3).__enter__(); g.ico(.075, COPPER, P(-.02, 1.93, .1), (1, .4, 1), .02, 1); g.att = (0, 0, 0)
    for s, k in ((1, 'L'), (-1, 'R')):
        x = s*X; A, F, H, Q, L = 'Arm'+k, 'Fore'+k, 'Hand'+k, 'Thigh'+k, 'Shin'+k; e = lambda dx, dy, z, a, b, n=8: ell(x-s*dx, dy, z, a, b, n, .2)
        skin(g, [e(.2, .02, 2.4, .1, .14), e(.09, .01, 2.38, .2, .23), e(.0, .0, 2.22, .255, .27), e(-.01, .0, 2.04, .225, .245), e(-.005, -.01, 1.86, .19, .215), e(.0, .0, 1.7, .145, .16), e(.0, .0, 1.58, .15, .155), e(-.01, .0, 1.46, .175, .18), e(.0, .0, 1.28, .135, .14), e(.0, .0, 1.13, .095, .1)], f, ['Chest']+[A]*5+[F]*4, True, True)
        with g.part(A), g.mat(metal=.3): g.loft([e(-.005, -.005, 1.8, .185, .2), e(-.005, -.005, 1.8, .205, .22), e(-.005, -.005, 1.9, .222, .245), e(-.005, -.005, 1.9, .19, .21)], COPPER)
        with g.part(F), g.mat(metal=.3): g.loft([e(0, 0, 1.17, .1, .1), e(0, 0, 1.17, .13, .135), e(0, 0, 1.31, .16, .165), e(0, 0, 1.31, .13, .13)], (dim(IRON, .35) if s > 0 else COPPER))
        if s > 0: # what is left of his chain
            with g.part(F), g.mat(metal=.3): [g.beam((x+.14+.012*i, .02, 1.22-.075*i), (x+.14+.012*i, .02, 1.14-.075*i), .028 if i % 2 else .02, dim(IRON, .3+.12*(i % 2)), 4) for i in range(4)]
        with g.part(H): g.loft([e(0, 0, 1.17, .085, .09, 7), e(0, -.01, 1.08, .125, .125, 7), e(0, -.03, .98, .125, .125, 7), e(0, -.04, .9, .085, .1, 7)], dim(FUR2, .05), cap0=True, cap1=True); g.beam((x-s*.08, -.07, 1.1), (x-s*.06, -.17, .97), .05, FUR2, 5, .035)
        trunk_ = g.m; g.m = ground; y = lambda dy, z, a, b, n=8: ell(s*Y, dy, z, a, b, n, .2); w = lambda i, j: dim(cmix(FUR, FUR2, min(1, i*.22)), .04+.12*((i+j) % 2)); skin(g, [y(0, 1.3, .2, .24), y(-.01, 1.12, .24, .275), y(-.03, .9, .205, .24), y(-.03, .72, .155, .18), y(-.01, .63, .145, .16), y(.05, .5, .14, .165), y(.06, .34, .095, .115), y(.03, .22, .09, .1), y(.01, .15, .1, .115)], w, [Q]*4+[L]*5, True, True)
        with g.part(L): [g.face([(s*Y+.12*math.cos(a+.5), .02+.13*math.sin(a+.5), .3), (s*Y+.12*math.cos(a-.5), .02+.13*math.sin(a-.5), .3), (s*Y+.165*math.cos(a), .0+.19*math.sin(a), .1)], dim(MANE, .14*(i % 2))) for i, a in enumerate(q*PI/4 for q in range(8))]
        with g.part('Foot'+k): [g.loft([ell(s*Y+q*.075, -.03, .16, .06, .1, 6), ell(s*Y+q*.08, -.06, .08, .078, .14, 6), ell(s*Y+q*.085, -.075, 0, .085, .165, 6)], '#231c17', cap0=True, cap1=True) for q in (-1, 1)]
        g.m = trunk_
    with g.part('Hips'): # the cloth around his hips, strips of leather and the belt of bronze
        W = lambda z, a, b, q=0, d=0: [(a*(1+q*(1 if j % 2 else -1))*math.sin(2*PI*(j+.5)/16), -b*(1+q*(1 if j % 2 else -1))*math.cos(2*PI*(j+.5)/16), z-(d if j % 2 else 0)) for j in range(16)]; K = [W(1.2, .45, .345), W(.96, .5, .4, .02), W(.72, .545, .44, .045), W(.66, .55, .445, .045)]; cloth(g, K, lambda i, j: BONE_ if i == 2 else dim(T1, .03+.15*(j % 2)), [[kilt(p) for p in r] for r in K])
        for i in range(12): a, b = [2*PI*(i+.5+e*.36)/12 for e in (-1, 1)]; q = lambda t, r, d, z: (r*math.sin(t), -d*math.cos(t), z); on = kilt(q((a+b)/2, .5, .4, .8)); g.face([q(a, .475, .375, 1.16), q(b, .475, .375, 1.16), q(b, .55, .445, .84), q(a, .55, .445, .84)], dim(HIDE, .1+.18*(i % 2)), on=['Hips', 'Hips', on, on]); g.mat(metal=.3).__enter__(); g.face([q(a, .552, .447, .9), q(b, .552, .447, .9), q(b, .56, .455, .83), q(a, .56, .455, .83)], COPPER, on=[on]*4); g.att = (0, 0, 0)
        with g.mat(metal=.3): g.loft([W(1.14, .45, .345), W(1.14, .485, .385), W(1.27, .475, .37), W(1.27, .43, .33)], lambda i, j: dim(COPPER, .12*(j % 2))); g.ico(.13, dim(COPPER, -.1), (0, -.385, 1.205), (1, .3, 1), .02, 1)
        T_ = [(.03, .33, 1.02), (.05, .52, .94), (.07, .61, .7), (.08, .6, .4), (.085, .56, .2)]; vine(g, T_, [.05, .04, .034, .03, .028], FUR2, 5, ref=(1, 0, 0)); vine(g, [T_[-1], (.09, .55, .1), (.09, .54, -.06)], [.045, .075, .008], MANE, 5, ref=(1, 0, 0))
    with g.part('Head'): # the head of a bull
        A = [2*PI*i/10 for i in range(10)]; K = [(.1, 2.62, .22, .24), (-.08, 2.72, .28, .285), (-.28, 2.75, .29, .27), (-.46, 2.7, .24, .225), (-.64, 2.6, .175, .17), (-.8, 2.51, .165, .15), (-.9, 2.47, .15, .125), (-.95, 2.455, .09, .075)]; g.loft([[(a*math.cos(t), y+b*.28*math.sin(t), z+b*math.sin(t)) for t in A] for y, z, a, b in K], lambda i, j: dim((FUR2, FUR2, FUR, FUR, FUR, '#a07a5c', '#8c674c')[i], .02+.12*((i+j) % 2)), cap0=True, cap1=True)
        for s in (-1, 1):
            m = lambda V: [(s*x, y, z) for x, y, z in V][::s]; vine(g, [(s*.17, -.16, 2.93), (s*.38, -.15, 3.0), (s*.6, -.2, 3.01), (s*.78, -.32, 3.1), (s*.86, -.45, 3.29), (s*.83, -.54, 3.5)], [.105, .1, .085, .066, .042, .006], lambda i, j: dim('#cbbd9c' if i < 3 else '#8f8068' if i == 3 else '#4a4037', .05+.12*(j % 2)), 7, ref=(0, 1, .2)); g.loft([[(s*(.17+.05*q), -.16+.13*math.cos(t), 2.92+.02*q+.13*math.sin(t)) for t in [2*PI*i/7 for i in range(7)]] for q in (0, 1)], MANE)
            g.face(m([(.25, -.1, 2.84), (.44, -.02, 2.88), (.62, .0, 2.76), (.42, -.06, 2.7), (.27, -.12, 2.74)]), FUR2); g.face(m([(.3, -.115, 2.81), (.44, -.05, 2.84), (.56, -.02, 2.76), (.42, -.08, 2.73)]), '#8a5f4a'); g.face(m([(.1, -.47, 2.93), (.24, -.36, 2.9), (.255, -.46, 2.8), (.14, -.585, 2.81)]), dim(FUR2, .2)); g.face(m([(.255, -.46, 2.8), (.14, -.585, 2.81), (.145, -.585, 2.77), (.25, -.47, 2.755)]), dim(FUR2, .5))
            with g.mat(emit=.7): g.face(m([(.243, -.485, 2.755), (.168, -.578, 2.755), (.172, -.582, 2.725), (.236, -.5, 2.72)]), '#c47a2a')
            g.ico(.038, INK, (s*.085, -.93, 2.5), (1, .6, .8), .02, 0); g.face(m([(.0, -.958, 2.4), (.1, -.91, 2.385), (.13, -.84, 2.37), (.0, -.935, 2.375)]), dim(FUR2, .5))
        g.loft([arc(2.9, .24, .2, -.06, 1.75, 9), arc(2.72, .3, .27, .0, 1.55, 9), arc(2.5, .33, .34, .04, 1.7, 9)], lambda i, j: dim(MANE, .14*((i+j) % 2)), closed=False); [g.face([(.31*math.sin(t-.2), .04-.33*math.cos(t-.2), 2.54), (.31*math.sin(t+.2), .04-.33*math.cos(t+.2), 2.54), (.36*math.sin(t), .06-.4*math.cos(t), 2.28)], dim(MANE, .18*(i % 2))) for i, t in enumerate(1.75+.4*q for q in range(8))]
        for i in range(9): t = (i-4)*.32; x = .2*math.sin(t); g.face([(x-.05, -.2-.06*math.cos(t), 3.0), (x+.05, -.2-.06*math.cos(t), 3.0), (x*1.25, -.42-.09*math.cos(t), 2.86-.05*((i*3) % 4)/3)], dim(MANE, .16*(i % 2))) # curls on the forehead
        with g.mat(metal=.3): R_ = [(.07*math.sin(2*PI*i/8), -.955-.012, 2.405+.07*math.cos(2*PI*i/8)) for i in range(8)]; [g.beam(R_[i], R_[(i+1) % 8], .014, BRASS, 4) for i in range(8)]

TROOPS = dict(GermanSpearman=spiess, GermanArcher=schuetze, GermanChampion=ritter, GermanMonk=monk, GreekSpearman=hoplites, GreekArcher=toxotes, GreekMonk=hiereus)
TROOPS = {**{k: person(f) for k, f in TROOPS.items()}, **{k: rider(f) for k, f in dict(GermanRider=knecht, GreekRider=hippeus, GreekChampion=hetairos).items()}, 'GermanBeast': lindwurm, 'GreekBeast': bull}
