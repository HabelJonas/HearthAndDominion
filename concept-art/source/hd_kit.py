"""Hearth & Dominion low poly kit for Blender: geometry builder, materials, sky, sea, render + grade."""
import bpy, math, random, sys, os
import numpy as np
from contextlib import contextmanager
from mathutils import Vector, Matrix
from mathutils.geometry import tessellate_polygon
PI = math.pi

def col(h):
    if not isinstance(h, str): return tuple(h[:3])
    h = h.lstrip('#'); c = [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]
    return tuple(x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4 for x in c)
def lerp(a, b, t): return a+(b-a)*t
def cmix(a, b, t): a, b = col(a), col(b); return tuple(lerp(x, y, t) for x, y in zip(a, b))
def clamp(x, a=0., b=1.): return max(a, min(b, x))
def smooth(a, b, x):
    x = np.clip((x-a)/(b-a), 0, 1); return x*x*(3-2*x)

class Geo:
    """Collects flat faces with a colour plus emit / metal / translucency per face."""
    def __init__(s, seed=1, jit=.07):
        s.v, s.f, s.c, s.a, s.b, s.p = [], [], [], [], [], []; s.bones = {}; s.bone = 0; s.piece = -1; s.deep = 0; s.m = Matrix(); s.r = random.Random(seed); s.jit = jit; s.att = (0, 0, 0)
    @contextmanager
    def at(s, x=0, y=0, z=0, rz=0, ry=0, rx=0, sc=1):
        o = s.m; S = Matrix.Diagonal((*((sc,)*3 if not hasattr(sc, '__len__') else sc), 1))
        s.m = o @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ S
        yield s; s.m = o
    @contextmanager
    def mat(s, emit=0, metal=0, trans=0):
        o = s.att; s.att = (emit, metal, trans); yield s; s.att = o
    @contextmanager
    def part(s, name, pivot=None):
        """Everything inside belongs to one bone, which turns around the pivot."""
        if name not in s.bones: s.bones[name] = tuple((s.m @ Vector(pivot or (0, 0, 0)))[:])
        o = s.bone; s.bone = list(s.bones).index(name); yield s; s.bone = o
    def face(s, pts, c, jit=None, on=None):
        """on: names of the bones that hold the corners, for skins that stretch over a joint."""
        if s.deep == 0: s.piece += 1
        s.p.append(s.piece); s.b.append([list(s.bones).index(k) for k in on] if on else [s.bone]*len(pts)); n = len(s.v); s.v.extend((s.m @ Vector(p))[:] for p in pts); s.f.append(tuple(range(n, n+len(pts))))
        k = 1+(s.r.random()-.5)*2*(s.jit if jit is None else jit); s.c.append(tuple(min(4, x*k) for x in col(c))); s.a.append(s.att)
    def loft(s, rings, c, closed=True, cap0=False, cap1=False):
        n = len(rings[0])
        for i in range(len(rings)-1):
            for j in range(n if closed else n-1):
                k = (j+1) % n; cc = c(i, j) if callable(c) else c
                s.face([rings[i][j], rings[i][k], rings[i+1][k], rings[i+1][j]], cc)
        cc = c(0, 0) if callable(c) else c
        if cap0: s.face(rings[0][::-1], cc)
        if cap1: s.face(rings[-1], cc)
    def box(s, w, d, h, c, at=(0, 0, 0), taper=1, rz=0, top=None):
        with s.at(*at, rz=rz):
            a, b = w/2, d/2; q = [(-a, -b), (a, -b), (a, b), (-a, b)]
            lo = [(x, y, 0) for x, y in q]; hi = [(x*taper, y*taper, h) for x, y in q]
            for i in range(4): j = (i+1) % 4; s.face([lo[i], lo[j], hi[j], hi[i]], c)
            s.face(hi, top or c); s.face(lo[::-1], c)
    def cyl(s, r0, r1, h, n, c, at=(0, 0, 0), rot=0, cap=True, top=None):
        with s.at(*at):
            A = [(math.cos(2*PI*i/n+rot), math.sin(2*PI*i/n+rot)) for i in range(n)]
            lo = [(r0*x, r0*y, 0) for x, y in A]
            if r1 <= 1e-6:
                for i in range(n): s.face([lo[i], lo[(i+1) % n], (0, 0, h)], c)
            else:
                hi = [(r1*x, r1*y, h) for x, y in A]
                for i in range(n): j = (i+1) % n; s.face([lo[i], lo[j], hi[j], hi[i]], c)
                if cap: s.face(hi, top or c)
            if cap: s.face(lo[::-1], c)
    def lathe(s, prof, n, c, at=(0, 0, 0), rot=0):
        with s.at(*at):
            s.loft([[(r*math.cos(2*PI*i/n+rot), r*math.sin(2*PI*i/n+rot), z) for i in range(n)] for r, z in prof], c, cap0=True, cap1=True)
    def ico(s, r, c, at=(0, 0, 0), sc=(1, 1, 1), jit=.12, sub=1, shade=None):
        t = (1+5**.5)/2; V = [Vector(p).normalized() for p in [(-1,t,0),(1,t,0),(-1,-t,0),(1,-t,0),(0,-1,t),(0,1,t),(0,-1,-t),(0,1,-t),(t,0,-1),(t,0,1),(-t,0,-1),(-t,0,1)]]
        F = [(0,11,5),(0,5,1),(0,1,7),(0,7,10),(0,10,11),(1,5,9),(5,11,4),(11,10,2),(10,7,6),(7,1,8),(3,9,4),(3,4,2),(3,2,6),(3,6,8),(3,8,9),(4,9,5),(2,4,11),(6,2,10),(8,6,7),(9,8,1)]
        for _ in range(sub):
            mid, N = {}, []
            def m(a, b):
                k = (min(a, b), max(a, b))
                if k not in mid: mid[k] = len(V); V.append(((V[a]+V[b])/2).normalized())
                return mid[k]
            for a, b, d in F: x, y, z = m(a, b), m(b, d), m(d, a); N += [(a,x,z),(b,y,x),(d,z,y),(x,y,z)]
            F = N
        P = [p*(r*(1+(s.r.random()-.5)*2*jit)) for p in V]
        with s.at(*at):
            for f in F:
                q = [(P[i].x*sc[0], P[i].y*sc[1], P[i].z*sc[2]) for i in f]
                cz = sum(p[2] for p in q)/3/(r*sc[2]); s.face(q, cmix(shade, c, clamp(.5+cz*.6)) if shade else c)
    def beam(s, p, q, r, c, n=4, r1=None):
        p, q = Vector(p), Vector(q); d = q-p
        if d.length < 1e-6: return
        d.normalize(); u = d.cross(Vector((0, 0, 1)) if abs(d.z) < .95 else Vector((1, 0, 0))).normalized(); w = d.cross(u); r1 = r if r1 is None else r1
        ring = lambda o, k: [tuple(o+(u*math.cos(2*PI*i/n+PI/n)+w*math.sin(2*PI*i/n+PI/n))*k) for i in range(n)]
        s.loft([ring(p, r), ring(q, r1)], c, cap0=True, cap1=True)
    def gable(s, w, d, h, c, at=(0, 0, 0), over=.4, wall=None, thick=.18):
        """Ridge runs along x."""
        with s.at(*at):
            a, b = w/2, d/2
            if wall:
                for x in (-a, a): s.face([(x, -b, 0), (x, b, 0), (x, 0, h)], wall)
            k = h/b; A, B2 = a+over, b+over; e = -over*k
            for sg in (-1, 1):
                n = max(2, int(w/2.2))
                for i in range(n):
                    x0, x1 = lerp(-A, A, i/n), lerp(-A, A, (i+1)/n)
                    for j in range(2):
                        y0, y1 = lerp(B2, 0, j/2)*sg, lerp(B2, 0, (j+1)/2)*sg; z0, z1 = lerp(e, h, j/2), lerp(e, h, (j+1)/2)
                        s.face([(x0, y0, z0+thick), (x1, y0, z0+thick), (x1, y1, z1+thick), (x0, y1, z1+thick)], c, .12)
                s.face([(-A, B2*sg, e), (A, B2*sg, e), (A, B2*sg, e+thick), (-A, B2*sg, e+thick)], cmix(c, '#1a1010', .35))
                for x in (-A, A): s.face([(x, B2*sg, e), (x, 0, h), (x, 0, h+thick), (x, B2*sg, e+thick)], cmix(c, '#1a1010', .35))
                s.face([(-A, B2*sg, e), (A, B2*sg, e), (A, 0, h), (-A, 0, h)], '#4a3426')
    def hip(s, w, d, h, c, at=(0, 0, 0), over=.4, ridge=0):
        with s.at(*at):
            a, b = w/2+over, d/2+over; q = [(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0)]; R = [(-ridge/2, 0, h), (ridge/2, 0, h)]
            s.face([q[0], q[1], R[1], R[0]], c); s.face([q[1], q[2], R[1]], c); s.face([q[2], q[3], R[0], R[1]], c); s.face([q[3], q[0], R[0]], c); s.face(q[::-1], '#4a3426')
    def poly(s, pts2, c, f, sub=0):
        """Fill a 2D polygon and map each vertex through f(a,b)->xyz."""
        for t in tessellate_polygon([[Vector((x, y, 0)) for x, y in pts2]]):
            T = [[Vector(pts2[i]) for i in t]]
            for _ in range(sub):
                N = []
                for a, b, d in T: x, y, z = (a+b)/2, (b+d)/2, (d+a)/2; N += [[a,x,z],[b,y,x],[d,z,y],[x,y,z]]
                T = N
            for q in T: s.face([f(p.x, p.y) for p in q], c, .03)
    def obj(s, name, link=True):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); n = [len(f) for f in s.f]
        _attrs(me, np.repeat(np.array(s.c, 'f'), n, 0), np.array(s.a, 'f')); me.materials.append(paint()); o = bpy.data.objects.new(name, me)
        me.attributes.new('piece', 'INT', 'FACE').data.foreach_set('value', np.array(s.p, 'i')); me.attributes.new('bone', 'INT', 'CORNER').data.foreach_set('value', np.array([x for q in s.b for x in q], 'i')); o['bones'] = repr(s.bones)
        if link: bpy.context.scene.collection.objects.link(o)
        return o

