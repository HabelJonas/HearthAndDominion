# blender -b -P world_scenes.py -- <world1|world2|env1|env2|title> <out.png> [w h spp]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hd_kit import *; from hd_ships import *; from hd_world import *
import time; T0 = time.time()
a = sys.argv[sys.argv.index('--')+1:]; which, out = a[0], os.path.abspath(a[1]); w, h, spp = (int(x) for x in (a[2:5] or (2560, 1440, 320))); reset(); R = random.Random(7)
G1 = '#7fb648'; hz = lambda H, x, y: float(H(np.array([float(x)]), np.array([float(y)]))[0])
def forest(H, box, n, gap, seed, pines, leaves, dens=None, **k):
    d = dens or (lambda x, y, z: smooth(-.12, .22, fbm(x/120, y/120, 3, seed+40))*.95+.03); pts = scatter(H, box, n, d, gap, seed, **k)
    for p in pts:
        hi = p[2] > 55+R.uniform(-25, 25) or R.random() < .22; inst(R.choice(pines if hi else leaves), p[0], p[1], p[2]-.4, R.uniform(0, 6.28), R.uniform(.8, 1.35)*k_s[0], (R.uniform(-.05, .05), R.uniform(-.05, .05)))
    print('trees', len(pts), f'{time.time()-T0:.0f}s')
k_s = [1.]

if which == 'world1':  # Landfall: the settlers' ship reaches the first great island
    look(sun=(-.72, -.42, .5), sun_col='#ffdcaa', sun_e=4.6, zenith='#2f84cc', horizon='#d3ebea', glow='#ffd49a', glow_a=.3, sky_e=1., light_e=.95, fog=.00036, fog_pow=1.35, fog_max=.9)
    def H(x, y):
        a, _ = island(x, y, 180, 1300, 1080, 780, 21, 330, 24, 30, -.05, bays=((70, 560, 190, .55),), power=1.4, inner=.26, scale=1.12); a = terrace(a, 26, .55)
        b, _ = island(x, y, -300, 690, 210, 190, 33, 40, 20, 40, .5, inner=.6); c, _ = island(x, y, 980, 760, 300, 210, 44, 110, 18, 40, .3, inner=.35); a = np.maximum(a, np.maximum(terrace(b, 22, .6), terrace(c, 22, .5)))
        return pad(a, x, y, -250, 640, 34, 58)
    PAL['green']['snow'] = 175
    terrain('Main', H, -1150, 1500, 380, 2100, 8.5, 'green', 2)
    def H2(x, y): p, _ = island(x, y, -1900, 2300, 700, 500, 61, 420, 20, 40, .1); q, _ = island(x, y, 2300, 2600, 800, 500, 71, 520, 20, 40, .1); return terrace(np.maximum(p, q), 30, .5)
    terrain('Far', H2, -2800, 3300, 1600, 3300, 26, 'green', 3)
    pines = [pine(i, c) for i, c in enumerate(('#3f7f4a', '#4b8a4c', '#356e48'))]; leaves = [leafy(i+9, c, d) for i, (c, d) in enumerate((('#7fb83f', '#4a8536'), ('#94c04a', '#5a8f38'), ('#69a63c', '#3c7434'), ('#c9a53a', '#8a7a30')))]; k_s[0] = 1.35
    forest(H, (-1050, 1300, 430, 1750), 200000, 9.2, 3, pines, leaves, zr=(5, 175), smax=.95, avoid=((-250, 640, 42),))
    pl = [palm(i) for i in range(3)]; plant(scatter(H, (-900, 1200, 430, 1000), 26000, lambda x, y, z: .22, 13, 8, (2.4, 6.5), .3), pl, R, (1.1, 1.7)); rk = [rock(i) for i in range(4)]; plant(scatter(H, (-1000, 1300, 420, 1300), 9000, lambda x, y, z: .25, 16, 9, (-1.5, 160), 2.), rk, R, (1.2, 4.2))
    g = Geo(3); colossus(g, -250, 630, 58, 2.3, -1.2); arch(g, 455, 560, -4, 1.9, .5); arch(g, -95, 585, -6, .9, -.3)
    zz = hz(H, 85, 800)
    for i in range(9): q = 2*PI*i/9; X, Y = 85+26*math.cos(q), 800+22*math.sin(q); column(g, X, Y, hz(H, X, Y)-.5, 17, 1.7, (0, .5, 0, 0, .3, 0, .75, 0, 0)[i], i % 3 == 1)
    g.obj('Myth'); s = hearthbearer().obj('Hearthbearer'); s.rotation_euler = (math.radians(2), math.radians(-1.5), 1.36)
    cam = (-42, -80, 25); camera(cam, (-15, 60, 25.5), 26, fstop=11, focus=88)
    sea(cam, H, [(0, 0, 1.36, 30, 4.9)], amp=.45, d1=7, d2=30, seg=900, caps=.35, foamw=1.3, heading=PI/2, fov=PI*.95)
    clouds([(-700, 1500, 330, 120), (250, 2100, 520, 170), (900, 1700, 400, 130), (1500, 2400, 560, 190), (-1500, 2300, 520, 180), (560, 1250, 300, 62), (-250, 1900, 610, 110)])
    gulls([(-12, 6, 27), (14, 22, 31), (20, 10, 24), (30, 50, 36), (-20, 40, 33), (44, 36, 27), (2, 70, 39)], 3, .9)
    render(out, w, h, spp, exposure=1.02, bloom=.07, contrast=.26, sat=1.1)

