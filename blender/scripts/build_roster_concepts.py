"""Build detailed, editable static models for the six expanded wiki soldiers.

Run from the project root with:
    blender --background --python blender/scripts/build_roster_concepts.py

Outputs are isolated from the existing river-slice Blender and Unity assets.
"""

import math
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
BLEND_OUT = ROOT / "blender" / "RosterConcepts.blend"
PREVIEW_OUT = ROOT / "blender" / "RosterConcepts_4K.png"
FBX_OUT = ROOT / "blender" / "exports" / "RosterConcepts"
TAU = math.tau


def material(name, color, metallic=0.0, roughness=0.62, texture=0.0):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    shader = nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if texture:
        noise = nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 92
        noise.inputs["Detail"].default_value = 2.4
        noise.inputs["Roughness"].default_value = 0.72
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = texture
        bump.inputs["Distance"].default_value = 0.018 if texture < 0.18 else 0.028
        links.new(noise.outputs["Fac"], bump.inputs["Height"])
        links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def make_palette():
    colors = {
        "skin": ((0.46, 0.245, 0.145), 0.0, 0.55, 0.10),
        "skin_light": ((0.67, 0.39, 0.24), 0.0, 0.54, 0.08),
        "hair": ((0.075, 0.036, 0.022), 0.0, 0.86, 0.16),
        "hair_hi": ((0.18, 0.082, 0.036), 0.0, 0.75, 0.12),
        "linen": ((0.67, 0.59, 0.43), 0.0, 0.88, 0.18),
        "linen_light": ((0.83, 0.75, 0.60), 0.0, 0.90, 0.12),
        "teal": ((0.038, 0.20, 0.17), 0.0, 0.73, 0.19),
        "teal_light": ((0.09, 0.34, 0.28), 0.0, 0.72, 0.14),
        "teal_dark": ((0.018, 0.095, 0.086), 0.0, 0.78, 0.15),
        "red": ((0.38, 0.045, 0.042), 0.0, 0.76, 0.16),
        "red_light": ((0.58, 0.10, 0.07), 0.0, 0.72, 0.13),
        "red_dark": ((0.19, 0.025, 0.032), 0.0, 0.78, 0.18),
        "violet": ((0.32, 0.075, 0.29), 0.0, 0.71, 0.12),
        "leather": ((0.17, 0.074, 0.036), 0.0, 0.74, 0.18),
        "leather_light": ((0.31, 0.16, 0.075), 0.0, 0.73, 0.13),
        "wood": ((0.29, 0.16, 0.072), 0.0, 0.64, 0.14),
        "wood_light": ((0.50, 0.31, 0.13), 0.0, 0.69, 0.12),
        "wicker": ((0.50, 0.34, 0.17), 0.0, 0.79, 0.14),
        "wicker_light": ((0.68, 0.50, 0.28), 0.0, 0.77, 0.11),
        "steel": ((0.29, 0.34, 0.35), 0.78, 0.34, 0.08),
        "steel_light": ((0.59, 0.65, 0.65), 0.82, 0.27, 0.06),
        "steel_dark": ((0.13, 0.17, 0.18), 0.73, 0.42, 0.07),
        "bronze": ((0.42, 0.22, 0.075), 0.72, 0.36, 0.05),
        "gold": ((0.72, 0.47, 0.13), 0.77, 0.28, 0.04),
        "eye_white": ((0.82, 0.72, 0.58), 0.0, 0.43, 0.0),
        "eye_dark": ((0.036, 0.025, 0.015), 0.0, 0.35, 0.0),
        "horse": ((0.075, 0.032, 0.025), 0.0, 0.59, 0.13),
        "horse_light": ((0.15, 0.068, 0.042), 0.0, 0.57, 0.11),
        "hoof": ((0.055, 0.039, 0.03), 0.0, 0.5, 0.06),
        "sand": ((0.18, 0.13, 0.075), 0.0, 0.92, 0.10),
    }
    return {key: material("Roster_" + key, *value) for key, value in colors.items()}


class MeshBatch:
    """Collect repeated small plates or rings into one editable mesh."""

    def __init__(self, ctx, name, mat):
        self.ctx = ctx
        self.name = name
        self.mat = mat
        self.vertices = []
        self.faces = []

    def ellipsoid(self, center, dims, rotation=0.0, segments=12, rings=7):
        cx, cy, cz = center
        dx, dy, dz = dims
        base = len(self.vertices)
        cr, sr = math.cos(rotation), math.sin(rotation)
        for row in range(rings + 1):
            phi = math.pi * row / rings
            z = math.cos(phi) * dz
            radius = math.sin(phi)
            for col in range(segments):
                theta = TAU * col / segments
                x, y = radius * math.cos(theta) * dx, radius * math.sin(theta) * dy
                self.vertices.append((cx + x * cr - y * sr, cy + x * sr + y * cr, cz + z))
        for row in range(rings):
            for col in range(segments):
                a = base + row * segments + col
                b = base + row * segments + (col + 1) % segments
                self.faces.append((a, b, b + segments, a + segments))

    def torus(self, center, tangent, normal, major_radius=0.017, minor_radius=0.003,
              major_steps=8, minor_steps=4):
        center, tangent, normal = Vector(center), Vector(tangent).normalized(), Vector(normal).normalized()
        bitangent = normal.cross(tangent).normalized()
        base = len(self.vertices)
        for a in range(major_steps):
            theta = TAU * a / major_steps
            radial = tangent * math.cos(theta) + bitangent * math.sin(theta)
            ring_center = center + radial * major_radius
            for b in range(minor_steps):
                phi = TAU * b / minor_steps
                point = ring_center + radial * (minor_radius * math.cos(phi)) + normal * (minor_radius * math.sin(phi))
                self.vertices.append(tuple(point))
        for a in range(major_steps):
            for b in range(minor_steps):
                i = base + a * minor_steps + b
                j = base + a * minor_steps + (b + 1) % minor_steps
                k = base + ((a + 1) % major_steps) * minor_steps + (b + 1) % minor_steps
                l = base + ((a + 1) % major_steps) * minor_steps + b
                self.faces.append((i, l, k, j))

    def finish(self):
        if not self.vertices:
            return None
        mesh = bpy.data.meshes.new(self.name + "Mesh")
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.materials.append(self.mat)
        mesh.update()
        obj = bpy.data.objects.new(self.name, mesh)
        self.ctx.collection.objects.link(obj)
        self.ctx.attach(obj)
        for polygon in mesh.polygons:
            polygon.use_smooth = True
        return obj


