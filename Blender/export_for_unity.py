# Exports MrDirty.blend for Unity's Humanoid rig.
#
#   blender -b MrDirty.blend --python Blender/export_for_unity.py -- model  Assets/Characters/MrDirty/MrDirty_Rigged.fbx
#   blender -b MrDirty.blend --python Blender/export_for_unity.py -- anims  Assets/Characters/MrDirty/MrDirty_Animations.fbx
#
# "model" writes the mesh + rig in a T-pose with palms down and no animation: Unity builds the
# Humanoid avatar from this default pose, so it has to be the T-pose Unity expects. (Exporting
# with baked animation leaves the last animated frame as the default pose instead.)
# "anims" writes the Wave and Clean actions; in Unity that file copies the model's avatar.
# The .blend itself is not modified (the rest pose stays the A-pose the mesh is bound in).
import sys
import bpy
import numpy as np
from math import atan2
from mathutils import Matrix, Vector

mode, out = sys.argv[sys.argv.index("--") + 1:][:2]
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
mesh = next(o for o in bpy.data.objects if o.type == 'MESH')


def palm_normal(side):
    """Rest-pose palm normal (armature space): the thinnest axis of the hand's vertices,
    signed towards the palm, i.e. the side the fingertips curl towards."""
    group = mesh.vertex_groups["Hand." + side].index
    to_arm = arm.matrix_world.inverted() @ mesh.matrix_world
    pts = np.array([tuple(to_arm @ v.co) for v in mesh.data.vertices
                    if any(g.group == group and g.weight > 0.6 for g in v.groups)])
    centre = pts.mean(0)
    normal = np.linalg.svd(pts - centre)[2][2]
    along = np.array(arm.data.bones["Hand." + side].vector.normalized())
    offsets = pts - centre
    tips = offsets[offsets @ along > np.percentile(offsets @ along, 85)]
    if (tips @ normal).mean() < 0:
        normal = -normal
    return Vector(normal)


def rotate_about(pb, axis_angle_matrix):
    head = pb.matrix.to_translation()
    pb.matrix = Matrix.Translation(head) @ axis_angle_matrix @ Matrix.Translation(-head) @ pb.matrix
    bpy.context.view_layer.update()


def t_pose():
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)
        pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    for side, sx in (("L", 1), ("R", -1)):  # armature +X is the character's left
        palm_rest = palm_normal(side)
        axis = Vector((sx, 0, 0))
        # 1. straighten the arm chain out horizontally
        for name in ("UpperArm", "LowerArm", "Hand"):
            pb = arm.pose.bones[f"{name}.{side}"]
            q = (pb.tail - pb.head).normalized().rotation_difference(axis)
            rotate_about(pb, q.to_matrix().to_4x4())
        # 2. roll the whole arm about its length so the palm faces down
        hand = arm.pose.bones["Hand." + side]
        rest_to_pose = hand.matrix.to_3x3() @ hand.bone.matrix_local.to_3x3().inverted()
        palm = rest_to_pose @ palm_rest
        palm = (palm - axis * palm.dot(axis)).normalized()
        down = Vector((0, 0, -1))
        angle = atan2(axis.dot(palm.cross(down)), palm.dot(down))
        rotate_about(arm.pose.bones["UpperArm." + side], Matrix.Rotation(angle, 4, axis))
        palm = hand.matrix.to_3x3() @ hand.bone.matrix_local.to_3x3().inverted() @ palm_rest
        print(f"Hand.{side}: rolled {angle * 57.2958:.1f} deg, palm now {tuple(round(c, 2) for c in palm)}")
        assert palm.dot(down) > 0.95, "palm should face down"


common = dict(use_selection=False, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
              axis_forward='-Z', axis_up='Y', add_leaf_bones=False, path_mode='AUTO',
              mesh_smooth_type='FACE', use_armature_deform_only=True)
if mode == "model":
    t_pose()
    bpy.ops.export_scene.fbx(filepath=out, bake_anim=False, **common)
elif mode == "anims":
    bpy.ops.export_scene.fbx(filepath=out, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, **common)
else:
    raise SystemExit("mode must be 'model' or 'anims'")
print("EXPORTED", mode, out)
