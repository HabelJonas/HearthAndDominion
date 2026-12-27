# blender -b --factory-startup -P export_game.py -- <models|icons>
# Game models and UI icons for Unity. Unity forward (+Z) is Blender -Y, 1 unit = 1 m.
# Vertex alpha is the team colour mask: red cloth and roofs get alpha 0 and take the owner's colour in the shader.
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
from hd_kit import *; import hd_ships, hd_world
import hd_kit; real_person = hd_world.person; nothing = lambda *a, **k: None
for m in (hd_ships, hd_world): m.smoke = nothing
from hd_ships import *; from hd_world import *
hd_world.person = hd_ships.person = nothing; import civ_buildings, civ_goods, civ_units, nature, remains, fortress, ramparts, siege, troops; from civ_units import *
ROOT = os.path.join(HERE, '..', '..', 'Assets'); mode = sys.argv[sys.argv.index('--')+1]; ONLY = os.environ.get('ONLY', '').split() # a few models or icons by name, all without it
reset(); look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7); TEAM = '#c23b2c'

def rename(o, n): o.name = n; o.data.name = n; return o
def geo(fn, name, seed=3, jit=.06):
    g = Geo(seed, jit); fn(g); return g.obj(name, False)

def site(g):
    g.box(9, 7, 2.6, '#a08a68', (0, 0, -2.4), .97)
    for x in (-4, 4):
        for y in (-3, 3): g.box(.3, .3, 4.4, '#8a6238', (x, y, .1))
    for z in (2., 4.2):
        for y in (-3, 3): g.beam((-4.4, y, z), (4.4, y, z), .13, '#a87c4c')
        for x in (-4, 4): g.beam((x, -3.4, z), (x, 3.4, z), .13, '#a87c4c')
    g.beam((-4, -3, .2), (4, -3, 4.2), .1, '#a87c4c'); g.box(3.4, 2.4, .2, '#b58a58', (-2, 1.4, 4.2)); crate(g, 1.6, -.6, .2, 1.3, .3)
    for i in range(3): g.beam((-3+i*.5, -1.5, .4), (-3+i*.5, 1.8, .4), .2, '#b07c44', 6)

def berries(g):
    g.ico(1.25, '#5f9a3c', (0, 0, .6), (1.15, 1.1, .85), .14, 1, '#3f7430'); g.ico(.85, '#6fae44', (1.1, .4, .45), (1, 1, .85), .14, 1, '#3f7430')
    for i in range(22): a = i*2.4; z = .25+1.25*(i/22); k = 1.32*math.sqrt(max(.05, 1-((z-.6)/1.12)**2)); g.ico(.17, '#d8344a', (k*math.cos(a), k*math.sin(a), z), sub=0)
def stone(g):
    for x, y, r in ((0, 0, 1.7), (1.9, .7, 1.1), (-1.5, 1.1, 1.05), (.6, -1.6, .9)): g.ico(r, '#a7a5a8', (x, y, r*.35), (1.1, 1, .95), .2, 1, '#77757c')

def bucket(g, x, y, z, s=1., full=True):
    with g.at(x, y, z, sc=s):
        g.cyl(.3, .4, .62, 9, '#a87a4c', cap=False); g.cyl(.3, .3, .05, 9, '#8a5a30'); g.cyl(.37, .39, .08, 9, '#4a4f55', (0, 0, .14), cap=False); g.cyl(.4, .41, .08, 9, '#4a4f55', (0, 0, .46), cap=False)
        if full:
            g.cyl(.37, .37, .05, 9, '#5b8793', (0, 0, .5))
        else: g.cyl(.31, .31, .05, 9, '#5b3a22', (0, 0, .1))
        g.beam((-.4, 0, .6), (0, 0, .98), .03, '#4a4f55'); g.beam((.4, 0, .6), (0, 0, .98), .03, '#4a4f55')
def well_bucket(g): bucket(g, 0, 0, -.98, .9); g.beam((0, 0, -.1), (0, 0, 2.2), .035, '#d9c79a')
def fire_bucket(full): return lambda g: bucket(g, 0, 0, -.69, .7, full) # carried by the handle, origin in the hand
def burning_arrow(g): # rags and pitch burn behind the head, the wind lays the flame back
    arrow(g); g.cyl(.075, .075, .2, 6, '#5a4632', (0, -.36, -.1))
    with g.at(0, -.42, 0, rx=-1.15): fire(g, 0, 0, -.12, .42)
def roof_fire(g): # a bundle of tongues that lean together, open below, to stand on a roof or lick out of a window
    for i, (x, y, w, h, n) in enumerate(((0, 0, .46, 2.0, 6), (.46, .16, .36, 1.35, 5), (-.36, .34, .36, 1.55, 5), (.12, -.46, .35, 1.2, 5), (-.5, -.24, .3, .95, 5))):
        lean = (-x*.45+g.r.uniform(-.16, .16), -y*.45+g.r.uniform(-.16, .16)); turn = g.r.uniform(0, 1)
        for q, top, c, e in ((1, .62, '#ff6a0c', .7), (.76, .83, '#ff9c18', .95), (.46, 1, '#ffdb52', 1.25)):
            ring = lambda z, r: [(x+lean[0]*max(0, z)**1.4+r*math.cos(turn+q*2+2*PI*k/n), y+lean[1]*max(0, z)**1.4+r*math.sin(turn+q*2+2*PI*k/n), z*h if z > 0 else z) for k in range(n)]
            with g.mat(emit=e): g.loft([ring(-.4, w*q*.85), ring(.2*top, w*q*1.08), ring(.55*top, w*q*.66), ring(top, .015)], c)
def load_wood(g): # carried on the shoulder, origin at the shoulder
    for y, z in ((-.13, 0), (.13, 0), (0, .22)): g.beam((-.85, y, z), (.85, y, z), .125, '#8a5a34', 7); g.beam((-.87, y, z), (-.86, y, z), .1, '#ecc68c', 7); g.beam((.86, y, z), (.87, y, z), .1, '#ecc68c', 7)
def load_food(g): # basket on the back
    g.cyl(.24, .36, .55, 9, '#c79a5a', cap=False); g.cyl(.36, .38, .07, 9, '#a87a44', (0, 0, .5)); 
    for i in range(9): a = i*2.4; g.ico(.12, ('#d8344a', '#e0b060', '#7fb83f')[i % 3], (.2*math.cos(a)*(i > 0), .2*math.sin(a)*(i > 0), .6+.05*(i % 2)), sub=0)
def load_water(g): # yoke with two buckets
    g.beam((-1.05, 0, .1), (1.05, 0, .1), .06, '#8a6238', 6)
    for s in (-1, 1): g.beam((s*1., 0, .1), (s*1., 0, -.42), .025, '#d9c79a'); bucket(g, s*1., 0, -1.12, .75)
def load_stone(g):
    g.box(.72, .56, .1, '#8a6238', (0, 0, 0)); 
    for x, y, z, r in ((-.17, 0, .24, .24), (.2, .06, .22, .2), (.02, -.05, .46, .19)): g.ico(r, '#a7a5a8', (x, y, z), (1.1, 1, .9), .18, 0, '#77757c')