elif which == 'world2':  # The archipelago seen from above: one island per culture and biome
    look(sun=(-.6, -.3, .62), sun_col='#ffe6c0', sun_e=4.4, zenith='#3a8fd6', horizon='#d9eff0', glow='#ffe0b0', glow_a=.25, sky_e=1., light_e=.95, fog=.00021, fog_pow=1.7, fog_max=.88)
    I = [('green', (0, 120, 640, 460, 121, 230, 20, 30, .0), dict(bays=((-60, -330, 150, .5),), inner=.3)), ('snow', (-1130, 900, 620, 480, 133, 300, 22, 44, .15), {}), ('desert', (1130, 330, 560, 420, 147, 130, 18, 34, .0), dict(inner=.4)), ('volcano', (560, 1560, 620, 460, 158, 0, 24, 40, .15), {}), ('myth', (-930, -160, 330, 260, 166, 120, 20, 44, .3), dict(inner=.35)), ('green', (640, -560, 250, 170, 177, 50, 16, 26, .1), dict(inner=.4)), ('green', (-420, 1900, 500, 300, 181, 260, 20, 40, .1), {})]
    hs = []
    for k, (p, q, kw) in enumerate(I):
        def f(x, y, q=q, kw=kw, p=p):
            z, m = island(x, y, *q, **kw)
            if p == 'volcano': d = np.hypot(x-560, y-1560); cone = 470*np.clip(1-d/430, 0, 1)**1.35*(1+.12*noise(x/60, y/60, 4)); z = np.maximum(z, np.where(m > .05, cone+20, z)); z = np.where(d < 74, np.minimum(z, 300+d*.6), z)
            z = terrace(z, 22, .55)
            if k_pad: 
                if p == 'green' and q[0] == 0: z = pad(z, x, y, -10, 70, 95, 40); z = pad(z, x, y, -60, -120, 120, 15, 1.5); z = pad(z, x, y, 190, -70, 95, 17, 1.5)
                if p == 'desert': z = pad(z, x, y, 1090, 210, 90, 16)
                if p == 'myth': z = pad(z, x, y, -930, -200, 40, 46)
            return z
        hs.append(f)
    k_pad = True; H = lambda x, y: np.max([f(x, y) for f in hs], 0)
    for k, (p, q, kw) in enumerate(I):
        def pf(x, y, z, nz, c, ex, r, p=p):
            if p == 'volcano':
                d = np.hypot(x-560, y-1560); an = np.arctan2(y-1560, x-560); lv = (d < 62) | ((np.abs(np.sin(an*2.5+1.1+.35*noise(d/60, d*0, 3))) < .075+.02*r)&(d > 62)&(d < 330)&(z > 14)); c[lv] = np.array(col('#ff8018')); ex[lv, 0] = 1.
            return c, ex
        cx, cy, rx, ry = q[:4]; terrain(p, hs[k], cx-rx*1.35, cx+rx*1.35, cy-ry*1.35, cy+ry*1.35, 8 if k in (0, 2, 4, 5) else 12, p, 10+k, pf)
    print('terrain', f'{time.time()-T0:.0f}s')
    pines = [pine(i, c) for i, c in enumerate(('#3f7f4a', '#4b8a4c', '#356e48'))]; leaves = [leafy(i+9, c, d) for i, (c, d) in enumerate((('#7fb83f', '#4a8536'), ('#94c04a', '#5a8f38'), ('#69a63c', '#3c7434')))]; sp = [pine(i+20, '#4a7a6a', True) for i in range(3)]; my = [leafy(i+30, c, d) for i, (c, d) in enumerate((('#ef9ac0', '#b05a90'), ('#5fc0a0', '#2f8070'), ('#f4b6d0', '#c070a0')))]; pl = [palm(i) for i in range(3)]; k_s[0] = 1.45
    town = ((-10, 70, 82), (-60, -120, 112), (190, -70, 92)); forest(H, (-800, 850, -420, 700), 26000, 11, 3, pines, leaves, zr=(5, 170), avoid=town); forest(H, (350, 950, -780, -340), 6000, 11, 4, pines, leaves, zr=(5, 120))
    forest(H, (-1800, -450, 380, 1450), 16000, 13, 5, sp, sp, zr=(6, 230)); forest(H, (-1300, -560, -460, 150), 11000, 11, 6, my[1:2]*2+my[:1], my, zr=(5, 140), avoid=((-930, -200, 34),)); forest(H, (-50, 1250, 1050, 2050), 7000, 15, 7, pines, pines, zr=(6, 120)); forest(H, (-1000, 200, 1550, 2250), 6000, 17, 8, pines, leaves, zr=(6, 150))
    plant(scatter(H, (550, 1750, -120, 800), 14000, lambda x, y, z: .28*(fbm(x/90, y/90, 2, 5) > .02)+.02, 13, 8, (2.6, 22), .3, ((1090, 210, 60),)), pl, R, (1.5, 2.2))
    g = Geo(4); keep(g, -10, 80, 40, 1.9, .15); W = [(-10+88*math.cos(t), 70+80*math.sin(t)) for t in np.linspace(0, 2*PI, 9)[:-1]+.2]
    for i in range(8): p, q = W[i], W[(i+1) % 8]; wall(g, (*p, 40), (*q, 40), 13, 5, 26); tower(g, *p, 40, 6.2, 22, RED if i % 2 else TEAL, 9, ('#c23b2c', '#f2a63b') if i % 2 else None, 30)
    lighthouse(g, -205, -262, max(2, hz(H, -205, -262)), 1.9); temple(g, -930, -200, 47, .5, 1.9); ziggurat(g, 1090, 210, 16, 2.1); ziggurat(g, 1185, 290, 14, 1.); ziggurat(g, 1000, 270, 13, .8)
    hsz = [house(i, (RED, TEAL, RED, '#b5793f', RED)[i % 5], floors=1+(i % 3 > 0), e=1.2) for i in range(8)]; dsz = [house(20+i, '#e8d0a0', 9, 8, 1, False) for i in range(3)]
    for p in scatter(H, (-190, 60, -240, -10), 1500, lambda x, y, z: 1., 16.5, 12, (5, 38), .5, ((-10, 70, 98),)): inst(R.choice(hsz), *p, R.choice((0, PI/2, .3, 1.8))+R.uniform(-.1, .1), 1.5)
    for p in scatter(H, (1000, 1200, 120, 320), 500, lambda x, y, z: 1., 22, 13, (5, 30), .5, ((1090, 210, 56), (1185, 290, 30), (1000, 270, 26))): inst(R.choice(dsz), *p, R.uniform(0, 3), 1.5)
    for p in scatter(H, (-1010, -850, -290, -110), 60, lambda x, y, z: 1., 20, 13, (5, 50), .4, ((-930, -200, 44),)): column(g, p[0], p[1], p[2]-1, 14, 1.6, R.choice((.5, .8, 0)), True)
    fl = [field(i, 30, 22, c) for i, c in enumerate(('#e8c04a', '#a9c84e', '#d9a53c', '#8ab84a'))]
    for i in range(12): x, y = 145+(i % 4)*34, -112+(i//4)*28; z = hz(H, x, y); inst(fl[(i*7+i//4) % 4], x, y, z+.3, .04) if z > 8 else None
    wm = windmill(); [inst(wm, x, y, hz(H, x, y), .4, 2.) for x, y in ((128, -30), (285, -85), (180, 12))]
    for x, y in ((-95, -262), (-50, -270), (-5, -262)): pier(g, x, y+30, 62, -PI/2, 2.6, 7)
    g.obj('Built'); sh = hearthbearer().obj('Hearthbearer', False); ga = dominion().obj('Dominion', False); S = [(sh, -330, -640, .95, 2.3), (ga, 300, -330, 2.7, 1.9), (sh, 640, 130, .1, 1.9), (ga, -560, 420, 2.4, 1.9), (sh, 420, 860, 1.8, 1.9), (sh, -28, -300, 1.57, 1.6)]
    for o, x, y, rz, s in S: inst(o, x, y, 0, rz, s)
    cam = (-260, -1420, 800); camera(cam, (60, 230, 0), 31)
    sea(cam, H, [(x, y, rz, 30*s if o == sh else 44*s, 4.9*s, 1.1) for o, x, y, rz, s in S[:5]], amp=1.3, r0=300, seg=1300, d1=9, d2=34, foamw=1.25, fgrow=6000, fade=2600, calm=9000, patch=.012, freq=.3, heading=1.37, fov=PI*.62)
    clouds([(-560, -520, 300, 55), (980, -250, 330, 70), (-1500, 420, 420, 95), (330, 700, 400, 70), (1500, 1000, 450, 110), (-260, 1250, 460, 90), (-1100, 1900, 520, 140), (1300, 2300, 620, 170), (250, 2700, 640, 190), (380, -930, 330, 40)])
    g = Geo(9); smoke(g, 560, 1560, 330, 16, 34, 26, 48, '#6a5f66'); g.obj('Plume')
    render(out, w, h, spp, exposure=1.02, bloom=.06, contrast=.28, sat=1.12)

elif which == 'env1':  # First harbour: the settlement a few hours into a game
    look(sun=(-.62, -.5, .42), sun_col='#ffd29a', sun_e=4.9, zenith='#3d8fd0', horizon='#f0e2c8', glow='#ffcf90', glow_a=.35, sky_e=1., light_e=.95, fog=.0011, fog_pow=1.6, fog_max=.88)
    def H(x, y):
        z = 26*smooth(-20, 190, y+26*fbm(x/110, y*0+3, 3, 5))+(y+10+30*fbm(x/90, y/90, 3, 8))*.1; z = np.where(z > 0, z, z*1.3); z = z+150*smooth(230, 520, y+.25*np.abs(x))*(.35+ridged(x/230, y/230, 4, 12)); z = z+24*smooth(.1, .3, noise(x/90, y/90, 31))*smooth(60, 120, np.abs(x-10))*smooth(10, 70, y); z = terrace(z, 13, .5, 9)
        z = pad(z, x, y, 78, 205, 52, 47, 1.45); z = pad(z, x, y, -5, 42, 46, 6.5, 1.5); z = pad(z, x, y, -95, 100, 40, 15, 1.5); z = pad(z, x, y, 28, 105, 26, 14, 1.6); return z
    def pf(x, y, z, nz, c, ex, r):
        path = np.minimum(np.abs(x-(10+10*np.sin(y/26)))+np.where((y > 0)&(y < 150), 0, 99), np.hypot(x+5, (y-36)*1.3)-12); k = (path < 3.4)&(nz > .75)&(z > 2); c[k] = np.array(col('#d8bd8a'))*(.92+.14*r[k])[:, None]; return c, ex
    terrain('Bay', H, -330, 380, -70, 620, 4.2, 'green', 5, pf)
    pines = [pine(i, c) for i, c in enumerate(('#3f7f4a', '#4b8a4c', '#356e48'))]; leaves = [leafy(i+9, c, d) for i, (c, d) in enumerate((('#7fb83f', '#4a8536'), ('#94c04a', '#5a8f38'), ('#69a63c', '#3c7434'), ('#d0a03a', '#8f7430')))]; k_s[0] = 1.05
    av = ((78, 205, 58), (-5, 42, 50), (-95, 100, 50), (28, 105, 32), (10, 75, 14), (12, 135, 12)); forest(H, (-300, 340, 0, 520), 16000, 6.4, 5, pines, leaves, zr=(4, 130), avoid=av)
    bs = [bush(1), bush(2, '#94c04a', '#f2e05a'), bush(3, '#7fb648', '#e0607a')]; plant(scatter(H, (-200, 200, 0, 200), 2600, lambda x, y, z: .3, 6, 6, (3, 60), .5, ((-5, 42, 30), (78, 205, 50), (-95, 100, 40))), bs, R, (.8, 1.4)); rk = [rock(i) for i in range(4)]; plant(scatter(H, (-280, 300, -30, 260), 2500, lambda x, y, z: .22, 10, 9, (-1., 90), 2., ((-3, 40, 36), (78, 205, 52), (-95, 98, 42), (28, 105, 26), (-72, 126, 12))), rk, R, (.7, 2.)); pl = [palm(i) for i in range(2)]; plant(scatter(H, (-260, 260, -20, 60), 1500, lambda x, y, z: .3, 12, 8, (2, 4.6), .35, ((-5, 30, 34),)), pl, R, (.9, 1.3))
    hs = [house(i, r, w_, d_, f, True, 1.5) for i, (r, w_, d_, f) in enumerate(((RED, 8, 6.5, 2), (TEAL, 9, 6.5, 2), (RED, 7, 6, 1), ('#b5793f', 10, 7, 2), (STRAW, 7.5, 6, 1), (RED, 11, 7, 2)))]
    P = [(-32, 26, .1, 0), (-20, 58, -.2, 1), (-40, 50, 1.5, 5), (24, 28, -.1, 3), (30, 50, 1.45, 0), (-2, 68, .1, 5), (-52, 32, .3, 2), (46, 34, -.3, 1), (24, 88, 1.3, 0), (42, 102, .2, 2), (18, 112, -.4, 4), (36, 120, .1, 0), (-62, 62, .5, 4), (-30, 78, .1, 2), (54, 66, .5, 3), (-46, 72, 1.4, 0), (8, 86, .1, 3), (42, 80, 1.5, 1), (-16, 92, .3, 0), (62, 48, -.2, 0), (52, 116, .4, 5), (4, 128, .2, 2)]; g = Geo(5)
    for x, y, rz, k in P:
        z = hz(H, x, y); inst(hs[k], x, y, z, rz)
        if k in (0, 3, 5): smoke(g, x+2, y+1.5, z+12.5, 9, -.75, .8, .55)
    for i, (x, y, c) in enumerate(((-12, 34, '#c23b2c'), (-4, 45, '#3f7f94'), (6, 34, '#d9a53c'))): inst(stall(i, c), x, y, hz(H, x, y), (.2, PI, -.2)[i])
    # communal hearth in the square
    z = hz(H, -3, 36); g.cyl(3.2, 3., .6, 10, STONE[0], (-3, 37, z-.1)); g.lathe([(1.5, .5), (1.7, 1.1), (1.2, 1.3)], 9, STONE[2], (-3, 37, z)); fire(g, -3, 37, z+1.2, 2.); 
    for i in range(16): q = R.uniform(0, 6.28); d = R.uniform(4.5, 15); X, Y = -3+d*math.cos(q), 36+d*.7*math.sin(q); person(g, X, Y, hz(H, X, Y), R.choice(('#b5452f', '#2f5d8a', '#5d7a3a', '#c79a3a', '#8a4a7a', '#e0d3b8')), q+PI, 1.15, R.choice((None, '#8a6238')))
    keep(g, 84, 210, 47, 1.25, -.25); W = [(78+44*math.cos(t), 205+40*math.sin(t)) for t in np.linspace(0, 2*PI, 8)[:-1]-PI/2-.45]
    for i in range(7):
        p, q = W[i], W[(i+1) % 7]
        if i == 0: m = ((p[0]+q[0])/2, (p[1]+q[1])/2); d = ((q[0]-p[0])/38, (q[1]-p[1])/38); A, B = (m[0]-d[0]*5.4, m[1]-d[1]*5.4), (m[0]+d[0]*5.4, m[1]+d[1]*5.4); wall(g, (*p, 47), (*A, 47), 9, 3, 16); wall(g, (*B, 47), (*q, 47), 9, 3, 16); tower(g, *A, 47, 2.7, 13, None, 8, None, 16); tower(g, *B, 47, 2.7, 13, None, 8, ('#c23b2c', '#f2a63b'), 16); wall(g, (*A, 53.5), (*B, 53.5), 4, 3.4, 0)
        else: wall(g, (*p, 47), (*q, 47), 9, 3, 16)
        tower(g, *p, 47, 3.8, 15, TEAL if i % 2 else RED, 9, ('#c23b2c', '#f2a63b') if i % 3 == 0 else None, 18)
    fl = [field(i, 20, 14, c) for i, c in enumerate(('#e8c04a', '#a9c84e', '#dca83c'))]
    for i in range(6): x, y = -122+(i % 3)*23, 88+(i//3)*18; inst(fl[(i*2+i//3) % 3], x, y, hz(H, x, y)+.2, .03)
    wm = windmill(); inst(wm, -72, 126, hz(H, -72, 126), .5, 1.35); sp = [sheep(i) for i in range(3)]
    for i in range(12): x, y = R.uniform(-62, -46), R.uniform(82, 104); inst(R.choice(sp), x, y, hz(H, x, y), R.uniform(0, 6), 1.2)
    pier(g, -8, 6, 60, -PI/2, 2.4, 6.5); pier(g, 48, 8, 36, -PI/2+.1, 2.2, 4.5); lighthouse(g, 118, 6, max(1, hz(H, 118, 6)), 1.05)
    # harbour crane
    with g.at(2, 8, hz(H, 2, 8)): g.cyl(1.6, 1.3, 1, 8, STONE[1]); g.box(.7, .7, 9, '#7a5230', (0, 0, 1)); g.beam((0, 1.5, 8.5), (0, -8, 12), .35, '#8a6238'); g.beam((0, -7.6, 11.8), (0, -7.6, 6), .07, '#3a2c20'); crate(g, 0, -7.6, 4.4, 1.7)
    bo = [rowboat(i, c) for i, c in enumerate(('#b5452f', '#3f7f94', '#d9a53c'))]
    for i, (x, y, rz) in enumerate(((57, -18, 1.7), (62, -56, 2.6), (-58, -34, .4), (39, -14, 1.5), (-92, -62, -.3))): inst(bo[i % 3], x, y, .05, rz, 1.25)
    g.obj('Built'); s = hearthbearer(); 
    s = s.obj('Hearthbearer'); s.location = (4.5, -34, 0); s.rotation_euler = (.015, 0, -PI/2+.02)
    cam = (-88, -168, 70); camera(cam, (17, 62, 21), 33.5, fstop=5.6, focus=215)
    sea(cam, H, [(4.5, -34, -PI/2, 30, 4.9, .001), (62, -56, 2.6, 8, 1.4), (-92, -62, -.3, 8, 1.4)], amp=.28, r0=25, seg=900, d1=5, d2=17, heading=1.1, fov=PI, foamw=.8)
    clouds([(-230, 760, 210, 65), (240, 820, 250, 85), (620, 700, 220, 70), (-560, 700, 260, 80)]); gulls([(-40, -40, 34), (-8, -60, 30), (20, -30, 36), (36, -20, 26), (-60, 0, 38)], 5, .9)
    render(out, w, h, spp, exposure=1.02, bloom=.08, contrast=.28, sat=1.1)

elif which == 'env2':  # Sanctum of the old gods: the mythology side of the world
    look(sun=(.45, .5, .5), sun_col='#ffdca8', sun_e=5., sun_size=2.5, zenith='#4aa0b8', horizon='#f0ead0', glow='#ffe6b0', glow_a=.5, sky_e=1., light_e=1.1, fog=.0031, fog_pow=1.5, fog_max=.85)
    river = lambda y: 10*np.sin(y/34)-4
    def H(x, y):
        z = 5+5*fbm(x/45, y/45, 4, 3)+.0; side = np.abs(x-2*np.sin(y/30)); z = z+70*smooth(46, 105, side+14*fbm(x/40, y/40, 3, 7)); z = z+78*smooth(118, 142, y+9*fbm(x/30, y*0, 3, 9)); z = z+60*smooth(170, 330, y)*ridged(x/120, y/120, 4, 4); z = terrace(z, 11, .7, 8)
        z = pad(z, x, y, -34, 72, 24, 13, 1.35); z = pad(z, x, y, 33, 92, 14, 14, 1.4); d = np.abs(x-river(y)); rv = -3.2*(1-smooth(5, 11, d)); w_ = np.where(y < 117, 1-smooth(6, 14, d), (1-smooth(6.5, 10, d))*.0); z = z*(1-w_)+rv*w_; dp = np.hypot(x-river(np.array(112.)), y-110); z = lerp(z, -4, 1-smooth(12, 19, dp)); up = (y > 122)&(np.abs(x-river(np.array(112.))) < 9); return np.where(up, np.minimum(z, 74), z)
    def pf(x, y, z, nz, c, ex, r):
        k = (np.abs(noise(x/9, y/9, 77)) < .16)&(nz < .75); c[k] = c[k]*.45+np.array(col('#5a9a5a'))*.55; return c, ex
    terrain('Vale', H, -170, 170, -60, 330, 2.7, 'myth', 5, pf)
    lv = [leafy(i+30, c, d, '#6a5560') for i, (c, d) in enumerate((('#4fae7c', '#246a5c'), ('#67bd84', '#2f7a62'), ('#3f9a78', '#1f5f58'), ('#f0a0c4', '#b0588c')))]; cy = [cypress(i, c) for i, c in enumerate(('#2f7460', '#3b8064'))]
    d = lambda x, y, z: .85*(np.abs(x-river(y)) > 15); k_s[0] = 1.05; av = ((-34, 72, 27), (33, 92, 17), (-3, 20, 12), (-5, -10, 18), (14, 11, 11), (-12, -45, 26), (4, 60, 13)); forest(H, (-150, 150, -30, 300), 7500, 6.2, 5, cy+lv[:1], lv, d, zr=(1.5, 130), smax=.9, avoid=av)
    bs = [bush(1, '#58b07c', '#8ff4e4'), bush(2, '#67bd84', '#ffd0ec'), bush(3, '#4a9e78')]; plant(scatter(H, (-70, 70, -45, 125), 3000, lambda x, y, z: .5*(np.abs(x-river(y)) > 10), 3.6, 6, (.6, 30), .7, ((-34, 72, 19), (33, 92, 12))), bs, R, (.7, 1.3)); rk = [rock(i, '#8d8fa0') for i in range(4)]; plant(scatter(H, (-80, 80, -45, 130), 1800, lambda x, y, z: .5*(np.abs(x-river(y)) < 15)+.08, 5, 9, (-1.6, 40), 2.), rk, R, (.6, 1.6))
    g = Geo(5); temple(g, -34, 72, 13.4, .62, 1.05, True); colossus(g, 33, 92, 14, 1.12, -1.95, True, ('#c2bfb6', '#aeaca6', '#d2cec2'))
    fx = float(river(np.array(112.))); top = 74.6; n = 9; rr = g.r
    n = 15
    for i in range(n): # waterfall ribbons
        x0, x1 = fx-6.5+13*i/n, fx-6.5+13*(i+1)/n; k = lambda a: rr.uniform(-a, a); P = [(124, top), (121.5, top-2), (119, top-14+k(6)), (117.6, top-34+k(9)), (116.6, top-54+k(8)), (115.5, -.5)]; o = rr.uniform(-.8, .5); wc = rr.choice(('#bdf0ee', '#e6fbfa', '#a8e6e8', '#f8ffff', '#d2f5f5'))
        with g.mat(emit=.25):
            for (ya, za), (yb, zb) in zip(P, P[1:]): j = rr.uniform(-.4, .4); g.face([(x0, ya+o, za), (x1, ya+o, za), (x1, yb+o+j, zb), (x0, yb+o+j, zb)], wc, .05)
        with g.mat(emit=.25): g.face([(x0, 124+o, top), (x1, 124+o, top), (x1, 175, top+.2), (x0, 175, top+.2)], '#7fd6dc')
    with g.mat(emit=.2):
        for i in range(34): q = rr.uniform(0, 6.28); g.ico(rr.uniform(.8, 2.5), '#f4ffff', (fx+rr.uniform(-8, 8), 113.5+rr.uniform(-4, 2), rr.uniform(-.2, 2.8)), (1.2, 1, .8), .15, 1)
    for i in range(12): # processional columns along the river
        sg = -1 if i % 2 else 1; y = -22+(i//2)*15; x = float(river(np.array(float(y))))+sg*17; z = hz(H, x, y); br = (0, .55, 0, 0, .3, 0, .7, 0, 0, .45, 0, 0)[i]; column(g, x, y, z-.6, 12, 1.05, br, i % 3 == 0)
        if not br:
            with g.mat(emit=3): g.ico(.75, '#5ff0dc', (x, y, z+14), sub=1, jit=.02)
    # rune stones and the spirit stag
    for x, y, rz in ((-15, 34, .4), (15, 44, -.3), (-22, 6, .2), (20, 14, -.5)):
        z = hz(H, x, y)
        with g.at(x, y, z-.6, rz=rz, ry=.08): 
            g.box(2.2, 1.1, 6, '#7f8296', taper=.72)
            with g.mat(emit=3.2): g.box(.28, .12, 2.6, '#5ff0dc', (0, -.5, 2.)); g.box(1., .12, .26, '#5ff0dc', (0, -.48, 3.9)); g.box(.8, .12, .26, '#5ff0dc', (0, -.5, 2.6))
    x, y = 13.5, 20.; z = hz(H, x, y); c = '#d8fff6'
    with g.at(x, y, z, rz=2.5, sc=1.75), g.mat(emit=1.1):
        g.lathe([(.35, -1.1), (.62, -.6), (.58, .5), (.7, 1.), (.4, 1.35)], 7, c, rot=0) if False else g.beam((-1.2, 0, 2.2), (1., 0, 2.35), .55, c, 7, .62)
        for a in (-1, .85):
            for sg in (-1, 1): g.beam((a, .28*sg, 2.1), (a+.15, .3*sg, 1.1), .18, c, 5, .11); g.beam((a+.15, .3*sg, 1.1), (a, .3*sg, 0), .11, c, 5, .08)
        g.beam((.9, 0, 2.5), (1.7, 0, 3.8), .42, c, 6, .24); g.beam((1.55, 0, 3.85), (2.45, 0, 3.6), .27, c, 6, .13); g.beam((-1.2, 0, 2.4), (-1.6, 0, 2.7), .15, c)
        for sg in (-1, 1):
            Q = [(1.65, .12*sg, 4.), (1.4, .6*sg, 4.8), (1.6, .95*sg, 5.7), (2., .8*sg, 6.3)]
            for p, q in zip(Q, Q[1:]): g.beam(p, q, .09, '#8ff4e4', 4, .07)
            g.beam(Q[1], (2.1, .75*sg, 5.3), .07, '#8ff4e4', 4, .03); g.beam(Q[2], (1.1, 1.3*sg, 6.4), .07, '#8ff4e4', 4, .03)
    for i in range(70):
        with g.mat(emit=5): x, y = rr.uniform(-40, 40), rr.uniform(-25, 100); g.ico(rr.uniform(.09, .2), rr.choice(('#8ff4e4', '#ffe9a0')), (x, y, max(0, hz(H, x, y))+rr.uniform(1.5, 12)), sub=0)
    # explorers from the ship, for scale
    for x, y, c, ht in ((-14.5, -3, '#b5452f', '#5a3a22'), (-17, -.5, '#2f5d8a', None), (-18.5, -4.5, '#c79a3a', '#8a6238')): person(g, x, y, hz(H, x, y), c, 1.2, 1.35, ht, arm=.6)
    lantern(g, -13.9, -2.2, hz(H, -14, -2)+2.3, .8, 20); g.obj('Myth')
    cam = (-5, -52, 15.5); camera(cam, (0, 70, 27), 25, fstop=8, focus=75)
    sea(cam, H, [], amp=.12, r0=3, seg=620, shallow='#8ff0dc', mid='#2fb0ac', deep='#1c8a96', d1=1.6, d2=4.5, foamw=.35, heading=PI/2, fov=PI, far=400)
    clouds([(-90, 520, 260, 40), (110, 560, 280, 48)])
    render(out, w, h, spp, exposure=1.0, bloom=.12, contrast=.26, sat=1.1)

elif which == 'title':  # The picture behind the menu: the same landfall under a heavy sky. What came before lies in ruins, and only fire gives warm light
    import hd_kit; from remains import remains
    S0 = Vector((-.62, .77, .13)); look(sun=tuple(S0), sun_col='#ffc48c', sun_e=3.1, sun_size=4, ramp=[(0, '#b3a58e'), (.12, '#8d8e8c'), (.34, '#5b6671'), (.8, '#2f3a45')], glow='#ffb374', glow_a=.36, sky_e=1., light_e=2.1, fog=.00041, fog_pow=1.55, fog_max=.88)
    def H(x, y):
        a, _ = island(x, y, 210, 1300, 1080, 780, 21, 390, 24, 30, -.05, bays=((100, 560, 190, .55),), power=1.3, inner=.26, scale=1.12); a = terrace(a, 26, .5)
        b, _ = island(x, y, -480, 690, 230, 190, 33, 40, 20, 46, .5, inner=.6); c, _ = island(x, y, 1010, 760, 300, 210, 44, 110, 18, 40, .3, inner=.35); a = np.maximum(a, np.maximum(terrace(b, 22, .6), terrace(c, 22, .5)))
        a = pad(a, x, y, -425, 640, 34, 58); q = np.hypot((x+88)/1.35, y-20); return np.maximum(a, 3.4*(1-smooth(4, 24, q+5*noise(x/9, y/9, 5)))-3.2+1.2*noise(x/6, y/6, 8)*(q < 30)) if np.min(y) < 200 else a
    PAL['grim'] = dict(sand='#8a8069', lo=('#5a6040', '#6d6844', '#474f39'), hi='#4a4d3f', rock=('#625e59', '#4c4a49', '#777168'), snow=165, snowc='#c6cdd1')
    terrain('Main', H, -1150, 1500, 380, 2100, 8.5, 'grim', 2); terrain('Reef', H, -140, -30, -20, 70, 2.1, 'grim', 9)
    def H2(x, y): p, _ = island(x, y, -1900, 2300, 700, 500, 61, 470, 20, 40, .1); q, _ = island(x, y, 2300, 2600, 800, 500, 71, 560, 20, 40, .1); return terrace(np.maximum(p, q), 30, .5)
    terrain('Far', H2, -2800, 3300, 1600, 3300, 26, 'grim', 3)
    pines = [pine(i, c) for i, c in enumerate(('#2f4539', '#39503f', '#293d35'))]; leaves = [leafy(i+9, c, d, '#4d4037') for i, (c, d) in enumerate((('#6f6a3a', '#3d4229'), ('#7d5b32', '#47331f'), ('#595f3b', '#333c29'), ('#8a4f2d', '#4b2c1c')))]
    old = remains(); dead = [old[k] for k in ('DeadTree', 'DeadTree2', 'DeadPine')]; k_s[0] = 1.35; forest(H, (-1050, 1300, 430, 1750), 200000, 9.6, 3, pines+dead[2:], leaves+dead[:2], zr=(5, 170), smax=.95, avoid=((-425, 640, 46),))
    rk = [rock(i, '#5f5b57') for i in range(4)]; plant(scatter(H, (-1000, 1300, 420, 1300), 9000, lambda x, y, z: .25, 16, 9, (-1, 90), .8), rk, R, (1.5, 5))
    g = Geo(3); st = ('#7f7b74', '#6f6c67', '#8d8880'); colossus(g, -425, 630, 58, 2.3, -1.05, True, st, False); arch(g, 485, 560, -4, 1.9, .5, '#5f5a55', '#50583c'); arch(g, -185, 585, -6, .9, -.3, '#5f5a55', '#50583c'); g.obj('Myth')
    for x, y, z, rz, k, s in ((-88, 19, .9, 5.15, 'OldWreck', 2.5), (-300, 610, None, .5, 'OldTemple', 4.6), (-520, 610, None, -.4, 'OldWall', 4.2)): inst(old[k], x, y, hz(H, x, y)-.4 if z is None else z, rz, s)
    for x, y, s in ((-104, 26, 2.4), (-78, 30, 3.1), (-73, 12, 1.7), (-101, 8, 1.5)): inst(rk[int(x) % 4], x, y, .2, x, s)
    g = Geo(5); g.beam((-116, 40, -3), (-112.5, 41, 17), .42, '#4b4037', 7, .26); g.beam((-119.5, 38.6, 11.6), (-107, 43.2, 14.4), .24, '#51463c', 6, .16); g.obj('Mast'); g = Geo(8, .1) # what still stands of a second ship, with a rag of its sail
    [g.face([(-118.4+1.6*i, 39.1+.55*i, 11.6+.36*i), (-116.8+1.6*i, 39.65+.55*i, 11.96+.36*i), (-116.9+1.6*i, 40.4+.5*i, 11.7+.36*i-d1), (-118.3+1.6*i, 40+.5*i, 11.4+.36*i-d0)], '#7b7264') for i, (d0, d1) in enumerate(((2.2, 4.8), (4.8, 6.3), (6.3, 3.2), (3.2, 5.4), (5.4, 1.4)))]; g.obj('Rag')
    hd_kit.AGE = 1.; sh = hearthbearer().obj('Hearthbearer'); hd_kit.AGE = 0.; me = sh.data; c = np.empty(len(me.loops)*4, 'f'); ca = me.color_attributes['Col'].data; ca.foreach_get('color', c); c = c.reshape(-1, 4); e = np.empty(len(me.polygons), 'f'); me.attributes['emit'].data.foreach_get('value', e)
    dull = np.repeat(e <= 0, [p.loop_total for p in me.polygons]); v = (c[:, :3]*np.array((.2126, .7152, .0722))).sum(1, keepdims=True); c[:, :3] = np.where(dull[:, None], (v+(c[:, :3]-v)*.66)*.62, c[:, :3]); ca.foreach_set('color', c.ravel()); sh.rotation_euler = (math.radians(4), math.radians(-2.5), 1.30)
    def glow(p, watt, size, c='#ff9a45'): d = bpy.data.lights.new('Fire', 'POINT'); d.energy = watt; d.color = col(c); d.shadow_soft_size = size; o = bpy.data.objects.new('Fire', d); o.location = p; bpy.context.scene.collection.objects.link(o)
    M = sh.matrix_basis; [glow(M @ Vector(p), w_, .5) for p, w_ in (((-10.8, 0, 11.6), 3300), ((-17.5, 3.3, 11.5), 900), ((-17.5, -3.3, 11.5), 900), ((-1, 0, 6.5), 1500))]; q = Matrix.Translation((-425, 630, 58)) @ Matrix.Rotation(-1.05, 4, 'Z') @ Matrix.Scale(2.3, 4) @ Vector((2.8, -5.4, 65)); glow(q, 900000, 7); glow((-300, 604, hz(H, -300, 604)+9), 60000, 3)
    cam = (-42, -80, 25); camera(cam, (-39, 60, 26.5), 26, fstop=11, focus=88)
    sea(cam, H, [(0, 0, 1.30, 30, 4.9, .4)], shallow='#7f9a90', mid='#3a606a', deep='#24434f', amp=.62, d1=7, d2=30, seg=900, patch=0, caps=.045, foamw=.55, heading=PI/2, fov=PI*.95, swell=1.7)
    # a lid of heavy cloud, seen from below
    rng = np.random.default_rng(6); n = 190; X, Y = np.meshgrid(np.linspace(-5200, 5200, n), 600*15**np.linspace(0, 1, n)); X = X+(rng.random(X.shape)-.5)*42; Y = Y*(1+(rng.random(Y.shape)-.5)*.012); Z = 660+230*fbm(X/2300, Y/1700, 3, 12)-85*(1-np.abs(noise(X/1000, Y/800, 4)))**2+16*noise(X/170, Y/170, 5); ids = np.arange(n*n).reshape(n, n); A, B, C, D = ids[:-1, :-1].ravel(), ids[:-1, 1:].ravel(), ids[1:, 1:].ravel(), ids[1:, :-1].ravel()
    V = np.stack([X, Y, Z], -1).reshape(-1, 3); T = np.concatenate([np.c_[A, C, B], np.c_[A, D, C]]); P = V[T]; nn = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); nn /= np.linalg.norm(nn, axis=1)[:, None]; lit = np.clip(.42-.85*(nn[:, 0]*S0.x+nn[:, 1]*S0.y)*np.sign(-nn[:, 2])*-1+.35*smooth(500, 900, P[:, :, 2].mean(1)), 0, 1)[:, None]
    cl = np.array(col('#39424b'))*(1-lit)+np.array(col('#8b8a86'))*lit; ex = np.zeros((len(T), 3), 'f'); ex[:, 0] = .82; lid = tri_mesh('Lid', V, T, cl*.55, paint(), ex); lid.visible_shadow = False; lid.visible_diffuse = False
    q = random.Random(11); clouds([(x+q.uniform(-60, 60), y, z+q.uniform(-14, 14), s*q.uniform(.8, 1.15)) for x, y, z, s in [(-1050+130*i, 1750+25*i, 345-9*abs(i-3), 62+9*(i % 3)) for i in range(8)]+[(-60+105*i, 1010+18*(i % 2), 318-16*i, 40+7*(i % 2)) for i in range(4)]+[(860+140*i, 1560, 330+12*i, 74) for i in range(7)]+[(-1700+210*i, 2500, 520+20*(i % 2), 120) for i in range(6)]], tint='#97928a', shade='#3f474f', emit=.42)
    for o in bpy.context.scene.objects: o.visible_shadow = o.visible_shadow and not o.name.startswith('Cloud')
    cr = Geo(2)
    for i in range(16):
        x, y, z = R.uniform(-125, -60), R.uniform(30, 120), R.uniform(17, 40); u = R.uniform(-.5, .9)
        with cr.at(x, y, z, rz=R.uniform(0, 6.28), sc=1.15): cr.ico(.3, '#17191c', (0, 0, 0), (2.2, .7, .6), .05, 1); [cr.face([(.4, .1*s, .05), (-.35, .1*s, .05), (-.45, 1.3*s, u), (.2, 1.3*s, u)], '#1b1e22') for s in (-1, 1)]; [cr.face([(.2, 1.3*s, u), (-.45, 1.3*s, u), (-.8, 2.3*s, u*.5)], '#1b1e22') for s in (-1, 1)]
    cr.obj('Crows'); m = paint(); N = NT(m.node_tree); f = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); N.put(f.inputs['Base Color'], N.mix(N.math('MULTIPLY', N.attr('emit'), 1.6, True), f.inputs['Base Color'].links[0].from_socket, '#160a04')) # what burns doesn't reflect
    render(out, w, h, spp, exposure=1.2, bloom=.11, contrast=.24, sat=.95, vignette=.3)
