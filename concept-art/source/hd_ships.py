"""The two starting ship concepts. Bow points along +x, waterline is z=0, 1 unit is about 1 m."""
from hd_kit import *

class Hull:
    def __init__(s, L, B, keel, gun, width, rake_b=2., rake_s=.8, tum=.08):
        s.L, s.B, s.K, s.G, s.W, s.rb, s.rs, s.tum = L, B, keel, gun, width, rake_b, rake_s, tum
    def x(s, t, z): 
        k = (z-s.K(.5))/(s.G(.5)-s.K(.5)); return -s.L/2+s.L*t+(max(0, (t-.68)/.32)**2*s.rb-max(0, (.2-t)/.2)**2*s.rs)*k
    def p(s, t, v, sg=1):
        z = lerp(s.K(t), s.G(t), v); y = s.W(t)*s.B*math.sin(PI/2*v**.6)*(1-s.tum*max(0, (v-.6)/.4)**2); return (s.x(t, z), y*sg, z)
    def edge(s, t, z=None, k=1., sg=1): z = s.G(t) if z is None else z; return (s.x(t, z), s.W(t)*s.B*(1-s.tum)*k*sg, z)
    def shell(s, g, strakes, ns=22):
        T = [i/ns for i in range(ns+1)]; nv = len(strakes)
        for sg in (-1, 1):
            for i in range(ns):
                for j in range(nv): g.face([s.p(T[i], j/nv, sg), s.p(T[i+1], j/nv, sg), s.p(T[i+1], (j+1)/nv, sg), s.p(T[i], (j+1)/nv, sg)], strakes[j], .09)
        a = [s.p(0, j/nv, 1) for j in range(nv+1)]; b = [s.p(0, j/nv, -1) for j in range(nv+1)]
        for j in range(nv): g.face([a[j], a[j+1], b[j+1], b[j]], strakes[j])
    def deck(s, g, t0, t1, z, cols, k=.94, n=10, planks=8):
        for i in range(n):
            a, b = lerp(t0, t1, i/n), lerp(t0, t1, (i+1)/n); za, zb = z(a), z(b)
            for j in range(planks):
                u0, u1 = 2*j/planks-1, 2*(j+1)/planks-1; A, B2 = s.edge(a, za, k), s.edge(b, zb, k)
                g.face([(A[0], A[1]*u0, za), (B2[0], B2[1]*u0, zb), (B2[0], B2[1]*u1, zb), (A[0], A[1]*u1, za)], cols[j % len(cols)], .1)
    def wall(s, g, t0, t1, z0, z1, c, n=8, flare=1., inner=True, k0=1., thick=.93, rail=None, rr=.13):
        for sg in (-1, 1):
            for i in range(n):
                a, b = lerp(t0, t1, i/n), lerp(t0, t1, (i+1)/n); cc = c(i) if callable(c) else c
                P = [s.edge(a, z0(a), k0, sg), s.edge(b, z0(b), k0, sg), s.edge(b, z1(b), flare, sg), s.edge(a, z1(a), flare, sg)]; g.face(P, cc)
                if inner: g.face([(p[0], p[1]*thick, p[2]) for p in P], '#8a6238'); g.face([P[2], P[3], (P[3][0], P[3][1]*thick, P[3][2]), (P[2][0], P[2][1]*thick, P[2][2])], '#5d3c22')
                if rail: g.beam(P[3], P[2], rr, rail)

def sail(g, x, z, wt, wb, h, bil, cf, nu=12, nv=9, yaw=0, emblem=(), foot=.07, trans=.4):
    def pos(u, v): return (bil*math.sin(PI*(.1+.82*v))*(.3+.7*math.sin(PI*u)), (u-.5)*lerp(wt, wb, v)*(1-.05*math.sin(PI*v)), -v*h+foot*h*math.sin(PI*u)*v*v)
    name = 'Sail%d' % sum(k.startswith('Sail') for k in g.bones)
    with g.at(x, 0, z, rz=yaw), g.part(name):
        with g.mat(trans=trans):
            for i in range(nu):
                for j in range(nv):
                    a, b, c, d = pos(i/nu, j/nv), pos((i+1)/nu, j/nv), pos((i+1)/nu, (j+1)/nv), pos(i/nu, (j+1)/nv); cc = cf((i+.5)/nu, (j+.5)/nv)
                    if (i+j) % 2: g.face([a, b, c], cc, .04); g.face([a, c, d], cc, .04)
                    else: g.face([a, b, d], cc, .04); g.face([b, c, d], cc, .04)
        wm = (wt+wb)/2
        with g.mat(trans=.15):
            for lay, (pts, c, sc, (ox, oz)) in enumerate(emblem):
                for off in (-1, 1):
                    f = lambda a, b: (lambda q: (q[0]+off*(.1+.05*lay), q[1], q[2]))(pos(.5+(a*sc+ox)/wm, clamp(.5-(b*sc+oz)/h)))
                    g.poly(pts, c, f, 2)
    with g.at(x, 0, z, rz=yaw), g.part('Hull'):
        g.beam((-.12, -wt/2-.7, .12), (-.12, wt/2+.7, .12), .2, '#5a3a22', 6)
        for i in range(7): u = i/6; q = pos(u, 0); g.beam((q[0]-.1, q[1], .32), (q[0]+.03, q[1], -.22), .06, '#d9c49a')