class Model:
    def __init__(self, name, palette):
        self.name = name
        self.palette = palette
        self.collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(self.collection)
        self.root = bpy.data.objects.new(name + "_Root", None)
        self.collection.objects.link(self.root)
        self.objects = []
        self.batches = {}

    def attach(self, obj):
        if obj.type == "EMPTY":
            return obj
        for col in list(obj.users_collection):
            col.objects.unlink(obj)
        self.collection.objects.link(obj)
        obj.parent = self.root
        obj.matrix_parent_inverse = self.root.matrix_world.inverted()
        self.objects.append(obj)
        return obj

    def batch(self, key, name=None):
        name = name or (self.name + "_" + key)
        token = (key, name)
        if token not in self.batches:
            self.batches[token] = MeshBatch(self, name, self.palette[key])
        return self.batches[token]

    def finish_batches(self):
        for batch in self.batches.values():
            batch.finish()

    def mesh(self, name, verts, faces, key, smooth=False):
        data = bpy.data.meshes.new(name + "Mesh")
        data.from_pydata(verts, [], faces)
        data.materials.append(self.palette[key])
        data.update()
        obj = bpy.data.objects.new(name, data)
        self.collection.objects.link(obj)
        if smooth:
            for face in data.polygons:
                face.use_smooth = True
        return self.attach(obj)

    def ellipsoid(self, name, center, dims, key, segments=28, rings=16, rot=0.0):
        cx, cy, cz = center
        dx, dy, dz = dims
        verts, faces = [], []
        cr, sr = math.cos(rot), math.sin(rot)
        for row in range(rings + 1):
            phi = math.pi * row / rings
            z, radius = math.cos(phi) * dz, math.sin(phi)
            for col in range(segments):
                theta = TAU * col / segments
                x, y = radius * math.cos(theta) * dx, radius * math.sin(theta) * dy
                verts.append((cx + x * cr - y * sr, cy + x * sr + y * cr, cz + z))
        for row in range(rings):
            for col in range(segments):
                a = row * segments + col
                b = row * segments + (col + 1) % segments
                faces.append((a, b, b + segments, a + segments))
        return self.mesh(name, verts, faces, key, True)

    def loft(self, name, rings, key, sides=32, fold=0.0):
        verts, faces = [], []
        for row, (x, y, z, rx, ry) in enumerate(rings):
            for col in range(sides):
                a = TAU * col / sides
                ripple = 1 + fold * (math.sin(a * 7 + row * 0.8) + 0.42 * math.sin(a * 13 - row * 0.5))
                verts.append((x + math.cos(a) * rx * ripple, y + math.sin(a) * ry * ripple, z))
        for row in range(len(rings) - 1):
            for col in range(sides):
                a = row * sides + col
                b = row * sides + (col + 1) % sides
                faces.append((a, b, b + sides, a + sides))
        faces.extend((tuple(reversed(range(sides))), tuple(range((len(rings) - 1) * sides, len(rings) * sides))))
        return self.mesh(name, verts, faces, key, True)

    def tube(self, name, points, radius, key, sides=9, smooth=True, radii=None):
        nodes = [Vector(p) for p in points]
        if len(nodes) < 2:
            return None
        verts, faces = [], []
        radii = radii or [radius] * len(nodes)
        last_u = None
        for i, (point, width) in enumerate(zip(nodes, radii)):
            axis = (nodes[min(i + 1, len(nodes) - 1)] - nodes[max(i - 1, 0)]).normalized()
            ref = Vector((0, 0, 1)) if abs(axis.z) < 0.90 else Vector((0, 1, 0))
            u = axis.cross(ref).normalized()
            if last_u is not None and u.dot(last_u) < 0:
                u.negate()
            v = axis.cross(u).normalized()
            last_u = u
            for side in range(sides):
                a = TAU * side / sides
                verts.append(tuple(point + width * (u * math.cos(a) + v * math.sin(a))))
        for row in range(len(nodes) - 1):
            for side in range(sides):
                a = row * sides + side
                b = row * sides + (side + 1) % sides
                faces.append((a, b, b + sides, a + sides))
        faces.extend((tuple(reversed(range(sides))), tuple(range((len(nodes) - 1) * sides, len(nodes) * sides))))
        return self.mesh(name, verts, faces, key, smooth)

    def link(self, name, a, b, radius, key, sides=16):
        direction = Vector(b) - Vector(a)
        return self.tube(name, [a, b], radius, key, sides=sides)

    def curve(self, name, points, radius, key, sides=8, steps=8):
        if len(points) < 2:
            return None
        # Interpolate a light Catmull-Rom path for cord, piping and embroidery.
        source = [Vector(p) for p in points]
        samples = []
        for index in range(len(source) - 1):
            p0 = source[max(0, index - 1)]
            p1, p2 = source[index], source[index + 1]
            p3 = source[min(len(source) - 1, index + 2)]
            count = steps if index < len(source) - 2 else steps + 1
            for j in range(count):
                t = j / steps
                v = 0.5 * ((2 * p1) + (-p0 + p2) * t
                           + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t
                           + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t)
                samples.append(tuple(v))
        samples.append(tuple(source[-1]))
        return self.tube(name, samples, radius, key, sides=sides)

    def cylinder(self, name, center, radius, depth, key, vertices=24, rot=(0, 0, 0)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=center)
        obj = bpy.context.object
        obj.name = name
        obj.rotation_euler = rot
        obj.data.materials.append(self.palette[key])
        for face in obj.data.polygons:
            face.use_smooth = len(face.vertices) <= 4
        return self.attach(obj)

    def cube(self, name, center, dims, key, bevel=0.015):
        bpy.ops.mesh.primitive_cube_add(size=1, location=center)
        obj = bpy.context.object
        obj.name = name
        obj.dimensions = dims
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        if bevel:
            mod = obj.modifiers.new("Soft hand-worn edges", "BEVEL")
            mod.width = bevel
            mod.segments = 3
            normal = obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
            normal.keep_sharp = True
        obj.data.materials.append(self.palette[key])
        return self.attach(obj)

    def orient_root(self, loc):
        self.root.location = loc


def oval_path(cx, cy, cz, rx, rz, count=40, front_offset=0.0):
    return [(cx + rx * math.cos(i * TAU / count), cy + front_offset,
             cz + rz * math.sin(i * TAU / count)) for i in range(count + 1)]


def face(ctx, head_z, beard=True, hair=True):
    p = ctx.palette
    ctx.ellipsoid("Face", (0, -0.018, head_z), (0.16, 0.15, 0.213), "skin", 32, 20)
    ctx.ellipsoid("Neck", (0, 0.012, head_z - 0.215), (0.082, 0.083, 0.11), "skin")
    for side in (-1, 1):
        ctx.ellipsoid("Ear", (side * 0.157, -0.006, head_z + 0.005), (0.041, 0.034, 0.067), "skin_light", 18, 10)
        ctx.ellipsoid("Eye sclera", (side * 0.061, -0.153, head_z + 0.016), (0.028, 0.015, 0.016), "eye_white", 16, 10)
        ctx.ellipsoid("Iris", (side * 0.061, -0.168, head_z + 0.015), (0.009, 0.005, 0.010), "hair", 12, 8)
        ctx.curve("Arched brow", [(side * 0.031, -0.156, head_z + 0.048),
                                  (side * 0.060, -0.169, head_z + 0.061),
                                  (side * 0.093, -0.151, head_z + 0.048)], 0.012, "hair", 7, 5)
    ctx.ellipsoid("Nose bridge", (0, -0.166, head_z - 0.006), (0.026, 0.035, 0.057), "skin_light", 18, 10)
    ctx.ellipsoid("Nose tip", (0, -0.188, head_z - 0.045), (0.033, 0.026, 0.022), "skin_light", 16, 8)
    ctx.curve("Mouth", [(-0.045, -0.166, head_z - 0.082), (0, -0.18, head_z - 0.086),
                         (0.045, -0.166, head_z - 0.082)], 0.0055, "hair", 6, 4)
    if beard:
        ctx.ellipsoid("Beard", (0, -0.108, head_z - 0.125), (0.116, 0.059, 0.105), "hair", 24, 14)
        for side in (-1, 1):
            ctx.curve("Mustache curl", [(0, -0.168, head_z - 0.074),
                                         (side * 0.045, -0.165, head_z - 0.065),
                                         (side * 0.081, -0.147, head_z - 0.085)], 0.019, "hair_hi", 7, 5)
        for i in range(5):
            x = (i - 2) * 0.035
            ctx.curve("Beard strand", [(x, -0.153, head_z - 0.13), (x * 0.82, -0.158, head_z - 0.18),
                                        (x * 0.45, -0.135, head_z - 0.215)], 0.004, "hair_hi", 5, 3)
    if hair:
        ctx.ellipsoid("Hair behind head", (0, 0.075, head_z + 0.015), (0.174, 0.102, 0.19), "hair", 24, 14)
        for side in (-1, 1):
            for i in range(3):
                x = side * (0.145 + i * 0.012)
                ctx.curve("Wavy temple lock", [(x, 0.005, head_z + 0.12 - i * 0.024),
                                                (x * 1.08, -0.003, head_z + 0.02 - i * 0.016),
                                                (x * 0.84, 0.008, head_z - 0.08 - i * 0.02)],
                          0.014, "hair_hi" if i == 1 else "hair", 6, 5)


