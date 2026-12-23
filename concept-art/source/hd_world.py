"""Islands, vegetation, buildings and myth props."""
from hd_kit import *
from hd_ships import lantern, person, barrel, crate, smoke, fire, flag

# ---------- terrain ----------
def island(x, y, cx, cy, rx, ry, seed, mount=300, low=20, cliff=26, cliffbias=0., rot=0, coast=.34, bays=(), power=1.35, inner=.22, scale=1.):
    dx, dy = x-cx, y-cy; c, s = math.cos(rot), math.sin(rot); u, v = (dx*c+dy*s)/rx, (-dx*s+dy*c)/ry; r = min(rx, ry); q = r/600*scale
    m = 1-np.hypot(u+.18*fbm(x/(900*q), y/(900*q), 3, seed+1), v+.18*fbm(x/(900*q), y/(900*q), 3, seed+2))+coast*fbm(x/(330*q), y/(330*q), 5, seed)
    for bx, by, br, bd in bays: m = m-bd*np.exp(-((x-bx)**2+(y-by)**2)/br**2)
    lw = low*(.45+.75*smooth(0, .3, m)+.6*fbm(x/(190*q), y/(190*q), 4, seed+3)*smooth(.04, .25, m)); beach = m*r*.13
    k = 6.; h = np.where(m > 0, -np.log(np.exp(-np.clip(beach, 0, 200)/k)+np.exp(-np.clip(lw, 0, 400)/k))*k+k*math.log(2)*np.exp(-np.clip(beach, 0, 200)/k), m*r*.11)
    cl = smooth(.0, .22, noise(x/(260*q), y/(260*q), seed+9)+cliffbias); h = h+cl*cliff*smooth(.012, .04, m)
    mm = smooth(inner, inner+.42, m+.12*fbm(x/(300*q), y/(300*q), 3, seed+5)); R = ridged(x/(520*q), y/(520*q), 5, seed+7); return h+mm*(R**power)*mount*1.15+mm*mount*.12, m
def terrace(h, step, amt, start=6.):
    t = h/step; f = np.floor(t); g = (f+smooth(.55, .95, t-f))*step; return np.where(h > start, lerp(h, g, amt*smooth(start, start*2.5, h)), h)
def pad(h, x, y, px, py, r, z, soft=1.7): return lerp(h, z, 1-smooth(r, r*soft, np.hypot(x-px, y-py)))
PAL = dict(green=dict(sand='#ecd6a0', lo=('#86b84a', '#9cc654', '#6fa53f'), hi='#5f8f42', rock=('#94897c', '#7d746c', '#a89c8c'), snow=230, snowc='#f6fafc'),
    snow=dict(sand='#cfd6d8', lo=('#e8f0f4', '#f4f8fa', '#d5e4ec'), hi='#ffffff', rock=('#7c8796', '#687384', '#8f9aa8'), snow=40, snowc='#fbfdff'),
    desert=dict(sand='#f2dca4', lo=('#e8c37a', '#efcf8a', '#dcae62'), hi='#d99a58', rock=('#c9824e', '#b56c40', '#d99a62'), snow=1e9, snowc='#ffffff'),
    volcano=dict(sand='#4f4a4c', lo=('#5f7a48', '#6e8650', '#54684a'), hi='#5a5054', rock=('#4a4248', '#3c363e', '#5c5056'), snow=1e9, snowc='#ffffff'),
    myth=dict(sand='#e6d3b0', lo=('#5fae7a', '#74bd80', '#4c9a72'), hi='#4a8a72', rock=('#8d8fa0', '#777a8f', '#a3a2b0'), snow=1e9, snowc='#ffffff'))