FLAME = [(0, 1.5), (.28, .95), (.62, .55), (.78, .02), (.6, -.55), (.25, -.85), (-.25, -.85), (-.6, -.55), (-.76, -.02), (-.6, .42), (-.38, .2), (-.3, .8)]
INNER = [(.05, .55), (.33, .05), (.36, -.38), (.14, -.75), (-.14, -.75), (-.36, -.38), (-.22, -.05)]
HEARTH = [(-1.15, -1.45), (1.15, -1.45), (1.15, -.98), (.8, -.98), (.8, -1.15), (-.8, -1.15), (-.8, -.98), (-1.15, -.98)]
SUNR = [(math.sin(2*PI*i/24)*(1.5 if i % 2 == 0 else 1.02), math.cos(2*PI*i/24)*(1.5 if i % 2 == 0 else 1.02)) for i in range(24)]
DISC = [(math.sin(2*PI*i/12)*.86, math.cos(2*PI*i/12)*.86) for i in range(12)]
CROWN = [(-.58, -.42), (.58, -.42), (.66, .38), (.32, .02), (0, .56), (-.32, .02), (-.66, .38)]

def mast(g, x, z0, z1, r, y=0, c='#6d4a2c'):
    g.cyl(r, r*.55, z1-z0, 8, c, (x, y, z0))
    for i in range(1, 6): g.cyl(r*(1.12-.08*i), r*(1.12-.08*i), .22, 8, '#3f2a1a', (x, y, lerp(z0, z1, i/6.5)))
def nest(g, x, z, r=1.1):
    g.lathe([(r*.55, 0), (r, .35), (r*1.1, 1.05)], 8, lambda i, j: '#7a5230' if j % 2 else '#8d6238', (x, 0, z)); g.cyl(r*1.16, r*1.16, .14, 8, '#4a301d', (x, 0, z+1.02))
def shrouds(g, H, x, z, ts, zg, r=.055, rat=9):
    for sg in (-1, 1):
        E = [H.edge(t, zg(t), 1.03, sg) for t in ts]; top = (x, .2*sg, z)
        for e in E: g.beam(top, e, r, '#3a2b1e', 3); g.ico(.16, '#2c2018', e, sub=0)
        for i in range(1, rat+1):
            k = i/(rat+1.5); g.beam(tuple(lerp(e, t, k) for e, t in zip(E[0], top)), tuple(lerp(e, t, k) for e, t in zip(E[-1], top)), .035, '#4a3828', 3)
def flag(g, x, z, L, h, c, c2=None, y=0, swallow=True, sg=1):
    n = 7; P = lambda i, k: (x+sg*L*i/n, y+math.sin(i*1.1)*.28*(i/n+.2), z+(k-.5)*h*(1-.45*i/n)-.05*i)
    if not g.bones: g.bones['Hull'] = (0, 0, 0) # number 0 is everything that is not a flag
    f = 'Flag%d' % sum(k.startswith('Flag') and k.endswith('a') for k in g.bones); on = [f+'a']*3+[f+'b']*3+[f+'c']*2
    for q, i in (('a', 0), ('b', 3), ('c', 6)):
        with g.part(f+q, (x+sg*L*max(0, i-.5)/n, y, z)): pass
    with g.mat(trans=.35):
        for i in range(n):
            for k in (0, 1): g.face([P(i, k/2), P(i+1, k/2), P(i+1, (k+1)/2), P(i, (k+1)/2)], c2 if c2 and k else c, on=[on[i], on[i+1], on[i+1], on[i]])
def lantern(g, x, y, z, s=1., e=14):
    e *= .3
    with g.at(x, y, z, sc=s):
        g.cyl(.24, .3, .1, 6, '#2b2119'); 
        with g.mat(emit=e): g.cyl(.2, .26, .5, 6, '#ffa838', (0, 0, .1))
        for i in range(6): a = i*PI/3; g.beam((.24*math.cos(a), .24*math.sin(a), .08), (.3*math.cos(a), .3*math.sin(a), .62), .03, '#2b2119', 3)
        g.cyl(.38, 0, .34, 6, '#3a2c20', (0, 0, .6))
