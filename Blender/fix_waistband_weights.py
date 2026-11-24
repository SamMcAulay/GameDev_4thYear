# One-off rig fix applied to MrDirty.blend:
#   blender -b MrDirty.blend --python Blender/fix_waistband_weights.py
#
# MakeHuman's casual suit is one mesh: the jeans carry on up underneath the shirt. That hidden
# waistband was skinned to the thighs while the shirt hem above it follows the pelvis/spine, so
# the jeans poked through the shirt whenever a leg swung. Fix (the same idea as MakeHuman's
# "delete groups"): jeans faces entirely hidden under the shirt are deleted, and the jeans
# vertices left along the hem copy the skin weights of the nearest shirt vertex, so both layers
# deform identically there.
import math
import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree

SECTORS = 48       # angular sectors around the body used to find the shirt hem height

me = next(o for o in bpy.data.objects if o.type == 'MESH')
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
mesh = me.data
suit = next(i for i, m in enumerate(mesh.materials) if 'suit' in m.name)

# Classify suit vertices as shirt (white, plus its orange print) or jeans (denim, dark belt loops)
# from the diffuse texture at their UV and their thigh skinning.
image = next(img for img in bpy.data.images if 'casualsuit06_diffuse' in img.name)
w, h = image.size
pixels = np.array(image.pixels[:]).reshape(h, w, image.channels)
uv = mesh.uv_layers.active.data
colour = {}
for poly in mesh.polygons:
    if poly.material_index != suit:
        continue
    for li in poly.loop_indices:
        u, v = uv[li].uv
        r, g, b = pixels[min(h - 1, int(v % 1 * h)), min(w - 1, int(u % 1 * w))][:3]
        colour.setdefault(mesh.loops[li].vertex_index, []).append((r, g, b))
legs = {me.vertex_groups[n].index for n in ("UpperLeg.L", "UpperLeg.R")}
jeans, shirt = [], []
for vi, cols in colour.items():
    r, g, b = np.mean(cols, axis=0)
    thigh = sum(gr.weight for gr in mesh.vertices[vi].groups if gr.group in legs)
    # trousers: denim/belt colours, or anything skinned to the thighs (e.g. the grey inner waistband)
    is_shirt = max(r, g, b) > 0.6 and b <= r + 0.08 and thigh < 0.2
    (shirt if is_shirt else jeans).append(vi)

world = [me.matrix_world @ mesh.vertices[i].co for i in range(len(mesh.vertices))]
hips = arm.matrix_world @ arm.data.bones["Hips"].head_local
centre = Vector((hips.x, hips.y))


def sector(p):
    return int((math.atan2(p.y - centre.y, p.x - centre.x) + math.pi) / (2 * math.pi) * SECTORS) % SECTORS


# Shirt hem height around the body (lowest torso shirt vertex per sector).
hem = [9.0] * SECTORS
for vi in shirt:
    p = world[vi]
    if 0.7 < p.z < 1.3 and (Vector((p.x, p.y)) - centre).length < 0.3:  # torso, not sleeves
        s = sector(p)
        hem[s] = min(hem[s], p.z)

tree = KDTree(len(shirt))
for n, vi in enumerate(shirt):
    tree.insert(world[vi], n)
tree.balance()

hidden = set()
for vi in jeans:
    p = world[vi]
    if p.z <= hem[sector(p)] + 0.005:
        continue  # visible below the hem: leave it alone
    _, n, _ = tree.find(p)
    source = mesh.vertices[shirt[n]]
    for g in list(mesh.vertices[vi].groups):
        me.vertex_groups[g.group].remove([vi])
    for g in source.groups:
        me.vertex_groups[g.group].add([vi], g.weight, 'REPLACE')
    hidden.add(vi)

bm = bmesh.new()
bm.from_mesh(mesh)
doomed = [f for f in bm.faces if f.material_index == suit and all(v.index in hidden for v in f.verts)]
bmesh.ops.delete(bm, geom=doomed, context='FACES_ONLY')
loose = [v for v in bm.verts if not v.link_faces]
bmesh.ops.delete(bm, geom=loose, context='VERTS')
bm.to_mesh(mesh)
bm.free()

print(f"suit: {len(jeans)} jeans / {len(shirt)} shirt vertices; hem z {min(hem):.3f}-{max(z for z in hem if z < 9):.3f}; "
      f"{len(hidden)} hidden jeans vertices; deleted {len(doomed)} hidden faces")
bpy.ops.wm.save_mainfile()