def _whole(fn): # a primitive is one piece, also when it is made of others
    def f(s, *a, **k):
        if s.deep == 0: s.piece += 1
        s.deep += 1
        try: return fn(s, *a, **k)
        finally: s.deep -= 1
    return f
for _n in ('loft', 'box', 'cyl', 'lathe', 'ico', 'beam', 'gable', 'hip', 'poly'): setattr(Geo, _n, _whole(getattr(Geo, _n)))

AGE = 0. # how much wind and weather have done to the paint of everything that is made from now on: 0 new, 1 for the game
def aged(c, lit, k):
    """Takes the shine off white walls, gold and straw and some colour off the rest. Leaves alone what glows and what takes the colour of an owner."""
    s = np.where(c <= .0031308, c*12.92, 1.055*np.maximum(c, 1e-6)**(1/2.4)-.055); v = s.max(1, keepdims=True); s = (v+(s-v)*(1-.24*k))*(1-k*(.05+.17*smooth(.55, .95, v))); new = np.where(s <= .04045, s/12.92, ((s+.055)/1.055)**2.4)
    r = np.maximum(c[:, 0], 1e-6); keep = lit | ((c[:, 0] > .2) & (c[:, 1]/r < .16) & (c[:, 2]/r < .16)); return np.where(keep[:, None], c, new)

