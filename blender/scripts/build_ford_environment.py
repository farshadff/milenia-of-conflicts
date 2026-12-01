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

    def vertex(self, position, color=(1.0, 1.0, 1.0), occlusion=1.0):
        self.vertices.append(position)
        self.colors.extend((*color, occlusion))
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
    return [(p[axes[0]] * 0.93 + offset[0], p[axes[1]] * 0.93 + offset[1]) for p in face]


def build_wall():
    bevel = bmesh.new()
    bmesh.ops.create_cube(bevel, size=1)
    bmesh.ops.bevel(bevel, geom=list(bevel.edges), offset=0.081, segments=2, affect="EDGES")
    bevel.verts.index_update()
    bevel.normal_update()
    template = [(v.index, v.co.copy()) for v in bevel.verts]
    template.sort(key=lambda vertex: vertex[0])
    faces = [(tuple(v.index for v in f.verts), f.normal.copy()) for f in bevel.faces]
    bevel.free()
    mesh = PropMesh("FordWall_Masonry")
    rng = random.Random(306)

    def stone(cx, cy, cz, width, depth, height, tint, wear=0.020):
        start = len(mesh.vertices)
        variation = rng.uniform(0.74, 1.03)
        angle = rng.uniform(-0.027, 0.027)
        chip_seed = Vector((rng.random() * 43, rng.random() * 37, rng.random() * 57))
        stretch = [width, depth, height]
        for _, co in template:
            chip = noise.noise_vector(co * 2.45 + chip_seed)
            p = [co[i] * stretch[i] + chip[i] * wear for i in range(3)]
            value = variation * (0.71 + 0.29 * max(0, min(1, (cz + p[2]) / 0.66)))
            bevel_edge = 0.08 * sum(abs(co[i]) > 0.40 for i in range(3))
            weather = (0.95 + bevel_edge + chip.z * 0.12) * value
            mesh.vertex((cx + p[0] - angle * p[2], cy + p[1], cz + p[2] + angle * p[0]),
                        tuple(c * weather for c in tint))
        shift = (rng.random() * 11.0, rng.random() * 7.0)
        for face, normal in faces:
            indices = [start + index for index in face]
            mesh.face(indices, planar_uv([mesh.vertices[index] for index in indices], normal, shift))

    length = 7.2

    def course(center, height, count, depth, palette, step=0, wear=0.020):
        half = length / 2
        span = length / count
        seams = [-half]
        for division in range(1, count):
            seams.append(-half + span * (division + step) + rng.uniform(-0.10, 0.10) * span)
        seams.append(half)
        for left, right in zip(seams, seams[1:]):
            stone((left + right) / 2, rng.uniform(-0.022, 0.022), center + rng.uniform(-0.009, 0.009),
                  right - left - 0.018, depth + rng.uniform(-0.028, 0.052),
                  height - rng.uniform(0.010, 0.018), rng.choice(palette), wear)

    sandstone = ((1.0, 0.86, 0.65), (0.91, 0.74, 0.52), (1.0, 0.95, 0.79), (0.89, 0.83, 0.67))
    trim = ((0.71, 0.36, 0.21), (0.76, 0.41, 0.25), (0.77, 0.44, 0.29))
    cap = ((1.0, 0.97, 0.83), (1.0, 0.92, 0.76), (1.0, 1.0, 0.91))
    base = 0.0
    for row, (rise, count) in enumerate(((0.224, 10), (0.234, 9), (0.231, 10), (0.223, 9), (0.245, 11))):
        course(base + rise * 0.5, rise, count, 1.0 if row == 0 else 0.94,
               sandstone, step=0.26 if row % 2 else -0.07, wear=0.033)
        base += rise
    course(1.201, 0.081, 15, 1.055, trim, step=0.14, wear=0.012)
    course(1.276, 0.075, 19, 0.993, sandstone, step=-0.08, wear=0.017)
    course(1.345, 0.070, 15, 1.062, trim, step=-0.15, wear=0.012)
    course(1.431, 0.128, 12, 1.063, cap, step=0.1, wear=0.022)
    for index in range(6):
        x = (index - 2.5) * 1.28 + rng.uniform(-0.028, 0.028)
        stone(x, 0, 1.548, 0.75, 0.96, 0.128, rng.choice(sandstone))
        for offset in (-0.184, 0.184):
            stone(x + offset, 0, 1.696, 0.35, 0.94, 0.169, rng.choice(sandstone), 0.025)
        for offset in (-0.197, 0.197):
            stone(x + offset, 0, 1.839 + rng.uniform(-0.012, 0.013), 0.387, 1.014,
                  0.132, rng.choice(cap), 0.023)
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
    height = 0.0
    side = Vector((0, 1, 0))
    for ring, (point, radius) in enumerate(zip(nodes, widths)):
        previous_height = height
        if ring > 0:
            height += (point - nodes[ring - 1]).length
        axis = (nodes[min(ring + 1, len(nodes) - 1)] - nodes[max(0, ring - 1)]).normalized()
        side -= axis * axis.dot(side)
        if side.length_squared < 0.001:
            side = axis.cross(Vector((1, 0, 0)))
        side.normalize()
        up = axis.cross(side).normalized()
        circumference = len(mesh.vertices)
        for corner in range(sides):
            angle = math.tau * corner / sides
            twist = angle + height * 0.59 + math.sin(height * 2.8 + seed) * 0.18
            ridge = max(0.0, math.cos(twist * 5 + seed)) ** 2
            furrow = 0.94 + 0.20 * math.sin(twist * 3 + seed) + 0.20 * ridge
            position = point + (side * math.cos(angle) + up * math.sin(angle)) * (radius * furrow)
            value = 0.64 + 0.19 * max(0.0, min(1.0, point.z / 1.2)) + 0.19 * ridge
            mesh.vertex(position, (value, value * 0.96, value * 0.90))
        if ring == 0:
            continue
        previous = circumference - sides
        for corner in range(sides):
            next_corner = (corner + 1) % sides
            u0 = corner / sides + seed * 0.1 - height * 0.064
            u1 = u0 + 1.0 / sides
            previous_twist = (height - previous_height) * 0.064
            mesh.face((previous + corner, previous + next_corner, circumference + next_corner, circumference + corner),
                      ((u0 + previous_twist, previous_height * 0.91),
                       (u1 + previous_twist, previous_height * 0.91),
                       (u1, height * 0.91), (u0, height * 0.91)))


