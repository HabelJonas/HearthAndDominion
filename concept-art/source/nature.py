"""Trees, undergrowth, rocks, deposits and old remains of the game: a land late in a cold autumn. Every crown is a cloud of facets, dark inside and below, lighter on top; some trees have lost their leaves."""
from hd_kit import *; import bmesh
def V3(*a): return Vector(a)

def blob(g, r, at, sc, hi, lo, z0, z1, sub=1, jit=.16):
    """A piece of a crown. The colour follows the height within the whole tree."""
    first = len(g.f); tmp = Geo(g.r.randrange(9999), .0); tmp.ico(r, '#ffffff', at, sc, jit, sub); c0 = Vector(at)
    for f in tmp.f:
        q = [Vector(tmp.v[i]) for i in f]; m = sum(q, Vector())/3; n = (q[1]-q[0]).cross(q[2]-q[0]); n = n.normalized() if n.length > 1e-9 else Vector((0, 0, 1)); n = -n if n.dot(m-c0) < 0 else n
        t = clamp((m.z-z0)/(z1-z0)); k = clamp(t*.72+.28*n.z+.12); g.face(q, cmix(lo, hi, k), .07)
    g.leaves = getattr(g, 'leaves', set()) | set(range(first, len(g.f)))
def shed(g):
    """The same tree in winter: all leaves are gone, and not a splinter of the wood has moved."""
    old = g.v; gone = getattr(g, 'leaves', set()); keep = [i for i in range(len(g.f)) if i not in gone]; g.v, f = [], g.f; g.f = []; g.leaves = set()
    for i in keep: n = len(g.v); g.v += [old[k] for k in f[i]]; g.f.append(tuple(range(n, n+len(f[i]))))
    for k in ('c', 'a', 'b', 'p'): x = getattr(g, k); setattr(g, k, [x[i] for i in keep])
def branch(g, a, b, r0, r1, c, bend=(0, 0, .4), n=5):
    a, b = Vector(a), Vector(b); m = (a+b)/2+Vector(bend); g.beam(a, m, r0, c, n, (r0+r1)/2); g.beam(m, b, (r0+r1)/2, c, n, r1)
def roots(g, r, c, n=5, L=.8):
    for i in range(n): a = 2*PI*i/n+g.r.random(); g.beam((r*.3*math.cos(a), r*.3*math.sin(a), r*1.3), (r*(1+L)*math.cos(a), r*(1+L)*math.sin(a), -.15), r*.5, c, 4, r*.18)

def oak(seed, hi='#6d7647', lo='#232d23', bark='#4e4037', h=1., wide=1., winter=False):
    g = Geo(seed, .06); r = g.r; roots(g, .5, bark); g.cyl(.52, .36, 2.5*h, 7, bark, (0, 0, -.1)); tips = []
    for i in range(5):
        a = i*2*PI/5+r.uniform(-.3, .3); d = r.uniform(1.5, 2.1)*wide; p = (d*math.cos(a), d*math.sin(a), h*r.uniform(3.7, 4.7)); branch(g, (0, 0, 2.1*h), p, .24, .1, bark, (.1*math.cos(a), .1*math.sin(a), -.25)); tips.append(p)
    z0, z1 = 3.*h, 8.2*h
    blob(g, 2.15*wide, (0, 0, 6.1*h), (1, 1, .82), hi, lo, z0, z1)
    for p in tips: blob(g, r.uniform(1.35, 1.75)*wide, (p[0]*1.12, p[1]*1.12, p[2]+.55), (1.08, 1.08, .8), hi, lo, z0, z1)
    a = r.random()*6; blob(g, 1.25*wide, (.9*math.cos(a), .9*math.sin(a), 7.3*h), (1, 1, .8), hi, lo, z0, z1)
    if winter:
        shed(g)
        for i, p in enumerate(tips): twigs(g, V3(*p)*.94, V3(p[0]*.42, p[1]*.42, 1.15), 1.75*h, .115, 2 if i % 2 else 1, bark, [], .82); twigs(g, V3(p[0]*.55, p[1]*.55, lerp(2.1*h, p[2], .55)), V3(p[0]*.2+p[1]*.3, p[1]*.2-p[0]*.3, 1.4), 1.35*h, .07, 1, bark, [])
        twigs(g, V3(0, 0, 2.2*h), V3(r.uniform(-.15, .15), r.uniform(-.15, .15), 1), 2.75*h, .25, 2, bark, [])
    return g.obj('Oak', False)