def tool(kind):
    def f(g): # origin in the hand, handle along +Z, working side towards -Y
        if kind == 'rod': g.beam((0, 0, -.35), (0, 0, 2.5), .045, '#c9a56a', 5, .014); g.cyl(.06, .06, .3, 6, '#6b4426', (0, 0, -.2)); return
        if kind != 'basket': g.beam((0, 0, -.35), (0, 0, .85), .05, '#caa06a', 5)
        if kind == 'axe': g.face([(.03, -.02, .84), (.03, -.02, .6), (.0, -.42, .48), (.0, -.42, .92)], '#c3ccd2'); g.face([(-.03, -.02, .84), (-.03, -.02, .6), (.0, -.42, .48), (.0, -.42, .92)], '#9aa5ad'); g.box(.14, .2, .24, '#6d767d', (0, 0, .6))
        elif kind == 'pick': g.beam((0, 0, .8), (0, -.52, .62), .07, '#8d979f', 4, .01); g.beam((0, 0, .8), (0, .5, .64), .07, '#8d979f', 4, .02)
        elif kind == 'hoe': g.beam((0, 0, .8), (0, 0, 1.15), .045, '#caa06a', 5); g.beam((0, 0, 1.1), (0, -.09, 1.12), .035, '#6d767d', 4); [g.face([(-.13, -.05, 1.15-o), (.13, -.05, 1.15-o), (.1, -.36, 1.02-o), (-.1, -.36, 1.02-o)][::k], c) for o, k, c in ((0, 1, '#c3ccd2'), (.012, -1, '#9aa5ad'))]
        elif kind == 'scythe':
            g.beam((0, 0, -.5), (0, 0, 1.25), .045, '#caa06a', 5); g.beam((0, 0, .05), (0, -.17, .1), .03, '#8a6238', 4); P = [(0, 0, 1.22), (0, -.35, 1.3), (0, -.72, 1.22), (0, -1.02, 1.02)]; Q = [(0, 0, 1.08), (0, -.32, 1.17), (0, -.68, 1.12), (0, -1.02, 1.02)]
            for i in range(3): [g.face([(s*.012, *P[i][1:]), (s*.012, *P[i+1][1:]), (s*.012, *Q[i+1][1:]), (s*.012, *Q[i][1:])][::s], '#c3ccd2' if s > 0 else '#9aa5ad') for s in (1, -1)]
        elif kind == 'basket': g.cyl(.17, .26, .3, 9, '#c79a5a', (0, 0, -.38), cap=False); g.cyl(.17, .17, .03, 9, '#a87a44', (0, 0, -.38)); g.cyl(.26, .275, .05, 9, '#a87a44', (0, 0, -.1), cap=False); [g.beam(a, b, .02, '#a87a44', 4) for a, b in (((-.26, 0, -.08), (-.14, 0, .06)), ((-.14, 0, .06), (.14, 0, .06)), ((.14, 0, .06), (.26, 0, -.08)))]; [g.ico(.07, '#e23a50' if i % 3 else '#b32640', (.13*math.cos(i*1.3), .13*math.sin(i*1.3), -.12), sub=0) for i in range(6)]
        else: g.box(.24, .44, .24, '#8d979f', (0, -.04, .68))
    return f
def flotsam(g): # floats, the waterline is z=0
    crate(g, 0, 0, -.55, 1.9, .3); crate(g, 1.9, .9, -.7, 1.3, .9); barrel(g, -1.8, .7, -.6, 1.5); 
    with g.at(1.1, -1.9, .05, ry=PI/2, rz=.5): barrel(g, 0, 0, 0, 1.35)
    for a, b in (((-2.8, -1.3), (.2, -2.3)), ((-1.6, 2.2), (2.2, 2.5))): g.beam((*a, .05), (*b, .12), .17, '#96693e')
    g.beam((-.2, 1.2, -.4), (-.6, 1.5, 2.6), .1, '#5d4028', 6); g.face([(-.35, 1.3, 1.1), (-.55, 1.45, 2.5), (.9, 1.7, 2.1), (.8, 1.6, 1.2)], '#f1e6d2')

def walls(): return {side+k: civ_buildings.build(f, side+k) for side, d in (('German', {**fortress.GERMAN_WALLS, **ramparts.GERMAN_PIECES}), ('Greek', {**fortress.GREEK_WALLS, **ramparts.GREEK_PIECES})) for k, f in d.items()}
def plants(): return {**nature.nature(), **remains.remains()}
def models():
    N = plants(); hd_kit.AGE = 1. # plants have their own late colours
    P = dict(WellBucket=geo(well_bucket, 'a'), LoadWood=geo(load_wood, 'a'), LoadFood=geo(load_food, 'a'), LoadWater=geo(load_water, 'a'), LoadStone=geo(load_stone, 'a'), Flotsam=geo(flotsam, 'a'), ConstructionSite=geo(site, 'a'), ToolBucket=geo(fire_bucket(False), 'a'), ToolBucketFull=geo(fire_bucket(True), 'a'), FireArrow=geo(burning_arrow, 'a'), RoofFire=geo(roof_fire, 'a'), **{'Tool'+k.title(): geo(tool(k), 'a') for k in ('axe', 'pick', 'rod', 'hammer', 'hoe', 'scythe', 'basket')}, **{k: geo(f, 'a') for k, f in {**WEAPONS, **PROPS, **fortress.PARTS, **civ_goods.LOADS}.items()})
    return {'Buildings': {**civ_buildings.buildings(), **civ_goods.goods(), **walls()}, 'Siege': {k: geo(f, 'a') for k, f in siege.ENGINES.items()}, 'Units': {k: geo(f, 'a') for k, f in U.items()}, 'Nature': N, 'Props': P, 'Ships': {**ships(), 'Hearthbearer': ship()}}
def ship(): return turned(hd_ships.hearthbearer().obj('Hearthbearer', False))

RIGS = {}
def mapped(me, values): # one uv layer for every pair of numbers a corner carries
    for i, v in enumerate(values): me.uv_layers.new(name='UV%d' % i).data.foreach_set('uv', np.asarray(v, 'f').ravel())
def waving(me, B): # how far a corner of a flag is from its pole
    out = np.zeros(len(me.loops)); bone = np.empty(len(me.loops), 'i'); me.attributes['bone'].data.foreach_get('value', bone); names = list(B)
    for i, l in enumerate(me.loops):
        n = names[bone[i]] if bone[i] < len(names) else ''
        if n.startswith('Flag'): out[i] = abs(me.vertices[l.vertex_index].co.x-B[n[:-1]+'a'][0])
    return out
def prepare(o, name, sub=''):
    me = o.data; rename(o, name); g = lambda k: np.array([d.value for d in me.attributes[k].data]); e, m, t = g('emit'), g('metal'), g('trans')
    idx = np.where(e > 0, 2, np.where(m > 0, 1, np.where(t > .3, 3, 0))).astype('i'); used = sorted(set(idx.tolist())); me.materials.clear()
    for k in used: n = ('HD_Paint', 'HD_Metal', 'HD_Glow', 'HD_Sail')[k]; me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
    me.polygons.foreach_set('material_index', np.searchsorted(used, idx).astype('i'))
    a = np.empty(len(me.loops)*4, 'f'); ca = me.color_attributes['Col']; ca.data.foreach_get('color', a); a = a.reshape(-1, 4); lit = np.repeat(e > 0, [p.loop_total for p in me.polygons])
    r = np.maximum(a[:, 0], 1e-6); a[:, 3] = np.where((a[:, 0] > .2) & (a[:, 1]/r < .16) & (a[:, 2]/r < .16) & ~lit, 0, 1); ca.data.foreach_set('color', a.ravel())
    B = eval(o['bones']) if 'bones' in o else {}
    built = sub == 'Buildings' or name == 'ConstructionSite' or name.startswith('Old')
    if B and not built: bone = np.empty(len(me.loops), 'i'); me.attributes['bone'].data.foreach_get('value', bone); mapped(me, [np.c_[bone, np.zeros(len(bone))]]); RIGS[name] = B
    elif built: # which piece a corner belongs to: when it is set in place, a random number, and its centre in Unity's axes
        piece = g('piece'); _, piece = np.unique(piece, return_inverse=True); V = np.array([v.co[:] for v in me.vertices]); n = piece.max()+1; lo = np.full(n, 1e9); mid = np.zeros((n, 3)); cnt = np.zeros(n)
        for p in me.polygons:
            q = V[list(p.vertices)]; k = piece[p.index]; lo[k] = min(lo[k], q[:, 2].min()); mid[k] += q.sum(0); cnt[k] += len(q)
        mid /= cnt[:, None]; rank = np.argsort(np.argsort(lo+mid[:, 2]*.25+np.random.RandomState(1).rand(n)*.5))/max(1, n-1); dice = np.random.RandomState(2).rand(n); k = np.repeat(piece, [p.loop_total for p in me.polygons]); mapped(me, [np.c_[rank[k], dice[k]], np.c_[-mid[k, 0], -mid[k, 1]], np.c_[mid[k, 2], waving(me, B)]])
    if 'bones' in o: del o['bones']
    for k in ('emit', 'metal', 'trans', 'piece', 'bone'):
        if k in me.attributes: me.attributes.remove(me.attributes[k])
    me.color_attributes.active_color = me.color_attributes['Col']; me.color_attributes.render_color_index = 0; return o
