"""Everything that has joints: helpers for all of them, and the animals of the woods. The people are in folk.py, soldiers and creatures in troops.py. Everything stands upright with hanging arms; the game bends it (Assets/Scripts/Runtime/Animation).
Each `part` is one bone. Limbs hang straight down from their pivot, so the game only needs the pivots. Looks towards -Y; the right hand is at -X."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from civ_buildings import *
IRON, STEEL, BRONZE, LEATHER = '#8d979f', '#c3ccd2', '#c98f4a', '#6b4426'; INK = '#231a16'

def ell(x, y, z, a, b, n=8, rot=0): return [(x+a*math.cos(2*PI*i/n+rot), y+b*math.sin(2*PI*i/n+rot), z) for i in range(n)]
def skin(g, rings, c, on, cap0=False, cap1=False):
    """A tube whose rings hang on different bones, so it stretches over a joint."""
    n = len(rings[0])
    for i in range(len(rings)-1):
        for j in range(n): k = (j+1) % n; g.face([rings[i][j], rings[i][k], rings[i+1][k], rings[i+1][j]], c(i, j) if callable(c) else c, on=[on[i], on[i], on[i+1], on[i+1]])
    if cap0: g.face(rings[0][::-1], c(0, 0) if callable(c) else c, on=[on[0]]*n)
    if cap1: g.face(rings[-1], c(len(rings)-2, 0) if callable(c) else c, on=[on[-1]]*n)

def cape(g, c, top=1.53, low=.42, w=.3, y=.25, lining=None):
    """Hangs on the shoulders and swings in two halves."""
    mid = (top+low)/2
    with g.part('Cape', (0, y, top-.04)): pass
    with g.part('Cape2', (0, y+.07, mid)): pass
    R = [[(-w, y-.09, top), (-w*.45, y, top), (w*.45, y, top), (w, y-.09, top)], [(-w*1.25, y-.0, (top+mid)/2), (-w*.45, y+.07, (top+mid)/2), (w*.45, y+.07, (top+mid)/2), (w*1.25, y, (top+mid)/2)], [(-w*1.42, y+.03, mid), (-w*.5, y+.1, mid), (w*.5, y+.1, mid), (w*1.42, y+.03, mid)], [(-w*1.6, y+.07, low+.05), (-w*.55, y+.15, low), (w*.55, y+.15, low), (w*1.6, y+.07, low+.05)]]; on = ['Chest', 'Cape', 'Cape2', 'Cape2']
    for side, o in ((1, 0), (-1, -.025)):
        for i in range(3):
            for j in range(3): q = [(x, yy+o, z) for x, yy, z in (R[i][j], R[i][j+1], R[i+1][j+1], R[i+1][j])]; k = [on[i], on[i], on[i+1], on[i+1]]; col_ = c if side > 0 else (lining or cmix(c, '#1a1010', .25)); g.face(q[::side], cmix(col_, '#1a1010', .06*((i+j) % 2)) if j != 1 or side < 0 else col_, on=k[::side])

def leg4(g, k, x, y, top, knee, foot, r, c, hoof, hoof_h=.12):
    with g.part(k, (x, y, top)): g.beam((x, y, top+.12), (x, y, knee), r*1.75, c, 6, r*1.02)
    with g.part(k+'2', (x, y, knee)): g.ico(r*1.12, c, (x, y, knee), sub=0, jit=.03); g.beam((x, y, knee), (x, y, foot+hoof_h*.6), r*1.0, c, 6, r*.72); g.cyl(r*1.18, r*.85, hoof_h, 7, hoof, (x, y, foot-.08))
    with g.part(k+'3', (x, y, foot)): pass

# ---------- animals ----------
def beast(g, c, belly, body, neck, muzzle, legs, r, top, knee, hoof, tail):
    """body: rings (y, z, half width, half height); neck: base and top (y, z, w, h); legs: (x, front y, back y)."""
    d = cmix(c, '#1a1010', .15); m = body[len(body)//2]
    with g.part('Body', (0, m[0], m[1])): skin(g, [[(a*math.cos(2*PI*i/9), y, z+b*math.sin(2*PI*i/9)) for i in range(9)] for y, z, a, b in body], lambda i, j: belly if 5 <= j <= 7 else c if (i+j) % 3 else d, ['Body']*len(body), True, True)
    (y0, z0, w0, h0), (y1, z1, w1, h1) = neck; t = Vector((0, y1-y0, z1-z0)).normalized(); f = Vector((1, 0, 0)).cross(t); ring = lambda y, z, a, b: [tuple(Vector((0, y, z))+Vector((1, 0, 0))*a*math.cos(2*PI*i/8)+f*b*math.sin(2*PI*i/8)) for i in range(8)]
    with g.part('Neck', (0, y0, z0)): pass
    with g.part('Muzzle', (0, y1, z1)): pass
    skin(g, [ring(y0, z0, w0, h0), ring(lerp(y0, y1, .5), lerp(z0, z1, .5), lerp(w0, w1, .6), lerp(h0, h1, .6)), ring(y1, z1, w1, h1)], c, ['Body', 'Neck', 'Neck'], cap1=True)
    with g.part('Muzzle'): g.loft([[(a*math.cos(2*PI*i/8), y, z+b*math.sin(2*PI*i/8)) for i in range(8)] for y, z, a, b in muzzle], lambda i, j: c if i < len(muzzle)-3 else cmix(c, belly, .5), cap0=True, cap1=True)
    x, fy, by = legs
    for k, xx, yy in (('FL', x, fy), ('FR', -x, fy), ('BL', x, by), ('BR', -x, by)): leg4(g, k, xx, yy, top, knee, .06, r*(1.12 if k[0] == 'B' else 1), d, hoof, .1)
    with g.part('Tail', (0, *tail[0][:2])): g.loft([ell(0, y, z, q, q, 6) for y, z, q in tail], c, cap0=True, cap1=True)
def deer(g):
    c = '#a8703c'; beast(g, c, '#e0c49a', ((-.66, 1.3, .1, .14), (-.52, 1.27, .24, .29), (-.1, 1.24, .28, .29), (.35, 1.26, .28, .28), (.66, 1.32, .23, .25), (.84, 1.36, .08, .12)), ((-.5, 1.34, .17, .22), (-.92, 2.0, .1, .13)), ((-.84, 2.12, .08, .1), (-.95, 2.1, .125, .14), (-1.12, 2.05, .1, .11), (-1.32, 1.97, .07, .075), (-1.4, 1.95, .055, .05)), (.17, -.42, .6), .062, 1.12, .6, '#2b211a', ((.8, 1.42, .05), (.92, 1.4, .07), (.98, 1.26, .02)))
    with g.part('Muzzle'):
        g.ico(.045, INK, (0, -1.42, 1.97), sub=0)
        for s in (-1, 1):
            g.face([(s*.09, -.93, 2.2), (s*.36, -.86, 2.32), (s*.13, -.86, 2.1)][::s], c); g.ico(.027, INK, (s*.115, -1.06, 2.12), sub=0); P = [(s*.06, -.93, 2.2), (s*.2, -.84, 2.48), (s*.36, -.86, 2.72), (s*.34, -.98, 2.95)]; [g.beam(a, b, .032-.007*i, '#d8c6a2', 5, .025-.007*i) for i, (a, b) in enumerate(zip(P, P[1:]))]; g.beam(P[1], (s*.18, -1.08, 2.62), .024, '#d8c6a2', 4, .006); g.beam(P[2], (s*.52, -.88, 2.86), .02, '#d8c6a2', 4, .005)
    with g.part('Body'): g.ico(.15, '#f1e6d2', (0, .8, 1.3), (1, .5, 1.2), sub=0); [g.ico(.035, '#e8d0a8', (s*(.2+.05*(i % 2)), -.2+.2*i, 1.42+.04*(i % 2)), (.5, 1, 1), sub=0) for s in (-1, 1) for i in range(4)]
def boar(g):
    c = '#5d4636'; beast(g, c, '#463428', ((-.72, .95, .2, .24), (-.5, .98, .36, .42), (0, .94, .4, .4), (.45, .92, .36, .37), (.75, .92, .24, .27), (.86, .92, .08, .1)), ((-.6, .98, .27, .33), (-.86, .92, .21, .25)), ((-.8, .94, .14, .17), (-.92, .9, .22, .24), (-1.12, .82, .155, .165), (-1.36, .73, .105, .11), (-1.42, .72, .1, .105)), (.2, -.42, .5), .078, .72, .38, '#2b211a', ((.82, 1.08, .035), (.98, 1.1, .03), (1.06, .98, .02)))
    with g.part('Muzzle'): g.cyl(.09, .09, .02, 8, '#c08a76', (0, 0, 0)) if False else g.box(.19, .03, .17, '#c08a76', (0, -1.44, .635)); [(g.beam((s*.1, -1.22, .7), (s*.19, -1.36, .9), .036, '#f1e6d2', 5, .006), g.face([(s*.1, -.86, 1.08), (s*.28, -.82, 1.3), (s*.24, -.76, 1.05)][::s], '#463428'), g.ico(.024, INK, (s*.17, -1.04, .97), sub=0)) for s in (-1, 1)]
    with g.part('Body'): [g.face([(0, -.62+.17*i, 1.32-.02*abs(i-2)), (0, -.42+.17*i, 1.33-.02*abs(i-2)), (0, -.42+.17*i, 1.56-.025*abs(i-2))][::k], INK) for i in range(8) for k in (1, -1)]
def wolf(g):
    c = '#7d8187'; beast(g, c, '#b4b2ac', ((-.6, 1.08, .12, .16), (-.45, 1.07, .25, .3), (-.05, 1.05, .25, .27), (.35, 1.07, .21, .22), (.62, 1.1, .17, .19), (.74, 1.1, .06, .08)), ((-.46, 1.14, .2, .26), (-.8, 1.44, .15, .18)), ((-.72, 1.5, .1, .12), (-.84, 1.5, .165, .165), (-1., 1.46, .13, .13), (-1.2, 1.39, .075, .08), (-1.32, 1.36, .06, .06)), (.15, -.4, .52), .058, .95, .5, '#3a3d44', ((.7, 1.18, .05), (.95, 1.06, .1), (1.2, .84, .11), (1.38, .66, .02)))
    with g.part('Muzzle'): g.ico(.035, INK, (0, -1.34, 1.38), sub=0); [(g.face([(s*.04, -.86, 1.62), (s*.17, -.84, 1.58), (s*.12, -.83, 1.86)][::k], '#5a5e66'), g.ico(.024, '#ffcf3f', (s*.09, -1.02, 1.53), sub=0)) for s in (-1, 1) for k in (1, -1)]
    with g.part('Body'): g.ico(.29, '#5a5e66', (0, -.36, 1.22), (.85, 1.1, .75), .14, 1)

U = dict(Deer=deer, Boar=boar, Wolf=wolf) # people come from folk.py, soldiers and creatures from troops.py
HELD = dict(GermanSpearman='Spear', GreekSpearman='Dory', GermanRider='Lance', GreekRider='Dory', GreekChampion='Xyston', GermanChampion='Greatsword', GermanArcher='Crossbow', GreekArcher='Bow', GreekHunter='Bow', GermanHunter='Bow', GermanMonk='Crozier', GreekMonk='Thyrsos', GreekBeast='Labrys')
def bend(g, names, pivot, rx=0, ry=0, move=None):
    """Turns some bones for a still picture."""
    ids = {list(g.bones).index(n) for n in names if n in g.bones}; M = Matrix.Translation(pivot) @ Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ Matrix.Translation(-Vector(pivot)) if move is None else Matrix.Translation(move)
    for f, b in zip(g.f, g.b):
        for v, k in zip(f, b):
            if k in ids: g.v[v] = (M @ Vector(g.v[v]))[:]
    return M
def portrait(g, k, weapons, short=False):
    """Someone who stands at ease with the weapon in hand. short: long shafts end just above the head, for small pictures."""
    U[k](g); B = {n: Vector(p) for n, p in g.bones.items()}
    if 'HandR' not in B: return
    low = k in ('GermanArcher',); bend(g, ('ArmR', 'ForeR', 'HandR'), B['ArmR'], rx=.12); M = Matrix.Translation(B['ArmR']) @ Matrix.Rotation(.12, 4, 'X') @ Matrix.Translation(-B['ArmR']); e = M @ B['ForeR']; bend(g, ('ForeR', 'HandR'), e, rx=-1.35); h = Matrix.Translation(e) @ Matrix.Rotation(-1.35, 4, 'X') @ Matrix.Translation(-e) @ M @ B['HandR']
    bend(g, ('ForeL', 'HandL'), B['ForeL'], rx=-.9); hl = Matrix.Translation(B['ForeL']) @ Matrix.Rotation(-.9, 4, 'X') @ Matrix.Translation(-B['ForeL']) @ B['HandL']
    if 'Shield' in B: bend(g, ('Shield',), None, move=hl+Vector((.04, -.15, .06))-B['Shield'])
    if k in HELD:
        n = len(g.v); tall = max(v[2] for v in g.v)
        with g.at(*h):
            weapons[HELD[k]](g)
            if HELD[k] == 'Bow': g.beam((0, .28, -.8), (0, .28, .8), .008, '#f0ead8', 3)
        if short and HELD[k] in ('Spear', 'Dory', 'Lance', 'Xyston', 'Crozier', 'Thyrsos'):
            z = [v[2] for v in g.v[n:]]; a, b, keep = h.z+.25, max(z), .8 if 'Seat' in B else .6; d = max(0, b-tall-.12); e = b-keep; low = min(0, min(z)); fit = lambda q: q-d if q >= e else a+(q-a)*(e-d-a)/(e-a) if q > a else q-low*clamp((h.z-.3-q)/.6); g.v[n:] = [(x, y, fit(q)) for x, y, q in g.v[n:]]
