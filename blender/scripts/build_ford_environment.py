"""Generate editable River Ford props and their Unity FBX exports."""

import math
import random
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector, noise


BLENDER = Path(__file__).resolve().parents[1]
MODELS = BLENDER.parent / "unity" / "Assets" / "AgeOfConflicts" / "Art" / "Models"
SOURCE = BLENDER / "RiverFordEnvironment.blend"


class PropMesh:
    def __init__(self, name):
        self.name = name
        self.vertices = []
        self.colors = []
        self.faces = []
        self.uvs = []

    def vertex(self, position, color=(1.0, 1.0, 1.0)):
        self.vertices.append(position)
        self.colors.extend((*color, 1.0))
        return len(self.vertices) - 1

    def face(self, indices, uvs):
        self.faces.append(tuple(indices))
        self.uvs.extend(value for uv in uvs for value in uv)

    def create(self, material_name, material_color, smooth=False):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        mesh.polygons.foreach_set("use_smooth", [smooth] * len(self.faces))
        uv = mesh.uv_layers.new(name="UVMap")
        uv.uv.foreach_set("vector", self.uvs)
        colors = mesh.color_attributes.new(name="SurfaceTint", type="FLOAT_COLOR", domain="POINT")
        colors.data.foreach_set("color", self.colors)
        mesh.color_attributes.active_color = colors
        material = bpy.data.materials.get(material_name) or bpy.data.materials.new(material_name)
        material.diffuse_color = (*material_color, 1.0)
        mesh.materials.append(material)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def planar_uv(face, normal, offset):
    axis = max(range(3), key=lambda index: abs(normal[index]))
    axes = ((1, 2), (0, 2), (0, 1))[axis]
    return [(p[axes[0]] * 0.67 + offset, p[axes[1]] * 0.67) for p in face]


def build_wall():
    bevel = bmesh.new()
    bmesh.ops.create_cube(bevel, size=1)
    bmesh.ops.bevel(bevel, geom=list(bevel.edges), offset=0.065, segments=2, affect="EDGES")
    bevel.verts.index_update()
    bevel.normal_update()
    template = [(v.index, v.co.copy()) for v in bevel.verts]
    template.sort(key=lambda vertex: vertex[0])
    faces = [(tuple(v.index for v in f.verts), f.normal.copy()) for f in bevel.faces]
    bevel.free()
    mesh = PropMesh("FordWall_Masonry")
    rng = random.Random(306)

    def stone(cx, cy, cz, width, depth, height, tint):
        start = len(mesh.vertices)
        variation = rng.uniform(0.73, 0.99)
        stretch = [width, depth, height]
        for _, co in template:
            p = [co[i] * stretch[i] + rng.uniform(-0.010, 0.010) for i in range(3)]
            value = variation * (0.77 + 0.22 * min(1, max(0, (cz + p[2]) / 0.53)))
            mesh.vertex((p[0] + cx, p[1] + cy, p[2] + cz), tuple(c * value for c in tint))
        shift = rng.random() * 7.0
        for face, normal in faces:
            indices = [start + index for index in face]
            mesh.face(indices, planar_uv([mesh.vertices[index] for index in indices], normal, shift))

    length = 7.2
    # Courses meet at the same outer edges with staggered joints along the face.
    for row in range(6):
        course = 0.235
        centers = [-length / 2]
        for division in range(1, 11):
            x = -length / 2 + division * length / 11 + (0.25 if row % 2 else 0)
            centers.append(x + rng.uniform(-0.09, 0.09))
        centers.append(length / 2)
        for left, right in zip(centers, centers[1:]):
            tint = (0.70, 0.47, 0.33) if row == 5 else (1.0, 0.90, 0.74)
            stone((left + right) / 2, 0, (row + 0.5) * course, right - left - 0.019,
                  0.97 + rng.uniform(-0.045, 0.06), course - 0.014, tint)

    for index in range(11):
        stone((index - 5) * length / 11, 0, 1.46, 0.638, 1.045, 0.13, (1.0, 0.96, 0.86))

    for index in range(6):
        x = (index - 2.5) * 1.28
        stone(x, 0, 1.67, 0.74, 0.94, 0.30, (0.98, 0.91, 0.81))
        stone(x, 0, 1.88, 0.79, 1.01, 0.15, (1.0, 0.98, 0.89))
    return mesh.create("Ford Sandstone", (0.51, 0.35, 0.20))