def cap(ctx, head_z, metal=False, conical=False):
    p = ctx.palette
    shell_key = "steel" if metal else "teal_dark"
    if conical:
        ctx.loft("Pointed helmet shell", [
            (0, 0, head_z + 0.055, 0.197, 0.19), (0, 0, head_z + 0.13, 0.19, 0.18),
            (0, 0.005, head_z + 0.25, 0.13, 0.13), (0, 0.018, head_z + 0.33, 0.018, 0.02)],
            shell_key, sides=36)
    else:
        ctx.ellipsoid("Helmet crown", (0, 0.0, head_z + 0.16), (0.205, 0.20, 0.145), shell_key, 32, 16)
    band = "bronze" if metal else "leather_light"
    ctx.curve("Helmet brow rim", oval_path(0, -0.035, head_z + 0.065, 0.204, 0.035, 48), 0.016, band, 8, 2)
    ctx.curve("Helmet crown seam", [(0, -0.177, head_z + 0.07), (0, -0.14, head_z + 0.22),
                                    (0, 0.005, head_z + 0.30)], 0.009, "steel_light" if metal else "teal_light", 7, 5)
    for side in (-1, 1):
        ctx.ellipsoid("Helmet cheek guard", (side * 0.171, -0.055, head_z - 0.03),
                      (0.048, 0.035, 0.15), "bronze" if metal else "leather", 20, 12)
        for rivet in range(3):
            ctx.ellipsoid("Helmet rivet", (side * 0.192, -0.078, head_z + 0.018 - rivet * 0.045),
                          (0.009, 0.007, 0.009), "gold", 10, 6)
    for i in range(11):
        a = math.pi * i / 10
        ctx.ellipsoid("Brow rivet", (0.188 * math.cos(a), -0.10, head_z + 0.065 + 0.032 * math.sin(a)),
                      (0.008, 0.007, 0.008), "gold" if metal else "bronze", 10, 6)


def fabric_cape(ctx, base_z=1.39, hem_z=0.73, key="red_dark", accent="gold", sweep=0.04):
    verts, faces = [], []
    rows, cols = 11, 12
    for row in range(rows + 1):
        t = row / rows
        z = base_z * (1 - t) + hem_z * t
        width = 0.24 + 0.20 * t
        for col in range(cols + 1):
            u = col / cols * 2 - 1
            x = u * width * (1 - 0.12 * t)
            y = 0.13 + 0.036 * math.sin(u * 18 + t * 2.1) + 0.017 * math.sin(u * 31 - t * 3)
            y += sweep * t * u
            zz = z + (0.028 * math.cos(u * math.pi) * t if row == rows else 0)
            verts.append((x, y, zz))
    for row in range(rows):
        for col in range(cols):
            a = row * (cols + 1) + col
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
    ctx.mesh("Hand-folded mantle", verts, faces, key, True)
    ctx.curve("Mantle hem piping", [(x, 0.13 + 0.036 * math.sin(x * 46), hem_z + 0.015) for x in [-0.40, -0.30, -0.20, 0, .2, .3, .4]],
              0.011, accent, 6, 4)
    for i in range(5):
        x = (i - 2) * 0.065
        ctx.curve("Mantle embroidered hem", [(x - 0.025, -0.005, hem_z + 0.048),
                                              (x, -0.004, hem_z + 0.024),
                                              (x + 0.025, -0.005, hem_z + 0.048)], 0.004, accent, 5, 3)


def tunic_trim(ctx, key, z=0.80, width=0.205, depth=0.14):
    ctx.curve("Woven tunic hem", oval_path(0, 0.0, z, width, 0.025, 48), 0.009, key, 7, 2)
    for side in (-1, 1):
        for i in range(4):
            zz = z + 0.025 + i * 0.018
            ctx.curve("Tunic hem stitch", [(side * (width - .012), -0.012, zz),
                                           (side * (width - .045), -0.012, zz + .014),
                                           (side * (width - .078), -0.012, zz)], 0.0035, key, 5, 3)


def belt_and_straps(ctx, key="leather", buckle="gold", xscale=0.20):
    ctx.curve("Waist belt", oval_path(0, 0, 0.971, xscale, 0.14, 48), 0.028, key, 8, 2)
    ctx.cube("Rectangular belt buckle", (0, -0.153, 0.972), (0.105, 0.030, 0.081), buckle, 0.012)
    ctx.cube("Buckle tongue", (0, -0.174, 0.972), (0.060, 0.012, 0.010), key, 0.003)
    for side in (-1, 1):
        ctx.curve("Cross-body leather strap", [(side * 0.17, -0.13, 1.00), (side * 0.11, -0.16, 1.14),
                                               (side * 0.02, -0.165, 1.31), (-side * 0.14, -0.13, 1.48)],
                  0.022, key, 8, 5)
    ctx.ellipsoid("Strap buckle", (0.04, -0.19, 1.34), (0.046, 0.015, 0.035), buckle, 16, 10)


def boots_and_legs(ctx, tunic_key, leather_key="leather"):
    p = ctx.palette
    for side in (-1, 1):
        x = side * 0.12
        ctx.ellipsoid("Linen trouser leg", (x, 0.012, 0.58), (0.102, 0.115, 0.32), "linen", 22, 14)
        ctx.ellipsoid("Knee", (x, 0.006, 0.39), (0.079, 0.09, 0.095), "linen", 18, 10)
        ctx.loft("Riding boot", [(x, -0.004, 0.09, .074, .09), (x, 0, .19, .071, .075),
                                  (x, .005, .36, .082, .085), (x, .01, .43, .073, .07)],
                 leather_key, sides=18, fold=.025)
        ctx.ellipsoid("Boot toe", (x, -0.072, .063), (.082, .145, .055), leather_key, 20, 12)
        ctx.ellipsoid("Thick boot sole", (x, -0.068, .030), (.084, .15, .022), "hoof", 20, 8)
        for wrap in range(4):
            z = .20 + wrap * .048
            ctx.curve("Boot cross-lacing", [(x - .053, -.070, z), (x, -.097, z + .019),
                                            (x + .053, -.070, z)], .006, "leather_light", 5, 3)


def arms_and_hands(ctx, left_hand=(-0.44, -0.30, 1.05), right_hand=(0.53, -0.27, 1.32),
                   cloth="teal", skin="skin", shoulder_z=1.40):
    for side, hand in ((-1, left_hand), (1, right_hand)):
        shoulder = (side * .217, 0.0, shoulder_z)
        elbow_z = min(shoulder_z - .12, max(shoulder_z - .30, (shoulder_z + hand[2]) * .5))
        elbow = (side * .34, -0.02, elbow_z)
        ctx.ellipsoid("Upper sleeve", ((shoulder[0] + elbow[0]) / 2, -0.002, (shoulder[2] + elbow[2]) / 2),
                      (.105, .119, .18), cloth, 24, 14, rot=side * -.16)
        ctx.link("Forearm", elbow, hand, .070, skin, 16)
        ctx.ellipsoid("Palm", (hand[0], hand[1] - .006, hand[2]), (.067, .055, .073), skin, 18, 12)
        for finger in range(4):
            fx = hand[0] + (finger - 1.5) * .023
            ctx.curve("Finger", [(fx, hand[1] - .045, hand[2] - .012),
                                 (fx, hand[1] - .053, hand[2] - .043)], .010, skin, 6, 3)
        ctx.curve("Wrist cuff", [(elbow[0], elbow[1] - .012, elbow[2] + .055),
                                 (elbow[0] * .75 + hand[0] * .25, (elbow[1] + hand[1]) / 2 - .012,
                                  elbow[2] * .75 + hand[2] * .25)], .078, "leather", 10, 3)


