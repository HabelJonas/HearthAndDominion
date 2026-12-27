"""Every building stands on whole squares of 3 m. This moves a model to the middle of its plot, makes it a little smaller where it is too large, and gives it ground up to the edge:
packed earth between kerb stones for the Germans, pale paving for the Greeks, and something to look at wherever there is room. -y is the front."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from civ_goods import *
SIDE = 3.
SQUARES = dict(Hearth1=(8, 7), Hearth2=(8, 7), Hearth3=(8, 7), House1=(3, 3), House2=(3, 3), Well=(2, 2), Storehouse=(4, 3), Farm=(6, 5), FisherHut=(3, 2), ForesterLodge=(3, 3), HunterLodge=(3, 3), Workshop=(3, 3), Lookout=(2, 2), Barracks=(5, 4), ArcheryRange=(5, 4), Stable=(5, 4), Smithy=(4, 3), Temple=(4, 5), Dock=(4, 3),
    Bakery=(4, 4), Brewery=(4, 4), Weaver=(4, 4), Tavern=(4, 4), SiegeWorkshop=(5, 4), Castle=(9, 9), ArrowTower=(2, 2), BallistaTower=(2, 2), CatapultTower=(2, 2), FireTower=(2, 2),
    Palatinate=(8, 5), Corvey=(6, 7), Marksburg=(8, 8), Kontor=(7, 5), Armoury=(7, 5), CologneCathedral=(6, 8), AachenCathedral=(6, 8), SwanCastle=(8, 8), Agora=(7, 6), Delphi=(7, 7), LionGate=(7, 6), Pharos=(5, 5), Theatre=(8, 6), Parthenon=(7, 8), Colossus=(6, 6), ZeusOlympia=(7, 7))
GREEKS = ('Agora', 'Delphi', 'LionGate', 'Pharos', 'Theatre', 'Parthenon', 'Colossus', 'ZeusOlympia')
# across, deep, to the right, to the back: only where people work at places that the game knows (Building.cs and ShopPlaces.cs), or where the front needs more room than the back
GIVEN = dict(Hearth1=(.955, .995, 0, 0), Hearth2=(.955, .995, 0, 0), Hearth3=(.955, .995, 0, 0), Well=(1, 1, 0, 0), Farm=(1, 1, 0, 0), FisherHut=(1, 1, 0, -2), Dock=(1, 1, 0, -1.8), Bakery=(1.04, 1, 0, .3), Brewery=(.965, .9, 0, .09), Weaver=(1, .94, 0, .1), Tavern=(1.01, .905, 0, .36), House1=(1, 1, 0, .6), House2=(1, 1, 0, .6), ForesterLodge=(1, 1, 0, .55), HunterLodge=(.96, 1, -.1, .55), Workshop=(.95, .98, .06, .3), Kontor=(1.03, .985, 0, 0))
BARE = ('Hearth1', 'Hearth2', 'Hearth3', 'Castle', 'ArrowTower', 'BallistaTower', 'CatapultTower', 'FireTower', 'Farm') # these reach the edge themselves
HILLS = ('Marksburg', 'SwanCastle', 'Delphi')
G_KERB, H_KERB = ('#9c958c', '#aaa298', '#8f877d'), ('#e2d8c2', '#d8ccb4', '#cbbd9f')
GREENS, FLOWERS = ('#6f8f45', '#7d9d4c', '#628140'), ('#d8586a', '#f0c850', '#f4ead2', '#a870b8', '#e8864a')

# ---------- ground ----------
def base(g, W, D, greek, top=.05, gate=1.5, ground=None, kerb=True):
    c = ground or ('#cdbf9f' if greek else '#8f7e60'); g.box(W-.05, D-.05, top+3, c, (0, 0, -3)); K = H_KERB if greek else G_KERB
    if not kerb: return
    for L, off, rz in ((W, D, 0), (W, D, PI), (D, W, PI/2), (D, W, -PI/2)):
        with g.at(rz=rz):
            x = -L/2+.04
            while x < L/2-.3:
                w = min(g.r.uniform(.85, 1.35) if not greek else 1.0*L/round(L/1.), L/2-.04-x); m = x+w/2; x += w
                if rz == 0 and abs(m) < gate: continue
                if not greek and g.r.random() < .1: continue
                g.box(w-.05, .3 if greek else g.r.uniform(.26, .38), top+(.14 if greek else g.r.uniform(.075, .16)), g.r.choice(K), (m, -off/2+.2, 0), .96)
    for i in range(max(2, round(gate*1.4))): g.box(g.r.uniform(.6, .9), g.r.uniform(.5, .7), top+.03, g.r.choice(K), (g.r.uniform(-gate, gate)*.75, -D/2+.45+.5*(i % 2), 0), .96, g.r.uniform(-.2, .2))

# ---------- small things for the free room ----------
def tuft(g, x, y, s=1., bloom=True, z=.04):
    g.ico(.34*s, g.r.choice(GREENS), (x, y, z+.1*s), (1.25, 1.1, .8), .18, 1, '#4f6a34'); g.ico(.24*s, g.r.choice(GREENS), (x+.3*s, y+.12*s, z+.06*s), (1.2, 1, .8), .18, 0)
    if bloom: c = g.r.choice(FLOWERS); [g.ico(.075*s, c, (x+a*s, y+b*s, z+.4*s), sub=0) for a, b in ((-.16, -.12), (.12, -.2), (.02, .1), (.32, .02))]
def tufts(g, *P): [tuft(g, *p) for p in P]
def hedge(g, x0, y0, x1, y1, h=.75, c='#5d7f3f'):
    L = math.dist((x0, y0), (x1, y1)); n = max(1, round(L/.9)); rz = math.atan2(y1-y0, x1-x0)
    with g.at((x0+x1)/2, (y0+y1)/2, 0, rz=rz): [g.box(L/n*.99, .55, h*g.r.uniform(.94, 1.05), g.r.choice((c, '#67894a', '#547539')), (-L/2+(i+.5)*L/n, 0, 0), .9) for i in range(n)]
def bed(g, x, y, w, d, kind='cabbage', soil='#5f452c'): # a small garden
    g.box(w, d, .2, soil, (x, y, 0), .94); nx, ny = max(1, round(w/.55)), max(1, round(d/.55))
    for i in range(nx):
        for k in range(ny):
            a, b = x+((i+.5)/nx-.5)*(w-.15), y+((k+.5)/ny-.5)*(d-.15)
            if kind == 'cabbage': g.ico(.2, ('#8fb35a', '#7fa34e', '#9a6a8c')[(i+k) % 3], (a, b, .28), (1.1, 1.1, .8), .14, 0)
            elif kind == 'herbs': g.ico(.17, ('#8ea36a', '#9a86b8', '#7d9a55')[(i+2*k) % 3], (a, b, .3), (1, 1, 1.3), .2, 0)
            elif kind == 'saplings': g.beam((a, b, .1), (a, b, .55), .035, '#7a5638', 4); g.lathe([(.05, .4), (.26, .55), (.02, 1.25)], 6, ('#4f8a4a', '#5a9650')[(i+k) % 2], (a, b, 0))
            else: g.ico(.13, FLOWERS[(i*2+k) % 5], (a, b, .36), sub=0); g.ico(.15, GREENS[(i+k) % 3], (a, b, .22), sub=0)
def hive(g, x, y): [g.box(.12, .12, .5, '#6b4a30', (x+a, y+b, 0)) for a in (-.28, .28) for b in (-.22, .22)]; g.box(.8, .66, .08, '#a87a4c', (x, y, .5)); g.lathe([(.34, .58), (.4, .78), (.36, 1.02), (.22, 1.24), (.03, 1.34)], 9, lambda i, j: ('#d8ac58', '#c99a48')[i % 2], (x, y, 0)); g.box(.14, .1, .12, '#2b2017', (x, y-.38, .66))
def barrow(g, x, y, rz=0):
    with g.at(x, y, .06, rz=rz): g.box(.85, 1.15, .42, '#a87a4c', (0, 0, .42), 1.14); wheel(g, 0, -.85, 0, .32); [g.beam((s*.36, -.8, .4), (s*.42, 1.3, .62), .045, '#8a6238', 4) for s in (-1, 1)]; [g.beam((s*.36, .5, .42), (s*.38, .6, 0), .045, '#8a6238', 4) for s in (-1, 1)]; g.ico(.42, '#c9a24a', (0, .02, .82), (1, 1.2, .5), .12, 1)
def rocks(g, x, y, s=1., c=STONE): [g.ico(r*s, c[i % 3], (x+a*s, y+b*s, r*s*.35), (1.15, 1, .8), .16, 1) for i, (a, b, r) in enumerate(((0, 0, .62), (.8, .2, .4), (-.35, .62, .36)))]
def shade(g, x, y, s=1.): # a small tree with a round crown
    g.beam((x, y, 0), (x+.08*s, y, 1.7*s), .13*s, '#7a5638', 6, .09*s); [g.ico(r*s, g.r.choice(('#6f9440', '#7da34a', '#668a3b')), (x+a*s, y+b*s, c*s), (1.05, 1.05, .9), .14, 1, '#4f6c30') for a, b, c, r in ((0, 0, 2.5, .95), (.6, .25, 2.15, .62), (-.55, -.2, 2.2, .66))]

def extras(g, k, greek):
    pots = lambda *P: [pot(g, *p) for p in P]; fence_ = fenceW if greek else fence; tree = (lambda x, y, s=1.: cypr(g, x, y, .04, s)) if greek else (lambda x, y, s=1.: spruce(g, x, y, .04, s)); W, D = (n*SIDE/2 for n in SQUARES[k])
    if k.startswith('House'):
        two = k[-1] == '2'
        if greek: fence_(g, ((-4.1, -4.2), (-1.7, -4.2)), .5); fence_(g, ((.9, -4.2), (4.1, -4.2)), .5); bed(g, 2.6, -3.5, 2.3, .7, 'herbs' if two else 'flowers'); tufts(g, (-3.4, -3.6, .8), (-4.1, 3.9, .8), (4.1, 4., .9)); two and olive(g, -3.6, -3.2, .04, .62)
        else: fence(g, ((-4.2, -4.2), (-1.8, -4.2)), .8); fence(g, ((.4, -4.2), (4.2, -4.2)), .8); bed(g, 2.4, -3.45, 2.9, .8, 'flowers' if two else 'cabbage'); tufts(g, (-3.5, -3.6, .9), (-4.1, 3.9, .8), (4.1, 2.8, .8)); hive(g, -4., 1.2) if not two else tuft(g, -4.1, .4, .9)
    elif k == 'Storehouse': barrel(g, 5.4, .8, .05, 1.); barrel(g, 5.45, 1.9, .05, .85) if not greek else pots((5.4, 2., .05, 1.1), (5.4, 3.1, .05, .9)); barrow(g, -5.3, .2, .15); tufts(g, (-5.4, 3.7, .8), (5.4, -3.8, .8), (-5.5, 2.4, .7))
    elif k == 'ForesterLodge': bed(g, -2.7, -3.45, 2.7, 1.2, 'saplings'); bed(g, 2.7, -3.45, 2.7, 1.2, 'saplings'); tufts(g, (4.05, 4., .8, False), (-4.1, 3.9, .7, False))
    elif k == 'HunterLodge': hay(g, -3.4, -3.6, 0, .55); tufts(g, (3.9, -3.9, .9, False), (-1.7, -3.9, .7, False), (4.1, 1.8, .8), (-4.1, 4., .8)); rocks(g, 3.8, 3.9, .55, H_KERB if greek else G_KERB)
    elif k == 'Workshop': barrow(g, 2.2, -3.7, 1.5); [g.beam((-3.9+.0*i, -3.55-.24*i, .16), (-1.3, -3.6-.24*i, .16), .12, '#b98d5c', 5) for i in range(3)]; tufts(g, (4., 4.1, .7), (-4., 4.1, .8))
    elif k == 'Lookout': tufts(g, (2.4, -2.4, .8), (-2.4, 2.3, .8), (-2.45, -2.3, .6)); rocks(g, 2.2, 2.2, .5, H_KERB if greek else G_KERB)
    elif k == 'Barracks': tufts(g, (-7., 5.4, .9), (7., 5.4, .9), (-7.1, 1.4, .7), (7.1, -1.8, .7)); bed(g, -4.2, 5.55, 4., .5, 'flowers')
    elif k == 'ArcheryRange': tufts(g, (-7.1, 5.4, .9), (7.1, 5.3, .8), (7.1, 1.8, .8), (-7.1, -2., .7)); hay(g, -6.9, 2.6, 0, .45)
    elif k == 'Stable': tufts(g, (-7.1, 5.4, .8), (7.1, 5.4, .8)); trough(g, 0, -5.5, .05); hay(g, -6.9, 2.6, 0, .5)
    elif k == 'Smithy':
        [g.ico(.5*s, c, (-5.45+a, 1.6+b, .15), (1.1, 1.2, .8), .2, 1) for a, b, s, c in ((0, 0, 1., '#2f2b2a'), (.1, .75, .8, '#3a3634'), (-.05, -.6, .7, '#272423'))]; trough(g, 5.5, .8, .05, PI/2); tufts(g, (5.4, 3.9, .8), (-5.4, -3.9, .7), (5.4, -3.9, .7))
        with g.at(-5.45, 3.6, .04, rz=PI/2): [g.beam((-.6, a, .14+b), (.6, a, .14+b), .14, '#8a5a34', 6) for a, b in ((-.28, 0), (0, 0), (.28, 0), (-.14, .25), (.14, .25))]
    elif k == 'Temple':
        for s in (-1, 1): hedge(g, s*5.5, -3.6, s*5.5, 2.4, .6) if not greek else tree(s*5.4, 0, .75); bed(g, s*3.6, -6.8, 2.6, .7, 'flowers'); tuft(g, s*5.4, 6.8, .9)
    elif k == 'Bakery': tufts(g, (5.5, 5.3, .8), (-5.5, 5.4, .8), (5.5, -5.4, .7)); barrow(g, 5.3, 1.6, .1)
    elif k in ('Brewery', 'Weaver', 'Tavern'): tufts(g, (5.6, 5.6, .7), (-5.6, 5.6, .7), (5.6, 2., .6), (-5.6, 1.9, .6))
    elif k == 'SiegeWorkshop': tufts(g, (-7.1, 5.5, .8), (7.1, 5.5, .8))
    elif k == 'Dock': barrel(g, 5.2, -2.6, .2, 1.); crate(g, -5.1, -3.6, .2, .9, .2); [g.cyl(.16, .2, .6, 7, '#4a3626', (x, -4.1, .1)) for x in (-5.6, 1.4, 5.6)]
    elif k == 'FisherHut': [g.cyl(.14, .18, .55, 7, '#4a3626', (x, -2.6, .1)) for x in (-4.1, 4.1)]; g.ico(.55, '#8f8468', (3.9, 1.9, .3), (1, 1.3, .55), .12, 1); [g.ico(.13, '#c9743a', (3.6+.25*i, 1.5+.3*i, .6), sub=0) for i in range(4)]
    elif k == 'Palatinate':
        for s in (-1, 1): hedge(g, s*11.4, -6.6, s*11.4, 3.2, .8); bed(g, s*7.4, -6.7, 5., .8, 'flowers')
    elif k == 'Corvey':
        for s in (-1, 1): hedge(g, s*8.4, -9.6, s*8.4, -3., .7); bed(g, s*8.2, 1.4, .9, 5.4, 'herbs'); tree(s*8., 9.2, .9); tree(s*8.2, 6.6, .7); bed(g, s*4.4, -9.8, 4.6, .7, 'flowers')
    elif k == 'Kontor': tufts(g, (9.8, 6.6, .9), (-9.8, 6.6, .9), (9.9, 2., .7), (-9.9, 1.4, .7)); [barrel(g, 9.7, y, .05, 1.) for y in (-1., -2.1)]; barrow(g, 9.4, -6.2, .6)
    elif k == 'Armoury': tufts(g, (9.9, 6.7, .9), (-9.9, 6.7, .9)); [hedge(g, s*9.9, 0, s*9.9, 5., .7) for s in (-1, 1)]
    elif k in ('CologneCathedral', 'AachenCathedral'):
        for s in (-1, 1): hedge(g, s*8.3, -10.9, s*8.3, -3.4, .7); tree(s*7.9, 10.6, 1.1); tree(s*8.1, 7.8, .85); bed(g, s*5.4, -11.2, 4.6, .8, 'flowers')
    elif k in HILLS:
        T = [(sx*(W-1.5), sy*(D-1.5)) for sx in (-1, 1) for sy in (-1, 1)]
        for i, (x, y) in enumerate(T): tree(x, y, 1.25-.12*i); tree(x-math.copysign(1.5, x), y+math.copysign(.5, y), .8); rocks(g, x+math.copysign(.3, x), y-math.copysign(1.9, y), .9, ('#b3a58c', '#bfb298', '#a89a80') if greek else ('#8d8478', '#9a9184', '#a39a8c')); tufts(g, (x+math.copysign(.6, x), y+math.copysign(.7, y), 1.), (x-math.copysign(2.7, x), y+math.copysign(.8, y), .9))
    elif k == 'Agora': tufts(g, (-9.9, 8.3, .9), (9.9, 8.3, .9)); [bed(g, s*6.6, -8.3, 4.4, .7, 'flowers') for s in (-1, 1)]
    elif k == 'LionGate': [tree(s*9.4, 8., 1.) for s in (-1, 1)]; [rocks(g, s*9.6, -8., .8, ('#c8b48c', '#b9a57e', '#d6c39c')) for s in (-1, 1)]; tufts(g, (-7.4, 8.3, .9), (7.4, 8.3, .9), (-6.8, -8.3, .8), (6.8, -8.3, .8))
    elif k == 'Theatre':
        for s in (-1, 1): tree(s*10.6, 7.6, 1.3); tree(s*11.1, 5., 1.); tree(s*8.6, 8.2, .9); olive(g, s*10.6, -6., .04, 1.); bed(g, s*8.6, -8.3, 5., .7, 'flowers'); tuft(g, s*11.2, -8.2, .9)
    elif k == 'Parthenon': [tree(s*9.7, y, 1.05) for s in (-1, 1) for y in (-4., 0., 4.)]; [bed(g, s*7., -11.3, 5., .7, 'flowers') for s in (-1, 1)]
    elif k == 'Pharos': tufts(g, (-7., -7., .8), (7., -7., .8), (7., 7., .8), (-7., 7., .8))
    elif k == 'ZeusOlympia': [tree(s*9.8, y, 1.) for s in (-1, 1) for y in (-6., -2., 2., 6.)]
    elif k == 'Colossus': tufts(g, (-8.4, 0, .8), (8.4, 0, .8), (0, 8.4, .8))

def low(g, n=0): return [v for v in g.v[n:] if -.3 < v[2] < 2.9]
def place(g, fn, name):
    k = name[6:] if name.startswith('German') else name[5:] if name.startswith('Greek') else name
    if k not in SQUARES: fn(g); return
    greek = name.startswith('Greek') or k in GREEKS; W, D = (n*SIDE for n in SQUARES[k]); sea = k in ('FisherHut', 'Dock'); up = 0 if k in BARE or sea or k in HILLS else .05
    if k in GIVEN: sx, sy, dx, dy = GIVEN[k]
    else:
        t = Geo(3, .06); n = len(SMOKE); fn(t); del SMOKE[n:]; P = low(t); a, b, c, d = min(p[0] for p in P), max(p[0] for p in P), min(p[1] for p in P), max(p[1] for p in P); sx, sy = min(1, (W-.1)/(b-a)), min(1, (D-.1)/(d-c)); dx, dy = -(a+b)/2*sx, -(c+d)/2*sy
        print('FITS %-18s %.1f x %.1f on %d x %d: scale %.3f %.3f, moved %.2f %.2f' % (name, b-a, d-c, W, D, sx, sy, dx, dy))
    with g.at(dx, dy, up, sc=(sx, sy, 1)): fn(g)
    if k not in BARE: base(g, W, D, greek, .14 if sea else .05, 1.6 if W < 14 else 2.6, ('#a39c68' if greek else '#7f9150') if k in HILLS else ('#d8ccb4' if greek else '#9a9187') if sea else None, not sea)
    extras(g, k, greek); P = [p for p in g.v if .1 < p[2] < 3.5 and (not sea and not k.startswith('Hearth') or p[1] > -D/2)]; a, b, c, d = min(p[0] for p in P), max(p[0] for p in P), min(p[1] for p in P), max(p[1] for p in P)
    if max(-a, b) > W/2+.12 or max(-c, d) > D/2+.12: print('OVER  %-18s x %.2f..%.2f of %.1f, y %.2f..%.2f of %.1f' % (name, a, b, W/2, c, d, D/2))

if __name__ == '__main__': # pictures: blender -b --factory-startup -P plots.py -- out.png name ...
    import fortress; out, *names = sys.argv[sys.argv.index('--')+1:]; reset(); look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7); link = bpy.context.scene.collection.objects.link
    F = {**{'German'+k: f for k, f in {**GERMAN, **GERMAN_GOODS, **fortress.GERMAN_WALLS}.items()}, **{'Greek'+k: f for k, f in {**GREEK, **GREEK_GOODS, **fortress.GREEK_WALLS}.items()}, **LANDMARKS}; x = y = high = 0; line = []; wide = 0; limit = float(os.environ.get('WIDE', 60))
    grid = bpy.data.materials.new('grid'); grid.use_nodes = True; grid.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.5, .52, .3, 1)
    for n in names:
        o = build(F[n], n); link(o); k = n[6:] if n.startswith('German') else n[5:] if n.startswith('Greek') else n; W, D = (s*SIDE for s in SQUARES.get(k, (5, 2 if k == 'Gate' else 1)))
        if x+W > limit and x: x = 0; y -= high+3; high = 0
        o.location = (x+W/2, y-D/2, 0); high = max(high, D)
        for i in range(round(W/3)+1): # the squares around it
            bpy.ops.mesh.primitive_cube_add(size=1, location=(x+i*3, y-D/2, .0)); bpy.context.object.scale = (.07, D+1.6, .03); bpy.context.object.data.materials.append(grid)
        for i in range(round(D/3)+1): bpy.ops.mesh.primitive_cube_add(size=1, location=(x+W/2, y-i*3, .0)); bpy.context.object.scale = (W+1.6, .07, .03); bpy.context.object.data.materials.append(grid)
        x += W+3; wide = max(wide, x-3)
    tall = -y+high; s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 40; s.cycles.use_denoising = True; s.render.resolution_x = 1900; s.render.resolution_y = int(min(1900, 1900*(tall*.8+14)/(wide+8))); s.view_settings.view_transform = 'Standard'
    bpy.ops.mesh.primitive_plane_add(size=900, location=(0, 0, -.02)); pl = bpy.context.object; m = bpy.data.materials.new('gr'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.17, .26, .08, 1); pl.data.materials.append(m)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); link(cam); s.camera = cam; v = Vector((.12, -1, 1.15)).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); cam.location = Vector((wide/2, -tall/2, 3))+v*300; cd.clip_end = 900; cd.ortho_scale = max(wide+8, (wide+8)*1.0); s.render.filepath = out; bpy.ops.render.render(write_still=True)
