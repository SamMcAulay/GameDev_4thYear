# Exports MrDirty.blend for Unity's Humanoid rig.
#
#   blender -b MrDirty.blend --python Blender/export_for_unity.py -- model  Assets/Characters/MrDirty/MrDirty_Rigged.fbx [forearm twist degrees]
#   blender -b MrDirty.blend --python Blender/export_for_unity.py -- anims  Assets/Characters/MrDirty/MrDirty_Animations.fbx
#
# "model" writes the mesh + rig in a T-pose (palms down) and no animation: Unity builds the
# Humanoid avatar from this default pose, so it has to be the T-pose Unity expects. (Exporting
# with baked animation leaves the last animated frame as the default pose instead.)
# "anims" writes the Wave and Clean actions; in Unity that file copies the model's avatar.
# The .blend itself is not modified (the rest pose stays the A-pose the mesh is bound in).
import sys
import bpy
from math import radians
from mathutils import Matrix, Vector

mode, out = sys.argv[sys.argv.index("--") + 1:][:2]
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')


FOREARM_TWIST = float(sys.argv[sys.argv.index("--") + 3]) if len(sys.argv) > sys.argv.index("--") + 3 else 90.0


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
        axis = Vector((sx, 0, 0))
        # 1. straighten the arm chain out horizontally
        for name in ("UpperArm", "LowerArm", "Hand"):
            pb = arm.pose.bones[f"{name}.{side}"]
            q = (pb.tail - pb.head).normalized().rotation_difference(axis)
            rotate_about(pb, q.to_matrix().to_4x4())
        # 2. the MakeHuman hands are turned palm-forward relative to their arms; twist the forearm
        #    (half) and wrist (the rest) so the T-pose palms face down, as Unity's Humanoid assumes.
        half = Matrix.Rotation(radians(FOREARM_TWIST) / 2, 4, axis)
        rotate_about(arm.pose.bones["LowerArm." + side], half)
        rotate_about(arm.pose.bones["Hand." + side], half)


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