def torso(ctx, tunic, armour=None, head_z=1.665, scales=False, mail=False):
    ctx.loft("Long field tunic", [(0, .005, .785, .226, .15), (0, .006, .83, .233, .15),
                                   (0, .006, 1.00, .195, .14), (0, .0, 1.18, .201, .145),
                                   (0, .005, 1.38, .234, .151), (0, .005, 1.46, .186, .128)],
             tunic, sides=40, fold=.048)
    if armour == "scale":
        ctx.loft("Leather-backed scale cuirass", [(0, .0, 1.10, .184, .134), (0, .0, 1.20, .205, .146),
                                                 (0, .0, 1.38, .232, .153), (0, .006, 1.47, .19, .127)],
                 "leather", sides=36)
        batch = ctx.batch("bronze", "Sasanian_lamellar_scales")
        for row in range(6):
            z = 1.17 + row * .052
            rx, ry = (.191, .143) if row < 4 else (.22, .15)
            count = 22
            for col in range(count):
                a = TAU * (col + .5 * (row % 2)) / count
                x, y = (rx + .008) * math.cos(a), .004 + (ry + .006) * math.sin(a)
                batch.ellipsoid((x, y, z), (.034, .012, .034), rotation=a - math.pi / 2)
    elif armour == "mail" or mail:
        ctx.loft("Ring-mail hauberk", [(0, .0, 1.00, .192, .143), (0, .0, 1.12, .205, .151),
                                      (0, .0, 1.39, .232, .158), (0, .0, 1.48, .199, .13)],
                 "steel_dark", sides=40)
        chain = ctx.batch("steel_light", "Hand linked chain mail")
        for row in range(9):
            z = 1.035 + row * .047
            rx = .196 + .026 * math.sin((z - 1.0) / .48 * math.pi)
            ry = .147 + .014 * math.sin((z - 1.0) / .48 * math.pi)
            for col in range(34):
                a = TAU * (col + .5 * (row % 2)) / 34
                normal = Vector((math.cos(a), math.sin(a), 0)).normalized()
                tangent = Vector((-math.sin(a), math.cos(a), 0)).normalized()
                center = ((rx + .003) * math.cos(a), .002 + (ry + .003) * math.sin(a), z)
                chain.torus(center, (0, 0, 1), normal, .0135, .0025, 8, 4)
    elif armour == "brigandine":
        ctx.loft("Riveted leather jack", [(0, 0, 1.04, .185, .135), (0, 0, 1.17, .207, .148),
                                          (0, 0, 1.41, .225, .153), (0, 0, 1.47, .186, .128)],
                 "leather", sides=36)
        plates = ctx.batch("steel", "Riveted iron panels")
        for row in range(5):
            z = 1.10 + row * .061
            rx, ry = .20 + .025 * math.sin(row / 5 * math.pi), .15
            for col in range(14):
                a = TAU * (col + .5 * (row % 2)) / 14
                plates.ellipsoid(((rx + .006) * math.cos(a), (ry + .007) * math.sin(a), z),
                                 (.045, .014, .032), rotation=a - math.pi / 2)
        for side in (-1, 1):
            for row in range(5):
                for col in range(5):
                    ctx.ellipsoid("Small cuirass rivet", (side * (.14 + col * .015), -.16, 1.12 + row * .063),
                                  (.006, .005, .006), "gold", 8, 6)
    else:
        # Fine stitched quilting shows as a restrained diamond pattern on cloth.
        if tunic in ("teal", "red"):
            for row in range(4):
                z = 1.10 + row * .065
                ctx.curve("Quilt stitch", [(-.15, -.136, z), (-.075, -.152, z + .045),
                                           (0, -.155, z), (.075, -.152, z + .045), (.15, -.136, z)],
                          .0028, "linen_light" if tunic == "teal" else "red_light", 4, 4)
    # Shoulder and collar details.
    ctx.curve("Collar braid", oval_path(0, -.005, 1.437, .18, .028, 40, -.124), .010,
              "gold" if tunic == "teal" else "bronze", 6, 2)
    for side in (-1, 1):
        ctx.ellipsoid("Shoulder guard", (side * .234, -.015, 1.427), (.105, .138, .084),
                      "bronze" if tunic == "teal" else "steel", 20, 12)


def medallion(ctx, center, radius=.061, key="gold"):
    ctx.ellipsoid("Cloak clasp", center, (radius, .018, radius), key, 20, 12)
    ctx.ellipsoid("Clasp inset", (center[0], center[1] - .017, center[2]), (radius * .60, .008, radius * .60),
                  "bronze", 16, 10)
    for spoke in range(8):
        a = spoke * TAU / 8
        ctx.curve("Clasp sun ray", [(center[0] + .013 * math.cos(a), center[1] - .025, center[2] + .013 * math.sin(a)),
                                    (center[0] + .043 * math.cos(a), center[1] - .025, center[2] + .043 * math.sin(a))],
                  .0038, key, 5, 2)


def spear(ctx, x=.55, y=-.255, bottom=.035, top=2.40, wood="wood", lance=False):
    ctx.link("Ash spear shaft", (x, y, bottom), (x, y, top - .20), .022 if not lance else .029, wood, 12)
    ctx.link("Spear butt ferrule", (x, y, bottom + .015), (x, y, bottom + .105), .032, "bronze", 14)
    ctx.link("Socket ferrule", (x, y, top - .28), (x, y, top - .18), .035, "bronze", 14)
    ctx.loft("Forged leaf spearhead", [(x, y, top - .20, .025, .019), (x, y, top - .105, .057, .014),
                                      (x, y, top - .02, .035, .009), (x, y, top, .0, .0)],
             "steel_light", sides=8)
    ctx.curve("Blade central ridge", [(x, y - .018, top - .20), (x, y - .016, top - .09), (x, y - .008, top - .012)],
              .005, "steel", 5, 4)
    for band in range(4):
        z = top - .31 + band * .023
        ctx.curve("Spear grip wrap", [(x - .022, y - .02, z), (x + .022, y - .02, z + .012)],
                  .0045, "leather_light", 5, 2)


def sword(ctx, x=-.25, z=.80, key="steel_light"):
    ctx.loft("Long spatha blade", [(x, -.21, z, .046, .012), (x, -.21, z + .40, .039, .011),
                                   (x, -.21, z + .68, .0, .006)], key, sides=8)
    ctx.link("Sword cross guard", (x - .11, -.215, z + .02), (x + .11, -.215, z + .02), .017, "bronze", 10)
    ctx.link("Leather sword grip", (x, -.21, z + .04), (x, -.21, z + .17), .025, "leather", 10)
    ctx.ellipsoid("Pommel", (x, -.21, z + .185), (.034, .03, .03), "gold", 14, 8)


def oval_shield(ctx, center=(-.58, -.36, 1.07), width=.36, height=.54, base="red", emblem="roman"):
    x, y, z = center
    # Convex backing, layered painted face, rolled rim and broad reinforcing straps.
    ctx.ellipsoid("Shield wooden core", center, (width + .035, .115, height + .035), "wood", 32, 20)
    ctx.ellipsoid("Painted shield face", (x, y - .035, z), (width, .087, height), base, 32, 20)
    ctx.curve("Shield rolled rim", oval_path(x, y - .015, z, width + .012, height + .014, 48), .020, "bronze", 9, 2)
    ctx.curve("Shield inner pinstripe", oval_path(x, y - .092, z, width - .032, height - .035, 48), .0065,
              "gold" if base == "red" else "linen_light", 6, 2)
    ctx.ellipsoid("Shield boss", (x, y - .135, z), (.095, .044, .105), "bronze", 24, 14)
    ctx.ellipsoid("Shield boss highlight", (x, y - .174, z), (.054, .014, .060), "steel_light", 18, 10)
    if emblem == "roman":
        for side in (-1, 1):
            ctx.curve("Painted wing emblem", [(x + side * .18, y - .123, z + .16),
                                               (x + side * .12, y - .13, z + .22),
                                               (x + side * .05, y - .128, z + .15),
                                               (x + side * .02, y - .126, z + .07)], .012, "gold", 7, 5)
        for i in range(5):
            ctx.ellipsoid("Shield boss rivet", (x + .075 * math.cos(TAU * i / 5), y - .166,
                                                 z + .08 * math.sin(TAU * i / 5)),
                          (.010, .006, .010), "gold", 10, 6)
    elif emblem == "blue-mark":
        ctx.curve("Painted shield mark", [(x - .045, y - .128, z - .13), (x, y - .133, z + .04),
                                          (x + .045, y - .128, z + .15)], .022, "teal_light", 7, 5)
    for side in (-1, 1):
        for i in range(3):
            zz = z - height * .67 + i * height * .66
            ctx.ellipsoid("Shield rim nail", (x + side * (width + .003), y - .05, zz),
                          (.010, .009, .010), "gold", 10, 6)


