"""Writes ModelPoints.cs: where smoke rises from each building, and where flames sit when it burns. Run: blender -b --factory-startup -P model_points.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import hd_ships, hd_world
for m in (hd_ships, hd_world): m.person = m.smoke = lambda *a, **k: None
import civ_buildings as cb, civ_goods, fortress, ramparts, numpy as np
from mathutils import Vector; from mathutils.bvhtree import BVHTree; MANY = 14; PI = np.pi
def flames(o, V, k, top=.9):
    """Places on the roof, well apart, but none on a pier. It begins high up in the middle, where one sees it from all sides, and the others follow outwards."""
    pier = -9 if "Hearth" in k else -3.5 if "FisherHut" in k else -99; V = V[V[:, 1] > pier]
    T = BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons]); H = V[:, 2].max(); body = V[V[:, 2] > min(1., H*.2)]; lo, hi = body.min(0), body.max(0); P = []; floor = min(1.1, H*.22); step = max(.45, (hi[0]-lo[0])/26)
    down = lambda x, y: (T.ray_cast(Vector((x, y, H+5)), Vector((0, 0, -1)))[0] or Vector((x, y, -9))).z; wide = 1.05*np.clip(max(hi[0]-lo[0], hi[1]-lo[1])/12, .75, 1.9)
    for x in np.arange(lo[0]+step/2, hi[0], step):
        for y in np.arange(lo[1]+step/2, hi[1], step):
            z = down(x, y)
            if not (floor < z < H*top and y > pier): continue
            around = np.array([down(x+wide*np.cos(a), y+wide*np.sin(a)) for a in np.arange(0, 6.28, PI/4)]); held = int((around > z-2.2*wide).sum()) # the roof carries it on all sides
            low = around[around > z-2.2*wide]; P.append((x, y, z-.45*np.clip(z-(low.min() if len(low) else z), 0, 1.5*wide), 8-held)) # on a slope it sits a little deeper
    if not P: return flames(o, V, k, 1.1) # a single post
    for least in range(9): # the best places, and worse ones only where a building has few
        if sum(p[3] <= least for p in P) >= MANY*3: break
    P = [p for p in P if p[3] <= least]; P = np.array(P); q = P[:, :3]*(1, 1, .7); best = np.where(P[:, 3] <= P[:, 3].min())[0]; first = best[np.argmax(P[best, 2]-.3*np.linalg.norm(P[best, :2]-(lo+hi)[:2]/2, axis=1))]; got = [first]; near = np.linalg.norm(q-q[first], axis=1)
    while len(got) < min(MANY, len(P)): i = int(np.argmax(near*(1-.09*P[:, 3]))); got.append(i); near = np.minimum(near, np.linalg.norm(q-q[i], axis=1))
    got.sort(key=lambda i: np.linalg.norm(q[i]-q[first])); return [tuple(P[i, :3]) for i in got]
cb.reset(); cb.look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7); rows = []
for k, f in {**{'German'+k: f for k, f in cb.GERMAN.items()}, **{'Greek'+k: f for k, f in cb.GREEK.items()}, **{'German'+k: f for k, f in civ_goods.GERMAN_GOODS.items()}, **{'Greek'+k: f for k, f in civ_goods.GREEK_GOODS.items()}, **cb.LANDMARKS, **{'German'+k: f for k, f in {**fortress.GERMAN_WALLS, **ramparts.GERMAN_PIECES}.items()}, **{'Greek'+k: f for k, f in {**fortress.GREEK_WALLS, **ramparts.GREEK_PIECES}.items()}}.items():
    cb.SMOKE.clear(); o = cb.build(f, k); V = np.array([v.co for v in o.data.vertices]); low = V[(V[:, 2] > .8) & (V[:, 2] < 6)]; q = lambda a: '%.1f..%.1f' % (a.min(), a.max())
    print('SIZE %-18s x %-12s front %-12s h %.1f smoke %d' % (k, q(-low[:, 0]), q(-low[:, 1]), V[:, 2].max(), len(cb.SMOKE)))
    text = lambda L: ', '.join('new(%sf, %sf, %sf)' % tuple(('%.1f' % v) for v in (-x, z, -y)) for x, y, z in L); rows.append('            ["%s"] = (%.1ff, new Vector3[] { %s }, new Vector3[] { %s }),' % (k, V[:, 2].max(), text(cb.SMOKE), text(flames(o, V, k))))
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Scripts', 'Runtime', 'Entities', 'ModelPoints.cs')
open(out, 'w').write('using System.Collections.Generic;\nusing UnityEngine;\n\nnamespace HearthAndDominion\n{\n    /// <summary>Height of every building, where its smoke rises, and where flames sit when it burns. Written by concept-art/source/model_points.py.</summary>\n    public static class ModelPoints\n    {\n        public static readonly Dictionary<string, (float Height, Vector3[] Smoke, Vector3[] Fire)> All = new()\n        {\n' + '\n'.join(rows) + '\n        };\n    }\n}\n')