def build_rocks():
    shapes = ((1.0, 0.72, 0.68), (0.78, 1.0, 0.78), (0.98, 0.86, 0.51), (0.84, 0.78, 0.96))
    rocks = []
    for variant, shape in enumerate(shapes):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)
        bm.verts.index_update()
        mesh = PropMesh(f"FordRock_{variant + 1}")
        uv_by_vertex = []
        seed = Vector((variant * 8.12 + 7.37, 3.43, 1.65))
        for vertex in sorted(bm.verts, key=lambda item: item.index):
            direction = vertex.co.normalized()
            direction = Vector(tuple(math.copysign(abs(value) ** 0.79, value) for value in direction))
            source = direction * 2.2 + seed
            grain = noise.fractal(source, 1.03, 2.19, 3.0)
            strain = 1 + 0.26 * grain + 0.071 * math.sin(direction.z * 16 + direction.x * 3)
            p = Vector(tuple(direction[i] * shape[i] * strain for i in range(3)))
            p.z = max(p.z + 0.13, -0.24)
            color = max(0.55, min(0.99, 0.82 + 0.17 * grain + 0.12 * p.z))
            mesh.vertex(p, (color, color * 0.95, color * 0.85))
            uv_by_vertex.append((math.atan2(direction.y, direction.x) / math.tau + 0.5,
                                 math.asin(max(-1, min(1, direction.z))) / math.pi + 0.5))
        for face in bm.faces:
            indices = [vertex.index for vertex in face.verts]
            uvs = [uv_by_vertex[index] for index in indices]
            if max(u for u, _ in uvs) - min(u for u, _ in uvs) > 0.5:
                uvs = [(u + (u < 0.5), v) for u, v in uvs]
            mesh.face(indices, uvs)
        bm.free()
        rocks.append(mesh.create("Ford Sandstone", (0.51, 0.35, 0.20), smooth=True))
    return rocks


def bark_tube(mesh, points, widths, seed, sides=12):
    nodes = [Vector(point) for point in points]
    start = len(mesh.vertices)
    height = 0
    ring_uv = []
    for ring, (point, radius) in enumerate(zip(nodes, widths)):
        if ring > 0:
            height += (point - nodes[ring - 1]).length
        axis = (nodes[min(ring + 1, len(nodes) - 1)] - nodes[max(0, ring - 1)]).normalized()
        side = axis.cross(Vector((0, 1, 0))).normalized()
        up = axis.cross(side).normalized()
        ring_uv.append(height * 0.79)
        circumference = len(mesh.vertices)
        for corner in range(sides):
            angle = math.tau * corner / sides
            furrow = 1 + 0.16 * math.sin(angle * 3 + height * 3 + seed) + 0.115 * math.sin(angle * 5 - height * 4)
            position = point + (side * math.cos(angle) + up * math.sin(angle)) * (radius * furrow)
            value = 0.68 + 0.30 * min(1.0, point.z / 1.6) + 0.07 * math.sin(angle * 5 + seed)
            mesh.vertex(position, (value, value * 0.96, value * 0.88))
        if ring == 0:
            continue
        previous = circumference - sides
        for corner in range(sides):
            next_corner = (corner + 1) % sides
            u0 = corner / sides + seed * 0.1
            u1 = (corner + 1) / sides + seed * 0.1
            mesh.face((previous + corner, previous + next_corner, circumference + next_corner, circumference + corner),
                      ((u0, ring_uv[-2]), (u1, ring_uv[-2]), (u1, ring_uv[-1]), (u0, ring_uv[-1])))
    assert len(mesh.vertices) - start == len(nodes) * sides


def add_olive_leaves(mesh, center, extent, count, rng, size=1.0):
    for _ in range(count):
        azimuth = rng.uniform(0, math.tau)
        z = rng.uniform(-1, 1)
        xy = math.sqrt(1 - z * z)
        radius = rng.random() ** 0.34
        center_offset = Vector((math.cos(azimuth) * xy * extent[0],
                                math.sin(azimuth) * xy * extent[1], z * extent[2])) * radius
        loc = Vector(center) + center_offset
        yaw = rng.uniform(0, math.tau)
        along = Vector((math.cos(yaw), math.sin(yaw), rng.uniform(-0.65, 0.5))).normalized()
        side = along.cross(Vector((0, 0, 1))).normalized()
        length = rng.uniform(0.106, 0.194) * size
        width = length * rng.uniform(0.135, 0.245)
        tint = rng.uniform(0.50, 1.0) * (0.62 + 0.15 * radius + 0.27 * (z + 1) / 2)
        straw = rng.random() * 0.105
        color = (0.57 * tint + straw + 0.04, 0.60 * tint + 0.068, 0.29 * tint + 0.036)
        base = mesh.vertex(loc - along * length * 0.45, tuple(x * 0.68 for x in color))
        edge_a = mesh.vertex(loc - side * width, color)
        tip = mesh.vertex(loc + along * length * 0.55, color)
        edge_b = mesh.vertex(loc + side * width, color)
        spine = mesh.vertex(loc + Vector((0, 0, 0.014)), tuple(x * 1.08 for x in color))
        uv = ((0.5, 0), (0, 0.47), (0.5, 1), (1, 0.51), (0.5, 0.5))
        indices = (base, edge_a, tip, edge_b, spine)
        for a, b in ((0, 3), (3, 2), (2, 1), (1, 0)):
            mesh.face((indices[a], indices[b], spine), (uv[a], uv[b], uv[4]))