def barrel(g, x, y, z, s=1, c='#8a5a30'): g.lathe([(.34*s, 0), (.45*s, .35*s), (.45*s, .7*s), (.34*s, 1.05*s)], 8, c, (x, y, z)); g.cyl(.47*s, .47*s, .09*s, 8, '#3a302a', (x, y, z+.3*s)); g.cyl(.47*s, .47*s, .09*s, 8, '#3a302a', (x, y, z+.68*s))
def crate(g, x, y, z, s=1., rz=0, c='#a87a44'):
    with g.at(x, y, z, rz=rz):
        g.box(s, s, s, c)
        for a in (-1, 1):
            for b in (-1, 1): g.box(.12*s, .12*s, 1.03*s, '#6d4a28', (a*s*.47, b*s*.47, 0))
            g.box(1.03*s, .1*s, .12*s, '#6d4a28', (0, a*s*.5, .86*s)); g.box(1.03*s, .1*s, .12*s, '#6d4a28', (0, a*s*.5, .04*s))
def person(g, x, y, z, c='#b5452f', rz=0, s=1., hat=None, pants='#4a3a2e', arm=0):
    with g.at(x, y, z, rz=rz, sc=s):
        for a in (-.14, .14): g.box(.2, .2, .7, pants, (0, a, 0))
        g.box(.36, .56, .75, c, (0, 0, .65), .85); g.box(.38, .58, .1, '#3a2a1c', (0, 0, .78)); g.ico(.24, '#e0a97c', (.02, 0, 1.62), sub=1, jit=.04)
        for sg in (-1, 1): g.beam((0, .32*sg, 1.32), (.3+arm*.2, .4*sg, .95+arm*.7), .09, c); 
        if hat: g.cyl(.36, .3, .07, 7, hat, (0, 0, 1.74)); g.cyl(.2, .15, .2, 7, hat, (0, 0, 1.8))
        else: g.ico(.25, '#4f3220', (-.05, 0, 1.7), sub=0)
def window(g, p, w, h, rz, e=5):
    with g.at(*p, rz=rz):
        g.box(.12, w+.24, h+.24, '#4a2f1b', (0, 0, -.12))
        with g.mat(emit=e): g.box(.16, w, h, '#ffc266')
        g.box(.2, .08, h, '#4a2f1b'); g.box(.2, w, .08, '#4a2f1b', (0, 0, h/2-.04))
def smoke(g, x, y, z, n=7, dx=-1.1, dz=1.5, s=.45, c='#f1ede6'):
    with g.mat(emit=.12):
        for i in range(n): g.ico(s*(1+i*.24)*g.r.uniform(.8, 1.15), c, (x+dx*i+g.r.uniform(-.5, .5)*s, y+g.r.uniform(-.6, .6)*s, z+dz*i+g.r.uniform(-.3, .3)*s), (1.1, 1, .85), .16, 1, '#b9b4b4')
def fire(g, x, y, z, s=1.):
    with g.at(x, y, z, sc=s):
        for r, h, c, e, a in ((.58, 1.0, '#ff8412', .75, 0), (.44, 1.35, '#ffa51e', .95, .5), (.27, 1.65, '#ffd84f', 1.2, 1.)):
            with g.mat(emit=e): g.lathe([(r*.7, 0), (r, .28*h), (r*.55, .62*h), (.02, h)], 6, c, rot=a)
        for i in range(5):
            with g.mat(emit=12): g.ico(.06, '#ffa03a', (g.r.uniform(-.6, .4), g.r.uniform(-.4, .4), 1.2+i*.35), sub=0)

