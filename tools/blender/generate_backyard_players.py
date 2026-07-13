"""Generate the original low-poly backyard player source and Unity FBX assets.

Run with:
  /Applications/Blender.app/Contents/MacOS/Blender --background --python tools/blender/generate_backyard_players.py
"""

from pathlib import Path
import bpy
import math
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
MODEL_DIR = ROOT / "Assets" / "WiffleBallGame" / "Resources" / "Models"
SOURCE_DIR = ROOT / "art" / "blender"
MODEL_DIR.mkdir(parents=True, exist_ok=True)
SOURCE_DIR.mkdir(parents=True, exist_ok=True)


def material(name, color, roughness=0.62, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


PALETTE = {
    "pitcher_jersey": material("Pitcher Jersey", (0.63, 0.055, 0.035), 0.68),
    "pitcher_accent": material("Pitcher Accent", (0.95, 0.19, 0.055), 0.58),
    "batter_jersey": material("Batter Jersey", (0.035, 0.16, 0.47), 0.64),
    "batter_accent": material("Batter Accent", (0.05, 0.38, 0.78), 0.54),
    "pants": material("Canvas Pants", (0.76, 0.75, 0.63), 0.84),
    "skin": material("Skin", (0.62, 0.34, 0.18), 0.72),
    "skin_light": material("Skin Highlight", (0.78, 0.47, 0.27), 0.7),
    "shoe": material("Rubber Shoes", (0.055, 0.065, 0.06), 0.42),
    "glove": material("Leather Glove", (0.22, 0.085, 0.025), 0.82),
    "eye": material("Eyes", (0.025, 0.02, 0.015), 0.35),
    "cream": material("Lettering", (0.94, 0.78, 0.38), 0.7),
    "mouth": material("Mouth", (0.22, 0.055, 0.035), 0.74),
    "gloves": material("Batting Gloves", (0.82, 0.79, 0.66), 0.64),
}


def finish(obj, name, mat, parent):
    obj.name = name
    obj.data.name = f"{name}_Mesh"
    obj.data.materials.append(mat)
    obj.parent = parent
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def sphere(name, location, dimensions, mat, parent, segments=24, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=location)
    obj = bpy.context.object
    obj.scale = tuple(value * 0.5 for value in dimensions)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, mat, parent)


def beveled_cube(name, location, dimensions, mat, parent, bevel=0.07, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    modifier = obj.modifiers.new("Soft backyard edges", "BEVEL")
    modifier.width = bevel
    modifier.segments = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    return finish(obj, name, mat, parent)


def tapered_part(name, location, mat, parent, top=0.38, bottom=0.5):
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=bottom, radius2=top, depth=1, location=location)
    obj = bpy.context.object
    modifier = obj.modifiers.new("Rounded joint", "BEVEL")
    modifier.width = 0.13
    modifier.segments = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    return finish(obj, name, mat, parent)


def tapered_between(name, start, end, radius, mat, parent, top_ratio=0.78):
    start = Vector(start)
    end = Vector(end)
    delta = end - start
    bpy.ops.mesh.primitive_cone_add(
        vertices=16,
        radius1=radius,
        radius2=radius * top_ratio,
        depth=delta.length,
        location=(start + end) * 0.5,
    )
    obj = bpy.context.object
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = delta.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    modifier = obj.modifiers.new("Rounded joint", "BEVEL")
    modifier.width = min(radius * 0.42, 0.045)
    modifier.segments = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    return finish(obj, name, mat, parent)


def cap(root, prefix, jersey, accent, facing):
    sphere(f"{prefix} Cap Crown", (0, facing * 0.01, 1.99), (0.56, 0.54, 0.27), jersey, root)
    beveled_cube(
        f"{prefix} Cap Brim",
        (0, facing * 0.25, 1.98),
        (0.5, 0.31, 0.055),
        accent,
        root,
        bevel=0.025,
    )


def face(root, prefix, facing):
    sphere(f"{prefix} Head", (0, 0, 1.83), (0.46, 0.44, 0.54), PALETTE["skin_light"], root)
    sphere(f"{prefix} Nose", (0, facing * 0.235, 1.82), (0.12, 0.1, 0.13), PALETTE["skin_light"], root, 12, 6)
    for side in (-1, 1):
        sphere(f"{prefix} Ear {'L' if side < 0 else 'R'}", (side * 0.225, 0, 1.83), (0.09, 0.075, 0.15), PALETTE["skin"], root, 12, 6)
        sphere(
            f"{prefix} Eye {'L' if side < 0 else 'R'}",
            (side * 0.09, facing * 0.213, 1.89),
            (0.045, 0.028, 0.06),
            PALETTE["eye"],
            root,
            10,
            5,
        )
        beveled_cube(
            f"{prefix} Brow {'L' if side < 0 else 'R'}",
            (side * 0.09, facing * 0.228, 1.945),
            (0.1, 0.025, 0.025),
            PALETTE["eye"],
            root,
            bevel=0.01,
            rotation=(0, 0, side * -0.08),
        )
    beveled_cube(
        f"{prefix} Mouth",
        (0, facing * 0.233, 1.735),
        (0.13, 0.025, 0.025),
        PALETTE["mouth"],
        root,
        bevel=0.01,
    )