def export(o, sub):
    d = os.path.abspath(os.path.join(ROOT, 'Art', 'Models', sub)); os.makedirs(d, exist_ok=True); bpy.context.scene.collection.objects.link(o)
    for x in bpy.data.objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(d, o.name+'.fbx'), use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', colors_type='SRGB', mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
    print('EXPORTED', sub, o.name, 'tris', sum(len(p.vertices)-2 for p in o.data.polygons), [round(v, 1) for v in o.dimensions]); bpy.context.scene.collection.objects.unlink(o)

if mode == 'nature':
    for n, o in plants().items(): export(prepare(o, n), 'Nature')
elif mode == 'models':
    for sub, d in models().items():
        for n, o in d.items():
            prepare(o, n, sub)
            if not ONLY or n in ONLY: export(o, sub)
    rows = ['            ["%s"] = new Bone[] { %s },' % (n, ', '.join('new("%s", %.3ff, %.3ff, %.3ff)' % (k, -x, z, -y) for k, (x, y, z) in B.items())) for n, B in RIGS.items()]
    open(os.path.join(ROOT, 'Scripts', 'Runtime', 'Animation', 'Rigs.cs'), 'w').write('using System.Collections.Generic;\n\nnamespace HearthAndDominion\n{\n    /// <summary>The joints of every figure and ship. Written by concept-art/source/export_game.py.</summary>\n    public static class Rigs\n    {\n        public static readonly Dictionary<string, Bone[]> All = new()\n        {\n' + '\n'.join(rows) + '\n        };\n    }\n}\n')