def terrain(name, h, x0, x1, y0, y1, cell, pal='green', seed=1, paint_fn=None, zmin=-9.):
    rng = np.random.default_rng(seed); nx, ny = int((x1-x0)/cell)+1, int((y1-y0)/cell)+1; X, Y = np.meshgrid(np.linspace(x0, x1, nx), np.linspace(y0, y1, ny)); X = X+(rng.random(X.shape)-.5)*cell*.62; Y = Y+(rng.random(Y.shape)-.5)*cell*.62; Z = h(X, Y)
    ids = np.arange(nx*ny).reshape(ny, nx); a, b, c, d = ids[:-1, :-1].ravel(), ids[:-1, 1:].ravel(), ids[1:, 1:].ravel(), ids[1:, :-1].ravel(); z = Z.ravel(); alt = np.abs(z[a]-z[c]) < np.abs(z[b]-z[d])
    T = np.concatenate([np.where(alt[:, None], np.c_[a, b, c], np.c_[a, b, d]), np.where(alt[:, None], np.c_[a, c, d], np.c_[b, c, d])]); V = np.c_[X.ravel(), Y.ravel(), z]; T = T[V[T][:, :, 2].max(1) > zmin]
    P = V[T]; C = P.mean(1); n = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); nz = np.abs(n[:, 2])/np.maximum(np.linalg.norm(n, axis=1), 1e-9); x, y, zc = C.T; m = len(T); p = PAL[pal]; r = rng.random(m); A = lambda c: np.array(col(c))[None]; W = lambda f: f[:, None]
    g1 = smooth(-.25, .3, fbm(x/70, y/70, 3, 11)); g2 = smooth(.0, .4, fbm(x/35, y/35, 2, 23)); gc = A(p['lo'][0])*(1-W(g1))+A(p['lo'][1])*W(g1); gc = gc*(1-W(g2)*.6)+A(p['lo'][2])*W(g2)*.6; hk = smooth(60, 170, zc); gc = gc*(1-W(hk))+A(p['hi'])*W(hk)
    rk = A(p['rock'][0])*W(r < .4)+A(p['rock'][1])*W((r >= .4)&(r < .7))+A(p['rock'][2])*W(r >= .7); band = .9+.14*(np.sin(zc*.42+noise(x/40, y/40, 3)*2) > 0); rk = rk*W(band)
    rs = smooth(.80, .70, nz) if False else 1-smooth(.68, .80, nz); c = gc*(1-W(rs))+rk*W(rs); sn = smooth(p['snow'], p['snow']+40, zc+40*fbm(x/60, y/60, 3, 5))*smooth(.42, .6, nz); c = c*(1-W(sn))+A(p['snowc'])*W(sn)
    sd = (1-smooth(1.9, 3.1, zc+1.2*noise(x/20, y/20, 8)))*smooth(.6, .75, nz); c = c*(1-W(sd))+A(p['sand'])*W(sd); ex = np.zeros((m, 3), 'f')
    if paint_fn: c, ex = paint_fn(x, y, zc, nz, c, ex, r)
    c = c*W(.93+.14*rng.random(m)); return tri_mesh(name, V, T, c, paint(), ex)