def birch(seed, hi='#87874a', lo='#3d4a30', leaves=1., winter=False):
    """leaves: how many of the leaves are still there."""
    g = Geo(seed, .06); r = g.r; x = r.uniform(-.25, .25)
    ends = []; P = [(0, 0, -.1), (x*.4, 0, 1.6), (x, .1, 3.3), (x*1.2, .15, 5.2), (x*1.1, .1, 7.2)]
    for i in range(4):
        a, b = Vector(P[i]), Vector(P[i+1]); g.beam(a, b, .27-.05*i, '#c9c6bd', 6, .22-.05*i)
        for k in range(2): m = a.lerp(b, .3+.4*k); an = r.random()*6; g.box(.2, .06, .09, '#35312c', (m.x+(.24-.05*i)*math.cos(an), m.y+(.24-.05*i)*math.sin(an), m.z), rz=an+PI/2)
    for i in range(6):
        a = i*2.4+r.random(); z = 3.6+i*.72; d = (1.05-.11*i); ends.append((a, d, z)); branch(g, (x*z/5, .05, z-.7), (x+d*math.cos(a), d*math.sin(a), z), .08, .04, '#a5a198', (0, 0, .1), 4)
        if leaves == 1: blob(g, r.uniform(.95, 1.2)*(1.08-.07*i), (x+d*math.cos(a), d*math.sin(a), z+.25), (1, 1, 1.05), hi, lo, 2.8, 8.6); continue
        tips = []; e = V3(x+d*math.cos(a), d*math.sin(a), z); [twigs(g, e, V3(math.cos(a+s), math.sin(a+s), 1.3), .8, .04, 1, '#8d877d', tips) for s in (-.6, .5)]
        for q in tips: blob(g, r.uniform(.2, .36), q, (1, 1, .8), hi, lo, 2.8, 8.6, 0) if r.random() < leaves else None
    if leaves == 1: blob(g, .95, (x*1.1, .1, 8), (.85, .85, 1.25), hi, lo, 2.8, 8.6)
    if winter: shed(g)
    if winter and leaves == 1:
        for a, d, z in ends: [twigs(g, V3(x+d*math.cos(a), d*math.sin(a), z), V3(math.cos(a+s), math.sin(a+s), 1.25), .85, .04, 1, '#8d877d', []) for s in (-.6, .5)]
    if winter or leaves == 1: twigs(g, V3(*P[4]), V3(0, 0, 1), 1.15, .055, 2, '#a5a198', []) if winter else None
    else: twigs(g, V3(*P[4]), V3(0, 0, 1), 1.1, .05, 2, '#a5a198', [])
    return g.obj('Birch', False)
def twigs(g, p, d, L, r, deep, c, tips, wide=.7):
    """A bare branch that divides again and again."""
    R = g.r; d = d.normalized(); q = p+d*L*.55; e = q+(d+V3(R.uniform(-.28, .28), R.uniform(-.28, .28), R.uniform(-.1, .22))).normalized()*L*.5; n = 4 if deep > 1 else 3; u = d.cross(V3(0, 0, 1)); u = u.normalized() if u.length > .05 else V3(1, 0, 0); w = u.cross(d)
    ring = lambda o, k: [tuple(o+(u*math.cos(2*PI*i/n)-w*math.sin(2*PI*i/n))*k) for i in range(n)]; g.loft([ring(p, r), ring(q, r*.8), ring(e, r*.45)] if deep else [ring(p, r), ring(e, r*.2)], c) # few faces, because a forest has thousands of them
    if deep == 0: tips.append(e); return
    a0 = R.random()*6; m = 3 if deep > 1 else 2
    for i in range(m): a = a0+i*2*PI/m; twigs(g, e if i < 2 else q, d*.8+(u*math.cos(a)+w*math.sin(a))*wide+V3(0, 0, .22), L*R.uniform(.6, .78), r*.5, deep-1, c, tips, wide)
