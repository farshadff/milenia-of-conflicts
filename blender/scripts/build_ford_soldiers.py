"""Build the editable River Ford soldier kits and export their game rigs."""

import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from ford_head import add_head
from ford_motion import FPS, ease, make_actions


WORKSPACE = Path(__file__).resolve().parents[2]
OUTPUT = WORKSPACE / "unity" / "Assets" / "AgeOfConflicts" / "Characters" / "Exports"
TAU = math.tau


def material(name, rgb, metallic=0.0, roughness=0.57):
    asset = bpy.data.materials.new(name)
    asset.diffuse_color = (*rgb, 1)
    asset.use_nodes = True
    surface = asset.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value = (*rgb, 1)
    surface.inputs["Metallic"].default_value = metallic
    surface.inputs["Roughness"].default_value = roughness
    return asset


class Soldier:
    def __init__(self, name, teal, palette):
        self.name = name
        self.teal = teal
        self.palette = palette
        self.cloth = "teal" if teal else "red"
        self.dark = "dark_teal" if teal else "dark_red"
        self.rng = random.Random(994 if teal else 513)
        self.parts = []
        self.bones = {
            "Hips": ((0, 0, 0.89), (0, 0, 1.09), None),
            "Chest": ((0, 0, 1.09), (0, -0.01, 1.49), "Hips"),
            "Head": ((0, -0.012, 1.49), (0, -0.024, 1.76), "Chest"),
            "CloakFold": ((0, 0.116, 1.43), (-0.034, 0.177, 1.02), "Chest"),
            "CloakHem": ((-0.034, 0.177, 1.02), (-0.069, 0.266, 0.61), "CloakFold"),
            "Crest": ((0, 0.014, 1.812), (0, 0.040, 2.000), "Head"),
        }

    def finish(self, obj, name, bone, surface, smooth=False):
        obj.name = name
        obj.data.materials.clear()
        obj.data.materials.append(self.palette[surface])
        if smooth:
            for face in obj.data.polygons:
                face.use_smooth = True
        self.parts.append((obj, bone))
        return obj

    def mesh(self, name, bone, surface, vertices, faces, smooth=False):
        data = bpy.data.meshes.new(name)
        data.from_pydata(vertices, [], faces)
        data.update()
        obj = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(obj)
        return self.finish(obj, name, bone, surface, smooth)

    def ellipsoid(self, name, bone, surface, center, dimensions, segments=16, rings=10):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1, location=center)
        obj = bpy.context.object
        obj.data.transform(Matrix.Diagonal(Vector((*dimensions, 1))))
        return self.finish(obj, name, bone, surface, True)

    def loft(self, name, bone, surface, rings, sides=24, fold=0):
        vertices = []
        faces = []
        for row, (x, y, z, rx, ry) in enumerate(rings):
            for side in range(sides):
                angle = side * TAU / sides
                ripple = 1 + fold * (math.sin(angle * 9 + row * 0.69)
                                     + math.sin(angle * 5 - row * 0.32) * 0.45)
                vertices.append((x + math.cos(angle) * rx * ripple, y + math.sin(angle) * ry * ripple, z))
        for row in range(len(rings) - 1):
            for i in range(sides):
                a = row * sides + i
                b = row * sides + (i + 1) % sides
                faces.append((a, b, b + sides, a + sides))
        faces += [tuple(reversed(range(sides))), tuple(range(len(vertices) - sides, len(vertices)))]
        return self.mesh(name, bone, surface, vertices, faces, True)

    def tube(self, name, bone, surface, centers, radii, sides=9):
        nodes = [Vector(p) for p in centers]
        vertices = []
        faces = []
        for i, (point, radius) in enumerate(zip(nodes, radii)):
            axis = (nodes[min(i + 1, len(nodes) - 1)] - nodes[max(i - 1, 0)]).normalized()
            reference = Vector((0, 0, 1)) if abs(axis.z) < 0.91 else Vector((0, 1, 0))
            u = axis.cross(reference).normalized()
            v = axis.cross(u).normalized()
            for j in range(sides):
                a = j * TAU / sides
                vertices.append(point + radius * (u * math.cos(a) + v * math.sin(a)))
        for i in range(len(nodes) - 1):
            for j in range(sides):
                a = i * sides + j
                b = i * sides + (j + 1) % sides
                faces.append((a, b, b + sides, a + sides))
        faces += [tuple(reversed(range(sides))), tuple(range(len(vertices) - sides, len(vertices)))]
        return self.mesh(name, bone, surface, vertices, faces, True)

    def legs(self):
        for side in (-1, 1):
            prefix = "L" if side < 0 else "R"
            thigh, shin, foot = (prefix + "Thigh", prefix + "Shin", prefix + "Foot")
            hip = (side * 0.112, 0.008, 0.99)
            knee = (side * 0.136, -0.022 + side * 0.024, 0.532)
            ankle = (side * 0.155, 0.006 + side * 0.022, 0.114)
            self.bones[thigh] = (hip, knee, "Hips")
            self.bones[shin] = (knee, ankle, thigh)
            self.bones[foot] = (ankle, (ankle[0], ankle[1] - 0.14, 0.055), shin)
            self.loft("Folded trousers", thigh, "linen" if self.teal else "hide", [
                (*knee, 0.070, 0.073),
                (knee[0], knee[1], 0.61, 0.093, 0.098),
                (hip[0], 0.012, 0.77, 0.105, 0.104),
                (*hip, 0.114, 0.105),
            ], sides=18, fold=0.093)
            self.loft("Shaped boot and greave", shin, "leather", [
                (*ankle, 0.063, 0.057),
                (ankle[0], ankle[1], 0.20, 0.060, 0.059),
                (knee[0], knee[1] + 0.01, 0.35, 0.080, 0.083),
                (knee[0], knee[1], 0.48, 0.082, 0.078),
                (*knee, 0.068, 0.069),
            ], sides=18, fold=0.05)
            self.ellipsoid("Rounded toe", foot, "leather", (ankle[0], ankle[1] - 0.059, 0.064), (0.073, 0.136, 0.059))
            self.ellipsoid("Leather sole", foot, "hide", (ankle[0], ankle[1] - 0.060, 0.029), (0.073, 0.135, 0.021))
            for wrap in range(5):
                height = 0.20 + wrap * 0.059
                radius = 0.068 + 0.004 * wrap
                points = [(ankle[0] + math.cos(i * TAU / 12) * radius, ankle[1] - 0.013
                           + math.sin(i * TAU / 12) * radius, height + math.sin(i * TAU / 12 + wrap) * 0.024)
                          for i in range(13)]
                self.tube("Wrapped leather tie", shin, "strap", points, [0.006] * len(points), sides=5)

    def clothes(self):
        self.loft("Tunic", "Hips", self.cloth, [
            (0, 0.018, 0.745, 0.237, 0.150), (0, 0.01, 0.80, 0.239, 0.141),
            (0, 0, 0.98, 0.193, 0.13), (0, 0, 1.15, 0.183, 0.133),
        ], sides=36, fold=0.095)
        self.loft("Tunic trim", "Hips", "gold" if self.teal else "dark_red", [
            (0, 0.018, 0.759, 0.241, 0.154), (0, 0.016, 0.779, 0.241, 0.153)
        ], sides=36, fold=0.089)
        if self.teal:
            self.tunic_motifs()
        else:
            self.loft("Woven bronze hem", "Hips", "brocade", [
                (0, 0.016, 0.775, 0.242, 0.155), (0, 0.015, 0.787, 0.243, 0.154)
            ], sides=36, fold=0.089)
        self.loft("Tapered chest", "Chest", self.dark, [
            (0, 0.0, 1.02, 0.167, 0.127), (0, -0.004, 1.16, 0.174, 0.132),
            (0, -0.005, 1.34, 0.218, 0.147), (0, -0.006, 1.46, 0.213, 0.143),
            (0, -0.004, 1.52, 0.143, 0.111),
        ])
        self.loft("Waist belt", "Hips", "leather", [(0, 0, 1.035, 0.185, 0.150), (0, 0, 1.100, 0.187, 0.151)])
        self.ellipsoid("Belt medallion", "Hips", "gold", (0, -0.156, 1.068), (0.039, 0.018, 0.031))

        rng = random.Random(631 if self.teal else 826)
        for row in range(0 if self.teal else 3, 8):
            z = 0.882 + row * 0.072
            bone = "Hips" if row < 3 else "Chest"
            nx = (0.228, 0.222, 0.210, 0.204, 0.196, 0.210, 0.227, 0.232)[row]
            ny = (0.151, 0.155, 0.153, 0.160, 0.153, 0.156, 0.161, 0.162)[row]
            count = 17 if self.teal else 13
            for i in range(count):
                ang = (i + 0.5 * (row % 2)) * TAU / count
                center = Vector((math.cos(ang) * nx, math.sin(ang) * ny, z))
                side = Vector((-math.sin(ang), math.cos(ang), 0))
                out = Vector((math.cos(ang), math.sin(ang), 0))
                tangent = math.hypot(math.sin(ang) * nx, math.cos(ang) * ny)
                width = tangent * math.pi / count * rng.uniform(0.94, 1.05)
                surface = rng.choice(("lamellar", "lamellar", "steel", "bronze")) if self.teal else "steel"
                self.armor_plate("Overlapping armor plate", bone, surface, center, side, out, width, 0.078)
                if math.sin(ang) < 0.26 and (i + row) % 2 == 0:
                    self.ellipsoid("Armor rivet", bone, "bronze", center + out * 0.022 + Vector((0, 0, -0.022)),
                                   (0.006, 0.005, 0.005), 7, 5)
        if not self.teal:
            self.roman_harness()

        vertices = []
        faces = []
        n = 20
        for row in range(18):
            t = row / 17
            for i in range(n):
                u = i / (n - 1) * 2 - 1
                width = 0.176 + t ** 0.7 * 0.152
                fold = math.sin(u * 18 + t * 2.8) * (0.011 + t * 0.024)
                fold += math.sin(u * 9.1 - t * 1.8) * (0.014 + t * 0.016)
                sag = 0.042 * (1 - u * u) * math.sin(t * math.pi)
                vertices.append((u * width - 0.069 * t, 0.102 + t * 0.164 + fold - u * u * 0.042,
                                 1.47 - t * (0.894 + 0.087 * u) + fold * 0.78 - sag))
                if row and i:
                    a = row * n + i
                    faces.extend([(a, a - n, a - n - 1, a - 1), (a - 1, a - n - 1, a - n, a)])
        self.mesh("Draped cloak", "CloakFold", self.cloth, vertices, faces, True)
        hem = vertices[-n:]
        self.tube("Woven cloak hem", "CloakFold", "gold" if self.teal else "dark_red", hem, [0.007] * len(hem), 5)
        self.loft("Folds around shoulders", "Chest", self.cloth, [
            (0, 0.006, 1.399, 0.251, 0.159), (0, -0.007, 1.44, 0.232, 0.164),
            (0, -0.001, 1.503, 0.151, 0.116), (0, -0.004, 1.522, 0.093, 0.082)
        ], sides=30, fold=0.085)
        self.ellipsoid("Mantle clasp", "Chest", "gold", (-0.105, -0.138, 1.438), (0.034, 0.020, 0.032))

    def armor_plate(self, name, bone, surface, center, side, outward, half_width, height):
        outline = ((-0.65, -0.50), (0.68, -0.50), (1, -0.34), (0.91, 0.46),
                   (-0.91, 0.50), (-1, -0.32))
        vertices = []
        for inset, depth in ((1.0, 0.003), (0.82, 0.014)):
            for x, z in outline:
                vertices.append(center + side * (x * half_width * inset) + Vector((0, 0, z * height * inset))
                                + outward * (depth - z * 0.007))
        faces = [(i, (i + 1) % 6, (i + 1) % 6 + 6, i + 6) for i in range(6)]
        faces.append(tuple(range(6, 12)))
        self.mesh(name, bone, surface, vertices, faces)

    def roman_harness(self):
        for index in range(17):
            angle = index * TAU / 17
            outward = Vector((math.cos(angle), math.sin(angle), 0))
            tangent = Vector((-outward.y, outward.x, 0))
            reach = 0.142 + abs(outward.x) * 0.076
            top = Vector((outward.x * 0.183, outward.y * 0.144, 1.077))
            tip = outward * reach + Vector((0, 0, 0.815 + 0.036 * math.sin(index * 2.8)))
            mid = top.lerp(tip, 0.46) + outward * 0.011
            strips = [(point - tangent * width, point + tangent * width)
                      for point, width in ((top, 0.024), (mid, 0.026), (tip, 0.019))]
            surface = "strap" if index % 4 == 1 else "leather"
            self.mesh("Decorated leather waist strip", "Hips", surface,
                      [vertex for edge in strips for vertex in edge], [(0, 2, 3, 1), (2, 4, 5, 3)])
            for height in (0.22, 0.80):
                position = top.lerp(tip, height) + outward * 0.012
                self.ellipsoid("Skirt brass fastening", "Hips", "bronze", position, (0.012, 0.012, 0.013), 8, 6)
        belt = [(-0.128, -0.153, 1.429), (-0.084, -0.164, 1.359), (-0.011, -0.172, 1.278),
                (0.069, -0.164, 1.203), (0.137, -0.151, 1.103)]
        vertices = [(x + sign * 0.015, y - 0.014, z + sign * 0.012) for x, y, z in belt for sign in (-1, 1)]
        self.mesh("Chest shoulder belt", "Chest", "strap", vertices, [(i, i + 2, i + 3, i + 1) for i in (0, 2, 4, 6)])
        self.ellipsoid("Crossbelt clasp", "Chest", "bronze", (-0.008, -0.198, 1.278), (0.023, 0.012, 0.021))

    def head(self):
        add_head(self)
        for side in (-1, 1):
            self.ellipsoid("Cheek guard", "Head", "bronze" if self.teal else "steel", (side * 0.089, -0.013, 1.621),
                           (0.021, 0.054, 0.076), 14, 9)
        self.loft("Helmet", "Head", "bronze" if self.teal else "bright_steel", [
            (0, 0.002, 1.651, 0.105, 0.127), (0, 0.003, 1.689, 0.109, 0.125),
            (0, 0.012, 1.747, 0.093, 0.101), (0, 0.012, 1.792, 0.060, 0.064),
            (0, 0.012, 1.816, 0.012, 0.018)
        ], sides=32)
        self.loft("Detailed brow band", "Head", "gold" if self.teal else "bronze", [
            (0, 0.001, 1.659, 0.112, 0.133), (0, 0.002, 1.681, 0.113, 0.132)
        ], sides=32)
        self.ellipsoid("Crest fastening", "Head", "bronze", (0, 0.014, 1.81), (0.035, 0.056, 0.019))
        for i in range(13 if self.teal else 9):
            x = (i - (6 if self.teal else 4)) * (0.0054 if self.teal else 0.004)
            h = (0.20 if self.teal else 0.092) - abs(x) * 0.95 + self.rng.uniform(-0.013, 0.013)
            self.tube("Swept plume strand", "Crest", self.cloth,
                      [(x * 0.54, -0.015, 1.815), (x, -0.020, 1.815 + h * 0.74),
                       (x * 1.23, 0.043, 1.815 + h), (x * 1.12, 0.127, 1.80 + h * 0.50),
                       (x * 0.91, 0.16, 1.779 + h * 0.24)],
                      [0.010, 0.010, 0.009, 0.006, 0.0023], 6)

    def tunic_motifs(self):
        vertices, faces = [], []
        up = Vector((0, 0, 1))
        for mark in range(21):
            angle = mark * TAU / 21
            now = Vector((math.cos(angle), math.sin(angle), 0))
            tangent = Vector((-now.y, now.x, 0))
            depth = 1 + 0.073 * math.sin(angle * 9 + 1.1) + 0.030 * math.sin(angle * 5 - 0.8)
            center = Vector((now.x * 0.247 * depth, 0.012 + now.y * 0.154 * depth, 0.815))
            for ray in range(8):
                turn = ray * TAU / 8
                p = tangent * math.cos(turn) + up * math.sin(turn)
                q = tangent * -math.sin(turn) + up * math.cos(turn)
                index = len(vertices)
                vertices.extend((center + p * 0.017, center + p * 0.006 + q * 0.0027,
                                 center + p * 0.006 - q * 0.0027))
                faces.extend(((index, index + 1, index + 2), (index + 2, index + 1, index)))
        self.mesh("Gold thread motifs along the tunic hem", "Hips", "brocade", vertices, faces)

    def arms_and_kit(self):
        for side in (-1, 1):
            prefix = "L" if side < 0 else "R"
            upper, lower = prefix + "Arm", prefix + "Forearm"
            shoulder = (side * 0.208, -0.005, 1.387)
            elbow = (side * 0.287, 0.004, 1.180)
            palm_x = (0.310 if self.teal else 0.282) if side < 0 else 0.351
            palm = (side * palm_x, -0.165 if side < 0 else -0.188, 1.073)
            self.bones[upper] = (shoulder, elbow, "Chest")
            self.bones[lower] = (elbow, palm, upper)
            self.tube("Tunic sleeve", upper, self.cloth, [shoulder, Vector(shoulder).lerp(Vector(elbow), 0.56), elbow],
                      [0.076, 0.078, 0.058], sides=16)
            self.ellipsoid("Shoulder armor", upper, "steel", (side * 0.220, -0.015, 1.412), (0.090, 0.088, 0.051))
            self.tube("Forearm with bracer", lower, "leather", [elbow, Vector(elbow).lerp(Vector(palm), 0.48), palm],
                      [0.051, 0.057, 0.035], sides=16)
            grip_axis = self.weapon_axis() if side > 0 else Vector((0, -0.5, 0.85)).normalized()
            hand = lower
            if side > 0:
                hand = "RHand"
                wrist = Vector(palm)
                self.bones[hand] = (wrist, wrist + (wrist - Vector(elbow)).normalized() * 0.075, lower)
            self.gripping_hand(hand, Vector(palm), grip_axis, shield_hand=side < 0)
        self.shield()
        self.weapon()

    def gripping_hand(self, bone, joint, axis, shield_hand):
        normal = axis.cross(Vector((1, 0.05, 0))).normalized()
        if normal.y < 0:
            normal = -normal
        outward = normal.cross(axis).normalized()
        thickness = 0.023 if shield_hand else 0.021
        ridge = joint + normal * thickness * 0.80
        self.ellipsoid("Articulated palm", bone, "skin", ridge, (0.030, 0.019, 0.040), 20, 12)
        for finger in range(4):
            root = joint + axis * (finger - 1.5) * 0.0155
            length = thickness + (0.0040 if finger in (1, 2) else 0.0021)
            arc = [root + (normal * math.cos(a) + outward * math.sin(a)) * length
                   for a in (-0.63, -0.04, 0.67, 1.37, 2.10, 2.62)]
            self.tube("Curled finger", bone, "skin", arc,
                      [0.0100, 0.0101, 0.0088, 0.0080, 0.0076, 0.0056], sides=9)
        root = joint + axis * 0.026 + normal * 0.016 - outward * 0.020
        self.tube("Thumb crossing the grip", bone, "skin", [
            root, root - normal * 0.015 + axis * 0.009,
            root - normal * 0.027 + outward * 0.016 + axis * 0.002,
            root - normal * 0.030 + outward * 0.029 - axis * 0.008
        ], [0.012, 0.011, 0.009, 0.0065], sides=12)

    def shield(self):
        cx, cy, cz = (-0.298, -0.270, 1.047) if self.teal else (-0.276, -0.258, 1.047)
        rx, rz = (0.321, 0.321) if self.teal else (0.284, 0.440)
        bone = "LForearm"
        carry_angle = math.radians(-54 if self.teal else -23)
        cosine, sine = math.cos(carry_angle), math.sin(carry_angle)
        outward = Vector((sine, -cosine, 0))

        def face(x, z, extra=0):
            curvature = max(0, 1 - x * x - z * z)
            offset = 0.063 * curvature + extra
            return Vector((cx + x * rx * cosine + offset * sine,
                           cy + x * rx * sine - offset * cosine,
                           cz + z * rz))

        points = [face(0, 0)]
        faces = []
        for radius in (0.40, 0.74, 1.0):
            for i in range(44):
                angle = i * TAU / 44
                points.append(face(math.cos(angle) * radius, math.sin(angle) * radius))
        for i in range(44):
            faces.append((0, 1 + i, 1 + (i + 1) % 44))
            for row in (0, 1):
                a = 1 + row * 44 + i
                b = 1 + row * 44 + (i + 1) % 44
                faces.append((a, a + 44, b + 44, b))
        back = [point - outward * 0.026 for point in points]
        self.mesh("Curved shield face", bone, self.dark, points, faces, True)
        self.mesh("Leather shield backing", bone, "leather", back,
                  [tuple(reversed(face_indices)) for face_indices in faces], True)
        rim = [face(math.cos(i * TAU / 44), math.sin(i * TAU / 44)) for i in range(45)]
        self.tube("Burnished shield rim", bone, "bronze", rim, [0.014] * len(rim), 8)
        boss_rim = [face(math.cos(i * TAU / 24) * (0.24 if self.teal else 0.30),
                         math.sin(i * TAU / 24) * (0.24 if self.teal else 0.19), 0.010)
                    for i in range(25)]
        self.tube("Riveted shield boss collar", bone, "bronze", boss_rim, [0.008] * len(boss_rim), 7)
        boss = self.ellipsoid("Raised shield boss", bone, "gold" if self.teal else "bright_steel",
                              face(0, 0, 0.018), (0.057, 0.039, 0.056), 24, 11)
        boss.rotation_euler.z = carry_angle
        grip = Vector(self.bones[bone][1])
        self.tube("Rolled leather shield grip", bone, "strap",
                  [face(0, -0.41, -0.035), grip - Vector((0, 0, 0.064)),
                   grip + Vector((0, 0, 0.064)), face(0, 0.43, -0.035)],
                  [0.014, 0.019, 0.019, 0.014], 10)
        for z in (-0.32, 0.36):
            support = [face(x, z, -0.038) for x in (-0.68, -0.35, 0, 0.35, 0.68)]
            self.tube("Reinforced shield planking", bone, "strap", support, [0.014] * len(support), 8)
        for i in range(16 if self.teal else 12):
            a = i * TAU / (16 if self.teal else 12)
            r = 0.88
            self.ellipsoid("Rim stud", bone, "gold", face(math.cos(a) * r, math.sin(a) * r, 0.005),
                           (0.008, 0.006, 0.008), 8, 6)
            if self.teal:
                v = [face(math.cos(a) * 0.76, math.sin(a) * 0.76, 0.003),
                     face(math.cos(a + 0.14) * 0.23, math.sin(a + 0.14) * 0.23, 0.009),
                     face(math.cos(a - 0.14) * 0.23, math.sin(a - 0.14) * 0.23, 0.009)]
                self.mesh("Sunburst inlay", bone, "gold", v, [(0, 1, 2), (2, 1, 0)])
        if not self.teal:
            emblem = (
                ((0, 0.27), (0, 0.79)),
                ((0, 0.79), (0.18, 0.76), (0.24, 0.67), (0.17, 0.61), (0.01, 0.59)),
                ((-0.20, 0.49), (0.19, 0.28)),
                ((0.21, 0.49), (-0.20, 0.28)),
            )
            for stroke in emblem:
                raised = [face(x, z, 0.008) for x, z in stroke]
                self.tube("Gilded Roman shield emblem", bone, "gold", raised, [0.0058] * len(raised), 6)
            for side in (-1, 1):
                line = [face(side * (0.24 + 0.34 * math.sin(i * math.pi / 15)), (i - 7.5) / 10, 0.006)
                        for i in range(16)]
                self.tube("Laurel shield decoration", bone, "gold", line, [0.005] * len(line), 6)
                for i in range(1, 15):
                    x = side * (0.24 + 0.34 * math.sin(i * math.pi / 15))
                    z = (i - 7.5) / 10
                    self.tube("Laurel leaf", bone, "gold", [face(x, z, 0.007),
                              face(x + side * 0.102, z + 0.045, 0.007)], [0.008, 0.003], 5)

    def weapon(self):
        bone = "RHand"
        grip = Vector(self.bones[bone][0])
        axis = self.weapon_axis()
        if self.teal:
            self.tube("Ash spear shaft", bone, "strap", [grip - axis * 0.99, grip + axis * 1.18], [0.013, 0.011], 12)
            self.tube("Bronze spear collar", bone, "bronze", [grip + axis * 1.09, grip + axis * 1.209], [0.020, 0.015], 14)
            start, end, width = grip + axis * 1.17, grip + axis * 1.52, 0.046
        else:
            self.tube("Sword grip", bone, "leather", [grip - axis * 0.115, grip + axis * 0.055], [0.021, 0.021], 12)
            self.ellipsoid("Bronze sword guard", bone, "bronze", grip + axis * 0.06, (0.060, 0.022, 0.026))
            start, end, width = grip + axis * 0.063, grip + axis * 0.67, 0.036
        side = axis.cross(Vector((0, 1, 0))).normalized()
        ridge = axis.cross(side).normalized() * 0.009
        mid = start.lerp(end, 0.28)
        points = [start, mid - side * width, end, mid + side * width, mid + ridge, mid - ridge]
        faces = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)]
        self.mesh("Beveled equipment silhouette", bone, "bright_steel", points, faces)

    def weapon_axis(self):
        return Vector((0.095, -0.086, 1)).normalized() if self.teal else Vector((0.54, -0.23, -0.81)).normalized()

    def assemble(self):
        self.legs()
        self.clothes()
        self.head()
        arms_start = len(self.parts)
        self.arms_and_kit()
        if not self.teal:
            self.mirror_roman_equipment(arms_start)
        armature = bpy.data.armatures.new(self.name + " Skeleton")
        rig = bpy.data.objects.new(self.name + " Rig", armature)
        bpy.context.collection.objects.link(rig)
        bpy.context.view_layer.objects.active = rig
        rig.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        for name, (head, tail, parent) in self.bones.items():
            joint = armature.edit_bones.new(name)
            joint.head, joint.tail = head, tail
            if parent:
                joint.parent = armature.edit_bones[parent]
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.select_all(action="DESELECT")
        for obj, bone in self.parts:
            if bone == "CloakFold":
                anchor = obj.vertex_groups.new(name="Chest")
                fold = obj.vertex_groups.new(name="CloakFold")
                hem = obj.vertex_groups.new(name="CloakHem")
                for vertex in obj.data.vertices:
                    drape = ease((1.45 - vertex.co.z) / 0.49)
                    tip = ease((1.12 - vertex.co.z) / 0.44) * drape
                    for group, weight in ((anchor, 1.0 - drape), (fold, drape - tip), (hem, tip)):
                        if weight > 0.0:
                            group.add([vertex.index], weight, "REPLACE")
            else:
                weights = obj.vertex_groups.new(name=bone)
                weights.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
            obj.select_set(True)
        bpy.context.view_layer.objects.active = self.parts[0][0]
        bpy.ops.object.join()
        body = bpy.context.view_layer.objects.active
        body.name = self.name + " Mesh"
        skin_colors = body.data.color_attributes.get("Skin variation")
        if skin_colors:
            body.data.color_attributes.active_color = skin_colors
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
        body.parent = rig
        skin = body.modifiers.new("Soldier skin", "ARMATURE")
        skin.object = rig
        rig.select_set(True)
        bpy.context.view_layer.objects.active = rig
        return rig, body

    def mirror_roman_equipment(self, start):
        mirror = Matrix.Diagonal(Vector((-1, 1, 1, 1)))
        bpy.context.view_layer.update()
        for obj, _ in self.parts[start:]:
            obj.data.transform(mirror @ obj.matrix_world)
            obj.data.flip_normals()
            obj.matrix_world = Matrix.Identity(4)
        for name in ("LArm", "LForearm", "RArm", "RForearm", "RHand"):
            head, tail, parent = self.bones[name]
            self.bones[name] = ((-head[0], head[1], head[2]), (-tail[0], tail[1], tail[2]), parent)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.render.fps = FPS
    bpy.context.preferences.filepaths.save_version = 0
    palette = {
        "teal": material("Ford Teal Cloth", (0.021, 0.16, 0.145), roughness=0.83),
        "dark_teal": material("Ford Dark Teal", (0.018, 0.093, 0.080), roughness=0.74),
        "red": material("Ford Roman Red", (0.32, 0.041, 0.028), roughness=0.82),
        "dark_red": material("Ford Roman Shield Red", (0.27, 0.026, 0.018), roughness=0.58),
        "steel": material("Ford Worn Iron", (0.22, 0.25, 0.25), metallic=0.46, roughness=0.43),
        "bright_steel": material("Ford Polished Iron", (0.36, 0.40, 0.40), metallic=0.62, roughness=0.32),
        "bronze": material("Ford Weathered Bronze", (0.45, 0.248, 0.078), metallic=0.54, roughness=0.45),
        "gold": material("Ford Gold Trim", (0.74, 0.45, 0.121), metallic=0.54, roughness=0.38),
        "lamellar": material("Ford Lamellar Brass", (0.30, 0.18, 0.086), metallic=0.45, roughness=0.53),
        "brocade": material("Ford Brocade", (0.62, 0.36, 0.052), roughness=0.76),
        "leather": material("Ford Brown Leather", (0.133, 0.064, 0.026), roughness=0.68),
        "strap": material("Ford Leather and Ash", (0.26, 0.135, 0.073), roughness=0.60),
        "hide": material("Ford Dark Hide", (0.060, 0.035, 0.025), roughness=0.67),
        "linen": material("Ford Linen", (0.57, 0.454, 0.303), roughness=0.84),
        "skin": material("Ford Warm Skin", (0.43, 0.235, 0.13), roughness=0.57),
        "face": material("Ford Fitted Face", (0.52, 0.302, 0.199), roughness=0.56),
        "eye": material("Ford Eye Ivory", (0.61, 0.55, 0.47), roughness=0.37),
        "iris": material("Ford Brown Iris", (0.086, 0.049, 0.033), roughness=0.38),
        "hair": material("Ford Dark Hair", (0.052, 0.035, 0.028), roughness=0.76),
    }
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for name, teal in (("FordSasanian", True), ("FordRoman", False)):
        rig, mesh = Soldier(name, teal, palette).assemble()
        bpy.context.scene.frame_end = make_actions(rig, teal) - 8
        bpy.context.scene.frame_set(1)
        bpy.ops.object.select_all(action="DESELECT")
        rig.select_set(True)
        mesh.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.export_scene.fbx(filepath=str(OUTPUT / (name + ".fbx")), use_selection=True,
                                 object_types={"ARMATURE", "MESH"}, apply_unit_scale=True,
                                 apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False,
                                 use_armature_deform_only=True, bake_anim=True, bake_anim_use_nla_strips=True,
                                 bake_anim_use_all_actions=False, bake_anim_simplify_factor=0.0, colors_type="LINEAR",
                                 prioritize_active_color=True)
        rig.location.x = -0.85 if teal else 0.85
    bpy.ops.wm.save_as_mainfile(filepath=str(WORKSPACE / "blender" / "RiverFordSoldiers.blend"), compress=True)


if __name__ == "__main__":
    main()