def slope(h, x, y, e=3.): return np.hypot(h(x+e, y)-h(x-e, y), h(x, y+e)-h(x, y-e))/(2*e)
def scatter(h, box, n, dens, gap, seed=1, zr=(3.5, 150), smax=.75, avoid=()):
    rng = np.random.default_rng(seed); x, y = rng.uniform(box[0], box[1], n), rng.uniform(box[2], box[3], n); z = h(x, y); k = (z > zr[0])&(z < zr[1]); x, y, z = x[k], y[k], z[k]; k = (slope(h, x, y) < smax)&(rng.random(len(x)) < dens(x, y, z))
    for ax, ay, ar in avoid: k &= np.hypot(x-ax, y-ay) > ar
    out, grid = [], {}
    for a, b, c in zip(x[k], y[k], z[k]):
        i, j = int(a//gap), int(b//gap)
        if any((a-q[0])**2+(b-q[1])**2 < gap*gap for di in (-1, 0, 1) for dj in (-1, 0, 1) for q in grid.get((i+di, j+dj), ())): continue
        grid.setdefault((i, j), []).append((a, b)); out.append((a, b, c))
    return out
def plant(pts, protos, rng, s=(.8, 1.3), sink=.3):
    for x, y, z in pts: inst(rng.choice(protos), x, y, z-sink, rng.uniform(0, 6.28), rng.uniform(*s), (rng.uniform(-.05, .05), rng.uniform(-.05, .05)))

# ---------- vegetation ----------
def pine(seed, c='#3f7f4a', snow=False):
    g = Geo(seed, .08); g.cyl(.45, .35, 2.4, 5, '#6b4a30'); r = g.r; z = 1.7; R = 2.9
    for i in range(4):
        cc = cmix(c, '#a8cf6a', i*.09) if not snow else cmix(c, '#ffffff', .35+i*.18); n = 7; ro = r.random()*6
        g.lathe([(R, z), (R*.42, z+1.9), (.03 if i == 3 else R*.3, z+(3.3 if i == 3 else 2.3))], n, cc, rot=ro); z += 1.95; R *= .77
    return g.obj('Pine', False)
def leafy(seed, c='#6fae3e', dark='#3f7a35', trunk='#7a5638'):
    g = Geo(seed, .06); r = g.r; g.cyl(.5, .3, 4, 6, trunk); g.beam((0, 0, 2.6), (1.2, .5, 4.4), .2, trunk); g.ico(2.7, c, (0, 0, 5.8), (1.1, 1.05, .95), .13, 1, dark)
    for i in range(3): a = i*2.1+r.random(); g.ico(r.uniform(1.4, 1.9), c, (1.7*math.cos(a), 1.7*math.sin(a), 4.9+r.random()*1.4), (1.1, 1.1, .85), .14, 1, dark)
    return g.obj('Leafy', False)
def cypress(seed, c='#3d7348'):
    g = Geo(seed); g.cyl(.3, .25, 1.4, 5, '#6b4a30'); g.lathe([(.7, 1), (1.25, 3), (1.05, 6), (.6, 9), (.02, 11.5)], 7, lambda i, j: cmix(c, '#8ab860', i*.08)); return g.obj('Cypress', False)
def palm(seed):
    g = Geo(seed); r = g.r; p = Vector((0, 0, 0)); d = Vector((r.uniform(.1, .3), r.uniform(-.2, .2), 1)); 
    for i in range(6): q = p+d*1.35; g.beam(p, q, .42-.03*i, '#a07a50' if i % 2 else '#8c6842', 6, .3-.02*i); p = q; d.x *= .75; d.y *= .75
    for i in range(9):
        a = 2*PI*i/9+r.random()*.3; u = Vector((math.cos(a), math.sin(a), 0)); w = Vector((-u.y, u.x, 0)); L = r.uniform(3.4, 4.3); P = [p+u*L*t+Vector((0, 0, 1.3*math.sin(t*2.6)-1.9*t*t)) for t in (0, .33, .66, 1)]; Wd = (.2, .85, .7, .05)
        for k in range(3):
            for sg in (-1, 1): e = Vector((0, 0, -.3)); g.face([P[k], P[k+1], P[k+1]+w*sg*Wd[k+1]+e, P[k]+w*sg*Wd[k]+e], '#5fa044' if sg > 0 else '#7bb84e')
    for i in range(3): g.ico(.3, '#6d4a2c', p+Vector((.35*math.cos(i*2.1), .35*math.sin(i*2.1), -.35)), sub=0)
    return g.obj('Palm', False)
def rock(seed, c='#978c80'): g = Geo(seed, .1); g.ico(1.6, c, (0, 0, .4), (1.2, 1, .8), .3, 1); g.ico(.8, c, (1.6, .5, .1), (1, 1, .8), .3, 1); return g.obj('Rock', False)
def bush(seed, c='#7fb648', fl=None):
    g = Geo(seed, .06); g.ico(.9, c, (0, 0, .5), (1.2, 1, .8), .15, 1, '#4f8a3a'); g.ico(.6, c, (.9, .3, .35), (1, 1, .8), .15, 1, '#4f8a3a')
    if fl:
        for i in range(7): g.ico(.14, fl, (g.r.uniform(-.8, 1.2), g.r.uniform(-.7, .7), g.r.uniform(.8, 1.2)), sub=0)
    return g.obj('Bush', False)

# ---------- buildings ----------
RED, TEAL, STRAW = '#c8583a', '#3f7f94', '#d9b25a'
def house(seed, roof=RED, w=8, d=6.5, floors=2, chim=True, e=1.6):
    g = Geo(seed, .06); r = g.r; tim = '#5d3f28'; wall = r.choice(('#f1e3c6', '#ead6b0', '#f5ead4')); g.box(w+.4, d+.4, 1.2, '#9a9288', (0, 0, -.7)); z = .5; g.box(w, d, 2.6, '#b5aa9a' if floors > 1 else wall, (0, 0, z)); z += 2.6; ww, dd = w, d
    if floors > 1:
        ww, dd = w+.7, d+.7; g.box(ww, dd, 2.5, wall, (0, 0, z)); g.box(ww+.15, dd+.15, .28, tim, (0, 0, z-.05)); g.box(ww+.15, dd+.15, .24, tim, (0, 0, z+2.3))
        for sx in (-1, -.33, .33, 1):
            for sy in (-1, 1): g.box(.26, .2, 2.4, tim, (sx*(ww/2-.1), sy*dd/2, z))
        for sg in (-1, 1):
            for a in (-1, 1): g.beam((a*ww*.33, sg*(dd/2+.03), z+.2), (a*ww*.48, sg*(dd/2+.03), z+2.2), .1, tim)
        z += 2.5
    h = dd*.62; g.gable(ww, dd, h, roof, (0, 0, z), .7, wall, .28)
    for sg in (-1, 1):
        g.beam((sg*(ww/2+.05), 0, z), (sg*(ww/2+.05), 0, z+h*.85), .12, tim); g.beam((sg*(ww/2+.05), -dd/2, z+.05), (sg*(ww/2+.05), dd/2, z+.05), .14, tim)
        with g.mat(emit=e):
            for x in (-.3, .3): g.box(.8, .12, .95, '#ffc56a', (x*w, sg*(d/2+.03 if floors < 2 else dd/2+.03), 1.3 if floors < 2 else 3.8))
            g.box(.12, .8, .95, '#ffc56a', (sg*(ww/2+.04), 0, z-1.7 if floors > 1 else 1.5))
    g.box(1.3, .2, 2.1, '#6b4426', (0, -d/2-.05, .4)); g.box(1.7, 1.2, .3, '#8f877c', (0, -d/2-.6, .1))
    if chim: g.box(1., 1., h+1.6, '#8f877c', (ww*.28, dd*.2, z)); g.box(1.25, 1.25, .3, '#6f675e', (ww*.28, dd*.2, z+h+1.5))
    return g.obj('House', False)
STONE = ('#a9a198', '#b8b0a4', '#978f86')
def crenel(g, r, z, n=8, c=STONE[1], s=.9, h=1.1):
    for i in range(n): a = 2*PI*(i+.5)/n; g.box(s, s*1.3, h, c, (r*math.cos(a), r*math.sin(a), z), rz=a)
def tower(g, x, y, z, r=3.4, h=16, roof=None, n=10, fl=None, deep=8):
    with g.at(x, y, z):
        k = 5; pr = [(r*1.12, -deep), (r*1.08, 0)]+[(r*(1.05-.05*i/k), h*i/k) for i in range(1, k+1)]; g.lathe(pr, n, lambda i, j: STONE[(i*3+j*2) % 3]); g.lathe([(r*1.02, h-1), (r*1.25, h+.3), (r*1.25, h+1.4)], n, STONE[1])
        for a in (.4, 1.9, 3.5, 5.): 
            with g.mat(emit=1.4): g.box(.25, .5, 1.6, '#ffbe62', (r*1.02*math.cos(a), r*1.02*math.sin(a), h*.55), rz=a)
        if roof: g.lathe([(r*1.5, h+1.3), (r*.75, h+1.3+r*1.5), (.03, h+1.3+r*3.1)], n, roof); top = h+1.2+r*3.1
        else: crenel(g, r*1.15, h+1.4, n); top = h+1.4
        if fl: g.beam((0, 0, top-.5), (0, 0, top+4.5), .12, '#4a3626', 5); flag(g, 0, top+3.7, 4.2, 1.5, fl[0], fl[1])
def wall(g, a, b, h=9, w=2.6, deep=10):
    a, b = Vector(a), Vector(b); d = b-a; L = math.hypot(d.x, d.y); rz = math.atan2(d.y, d.x); n = max(1, int(L/5))
    for i in range(n):
        p = a+d*((i+.5)/n)
        with g.at(p.x, p.y, p.z, rz=rz):
            g.box(L/n+.05, w, h+deep, STONE[i % 3], (0, 0, -deep), .97); g.box(L/n+.05, w+.7, .7, STONE[1], (0, 0, h-.2))
            for k in range(2):
                for sg in (-1, 1): g.box(L/n*.27, .55, 1.15, STONE[(i+k) % 3], ((k-.5)*L/n*.5, sg*(w/2+.1), h+.5))
def keep(g, x, y, z, s=1., rz=0, roof=TEAL, fl=('#c23b2c', '#f2a63b')):
    with g.at(x, y, z, rz=rz, sc=s):
        g.box(17, 13, 26, STONE[0], (0, 0, -8), .97); g.box(17.6, 13.6, 1, STONE[1], (0, 0, 17.5)); 
        for i in range(7):
            for sg in (-1, 1): g.box(1.3, .8, 1.3, STONE[1], (-7.6+i*2.53, sg*6.4, 18.4))
        for i in range(5):
            for sg in (-1, 1): g.box(.8, 1.3, 1.3, STONE[1], (sg*8.4, -5+i*2.5, 18.4))
        g.box(10, 7.5, 9, STONE[2], (0, 0, 18)); g.gable(10, 7.5, 6, roof, (0, 0, 27), .7, STONE[1], .3)
        for a in (-1, 1):
            for b in (-1, 1): tower(g, a*8.6, b*6.6, 0, 2.5, 21+(4 if a*b > 0 else 0), roof, 8, fl if a*b > 0 else None)
        with g.mat(emit=1.8):
            for i in range(4):
                for zz in (6, 11.5): g.box(1, .2, 2.2, '#ffbe62', (-4.6+i*3.1, -6.35, zz)); g.box(1, .2, 2.2, '#ffbe62', (-4.6+i*3.1, 6.35, zz))
        g.box(3.6, .5, 5, '#5a3a22', (0, -6.7, 0)); 
        with g.mat(trans=.2):
            for sg in (-1, 1): g.box(1.6, .15, 6.5, '#c23b2c', (sg*4.8, -6.75, 8.5)); g.box(1, .2, 1, '#f2a63b', (sg*4.8, -6.8, 11))
def windmill(seed=1):
    g = Geo(seed); g.lathe([(3.4, -2), (3.2, 0), (2.6, 7), (2.2, 10)], 9, lambda i, j: ('#f1e3c6', '#e6d3ac')[j % 2]); g.lathe([(3.5, -2), (3.4, 1.6)], 9, '#9a9288'); g.lathe([(2.7, 9.8), (1.6, 12), (.05, 13.8)], 9, RED); g.box(1.3, .4, 2.3, '#6b4426', (0, -3.1, 0)); g.beam((0, -1, 10.4), (0, -3.5, 10.6), .3, '#4a3020')
    for i in range(4):
        a = i*PI/2+.35; u = Vector((math.cos(a), 0, math.sin(a))); w = Vector((-math.sin(a), 0, math.cos(a))); o = Vector((0, -3.4, 10.6)); g.beam(o, o+u*8.4, .16, '#5a3a22')
        with g.mat(trans=.3):
            for k in range(4): p, q = o+u*(1.8+k*1.6), o+u*(3.3+k*1.6); g.face([p, q, q+w*1.9, p+w*1.9], '#f6ecd6')
    return g.obj('Windmill', False)
def stall(seed, c='#c23b2c'):
    g = Geo(seed); 
    for x in (-1.8, 1.8):
        for y in (-1.2, 1.2): g.box(.18, .18, 2.8+(y > 0)*.7, '#6b4a30', (x, y, 0))
    with g.mat(trans=.3):
        for i in range(6): x0 = -2.1+i*.7; g.face([(x0, -1.7, 2.6), (x0+.7, -1.7, 2.6), (x0+.7, 1.5, 3.6), (x0, 1.5, 3.6)], c if i % 2 else '#f6ecd6')
    g.box(3.8, 1.2, 1.05, '#9a6a3c', (0, -.8, 0))
    for i in range(9): g.ico(.24, g.r.choice(('#d9482f', '#e8a52e', '#7fb648', '#f0d060')), (-1.6+i*.4, -.8+g.r.uniform(-.3, .3), 1.2), sub=0)
    crate(g, 2.6, .3, 0, 1); barrel(g, -2.7, .4, 0, 1.1); person(g, .2, .7, 0, '#3f7f94', -PI/2, 1.1); person(g, -.8, -2.5, 0, '#8a4a7a', PI/2, 1.1); return g.obj('Stall', False)
def pier(g, x, y, L, rz, z=2.2, w=5, boats=True):
    with g.at(x, y, 0, rz=rz):
        n = int(L/1.6)
        for i in range(n): g.box(1.45, w, .3, ('#a87c4c', '#98703f', '#b58a58')[i % 3], ((i+.5)*L/n, 0, z))
        for i in range(int(L/6)+1):
            for sg in (-1, 1): g.cyl(.35, .3, z+6.2, 6, '#5d4028', (min(L-.4, i*6+.5), sg*(w/2-.1), -5))
        for q in ((.3, 1.2), (.45, -1.2), (.8, 1.1)): crate(g, L*q[0], q[1], z+.3, 1.2, q[0]*5)
        for q in ((.55, 1.4), (.6, .6), (.2, -1.3)): barrel(g, L*q[0], q[1], z+.3, 1.1)
        for q in ((.15, 0, '#b5452f'), (.5, -.3, '#5d7a3a'), (.7, .2, '#2f5d8a'), (.92, -.8, '#c79a3a')): person(g, L*q[0], q[1], z+.3, q[2], q[0]*20, 1.15)
        g.beam((L-.6, w/2-.4, z), (L-.6, w/2-.4, z+3), .12, '#5d4028'); lantern(g, L-.6, w/2-.4, z+3, 1.3)
def rowboat(seed=1, c='#b5452f'):
    g = Geo(seed); T = [(-3, .5, .9), (-1.5, 1.05, .7), (.5, 1.1, .7), (2, .75, .85), (3.2, .05, 1.25)]
    for sg in (-1, 1):
        for a, b in zip(T, T[1:]): g.face([(a[0]*.9, a[1]*.5*sg, -.3), (b[0]*.9, b[1]*.5*sg, -.3), (b[0], b[1]*sg, b[2]), (a[0], a[1]*sg, a[2])], '#8a5a30'); g.beam((a[0], a[1]*sg, a[2]), (b[0], b[1]*sg, b[2]), .1, c)
    g.face([(-2.7, -.4, .1), (.4, -.8, .1), (2.8, 0, .2), (.4, .8, .1), (-2.7, .4, .1)], '#a87c4c'); g.box(.2, 1, .7, '#8a5a30', (-3, 0, .1)); g.box(.5, 1.9, .12, '#c79a62', (-.8, 0, .55)); g.cyl(.1, .07, 5, 5, '#6b4a30', (.6, 0, .1))
    with g.mat(trans=.35): g.face([(.4, 0, 5), (.4, 0, 1.2), (-2.4, .5, 1.3)], '#f3e6c8')
    return g.obj('Boat', False)
def field(seed, w, d, c='#e2b94a', rows=9):
    g = Geo(seed, .08); g.box(w, d, .35, '#8a6238', (0, 0, -.15))
    for i in range(rows):
        y = -d/2+(i+.5)*d/rows; n = max(2, int(w/2.6))
        for k in range(n): g.box(w/n*.96, d/rows*.68, g.r.uniform(.75, 1.15), c, (-w/2+(k+.5)*w/n, y, .15), .86)
    for sx in (-1, 1):
        for i in range(int(d/3)+1): g.box(.2, .2, 1.1, '#7a5638', (sx*(w/2+.6), -d/2+i*3, 0))
        g.beam((sx*(w/2+.6), -d/2, .8), (sx*(w/2+.6), d/2, .8), .08, '#8a6238')
    return g.obj('Field', False)
def sheep(seed): 
    g = Geo(seed); g.ico(.62, '#f5f0e6', (0, 0, .85), (1.25, .9, .9), .12, 1); g.box(.4, .34, .42, '#3a302c', (.85, 0, .9))
    for x in (-.4, .4):
        for y in (-.25, .25): g.box(.13, .13, .5, '#3a302c', (x, y, 0))
    return g.obj('Sheep', False)
def lighthouse(g, x, y, z, s=1.):
    with g.at(x, y, z, sc=s):
        g.lathe([(5, -6), (4.6, 1.5)], 9, STONE[0]); g.lathe([(3.2, 1.5), (3, 6), (2.7, 11), (2.4, 16), (2.2, 20)], 9, lambda i, j: '#f3ead8' if i % 2 else '#c8482f'); g.cyl(3, 3, .5, 9, STONE[2], (0, 0, 20))
        with g.mat(emit=5): g.cyl(1.4, 1.4, 2.6, 8, '#ffc25a', (0, 0, 20.5))
        for i in range(8): a = i*PI/4; g.beam((1.7*math.cos(a), 1.7*math.sin(a), 20.5), (1.7*math.cos(a), 1.7*math.sin(a), 23), .1, '#3a302a')
        g.cyl(2.5, .05, 2.6, 9, '#c8482f', (0, 0, 23))

# ---------- myth ----------
MARB = ('#e6dfd0', '#d8cfbe', '#f0eadc')
def column(g, x, y, z, h=10, r=.9, broken=0, moss=False):
    with g.at(x, y, z):
        g.box(r*3, r*3, .6, MARB[1], (0, 0, -.1)); H = h*(broken or 1); k = max(2, int(H/2)); g.lathe([(r*(1.08-.16*i/k), .5+H*i/k) for i in range(k+1)], 9, lambda i, j: MARB[(i+j) % 3])
        if not broken: g.cyl(r*.95, r*1.4, .6, 9, MARB[0], (0, 0, h+.5)); g.box(r*3, r*3, .5, MARB[2], (0, 0, h+1.1))
        if moss: g.ico(r*.9, '#6fa84a', (r*.5, 0, H+.5), (1.2, 1.1, .4), .2, 1)
def temple(g, x, y, z, rz=0, s=1., ruin=False):
    with g.at(x, y, z, rz=rz, sc=s):
        for i in range(4): g.box(32-i*2, 20-i*2, 1.1, MARB[i % 3], (0, 0, i*1.05-.3 if i else -4)) if i else g.box(32, 20, 5, MARB[0], (0, 0, -4.2))
        n = 7
        for i in range(n):
            for sg in (-1, 1):
                br = .45 if ruin and (i, sg) in ((5, -1), (2, 1)) else (.7 if ruin and (i, sg) == (6, -1) else 0); column(g, -11.5+i*3.83, sg*6.6, 3.9, 10, .85, br, bool(br))
        for sg in (-1, 1): column(g, 11.5*sg, 2.4, 3.9, 10, .85); column(g, 11.5*sg, -2.4, 3.9, 10, .85)
        g.box(17, 8, 10.6, MARB[1], (0, 0, 3.9)); g.box(3.2, .4, 6.5, '#3a3040', (0, -4.1, 3.9)); W = 20 if ruin else 26; g.box(W, 16, 1.5, MARB[2], (-(26-W)/2, 0, 15.4)); g.gable(W, 16, 4.6, '#c98a4a' if not ruin else '#b88a62', (-(26-W)/2, 0, 16.9), .6, MARB[0], .4)
        with g.mat(emit=2.5): g.box(2.4, .2, 5.4, '#6ff0dc', (0, -4.35, 4))
def colossus(g, x, y, z, s=1., rz=0, fl=True, c=('#b9b3a8', '#a8a298', '#c8c2b6'), aged=True):
    """The Hearth Titan: crowned figure lifting a bowl of fire."""
    cf = lambda i, j: c[(i*2+j) % 3]
    with g.at(x, y, z, rz=rz, sc=s):
        g.box(19, 17, 13, c[1], (0, 0, -8), .92); g.box(16.5, 14.5, 3, c[2], (0, 0, 5)); E = lambda a, b, z, ox=0: [(ox+a*math.cos(2*PI*i/10), b*math.sin(2*PI*i/10), z) for i in range(10)]
        g.loft([E(5.4, 6.4, 8), E(4.4, 5.4, 13), E(3.9, 4.6, 22), E(3.3, 4., 28), E(3.7, 5.2, 34), E(3.8, 6.2, 39), E(2.6, 4.8, 42), E(1.3, 1.5, 43.2)], cf, cap1=True)
        for i in range(7): a = -1.25+i*.42; g.beam((5.3*math.cos(a), 6.3*math.sin(a), 8), (3.9*math.cos(a), 4.4*math.sin(a), 27), .5, c[(i+1) % 3], 4, .3)
        g.lathe([(4.2, 27.2), (4.4, 28.6)], 10, '#c9a24a'); g.loft([E(1.3, 1.3, 42.8, .2), E(2., 1.9, 44.5, .4), E(2.3, 2.1, 47, .4), E(1.9, 1.9, 49.4, .2), E(.6, .6, 50.6, .1)], cf, cap1=True)
        g.box(1.1, .7, 1.5, c[2], (2.6, 0, 46)); g.box(2.2, 2.6, 3.2, c[1], (1.6, 0, 42.6), .8); g.box(.7, 3.1, .6, c[1], (2.3, 0, 47.6))
        with g.mat(metal=.5):
            for i in range(9): a = 2*PI*i/9; g.beam((.2+2.1*math.cos(a), 2.1*math.sin(a), 48.8), (.2+2.9*math.cos(a), 2.9*math.sin(a), 52.4), .5, '#d9a93c', 4, .06)
        g.beam((0, -5.4, 39.5), (2.5, -8.2, 47), 1.7, c[0], 7, 1.3); g.beam((2.5, -8.2, 47), (2.8, -5.4, 57), 1.3, c[2], 7, .95); g.beam((0, 5.4, 39.5), (2.2, 7.4, 31), 1.7, c[2], 7, 1.3); g.beam((2.2, 7.4, 31), (6.4, 4.6, 29.5), 1.25, c[0], 7, 1.); g.beam((6.6, 4.6, 9), (6.6, 4.6, 41), .5, '#8a7a5a', 6)
        with g.mat(metal=.6): g.lathe([(1., 57), (3.4, 59.4), (3.9, 61)], 9, '#c99a3c', (2.8, -5.4, 0)); g.beam((6.6, 4.6, 40.5), (6.6, 4.6, 46), 1.3, '#d9a93c', 4, .1)
        if fl: fire(g, 2.8, -5.4, 59.8, 5.2)
        if aged:
            for p, q in (((-1, 5.5, 40.6), 1.8), ((-1.5, -4.8, 41), 1.5), ((4.5, 3, 8.4), 2), ((5, -4, 8.2), 2.4), ((-.6, 0, 50.2), 1.1)): g.ico(q, '#74a850', p, (1.3, 1.2, .45), .2, 1)
def ziggurat(g, x, y, z, s=1.):
    with g.at(x, y, z, sc=s, rz=.4):
        for i in range(5): w = 44-i*8.2; g.box(w, w, 6.4, ('#e2bd7a', '#d5ab66', '#ecca8c')[i % 3], (0, 0, i*6-2), .93)
        for a in range(4):
            with g.at(rz=a*PI/2): g.box(6, 20, 1, '#f3dba4', (0, -14, 0)); g.beam((0, -25, 1), (0, -6.5, 29), 2.4, '#f3dba4', 4)
        g.box(8, 8, 6, '#c98a4a', (0, 0, 28)); 
        with g.mat(metal=.7): g.hip(8, 8, 6, '#e8b53c', (0, 0, 34), .8)
def arch(g, x, y, z, s=1., rz=0, c='#94897c', top='#86b84a'):
    with g.at(x, y, z, rz=rz, sc=s):
        for i in range(11): a = PI*i/10; q = 1.25 if i in (0, 10) else 1; g.ico(5.4*q*(1.1-.25*math.sin(a)), c, (17*math.cos(a), 0, 24*math.sin(a)), (1, 1.15, 1), .22, 1)
        g.ico(5.5, top, (0, 0, 27.5), (1.9, 1.2, .5), .16, 1)
def gulls(pts, seed=1, s=1.):
    r = random.Random(seed); g = Geo(seed)
    for p in pts:
        with g.at(*p, rz=r.uniform(-.8, .8), sc=s*r.uniform(.8, 1.2)):
            g.ico(.35, '#ffffff', (0, 0, 0), (2.1, .7, .6), .05, 1); u = r.uniform(.3, 1.)
            for sg in (-1, 1): g.face([(.4, .15*sg, .1), (-.3, .15*sg, .1), (-.35, 1.5*sg, u), (.25, 1.5*sg, u)], '#f4f6f8'); g.face([(.25, 1.5*sg, u), (-.35, 1.5*sg, u), (-.7, 2.9*sg, u*.55)], '#8b929c')
    return g.obj('Gulls')