def bare(seed, bark='#564a41', hi='#7d6243', lo='#41311f', leaves=.0, h=1., deep=2, limbs=5, winter=False):
    """An old tree in winter. leaves: how many of its twigs still hold some withered ones."""
    g = Geo(seed, .06); r = g.r; roots(g, .5, bark); g.cyl(.52, .34, 2.3*h, 7, bark, (0, 0, -.1)); tips = []
    for i in range(limbs): a = i*2*PI/limbs+r.uniform(-.3, .3); twigs(g, V3(.12*math.cos(a), .12*math.sin(a), r.uniform(1.7, 2.1)*h), V3(math.cos(a), math.sin(a), r.uniform(.8, 1.3)), r.uniform(2.1, 2.6)*h, .22, deep, bark, tips)
    twigs(g, V3(0, 0, 2.*h), V3(r.uniform(-.2, .2), r.uniform(-.2, .2), 1), 2.7*h, .27, deep, bark, tips)
    for q in tips:
        if r.random() < leaves and q.z > 3.9*h: blob(g, r.uniform(.30, .54), q-V3(0, 0, .1), (1.5, 1.25, .62), hi, lo, 3*h, 8*h, 0, .34)
    if winter: shed(g)
    return g.obj('Bare', False)
def spruce(seed, hi='#55694f', lo='#1c2a29', h=1., layers=6, R=2.35, tip=0):
    """Skirts of drooping branches: every ring is a star."""
    g = Geo(seed, .07); r = g.r; roots(g, .3, '#443830', 4, .6); g.cyl(.34, .1, layers*1.28*h, 6, '#443830', (0, 0, -.1), cap=False); z = 1.15*h
    for i in range(layers):
        k = i/(layers-1); rad = R*(1-k)**.86+.42; n = 9 if i < 3 else 7; ro = r.random()*6; drop = .55*(1-k*.5); top = 1.95*h*(1-.25*k)
        ring = []
        for j in range(2*n): a = ro+PI*j/n; q = rad*(1 if j % 2 == 0 else .62)*r.uniform(.9, 1.08); ring.append(V3(q*math.cos(a), q*math.sin(a), z-(drop if j % 2 == 0 else 0)*r.uniform(.7, 1.2)))
        mid = [V3(p.x*.42, p.y*.42, z+top*.52) for p in ring]; apex = V3(0, 0, z+top)
        for j in range(2*n):
            m = (j+1) % (2*n); c = cmix(lo, hi, clamp(k*.55+.2+r.uniform(-.08, .08))); g.face([ring[j], ring[m], mid[m], mid[j]], c, .06); g.face([mid[j], mid[m], apex], cmix(c, hi, .22), .05); g.face([ring[m], ring[j], V3(0, 0, z+.35)], cmix(lo, '#0b1413', .45), .04)
        z += 1.28*h*(1-.12*k)
    if tip: # lightning or old age took the top
        g.beam((0, 0, z-1.2*h), (.1, .05, z+tip), .13, '#77716a', 5, .03)
        for i in range(7): a = i*2.4+r.random(); q = z-1.+.42*i*tip/1.6; g.beam((0, 0, q), ((.95-.1*i)*math.cos(a), (.95-.1*i)*math.sin(a), q+r.uniform(-.25, .1)), .045, '#77716a', 3, .012)
    return g.obj('Pine', False)
def stonepine(seed, hi='#606c47', lo='#212c22'):
    g = Geo(seed, .06); r = g.r; x = r.uniform(.3, .7); c = '#664c3b'; roots(g, .36, c, 4); g.beam((0, 0, -.1), (x*.5, 0, 2.4), .38, c, 6, .29); g.beam((x*.5, 0, 2.4), (x, .1, 5), .29, c, 6, .2); z0, z1 = 5.4, 8.6
    for i in range(6):
        a = i*PI/3+r.uniform(-.25, .25); d = r.uniform(1.7, 2.2); p = (x+d*math.cos(a), d*math.sin(a), r.uniform(6.3, 6.8)); branch(g, (x, .1, 4.8), p, .15, .07, c, (0, 0, -.2)); blob(g, r.uniform(1.3, 1.6), (p[0], p[1], p[2]+.3), (1.15, 1.15, .5), hi, lo, z0, z1)
    blob(g, 2.1, (x, 0, 7.3), (1.15, 1.15, .5), hi, lo, z0, z1); return g.obj('StonePine', False)