def _attrs(me, loopcol, a):
    if AGE: loopcol = aged(loopcol.astype('f8'), np.repeat(a[:, 0] > 0, [p.loop_total for p in me.polygons]), AGE)
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); ca.data.foreach_set('color', np.c_[loopcol, np.ones(len(loopcol), 'f')].astype('f').ravel())
    for i, k in enumerate(('emit', 'metal', 'trans')):
        me.attributes.new(k, 'FLOAT', 'FACE').data.foreach_set('value', a[:, i].astype('f'))

def tri_mesh(name, V, T, C, mat, extra=None):
    """Fast numpy mesh: V (n,3), T (m,3), C (m,3) linear colour per face."""
    me = bpy.data.meshes.new(name); m = len(T); me.vertices.add(len(V)); me.vertices.foreach_set('co', V.astype('f').ravel())
    me.loops.add(m*3); me.loops.foreach_set('vertex_index', T.astype('i').ravel()); me.polygons.add(m); me.polygons.foreach_set('loop_start', np.arange(0, m*3, 3, 'i'))
    me.update(calc_edges=True); _attrs(me, np.repeat(C.astype('f'), 3, 0), extra if extra is not None else np.zeros((m, 3), 'f'))
    me.shade_flat(); me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def inst(o, x, y, z, rz=0, s=1, tilt=(0, 0)):
    n = bpy.data.objects.new(o.name, o.data); n.location = (x, y, z); n.rotation_euler = (tilt[0], tilt[1], rz); n.scale = (s,)*3 if not hasattr(s, '__len__') else s
    bpy.context.scene.collection.objects.link(n); return n