def wicker_shield(ctx, center=(-.58, -.36, 1.00), width=.38, height=.80, rawhide=False):
    x, y, z = center
    back_key = "leather_light" if rawhide else "wood"
    face_key = "linen" if rawhide else "wicker"
    ctx.ellipsoid("Wicker shield core", center, (width, .072, height), back_key, 32, 20)
    ctx.ellipsoid("Woven shield face", (x, y - .035, z), (width - .02, .052, height - .02), face_key, 32, 18)
    ctx.curve("Rawhide bound edge", oval_path(x, y - .035, z, width, height, 64), .026, "leather_light", 10, 2)
    # Vertical willow warps and alternating crossing wefts follow the curved shield face.
    for col in range(-5, 6):
        u = col / 5.5
        edge = math.sqrt(max(.03, 1 - u * u))
        pts = []
        for step in range(13):
            v = -1 + step / 6
            pts.append((x + u * (width - .028), y - .092 - .025 * math.sin(v * math.pi / 2) * edge,
                        z + v * height * edge * .48))
        ctx.curve("Woven willow warp", pts, .0085, "wicker_light" if col % 2 else "wood_light", 6, 3)
    for row in range(-8, 9):
        v = row / 9
        edge = math.sqrt(max(.03, 1 - v * v))
        pts = []
        for step in range(15):
            u = -1 + step / 7
            pts.append((x + u * width * edge * .96, y - .096 - .023 * math.sin(u * math.pi / 2) * edge,
                        z + v * (height - .04)))
        ctx.curve("Woven willow weft", pts, .009 if row % 2 else .010, "wicker" if row % 2 else "wicker_light", 6, 3)
    for side in (-1, 1):
        for row in range(7):
            zz = z - height * .42 + row * height * .14
            ctx.curve("Shield edge binding", [(x + side * (width * .92), y - .115, zz - .028),
                                              (x + side * (width * 1.03), y - .126, zz),
                                              (x + side * (width * .92), y - .115, zz + .028)],
                      .010, "leather", 6, 3)
    if rawhide:
        ctx.curve("Sasanian lily shield mark", [(x - .045, y - .141, z - .02), (x - .04, y - .145, z + .095),
                                                (x, y - .15, z + .17), (x + .04, y - .145, z + .095),
                                                (x + .045, y - .141, z - .02)], .014, "teal", 6, 4)
        ctx.curve("Shield paint stem", [(x, y - .15, z - .09), (x, y - .151, z + .11)], .010, "teal", 6, 4)


def bow_and_quiver(ctx, center=(.62, -.31, 1.05), recurved=True, violet_tie=False, count=8):
    x, y, z = center
    sign = 1 if x >= 0 else -1
    outline = [(x, y, z - .70), (x + sign * .12, y, z - .56), (x + sign * .28, y, z - .25),
               (x + sign * .30, y, z + .05), (x + sign * .25, y, z + .35),
               (x + sign * .13, y, z + .61), (x, y, z + .70)]
    if not recurved:
        outline = [(x - sign * .06, y, z - .70), (x - sign * .01, y, z - .51),
                   (x + sign * .10, y, z - .19), (x + sign * .12, y, z + .10),
                   (x + sign * .06, y, z + .44), (x - sign * .04, y, z + .70)]
    ctx.curve("Reflex bow stave", outline, .027, "wood_light", 9, 7)
    ctx.curve("Taut bowstring", [outline[0], (x + sign * .035, y - .012, z), outline[-1]], .0035, "linen_light", 5, 7)
    ctx.curve("Wrapped bow grip", [(x + sign * .286, y - .025, z - .10), (x + sign * .309, y - .03, z),
                                  (x + sign * .283, y - .025, z + .10)], .042, "leather", 9, 4)
    for end in (outline[0], outline[-1]):
        ctx.curve("Bow nock binding", [(end[0] - .03, y - .018, end[2]),
                                       (end[0] + .03, y - .018, end[2])], .007, "gold", 5, 3)
    if violet_tie:
        ctx.curve("Violet wind ribbon", [(x + .03, y - .04, z - .12), (x + .10, y - .04, z - .22),
                                         (x + .12, y - .03, z - .42), (x + .17, y - .02, z - .56)],
                  .013, "violet", 6, 5)
        ctx.curve("Ribbon tail", [(x + .02, y - .04, z - .12), (x - .04, y - .04, z - .28),
                                  (x - .03, y - .03, z - .48)], .009, "violet", 6, 5)
    # Slanted leather quiver and individual arrow shafts on the back.
    qx, qy, qz = -0.18, .12, 1.49
    ctx.ellipsoid("Arrow quiver body", (qx, qy, qz), (.13, .12, .27), "leather", 24, 14, rot=-.20)
    ctx.curve("Quiver mouth rim", oval_path(qx, qy - .01, qz + .24, .132, .035, 32), .013, "bronze", 7, 2)
    ctx.curve("Quiver lower binding", oval_path(qx, qy - .01, qz - .17, .115, .024, 32), .010, "leather_light", 6, 2)
    for idx in range(count):
        ax = qx - .09 + idx * .025
        az = qz + .30 + .03 * math.sin(idx * 1.3)
        ctx.link("Arrow shaft", (ax, qy - .01, az - .22), (ax + .025, qy - .01, az + .23), .006, "wood_light", 6)
        ctx.loft("Arrowhead", [(ax + .025, qy - .01, az + .23, .003, .003),
                               (ax + .025, qy - .01, az + .29, .016, .006)], "steel_light", sides=6)
        for side in (-1, 1):
            ctx.curve("Arrow feather", [(ax, qy - .012, az - .20), (ax + side * .025, qy - .012, az - .13),
                                         (ax + .015, qy - .012, az - .06)], .0065,
                      "linen_light" if idx % 2 else "red", 5, 4)


def spear_pommel_shield_pose(ctx, shield="wicker", tunic="teal", shield_size="standard"):
    arms_and_hands(ctx, left_hand=(-.42, -.28, 1.12), right_hand=(.54, -.23, 1.33), cloth=tunic)
    spear(ctx)
    if shield == "wicker":
        wicker_shield(ctx, (-.60, -.38, 1.04), .36, .67, rawhide=False)
    elif shield == "rawhide":
        wicker_shield(ctx, (-.60, -.38, 1.04), .43, .83, rawhide=True)
    elif shield == "roman":
        oval_shield(ctx, (-.60, -.39, 1.04), .34, .53, base="red", emblem="roman")
    elif shield == "compact":
        oval_shield(ctx, (-.56, -.39, 1.07), .27, .31, base="red_dark", emblem="blue-mark")


def weave_tunic_motifs(ctx, key="gold"):
    for row in range(3):
        z = .83 + row * .027
        for i in range(7):
            x = -.17 + i * .056
            ctx.curve("Repeated tunic rosette", [(x - .014, -.145, z), (x, -.155, z + .013),
                                                 (x + .014, -.145, z)], .0038, key, 5, 3)