def olive_leaf(mesh, start, along, cross, length, width, tint, occlusion, folded):
    mid = start + along * length * 0.53
    tip = start + along * length + Vector((0, 0, -length * 0.14))
    vertices = (
        mesh.vertex(start, tint, occlusion),
        mesh.vertex(mid - cross * width, tint, occlusion),
        mesh.vertex(tip, tint, occlusion),
        mesh.vertex(mid + cross * width, tint, occlusion),
    )
    uv = ((0.5, 0.34), (0, 0.61), (0.5, 1), (1, 0.61))
    if folded:
        spine = mesh.vertex(mid + along.cross(cross) * (length * 0.085), tint, occlusion)
        for a, b in ((0, 3), (3, 2), (2, 1), (1, 0)):
            mesh.face((vertices[a], vertices[b], spine), (uv[a], uv[b], (0.5, 0.64)))
    else:
        mesh.face(vertices, uv)


def olive_fruit(mesh, center, rng):
    pigment = rng.choice(((0.145, 0.173, 0.044), (0.082, 0.070, 0.047), (0.202, 0.221, 0.064)))
    radius = rng.uniform(0.018, 0.024)
    start = len(mesh.vertices)
    mesh.vertex(center - Vector((0, 0, radius * 1.31)), pigment, 0.72)
    for step in range(6):
        angle = math.tau * step / 6
        mesh.vertex(center + Vector((math.cos(angle), math.sin(angle), 0)) * radius, pigment, 0.72)
    mesh.vertex(center + Vector((0, 0, radius * 1.18)), pigment, 0.72)
    for step in range(6):
        current = start + 1 + step
        following = start + 1 + (step + 1) % 6
        uv = ((0.18, 0.64), (0.24, 0.64), (0.20, 0.64))
        mesh.face((start, following, current), uv)
        mesh.face((start + 7, current, following), uv)


def olive_spray(bark, leaves, leaf_lod, root, tip, shade, rng, keep_for_lod):
    along = (tip - root).normalized()
    lateral = Vector((-along.y, along.x, 0)).normalized()
    bend = root.lerp(tip, 0.52) + Vector((0, 0, 0.032))
    bark_tube(bark, (root, bend, tip), (0.009, 0.0055, 0.0025), rng.random() * 9, sides=4)
    shell = Vector((0.42, 0.46, 0.147))
    inner = Vector((0.112, 0.163, 0.053))
    mix = min(1.0, max(0.0, shade * rng.uniform(0.78, 1.17)))
    base = inner.lerp(shell, mix)
    if rng.random() < 0.27:
        base = base.lerp(Vector((0.59, 0.47, 0.139)), 0.42)
    elif rng.random() < 0.32:
        base = base.lerp(Vector((0.34, 0.42, 0.210)), 0.34)
    occlusion = 0.53 + 0.46 * shade

    for pair in range(5):
        place = 0.17 + pair * 0.188
        attachment = root.lerp(tip, place) + Vector((0, 0, math.sin(math.pi * place) * 0.033))
        for sign in (-1, 1):
            leaf_dir = (along * rng.uniform(0.31, 0.78) + lateral * sign
                        + Vector((0, 0, rng.uniform(-0.29, 0.42)))).normalized()
            cross = leaf_dir.cross(Vector((0, 0, 1))).normalized()
            cross = (cross + Vector((0, 0, rng.uniform(-0.75, 0.75)))).normalized()
            length = rng.uniform(0.138, 0.235) * (1.07 - place * 0.23)
            width = length * rng.uniform(0.135, 0.23)
            tint = tuple(base * rng.uniform(0.68, 1.21))
            olive_leaf(leaves, attachment, leaf_dir, cross, length, width, tint, occlusion, True)
            if keep_for_lod and pair % 2 == 0:
                olive_leaf(leaf_lod, attachment, leaf_dir, cross, length * 1.42,
                           width * 1.86, tint, occlusion, False)
    if rng.random() < 0.16:
        olive_fruit(leaves, bend - Vector((0, 0, 0.030)), rng)