# ---------- noise ----------
def _h(ix, iy, seed):
    h = (ix.astype(np.int64)*374761393+iy.astype(np.int64)*668265263+seed*1442695041) & 0xffffffff
    h = ((h ^ (h >> 13))*1274126177) & 0xffffffff; return ((h ^ (h >> 16)) & 0xffffff)/0xffffff
def noise(x, y, seed=0):
    x, y = np.asarray(x, float), np.asarray(y, float); ix, iy = np.floor(x), np.floor(y); fx, fy = x-ix, y-iy; u, v = fx**3*(fx*(fx*6-15)+10), fy**3*(fy*(fy*6-15)+10)
    def g(a, b): t = _h(ix+a, iy+b, seed)*2*PI; return np.cos(t)*(fx-a)+np.sin(t)*(fy-b)
    return 1.5*((g(0, 0)*(1-u)+g(1, 0)*u)*(1-v)+(g(0, 1)*(1-u)+g(1, 1)*u)*v)
def fbm(x, y, o=5, seed=0):
    s, a = 0, .5
    for i in range(o): s = s+a*noise(x, y, seed+i*17); x, y, a = x*2.03+13.1, y*2.03+7.7, a*.5
    return s
def ridged(x, y, o=5, seed=0):
    s, a, w = 0, .5, 1.
    for i in range(o): n = (1-np.abs(noise(x, y, seed+i*31)))**2*w; s = s+a*n; w = np.clip(n*1.6, 0, 1); x, y, a = x*2.07+5.3, y*2.07+9.1, a*.5
    return s