def cypress(seed, hi='#475a43', lo='#141e1b'):
    g = Geo(seed, .09); r = g.r; g.cyl(.26, .2, 1.3, 6, '#4d4036', (0, 0, -.1)); n = 9; prof = [(.35, .7), (.95, 1.7), (1.18, 3.2), (1.1, 5), (.86, 6.8), (.5, 8.6), (.16, 10), (.02, 10.7)]
    rings = [[(q*r.uniform(.84, 1.14)*math.cos(2*PI*(j+.5*(i % 2))/n), q*r.uniform(.84, 1.14)*math.sin(2*PI*(j+.5*(i % 2))/n), z+r.uniform(-.2, .2)) for j in range(n)] for i, (q, z) in enumerate(prof)]
    g.loft(rings, lambda i, j: cmix(lo, hi, clamp(.12+i*.12+(.12 if j % 3 == 0 else 0)))); return g.obj('Cypress', False)
def olive(seed, hi='#7f866c', lo='#363f33'):
    g = Geo(seed, .07); r = g.r; c = '#5d5247'; roots(g, .42, c, 5); g.beam((0, 0, -.1), (.2, .1, 1.1), .45, c, 6, .3); z0, z1 = 1.8, 4.9
    for i in range(4): a = i*PI/2+r.uniform(-.4, .4); d = r.uniform(1., 1.45); p = (d*math.cos(a), d*math.sin(a), r.uniform(2.5, 3.1)); branch(g, (.2, .1, 1), p, .21, .09, c, (.15*math.sin(a), .1, .1)); blob(g, r.uniform(1., 1.25), (p[0], p[1], p[2]+.4), (1.1, 1.1, .8), hi, lo, z0, z1, 1, .2)
    blob(g, 1.3, (0, 0, 3.9), (1.05, 1.05, .8), hi, lo, z0, z1, 1, .2); return g.obj('Olive', False)
def jungle(seed, hi='#5b6f3f', lo='#17261e'):
    g = Geo(seed, .06); r = g.r; c = '#5f554a'
    for i in range(5): a = i*2*PI/5; u = V3(math.cos(a), math.sin(a), 0); w = V3(-u.y, u.x, 0)*.07; g.face([u*1.5+w+V3(0, 0, -.1), u*.2+w+V3(0, 0, -.1), u*.2+w+V3(0, 0, 2.2)], c); g.face([u*1.5-w+V3(0, 0, -.1), u*.2-w+V3(0, 0, -.1), u*.2-w+V3(0, 0, 2.2)], cmix(c, '#30261c', .2))
    g.cyl(.46, .28, 6.4, 7, c, (0, 0, -.1), cap=False); z0, z1 = 5., 10.6
    for i in range(6): a = i*2.2+r.random()*.5; d = 2.2 if i % 2 else 1.5; z = 6.2+.45*(i % 3); branch(g, (0, 0, 5.1), (d*math.cos(a), d*math.sin(a), z), .17, .08, c); blob(g, r.uniform(1.35, 1.75), (d*1.1*math.cos(a), d*1.1*math.sin(a), z+.5), (1.2, 1.2, .62), hi, lo, z0, z1)
    blob(g, 2.2, (0, 0, 8.7), (1.1, 1.1, .62), hi, lo, z0, z1)
    for i in range(5): a = r.random()*6; d = r.uniform(1.2, 2.4); g.beam((d*math.cos(a), d*math.sin(a), 6.3), (d*math.cos(a), d*math.sin(a), r.uniform(3.2, 4.6)), .045, '#3f5232', 3, .02)
    return g.obj('Jungle', False)
