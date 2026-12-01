"""Build editable Age of Conflicts character blockouts and Unity FBX exports.

Run from any directory:
    blender --background --python path/to/build_character_studies.py
"""
import math
from pathlib import Path

import bpy
from mathutils import Vector


try:
    SCRIPT_PATH = Path(__file__).resolve()
except NameError:
    SCRIPT_PATH = Path.cwd() / "blender" / "scripts" / "build_character_studies.py"

PROJECT_DIR = SCRIPT_PATH.parent.parent
WORKSPACE = PROJECT_DIR.parent
ART_DIR = WORKSPACE / "wiki" / "assets" / "art"
UNITY_EXPORT_DIR = WORKSPACE / "unity" / "Assets" / "AgeOfConflicts" / "Characters" / "Exports"
BLEND_PATH = PROJECT_DIR / "AgeOfConflictsCharacters.blend"

COLORS = {
    "teal": (0.025, 0.24, 0.21, 1.0),
    "teal_dark": (0.012, 0.12, 0.12, 1.0),
    "teal_light": (0.12, 0.34, 0.29, 1.0),
    "red": (0.29, 0.045, 0.038, 1.0),
    "red_dark": (0.16, 0.025, 0.025, 1.0),
    "steel": (0.16, 0.20, 0.22, 1.0),
    "steel_light": (0.32, 0.36, 0.36, 1.0),
    "bronze": (0.55, 0.29, 0.075, 1.0),
    "gold": (0.78, 0.52, 0.16, 1.0),
    "leather": (0.17, 0.095, 0.055, 1.0),
    "linen": (0.66, 0.57, 0.42, 1.0),
    "skin": (0.43, 0.25, 0.16, 1.0),
    "sand": (0.31, 0.21, 0.12, 1.0),
}


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def material(name, rgba, metallic=0.0, roughness=0.48):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = rgba
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    if shader:
        shader.inputs["Base Color"].default_value = rgba
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = roughness
    return mat


def point(root, xyz):
    return (root.location.x + xyz[0], xyz[1], xyz[2])


def attach(obj, root, name):
    world = obj.matrix_world.copy()
    obj.name = name
    obj.parent = root
    obj.matrix_world = world
    return obj


def finish_mesh(obj, mat, bevel=0.0):
    if mat:
        obj.data.materials.append(mat)
    if bevel > 0:
        mod = obj.modifiers.new("Soft_Edges", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        obj.modifiers.new("Weighted_Corners", "WEIGHTED_NORMAL")
    return obj


def box(root, name, xyz, dims, mat, bevel=0.015, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=point(root, xyz), rotation=rotation)
    obj = bpy.context.object
    obj.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    finish_mesh(obj, mat, bevel)
    return attach(obj, root, name)


def sphere(root, name, xyz, scale, mat, segments=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0, location=point(root, xyz))
    obj = bpy.context.object
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for face in obj.data.polygons:
        face.use_smooth = True
    finish_mesh(obj, mat)
    return attach(obj, root, name)


def cylinder(root, name, xyz, radius, depth, mat, vertices=20, rotation=(0.0, 0.0, 0.0), bevel=0.005):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=point(root, xyz), rotation=rotation)
    obj = bpy.context.object
    finish_mesh(obj, mat, bevel)
    return attach(obj, root, name)


def cone(root, name, xyz, radius, depth, mat):
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=radius, radius2=0.0, depth=depth, location=point(root, xyz))
    return attach(finish_mesh(bpy.context.object, mat, 0.004), root, name)


def disk(root, name, xyz, width, height, thickness, mat):
    obj = cylinder(root, name, xyz, 1.0, 1.0, mat, vertices=32, rotation=(math.pi / 2, 0.0, 0.0), bevel=0.006)
    obj.scale = (width / 2, height / 2, thickness / 2)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return obj


def idle_driver(root, phase):
    z_curve = root.driver_add("location", 2)
    z_curve.driver.type = "SCRIPTED"
    z_curve.driver.expression = f"0.012 + 0.012*sin(frame*0.08 + {phase})"
    yaw_curve = root.driver_add("rotation_euler", 2)
    yaw_curve.driver.type = "SCRIPTED"
    yaw_curve.driver.expression = f"0.009*sin(frame*0.08 + {phase})"


def add_sunburst(root, center):
    cx, cy, cz = center
    for index in range(12):
        angle = math.tau * index / 12
        radius = 0.16
        x = cx + math.sin(angle) * radius
        z = cz + math.cos(angle) * radius
        box(root, f"Shield_Ray_{index + 1:02d}", (x, cy, z), (0.018, 0.014, 0.115),
            MATS["gold"], 0.004, rotation=(0.0, angle, 0.0))
    sphere(root, "Shield_Central_Boss", (cx, cy - 0.02, cz), (0.082, 0.042, 0.082), MATS["bronze"])