else:
    S = {}; hd_kit.AGE = 1.
    def ic(name, fn): S['icon-'+name] = geo(fn, 'icon-'+name)
    def logs(g):
        for x, z in ((-.62, 0), (.62, 0), (0, 1.05)):
            g.beam((x, -1.7, z), (x, 1.7, z), .58, '#8a5a34', 9)
            with g.at(x, -1.72, z, rx=PI/2): g.cyl(.46, .46, .06, 9, '#ecc68c'); g.cyl(.26, .26, .09, 9, '#d3a164')
    def food(g): # a roast leg on the bone
        with g.at(0, 0, 1.2, ry=.62):
            with g.at(ry=PI/2): g.lathe([(.05, -1.5), (.62, -1.42), (1.0, -1.05), (1.12, -.5), (1.0, .1), (.7, .7), (.42, 1.15), (.3, 1.4)], 11, lambda i, j: ('#a8642f', '#8f5126', '#b87538')[(i*2+j) % 3]); g.lathe([(.3, 1.38), (.17, 1.5), (.15, 2.15), (.1, 2.2)], 7, '#e2d6ba')
            [g.ico(.24, '#ece2c8', (2.22, 0, s*.17), (1, .9, .9), .03, 1) for s in (-1, 1)]
    def drop(g):
        with g.mat(emit=.35): g.lathe([(.05, 3.1), (.45, 2.2), (.95, 1.3), (1.12, .7), (.85, .1), (.3, -.2)], 9, lambda i, j: ('#3d7086', '#2c5a72', '#5b8a99')[(i+j) % 3])
    def coins(g):
        for x, y, n in ((-.7, .3, 5), (.75, .2, 3), (0, -.8, 2)):
            for i in range(n): g.cyl(.72, .72, .2, 12, ('#c39a45', '#a57f35')[i % 2], (x+.05*(i % 2), y, i*.23))
    def faith(g):
        with g.mat(emit=.5): g.ico(.75, '#d8bc7a', (0, 0, 1.5), (1, 1, 1), .02, 2)
        with g.mat(emit=.25): [g.beam((1.*math.cos(a), 0, 1.5+1.*math.sin(a)), (1.75*math.cos(a), 0, 1.5+1.75*math.sin(a)), .17, '#94702f', 5, .03) for a in [i*PI/5 for i in range(10)]]
    def flame_i(g): bowl(g, 0, 0, 0, 1.)
    def meal(g):
        g.lathe([(.55, 0), (1.15, .35), (1.45, .95), (1.3, .95), (1., .6)], 12, lambda i, j: ('#a87244', '#96643a')[(i+j) % 2]); g.cyl(1.3, 1.3, .06, 12, '#d98a3a', (0, 0, .78))
        for i in range(6): a = i*1.05; g.ico(.25, ('#8fbf45', '#e8c04a', '#c8502f')[i % 3], (.7*math.cos(a), .7*math.sin(a), .85), sub=0)
        g.beam((.4, .2, .9), (1.5, .9, 2.2), .09, '#d9b27c', 5)
    def boots(g):
        for x in (-.6, .6): g.box(.8, .9, 1.9, '#7a4a2a', (x, .3, .2), .92); g.box(.84, 1.7, .75, '#8a5632', (x, -.1, .15), .9); g.box(.9, 1.8, .18, '#3a2a1c', (x, -.1, 0)); g.box(.9, 1., .3, '#c79a62', (x, .3, 1.9))
    def tilt(fn, s=1., ry=.6, rz=PI/2): # shows a flat thing from its broad side
        def f(g):
            with g.at(ry=ry, rz=0, sc=s):
                with g.at(rz=rz): fn(g)
        return f
    def two(a, b, s=1.):
        def f(g):
            for k, fn in ((1, a), (-1, b)):
                with g.at(0, .15*k, 0, ry=.62*k, sc=s):
                    with g.at(rz=PI/2*k): fn(g)
        return f
    def bell(g): g.lathe([(1., 0), (.95, .3), (.62, 1.), (.5, 1.6), (.2, 1.9)], 10, GOLD); g.ico(.24, '#8a6a2a', (0, 0, -.05), sub=1); g.beam((-.8, 0, 2.05), (.8, 0, 2.05), .13, TIM)
    def bed(g): g.box(1.5, 2.6, .5, '#8a5a34'); g.box(1.4, 2.2, .3, '#b9382c', (0, -.15, .5)); g.box(1.2, .6, .35, '#f4ead2', (0, .85, .5)); g.box(1.6, .2, 1.4, '#6b4426', (0, 1.35, 0))
    def cellar(g): barrel(g, -.3, 0, 0, 1.6); barrel(g, .75, -.4, 0, 1.2)
    def shaft_i(g): pail(g, 0, 0, 0, 2.2); g.beam((-.85, 0, 1.3), (0, 0, 2.3), .06, '#4a4f55'); g.beam((.85, 0, 1.3), (0, 0, 2.3), .06, '#4a4f55')
    def cart(g): g.box(1.5, 2.4, .7, '#a87a4c', (0, 0, .8), 1.1); wheel(g, -.95, -.2, 0, .7); wheel(g, .95, -.2, 0, .7); g.beam((-.5, -1.2, 1.1), (-.5, -2.4, .8), .09, TIM); g.beam((.5, -1.2, 1.1), (.5, -2.4, .8), .09, TIM); [g.ico(.45, c, (x, y, 1.6), sub=1) for x, y, c in ((-.3, .5, '#d9c08a'), (.35, -.1, '#cdb27a'), (-.2, -.6, '#d9c08a'))]
    def fish_i(g):
        with g.mat(emit=.05): g.ico(1., '#6f8a90', (0, 0, 1), (1.5, .5, .75), .04, 1, '#3f565e'); g.face([(-1.3, 0, 1), (-2.1, 0, 1.7), (-2.1, 0, .3)], '#526a72'); g.ico(.13, '#1c1a1a', (.95, -.38, 1.15), sub=0)
        g.face([(0, 0, 1.7), (.4, 0, 2.2), (-.5, 0, 1.7)], '#526a72')
    def sapling(g): g.ico(1., '#8a5f3a', (0, 0, 0), (1.1, 1.1, .5), .1, 1); g.beam((0, 0, .3), (0, 0, 1.7), .1, '#7a5638'); [g.ico(.55, '#7fc04a', (x, 0, z), (1.3, .6, .6), .05, 1) for x, z in ((-.55, 1.6), (.55, 1.9), (0, 2.4))]
    def masonry(g): [g.box(1.3, .9, .6, STONE[(i+k) % 3], (-.7+1.4*i+.35*(k % 2)-.1, 0, k*.64), .96) for k in range(3) for i in range(2)]
    def spy(g): g.beam((-1.4, 0, .4), (-.2, 0, 1.), .26, '#8a5a30', 10, .3); g.beam((-.2, 0, 1.), (1.4, 0, 1.8), .33, GOLD, 10, .42); g.beam((1.38, 0, 1.79), (1.45, 0, 1.83), .36, '#7fdcf4', 10)
    def arrows_i(g):
        for a in (-.45, 0, .45):
            with g.at(0, .1*a, 0, ry=a, sc=2.2):
                with g.at(rx=PI/2): arrow(g)
    def plough(g): g.beam((-1.6, 0, 1.6), (.4, 0, .5), .13, '#8a6238', 6); g.beam((.4, 0, .5), (1.8, 0, 1.), .12, '#8a6238', 6); g.face([(.1, -.05, .75), (.9, -.1, -.3), (-.3, .3, .1)], STEEL); g.box(1.6, .5, .3, '#6b4426', (.2, 0, -.5)); wheel(g, 1.6, .1, .1, .45)
    def wheat(g): [(g.beam((0, 0, 0), (x*1.2, 0, 1.6), .05, '#d9b04a', 4), [g.ico(.2, '#f0c850', (x*1.2+x*.1*k+(.13 if k % 2 else -.13), 0, 1.6+.22*k), (.8, .8, 1.3), .05, 0) for k in range(5)]) for x in (-.6, 0, .6)]; g.lathe([(.2, .5), (.2, .75)], 7, '#b9382c')
    def stout(f): # a thin shaft cannot be seen in a small picture
        def h(g):
            with g.at(sc=(1.9, 1.9, 1)): f(g)
        return h
    def shield_i(g):
        with g.at(sc=3.): troops.kite_(g)
    def fire_arrow(g):
        with g.at(ry=.5, sc=2.4):
            with g.at(rx=-PI/2): arrow(g)
        fire(g, .75, -.1, 1.2, 1.1)
    def horse_i(g): # seen from the side: neck, head, ears, eye and mane
        c = '#8a5632'; g.beam((.55, 0, 0), (-.1, 0, 1.55), .5, c, 7, .33); g.beam((-.05, 0, 1.6), (-1.05, 0, 1.0), .33, c, 7, .2); g.ico(.36, c, (-.12, 0, 1.6), (1.05, .8, 1), .03, 1); g.beam((-.95, 0, 1.06), (-1.16, 0, .93), .22, '#5b3a24', 7, .17)
        for s in (-1, 1): g.beam((-.02, s*.14, 1.82), (.0, s*.18, 2.2), .1, c, 4, .015); g.ico(.055, '#1c1a1a', (-.38, s*.245, 1.58), sub=0)
        for i in range(6): t = i/5; g.beam((.12+.62*t, 0, 1.95-1.5*t), (.42+.62*t, 0, 1.72-1.5*t), .17, '#33261c', 4, .05)
    def cuirass(g): g.loft([[(a*math.cos(2*PI*i/10), b*math.sin(2*PI*i/10), z) for i in range(10)] for a, b, z in ((.75, .5, 0), (.7, .46, .5), (1.05, .62, 1.3), (1., .5, 1.8), (.45, .3, 2.05))], lambda i, j: STEEL if (i+j) % 2 else IRON, cap0=True); [g.ico(.42, STEEL, (s*1.1, 0, 1.75), (1, 1, .7), .03, 1) for s in (-1, 1)]; g.box(.12, .1, 1.5, GOLD, (0, -.6, .3))
    def book(g): g.box(1.7, 2.2, .5, '#8a2f28'); g.box(1.6, 2.1, .36, '#f4ead2', (.08, 0, .07)); g.box(1.74, 2.24, .08, '#a83a30', (0, 0, .5)); g.box(.2, 1.2, .06, GOLD, (0, 0, .58)); g.box(.8, .2, .06, GOLD, (0, .25, .58))
    def herbs(g): # a stone mortar with what the monks have dried
        g.lathe([(.72, 0), (.78, .16), (.5, .34), (.62, .6), (1.02, 1.05), (1.12, 1.62), (.94, 1.62), (.8, 1.3)], 10, lambda i, j: ('#8b8680', '#7a7570', '#979189')[(i+j) % 3]); g.cyl(.9, .9, .05, 10, '#5d6a44', (0, 0, 1.36)); g.beam((-.1, 0, 1.3), (.95, .25, 3.05), .15, '#7d5c3c', 7, .2)
        for a, c in ((-1.25, '#6f7a4a'), (-.85, '#5b683f'), (-.45, '#7d7a4c'), (-.1, '#66724a')): x, z = 1.55*math.sin(a), 1.4+1.45*math.cos(a); g.beam((-.25, -.1, 1.4), (x, -.15, z), .045, '#6b5a3c', 4); [g.ico(.19, c, (-.25+(x+.25)*t+k*.13, -.16, 1.4+(z-1.4)*t), (.7, .45, 1.25), .08, 0) for t in (.5, .68, .86, 1.) for k in (-1, 1)]
    def hull_i(g):
        T = [(-1.9, .3), (-1, .75), (0, .85), (1, .7), (2, .05)]; [(g.face([(a, p*.4*s, 0), (b, q*.4*s, 0), (b, q*s, 1.+.1*abs(b)), (a, p*s, 1.+.1*abs(a))], '#a8713c'), g.beam((a, p*s, 1.+.1*abs(a)), (b, q*s, 1.+.1*abs(b)), .09, GOLD)) for s in (-1, 1) for (a, p), (b, q) in zip(T, T[1:])]; [shield2(g, (x, -.82, .7), -1) for x in (-.8, .3)]
    def sail_i(g):
        with g.at(rz=-PI/2): sail(g, 0, 3., 2.4, 2.8, 2.6, .7, lambda u, v: TEAM if .36 < u < .64 else '#f3e6c8', 9, 6)
    def heart(g): # the chalice of the litany
        with g.mat(metal=.4): g.lathe([(.86, 0), (.8, .14), (.3, .34), (.15, .6), (.15, .95), (.34, 1.12), (.15, 1.3), (.2, 1.5), (.72, 1.82), (.95, 2.35), (1., 2.95), (.88, 2.95), (.82, 2.6)], 11, lambda i, j: ('#b08c46', '#96753a', '#c2a05a')[(i*2+j) % 3])
        with g.mat(emit=.12): g.cyl(.86, .86, .05, 11, '#7c1f1c', (0, 0, 2.68))
        [g.ico(.11, '#8a2a24', (.97*math.cos(a), .97*math.sin(a), 2.42), sub=0) for a in [i*PI/3-.5 for i in range(6)]]
    def wrath(g):
        with g.at(sc=2.4): sword(g)
        fire(g, 0, .25, .3, 1.3)
    def bolt(g):
        P = [(.5, 3), (-.7, 1.2), (0, 1.3), (-.5, -.2), (.9, 1.8), (.15, 1.7), (.95, 3)]
        with g.mat(emit=.5): g.poly(P, '#e4e6dc', lambda a, b: (a, -.15, b)); g.poly(P, '#8f9dac', lambda a, b: (a, .15, b)); [g.face([(*a[:1], -.15, a[1]), (*b[:1], -.15, b[1]), (*b[:1], .15, b[1]), (*a[:1], .15, a[1])], '#8f9dac') for a, b in zip(P, P[1:]+P[:1])]
    def wave(g): [g.lathe([(1.5-.4*i, 0), (1.3-.4*i, .7), (.6-.15*i, 1.2)], 9, ('#2f6680', '#578d9f', '#bfd0d0')[i], (.5*i-.3, 0, .55*i)) for i in range(3)]; [g.ico(.2, '#eef8fa', (x, -.4, z), sub=0) for x, z in ((1.1, 1.6), (.7, 2.2), (-.7, 1.5))]
    def stop(g): # a raised hand in an iron glove
        g.lathe([(.95, -.2), (.72, .45), (.62, .8)], 9, lambda i, j: (IRON, '#7c858c')[(i+j) % 2]); g.lathe([(.98, -.25), (.99, -.02)], 9, GOLD); g.box(1.35, .5, 1.25, STEEL, (0, 0, .8), 1.06)
        for i, (x, h) in enumerate(((-.54, .95), (-.18, 1.15), (.18, 1.1), (.54, .85))): [g.box(.32, .42, h*.52, (STEEL, '#a9b1b7')[k], (x, 0, 2.08+k*h*.55), .94) for k in (0, 1)]
        g.beam((.6, -.05, 1.15), (1.12, -.15, 1.75), .2, '#a9b1b7', 5, .17); g.beam((1.12, -.15, 1.75), (1.2, -.15, 2.2), .17, STEEL, 5, .13); [g.ico(.08, GOLD, (x, -.28, 1.88), sub=0) for x in (-.54, -.18, .18, .54)]
    def unload(g): g.beam((0, 0, .1), (0, 0, 2.3), .14, IRON, 6); g.lathe([(.36, 2.3), (.36, 2.5)], 8, STEEL); g.beam((-.7, 0, 1.9), (.7, 0, 1.9), .11, IRON, 6); [(g.beam((0, 0, .1), (s*.85, 0, .5), .15, IRON, 6), g.beam((s*.85, 0, .5), (s*1.1, 0, 1.1), .12, IRON, 5, .02)) for s in (-1, 1)]
    def market(g): cart(g)
    def tree_i(crown, blossoms=None, snow=False): # the same old tree in every season
        def f(g):
            wood = '#5b4330' if crown else '#85705c'; g.lathe([(.46, -.05), (.27, .3), (.21, .8), (.2, 1.3)], 7, lambda i, j: (wood, '#6b5038' if crown else '#998370')[(i+j) % 2])
            arms = [((0, 0, 1.0), (-.95, .1, 1.95), .15), ((0, 0, 1.15), (.95, -.1, 2.05), .15), ((0, 0, 1.25), (.1, .1, 2.6), .16), ((0, 0, 1.2), (.35, -.7, 2.05), .12), ((-.45, .05, 1.45), (-.55, -.45, 2.35), .09)]; [g.beam(a, b, r, wood, 5, r*.45) for a, b, r in arms]
            if crown:
                for i, (x, y, z, r) in enumerate(((-.78, .1, 2.02, .72), (.8, 0, 2.08, .74), (0, .25, 2.75, .8), (.1, -.62, 2.1, .7), (-.5, -.35, 2.58, .58), (.58, -.25, 2.68, .56), (0, .2, 2.0, .8))): g.ico(r, crown[i % len(crown)], (x, y, z), (1.08, 1, .86), .1, 1, crown[(i+1) % len(crown)])
            else: # bare twigs, and snow along every branch
                for x, y, z, q in ((-.95, .1, 1.95, -1), (.95, -.1, 2.05, 1), (.1, .1, 2.6, 1), (.35, -.7, 2.05, 1), (-.55, -.45, 2.35, -1)):
                    for k, (dx, dz) in enumerate(((.5*q, .42), (.12*q, .62), (.62*q, .02))): g.beam((x, y, z), (x+dx, y-.1*k, z+dz), .07, wood, 4, .02)
            if blossoms: # they sit on the outside of the crown, where one can see them
                for i, (x, y, z, r) in enumerate(((-.78, .1, 2.02, .72), (.8, 0, 2.08, .74), (0, .25, 2.75, .8), (.1, -.62, 2.1, .7), (-.5, -.35, 2.58, .58), (.58, -.25, 2.68, .56))):
                    for k in range(5): a = 2.1*k+i*1.3; q = .35+.5*((k*.618+i*.37) % 1); d = Vector((q*math.cos(a)+.15, -1, q*math.sin(a)+.45)).normalized()*r*1.02; g.ico(.15, blossoms[(i+k) % len(blossoms)], (x+d.x*1.08, y+d.y, z+d.z*.86), (1, 1, .8), .12, 0)
            if snow: [g.beam((a[0]*.62+b[0]*.38, a[1]*.62+b[1]*.38, a[2]*.62+b[2]*.38+r), (b[0], b[1], b[2]+r*1.1), r*1.05, '#e6edf2', 5, r*.8) for a, b, r in arms]; g.lathe([(1.55, -.12), (1.25, .08), (.7, .2), (.28, .3)], 10, lambda i, j: ('#e9eff3', '#d3dee6', '#f4f7f9')[(i*2+j) % 3])
            else: g.lathe([(1.3, -.12), (1.05, .04), (.45, .1)], 10, lambda i, j: (('#6f7f45', '#7d8c4c') if crown[0][1] != 'c' else ('#a8763a', '#b98a48'))[(i+j) % 2])
        return f
    def crystal(g): # six arms of clear ice
        def arm(a):
            p = lambda r, o=0: (r*math.cos(a)-o*math.sin(a), 0, 1.6+r*math.sin(a)+o*math.cos(a)); g.beam(p(0), p(1.62), .17, '#cfe6f2', 6, .1)
            for r, L in ((.62, .42), (1.05, .5)): [g.beam(p(r), p(r+L*.75, s*L*.8), .105, '#a9d0e4', 5, .035) for s in (-1, 1)]
        with g.mat(emit=.16):
            for i in range(6): arm(PI/2+i*PI/3)
            g.ico(.36, '#eef8fc', (0, 0, 1.6), (1, .8, 1), .02, 1)
    def stove(g): # a tiled stove with a bench around it
        tile = lambda x, z: ('#3f6b54', '#4c7d62', '#5a8d6f')[(x*2+z) % 3]; g.box(2.5, 1.9, .34, '#7a5a3a', (0, 0, 0)); g.box(2.0, 1.45, .3, '#8d8478', (0, 0, .34))
        for z in range(3):
            for x in range(3): g.box(.6, 1.3, .52, tile(x, z), (-.62+.62*x, 0, .64+.55*z), .93)
        with g.mat(emit=1.6): g.box(.66, .1, .62, '#ff9a3a', (0, -.68, .72)); g.box(.36, .12, .34, '#ffd27a', (0, -.7, .74))
        g.box(.82, .16, .12, '#3a3d40', (0, -.7, .62)); g.box(.82, .16, .12, '#3a3d40', (0, -.7, 1.34)); [g.box(.1, .16, .8, '#3a3d40', (x, -.7, .62)) for x in (-.4, .4)]
        g.box(2.12, 1.55, .2, '#c2a05a', (0, 0, 2.27)); [g.box(.56, 1.0, .46, tile(x+1, x), (-.32+.62*x, 0, 2.46), .93) for x in (0, 1)]; g.box(1.45, 1.2, .16, '#c2a05a', (0, 0, 2.94)); g.ico(.2, '#e0c47c', (0, 0, 3.24), sub=1)
    def crocus(g): # the first flower comes through the snow
        g.lathe([(1.75, -.1), (1.5, .22), (.95, .42), (.3, .5)], 11, lambda i, j: ('#e9eff3', '#cfdbe4', '#f6f8fa')[(i*2+j) % 3])
        with g.mat(emit=.35): g.ico(.62, '#e8c25c', (.75, .9, 2.75), (1, .4, 1), .02, 2); [g.beam((.75+.8*math.cos(a), .9, 2.75+.8*math.sin(a)), (.75+1.18*math.cos(a), .9, 2.75+1.18*math.sin(a)), .09, '#c99a3c', 4, .02) for a in [i*PI/5 for i in range(10)]]
        for x, h, s in ((-.35, 1.35, 1.), (.62, .95, .72)):
            g.beam((x, -.2, .3), (x, -.25, h), .09*s, '#a9c07a', 5); [g.beam((x, -.2, .3), (x+d*.62*s, -.35, h*.98), .09*s, '#5f8a45', 4, .015) for d in (-1, 1, .35)]
            for i in range(6): a = i*PI/3; r = .34*s; q = .62*s; g.face([(x, -.25, h), (x+r*math.cos(a-.5), -.25+r*math.sin(a-.5), h+.5*s), (x+q*math.cos(a), -.25+q*math.sin(a), h+1.15*s), (x+r*math.cos(a+.5), -.25+r*math.sin(a+.5), h+.5*s)], ('#8a63b8', '#a47fcc')[i % 2]); g.face([(x+r*math.cos(a+.5), -.25+r*math.sin(a+.5), h+.5*s), (x+q*math.cos(a), -.25+q*math.sin(a), h+1.15*s), (x+r*math.cos(a-.5), -.25+r*math.sin(a-.5), h+.5*s), (x, -.25, h)], '#6f4b9c')
            g.beam((x, -.25, h+.1), (x, -.27, h+.85*s), .09*s, '#f0a63a', 5, .05*s)
    ic('wood', logs); ic('food', food); ic('water', drop); ic('stone', stone); ic('gold', coins); ic('faith', faith); ic('age', flame_i); ic('meal', meal); ic('boots', boots); ic('axes', tilt(tool('axe'), 2.4)); ic('picks', tilt(tool('pick'), 2.4)); ic('baskets', lambda g: load_food(g)); ic('watch', bell); ic('hearthfire', lambda g: fire(g, 0, 0, 0, 1.5)); ic('rooms', bed); ic('cellar', cellar); ic('shaft', shaft_i); ic('cistern', drop); ic('cart', cart); ic('nets', fish_i); ic('nursery', sapling); ic('huntingbow', tilt(bow, 1.6, .3)); ic('masonry', masonry); ic('steeltools', two(tool('hammer'), tool('pick'), 2.)); ic('spyglass', spy); ic('arrowslits', arrows_i)
    ic('spring', tree_i(('#8fb356', '#a3c266', '#7da24a'), ('#f3ece6', '#efc9cf', '#fbf6f0'))); ic('summer', tree_i(('#4f7d3a', '#5f8f44', '#457034'))); ic('autumn', tree_i(('#c8772c', '#b5522a', '#d99a3a'))); ic('winter', tree_i(None, snow=True)); ic('greatwinter', crystal); ic('stove', stove); ic('mild', crocus)
    ic('plough', plough); ic('rotation', wheat); ic('shieldwall', shield_i); ic('drill', two(stout(spear), stout(spear), 1.)); ic('fletching', tilt(lambda g: g.at(rx=PI/2).__enter__() and arrow(g), 2.4, .7)); ic('firearrows', fire_arrow); ic('breeding', horse_i); ic('stirrups', tilt(stout(lance), 1., .5)); ic('blades', tilt(sword, 2.4, .6, 0)); ic('armor', cuirass); ic('devotion', lambda g: cross(g, 0, 0, 0, 2.)); ic('sermons', book); ic('herbs', herbs); ic('hulls', hull_i); ic('sails', sail_i); ic('attack', two(sword, sword, 2.4)); ic('stop', stop); ic('hold', shield_i); ic('unload', unload); ic('harvest', wheat); ic('healing', heart); ic('wrath', wrath); ic('gift', food); ic('thunder', bolt); ic('storm', wave); ic('relic', relic); ic('german', banner_g); ic('greek', banner_h); ic('wolf', wolf)
    # the patrons: a sign for each of them, in the halo of a saint or in the laurel of the Greeks
    def halo(g, z=1.5, r=1.62, y=.5):
        with g.mat(emit=.12, metal=.3):
            for i in range(26): a, b = 2*PI*i/26, 2*PI*(i+1)/26; g.beam((r*math.cos(a), y, z+r*math.sin(a)), (r*math.cos(b), y, z+r*math.sin(b)), .115, '#c39a45', 5)
            for i in range(16): a = 2*PI*(i+.5)/16; q = 1.36 if i % 2 else 1.24; g.beam((r*1.1*math.cos(a), y, z+r*1.1*math.sin(a)), (r*q*math.cos(a), y, z+r*q*math.sin(a)), .07, '#a57f35', 4, .02)
    def laurel(g, z=1.5, r=1.66, y=.45):
        for s in (-1, 1):
            for i in range(10):
                a = -PI/2+s*(.12+i*.285); p = (r*math.cos(a), z+r*math.sin(a)); d = (-math.sin(a)*s, math.cos(a)*s); b = a+s*.285; g.beam((p[0], y, p[1]), (r*math.cos(b), y, z+r*math.sin(b)), .04, '#6b5a3c', 4)
                for k in (-1, 1): L = .5-.012*i; g.beam((p[0], y-.05*k, p[1]), (p[0]+d[0]*L+k*.2*math.cos(a), y-.12, p[1]+d[1]*L+k*.2*math.sin(a)), .13, ('#8f9a55', '#737f42', '#a3a964')[(i+(k > 0)) % 3], 4, .02)
    def slab(g, P, mid, c, d, y=.22): # a flat shape with a cut like a gem
        for i, (a, b) in enumerate(zip(P, P[1:]+P[:1])): g.face([(mid[0], -y*1.9, mid[1]), (a[0], -y*.4, a[1]), (b[0], -y*.4, b[1])], cmix(c, d, .5*(i % 2)+.12*(i % 3))); g.face([(a[0], -y*.4, a[1]), (a[0], y, a[1]), (b[0], y, b[1]), (b[0], -y*.4, b[1])], d)
    def joseph(g): # the hammer and the square of a carpenter
        halo(g)
        with g.at(-.28, -.1, .95, ry=.5, sc=2.05):
            with g.at(rz=PI/2): tool('hammer')(g)
        g.box(.24, .16, 1.75, '#a87a4c', (-.78, .12, .62)); g.box(1.5, .16, .24, '#b98a58', (-.15, .12, .5)); [g.box(.1, .06, .03, '#4a3222', (-.72, .03, 1.+.3*i)) for i in range(4)]
    def elizabeth(g): # a heart for the sick and the poor
        halo(g); half = [(0, 2.12), (.3, 2.5), (.72, 2.56), (1.06, 2.26), (1.1, 1.78), (.8, 1.2), (.38, .72), (0, .38)]; slab(g, half+[(-x, z) for x, z in half[1:-1]][::-1], (0, 1.66), '#a8332c', '#701c1a'); g.box(.2, .1, .92, '#e2cf9a', (0, -.42, 1.2)); g.box(.62, .1, .2, '#e2cf9a', (0, -.42, 1.62))
    def michael(g): # the sword and the wings of the archangel
        halo(g)
        for s in (-1, 1): # feathers that hang from a raised arm
            arm = [(s*(.16+1.42*q), 1.42+1.75*q-.72*q*q) for q in [i/7 for i in range(8)]]; [g.beam((*a[:1], .1, a[1]), (*b[:1], .1, b[1]), .15, '#e2dbca', 5) for a, b in zip(arm, arm[1:])]
            for i, (x, z) in enumerate(arm): q = i/7; a = -1.42+1.1*q; L = .82+.5*q; g.beam((x, .14+.02*i, z), (x+s*L*math.cos(a), .2+.02*i, z+L*math.sin(a)), .19, ('#dcd5c4', '#b3ab99', '#cbc3b1')[i % 3], 4, .06)
        with g.at(0, -.2, .8, sc=2.2): sword(g)
    def athena(g): # her owl, which sees in the dark
        laurel(g); g.ico(.8, '#85745a', (0, 0, 1.12), (.98, .8, 1.2), .05, 1, '#67583f'); g.ico(.6, '#c4b592', (0, -.27, 1.02), (.9, .7, 1.2), .05, 1, '#a8987a'); g.ico(.66, '#8f7d62', (0, -.06, 2.08), (1.18, .92, .86), .04, 1, '#6f5f47')
        for s in (-1, 1):
            g.beam((s*.42, -.05, 2.42), (s*.66, -.1, 2.86), .17, '#6f5f47', 4, .02); g.beam((s*.72, .02, 1.7), (s*.62, -.02, .5), .26, '#67583f', 5, .1); g.beam((s*.22, -.35, .3), (s*.24, -.5, .1), .1, '#c39a45', 4)
            with g.at(s*.31, -.56, 2.1, rx=PI/2): g.cyl(.3, .27, .07, 10, '#d9c9a0'); g.cyl(.2, .19, .1, 10, '#d8a83c'); g.cyl(.105, .1, .13, 8, '#17130f')
        g.beam((0, -.6, 1.98), (0, -.78, 1.76), .1, '#4a4038', 4, .02); g.beam((-1.1, -.35, .12), (1.1, -.35, .2), .1, '#6b4a30', 6, .07)
    def asclepius(g): # the staff with the snake
        laurel(g); g.beam((0, 0, -.1), (0, 0, 2.95), .13, '#8a6238', 7, .1); g.ico(.19, '#c39a45', (0, 0, 3.02), sub=1, jit=.03); n = 34; P = [(.44*math.cos(t*2.6*2*PI+.4)*(1-.18*t), .4*math.sin(t*2.6*2*PI+.4)*(1-.18*t), .22+2.2*t) for t in [i/n for i in range(n+1)]]
        for i, (a, b) in enumerate(zip(P, P[1:])): g.beam(a, b, .05+.125*min(1, i/7), ('#7f9450', '#61753a')[i % 2], 6, .05+.125*min(1, (i+1)/7))
        x, y, z = P[-1]; g.beam((x, y, z), (x-.32, -.4, z+.2), .16, '#7f9450', 6, .14); g.ico(.21, '#8ba25a', (x-.46, -.5, z+.24), (1.35, 1, .75), .03, 1); [g.ico(.045, '#17130f', (x-.52, -.5+k*.17-.02, z+.33), sub=0) for k in (-1, 1)]; g.beam((x-.7, -.55, z+.2), (x-.98, -.62, z+.16), .025, '#a8332c', 3)
    def ares(g): # the helmet of a hoplite
        laurel(g)
        with g.at(.1, 0, 1.2, rz=-.75, sc=4.5):
            B = troops.Body()
            with g.at(z=-B.neck-.2): troops.corinthian(g, B); troops.horsehair(g, B)
    def back(g): # an arrow that turns around, with a tool in it
        with g.at(-.35, 0, .35, ry=.45, sc=2.25):
            with g.at(rz=PI/2): tool('pick')(g)
        n = 20; A = [2.35-i*4.6/n for i in range(n+1)]; R = 1.62; [g.beam((R*math.cos(a), .4, 1.5+R*math.sin(a)), (R*math.cos(b), .4, 1.5+R*math.sin(b)), .15, '#c39a45', 5) for a, b in zip(A, A[1:])]; a = A[-1]; x, z = R*math.cos(a), 1.5+R*math.sin(a); t = (math.sin(a), -math.cos(a)); m = (math.cos(a), math.sin(a)); g.face([(x+m[0]*.48, .3, z+m[1]*.48), (x-m[0]*.48, .3, z-m[1]*.48), (x+t[0]*.85, .3, z+t[1]*.85)][::-1], '#d8b45e'); g.face([(x+m[0]*.48, .3, z+m[1]*.48), (x-m[0]*.48, .3, z-m[1]*.48), (x+t[0]*.85, .3, z+t[1]*.85)], '#d8b45e')
    ic('saintjoseph', joseph); ic('saintelizabeth', elizabeth); ic('saintmichael', michael); ic('athena', athena); ic('asclepius', asclepius); ic('ares', ares); ic('backtowork', back)
    def person_i(k):
        def f(g):
            portrait(g, k, WEAPONS, True)
            if 'Seat' in g.bones: M = Matrix.Rotation(-.8, 3, 'Z'); g.v[:] = [(M @ Vector(v))[:] for v in g.v] # riders are seen from the side
        return f
    for k in U:
        if not k[-1].isdigit(): ic(k.lower(), person_i(k)) # of the villagers only the first one has a portrait
    ic('gamekeeping', person_i('Deer'))
    # walls, towers with their weapons, siege weapons, and what they can learn
    def above(o): # nothing below the ground
        import bmesh; b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.bisect_plane(b, geom=b.verts[:]+b.edges[:]+b.faces[:], plane_co=(0, 0, -.05), plane_no=(0, 0, 1), clear_inner=True); b.to_mesh(o.data); b.free(); return o
    for k, o in {**civ_buildings.buildings(), **civ_goods.goods()}.items(): S['icon-'+k.lower()] = o if any(q in k for q in ('Hearth', 'Dock', 'FisherHut')) else above(o)
    for k, o in {**ships(), 'Hearthbearer': ship()}.items(): S['icon-'+k.lower()] = o
    WEAPON = dict(BallistaTower=('TowerBallista', 9.5, 9.5), CatapultTower=('TowerCatapult', 9., 9.), FireTower=('TowerFire', 9.1, 9.5))
    def fort(side, k, f):
        def h(g):
            f(g)
            if k in WEAPON:
                w, a, b = WEAPON[k]
                with g.at(0, 0, a if side == 'German' else b): siege.ENGINES[side+w](g)
        return h
    for side, d in (('German', {**fortress.GERMAN_WALLS, 'Wall': ramparts.g_piece(-7.5, 1), 'Palisade': ramparts.g_fence(-7., 1)}), ('Greek', {**fortress.GREEK_WALLS, 'Wall': ramparts.h_piece(-7.5, 1), 'Palisade': ramparts.h_fence(-7., 1)})):
        for k, f in d.items(): S['icon-'+(side+k).lower()] = above(geo(fort(side, k, f), 'icon-'+side+k))
    for k, f in siege.ENGINES.items():
        if 'Tower' not in k or 'SiegeTower' in k: ic(k.lower(), f)
    def thick(g): [g.box(1.3, 1., .6, STONE[(i+k) % 3], (-.7+1.4*i+.35*(k % 2)-.1, y, k*.64), .96) for k in range(3) for i in range(2) for y in (-.55, .55)]; g.box(3.3, .3, .3, IRON, (.05, -1.15, .8)); [g.cyl(.2, .2, .1, 6, GOLD, (x, -1.35, .95)) for x in (-1.1, 0, 1.1)]
    def battle(g): g.box(4., 1., 1.2, STONE[0], (0, 0, 0)); [g.box(.85, 1., 1.1, STONE[(i+1) % 3], (-1.55+1.55*i, 0, 1.2), .97) for i in range(3)]; [g.box(.16, .2, .7, '#2b2420', (-1.55+1.55*i, -.46, 1.35)) for i in range(3)]
    def gear(g):
        with g.at(0, 0, 1.4, rx=PI/2): g.cyl(1.15, 1.15, .5, 14, '#8a6238', (0, 0, -.25)); [g.box(.42, .42, .5, '#6b4426', (1.3*math.cos(a), 1.3*math.sin(a), -.25)) for a in [i*PI/5 for i in range(10)]]; g.cyl(.35, .35, .8, 9, IRON, (0, 0, -.4))
    def craft(g): fortress.boulder('#a7a5a8', '#77757c')(g) or [g.ico(.75, c, (x, y, z), (1, 1, 1), .14, 1, '#77757c') for x, y, z, c in ((-.8, 0, .7, '#a7a5a8'), (.8, 0, .7, '#b7b4b2'), (0, -.7, .7, '#9d9ba0'), (0, -.2, 1.75, '#aeabac'))]
    def ladder_i(g):
        for x in (-.55, .55): g.beam((x, -.5, 0), (x, .6, 3.2), .1, '#8a6238', 5)
        [g.beam((-.55, -.5+1.1*t, 3.2*t), (.55, -.5+1.1*t, 3.2*t), .08, '#b38a5e', 5) for t in (.12, .3, .48, .66, .84)]; g.box(2.6, .9, 2.6, STONE[0], (0, 1.1, 0)); [g.box(.7, .9, .7, STONE[1], (x, 1.1, 2.6)) for x in (-.95, .95)]
    def raze(g): # a sledgehammer over a broken wall
        [g.box(.9, .8, .55, STONE[(i+k) % 3], (-1.35+.95*i+.3*(k % 2), .4, k*.58), .95) for k, n in enumerate((4, 3, 1)) for i in range(n)]; [g.box(.5, .5, .4, STONE[i % 3], (x, y, 0), .8) for i, (x, y) in enumerate(((1.75, -.5), (1.1, -.9), (-1.6, -.8)))]
        with g.at(.45, -.55, .5, ry=-.75): g.beam((0, 0, 0), (0, 0, 3.), .13, '#8a6238', 7); g.box(1.5, .7, .75, IRON, (0, 0, 2.7), .95); [g.box(.16, .76, .82, '#8f98a5', (x, 0, 2.67)) for x in (-.68, .68)]
    def brigade(g): # flames behind two buckets of water
        fire(g, -.55, .9, 0, 1.5); fire(g, .75, 1.1, 0, 1.15); bucket(g, -.75, -.7, 0, 1.75); bucket(g, .85, -.45, 0, 1.5)
    def douse(g): # a bucket is emptied over a flame
        fire(g, -1.05, .1, 0, 1.25)
        with g.at(.75, 0, 2.2, ry=-1.95): bucket(g, 0, 0, -.35, 1.7, False)
        with g.mat(emit=.35): [g.ico(r, c, (x, -.35, z), (1, .7, 1.15), .05, 1) for x, z, r, c in ((-.35, 2.35, .42, '#5b8a99'), (-.85, 2.05, .34, '#3d7086'), (-1.25, 1.55, .27, '#2c5a72'), (-.2, 1.75, .2, '#5b8a99'), (-.75, 1.4, .17, '#3d7086'))]
    ic('thickwalls', thick); ic('brigade', brigade); ic('douse', douse); ic('battlements', battle); ic('winches', gear); ic('siegecraft', craft); ic('man', ladder_i); ic('raze', raze)
    for k, f in civ_goods.ICONS.items(): ic(k, f)
    part = sys.argv[-1].split('/') if '/' in sys.argv[-1] and sys.argv[-1][0].isdigit() else ('0', '1'); S = {k: o for i, (k, o) in enumerate(S.items()) if i % int(part[1]) == int(part[0])}
    for o in S.values(): # the red of an owner looks like old heraldry here, and nothing shines like new
        me = o.data; ca = me.color_attributes['Col'].data; c = np.empty(len(me.loops)*4, 'f'); ca.foreach_get('color', c); c = c.reshape(-1, 4); e = np.empty(len(me.polygons), 'f'); me.attributes['emit'].data.foreach_get('value', e); lit = np.repeat(e > 0, [p.loop_total for p in me.polygons])[:, None]
        r_ = np.maximum(c[:, 0], 1e-6); own = ((c[:, 0] > .2) & (c[:, 1]/r_ < .16) & (c[:, 2]/r_ < .16))[:, None]; v = (c[:, :3]*np.array((.2126, .7152, .0722))).sum(1, keepdims=True); c[:, :3] = np.where(lit, c[:, :3], np.where(own, (v+(c[:, :3]-v)*.8)*.52, (v+(c[:, :3]-v)*.9)*.86)); ca.foreach_set('color', c.ravel())
    s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = 64; s.cycles.use_denoising = True; s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = 192; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.view_settings.view_transform = 'Standard'
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cam = bpy.data.objects.new('c', cd); s.collection.objects.link(cam); s.camera = cam; out = os.path.abspath(os.path.join(ROOT, 'Resources', 'Icons')); os.makedirs(out, exist_ok=True)
    FRONT = ['mood%d' % k for k in range(1, 6)]+['minstrels', 'looms', 'wine', 'ale', 'grief']+[k.lower() for k in U if k not in ('Deer', 'Boar', 'Wolf') and not k[-1].isdigit()]+['axes', 'picks', 'attack', 'hold', 'shieldwall', 'blades', 'stop', 'thunder', 'healing', 'wrath', 'faith', 'unload', 'huntingbow', 'drill', 'armor', 'devotion', 'steeltools', 'arrowslits', 'nets', 'herbs', 'rotation', 'harvest', 'fletching', 'stirrups', 'firearrows', 'breeding', 'german', 'greek', 'sails', 'saintjoseph', 'saintelizabeth', 'saintmichael', 'athena', 'asclepius', 'ares', 'backtowork', 'food']
    for n, o in S.items():
        if ONLY and n not in ONLY: continue
        s.collection.objects.link(o); V = np.array([v.co[:] for v in o.data.vertices]); v = Vector((.75, -1, .72)).normalized() if not any(n.endswith(q) for q in FRONT) else Vector((.35, -1, .16)).normalized(); cam.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); R = np.array(cam.rotation_euler.to_matrix())
        if 'hearth' in n and n[-1].isdigit(): V = V[V[:, 1] > -14]
        if n.endswith(('fisherhut', 'dock')): V = V[V[:, 1] > -8]
        V = V[V[:, 2] > -.6] if n.startswith(('icon-g', 'icon-hearthb')) or o.dimensions.z > 8 else V; q = V @ R; c = (q.max(0)+q.min(0))/2; cd.ortho_scale = (q.max(0)-q.min(0))[:2].max()*1.06; cam.location = Vector(R @ c)+v*200; cd.clip_end = 600; s.render.filepath = os.path.join(out, n+'.png'); bpy.ops.render.render(write_still=True); s.collection.objects.unlink(o); print('ICON', n)