def palm(seed):
    g = Geo(seed, .06); r = g.r; p = V3(0, 0, -.1); d = V3(r.uniform(.22, .42), r.uniform(-.2, .2), 1); N = 8
    for i in range(N): q = p+d*.92; g.beam(p, q, .37-.02*i, '#85735c' if i % 2 else '#6b5a48', 7, .27-.015*i); p = q; d.x *= .8; d.y *= .8
    for i in range(11):
        a = 2*PI*i/11+r.random()*.3; u = V3(math.cos(a), math.sin(a), 0); w = V3(-u.y, u.x, 0); L = r.uniform(3.2, 3.9); lift = r.uniform(.9, 1.7) if i % 2 else r.uniform(.2, .8); T = [0, .2, .4, .6, .8, 1]; P = [p+u*L*t+V3(0, 0, lift*math.sin(t*2.3)-2.3*t*t) for t in T]; W = (.12, .62, .8, .7, .45, .03); hue = r.random()
        for k in range(5):
            for s in (-1, 1): c = cmix('#34523a', '#868a4c', clamp(.2+.5*k/5+.3*hue+(.12 if s > 0 else -.06))); g.face([P[k], P[k+1], P[k+1]+w*s*W[k+1]+V3(0, 0, -.32*W[k+1]), P[k]+w*s*W[k]+V3(0, 0, -.32*W[k])], c, .05)
    for i in range(7): # withered leaves hang down around the stem
        a = 2*PI*i/7+r.random()*.4; u = V3(math.cos(a), math.sin(a), 0); w = V3(-u.y, u.x, 0)*r.uniform(.16, .28); L = r.uniform(1.1, 1.9); q = p+u*.25-V3(0, 0, .1); m = p+u*.7-V3(0, 0, L*.4); e = p+u*.55-V3(0, 0, L); c = cmix('#6b5638', '#8b7550', r.random()); g.face([q-w*.4, q+w*.4, m+w, m-w], c); g.face([m-w, m+w, e], cmix(c, '#3a2f22', .25))
    for i in range(4): g.ico(.27, '#54402c', p+V3(.36*math.cos(i*1.6), .36*math.sin(i*1.6), -.32), sub=1, jit=.05)
    return g.obj('Palm', False)

# ---------- stone ----------
def boulder(g, r, at, sc=(1, 1, 1), n=16, c='#8b8781', dark='#4f4d4b', top=None, flat=0.):
    """A chunk with straight breaks: the hull of a few random points, lighter where the light falls."""
    bm = bmesh.new(); R = g.r
    for i in range(n):
        z = 1-2*(i+.5)/n; a = i*2.4+R.uniform(-.35, .35); q = math.sqrt(max(0, 1-z*z)); k = r*R.uniform(.82, 1.12); bm.verts.new((q*math.cos(a)*k*sc[0], q*math.sin(a)*k*sc[1], max(z, -.45)*k*sc[2]))
    bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.dissolve_limit(bm, angle_limit=.14, verts=bm.verts, edges=bm.edges); bm.normal_update()
    with g.at(*at):
        for f in bm.faces: nz = f.normal.z; k = clamp(.5+.5*nz+.12*f.normal.x); cc = cmix(dark, c, k); cc = cmix(cc, top, clamp((nz-.55)*2.2)) if top and nz > .55 else cc; g.face([v.co[:] for v in f.verts], cc, .05)
    bm.free()
MOSS = '#616b42'
def rock(seed, big=0):
    g = Geo(seed, .05); r = g.r
    if big == 2:
        boulder(g, 2.3, (0, 0, 1.1), (1, .85, 1.35), 18, top=MOSS); boulder(g, 1.6, (2., .7, .5), (1, 1, .95), 15, top=MOSS); boulder(g, 1.25, (-1.7, 1.1, .4), (1.1, 1, .8), 14); boulder(g, .7, (.9, -2., .2), (1, 1, .8), 12); boulder(g, .5, (-1.5, -1.5, .15), n=11)
    elif big: boulder(g, 1.35, (0, 0, .35), (1.15, 1, .85), 16, top=MOSS); boulder(g, .75, (1.35, .5, .15), (1, 1, .85), 13); boulder(g, .42, (-.9, -1., .1), n=11)
    else: boulder(g, .55, (0, 0, .15), (1.15, 1, .75), 13); boulder(g, .3, (.6, .25, .08), n=10); boulder(g, .22, (-.4, .5, .05), n=9)
    return g.obj('Rock', False)