def build_sasanian(name, x, phase):
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = (x, 0.0, 0.0)
    idle_driver(root, phase)

    box(root, "Left_Boot", (-0.17, -0.015, 0.09), (0.22, 0.34, 0.15), MATS["leather"])
    box(root, "Right_Boot", (0.17, -0.015, 0.09), (0.22, 0.34, 0.15), MATS["leather"])
    sphere(root, "Left_Trouser", (-0.17, 0.0, 0.43), (0.14, 0.15, 0.32), MATS["linen"])
    sphere(root, "Right_Trouser", (0.17, 0.0, 0.43), (0.14, 0.15, 0.32), MATS["linen"])
    box(root, "Teal_Tunic", (0.0, 0.0, 0.94), (0.58, 0.34, 0.70), MATS["teal"], 0.04)
    box(root, "Mantle_Back", (0.0, 0.12, 1.05), (0.70, 0.13, 1.02), MATS["teal_dark"], 0.05)
    box(root, "Scale_Armour_Core", (0.0, -0.18, 1.30), (0.59, 0.22, 0.66), MATS["steel"], 0.04)
    for row in range(4):
        for col in range(5):
            px = -0.22 + col * 0.11
            pz = 1.08 + row * 0.12
            box(root, f"Lamella_{row + 1}_{col + 1}", (px, -0.305, pz), (0.098, 0.035, 0.078),
                MATS["bronze"] if row == 0 else MATS["steel_light"], 0.009)
    box(root, "Gold_Waist_Belt", (0.0, -0.20, 0.96), (0.62, 0.045, 0.055), MATS["gold"], 0.008)
    box(root, "Left_Sleeve", (-0.37, -0.01, 1.34), (0.20, 0.24, 0.21), MATS["teal"], 0.03)
    box(root, "Right_Sleeve", (0.37, -0.01, 1.34), (0.20, 0.24, 0.21), MATS["teal"], 0.03)
    cylinder(root, "Left_Forearm", (-0.43, -0.045, 1.08), 0.075, 0.40, MATS["skin"], rotation=(0.0, 0.0, -0.16))
    cylinder(root, "Right_Forearm", (0.43, -0.045, 1.08), 0.075, 0.40, MATS["skin"], rotation=(0.0, 0.0, 0.16))
    sphere(root, "Head", (0.0, -0.01, 1.78), (0.22, 0.20, 0.27), MATS["skin"])
    sphere(root, "Beard", (0.0, -0.204, 1.67), (0.14, 0.035, 0.12), MATS["leather"])
    sphere(root, "Left_Eye", (-0.07, -0.214, 1.81), (0.025, 0.018, 0.019), MATS["leather"], 12, 8)
    sphere(root, "Right_Eye", (0.07, -0.214, 1.81), (0.025, 0.018, 0.019), MATS["leather"], 12, 8)
    sphere(root, "Nose", (0.0, -0.225, 1.76), (0.035, 0.035, 0.055), MATS["skin"], 12, 8)
    sphere(root, "Bronze_Helmet", (0.0, -0.005, 1.95), (0.255, 0.22, 0.21), MATS["bronze"])
    box(root, "Helmet_Brow_Band", (0.0, -0.205, 1.87), (0.47, 0.035, 0.055), MATS["gold"], 0.01)
    for index in range(5):
        sphere(root, f"Teal_Crest_Feather_{index + 1}", (-0.08 + index * 0.04, 0.04 + index * 0.012, 2.19 + index * 0.012),
               (0.042, 0.09, 0.24), MATS["teal_light"])
    for side in (-1, 1):
        sphere(root, f"Helmet_Cheek_Guard_{side}", (side * 0.22, -0.105, 1.77), (0.055, 0.05, 0.15), MATS["bronze"])

    disk(root, "Shield_Bronze_Rim", (-0.53, -0.29, 0.98), 0.72, 0.86, 0.09, MATS["gold"])
    disk(root, "Shield_Teal_Face", (-0.53, -0.345, 0.98), 0.64, 0.78, 0.055, MATS["teal"])
    add_sunburst(root, (-0.53, -0.385, 0.98))
    cylinder(root, "Spear_Wood_Shaft", (0.52, -0.27, 1.12), 0.026, 2.04, MATS["leather"], vertices=12)
    cone(root, "Spear_Iron_Point", (0.52, -0.27, 2.20), 0.075, 0.23, MATS["steel_light"])
    cylinder(root, "Spear_Butt_Cap", (0.52, -0.27, 0.10), 0.035, 0.12, MATS["bronze"], vertices=12)
    return root


