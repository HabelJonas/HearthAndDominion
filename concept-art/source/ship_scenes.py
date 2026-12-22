# blender -b -P ship_scenes.py -- <1|2> <out.png> [w h spp]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hd_kit import *; from hd_ships import *
a = sys.argv[sys.argv.index('--')+1:]; which, out = a[0], os.path.abspath(a[1]); w, h, spp = (int(x) for x in (a[2:5] or (2560, 1440, 384))); reset()
def islet(x, y, s, seed, c=('#7fae4a', '#8f8576', '#e8d3a0')):
    g = Geo(seed); r = g.r
    for i in range(7): a = r.uniform(0, 6.28); d = r.uniform(0, .8); q = r.uniform(.35, .8)*(1.2-d*.6); g.ico(q, c[1], (math.cos(a)*d*1.5, math.sin(a)*d, -.05), (1.1, 1, 1.25), .25, 1); g.ico(q*.8, c[0], (math.cos(a)*d*1.5, math.sin(a)*d, q*.75), (1.15, 1.05, .7), .15, 1)
    o = g.obj('Islet'); o.location = (x, y, 0); o.scale = (s,)*3
if which == '1':
    look(sun=(.62, -.62, .55), sun_col='#ffe3b5', sun_e=4.6, zenith='#2f86d0', horizon='#c9ebf0', glow='#ffd9a0', glow_a=.25, sky_e=1., light_e=.95, fog=.0011)
    g = hearthbearer(); o = g.obj('Hearthbearer'); o.rotation_euler = (math.radians(-2.5), math.radians(-1.5), 0)
    cam = (38, -43, 12.5); camera(cam, (1.6, 0, 11.6), 32, fstop=2.4, focus=54)
    sea(cam, ships=[(0, 0, 0, 30, 4.9)], amp=.42, mid='#1596ac', deep='#0f6f9c', patch=.03, caps=.35)
    islet(-620, 330, 62, 3); islet(-470, 640, 58, 8); islet(-900, 200, 95, 12); islet(-180, 900, 80, 21)
    clouds([(-900, 520, 210, 75), (-560, 800, 250, 85), (-1100, 150, 260, 95), (-300, 1050, 230, 80), (-760, 360, 330, 50)])
    render(out, w, h, spp, exposure=1., bloom=.07, contrast=.28, sat=1.1)
else:
    look(sun=(-.88, .55, .15), sun_col='#ff9a52', sun_e=5., sun_size=3, ramp=[(0, '#ffc98a'), (.15, '#f0a07c'), (.36, '#7f86a8'), (.8, '#2b5a8c')], glow='#ffab5a', glow_a=.45, sky_e=.9, light_e=1.35, fog=.00062)
    g = dominion(); o = g.obj('Dominion'); o.rotation_euler = (math.radians(3), math.radians(-3), 0); o.location.z = .3
    cam = (45, -44, 9.5); camera(cam, (2.0, 0, 10.8), 30.5, fstop=2.4, focus=60)
    sea(cam, ships=[(0, 0, 0, 44, 4.2, 1.2)], amp=.72, mid='#1a7f92', deep='#145a78', shallow='#3fa0a8', patch=.03, caps=.6, swell=2.2)
    islet(-700, 420, 105, 5, ('#4d5a52', '#4a4452', '#8a7a6a')); islet(-260, 800, 85, 9, ('#4d5a52', '#4a4452', '#8a7a6a'))
    clouds([(-820, 420, 190, 90), (-420, 820, 240, 110), (-1000, 90, 260, 100), (-600, 700, 330, 90), (-200, 900, 180, 80), (-900, 620, 150, 60)], tint='#f0a58a', shade='#5a4a72', emit=.12)
    l = bpy.data.lights.new('Rim', 'AREA'); l.energy = 60000; l.size = 30; l.color = col('#ffd2a0'); lo = bpy.data.objects.new('Rim', l); lo.location = (30, -75, 40); lo.rotation_euler = (Vector((30, -75, 32))).to_track_quat('Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(lo)
    render(out, w, h, spp, exposure=1.05, bloom=.13, contrast=.3, sat=1.1)