def olive_roots(bark, rng, veteran):
    root_count = 11 if veteran else 8
    for index in range(root_count):
        angle = math.tau * (index + rng.uniform(-0.23, 0.23)) / root_count
        direction = Vector((math.cos(angle), math.sin(angle), 0))
        across = Vector((-direction.y, direction.x, 0))
        reach = rng.uniform(0.73, 1.72 if veteran else 1.25)
        kink = rng.uniform(-0.32, 0.32)
        base_width = rng.uniform(0.135, 0.225 if veteran else 0.19)
        positions = [
            direction * 0.13 + Vector((0, 0, rng.uniform(0.40, 0.72))),
            direction * 0.36 + across * kink * 0.45 + Vector((0, 0, 0.28)),
            direction * reach * 0.49 + across * kink + Vector((0, 0, rng.uniform(0.07, 0.18))),
            direction * reach * 0.75 + across * kink * 0.52 + Vector((0, 0, 0.045)),
            direction * reach + across * kink * 0.02 + Vector((0, 0, -0.14)),
        ]
        bark_tube(bark, positions, [base_width * scale for scale in (1, 0.88, 0.66, 0.39, 0.054)],
                  index + 2.1, sides=11)
        if index % 2 == 0:
            end = direction * (reach * 0.95) - across * kink * 1.78 + Vector((0, 0, -0.12))
            middle = positions[2].lerp(end, 0.56) + Vector((0, 0, 0.035))
            bark_tube(bark, [positions[2], middle, end], [base_width * 0.46, 0.052, 0.010], index + 0.7, sides=8)