def build_olive():
    bark = PropMesh("FordOlive_Bark")
    leaves = PropMesh("FordOlive_Leaves")
    leaf_lod = PropMesh("FordOlive_LeavesLOD1")
    rng = random.Random(7883)
    lod_rng = random.Random(1276)
    bark_tube(bark, [(0.05, 0, -0.12), (-0.07, 0.02, 0.46), (0.08, 0.14, 0.95),
                     (-0.20, 0.06, 1.43), (-0.12, 0.17, 1.91), (-0.48, 0.07, 2.34)],
              [0.48, 0.34, 0.28, 0.27, 0.21, 0.12], 3, sides=16)
    bark_tube(bark, [(0.2, -0.09, -0.05), (0.43, -0.18, 0.38), (0.18, -0.24, 0.90),
                     (0.39, -0.12, 1.36), (0.74, -0.23, 1.75), (0.78, -0.40, 2.13)],
              [0.29, 0.25, 0.20, 0.17, 0.15, 0.065], 6)
    for i in range(8):
        azimuth = math.tau * (i + rng.uniform(-0.23, 0.23)) / 8
        direction = Vector((math.cos(azimuth), math.sin(azimuth), 0))
        radius = rng.uniform(0.62, 1.13)
        bark_tube(bark, [direction * 0.18 + Vector((0, 0, rng.uniform(0.3, 0.51))),
                         direction * radius * 0.55 + Vector((0, 0, 0.13)),
                         direction * radius + Vector((0, 0, -0.07))],
                  [0.16, 0.09, 0.019], i + 1, sides=9)

    clumps = [
        ((-1.64, -0.38, 2.59), (1.06, 0.83, 0.57)),
        ((-1.49, 0.89, 2.81), (0.86, 0.85, 0.64)),
        ((-0.51, -1.06, 3.01), (0.76, 0.81, 0.57)),
        ((-0.26, 0.17, 3.42), (1.0, 0.86, 0.61)),
        ((0.34, 1.14, 3.03), (0.81, 0.80, 0.52)),
        ((1.03, -0.70, 2.87), (0.97, 0.76, 0.57)),
        ((1.64, 0.17, 2.71), (0.96, 0.81, 0.57)),
        ((0.85, 0.84, 3.29), (0.82, 0.88, 0.53)),
        ((-0.53, 1.69, 2.71), (0.64, 0.69, 0.50)),
        ((0.23, -1.60, 2.52), (0.72, 0.71, 0.54)),
    ]
    for i, (center, extent) in enumerate(clumps):
        end = Vector(center)
        start = Vector((-0.17, 0.10, 1.38)) if end.x < 0 else Vector((0.4, -0.12, 1.47))
        middle = start.lerp(end, 0.63) + Vector((rng.uniform(-0.18, 0.18), rng.uniform(-0.20, 0.20), -0.05))
        fork = end + Vector((0, 0, -0.27))
        bark_tube(bark, [start, start.lerp(middle, 0.53) + Vector((0, 0, 0.14)), middle, fork, end],
                  [0.125, 0.095, 0.076, 0.038, 0.013], i, sides=10)
        for j in range(5):
            angle = j * 2.4
            twig = end + Vector((math.cos(angle) * extent[0] * 0.81, math.sin(angle) * extent[1] * 0.83,
                                 rng.uniform(-0.18, 0.34)))
            bark_tube(bark, [middle.lerp(fork, 0.37), fork.lerp(twig, 0.52), twig],
                      [0.036, 0.021, 0.004], i + j, sides=6)
        add_olive_leaves(leaves, center, extent, rng.randint(510, 770), rng)
        add_olive_leaves(leaf_lod, center, extent, lod_rng.randint(185, 263), lod_rng, size=1.34)

    return [bark.create("Ford Olive Bark", (0.22, 0.15, 0.10), smooth=True),
            leaves.create("Ford Olive Leaves", (0.32, 0.36, 0.15), smooth=True),
            leaf_lod.create("Ford Olive Leaves", (0.32, 0.36, 0.15), smooth=True)]


def export_objects(name, objects):
    bpy.ops.object.select_all(action="DESELECT")
    original = [obj.location.copy() for obj in objects]
    for obj in objects:
        obj.location = (0, 0, 0)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=str(MODELS / name), use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             bake_space_transform=True, add_leaf_bones=False, bake_anim=False, colors_type="LINEAR")
    for obj, location in zip(objects, original):
        obj.location = location


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MODELS.mkdir(parents=True, exist_ok=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0
    wall = build_wall()
    rocks = build_rocks()
    tree = build_olive()
    for obj in tree:
        obj.location.x = -7
    for index, obj in enumerate(rocks):
        obj.location = (index * 2.7 - 4.5, -4.9, 0)
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), compress=True)
    export_objects("FordWall.fbx", [wall])
    export_objects("FordRocks.fbx", rocks)
    export_objects("FordOlive.fbx", tree)


if __name__ == "__main__":
    main()