def build_bahram(palette):
    ctx = Model("Bahram_Foot_Archer", palette)
    boots_and_legs(ctx, "teal")
    torso(ctx, "teal", armour=None)
    tunic_trim(ctx, "gold")
    weave_tunic_motifs(ctx, "gold")
    belt_and_straps(ctx, "leather", "bronze")
    fabric_cape(ctx, 1.38, .76, "teal_dark", "gold", -.06)
    medallion(ctx, (0, -.176, 1.415), .06, "gold")
    face(ctx, 1.665, beard=True, hair=True)
    # Soft wrapped cap with visible crossed cloth bands.
    ctx.ellipsoid("Wool field cap", (0, -.005, 1.865), (.19, .19, .105), "red_dark", 28, 14)
    ctx.curve("Cap folded band", oval_path(0, -.015, 1.84, .184, .05, 40, -.045), .018, "red", 7, 2)
    ctx.curve("Cap seam", [(0, -.185, 1.83), (0, -.15, 1.91), (0, -.02, 1.97)], .008, "leather_light", 6, 5)
    # Archer's draw pose; large woven pavise and distinctive reflex bow.
    arms_and_hands(ctx, left_hand=(-.39, -.28, 1.17), right_hand=(.15, -.36, 1.25), cloth="teal")
    wicker_shield(ctx, (-.59, -.38, 1.08), .40, .84, rawhide=False)
    bow_and_quiver(ctx, (.63, -.30, 1.10), True, True, 9)
    ctx.curve("Nocked arrow", [(0.20, -.39, 1.27), (.41, -.37, 1.33), (.80, -.30, 1.38)], .008, "wood_light", 6, 5)
    ctx.loft("Arrow point", [(.80, -.30, 1.38, .004, .004), (.875, -.30, 1.40, .018, .008)], "steel_light", sides=6)
    for i in range(5):
        ctx.curve("Quilted sleeve crease", [(.22 + i * .023, -.105, 1.34), (.34 + i * .018, -.125, 1.30),
                                            (.43 + i * .016, -.10, 1.25)], .0036, "teal_light", 5, 4)
    ctx.finish_batches()
    return ctx


def build_piroz(palette):
    ctx = Model("Piroz_Shielded_Footman", palette)
    boots_and_legs(ctx, "teal")
    torso(ctx, "teal", armour="scale")
    tunic_trim(ctx, "gold")
    weave_tunic_motifs(ctx, "gold")
    belt_and_straps(ctx, "leather", "gold")
    face(ctx, 1.665, beard=True, hair=True)
    cap(ctx, 1.665, metal=True, conical=True)
    fabric_cape(ctx, 1.40, .77, "teal_dark", "gold", .035)
    medallion(ctx, (0, -.177, 1.415), .057, "gold")
    spear_pommel_shield_pose(ctx, "wicker", "teal")
    for side in (-1, 1):
        for i in range(4):
            ctx.curve("Bracer stitch", [(side * .38, -.09, .98 + i * .025),
                                        (side * .43, -.11, 1.00 + i * .025)], .0045, "leather_light", 5, 3)
    ctx.finish_batches()
    return ctx


def build_lucius(palette):
    ctx = Model("Lucius_Roman_Field_Spearman", palette)
    boots_and_legs(ctx, "red")
    torso(ctx, "red", armour="mail")
    tunic_trim(ctx, "gold")
    belt_and_straps(ctx, "leather", "gold")
    face(ctx, 1.665, beard=False, hair=True)
    cap(ctx, 1.665, metal=True, conical=False)
    fabric_cape(ctx, 1.39, .73, "red_dark", "bronze", -.09)
    medallion(ctx, (0, -.18, 1.41), .059, "gold")
    arms_and_hands(ctx, (-.43, -.30, 1.10), (.53, -.25, 1.34), "red")
    spear(ctx, .55, -.27, .035, 2.42)
    oval_shield(ctx, (-.60, -.39, 1.06), .35, .57, "red", "roman")
    sword(ctx, -.26, .64, "steel_light")
    # Scabbard, suspension straps, and shoulder rivets.
    ctx.curve("Leather sword scabbard", [(-.26, .03, .95), (-.29, .04, .64), (-.31, .035, .39)], .043, "leather", 10, 5)
    for i in range(7):
        ctx.ellipsoid("Mail hem rivet", (-.16 + i * .052, -.14, .97), (.006, .005, .007), "gold", 8, 6)
    ctx.finish_batches()
    return ctx


def build_diodoros(palette):
    ctx = Model("Diodoros_Eastern_Archer", palette)
    boots_and_legs(ctx, "red")
    torso(ctx, "red_dark", armour="brigandine")
    tunic_trim(ctx, "bronze")
    belt_and_straps(ctx, "leather", "bronze")
    face(ctx, 1.665, beard=True, hair=True)
    # Cloth wrap rather than a heavy infantry helmet.
    ctx.ellipsoid("Indigo archer headwrap", (0, -.005, 1.85), (.19, .18, .11), "teal_dark", 28, 14)
    for band in range(3):
        z = 1.81 + band * .052
        ctx.curve("Headwrap layered fold", oval_path(0, -.012, z, .187 - band * .006, .025, 40, -.03),
                  .012, "teal_light" if band == 1 else "red", 7, 2)
    fabric_cape(ctx, 1.40, .78, "red_dark", "bronze", .025)
    arms_and_hands(ctx, (-.42, -.29, 1.18), (.20, -.34, 1.25), "red")
    bow_and_quiver(ctx, (-.63, -.29, 1.08), False, False, 10)
    ctx.curve("Drawn arrow", [(.18, -.36, 1.26), (.39, -.37, 1.33), (.83, -.30, 1.37)], .008, "wood_light", 6, 5)
    ctx.loft("Drawn arrow head", [(.83, -.30, 1.37, .004, .004), (.91, -.30, 1.39, .017, .008)],
             "steel_light", sides=6)
    ctx.finish_batches()
    return ctx


def build_vibius(palette):
    ctx = Model("Vibius_River_Patrol_Skirmisher", palette)
    boots_and_legs(ctx, "teal")
    torso(ctx, "teal_dark", armour="brigandine")
    tunic_trim(ctx, "linen_light")
    belt_and_straps(ctx, "leather", "bronze")
    face(ctx, 1.665, beard=True, hair=True)
    cap(ctx, 1.665, metal=False, conical=False)
    fabric_cape(ctx, 1.38, .76, "red_dark", "linen_light", -.02)
    medallion(ctx, (0, -.18, 1.405), .055, "bronze")
    arms_and_hands(ctx, (-.42, -.30, 1.08), (.54, -.25, 1.32), "teal_dark")
    spear(ctx, .55, -.27, .11, 2.28)
    oval_shield(ctx, (-.57, -.39, 1.09), .28, .34, "red_dark", "blue-mark")
    # Three belt-carried lead darts and a spare javelin strapped on his back.
    for index in range(3):
        x = -.105 + index * .10
        z = .90 + (index % 2) * .015
        ctx.link("Plumbata weighted dart", (x, -.17, z), (x + .055, -.18, z + .27), .010, "wood_light", 8)
        ctx.loft("Dart iron weight", [(x + .055, -.18, z + .22, .022, .013),
                                      (x + .055, -.18, z + .30, .004, .003)], "steel", sides=8)
        ctx.curve("Dart feather", [(x, -.17, z + .02), (x - .04, -.18, z + .07),
                                   (x + .04, -.18, z + .10)], .006, "red", 5, 3)
    ctx.link("Spare throwing javelin", (.18, .14, 1.06), (.46, .13, 2.02), .015, "wood", 10)
    ctx.curve("Javelin leather lash", [(.20, .10, 1.20), (.28, .10, 1.23), (.35, .10, 1.25)], .010, "leather_light", 6, 4)
    ctx.finish_batches()
    return ctx


def build_vardan(palette):
    return horse(palette)