def build_olive(name, seed, veteran):
    bark = PropMesh(name + "_Bark")
    leaves = PropMesh(name + "_Leaves")
    leaf_lod = PropMesh(name + "_LeavesLOD1")
    rng = random.Random(seed)
    if veteran:
        main = [(0.07, -0.02, -0.31), (0.02, 0.02, 0.15), (-0.27, 0.06, 0.62),
                (-0.41, 0.15, 1.08), (-0.35, 0.24, 1.53), (-0.67, 0.18, 1.94),
                (-1.11, 0.20, 2.24), (-1.38, 0.23, 2.66)]
        fork = [(-0.17, -0.12, -0.15), (0.27, -0.31, 0.44), (0.40, -0.24, 0.93),
                (0.22, -0.04, 1.28), (0.39, 0.12, 1.65), (0.95, 0.23, 1.97),
                (1.21, 0.12, 2.21), (1.52, -0.03, 2.56)]
    else:
        main = [(0.01, 0.06, -0.29), (-0.11, 0.13, 0.27), (-0.13, -0.03, 0.63),
                (-0.29, -0.14, 1.14), (-0.29, -0.42, 1.57), (-0.51, -0.72, 1.96),
                (-0.71, -0.91, 2.41), (-0.97, -0.83, 2.74)]
        fork = [(0.21, 0.01, -0.11), (0.32, 0.07, 0.44), (0.13, 0.31, 0.89),
                (0.39, 0.40, 1.36), (0.72, 0.47, 1.80), (0.93, 0.67, 2.12),
                (1.06, 0.82, 2.38), (0.98, 1.08, 2.72)]
    bark_tube(bark, main, (0.47, 0.38, 0.31, 0.29, 0.27, 0.22, 0.14, 0.052), 4.1, sides=22)
    bark_tube(bark, fork, (0.28, 0.25, 0.21, 0.165, 0.17, 0.141, 0.10, 0.038), 6.4, sides=18)
    for index in range(4):
        rib = []
        for ring, (x, y, z) in enumerate(main[:6]):
            angle = index * math.tau / 4 + ring * 0.47
            radius = (0.28, 0.29, 0.24, 0.22, 0.20, 0.15)[ring]
            rib.append((x + math.cos(angle) * radius, y + math.sin(angle) * radius, z - 0.028))
        bark_tube(bark, rib, (0.15, 0.138, 0.116, 0.083, 0.052, 0.020), index + 2, sides=11)
    olive_roots(bark, rng, veteran)
    clumps = [
        ((-1.81, -0.49, 2.56), (0.91, 0.80, 0.57)),
        ((-1.59, 0.69, 2.99), (0.87, 0.86, 0.70)),
        ((-1.12, -0.99, 3.20), (0.82, 0.80, 0.60)),
        ((-0.68, 0.31, 3.85), (0.96, 0.82, 0.63)),
        ((-0.99, 1.36, 3.26), (0.82, 0.80, 0.56)),
        ((0.62, -1.51, 2.95), (0.89, 0.78, 0.50)),
        ((0.96, -0.78, 3.50), (0.91, 0.85, 0.61)),
        ((1.92, 0.03, 2.87), (0.88, 0.77, 0.54)),
        ((0.91, 0.62, 3.93), (0.87, 0.84, 0.57)),
        ((0.38, 1.54, 3.45), (0.85, 0.75, 0.59)),
        ((-0.98, -1.46, 2.51), (0.76, 0.72, 0.48)),
        ((0.37, -0.25, 3.03), (0.83, 0.93, 0.58)),
        ((1.34, 1.05, 2.90), (0.85, 0.91, 0.57)),
        ((-2.13, 0.58, 2.62), (0.73, 0.74, 0.55)),
    ]
    for index, (center, extent) in enumerate(clumps):
        if not veteran and index in (2, 11, 13):
            continue
        crown = Vector(center)
        if not veteran:
            crown.x = crown.x * 0.78 + 0.32 * crown.y
            crown.y *= 1.09
            crown.z = 0.91 * crown.z + 0.19 * crown.y
        trunk = main if crown.x < 0 else fork
        start = Vector(trunk[3 if index % 3 == 0 else 4])
        branch = crown + Vector((0, 0, -0.29))
        middle = start.lerp(branch, 0.55) + Vector((rng.uniform(-0.20, 0.20), rng.uniform(-0.20, 0.20), 0.08))
        bark_tube(bark, (start, start.lerp(middle, 0.52), middle, branch, crown),
                  (0.133, 0.108, 0.073, 0.035, 0.008), index + 0.1, sides=10)
        phase = rng.uniform(0, math.tau)
        for spoke in range(12):
            tilt = (spoke + 0.5) / 12 * 1.81 - 0.82
            angle = phase + 2.39996 * spoke
            span = math.sqrt(1 - tilt * tilt) * rng.uniform(0.62, 0.99)
            outward = Vector((math.cos(angle) * span, math.sin(angle) * span, tilt))
            reach = Vector(tuple(outward[axis] * extent[axis] for axis in range(3)))
            tip = crown + reach
            origin = branch.lerp(middle, 0.17)
            joint = crown + reach * 0.45 + Vector((0, 0, -0.065))
            bark_tube(bark, (origin, joint, tip), (0.031, 0.017, 0.004), index + spoke + 0.4, sides=6)
            across = Vector((-math.sin(angle), math.cos(angle), 0))
            for twig in range(4):
                sign = 1 if twig % 2 == 0 else -1
                at = 0.22 + 0.24 * twig
                base = joint.lerp(tip, at)
                end = base + (outward * rng.uniform(0.55, 1.01) + across * rng.uniform(0.48, 0.91) * sign
                              + Vector((0, 0, rng.uniform(-0.25, 0.44)))) * rng.uniform(0.30, 0.54)
                shade = min(1.0, 0.49 + tilt * 0.28 + at * 0.26 + rng.uniform(-0.14, 0.18))
                olive_spray(bark, leaves, leaf_lod, base, end, shade, rng, (spoke + twig) % 2 == 0)

    return [bark.create("Ford Olive Bark", (0.22, 0.15, 0.10), smooth=True),
            leaves.create("Ford Olive Leaves", (0.32, 0.36, 0.15), smooth=True),
            leaf_lod.create("Ford Olive Leaves", (0.32, 0.36, 0.15))]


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
    tree = build_olive("FordOlive", 7883, veteran=True)
    wild_tree = build_olive("FordOliveWild", 6047, veteran=False)
    for obj in tree:
        obj.location.x = -7
    for obj in wild_tree:
        obj.location = (6.6, 1.2, 0)
    tree[-1].hide_set(True)
    wild_tree[-1].hide_set(True)
    for index, obj in enumerate(rocks):
        obj.location = (index * 2.7 - 4.5, -4.9, 0)
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), compress=True)
    export_objects("FordWall.fbx", [wall])
    export_objects("FordRocks.fbx", rocks)
    tree[-1].hide_set(False)
    wild_tree[-1].hide_set(False)
    export_objects("FordOlive.fbx", tree)
    export_objects("FordOliveWild.fbx", wild_tree)


if __name__ == "__main__":
    main()