# ---------- look ----------
LOOK = {}
def look(sun=(.5, -.4, .6), sun_col='#ffe2b8', sun_e=4., sun_size=1.5, zenith='#3f86c9', horizon='#cfe6ee', glow='#ffe0b0', glow_a=.5, sky_e=1., light_e=1., fog=.0006, fog_max=.93, fog_pow=1.3, fog_e=1., ramp=None):
    LOOK.update(locals()); S = Vector(sun).normalized(); LOOK['S'] = S
    d = bpy.data.lights.new('Sun', 'SUN'); d.energy = sun_e; d.color = col(sun_col); d.angle = math.radians(sun_size); o = bpy.data.objects.new('Sun', d); o.rotation_euler = S.to_track_quat('Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)
    w = bpy.data.worlds.new('Sky'); bpy.context.scene.world = w
    if not w.node_tree: w.use_nodes = True
    t = w.node_tree; t.nodes.clear(); N = NT(t); c = N.sky(N.n('TexCoord').outputs['Generated'])
    lp = N.n('LightPath'); st = N.math('ADD', N.math('MULTIPLY', lp.outputs['Is Camera Ray'], sky_e-light_e), light_e)
    bg = N.n('Background'); t.links.new(c, bg.inputs[0]); t.links.new(st, bg.inputs[1]); t.links.new(bg.outputs[0], N.n('OutputWorld').inputs[0])

class NT:
    def __init__(s, t): s.t = t
    def n(s, k, **kw):
        n = s.t.nodes.new('ShaderNode'+k)
        for a, b in kw.items(): setattr(n, a, b)
        return n
    def put(s, sock, v):
        if hasattr(v, 'is_output'): s.t.links.new(v, sock)
        else: sock.default_value = v
    def math(s, op, a, b=0., clampit=False):
        n = s.n('Math', operation=op, use_clamp=clampit); s.put(n.inputs[0], a); s.put(n.inputs[1], b); return n.outputs[0]
    def attr(s, k, out='Fac'): return s.n('Attribute', attribute_name=k).outputs[out]
    def mix(s, f, a, b, mode='MIX'):
        n = s.n('Mix', data_type='RGBA', blend_type=mode, clamp_factor=True); s.put(n.inputs[0], f)
        for i, v in ((6, a), (7, b)): s.put(n.inputs[i], v if hasattr(v, 'is_output') else (*col(v), 1))
        return n.outputs[2]
    def sky(s, vec):
        L = LOOK; nv = s.n('VectorMath', operation='NORMALIZE'); s.put(nv.inputs[0], vec)
        sep = s.n('SeparateXYZ'); s.put(sep.inputs[0], nv.outputs[0]); z = s.math('MAXIMUM', sep.outputs[2], 0.)
        r = s.n('ValToRGB'); s.put(r.inputs[0], s.math('POWER', z, .6)); e = r.color_ramp.elements
        stops = L['ramp'] or [(0, L['horizon']), (.62, L['zenith'])]
        e[0].position, e[0].color = stops[0][0], (*col(stops[0][1]), 1); e[1].position, e[1].color = stops[-1][0], (*col(stops[-1][1]), 1)
        for p, c in stops[1:-1]: k = e.new(p); k.color = (*col(c), 1)
        dt = s.n('VectorMath', operation='DOT_PRODUCT'); s.put(dt.inputs[0], nv.outputs[0]); dt.inputs[1].default_value = L['S']; m = s.math('MAXIMUM', dt.outputs['Value'], 0.)
        g = s.math('ADD', s.math('MULTIPLY', s.math('POWER', m, 6.), L['glow_a']), s.math('MULTIPLY', s.math('POWER', m, 90.), L['glow_a']*2.2))
        gl = s.mix(1., g, L['glow'], 'MULTIPLY'); return s.mix(1., r.outputs[0], gl, 'ADD')
    def fogged(s, shader):
        """Aerial perspective in the material, camera rays only."""
        L = LOOK; cd = s.n('CameraData'); f = s.math('SUBTRACT', 1., s.math('EXPONENT', s.math('MULTIPLY', s.math('POWER', s.math('MULTIPLY', cd.outputs['View Distance'], L['fog']), L['fog_pow']), -1.)))
        f = s.math('MULTIPLY', s.math('MULTIPLY', f, L['fog_max']), s.n('LightPath').outputs['Is Camera Ray'])
        inc = s.n('VectorMath', operation='MULTIPLY'); s.put(inc.inputs[0], s.n('NewGeometry').outputs['Incoming']); inc.inputs[1].default_value = (-1, -1, 0)
        ad = s.n('VectorMath', operation='ADD'); s.put(ad.inputs[0], inc.outputs[0]); ad.inputs[1].default_value = (0, 0, .03)
        em = s.n('Emission'); s.put(em.inputs[0], s.sky(ad.outputs[0])); em.inputs[1].default_value = L['fog_e']*L['sky_e']
        m = s.n('MixShader'); s.put(m.inputs[0], f); s.put(m.inputs[1], shader); s.put(m.inputs[2], em.outputs[0]); s.t.links.new(m.outputs[0], s.n('OutputMaterial').inputs[0])

def _mat(name):
    m = bpy.data.materials.new(name)
    if not m.node_tree: m.use_nodes = True
    m.node_tree.nodes.clear(); return m, NT(m.node_tree)
def paint():
    if 'Paint' in bpy.data.materials: return bpy.data.materials['Paint']
    m, N = _mat('Paint'); c = N.attr('Col', 'Color'); ri = N.n('ObjectInfo').outputs['Random']
    h = N.n('HueSaturation'); N.put(h.inputs['Color'], c); N.put(h.inputs['Hue'], N.math('ADD', N.math('MULTIPLY', ri, .035), .4825)); N.put(h.inputs['Value'], N.math('ADD', N.math('MULTIPLY', ri, .3), .85)); c = h.outputs[0]
    b = N.n('BsdfPrincipled'); N.put(b.inputs['Base Color'], c); me = N.attr('metal'); N.put(b.inputs['Metallic'], N.math('MULTIPLY', me, .8)); N.put(b.inputs['Roughness'], N.math('SUBTRACT', .85, N.math('MULTIPLY', me, .5))); b.inputs['Specular IOR Level'].default_value = .25
    N.put(b.inputs['Emission Color'], c); N.put(b.inputs['Emission Strength'], N.attr('emit'))
    tr = N.n('BsdfTranslucent'); N.put(tr.inputs[0], c); x = N.n('MixShader'); N.put(x.inputs[0], N.attr('trans')); N.put(x.inputs[1], b.outputs[0]); N.put(x.inputs[2], tr.outputs[0]); N.fogged(x.outputs[0]); return m
def water_mat():
    m, N = _mat('Water'); c = N.attr('Col', 'Color'); fo = N.attr('emit'); b = N.n('BsdfPrincipled'); N.put(b.inputs['Base Color'], c)
    N.put(b.inputs['Roughness'], N.math('ADD', .07, N.math('MULTIPLY', fo, .8))); b.inputs['IOR'].default_value = 1.33
    N.put(b.inputs['Specular IOR Level'], N.math('SUBTRACT', .5, N.math('MULTIPLY', fo, .4))); N.fogged(b.outputs[0]); return m

# ---------- sea ----------
def sea(cam, height=None, ships=(), shallow='#6fe0cc', mid='#1f9fb0', deep='#0c4f7c', d1=5., d2=26., amp=.35, r0=5., far=9000., seg=620, foam=1., patch=.02, calm=700., swell=1., freq=1., seed=3, foamw=1., caps=0., heading=None, fov=None, fgrow=900., fade=1e9):
    """Polar grid around the camera so facets stay a similar size on screen; foam is whole triangles."""
    rng = np.random.default_rng(seed); cx, cy = cam[0], cam[1]; g = 1+2*PI/seg*1.05; nr = int(math.log(far/r0)/math.log(g)); R = r0*g**np.arange(nr)
    if heading is not None: span = fov; a0 = heading-span/2; ns = int(seg*span/(2*PI)); wrap = False
    else: span = 2*PI; a0 = 0; ns = seg; wrap = True
    k = np.arange(ns); A = a0+(k[None]+(np.arange(nr)[:, None] % 2)*.5+(rng.random((nr, ns))-.5)*.6)/ns*span; Q = R[:, None]*(1+(rng.random((nr, ns))-.5)*.6*(g-1)); X, Y = cx+np.cos(A)*Q, cy+np.sin(A)*Q
    x, y = X*freq, Y*freq; w = np.sin(x*.21+y*.13)*.45+np.sin(-x*.11+y*.27+1.3)*.4+np.sin(x*.05+y*.06+4)*.8*swell; Z = (w*.85+(rng.random((nr, ns))-.5)*.62)*amp*(1+Q/calm)**.25/(1+Q/fade)
    ids = np.arange(nr*ns).reshape(nr, ns); i = np.arange(nr-1)[:, None]; j = np.arange(ns if wrap else ns-1)[None]; n = (j+1) % ns; a, b, d, e = ids[i, j], ids[i, n], ids[i+1, j], ids[i+1, n]; odd = np.broadcast_to(i % 2 == 1, a.shape)
    t1 = np.where(odd[..., None], np.stack([a, b, e], -1), np.stack([a, b, d], -1)); t2 = np.where(odd[..., None], np.stack([a, e, d], -1), np.stack([b, e, d], -1)); T = np.concatenate([t1.reshape(-1, 3), t2.reshape(-1, 3)])
    V = np.stack([X, Y, Z], -1).reshape(-1, 3); C = V[T].mean(1); px, py = C[:, 0], C[:, 1]; m = len(T); r1, r2 = rng.random(m), rng.random(m)
    dep = -height(px, py) if height else np.full(m, 99.); keep = dep > -1.5; n1 = .5+.7*fbm(px*patch, py*patch, 3, 5)
    dd = np.clip(dep, 0, None)*(.75+.5*n1); c = np.array(col(shallow))[None]; f1 = smooth(0, d1, dd)[:, None]; f2 = smooth(d1*.6, d2, dd)[:, None]; c = c*(1-f1)+np.array(col(mid))*f1; c = c*(1-f2)+np.array(col(deep))*f2
    c = c*(.85+.3*n1)[:, None]*(.93+.14*r1)[:, None]
    n2 = .5+.8*noise(px*.06, py*.06, 9); I = np.zeros(m); D = np.hypot(px-cx, py-cy); fw = foamw*(1+D/fgrow)
    if height: I = np.maximum((1-smooth(.1*fw, 1.1*fw, dd*(.5+n2)))*1.1, .5*np.exp(-((dd-2.6*fw*(.7+.6*n2))/(.35*fw))**2))
    if caps: I = np.maximum(I, caps*smooth(.55, 1.05, C[:, 2]/amp)*n2/(1+D/160))
    for s in ships:
        sx, sy, hd, L, B = s[:5]; pw = s[5] if len(s) > 5 else 1; qx, qy = px-sx, py-sy; lx = qx*math.cos(hd)+qy*math.sin(hd); lz = np.abs(-qx*math.sin(hd)+qy*math.cos(hd)); back = L*.5-lx; ln = L*4*pw
        fade = 1-smooth(0, ln, back); hw = B*np.sqrt(np.clip(back/(L*.42), 0, 1)); arm = hw+np.clip(back-L*.2, 0, None)*.2; wd = .3*B+np.clip(back, 0, None)*.03
        arms = np.clip(1.15-np.abs(lz-arm)/wd, 0, 1)*(back > -.1*B)*fade; stern = (1-smooth(B*.3, B*(.95+np.clip(back, 0, None)/L*.35), lz))*smooth(L*.9, L*1.03, back)*(1-smooth(L, ln*.9, back))*.75
        rim = np.clip(1-np.abs(lz-hw)/(B*.3), 0, 1)*(back > -.15*B)*(back < L*1.03)*.8; I = np.maximum(I, np.maximum(np.maximum(arms, stern), rim))
    fm = (r2 < I*foam).astype(float); c = c*(1-fm[:, None])+np.array(col('#eef7f8'))*fm[:, None]*(.85+.15*r1)[:, None]
    ex = np.zeros((m, 3), 'f'); ex[:, 0] = fm; return tri_mesh('Sea', V, T[keep], c[keep], water_mat(), ex[keep])

# ---------- clouds ----------
def clouds(spots, seed=4, tint='#ffffff', shade='#b9cbe0', emit=.25):
    r = random.Random(seed)
    for (x, y, z, s) in spots:
        g = Geo(r.randrange(9999), .02)
        with g.mat(emit=emit):
            for i in range(r.randint(5, 9)): q = r.uniform(.45, 1)*(1-abs(i-3)*.07); g.ico(q, tint, ((i-3)*r.uniform(.5, .9), r.uniform(-.6, .6), q*.35), (1.15, 1, .62), .1, 1, shade)
        o = g.obj('Cloud'); o.location = (x, y, z); o.scale = (s, s, s); o.rotation_euler[2] = r.uniform(-.5, .5)

# ---------- camera + render + grade ----------
def camera(pos, target, lens=40, focus=None, fstop=None):
    d = bpy.data.cameras.new('Cam'); o = bpy.data.objects.new('Cam', d); o.location = pos; o.rotation_euler = (Vector(target)-Vector(pos)).to_track_quat('-Z', 'Y').to_euler(); d.lens = lens; d.clip_end = 40000; d.clip_start = .5
    if fstop: d.dof.use_dof = True; d.dof.aperture_fstop = fstop; d.dof.focus_distance = focus or (Vector(target)-Vector(pos)).length; d.dof.aperture_blades = 6
    bpy.context.scene.collection.objects.link(o); bpy.context.scene.camera = o

def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)