def build_roman(name, x, phase):
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = (x, 0.0, 0.0)
    idle_driver(root, phase)

    box(root, "Left_Boot", (-0.17, -0.01, 0.09), (0.22, 0.34, 0.15), MATS["leather"])
    box(root, "Right_Boot", (0.17, -0.01, 0.09), (0.22, 0.34, 0.15), MATS["leather"])
    sphere(root, "Left_Trouser", (-0.17, 0.0, 0.43), (0.14, 0.15, 0.32), MATS["linen"])
    sphere(root, "Right_Trouser", (0.17, 0.0, 0.43), (0.14, 0.15, 0.32), MATS["linen"])
    box(root, "Red_Tunic", (0.0, 0.0, 0.95), (0.60, 0.34, 0.72), MATS["red"], 0.04)
    box(root, "Oxblood_Cloak", (0.0, 0.13, 1.05), (0.74, 0.13, 1.02), MATS["red_dark"], 0.045)
    box(root, "Steel_Cuirass", (0.0, -0.18, 1.30), (0.62, 0.22, 0.68), MATS["steel"], 0.04)
    for row in range(3):
        for col in range(4):
            box(root, f"Roman_Plate_{row + 1}_{col + 1}", (-0.19 + col * 0.125, -0.305, 1.16 + row * 0.13),
                (0.11, 0.035, 0.105), MATS["steel_light"], 0.012)
    box(root, "Leather_Belt", (0.0, -0.20, 0.96), (0.62, 0.05, 0.06), MATS["leather"], 0.008)
    box(root, "Gold_Buckle", (0.0, -0.235, 0.96), (0.11, 0.025, 0.13), MATS["gold"], 0.012)
    box(root, "Left_Pauldron", (-0.36, -0.02, 1.51), (0.23, 0.28, 0.19), MATS["steel_light"], 0.035)
    box(root, "Right_Pauldron", (0.36, -0.02, 1.51), (0.23, 0.28, 0.19), MATS["steel_light"], 0.035)
    cylinder(root, "Left_Forearm", (-0.43, -0.06, 1.10), 0.078, 0.40, MATS["skin"], rotation=(0.0, 0.0, -0.14))
    cylinder(root, "Right_Forearm", (0.43, -0.06, 1.10), 0.078, 0.40, MATS["skin"], rotation=(0.0, 0.0, 0.14))
    sphere(root, "Head", (0.0, -0.005, 1.78), (0.22, 0.20, 0.27), MATS["skin"])
    sphere(root, "Short_Beard", (0.0, -0.198, 1.68), (0.12, 0.03, 0.085), MATS["leather"])
    sphere(root, "Left_Eye", (-0.07, -0.214, 1.81), (0.025, 0.018, 0.019), MATS["leather"], 12, 8)
    sphere(root, "Right_Eye", (0.07, -0.214, 1.81), (0.025, 0.018, 0.019), MATS["leather"], 12, 8)
    sphere(root, "Nose", (0.0, -0.225, 1.76), (0.035, 0.035, 0.055), MATS["skin"], 12, 8)
    sphere(root, "Steel_Helmet", (0.0, -0.005, 1.97), (0.255, 0.22, 0.22), MATS["steel_light"])
    box(root, "Brass_Helmet_Band", (0.0, -0.205, 1.88), (0.47, 0.035, 0.055), MATS["gold"], 0.01)
    for side in (-1, 1):
        sphere(root, f"Cheek_Guard_{side}", (side * 0.22, -0.105, 1.76), (0.055, 0.055, 0.15), MATS["steel"])

    disk(root, "Oval_Shield_Brass_Rim", (0.53, -0.29, 1.00), 0.62, 1.03, 0.09, MATS["gold"])
    disk(root, "Oxblood_Shield_Face", (0.53, -0.345, 1.00), 0.54, 0.94, 0.055, MATS["red"])
    box(root, "Shield_Emblem_Vertical", (0.53, -0.385, 1.00), (0.025, 0.018, 0.46), MATS["gold"], 0.006)
    box(root, "Shield_Emblem_Crossbar", (0.53, -0.386, 1.00), (0.28, 0.018, 0.025), MATS["gold"], 0.006)
    sphere(root, "Shield_Boss", (0.53, -0.41, 1.00), (0.095, 0.04, 0.095), MATS["bronze"])
    box(root, "Spatha_Blade", (-0.48, -0.30, 0.72), (0.075, 0.045, 0.72), MATS["steel_light"], 0.008,
        rotation=(0.0, -0.06, 0.0))
    box(root, "Spatha_Grip", (-0.48, -0.30, 0.33), (0.12, 0.075, 0.13), MATS["leather"], 0.015)
    return root


