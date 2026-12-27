"""The pieces of walls and palisades, one for every square of 3 m. A straight piece runs along x and is 3 m long, one at 45 degrees 4.24 m, from corner to corner.
Bends, ends and crossings are small bastions with an arm to each neighbour. There is one for every shape: J and a number with one bit for each of eight directions, clockwise from the north of the game (-y here). Four of them are the same turned around, so only the smallest number is made.
Every linked end has a tongue that reaches into its neighbour, a little smaller than the wall, so that nothing gapes beside a tower."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from fortress import *
SIDE, SLANT = 3., 3*2**.5
def shape(m): return min(((m >> q*2) | (m << 8-q*2)) & 255 for q in range(4))
JOINTS = sorted({shape(m) for m in range(256) if all(not m >> k & 1 or not (m >> (k-1) % 8 & 1 or m >> (k+1) % 8 & 1) for k in (1, 3, 5, 7))}-{17, 34})
WAY = [(-math.sin(k*PI/4), -math.cos(k*PI/4)) for k in range(8)]
far = lambda k: SLANT/2 if k % 2 else SIDE/2

# ---------- the outline ----------
def outline(m, a, w):
    """The way around a bastion with eight sides (a: from its middle to a side) and its arms (w: half as wide as the wall). Counter-clockwise, and for every edge whether a neighbour goes on there. m below zero: a plain piece of this length."""
    if m < 0: L = -m/2; return [(-L, -w), (L, -w), (L, w), (-L, w)], [None, 1, None, 1]
    r = a/math.cos(PI/8); S = [[(r*math.cos(PI/8+k*PI/4), r*math.sin(PI/8+k*PI/4)) for k in range(8)]]; K = [k for k in range(8) if m >> k & 1]
    for k in K: (x, y), L = WAY[k], far(k); S.append([(0*x+u*y, 0*y-u*x) if v == 0 else (L*x+u*y, L*y-u*x) for v, u in ((0, w), (1, w), (1, -w), (0, -w))])
    for i, s in enumerate(S):
        if sum(p[0]*q[1]-p[1]*q[0] for p, q in zip(s, s[1:]+s[:1])) < 0: S[i] = s[::-1]
    def inside(p, s): return all((q[0]-o[0])*(p[1]-o[1])-(q[1]-o[1])*(p[0]-o[0]) > 1e-5 for o, q in zip(s, s[1:]+s[:1]))
    P = [p for s in S for p in s]
    for i, s in enumerate(S):
        for t in S[:i]:
            for a0, a1 in zip(s, s[1:]+s[:1]):
                for b0, b1 in zip(t, t[1:]+t[:1]):
                    d, e = (a1[0]-a0[0], a1[1]-a0[1]), (b1[0]-b0[0], b1[1]-b0[1]); c = d[0]*e[1]-d[1]*e[0]
                    if abs(c) < 1e-6: continue
                    f = (b0[0]-a0[0], b0[1]-a0[1]); u, v = (f[0]*e[1]-f[1]*e[0])/c, (f[0]*d[1]-f[1]*d[0])/c
                    if -1e-6 <= u <= 1+1e-6 and -1e-6 <= v <= 1+1e-6: P.append((a0[0]+d[0]*u, a0[1]+d[1]*u))
    P = sorted({(round(x, 4), round(y, 4)) for x, y in P if math.hypot(x, y) > .1 and not any(inside((x, y), s) for s in S)}, key=lambda p: math.atan2(p[1], p[0])); Q = []
    for p in P: # corners only
        if not Q or math.dist(p, Q[-1]) > .02: Q.append(p)
    if math.dist(Q[0], Q[-1]) < .02: Q.pop()
    on = lambda i: abs((Q[i][0]-Q[i-1][0])*(Q[(i+1) % len(Q)][1]-Q[i][1])-(Q[i][1]-Q[i-1][1])*(Q[(i+1) % len(Q)][0]-Q[i][0])) < 1e-3; Q = [q for i, q in enumerate(Q) if not on(i)]
    ends = [next((1 for k in K if all(abs(p[0]*WAY[k][0]+p[1]*WAY[k][1]-far(k)) < .01 for p in (Q[i], Q[(i+1) % len(Q)]))), None) for i in range(len(Q))]; return Q, ends
class Ring:
    """One piece, seen from above. Its edges are the sides that need stones and battlements."""
    def __init__(s, m): s.m = m
    def pts(s, a, w): return outline(s.m, a, w)
    def edges(s, a, w, open_only=True):
        """For every edge: middle, length and direction. The outside lies towards -y there."""
        P, E = s.pts(a, w)
        for i, (p, e) in enumerate(zip(P, E)):
            q = P[(i+1) % len(P)]
            if not (open_only and e): yield (p[0]+q[0])/2, (p[1]+q[1])/2, math.dist(p, q), math.atan2(q[1]-p[1], q[0]-p[0])
    def band(s, g, lo, hi, z0, z1, c, wide=1.5):
        """A layer of the wall from one outline at its foot to another one at its top."""
        A, B = s.pts(*lo)[0], s.pts(*hi)[0]; assert len(A) == len(B), (s.m, lo, hi, len(A), len(B))
        for i in range(len(A)):
            j = (i+1) % len(A); n = max(1, round(math.dist(A[i], A[j])/wide))
            for k in range(n): P = lambda p, q, t, z: (lerp(p[0], q[0], t), lerp(p[1], q[1], t), z); g.face([P(A[i], A[j], k/n, z0), P(A[i], A[j], (k+1)/n, z0), P(B[i], B[j], (k+1)/n, z1), P(B[i], B[j], k/n, z1)], g.r.choice(c))
    def lid(s, g, o, z, c):
        P = s.pts(*o)[0]
        if s.m < 0: L = -s.m; n = round(L/.6); w = o[1]; [g.face([(-L/2+L*i/n, -w, z), (-L/2+L*(i+1)/n, -w, z), (-L/2+L*(i+1)/n, w, z), (-L/2+L*i/n, w, z)], g.r.choice(c)) for i in range(n)]
        else: [g.face([(0, 0, z), (*P[i], z), (*P[(i+1) % len(P)], z)], g.r.choice(c)) for i in range(len(P))]
    def tongues(s, g):
        """The linked ends: a middle and a direction, and how far they reach into the neighbour."""
        if s.m < 0: L = -s.m/2; T = [(L, 0, PI/2, L > 1.6), (-L, 0, -PI/2, L > 1.6)]
        else: T = [(WAY[k][0]*far(k), WAY[k][1]*far(k), math.atan2(WAY[k][1], WAY[k][0])+PI/2, k % 2) for k in range(8) if s.m >> k & 1]
        for x, y, rz, slants in T: 
            with g.at(x, y, 0, rz=rz): yield 1.25 if slants else .6

# ---------- Germans: field stone ----------
def g_piece(m, look=0):
    def f(g):
        R = Ring(m); FLOOR = ('#a89d90', '#b5ab9d', '#9b9184'); foot, knee, belt, neck, ledge, crown = (1.49, 1.43), (1.47, 1.33), (1.41, 1.19), (1.37, 1.13), (1.46, 1.31), (1.32, 1.17)
        R.band(g, foot, knee, -4.5, 1.35, STONE); R.lid(g, knee, 1.35, (STONE[2], '#c9bda9')); R.band(g, belt, neck, 1.35, 3., STONE); R.band(g, neck, neck, 3., WALK-.45, STONE); R.band(g, neck, ledge, WALK-.5, WALK-.28, (STONE[1],)); R.band(g, ledge, ledge, WALK-.28, WALK, (STONE[1], STONE[2])); R.lid(g, ledge, WALK, FLOOR)
        for d in R.tongues(g): g.box(2.56, d, 5.6, STONE[1], (0, -d/2, -4.3)); g.box(2.2, d, WALK-1.33, STONE[0], (0, -d/2, 1.3)); g.box(2.54, d, .24, STONE[1], (0, -d/2, WALK-.27)); [g.box(.28, d, .5, STONE[0], (s*1.17, -d/2, WALK-.03)) for s in (-1, 1)]
        for x, y, l, rz in R.edges(*crown):
            with g.at(x, y, 0, rz=rz):
                g.box(l+.12, .34, .55, STONE[0], (0, 0, WALK-.04)); n = max(1, round(l/1.45))
                for i in range(n): u = -l/2+l*(i+.5)/n; w = min(.86, l/n*.6); g.box(w, .36, .8, STONE[(i+1) % 3], (u, 0, WALK+.5)); g.box(w+.13, .48, .14, STONE[2], (u, 0, WALK+1.29)); w > .8 and i % 2 == 0 and g.box(.1, .4, .5, SLIT, (u, 0, WALK+.64))
        for x, y, l, rz in R.edges(*neck):
            if l < .5: continue
            with g.at(x, y, 0, rz=rz): [g.box(.3, .34, .45, STONE[2], (-l/2+l*(i+.5)/k, .02, WALK-.93), .82) for k in [max(1, round(l/1.45))] for i in range(k)]; stones2(g, l, 1.9, 3.9, STONE, round(l*1.1), -.02)
        for x, y, l, rz in R.edges(1.48, 1.39):
            with g.at(x, y, 0, rz=rz): stones2(g, l, .1, .9, STONE, round(l*.8), 0, 1.2)
        if m < 0:
            L = -m
            for s, rz in ((-1, 0), (1, PI)):
                with g.at(rz=rz):
                    if look == 0: slit(g, -.75 if s < 0 else .75, -1.16, 2.3, 0)
                    if look == 1: # a pillar with the colours of the house
                        g.box(1.7, .52, 5.4+1.35, STONE[1], (0, -1.2, -4.)); g.box(1.5, .4, 1.9, STONE[2], (0, -1.18, 2.6), .94); g.box(1.82, .62, .22, STONE[2], (0, -1.19, 2.7)); hang(g, 0, -1.33, WALK-.3, 1.15, 2.7, 0, 'cross'); [torch(g, x, -1.15, 3., 0) for x in (-L/2+.35, L/2-.35)]
                    if look == 2:
                        for i in range(8): t = i/7; g.ico(g.r.uniform(.32, .52)*(1.2-t*.5), g.r.choice(MOSS), (-.4+.5*math.sin(i*1.7+s), -1.34+.2*t, .1+t*3.6), (1.15, .4, 1), .16, 1, '#48632f')
                        [g.ico(.36, g.r.choice(MOSS), (.3+.4*i, -1.36, .1), (1.1, .5, .7), .16, 1, '#48632f') for i in range(3)]
        elif bin(m).count('1') < 2: g.beam((0, 0, WALK), (0, 0, WALK+4.6), .08, TIM, 6); flag(g, 0, WALK+4., 1.9, .95, TEAM, '#f2a63b'); g.ico(.13, GOLD, (0, 0, WALK+4.65), sub=0) # a flag where a wall ends
        else:
            for x, y, l, rz in R.edges(*neck):
                if 1.05 < l < 1.3: # the free sides of the bastion
                    with g.at(x, y, 0, rz=rz): slit(g, 0, -.02, 2.3)
    return f
def stones2(g, l, z0, z1, c, n, y=0, big=1.):
    """Single stones that stand out of one side a little."""
    for i in range(n): w = min(l*.8, g.r.uniform(.5, .95)*big); g.box(w, .2, g.r.uniform(.28, .44)*big, g.r.choice(c), (lerp(-l/2+w/2, l/2-w/2, (i+g.r.random())/n), y, lerp(z0, z1, g.r.random())), .92)

# ---------- Greeks: squared stone on huge old blocks ----------
def h_piece(m, look=0):
    def f(g):
        R = Ring(m); FLOOR = ('#d8c9a8', '#e3d6b8', '#cfbf9c'); foot, knee, belt, neck, ledge, crown = (1.44, 1.36), (1.44, 1.32), (1.36, 1.14), (1.36, 1.14), (1.47, 1.32), (1.33, 1.17)
        R.band(g, foot, knee, -4.5, 1.5, CYC); R.lid(g, knee, 1.5, (CYC[2],)); R.band(g, belt, neck, 1.5, WALK-.55, LIME); R.band(g, ledge, ledge, WALK-.5, WALK-.28, (MARB[2],)); R.lid(g, ledge, WALK-.28, (MARB[2],)); R.band(g, (1.49, 1.38), (1.49, 1.38), WALK-.3, WALK-.12, (MARB[0],)); R.lid(g, (1.49, 1.38), WALK-.12, (MARB[0],)); R.band(g, crown, crown, WALK-.14, WALK, FLOOR); R.lid(g, crown, WALK, FLOOR)
        for d in R.tongues(g): g.box(2.6, d, 5.9, CYC[1], (0, -d/2, -4.4)); g.box(2.24, d, WALK-1.6, LIME[0], (0, -d/2, 1.4)); g.box(2.6, d, .3, MARB[2], (0, -d/2, WALK-.44)); g.box(2.3, d, .14, LIME[1], (0, -d/2, WALK-.16)); [g.box(.28, d, .52, LIME[0], (s*1.17, -d/2, WALK-.03)) for s in (-1, 1)]
        for x, y, l, rz in R.edges(1.42, 1.33): # the blocks of giants
            with g.at(x, y, 0, rz=rz):
                for k in range(2):
                    n = max(1, round(l/(1.5-.35*k))); [g.box(l/n-.06, .16, .72 if k else .84+4, g.r.choice(CYC), (-l/2+l*(i+.5)/n, -.03+.02*(i % 2), .8 if k else -4.1), .97) for i in range(n)]
        for x, y, l, rz in R.edges(*neck):
            with g.at(x, y, 0, rz=rz):
                h = (WALK-1.1-1.55)/4
                for k in range(4):
                    n = max(1, round(l/1.)); cut = [-l/2]+[u for u in (-l/2+(i+(.5 if k % 2 else 1))*l/n for i in range(n)) if -l/2+.2 < u < l/2-.2]+[l/2]; [g.box(b-a-.05, .1, h-.05, g.r.choice(LIME), ((a+b)/2, .0-.015*(k % 2), 1.55+k*h)) for a, b in zip(cut, cut[1:])]
                g.box(l+.06, .14, .32, TEAM, (0, 0, WALK-1.06)); g.box(l+.1, .2, .24, MARB[2], (0, 0, WALK-.74))
        for x, y, l, rz in R.edges(*crown):
            with g.at(x, y, 0, rz=rz):
                g.box(l+.12, .32, .6, LIME[1], (0, 0, WALK-.05)); n = max(1, round(l/1.5))
                for i in range(n): u = -l/2+l*(i+.5)/n; w = min(.94, l/n*.66); g.box(w, .36, .76, LIME[(i+1) % 3], (u, 0, WALK+.53)); g.gable(w+.08, .44, .28, TERRA, (u, 0, WALK+1.28), .05, LIME[0], .1)
        if m < 0:
            L = -m
            for s, rz in ((-1, 0), (1, PI)):
                with g.at(rz=rz):
                    if look == 0: slit(g, -.75 if s < 0 else .75, -1.18, 2.4, 0, 1., MARB[2])
                    if look == 1: # a pillar with a golden sun
                        g.box(1.7, .5, 5.5+1.5, CYC[0], (0, -1.2, -4.)); g.box(1.5, .36, 1.3, LIME[2], (0, -1.18, 3.0)); g.box(1.84, .58, .2, MARB[0], (0, -1.18, 2.95)); hang(g, 0, -1.32, WALK-.4, 1.2, 2.3, 0, 'sun'); [round_shield(g, x, -1.2, 3., .42, 0) for x in (-L/2+.42, L/2-.42)]
                    if look == 2:
                        for i in range(7): t = i/6; g.ico(g.r.uniform(.26, .44)*(1.2-t*.5), g.r.choice(('#7d9a4c', '#93ad5c', '#6b8742')), (.2+.45*math.sin(i*2.1+s), -1.36+.14*t, .2+t*2.9), (1.15, .42, 1), .16, 1, '#50682f')
                        [g.ico(.11, '#8a4a63', (.2+g.r.uniform(-.5, .5), -1.46, .5+i*.6), sub=0) for i in range(4)]
        elif bin(m).count('1') < 2: g.box(.5, .5, .7, MARB[1], (0, 0, WALK)); g.beam((0, 0, WALK+.6), (0, 0, WALK+4.6), .07, '#8a6238', 6); flag(g, 0, WALK+4., 1.9, .95, TEAM, GOLD); g.ico(.13, GOLD, (0, 0, WALK+4.65), sub=0)
        else:
            for x, y, l, rz in R.edges(*neck):
                if 1.05 < l < 1.3:
                    with g.at(x, y, 0, rz=rz): round_shield(g, 0, -.06, 3., .4)
    return f

# ---------- palisades ----------
def arms(m): # start, end and direction of every row of logs
    if m < 0: return [(m/2, -m/2, 0)]
    return [(.42, far(k), math.atan2(WAY[k][1], WAY[k][0])) for k in range(8) if m >> k & 1]
def g_fence(m, look=0):
    def f(g):
        for a, b, rz in arms(m):
            with g.at(rz=rz):
                L = b-a; M = (a+b)/2; n = max(1, round(L/.5))
                for s in (-1, 1): g.face([(a, s*1.12, -2.), (b, s*1.12, -2.), (b, s*.2, .5), (a, s*.2, .5)][::-s], EARTH[0]); [g.ico(g.r.uniform(.2, .36), g.r.choice(EARTH), (g.r.uniform(a+.2, b-.2), s*g.r.uniform(.45, .75), .06), (1.3, 1, .7), .2, 0) for _ in range(max(1, round(L)))]
                [log(g, a+(i+.5)*L/n, g.r.uniform(-.05, .05), 3.7+g.r.uniform(-.22, .28), .27, z=-2.) for i in range(n)]; [g.beam((a, s*.32, z), (b, s*.32, z), .12, LOG[1], 6) for z in (1.25, 2.75) for s in (-1, 1)]; [g.box(.1, .86, .34, '#cdb488', (x, 0, z-.17)) for z in (1.25, 2.75) for x in ((M,) if L < 2 else (M-L*.25, M+L*.25))]
                if L > 2: [g.beam((M, s*1.02, 0), (M, s*.3, 2.6), .12, LOG[2], 6) for s in (-1, 1)]
        if m >= 0 or look: log(g, 0, 0, 4.45, .47, LOG[3], -2.2, 8); [g.cyl(.52, .52, .14, 8, IRONC, (0, 0, z)) for z in (1.2, 3.1)]
        if look: [shield(g, x, s*.42 if x else s*.56, 2.05, .56, 0 if s < 0 else PI) for x in (-.95, 0, .95) for s in (-1, 1)]
        if m >= 0: g.ico(.75, EARTH[0], (0, 0, -.05), (1.3, 1.3, .6), .1, 1)
    return f
def h_fence(m, look=0):
    def f(g):
        W = ('#b98d5c', '#a97d4c', '#c79c6a', '#9c7243')
        for a, b, rz in arms(m):
            with g.at(rz=rz):
                L = b-a; n = max(1, round(L/1.5)); [g.box(L/n-.05, .5, 3.1, g.r.choice(CYC), (a+(i+.5)*L/n, s*.42, -2.2), .97) for s in (-1, 1) for i in range(n)]; n = max(1, round(L/.46)); [log(g, a+(i+.5)*L/n, g.r.uniform(-.04, .04), 3.55+g.r.uniform(-.16, .2), .24, g.r.choice(W), z=-2.) for i in range(n)]; [g.box(L, .16, .26, '#8a6238', ((a+b)/2, s*.34, z)) for z in (1.35, 2.7) for s in (-1, 1)]
        if m >= 0 or look: g.box(1.1, 1.1, 6.2, WHITE[0], (0, 0, -2.2), .94); g.box(1.26, 1.26, .2, MARB[2], (0, 0, 4.)); g.hip(1.1, 1.1, .55, TERRA, (0, 0, 4.18), .1); g.box(1.12, 1.12, .24, TEAM, (0, 0, 3.3))
        if look: [round_shield(g, x, s*.44, 2.05, .52, 0 if s < 0 else PI) for x in (-1.02, 1.02) for s in (-1, 1)]; [round_shield(g, 0, s*.6, 2.3, .42, 0 if s < 0 else PI) for s in (-1, 1)]
    return f
def pieces(wall, fence):
    W = {f'Wall{d}{b}': wall(-L, i) for d, L in (('', SIDE), ('D', SLANT)) for i, b in enumerate(('', 'B', 'C'))}; F = {f'Palisade{d}{b}': fence(-L, i) for d, L in (('', SIDE), ('D', SLANT)) for i, b in enumerate(('', 'B'))}
    return {**F, **{f'PalisadeJ{m}': fence(m) for m in JOINTS}, **W, **{f'WallJ{m}': wall(m) for m in JOINTS}}
GERMAN_PIECES, GREEK_PIECES = pieces(g_piece, g_fence), pieces(h_piece, h_fence)

if __name__ == '__main__': # pictures: blender -b --factory-startup -P ramparts.py -- out.png German|Greek Wall|Palisade
    out, pre, kind = sys.argv[sys.argv.index('--')+1:][:3]; reset(); look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7); P = GERMAN_PIECES if pre == 'German' else GREEK_PIECES; made = {}; link = bpy.context.scene.collection.objects.link
    def put(name, x, y, eighth=0):
        if name not in made: made[name] = build(P[name], name); print('MODEL', name, sum(len(p.vertices)-2 for p in made[name].data.polygons), [round(v, 2) for v in made[name].dimensions])
        o = bpy.data.objects.new(name, made[name].data); link(o); o.location = (x, y, 0); o.rotation_euler[2] = -eighth*PI/4
    import itertools
    def town(cells, X, Y): # the same rules as in the game: north of the game is -y, east is -x
        S = set(cells); D = [(0, 1), (1, 1), (1, 0), (1, -1), (0, -1), (-1, -1), (-1, 0), (-1, 1)]
        for c in S:
            at = lambda k: (c[0]+D[k % 8][0], c[1]+D[k % 8][1]); m = sum(1 << k for k in range(8) if at(k) in S and (k % 2 == 0 or at(k-1) not in S and at(k+1) not in S)); x, y = X-c[0]*3, Y-c[1]*3; n = c[1] if m == 17 else c[0]; v = 'B' if n % 4 == 0 else 'C' if kind == 'Wall' and n % 4 == 2 else ''
            if m in (68, 17): put(kind+v, x, y, 0 if m == 68 else 2)
            elif m in (34, 136): put(kind+'D'+v, x, y, 7 if m == 34 else 1)
            else: q = next(q for q in range(4) if ((m >> q*2) | (m << 8-q*2)) & 255 == shape(m)); put(f'{kind}J{shape(m)}', x, y, q*2)
    ring = [(x, 6) for x in range(-3, 4)]+[(3+i, 6-i) for i in range(1, 4)]+[(6, y) for y in range(-2, 3)]+[(6-i, -2-i) for i in range(1, 5)]+[(x, -6) for x in range(-3, 2)]+[(-3-i, 6-i) for i in range(1, 4)]+[(-6, y) for y in range(-3, 3)]+[(-6+i, -3-i) for i in range(1, 4)]
    town(ring+[(0, y) for y in range(1, 6)]+[(x, 1) for x in (-1, 1)]+[(0, 0)]+[(-1-i, 0-i) for i in range(1, 3)], 0, 0); [put(f'{kind}J{m}', 27-3*0-(i % 7)*5.5+6, -27-(i//7)*7) for i, m in enumerate(JOINTS)]
    s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 40; s.cycles.use_denoising = True; s.render.resolution_x = 1700; s.render.resolution_y = 1500; s.view_settings.view_transform = 'Standard'
    bpy.ops.mesh.primitive_plane_add(size=900, location=(0, 0, -.02)); pl = bpy.context.object; mt = bpy.data.materials.new('gr'); mt.use_nodes = True; mt.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.17, .26, .08, 1); pl.data.materials.append(mt)
    c = Vector((4, -7, 2)); cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); link(cam); s.camera = cam; v = Vector((.3, -1, .95)).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.location = c+v*300; cd.clip_end = 900; cd.ortho_scale = 56; s.render.filepath = out; bpy.ops.render.render(write_still=True)