def stone(g):
    c, d = '#aeacab', '#626167'
    for x, y, r, s in ((0, .2, 1.45, 1.25), (1.6, .3, 1.05, .95), (-1.45, .5, 1.1, 1.), (.5, -1.35, .85, .8), (-.8, -1.1, .7, .7)): boulder(g, r, (x, y, r*.3), (1.05, .95, s), 15, c, d)
    for i in range(7): a = i*.9+.3; g.box(g.r.uniform(.3, .5), g.r.uniform(.25, .4), .22, '#bdbbb8', (2.2*math.cos(a), 2.1*math.sin(a), 0), .9, a*2)
def gold_ore(g):
    c, d = '#7a726c', '#433f3e'; R = g.r
    for x, y, r, s in ((0, .2, 1.6, 1.3), (1.7, .5, 1.1, 1.), (-1.6, .4, 1.15, 1.05), (.4, -1.5, .9, .85)): boulder(g, r, (x, y, r*.3), (1.05, .95, s), 15, c, d)
    with g.mat(metal=1):
        for i in range(17):
            a = i*2.4; z = .25+1.75*(i/17); q = 1.75*math.sqrt(max(.1, 1-(z/2.6)**2)); p = V3(q*math.cos(a), q*math.sin(a)+.15, z); o = V3(math.cos(a), math.sin(a), .5+z*.2).normalized(); s = R.uniform(.16, .34); g.beam(p-o*.2, p+o*s, s*.62, '#e0a633', 5, s*.18)
        for i in range(6): a = i*1.1; g.ico(.13, '#ecb93f', (2.3*math.cos(a), 2.2*math.sin(a), .06), sub=0)

# ---------- undergrowth ----------
def bush(seed, hi='#646f43', lo='#252f23', n=4, s=1., winter=False):
    g = Geo(seed, .07); r = g.r
    if winter:
        for i in range(6): a = i*2*PI/6+r.uniform(-.4, .4); d = .12+.2*(i % 2); twigs(g, V3(d*math.cos(a), d*math.sin(a), -.1), V3(.62*math.cos(a), .62*math.sin(a), 1.1), r.uniform(.62, .86)*s, .042, 1, '#5a4a3d' if i % 2 else '#4a3d33', [], .9)
        return g.obj('Bush', False)
    for i in range(n): a = i*2.2+r.random(); d = 0 if i == 0 else r.uniform(.5, .8)*s; q = (.78 if i == 0 else r.uniform(.42, .6))*s; blob(g, q, (d*math.cos(a), d*math.sin(a), q*.62), (1.1, 1.1, .85), hi, lo, -.1, 1.35*s, 1, .2)
    return g.obj('Bush', False)
def berries(g):
    for x, y, q in ((0, 0, 1.1), (1., .45, .75), (-.85, .5, .7), (.15, -.95, .72)): blob(g, q, (x, y, q*.62), (1.08, 1.08, .88), '#667a3d', '#27382a', 0, 1.7, 1, .16)
    for i in range(34):
        a = i*2.4; z = .3+1.25*(i/34); k = 1.35*math.sqrt(max(.05, 1-((z-.55)/1.25)**2)); 
        with g.mat(emit=.05): g.ico(.13, '#cf2f44' if i % 4 else '#98203a', (k*math.cos(a)*1.06, k*math.sin(a)*1.02, z), sub=0)
def fern(seed):
    g = Geo(seed, .08); r = g.r
    for i in range(9):
        a = 2*PI*i/9+r.uniform(-.2, .2); u = V3(math.cos(a), math.sin(a), 0); w = V3(-u.y, u.x, 0); L = r.uniform(.8, 1.15); P = [u*L*t+V3(0, 0, .85*math.sin(t*2.5)*L*.8) for t in (.05, .4, .75, 1.05)]; W = (.05, .2, .16, .01)
        for k in range(3):
            for s in (-1, 1): g.face([P[k], P[k+1], P[k+1]+w*s*W[k+1]-V3(0, 0, .05), P[k]+w*s*W[k]-V3(0, 0, .05)], cmix('#3c4a2c', '#8a6a3e', .2+.3*k*((seed+i) % 3)/2+(.1 if s > 0 else 0)))
    return g.obj('Fern', False)