def _blur(a, r):
    for ax in (0, 1):
        for _ in range(3):
            p = [(0, 0)]*3; p[ax] = (r+1, r); q = np.cumsum(np.pad(a, p, 'edge'), ax, dtype='f8'); n = a.shape[ax]
            a = (np.take(q, np.arange(2*r+1, 2*r+1+n), ax)-np.take(q, np.arange(0, n), ax))/(2*r+1)
    return a.astype('f4')
def render(path, w=2560, h=1440, spp=256, exposure=1., bloom=.1, sat=1.08, contrast=.25, vignette=.3, tint=(1, 1, 1), thr=1.1):
    import tempfile, time
    s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    c = s.cycles; c.device = 'GPU'; c.samples = spp; c.use_adaptive_sampling = True; c.adaptive_threshold = .015; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.max_bounces = 5; c.diffuse_bounces = 3; c.glossy_bounces = 2; c.sample_clamp_indirect = 6; c.sample_clamp_direct = 30
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100; s.render.image_settings.file_format = 'OPEN_EXR'; s.render.image_settings.color_depth = '16'
    tmp = tempfile.mktemp(suffix='.exr'); s.render.filepath = tmp; t0 = time.time(); bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(tmp); im.colorspace_settings.name = 'Non-Color'; a = np.empty(w*h*4, 'f'); im.pixels.foreach_get(a); a = np.nan_to_num(a.reshape(h, w, 4)[..., :3]); os.remove(tmp)
    a = a*exposure*np.array(tint, 'f'); b = np.clip(a-thr*.75, 0, 8); k = w/2560
    a = a+sum(_blur(b, max(1, int(r*k)))*q for r, q in ((5, .5), (18, .35), (60, .3), (160, .25)))*bloom*4
    yy, xx = np.mgrid[0:h, 0:w]; q = np.hypot((xx/w-.5)*1.15, yy/h-.5); a *= (1-vignette*smooth(.25, .85, q))[..., None].astype('f')
    # Khronos-style neutral tone map: keeps the painted hues saturated
    mn = a.min(-1, keepdims=True); a = a-np.where(mn < .08, mn-6.25*mn*mn, .04); pk = a.max(-1, keepdims=True); st = .76; n = 1-(1-st)**2/(pk+(1-st)-st); aa = a*n/np.maximum(pk, 1e-6); gg = 1-1/(.15*(pk-n)+1); a = np.where(pk < st, a, aa*(1-gg)+n*gg)
    a = np.clip(a, 0, 1); a = np.where(a < .0031308, a*12.92, 1.055*np.power(a, 1/2.4)-.055); l = (a*np.array([.2126, .7152, .0722])).sum(-1, keepdims=True); a = np.clip(l+(a-l)*sat, 0, 1); a = a+(a*a*(3-2*a)-a)*contrast
    a = np.clip(a+(np.random.default_rng(1).random(a.shape)-.5)/255, 0, 1)
    o = bpy.data.images.new('out', w, h); o.colorspace_settings.name = 'Non-Color'; o.pixels.foreach_set(np.concatenate([a, np.ones((h, w, 1))], -1).astype('f').ravel()); o.filepath_raw = path; o.file_format = 'PNG'; o.save(); print(f'SAVED {path} {time.time()-t0:.0f}s')
