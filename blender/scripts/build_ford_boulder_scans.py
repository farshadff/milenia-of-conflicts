"""Prepare Poly Haven sandstone scans for the River Ford.

Pass a directory containing the two Poly Haven glTF folders after Blender's --
separator to import the originals. With no directory, export from the saved
Blender source, including its packed maps.
"""

import sys
from pathlib import Path

import bpy
from mathutils import Matrix


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "blender" / "RiverFordBoulderScans.blend"
ART = ROOT / "unity" / "Assets" / "AgeOfConflicts" / "Art"
SCANS = ("namaqualand_boulder_03", "namaqualand_boulder_05")
MAPS = {"diff": "Color", "nor_gl": "Normal", "arm": "Mask"}


def frame_local_mesh(obj):
    obj.data.transform(obj.matrix_world)
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    coords = [vertex.co for vertex in obj.data.vertices]
    minimum = [min(v[i] for v in coords) for i in range(3)]
    maximum = [max(v[i] for v in coords) for i in range(3)]
    center_x = (minimum[0] + maximum[0]) / 2
    center_y = (minimum[1] + maximum[1]) / 2
    scale = 2 / max(maximum[0] - minimum[0], maximum[1] - minimum[1])
    target_height = min(1.09, max(0.73, (maximum[2] - minimum[2]) * scale))
    for v in obj.data.vertices:
        v.co.x = (v.co.x - center_x) * scale
        v.co.y = (v.co.y - center_y) * scale
        v.co.z = (v.co.z - minimum[2]) / (maximum[2] - minimum[2]) * target_height - 0.19
    obj.data.update()


def import_scan(root, name, originals, game):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(root / name / (name + "_1k.gltf")))
    imported = set(bpy.data.objects) - before
    mesh = max((obj for obj in imported if obj.type == "MESH"), key=lambda obj: len(obj.data.polygons))
    frame_local_mesh(mesh)
    mesh.name = name + "_Source"
    original_collection = tuple(mesh.users_collection)
    originals.objects.link(mesh)
    for collection in original_collection:
        collection.objects.unlink(mesh)
    for obj in imported - {mesh}:
        bpy.data.objects.remove(obj, do_unlink=True)

    reduced = mesh.copy()
    reduced.data = mesh.data.copy()
    reduced.name = name
    game.objects.link(reduced)
    bpy.ops.object.select_all(action="DESELECT")
    reduced.select_set(True)
    bpy.context.view_layer.objects.active = reduced
    modifier = reduced.modifiers.new("Game mesh", "DECIMATE")
    reduced.data.calc_loop_triangles()
    modifier.ratio = min(1.0, 3600 / len(reduced.data.loop_triangles))
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    color = reduced.data.color_attributes.new(name="Weathering", type="FLOAT_COLOR", domain="POINT")
    for vertex, attribute in zip(reduced.data.vertices, color.data):
        shade = 0.82 + 0.18 * min(1.0, max(0.0, vertex.co.z + 0.20))
        attribute.color = (shade, shade, shade, 1)
    reduced.data.color_attributes.active_color = color
    return reduced


def export(game):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in game.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = game.objects[0]
    (ART / "Models").mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(ART / "Models" / "FordScanBoulders.fbx"), use_selection=True,
                             object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             bake_space_transform=True, add_leaf_bones=False, bake_anim=False, colors_type="LINEAR")

    (ART / "Textures").mkdir(parents=True, exist_ok=True)
    images = {Path(image.filepath).name: image for image in bpy.data.images}
    for scan in SCANS:
        for source_map, unity_map in MAPS.items():
            image = images[f"{scan}_{source_map}_1k.jpg"]
            if not image.packed_file:
                raise ValueError(f"{image.name} is missing the packed scan map")
            (ART / "Textures" / f"{scan}_{unity_map}.jpg").write_bytes(image.packed_file.data)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if args:
        root = Path(args[0])
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = "METRIC"
        bpy.context.preferences.filepaths.save_version = 0
        originals = bpy.data.collections.new("Original Poly Haven scans")
        game = bpy.data.collections.new("River Ford boulders")
        bpy.context.scene.collection.children.link(originals)
        bpy.context.scene.collection.children.link(game)
        for name in SCANS:
            import_scan(root, name, originals, game)
        for image in bpy.data.images:
            if image.source == "FILE":
                image.pack()
        originals.hide_viewport = True
        originals.hide_render = True
        bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), compress=True)
    else:
        bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
        game = bpy.data.collections["River Ford boulders"]
    export(game)


if __name__ == "__main__":
    main()