def reeds(seed):
    g = Geo(seed, .08); r = g.r
    for i in range(20):
        a = r.random()*6.28; d = .95*math.sqrt(r.random()); x, y = d*math.cos(a), d*math.sin(a); h = r.uniform(1.3, 2.3); l = V3(r.uniform(-.25, .25), r.uniform(-.25, .25), 0); an = r.random()*3; w = V3(.055*math.cos(an), .055*math.sin(an), 0); b = V3(x, y, -.6); c = cmix('#575f3f', '#97916a', r.random()); g.face([b-w, b+w, b+l*.4+w*.8+V3(0, 0, h*.6), b+l*.4-w*.8+V3(0, 0, h*.6)], c); g.face([b+l*.4-w*.8+V3(0, 0, h*.6), b+l*.4+w*.8+V3(0, 0, h*.6), b+l+V3(0, 0, h+.4)], cmix(c, '#b5ab84', .25))
        if i % 3 == 0: g.beam(b, b+l*.5+V3(0, 0, h+.3), .025, '#6b6f4a', 3); g.beam(b+l*.5+V3(0, 0, h+.25), b+l*.55+V3(0, 0, h+.65), .075, '#4d3323', 5)
    return g.obj('Reeds', False)
def log(seed):
    g = Geo(seed, .06); g.beam((-1.5, -.2, .26), (1.5, .25, .3), .34, '#51443a', 8, .28); g.beam((1.49, .249, .3), (1.52, .252, .3), .23, '#a08765', 8); g.beam((-1.52, -.203, .26), (-1.49, -.2, .26), .28, '#a08765', 8); g.beam((.4, .1, .45), (.7, -.4, 1.), .1, '#51443a', 5, .05)
    for i in range(5): g.ico(.24, MOSS, (-1+.5*i, -.05+.05*i, .56), (1.2, .8, .35), .15, 0)
    return g.obj('Log', False)
def trunk(bark, inner='#c2a06f'): # a felled tree without its crown: lies along the way it fell (Unity +Z), the cut end near the stump
    def f(g):
        r = g.r; P = [(0, -.55, .42), (.06, -2.4, .4), (-.05, -4.3, .36), (.1, -6., .3)]; R = (.42, .37, .3, .2)
        for i in range(3): g.beam(P[i], P[i+1], R[i], bark, 8, R[i+1])
        g.beam((0, -.5, .42), (0, -.56, .42), .33, inner, 8); g.beam(P[3], (P[3][0], P[3][1]-.04, P[3][2]), .15, inner, 8)
        for i in range(6): y = -1.6-.75*i; a = r.uniform(.3, 2.8); g.beam((0, y, .4), (.75*math.cos(a), y-.35, .4+.7*math.sin(a)), .09, bark, 5, .035)
    return f
def stump(seed):
    g = Geo(seed, .05); roots(g, .42, '#4e4037', 6, .9); g.cyl(.46, .4, .62, 9, '#4e4037', (0, 0, -.1), top='#b39468'); g.cyl(.24, .24, .02, 9, '#94764c', (0, 0, .52)); g.face([(.1, .38, .5), (-.12, .37, .5), (.0, .33, .86)], '#a98c62'); return g.obj('Stump', False)
def mushrooms(seed):
    g = Geo(seed, .05); r = g.r
    for i in range(6): a = i*2.4; d = .12+.1*i; h = r.uniform(.14, .3); x, y = d*math.cos(a), d*math.sin(a); g.cyl(.045, .035, h, 5, '#c9c0ad', (x, y, 0)); g.lathe([(.02, h-.03), (.15, h-.02), (.12, h+.06), (.02, h+.11)], 7, '#7c4a35' if i % 2 else '#a3855c', (x, y, 0))
    return g.obj('Mushrooms', False)
def driftwood(seed): g = Geo(seed, .05); g.beam((-1.1, 0, .1), (.9, .3, .2), .13, '#8f877b', 6, .07); g.beam((.2, .15, .17), (.7, -.35, .55), .06, '#8f877b', 5, .02); g.beam((-.4, .1, .1), (-.8, .55, .3), .06, '#7f776c', 5, .02); return g.obj('Driftwood', False)
def gull(g):
    g.ico(.2, '#f7f5ef', (0, 0, 0), (.75, 1.7, .7), .03, 1); g.ico(.11, '#ffffff', (0, -.36, .06), sub=1, jit=.02); g.beam((0, -.45, .05), (0, -.6, .02), .03, '#f0a83a', 4, .008); g.face([(-.08, .3, 0), (.08, .3, 0), (.14, .52, .02), (-.14, .52, .02)], '#e8e6e0')