def add_reference(name, image_path, x):
    if not image_path.exists():
        return
    image = bpy.data.images.load(str(image_path), check_existing=True)
    ref = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(ref)
    ref.empty_display_type = "IMAGE"
    ref.data = image
    ref.empty_display_size = 2.2
    ref.empty_image_depth = "BACK"
    ref.location = (x, 0.55, 1.05)
    ref.rotation_euler.x = math.pi / 2
    ref.color[3] = 0.72
    ref.hide_render = True


def setup_scene():
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.frame_start = 1
    scene.frame_end = 80
    scene.render.fps = 24
    scene.render.resolution_x = 1440
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except (TypeError, ValueError):
        scene.render.engine = "BLENDER_EEVEE"

    world = bpy.data.worlds.new("Warm_Studio_World") if not bpy.data.worlds else bpy.data.worlds[0]
    scene.world = world
    world.color = (0.11, 0.10, 0.08)

    bpy.ops.mesh.primitive_plane_add(size=12, location=(0.0, 0.0, -0.035))
    floor = bpy.context.object
    floor.name = "Sandstone_Studio_Ground"
    floor.data.materials.append(MATS["sand"])

    bpy.ops.object.light_add(type="AREA", location=(-3.8, -4.5, 6.0))
    key = bpy.context.object
    key.name = "Warm_Key"
    key.data.energy = 820
    key.data.shape = "DISK"
    key.data.size = 5.5
    key.rotation_euler = (math.radians(28), 0.0, math.radians(-28))

    bpy.ops.object.light_add(type="AREA", location=(4.0, 1.5, 4.0))
    fill = bpy.context.object
    fill.name = "Soft_Fill"
    fill.data.energy = 420
    fill.data.size = 4.0
    fill.rotation_euler = (math.radians(18), 0.0, math.radians(145))

    bpy.ops.object.camera_add(location=(0.0, -8.5, 2.8))
    camera = bpy.context.object
    camera.name = "Character_Study_Camera"
    target = Vector((0.0, 0.0, 1.05))
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 6.4
    scene.camera = camera
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(PROJECT_DIR / "character-study.png")
    scene.render.film_transparent = False


def main():
    clear_scene()
    global MATS
    MATS = {
        "teal": material("Sasanian_Teal_Cloth", COLORS["teal"]),
        "teal_dark": material("Sasanian_Shaded_Mantle", COLORS["teal_dark"]),
        "teal_light": material("Sasanian_Crest_Teal", COLORS["teal_light"]),
        "red": material("Roman_Oxblood_Cloth", COLORS["red"]),
        "red_dark": material("Roman_Cloak", COLORS["red_dark"]),
        "steel": material("Dark_Steel", COLORS["steel"], 0.58),
        "steel_light": material("Polished_Steel", COLORS["steel_light"], 0.72, 0.28),
        "bronze": material("Aged_Bronze", COLORS["bronze"], 0.7, 0.3),
        "gold": material("Trim_Brass", COLORS["gold"], 0.68, 0.27),
        "leather": material("Leather", COLORS["leather"]),
        "linen": material("Linen", COLORS["linen"]),
        "skin": material("Warm_Skin", COLORS["skin"]),
        "sand": material("Sandstone", COLORS["sand"]),
    }
    setup_scene()
    sasanian = build_sasanian("Ardashir_Blockout", -1.25, 0.0)
    roman = build_roman("Marcellus_Blockout", 1.25, 2.0)
    add_reference("Sasanian_Turnaround_Reference", ART_DIR / "sasanian-model.png", -3.35)
    add_reference("Roman_Turnaround_Reference", ART_DIR / "roman-model.png", 3.35)

    UNITY_EXPORT_DIR.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))
    print(f"Saved Blender scene: {BLEND_PATH}")
    bpy.ops.object.select_all(action="DESELECT")
    for root, filename in ((sasanian, "SasanianSpearman.fbx"), (roman, "RomanHeavySwordsman.fbx")):
        original_location = root.location.copy()
        root.location.x = 0.0
        bpy.context.view_layer.update()
        group = [obj for obj in bpy.context.scene.objects if obj == root or obj.parent == root]
        for obj in group:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = root
        try:
            bpy.ops.export_scene.fbx(
                filepath=str(UNITY_EXPORT_DIR / filename),
                use_selection=True,
                object_types={"MESH", "EMPTY"},
                apply_unit_scale=True,
                add_leaf_bones=False,
                bake_anim=False,
            )
        except (AttributeError, RuntimeError) as error:
            print(f"FBX export unavailable for {filename}: {error}")
        bpy.ops.object.select_all(action="DESELECT")
        root.location = original_location
        bpy.context.view_layer.update()

    print(f"Exported Unity FBX files to: {UNITY_EXPORT_DIR}")


if __name__ == "__main__":
    main()