def hearthbearer(seed=2):
    """Round-bellied settler carrack that carries the first hearth fire on its poop deck."""
    g = Geo(seed); g.part('Hull').__enter__(); K = lambda t: -2.7+3.2*max(0, (t-.72)/.28)**2.2+1.2*max(0, (.18-t)/.18)**2; G = lambda t: 2.5+1.5*max(0, (.45-t)/.45)**1.8+2.1*max(0, (t-.55)/.45)**1.9
    W = lambda t: (lerp(.66, 1, math.sin(PI/2*clamp(t/.45))) if t < .45 else 1) if t < .56 else max(.035, max(0,1-((t-.56)/.44)**2.3)**.8)
    H = Hull(30, 4.9, K, G, W, 3.2, 1.4); wood = ['#3a2a22', '#4a3226', '#6e4526', '#8f5d31', '#a56d3a', '#4b2f1c', '#b47a42', '#9a6536', '#b9382c']
    H.shell(g, wood); Dk = lambda t: G(t)-1.25; dc = ['#c79a62', '#b98a52', '#d0a56e']; H.deck(g, .02, .97, Dk, dc)
    H.wall(g, 0, .97, lambda t: G(t)-1.3, lambda t: G(t)+.02, '#8a5a30', 18, inner=True, k0=.97, rail='#e2b65a', rr=.13)
    # stern castle, two storeys
    a1 = lambda t: G(t)+2.3; a2 = lambda t: G(t)+3.25; H.wall(g, 0, .32, G, a1, lambda i: '#9a6536' if i % 2 else '#a8713c', 8, 1.05); H.deck(g, 0, .32, a1, dc, .99, 5)
    H.wall(g, 0, .32, a1, a2, '#b9382c', 8, 1.1, k0=1.05, rail='#e2b65a'); b1 = lambda t: a1(t)+2.; b2 = lambda t: a1(t)+2.9
    H.wall(g, 0, .15, a1, b1, '#8f5d31', 4, 1.12, k0=1.05); H.deck(g, 0, .15, b1, dc, 1.05, 3); H.wall(g, 0, .15, b1, b2, '#e9dcc0', 4, 1.16, k0=1.12, rail='#e2b65a')
    for t, z0, z1, k, c, sgn in ((.32, Dk, a1, 1.0, '#8f5d31', 1), (.15, a1, b1, 1.05, '#a8713c', 1), (0, G, a1, 1.03, '#a8713c', -1), (0, a1, b1, 1.07, '#b9382c', -1), (0, b1, b2, 1.13, '#e9dcc0', -1)):
        p, q = H.edge(t, z0(t), k), H.edge(t, z1(t), k*1.03); n = 6
        for i in range(n): u0, u1 = 2*i/n-1, 2*(i+1)/n-1; g.face([(p[0], p[1]*u0, p[2]), (p[0], p[1]*u1, p[2]), (q[0], q[1]*u1, q[2]), (q[0], q[1]*u0, q[2])], c, .1)
        g.beam((q[0]+.05*sgn, -q[1], q[2]), (q[0]+.05*sgn, q[1], q[2]), .14, '#e2b65a')
    xs = H.edge(0, G(0)+.7)[0]
    for y in (-2.1, -.7, .7, 2.1): window(g, (xs-.1, y, G(0)+.75), .85, 1.0, 0)
    for y in (-1.3, 0, 1.3): window(g, (xs-.35, y, a1(0)+.5), .8, .95, 0)
    for sg in (-1, 1):
        for t in (.07, .15, .23): e = H.edge(t, G(t)+.75, 1.03, sg); window(g, e, .8, .8, PI/2-.12*sg)
        for t in (.4, .47, .54, .61, .68): e = H.p(t, .72, sg); g.box(.8, .16, .62, '#4b2f1c', (e[0], e[1], e[2]-.3)); g.box(.55, .22, .4, '#e2b65a', (e[0], e[1], e[2]-.19))
        for t in (.36, .5, .64, .76): # round settler shields along the rail
            e = H.edge(t, G(t)-.35, 1.03, sg)
            with g.at(*e, rx=-PI/2*sg): g.cyl(.55, .55, .14, 9, '#5d3c22'); g.cyl(.46, .4, .22, 9, ('#b9382c', '#e9dcc0')[int(t*25) % 2]); g.ico(.16, '#e2b65a', (0, 0, .2), sub=0)
    # rudder
    g.box(1.3, .22, 5., '#5a3a24', (H.x(0, 0)-1.0, 0, -2.2))
    # forecastle
    f0 = lambda t: G(t)+1.45; f1 = lambda t: G(t)+2.35; H.wall(g, .79, .965, G, f0, '#a8713c', 6, 1.12); H.deck(g, .79, .965, f0, dc, 1.08, 4); H.wall(g, .79, .965, f0, f1, '#b9382c', 6, 1.22, k0=1.12, rail='#e2b65a')
    p, q = H.edge(.79, Dk(.79)), H.edge(.79, f0(.79), 1.12); g.face([(p[0], -p[1], p[2]), (p[0], p[1], p[2]), (q[0], q[1], q[2]), (q[0], -q[1], q[2])], '#8f5d31')
    for z0, z1, k0, k1, c in ((G, f0, 1., 1.12, '#a8713c'), (f0, f1, 1.12, 1.22, '#b9382c')):
        p, q = H.edge(.965, z0(.965), k0), H.edge(.965, z1(.965), k1); g.face([(p[0], -p[1], p[2]), (p[0], p[1], p[2]), (q[0], q[1], q[2]), (q[0], -q[1], q[2])], c); g.beam((q[0], -q[1], q[2]), q, .14, '#e2b65a')
    tip = H.edge(1, G(1)); g.beam((tip[0]-3, 0, tip[2]+.9), (tip[0]+7, 0, tip[2]+4.2), .3, '#6d4a2c', 7, .16)
    # figurehead: hearth keeper raising a lantern
    with g.at(H.x(1, tip[2]-1.5)+.1, 0, tip[2]-1.5, ry=.5):
        with g.mat(metal=.7): g.lathe([(.5, -.4), (.62, .3), (.4, 1.2), (.46, 1.7), (.2, 2.0)], 7, '#e2b65a'); g.ico(.36, '#e8c272', (0, 0, 2.3)); g.beam((.1, .3, 1.7), (1.1, .1, 2.1), .13, '#e2b65a'); g.beam((.1, -.3, 1.7), (1.1, -.1, 2.1), .13, '#e2b65a')
        lantern(g, 1.2, 0, 1.75, 1.2, 20)
    # masts and sails
    cream, red = '#f3e6c8', '#c23b2c'; X = lambda t: -15+30*t; mz, mm, mf = X(.17), X(.5), X(.83)
    mast(g, mm, Dk(.5), 27.5, .52); mast(g, mf, f0(.83)-1, 21.5, .4); mast(g, mz, b1(.1)-1, 19.5, .34); st = lambda u, v: red if int(u*6) in (0, 5) else cream
    em = [(HEARTH, '#7a3a24', 1.75, (0, -.1)), (FLAME, red, 1.75, (0, -.1)), (INNER, '#f2a63b', 1.75, (0, -.1))]
    sail(g, mm+.55, 18.6, 11.5, 14, 11.2, 3.6, st, yaw=-.3, emblem=em); sail(g, mm+.45, 25.6, 7.4, 10.6, 6.0, 2., st, 10, 6, -.3)
    sail(g, mf+.45, 14.9, 8.4, 9.8, 6.4, 2.5, lambda u, v: red if int(u*5) in (0, 4) else cream, 10, 7, -.34); sail(g, mf+.4, 20., 5.6, 7.8, 4.3, 1.4, lambda u, v: cream, 8, 5, -.34)
    nest(g, mm, 19.2, 1.25); nest(g, mf, 15.5, .95)
    # lateen mizzen
    A, B2, C = Vector((mz+4.2, .3, 9.6)), Vector((mz-4.4, .3, 19)), Vector((mz-5.6, .3, 10.6)); n = 8
    def lat(i, j): u, w = i/n, j/n; q = A*(1-u)+(B2*(1-w)+C*w)*u; return (q.x, q.y+1.5*math.sin(PI*u)*math.sin(PI*clamp(w*.9+.05)), q.z)
    with g.mat(trans=.4):
        for i in range(n):
            for j in range(n): g.face([lat(i, j), lat(i+1, j), lat(i+1, j+1)], cream if i % 4 else red, .04); g.face([lat(i, j), lat(i+1, j+1), lat(i, j+1)], cream if i % 4 else red, .04)
    g.beam(A+(A-B2)*.06, B2+(B2-A)*.08, .16, '#5a3a22', 6)
    shrouds(g, H, mm, 19, (.40, .435, .47, .505), G); shrouds(g, H, mf, 15.2, (.74, .765, .79), G, rat=7); shrouds(g, H, mz, 14.5, (.06, .09, .12), b2, rat=5)
    for a, b in (((mm, 0, 25.8), (mf, 0, 20.5)), ((mf, 0, 20.6), (tip[0]+6.6, 0, tip[2]+4.1)), ((mm, 0, 19), (mf, 0, 9)), ((mz, 0, 19), (mm, 0, 19.4)), ((mf, 0, 15), (tip[0]+3, 0, tip[2]+2.9))): g.beam(a, b, .06, '#3a2b1e', 3)
    flag(g, mm, 28.1, 5.2, 1.3, red, '#f2a63b'); flag(g, mf, 22, 3.6, .95, red, '#f2a63b'); flag(g, mz, 20, 3., .85, red, '#f2a63b')
    # the hearth: stone ring and iron basket on the poop
    hx, hz = X(.055), b1(.06)
    g.lathe([(1.15, 0), (1.2, .35), (.95, .5)], 9, lambda i, j: ('#8c8680', '#a39c94', '#77716c')[j % 3], (hx, 0, hz)); g.lathe([(.5, .4), (.85, .8), (.95, 1.3)], 8, '#2b2624', (hx, 0, hz)); fire(g, hx, 0, hz+1., 1.5); smoke(g, hx-.7, 0, hz+4., 13, -.95, .72, .5)
    for sg in (-1, 1): e = H.edge(0, b2(0), 1.16, sg); g.beam(e, (e[0]-.5, e[1], e[2]+.9), .08, '#2b2119'); lantern(g, e[0]-.5, e[1], e[2]+.9, 1.35)
    # everything needed to found a town
    D = Dk(.42)
    for q in ((-1.7, 2.6, 1.3, .2), (-.3, 2.7, 1.1, .5), (-1.2, 2.6, .9, .9), (3.2, -2.5, 1.35, .1), (4.7, -2.3, 1.1, .6)): crate(g, X(.5)+q[0], q[1], D+(1.3 if q[2] == .9 else 0), q[2], q[3])
    for x, y in ((2.6, 2.7), (3.5, 2.9), (3., 1.9), (-3, -2.8), (-3.9, -2.6), (-2.1, -3)): barrel(g, mm+x, y, D, 1.05)
    for i in range(6): g.beam((mm-3.4, -1.1+.36*(i % 3), D+.2+.33*(i//3)), (mm+4.6, -1.1+.36*(i % 3), D+.2+.33*(i//3)), .18, '#b07c44', 6)
    for x, y in ((5.6, 1.4), (6.4, .4)): barrel(g, mm+x, y, D+.1, .9, '#7a5a38'); g.ico(.75, '#6fa03c', (mm+x, y, D+1.9), sub=1, shade='#3f7030')
    for a in ((X(.27), 1.2, a1(.27), '#2f5d8a', '#3a2a1c', 0), (X(.24), -1.2, a1(.24), '#b9382c', None, .3), (mm+1.2, .6, D, '#5d7a3a', None, 2), (mm-2.2, .5, D, '#c79a3a', None, -.6), (X(.9), 0, f0(.9), '#8a4a2a', '#5a3a22', 0), (X(.1), 1.6, b1(.1), '#6a4a7a', None, 2.6), (mm+6.6, -1.4, D+.2, '#a84a3a', None, 1)): person(g, a[0], a[1], a[2], a[3], a[5], 1.05, a[4], arm=1 if a[4] else 0)
    person(g, mm, 0, 19.35, '#2f5d8a', 0, .95, arm=1.5)
    e = H.p(.9, .8, 1)
    for sg in (-1, 1): g.beam((e[0], e[1]*sg+.25*sg, e[2]+.6), (e[0], e[1]*sg+.25*sg, e[2]-1.5), .12, '#2b2a2c'); g.beam((e[0]-.8, e[1]*sg+.25*sg, e[2]-1.1), (e[0]+.8, e[1]*sg+.25*sg, e[2]-1.1), .13, '#2b2a2c'); g.box(.9, .25, .2, '#6d4a2c', (e[0], e[1]*sg+.25*sg, e[2]+.4))
    return g

def dominion(seed=5):
    """Long royal war galley: oars, bronze ram, gilded lion prow, bolt thrower."""
    g = Geo(seed); K = lambda t: -1.7+.5*max(0, (t-.8)/.2)**2+2.2*max(0, (.16-t)/.16)**2; G = lambda t: 2.3+3.*max(0, (.2-t)/.2)**1.7+1.8*max(0, (t-.72)/.28)**2.
    W = lambda t: lerp(.24, 1, math.sin(PI/2*clamp(t/.36))) if t < .36 else 1 if t < .58 else max(.04, max(0,1-((t-.58)/.42)**2.1)**.85)
    H = Hull(44, 4., K, G, W, 2.6, 3.2, .02); navy, gold, tl = '#1f3a5f', '#e0aa3e', '#2a6f86'; H.shell(g, ['#26201f', '#2f2624', '#3a2c26', '#1a2f4d', navy, '#26476f', gold, navy], 30)
    Dk = lambda t: G(t)-.95; dc = ['#a87a4a', '#9a6c3e', '#b58957']; H.deck(g, .03, .97, Dk, dc, .94, 16); H.wall(g, 0, .97, lambda t: G(t)-1., lambda t: G(t)+.02, navy, 22, k0=.98, rail=gold, rr=.14)
    # outrigger, oars, shields
    for sg in (-1, 1):
        n = 24
        for i in range(n):
            a, b = lerp(.24, .76, i/n), lerp(.24, .76, (i+1)/n); p, q = H.edge(a, 1.55, 1.0, sg), H.edge(b, 1.55, 1.0, sg); P = lambda e, o, z: (e[0], e[1]+o*sg, z)
            g.face([P(p, 0, 2.15), P(q, 0, 2.15), P(q, 1.0, 2.0), P(p, 1.0, 2.0)], '#8a6238'); g.face([P(p, 1., 2.), P(q, 1., 2.), P(q, .95, 1.5), P(p, .95, 1.5)], gold if i % 2 else navy); g.face([P(p, 0, .9), P(q, 0, .9), P(q, .95, 1.5), P(p, .95, 1.5)], '#3a2c26')
        for i in range(17):
            t = lerp(.255, .745, i/16); e = H.edge(t, 1.7, 1, sg); ph = -.9+.12*math.sin(i*.5); a = (e[0], e[1]+.9*sg, 1.72); b = (e[0]+ph*1.6, e[1]+7.4*sg, -.35); g.beam(a, b, .1, '#c79a62', 5); d = (Vector(b)-Vector(a)).normalized(); c0 = Vector(b)-d*.4; c1 = Vector(b)+d*1.5; w = Vector((.32, 0, .05))
            g.face([c0-w*.4, c1-w, c1+w, c0+w*.4], '#b9382c')
            if i % 2 == 0:
                s2 = H.edge(t, G(t)-.1, 1.03, sg)
                with g.at(*s2, rx=-PI/2*sg): g.cyl(.62, .62, .12, 8, gold); g.cyl(.52, .44, .22, 8, (tl, '#b9382c')[i//2 % 2]); g.ico(.18, gold, (0, 0, .22), sub=0)
    # ram and lion prow
    bx = H.x(1, 0)
    with g.at(bx-3.4, 0, -.35, ry=PI/2):
        with g.mat(metal=.9): g.lathe([(.95, 0), (.72, 1.8), (.55, 3.1), (.8, 3.3), (.72, 3.7), (.04, 5.2)], 6, '#cf9040', rot=PI/6)
    tip = H.edge(1, G(1)); N = [(tip[0]-2.2, tip[2]-1.7), (tip[0]-.5, tip[2]-.2), (tip[0]+.3, tip[2]+1.3), (tip[0]+.6, tip[2]+2.6)]; Rr = [.7, .95, 1.05, 1.1]
    with g.mat(metal=.55):
        g.loft([[(x+r*.9*math.cos(2*PI*i/8), r*.8*math.sin(2*PI*i/8), z+r*.35*math.cos(2*PI*i/8)*-1) for i in range(8)] for (x, z), r in zip(N, Rr)], lambda i, j: gold if i % 2 else '#c78f30', cap1=True)
        hx, hz = tip[0]+1.2, tip[2]+3.9
        for ring, (rad, n, back, out, c) in enumerate(((1.15, 14, -.9, 2.5, '#9c5518'), (.98, 12, -.35, 2.0, '#c47a22'), (.8, 10, .15, 1.5, '#dd9a34'))):
            for i in range(n):
                q = 2*PI*(i+ring*.5)/n; k = 1.18 if math.sin(q) < -.3 else 1; g.beam((hx+back+.35, rad*.8*math.cos(q), hz+rad*.8*math.sin(q)), (hx+back-.35, out*.82*math.cos(q), hz+out*.86*k*math.sin(q)), .5, c, 4, .04)
        g.ico(1.12, '#efc05c', (hx+.25, 0, hz), (.95, .9, 1), .03); g.box(1.15, 1.0, .75, '#f6d27c', (hx+1.15, 0, hz-.62), .82); g.box(.95, .8, .22, '#c78f30', (hx+1.05, 0, hz-.95)); g.box(.24, .5, .28, '#5a2a1a', (hx+1.62, 0, hz-.08)); g.box(1.1, .42, .3, '#f6d27c', (hx+.95, 0, hz+.12), .7)
        for sg in (-1, 1): g.beam((hx, .62*sg, hz+.75), (hx-.05, .98*sg, hz+1.4), .34, '#efc05c', 5, .12); g.beam((hx+1.25, .5*sg, hz-.72), (hx+1.35, .5*sg, hz-1.2), .1, '#fff3d8', 4, .02)
    for sg in (-1, 1):
        with g.mat(emit=5): g.box(.12, .3, .2, '#ff9a2a', (hx+1.16, .47*sg, hz+.2))
        e = H.p(.945, .66, sg)
        with g.at(e[0], e[1], e[2], rz=-.42*sg, rx=-PI/2*sg): g.cyl(.62, .62, .1, 10, '#f3e6c8'); g.cyl(.32, .3, .16, 8, '#b9382c'); g.cyl(.14, .12, .2, 6, '#1a1414')
    # curled stern
    s0 = H.edge(0, G(0)); Q = [(s0[0]+.8, s0[2]-1.6), (s0[0]-.7, s0[2]+.6), (s0[0]-1.2, s0[2]+2.8), (s0[0]-.4, s0[2]+4.9), (s0[0]+1.4, s0[2]+5.9), (s0[0]+2.7, s0[2]+5.2)]
    for k in range(3):
        y = (k-1)*.55
        for i in range(5): g.beam((Q[i][0]+abs(k-1)*.25, y*(1+i*.18), Q[i][1]), (Q[i+1][0]+abs(k-1)*.25, y*(1.18+i*.18), Q[i+1][1]), .4-.05*i, gold if k == 1 else navy, 5, .35-.05*i)
    # royal canopy
    cz = Dk(.13); cx = -22+44*.17
    for x in (-2.6, 0, 2.6):
        for sg in (-1, 1): g.beam((cx+x, 2.1*sg, cz-.3), (cx+x, 2.1*sg, cz+3.), .1, gold, 6)
        n = 8
    ar = lambda i, x: (x, 2.35*math.cos(PI*i/8), cz+2.9+1.5*math.sin(PI*i/8))
    with g.mat(trans=.3):
        for k in range(6):
            for i in range(8): x0, x1 = cx-3+k, cx-2+k; g.face([ar(i, x0), ar(i, x1), ar(i+1, x1), ar(i+1, x0)], '#a92f2a' if k % 2 else '#8c2326')
            for sg in (-1, 1): x0 = cx-3+k; g.face([(x0, 2.35*sg, cz+2.95), (x0+1, 2.35*sg, cz+2.95), (x0+.5, 2.4*sg, cz+2.35)], gold)
    g.box(1.1, 1.3, .8, '#6a2a22', (cx-.8, 0, cz)); g.box(.3, 1.4, 2.1, gold, (cx-1.4, 0, cz)); person(g, cx+.9, 0, cz, '#5b2a78', 0, 1.15, None, '#2a2030'); 
    with g.mat(metal=.8): g.cyl(.26, .32, .22, 7, gold, (cx+.9, 0, cz+2.05))
    # masts, sails
    X = lambda t: -22+44*t; mm, mf = X(.46), X(.74); mast(g, mm, Dk(.46), 25.5, .5, c='#5a3f2a'); mast(g, mf, Dk(.74), 19.5, .38, c='#5a3f2a')
    ch = lambda u, v: gold if v > .93 or v < .06 else (navy if int(u*7) % 2 == 0 else '#27507c'); em = [(SUNR, gold, 2.35, (0, .2)), (DISC, '#a92f2a', 2.35, (0, .2)), (CROWN, '#f4cf74', 2.35, (0, .2))]
    sail(g, mm+.5, 22.6, 13.5, 16, 14.6, 4.2, ch, 14, 12, -.12, em, .1); sail(g, mf+.4, 17.4, 8.2, 10., 8.6, 2.7, ch, 10, 8, -.16, [(SUNR, gold, 1.35, (0, .1)), (DISC, '#a92f2a', 1.35, (0, .1))], .1)
    nest(g, mm, 23.1, 1.1); shrouds(g, H, mm, 22.5, (.35, .385, .42), G); shrouds(g, H, mf, 17.2, (.66, .685, .71), G, rat=7)
    for a, b in (((mm, 0, 25), (mf, 0, 19)), ((mf, 0, 19), (tip[0], 0, tip[2]+1.5)), ((mm, 0, 25), (s0[0]+1, 0, s0[2]+5.2))): g.beam(a, b, .06, '#2a211a', 3)
    flag(g, mm, 26.1, 6.5, 1.5, '#a92f2a', gold); flag(g, mf, 20, 4.2, 1.1, '#a92f2a', gold)
    # bolt thrower on a turning base
    bz = Dk(.86); x = X(.855); g.cyl(1.25, 1.1, .5, 8, '#5d3c22', (x, 0, bz)); g.beam((x-1.4, 0, bz+1.2), (x+2., 0, bz+1.75), .2, '#7a5230', 4); g.beam((x, 0, bz+.4), (x, 0, bz+1.4), .24, '#3a2a1c')
    for sg in (-1, 1): g.beam((x+1.4, .15*sg, bz+1.65), (x+.6, 1.9*sg, bz+1.6), .16, gold, 4, .08); g.beam((x+.6, 1.9*sg, bz+1.6), (x-1., 0, bz+1.4), .04, '#e8dcc0', 3)
    g.beam((x-1., 0, bz+1.5), (x+2.7, 0, bz+2.1), .08, '#d8d0c0'); g.beam((x+2.6, 0, bz+2.08), (x+3.2, 0, bz+2.18), .2, '#b8bcc4', 4, .01)
    D = Dk(.5)
    for i, t in enumerate((.3, .36, .42, .52, .58, .64)):
        for sg in (-1, 1): p = X(t); person(g, p, 1.9*sg, Dk(t), (tl, '#a92f2a')[i % 2], .1*i, 1.1, '#9aa3ad'); g.beam((p+.35, 1.9*sg+.45, Dk(t)), (p+.35, 1.9*sg+.45, Dk(t)+3.4), .05, '#8a6238', 4); g.beam((p+.35, 1.9*sg+.45, Dk(t)+3.4), (p+.35, 1.9*sg+.45, Dk(t)+3.9), .12, '#c8ccd2', 4, .01)
    person(g, X(.82), .9, Dk(.82), tl, 0, 1.1, '#9aa3ad', arm=1)
    for t in (.03, .94):
        for sg in (-1, 1): e = H.edge(t, G(t), 1, sg); g.beam(e, (e[0], e[1], e[2]+.7), .07, gold); lantern(g, e[0], e[1], e[2]+.7, 1.3, 20)
    lantern(g, cx+2.6, 0, cz+2.9, 1.2, 24)
    return g
