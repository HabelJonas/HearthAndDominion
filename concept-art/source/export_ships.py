# blender -b --factory-startup -P export_ships.py -- <1|2>   (1 = Hearthbearer, 2 = Dominion)
# Writes FBX files for Unity: bow along +Z, 1 unit = 1 m, colours as sRGB vertex colours, one material slot per surface type.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from hd_kit import *; import hd_ships
hd_ships.smoke = lambda *a, **k: None  # smoke is a particle effect in game, not part of the mesh
i = int(sys.argv[sys.argv.index('--')+1])-1; name, fn = (('Hearthbearer', hd_ships.hearthbearer), ('Dominion', hd_ships.dominion))[i]
reset(); look(); o = fn().obj(name); me = o.data; me.transform(Matrix.Rotation(-PI/2, 4, 'Z'))
g = lambda k: np.array([d.value for d in me.attributes[k].data]); e, m, t = g('emit'), g('metal'), g('trans')
idx = np.where(e > 0, 2, np.where(m > 0, 1, np.where(t > .3, 3, 0))).astype('i'); me.materials.clear()
for k in ('HD_Paint', 'HD_Metal', 'HD_Glow', 'HD_Sail'): me.materials.append(bpy.data.materials.new(k))
me.polygons.foreach_set('material_index', idx)
for k in ('emit', 'metal', 'trans'): me.attributes.remove(me.attributes[k])
me.color_attributes.active_color = me.color_attributes['Col']; me.color_attributes.render_color_index = 0
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Art', 'Models', 'Ships', name+'.fbx')
for x in bpy.data.objects: x.select_set(x is o)
bpy.context.view_layer.objects.active = o
bpy.ops.export_scene.fbx(filepath=os.path.abspath(out), use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', colors_type='SRGB', mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
print('EXPORTED', name, 'tris', sum(len(p.vertices)-2 for p in me.polygons), 'faces per slot', np.bincount(idx, minlength=4).tolist(), 'size', [round(v, 1) for v in o.dimensions])
