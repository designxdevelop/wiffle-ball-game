"""Generate the original backyard scenery source and Unity FBX asset.

Run with:
  /Applications/Blender.app/Contents/MacOS/Blender --background --python tools/blender/generate_backyard_scenery.py
"""

from pathlib import Path
import math
import random

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
MODEL_DIR = ROOT / "Assets" / "WiffleBallGame" / "Resources" / "Models"
SOURCE_DIR = ROOT / "art" / "blender"
MODEL_DIR.mkdir(parents=True, exist_ok=True)
SOURCE_DIR.mkdir(parents=True, exist_ok=True)
RNG = random.Random(8128)


def material(name, color, roughness=0.7, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


MATERIALS = {
    "fence": material("Weathered Cedar", (0.34, 0.20, 0.105), 0.88),
    "fence_light": material("Sunlit Cedar", (0.47, 0.29, 0.14), 0.84),
    "bark": material("Tree Bark", (0.18, 0.095, 0.045), 0.95),
    "leaf_dark": material("Deep Leaves", (0.055, 0.19, 0.07), 0.94),
    "leaf": material("Summer Leaves", (0.09, 0.30, 0.105), 0.92),
    "leaf_light": material("Sunlit Leaves", (0.18, 0.42, 0.13), 0.9),
    "hedge": material("Hedge", (0.07, 0.25, 0.09), 0.96),
    "shed": material("Faded Red Siding", (0.46, 0.16, 0.09), 0.86),
    "cream": material("Warm Trim", (0.83, 0.78, 0.62), 0.76),
    "roof": material("Charcoal Shingles", (0.105, 0.12, 0.12), 0.94),
    "house": material("Neighbor House", (0.57, 0.55, 0.43), 0.82),
    "window": material("Window Glass", (0.08, 0.24, 0.31), 0.34),
    "metal": material("Dark Yard Metal", (0.08, 0.095, 0.09), 0.52, 0.2),
    "blue": material("Cooler Blue", (0.045, 0.23, 0.45), 0.58),
    "white": material("Cooler Lid", (0.78, 0.8, 0.72), 0.68),
    "terracotta": material("Terracotta", (0.55, 0.24, 0.105), 0.88),
    "flower": material("Yellow Flowers", (0.92, 0.57, 0.06), 0.72),
}


def finish(obj, name, mat, smooth=False):
    obj.name = name
    if getattr(obj, "data", None):
        obj.data.name = f"{name}_Mesh"
        obj.data.materials.append(mat)
        if smooth and hasattr(obj.data, "polygons"):
            for polygon in obj.data.polygons:
                polygon.use_smooth = True
    return obj


def cube(name, location, dimensions, mat, rotation=(0, 0, 0), bevel=0.04):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        modifier = obj.modifiers.new("Soft worn edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    return finish(obj, name, mat)


def cylinder(name, location, radius, depth, mat, vertices=12, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location, rotation=rotation)
    return finish(bpy.context.object, name, mat, smooth=True)


def ellipsoid(name, location, dimensions, mat, rotation=(0, 0, 0), segments=16, rings=8):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.scale = tuple(value * 0.5 for value in dimensions)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, mat, smooth=True)


def prism_roof(name, location, width, depth, height, mat):
    x = width * 0.5
    y = depth * 0.5
    z = height * 0.5
    verts = [(-x, -y, -z), (x, -y, -z), (-x, y, -z), (x, y, -z), (0, -y, z), (0, y, z)]
    faces = [(0, 1, 4), (2, 5, 3), (0, 4, 5, 2), (1, 3, 5, 4), (0, 2, 3, 1)]
    mesh = bpy.data.meshes.new(f"{name}_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    return finish(obj, name, mat)


def branch_between(name, start, end, radius):
    start = Vector(start)
    end = Vector(end)
    delta = end - start
    obj = cylinder(name, (start + end) * 0.5, radius, delta.length, MATERIALS["bark"], 10)
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = delta.to_track_quat("Z", "Y")
    return obj


def tree(name, x, y, scale=1.0):
    trunk_height = 4.8 * scale
    cylinder(f"{name} Trunk", (x, y, trunk_height * 0.5), 0.34 * scale, trunk_height, MATERIALS["bark"], 14)
    crown_z = trunk_height + 1.15 * scale
    for index, side in enumerate((-1, 1)):
        branch_between(
            f"{name} Branch {index}",
            (x, y, trunk_height * 0.63),
            (x + side * 1.15 * scale, y + (index - 0.5) * 0.55 * scale, crown_z),
            0.16 * scale,
        )
    blobs = [
        (0.0, 0.0, 0.55, 3.3, 2.5, 2.4),
        (-1.55, 0.25, 0.0, 2.7, 2.15, 2.0),
        (1.45, -0.2, 0.05, 2.85, 2.2, 2.1),
        (-0.5, -0.7, 1.25, 2.55, 2.2, 2.05),
        (0.75, 0.6, 1.15, 2.45, 2.1, 2.0),
    ]
    leaf_mats = (MATERIALS["leaf_dark"], MATERIALS["leaf"], MATERIALS["leaf_light"])
    for index, (ox, oy, oz, dx, dy, dz) in enumerate(blobs):
        jitter = 0.88 + RNG.random() * 0.2
        ellipsoid(
            f"{name} Canopy {index}",
            (x + ox * scale, y + oy * scale, crown_z + oz * scale),
            (dx * scale * jitter, dy * scale, dz * scale),
            leaf_mats[index % len(leaf_mats)],
            rotation=(0, 0, RNG.uniform(-0.28, 0.28)),
        )


def shrub(name, x, y, z=0.65, scale=1.0):
    for index, offset in enumerate((-0.65, 0, 0.65)):
        ellipsoid(
            f"{name} {index}",
            (x + offset * scale, y + RNG.uniform(-0.15, 0.15), z + (index % 2) * 0.18),
            (1.45 * scale, 1.15 * scale, 1.25 * scale),
            MATERIALS["hedge" if index != 1 else "leaf"],
        )


def build_fence():
    # Blender +Y maps to Unity -Z with this export convention.
    for index in range(-30, 31):
        x = index * 0.98
        height = 2.15 + RNG.uniform(-0.08, 0.12)
        slat = cube(
            f"Fence Slat {index:+03d}",
            (x, 43.0 + RNG.uniform(-0.025, 0.025), height * 0.5),
            (0.88, 0.14, height),
            MATERIALS["fence_light" if index % 5 == 0 else "fence"],
            rotation=(0, RNG.uniform(-0.015, 0.015), RNG.uniform(-0.012, 0.012)),
            bevel=0.025,
        )
    for index in range(-6, 7):
        cylinder(f"Fence Post {index:+02d}", (index * 5.0, 43.15, 1.45), 0.15, 2.9, MATERIALS["fence"], 8)
    cube("Fence Top Rail", (0, 42.88, 1.92), (60.5, 0.18, 0.18), MATERIALS["fence_light"], bevel=0.035)
    cube("Fence Lower Rail", (0, 42.88, 0.62), (60.5, 0.16, 0.16), MATERIALS["fence_light"], bevel=0.035)


def build_shed():
    x, y = 17.5, 48.4
    cube("Red Shed Body", (x, y, 2.1), (6.4, 4.4, 4.2), MATERIALS["shed"], bevel=0.08)
    prism_roof("Red Shed Roof", (x, y, 4.55), 7.15, 5.05, 1.35, MATERIALS["roof"])
    cube("Shed Door", (x - 0.9, y - 2.23, 1.75), (1.75, 0.12, 3.35), MATERIALS["cream"], bevel=0.035)
    cube("Shed Door Inset", (x - 0.9, y - 2.31, 1.75), (1.42, 0.08, 3.0), MATERIALS["shed"], bevel=0.025)
    cube("Shed Window Trim", (x + 1.45, y - 2.3, 2.5), (1.5, 0.09, 1.3), MATERIALS["cream"], bevel=0.035)
    cube("Shed Window", (x + 1.45, y - 2.36, 2.5), (1.2, 0.06, 1.0), MATERIALS["window"], bevel=0.015)


def build_neighbor_house():
    x, y = -22.5, 53.5
    cube("Neighbor Garage", (x, y, 3.25), (13.5, 8.0, 6.5), MATERIALS["house"], bevel=0.1)
    prism_roof("Neighbor Garage Roof", (x, y, 7.1), 15.0, 9.0, 2.2, MATERIALS["roof"])
    for bay in (-3.2, 2.2):
        cube(f"Garage Door {bay}", (x + bay, y - 4.05, 2.2), (4.5, 0.12, 4.25), MATERIALS["cream"], bevel=0.035)
        for row in range(1, 4):
            cube(f"Garage Door Seam {bay} {row}", (x + bay, y - 4.13, row * 1.02), (4.1, 0.04, 0.045), MATERIALS["fence_light"], bevel=0.005)
    cube("Garage Side Window", (x + 5.7, y - 4.14, 4.25), (1.35, 0.08, 1.25), MATERIALS["window"], bevel=0.03)


def build_home_side_backdrop():
    # A neighboring house and porch sit behind the backstop in pitcher view.
    x, y = -16.5, -38.0
    cube("Home Side House", (x, y, 3.6), (18.0, 7.0, 7.2), MATERIALS["house"], bevel=0.12)
    prism_roof("Home Side Roof", (x, y, 7.9), 20.0, 8.5, 2.5, MATERIALS["roof"])
    cube("Home Side Porch", (x + 4.6, y + 4.3, 0.55), (8.2, 3.0, 0.38), MATERIALS["fence_light"], bevel=0.06)
    for post_x in (-2.8, 0.0, 2.8):
        cylinder(f"Porch Post {post_x}", (x + 4.6 + post_x, y + 3.3, 2.3), 0.12, 3.6, MATERIALS["cream"], 10)
    cube("Porch Awning", (x + 4.6, y + 3.3, 4.1), (8.7, 2.3, 0.22), MATERIALS["roof"], rotation=(0.08, 0, 0), bevel=0.045)
    cube("Patio Door Trim", (x + 3.1, y + 3.55, 2.35), (2.4, 0.12, 4.5), MATERIALS["cream"], bevel=0.035)
    cube("Patio Door Glass", (x + 3.1, y + 3.64, 2.35), (2.08, 0.06, 4.15), MATERIALS["window"], bevel=0.02)
    for wx in (-7.2, -3.8):
        cube(f"Home Window Trim {wx}", (x + wx, y + 3.57, 3.8), (2.15, 0.12, 1.9), MATERIALS["cream"], bevel=0.035)
        cube(f"Home Window Glass {wx}", (x + wx, y + 3.65, 3.8), (1.8, 0.06, 1.58), MATERIALS["window"], bevel=0.02)

    # Side-yard fence creates depth without turning the yard into a stadium.
    for side in (-1, 1):
        fence_x = side * 29.0
        for slat_index in range(-10, 19):
            sy = slat_index * 1.0
            cube(
                f"Side Fence {side} {slat_index}",
                (fence_x, sy, 1.05),
                (0.14, 0.9, 2.1),
                MATERIALS["fence" if slat_index % 4 else "fence_light"],
                bevel=0.025,
            )


def build_yard_props():
    # Picnic bench beyond the first-base side, visible but clear of the play lane.
    x, y = 10.8, 25.5
    cube("Picnic Table Top", (x, y, 1.15), (3.2, 1.35, 0.16), MATERIALS["fence_light"], bevel=0.055)
    for side in (-1, 1):
        cube(f"Picnic Bench {side}", (x, y + side * 1.05, 0.68), (3.4, 0.48, 0.14), MATERIALS["fence_light"], bevel=0.045)
        for leg in (-1, 1):
            cube(
                f"Picnic Leg {side} {leg}",
                (x + leg * 1.08, y + side * 0.52, 0.55),
                (0.16, 0.18, 1.2),
                MATERIALS["metal"],
                rotation=(0, side * 0.22, leg * 0.08),
                bevel=0.025,
            )
    cube("Blue Cooler", (8.85, 23.65, 0.48), (1.25, 0.78, 0.85), MATERIALS["blue"], bevel=0.12)
    cube("Cooler Lid", (8.85, 23.65, 0.94), (1.33, 0.85, 0.12), MATERIALS["white"], bevel=0.055)
    for pot_index, px in enumerate((-7.8, -6.4, 6.6)):
        cylinder(f"Flower Pot {pot_index}", (px, 35.8 + (pot_index % 2) * 0.45, 0.38), 0.42, 0.7, MATERIALS["terracotta"], 12)
        for flower_index in range(5):
            fx = px + RNG.uniform(-0.3, 0.3)
            fy = 35.8 + (pot_index % 2) * 0.45 + RNG.uniform(-0.2, 0.2)
            cylinder(f"Flower Stem {pot_index} {flower_index}", (fx, fy, 0.92), 0.025, 0.6, MATERIALS["leaf"], 8)
            ellipsoid(f"Flower Head {pot_index} {flower_index}", (fx, fy, 1.24), (0.18, 0.18, 0.12), MATERIALS["flower"], segments=12)


bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
build_fence()
build_shed()
build_neighbor_house()
build_home_side_backdrop()
build_yard_props()

tree_specs = [
    (-28.0, 47.0, 1.25), (-16.0, 45.8, 1.0), (-7.5, 47.5, 1.2),
    (2.8, 47.0, 1.08), (11.0, 46.0, 1.18), (26.5, 47.5, 1.28),
    (-31.0, 25.0, 1.0), (29.5, 27.0, 1.08),
    (8.5, -12.0, 1.18), (22.5, -8.0, 0.98),
]
for tree_index, (tx, ty, scale) in enumerate(tree_specs):
    tree(f"Mature Tree {tree_index}", tx, ty, scale)

for shrub_index, (sx, sy, scale) in enumerate(((-12, 41.5, 1.1), (-3.5, 41.7, 0.9), (7, 41.6, 1.0), (23, 42, 1.25))):
    shrub(f"Fence Shrub {shrub_index}", sx, sy, scale=scale)

bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE_DIR / "backyard_scenery.blend"))
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(
    filepath=str(MODEL_DIR / "BackyardScenery.fbx"),
    use_selection=True,
    object_types={"MESH"},
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z",
    axis_up="Y",
    bake_space_transform=False,
    bake_anim=False,
    mesh_smooth_type="FACE",
    use_mesh_modifiers=True,
)

print(f"Generated scenery in {MODEL_DIR}")
print(f"Saved Blender source in {SOURCE_DIR}")