def build_player(role):
    pitcher = role == "Pitcher"
    prefix = role
    jersey = PALETTE["pitcher_jersey" if pitcher else "batter_jersey"]
    accent = PALETTE["pitcher_accent" if pitcher else "batter_accent"]
    facing = -1 if pitcher else 1
    pieces = []

    def add(obj, bone):
        obj.parent = None
        pieces.append((obj, bone))
        return obj

    # Rest skeleton points in Blender Z-up coordinates.
    points = {
        "hips": (0, 0, 0.94),
        "spine": (0, 0, 1.08),
        "neck": (0, 0, 1.65),
        "head": (0, 0, 1.75),
        "head_top": (0, 0, 2.12),
        "lead_shoulder": (-0.22, 0, 1.53),
        "lead_elbow": (-0.48, 0, 1.28),
        "lead_wrist": (-0.55, facing * 0.04, 1.02),
        "lead_hand": (-0.55, facing * 0.05, 0.92),
        "rear_shoulder": (0.22, 0, 1.53),
        "rear_elbow": (0.48, 0, 1.28),
        "rear_wrist": (0.55, facing * 0.04, 1.02),
        "rear_hand": (0.55, facing * 0.05, 0.92),
        "lead_hip": (-0.17, 0, 0.91),
        "lead_knee": (-0.2, 0, 0.5),
        "lead_ankle": (-0.2, 0, 0.14),
        "lead_toe": (-0.2, facing * 0.26, 0.08),
        "rear_hip": (0.17, 0, 0.91),
        "rear_knee": (0.2, 0, 0.5),
        "rear_ankle": (0.2, 0, 0.14),
        "rear_toe": (0.2, facing * 0.26, 0.08),
    }

    add(sphere(f"{prefix} Hips", (0, 0, 0.94), (0.62, 0.48, 0.4), PALETTE["pants"], None), "Hips")
    add(sphere(f"{prefix} Torso", (0, 0, 1.32), (0.72, 0.5, 0.82), jersey, None), "Spine")
    add(beveled_cube(f"{prefix} Jersey Mark", (0, -facing * 0.274, 1.42), (0.14, 0.025, 0.2), PALETTE["cream"], None, bevel=0.028), "Spine")
    add(sphere(f"{prefix} Neck", (0, 0, 1.67), (0.19, 0.18, 0.24), PALETTE["skin"], None, 12, 6), "Head")

    head_parts_before = set(bpy.context.scene.objects)
    face(None, prefix, facing)
    for obj in set(bpy.context.scene.objects) - head_parts_before:
        add(obj, "Head")
    if pitcher:
        cap_parts_before = set(bpy.context.scene.objects)
        cap(None, prefix, jersey, accent, facing)
        for obj in set(bpy.context.scene.objects) - cap_parts_before:
            add(obj, "Head")
    else:
        add(sphere("Batter Helmet Crown", (0, 0, 1.98), (0.62, 0.6, 0.34), jersey, None), "Head")
        add(beveled_cube("Batter Helmet Brim", (0, facing * 0.27, 1.98), (0.51, 0.33, 0.055), accent, None, bevel=0.025), "Head")
        add(sphere("Batter Ear Guard", (0.25, facing * 0.02, 1.82), (0.13, 0.13, 0.24), jersey, None, 12, 6), "Head")

    add(tapered_between(f"{prefix} Lead Upper Arm", points["lead_shoulder"], points["lead_elbow"], 0.085, accent, None), "LeadUpperArm")
    add(tapered_between(f"{prefix} Lead Forearm", points["lead_elbow"], points["lead_wrist"], 0.07, PALETTE["skin_light"], None), "LeadForearm")
    add(tapered_between(f"{prefix} Rear Upper Arm", points["rear_shoulder"], points["rear_elbow"], 0.085, accent, None), "RearUpperArm")
    add(tapered_between(f"{prefix} Rear Forearm", points["rear_elbow"], points["rear_wrist"], 0.07, PALETTE["skin_light"], None), "RearForearm")
    hand_material = PALETTE["skin_light"] if pitcher else PALETTE["gloves"]
    add(sphere(f"{prefix} Lead Hand", points["lead_wrist"], (0.2, 0.19, 0.21), hand_material, None, 16, 8), "LeadHand")
    add(sphere(f"{prefix} Rear Hand", points["rear_wrist"], (0.2, 0.19, 0.21), hand_material, None, 16, 8), "RearHand")
    add(tapered_between(f"{prefix} Lead Thigh", points["lead_hip"], points["lead_knee"], 0.115, PALETTE["pants"], None, 0.9), "LeadUpperLeg")
    add(tapered_between(f"{prefix} Lead Shin", points["lead_knee"], points["lead_ankle"], 0.105, PALETTE["pants"], None, 0.82), "LeadLowerLeg")
    add(tapered_between(f"{prefix} Rear Thigh", points["rear_hip"], points["rear_knee"], 0.115, PALETTE["pants"], None, 0.9), "RearUpperLeg")
    add(tapered_between(f"{prefix} Rear Shin", points["rear_knee"], points["rear_ankle"], 0.105, PALETTE["pants"], None, 0.82), "RearLowerLeg")
    add(sphere(f"{prefix} Lead Shoe", (-0.2, facing * 0.1, 0.08), (0.28, 0.46, 0.18), PALETTE["shoe"], None, 12, 6), "LeadFoot")
    add(sphere(f"{prefix} Rear Shoe", (0.2, facing * 0.1, 0.08), (0.28, 0.46, 0.18), PALETTE["shoe"], None, 12, 6), "RearFoot")
    if pitcher:
        add(sphere("Pitcher Glove", points["lead_wrist"], (0.34, 0.2, 0.42), PALETTE["glove"], None, 12, 6), "LeadHand")
        add(beveled_cube("Pitcher Glove Web", (-0.55, facing * 0.12, 1.03), (0.23, 0.055, 0.2), PALETTE["glove"], None, bevel=0.035), "LeadHand")

    armature_data = bpy.data.armatures.new(f"Backyard{role}Armature")
    armature = bpy.data.objects.new(f"Backyard{role}Rig", armature_data)
    bpy.context.collection.objects.link(armature)
    armature.show_in_front = True
    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    bones = {}
    def bone(name, head, tail, parent=None):
        item = armature.data.edit_bones.new(name)
        item.head = head
        item.tail = tail
        if parent:
            item.parent = bones[parent]
        bones[name] = item

    bone("Root", (0, 0, 0), (0, 0, 0.25))
    bone("Hips", (0, 0, 0.82), points["spine"], "Root")
    bone("Spine", points["spine"], points["neck"], "Hips")
    bone("Head", points["neck"], points["head_top"], "Spine")
    bone("LeadUpperArm", points["lead_shoulder"], points["lead_elbow"], "Spine")
    bone("LeadForearm", points["lead_elbow"], points["lead_wrist"], "LeadUpperArm")
    bone("LeadHand", points["lead_wrist"], points["lead_hand"], "LeadForearm")
    bone("RearUpperArm", points["rear_shoulder"], points["rear_elbow"], "Spine")
    bone("RearForearm", points["rear_elbow"], points["rear_wrist"], "RearUpperArm")
    bone("RearHand", points["rear_wrist"], points["rear_hand"], "RearForearm")
    bone("LeadUpperLeg", points["lead_hip"], points["lead_knee"], "Hips")
    bone("LeadLowerLeg", points["lead_knee"], points["lead_ankle"], "LeadUpperLeg")
    bone("LeadFoot", points["lead_ankle"], points["lead_toe"], "LeadLowerLeg")
    bone("RearUpperLeg", points["rear_hip"], points["rear_knee"], "Hips")
    bone("RearLowerLeg", points["rear_knee"], points["rear_ankle"], "RearUpperLeg")
    bone("RearFoot", points["rear_ankle"], points["rear_toe"], "RearLowerLeg")
    bpy.ops.object.mode_set(mode="OBJECT")

    for obj, bone_name in pieces:
        group = obj.vertex_groups.new(name=bone_name)
        group.add(range(len(obj.data.vertices)), 1.0, "REPLACE")

    bpy.ops.object.select_all(action="DESELECT")
    for obj, _ in pieces:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = pieces[0][0]
    bpy.ops.object.join()
    mesh = bpy.context.object
    mesh.name = f"Backyard{role}Mesh"
    mesh.data.name = f"Backyard{role}SkinnedMesh"
    modifier = mesh.modifiers.new("Backyard Armature", "ARMATURE")
    modifier.object = armature
    mesh.parent = armature

    return armature, mesh


def export_player(armature, mesh, path):
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        bake_anim=False,
        add_leaf_bones=False,
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
    )


bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

pitcher_armature, pitcher_mesh = build_player("Pitcher")
batter_armature, batter_mesh = build_player("Batter")

export_player(pitcher_armature, pitcher_mesh, MODEL_DIR / "BackyardPitcher.fbx")
export_player(batter_armature, batter_mesh, MODEL_DIR / "BackyardBatter.fbx")
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE_DIR / "backyard_players.blend"))

print(f"Generated models in {MODEL_DIR}")
print(f"Saved Blender source in {SOURCE_DIR}")