def horse_legs(ctx):
    # Four articulated-looking, tapered limbs with joints, fetlocks and carved hooves.
    positions = [(side, fore) for side in (-1, 1) for fore in (True, False)]
    for side, fore in positions:
        x = side * (.245 if fore else .215)
        y = -.56 if fore else .56
        hip_z = 1.18 if fore else 1.13
        knee_y = y - .045 if fore else y + .11
        knee_z = .73 if fore else .70
        fetlock_z = .20
        ctx.ellipsoid("Horse shoulder muscle" if fore else "Horse haunch", (x * .90, y, hip_z),
                      (.205, .26, .30), "horse_light" if side > 0 else "horse", 24, 16)
        ctx.link("Upper equine leg", (x * .90, y, hip_z - .08), (x, knee_y, knee_z), .092, "horse", 16)
        ctx.ellipsoid("Knee joint", (x, knee_y, knee_z), (.090, .106, .105), "horse_light", 18, 12)
        hock = (x * 1.06, y + (.06 if not fore else 0), .47)
        ctx.link("Cannon bone", (x, knee_y, knee_z - .045), hock, .052, "horse", 14)
        ctx.ellipsoid("Fetlock", (x * 1.06, hock[1], fetlock_z + .055), (.060, .071, .083), "horse_light", 16, 10)
        ctx.link("Pastern", (x * 1.06, hock[1], .30), (x * 1.06, hock[1], .14), .041, "horse", 12)
        ctx.ellipsoid("Carved hoof", (x * 1.06, hock[1] - .015, .095), (.081, .12, .086), "hoof", 20, 12)
        ctx.curve("Hoof coronet", oval_path(x * 1.06, hock[1], .16, .061, .018, 24, -.075), .009, "steel_dark", 6, 2)


def horse(palette):
    ctx = Model("Vardan_Armored_Horseman", palette)
    # Facing toward -Y. Layered ellipsoids and tapered lofts follow the horse anatomy.
    ctx.ellipsoid("Horse barrel", (0, 0.02, 1.22), (.35, .78, .39), "horse", 40, 24)
    ctx.ellipsoid("Ribcage highlight", (0, -.03, 1.29), (.321, .62, .33), "horse_light", 36, 22)
    ctx.ellipsoid("Chest", (0, -.52, 1.24), (.34, .35, .42), "horse", 32, 20)
    ctx.loft("Arched neck", [(0, -.47, 1.28, .29, .31), (0, -.63, 1.45, .275, .27),
                             (0, -.78, 1.67, .227, .22), (0, -.91, 1.84, .175, .17),
                             (0, -.98, 1.91, .13, .14)], "horse", sides=36, fold=.025)
    ctx.ellipsoid("Cheek", (0, -.99, 1.60), (.19, .22, .23), "horse_light", 28, 18)
    ctx.loft("Long horse face", [(0, -1.00, 1.67, .14, .17), (0, -1.15, 1.55, .13, .17),
                                 (0, -1.27, 1.39, .113, .145), (0, -1.34, 1.30, .096, .12)],
             "horse", sides=28, fold=.018)
    ctx.ellipsoid("Muzzle", (0, -1.34, 1.275), (.112, .13, .095), "horse_light", 24, 16)
    for side in (-1, 1):
        ctx.ellipsoid("Nostril", (side * .088, -1.432, 1.308), (.020, .014, .018), "eye_dark", 14, 8)
        ctx.ellipsoid("Horse eye socket", (side * .156, -1.055, 1.665), (.034, .028, .037), "leather", 18, 10)
        ctx.ellipsoid("Horse eye", (side * .174, -1.074, 1.669), (.017, .014, .020), "eye_white", 14, 8)
        ctx.ellipsoid("Horse pupil", (side * .186, -1.083, 1.668), (.008, .007, .012), "eye_dark", 12, 8)
        ctx.loft("Pointed ear", [(side * .105, -.91, 1.83, .045, .06), (side * .15, -.91, 2.00, .032, .04),
                                  (side * .20, -.92, 2.12, .001, .001)], "horse", sides=12)
    horse_legs(ctx)
    # Layered black mane and tail strands.
    for strand in range(11):
        x = (strand - 5) * .031
        ctx.curve("Wind-swept mane lock", [(x * .3, -.63, 1.65), (x, -.75, 1.78),
                                            (x * 1.12, -.84, 1.88), (x * .98, -.96, 1.95)],
                  .019 if strand % 3 else .025, "hair" if strand % 2 else "horse_light", 7, 5)
    for strand in range(9):
        x = (strand - 4) * .025
        ctx.curve("Tail lock", [(x, .67, 1.35), (x * 1.12, .83, 1.15), (x, .99, .85),
                                 (x * .75, 1.05, .65 + .025 * (strand % 3))], .014, "hair", 6, 5)
    # Saddle cloth, stitched edging, fitted saddle and stirrup leather.
    ctx.ellipsoid("Saddle blanket", (0, .10, 1.60), (.39, .52, .115), "teal_dark", 32, 18)
    for side in (-1, 1):
        for row in range(6):
            y = -.31 + row * .15
            ctx.curve("Saddle blanket border", [(side * .35, y, 1.62), (side * .31, y + .065, 1.68)],
                      .006, "gold", 5, 3)
        ctx.curve("Stirrup strap", [(side * .27, -.06, 1.63), (side * .37, .02, 1.10),
                                    (side * .39, -.06, .74)], .023, "leather", 8, 5)
        ctx.curve("Iron stirrup", [(side * .39 - .07, -.06, .72), (side * .39 - .06, -.06, .60),
                                   (side * .39 + .06, -.06, .60), (side * .39 + .07, -.06, .72)],
                  .018, "steel", 8, 3)
    ctx.ellipsoid("Raised saddle", (0, .02, 1.72), (.27, .35, .115), "leather", 28, 16)
    ctx.ellipsoid("Saddle pommel", (0, -.26, 1.75), (.18, .09, .17), "leather_light", 24, 14)
    # Horse barding: chamfron, scaled shoulder cap and articulated flank plates.
    ctx.ellipsoid("Armoured chamfron", (0, -1.055, 1.79), (.178, .052, .23), "steel_dark", 28, 18)
    brow = ctx.batch("bronze", "Horse chamfron scales")
    for row in range(5):
        z = 1.67 + row * .058
        for col in range(7):
            x = (col - 3) * .046
            brow.ellipsoid((x, -1.108, z), (.025, .010, .032), rotation=0.0)
    for side in (-1, 1):
        ctx.curve("Barding cheek trim", [(side * .10, -1.085, 1.75), (side * .16, -1.07, 1.61),
                                         (side * .13, -1.00, 1.48)], .016, "gold", 7, 5)
        ctx.curve("Leather bridle cheek strap", [(side * .17, -1.05, 1.70), (side * .19, -.93, 1.58),
                                                  (side * .16, -.79, 1.51)], .020, "leather", 8, 5)
        ctx.curve("Rein", [(side * .16, -.79, 1.51), (side * .20, -.57, 1.47),
                            (side * .31, -.30, 1.52), (side * .30, -.14, 1.57)], .012, "leather_light", 7, 6)
        ctx.curve("Barding chest strap", [(side * .30, -.72, 1.56), (side * .36, -.62, 1.25),
                                           (side * .34, -.51, 1.03)], .027, "leather", 9, 5)
        # Gold-edged scale panels follow the side of the shoulder and barrel.
        scale_batch = ctx.batch("bronze", "Horse flank scale barding")
        for row in range(6):
            z = .98 + row * .087
            for col in range(9):
                y = -.60 + col * .145 + .035 * (row % 2)
                x = side * (.312 + .018 * math.sin(col / 8 * math.pi))
                scale_batch.ellipsoid((x, y, z), (.017, .065, .051), rotation=0)
        # Soft woven caparison visible beneath the plates.
        for row in range(3):
            z = 1.00 + row * .12
            ctx.curve("Barding gold stitch", [(side * .335, -.55, z), (side * .34, -.15, z + .015),
                                               (side * .325, .27, z)], .005, "gold", 5, 5)
    ctx.curve("Forehead teal ribbon", [(0, -1.13, 1.93), (0, -1.16, 1.81),
                                       (.035, -1.17, 1.66), (.06, -1.13, 1.54)], .023, "teal_light", 7, 5)
    for side in (-1, 1):
        ctx.ellipsoid("Bridle medallion", (side * .17, -1.12, 1.69), (.038, .014, .041), "gold", 16, 10)
    # Mounted rider in scale mail, ringmail sleeves, cloak, conical helmet and lance.
    rider_z = 2.16
    ctx.ellipsoid("Rider pelvis", (0, .035, 1.84), (.22, .20, .17), "teal_dark", 24, 14)
    for side in (-1, 1):
        ctx.link("Rider thigh", (side * .14, -.03, 1.86), (side * .31, -.10, 1.39), .12, "teal", 18)
        ctx.ellipsoid("Rider knee", (side * .31, -.11, 1.38), (.105, .14, .14), "leather", 20, 12)
        ctx.link("Rider lower leg", (side * .31, -.10, 1.35), (side * .38, -.10, 1.02), .073, "steel", 16)
        ctx.ellipsoid("Rider boot", (side * .38, -.17, .98), (.08, .17, .10), "leather", 20, 12)
    ctx.loft("Rider quilted tunic", [(0, .01, 1.88, .21, .16), (0, .01, 1.98, .21, .15),
                                    (0, .0, 2.18, .225, .15), (0, .0, 2.35, .19, .13)],
             "teal", sides=36, fold=.035)
    ctx.loft("Rider scale armour", [(0, -.002, 1.97, .209, .15), (0, -.005, 2.08, .22, .16),
                                   (0, -.006, 2.27, .22, .153), (0, -.002, 2.34, .184, .12)],
             "steel_dark", sides=36)
    rider_scales = ctx.batch("steel_light", "Vardan rider lamellar scales")
    for row in range(6):
        z = 2.00 + row * .052
        for col in range(23):
            a = TAU * (col + .5 * (row % 2)) / 23
            rider_scales.ellipsoid((.225 * math.cos(a), -.005 + .155 * math.sin(a), z),
                                   (.030, .013, .030), rotation=a - math.pi / 2)
    for side in (-1, 1):
        ctx.ellipsoid("Chainmail sleeve", (side * .28, -.01, 2.22), (.105, .13, .18), "steel_dark", 22, 14)
        arm_mail = ctx.batch("steel_light", "Vardan mail sleeve rings")
        for row in range(5):
            z = 2.12 + row * .045
            for col in range(12):
                a = TAU * (col + .5 * (row % 2)) / 12
                normal = Vector((math.cos(a), math.sin(a), 0)).normalized()
                tangent = Vector((-math.sin(a), math.cos(a), 0)).normalized()
                center = (side * .28 + .105 * math.cos(a), -.01 + .13 * math.sin(a), z)
                arm_mail.torus(center, (0, 0, 1), normal, .010, .002, 8, 4)
    face(ctx, 2.51, beard=True, hair=True)
    cap(ctx, 2.51, metal=True, conical=True)
    fabric_cape(ctx, 2.35, 1.82, "teal_dark", "gold", .06)
    medallion(ctx, (0, -.17, 2.31), .064, "gold")
    arms_and_hands(ctx, (-.51, -.23, 2.45), (.43, -.25, 2.19), cloth="teal", shoulder_z=2.27)
    spear(ctx, -.54, -.23, 1.25, 3.30, wood="wood_light", lance=True)
    sword(ctx, -.29, 1.68, "steel_light")
    # Engraved lance pennon and extra reins in the rider's grip.
    ctx.curve("Lance pennon upper edge", [(-.54, -.245, 2.84), (-.76, -.245, 2.77),
                                          (-.85, -.245, 2.60)], .012, "teal_light", 6, 4)
    ctx.curve("Lance pennon lower edge", [(-.54, -.245, 2.84), (-.73, -.245, 2.68),
                                          (-.82, -.245, 2.54)], .009, "gold", 6, 4)
    ctx.finish_batches()
    return ctx


