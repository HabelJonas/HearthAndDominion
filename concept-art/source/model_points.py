"""Writes ModelPoints.cs: where smoke rises from each building. Run: blender -b --factory-startup -P model_points.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import hd_ships, hd_world
for m in (hd_ships, hd_world): m.person = m.smoke = lambda *a, **k: None
import civ_buildings as cb, fortress, numpy as np
cb.reset(); cb.look(sun=(-.5, -.6, .7), sky_e=1., light_e=1., fog=1e-7); rows = []
for k, f in {**{'German'+k: f for k, f in cb.GERMAN.items()}, **{'Greek'+k: f for k, f in cb.GREEK.items()}, **cb.LANDMARKS, **{'German'+k: f for k, f in fortress.GERMAN_WALLS.items()}, **{'Greek'+k: f for k, f in fortress.GREEK_WALLS.items()}}.items():
    cb.SMOKE.clear(); o = cb.build(f, k); V = np.array([v.co for v in o.data.vertices]); low = V[(V[:, 2] > .8) & (V[:, 2] < 6)]; q = lambda a: '%.1f..%.1f' % (a.min(), a.max())
    print('SIZE %-18s x %-12s front %-12s h %.1f smoke %d' % (k, q(-low[:, 0]), q(-low[:, 1]), V[:, 2].max(), len(cb.SMOKE)))
    p = ', '.join('new(%sf, %sf, %sf)' % tuple(('%.1f' % v) for v in (-x, z, -y)) for x, y, z in cb.SMOKE); rows.append('            ["%s"] = (%.1ff, new Vector3[] { %s }),' % (k, V[:, 2].max(), p))
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Scripts', 'Runtime', 'Entities', 'ModelPoints.cs')
open(out, 'w').write('using System.Collections.Generic;\nusing UnityEngine;\n\nnamespace HearthAndDominion\n{\n    /// <summary>Height of every building and where its smoke rises. Written by concept-art/source/model_points.py.</summary>\n    public static class ModelPoints\n    {\n        public static readonly Dictionary<string, (float Height, Vector3[] Smoke)> All = new()\n        {\n' + '\n'.join(rows) + '\n        };\n    }\n}\n')