def wing(g): # the left wing, hinged at its root
    g.face([(0, -.12, 0), (0, .14, 0), (.55, .12, .02), (.55, -.14, .02)], '#f1efe9'); g.face([(.55, -.14, .02), (.55, .12, .02), (1.15, .2, 0)], '#8d949c'); g.face([(.98, .1, .005), (.98, .19, .005), (1.15, .2, 0)], '#2b2f36')

def crow(g):
    g.ico(.19, '#222126', (0, 0, 0), (.8, 1.75, .8), .03, 1); g.ico(.115, '#1b1a1e', (0, -.36, .07), sub=1, jit=.02); g.beam((0, -.44, .07), (0, -.63, .02), .042, '#35322f', 4, .01); g.face([(-.08, .28, 0), (.08, .28, 0), (.17, .62, .01), (-.17, .62, .01)], '#1a191d')
def crow_wing(g): # the left wing, hinged at its root; the last feathers are spread
    g.face([(0, -.16, 0), (0, .17, 0), (.5, .16, .02), (.5, -.2, .02)], '#27262b'); g.face([(.5, -.2, .02), (.5, .16, .02), (.95, .12, .01), (.9, -.14, .01)], '#1e1d21'); [g.face([(.9+.02*k, -.14+.085*k, .01), (.91+.02*k, -.06+.085*k, .01), (1.24-.05*abs(k-.5), -.02+.13*k, 0)], '#17161a') for k in range(3)]
def _made(fn, name): g = Geo(3, .06); fn(g); return g.obj(name, False)
def nature():
    return dict(
        Oak=oak(9), Oak2=oak(23, '#7c7145', '#2f2c20', wide=1.08, h=.92), OakGold=bare(11, leaves=.74), OakGold2=bare(29, '#544b43', h=.94), Birch=birch(12), Birch2=birch(31, '#93834a', '#5a4d2e', .55),
        Pine=spruce(1), Pine2=spruce(8, '#657150', '#24322b', .92, 6, 2.55), PineTall=spruce(5, '#4f6756', '#192628', 1.12, 8, 2.3), PineTall2=spruce(17, '#53624f', '#1d2926', 1.05, 6, 2.05, tip=1.9), StonePine=stonepine(4), StonePine2=stonepine(19, '#6a6d46', '#282f22'), Cypress=cypress(6), Olive=olive(7), Olive2=olive(27, '#8c8f79', '#434b3d'), Jungle=jungle(3), Jungle2=jungle(13, '#6a713f', '#212c1f'), Palm=palm(2), Palm2=palm(14),
        OakBare=oak(9, winter=True), Oak2Bare=oak(23, '#7c7145', '#2f2c20', wide=1.08, h=.92, winter=True), OakGoldBare=bare(11, leaves=.74, winter=True), OakGold2Bare=bare(29, '#544b43', h=.94, winter=True), BirchBare=birch(12, winter=True), Birch2Bare=birch(31, '#93834a', '#5a4d2e', .55, winter=True), BushBare=bush(2, winter=True), BushDryBare=bush(5, s=.85, winter=True), # what is left of them in winter
        BerryBush=_made(berries, 'a'), StoneDeposit=_made(stone, 'a'), GoldDeposit=_made(gold_ore, 'a'), RockSmall=rock(3), Rock=rock(5, 1), RockLarge=rock(9, 2),
        Bush=bush(2), BushDry=bush(5, '#7d704c', '#3b3626', 4, .85), Fern=fern(3), Reeds=reeds(4), Log=log(5), Stump=stump(6), Trunk=_made(trunk('#4e4037'), 'a'), TrunkBirch=_made(trunk('#bdb9af'), 'a'), Mushrooms=mushrooms(7), Driftwood=driftwood(8), Gull=_made(gull, 'a'), GullWing=_made(wing, 'a'), Crow=_made(crow, 'a'), CrowWing=_made(crow_wing, 'a'))