def scene_setup(palette):
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    for engine in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            scene.render.engine = engine
            break
        except TypeError:
            continue
    scene.render.resolution_x = 3840
    scene.render.resolution_y = 2160
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.resolution_percentage = 100
    scene.render.image_settings.compression = 18
    scene.render.film_transparent = False
    scene.render.filepath = str(PREVIEW_OUT)
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.color_depth = "8"
    world = bpy.data.worlds.new("Warm sandstone studio")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (.19, .22, .25, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = .38
    scene.world = world
    floor_mat = palette["sand"]
    bpy.ops.mesh.primitive_plane_add(size=24, location=(0, 0, -.045))
    floor = bpy.context.object
    floor.name = "Gallery floor"
    floor.data.materials.append(floor_mat)
    display = bpy.data.collections.new("Studio and labels")
    scene.collection.children.link(display)
    for collection in list(floor.users_collection):
        collection.objects.unlink(floor)
    display.objects.link(floor)
    # Three-point softbox setup with contact shadows and gentle rim light.
    for name, loc, energy, size, color in (
        ("Warm key", (-4.6, -6.5, 8.0), 1700, 5.0, (1.0, .79, .57)),
        ("Cool fill", (6.0, -3.0, 5.0), 1150, 4.0, (.67, .81, 1.0)),
        ("Amber rim", (0.0, 4.5, 6.2), 2200, 3.2, (1.0, .55, .28)),
    ):
        bpy.ops.object.light_add(type="AREA", location=loc)
        light = bpy.context.object
        light.name = name
        light.data.energy = energy
        light.data.shape = "DISK"
        light.data.size = size
        light.data.color = color
        light.rotation_euler = (Vector((0, 0, 1.1)) - light.location).to_track_quat("-Z", "Y").to_euler()
        for collection in list(light.users_collection):
            collection.objects.unlink(light)
        display.objects.link(light)
    bpy.ops.object.camera_add(location=(0, -12.8, 9.2))
    camera = bpy.context.object
    camera.name = "Roster 4K camera"
    camera.data.lens = 50
    target = Vector((0, -2.1, 1.27))
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 12.5
    scene.camera = camera
    for collection in list(camera.users_collection):
        collection.objects.unlink(camera)
    display.objects.link(camera)
    scene.render.filepath = str(PREVIEW_OUT)


def add_nameplates(models, positions, palette):
    display = bpy.data.collections.get("Studio and labels")
    for model, (x, y, _z) in zip(models, positions):
        data = bpy.data.curves.new(model.name + " nameplate", "FONT")
        data.body = model.name.replace("_", " ")
        data.align_x = "CENTER"
        data.align_y = "CENTER"
        data.size = .13
        data.extrude = .001
        data.bevel_depth = .0006
        data.bevel_resolution = 2
        data.materials.append(palette["gold"])
        obj = bpy.data.objects.new(model.name + " nameplate", data)
        display.objects.link(obj)
        obj.location = (x, y - 1.25, .12)
        obj.rotation_euler.x = math.pi / 2


def export_fbx(ctx):
    FBX_OUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    ctx.root.select_set(True)
    for obj in ctx.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = ctx.root
    original = ctx.root.location.copy()
    ctx.root.location = (0, 0, 0)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(
        filepath=str(FBX_OUT / (ctx.name + ".fbx")),
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        use_mesh_modifiers=True,
        apply_unit_scale=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
    )
    ctx.root.location = original
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")


def main():
    # Blender starts with a default cube, camera and light; build a clean library.
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for col in list(bpy.data.collections):
        if col.name != "Collection" and col.users == 0:
            bpy.data.collections.remove(col)
    palette = make_palette()
    scene_setup(palette)
    models = [
        build_bahram(palette), build_vardan(palette), build_piroz(palette),
        build_lucius(palette), build_diodoros(palette), build_vibius(palette),
    ]
    positions = [(-3.35, .25, 0), (0, .25, 0), (3.35, .25, 0),
                 (-3.35, -4.20, 0), (0, -4.20, 0), (3.35, -4.20, 0)]
    for model, pos in zip(models, positions):
        model.orient_root(pos)
    add_nameplates(models, positions, palette)
    # Keep studio objects out of the six model exports and preserve the new scene.
    bpy.context.scene.render.filepath = str(PREVIEW_OUT)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_OUT))
    for model in models:
        export_fbx(model)
    # A 4K turntable-style lineup image is shipped alongside the editable scene.
    bpy.context.scene.render.filepath = str(PREVIEW_OUT)
    bpy.ops.render.render(write_still=True)
    print("Saved editable model library:", BLEND_OUT)
    print("Saved 4K roster preview:", PREVIEW_OUT)
    print("Exported six static FBX models:", FBX_OUT)


if __name__ == "__main__":
    main()
