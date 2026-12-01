"""Fit the extracted MPFB head and eyes to the River Ford helmet and neck."""

import json
import math
from pathlib import Path

from mathutils import Vector


SOURCE = Path(__file__).resolve().parents[1] / "references" / "ford_head_source.json"


def gaussian(value, center, width):
    return math.exp(-((value - center) / width) ** 2)


def fit(point, teal):
    x, y, z = point
    cheek = gaussian(y, 6.81, 0.45)
    jaw = gaussian(y, 6.36, 0.29)
    nose = gaussian(x, 0, 0.22) * gaussian(y, 6.96, 0.27)
    front = gaussian(z, 1.59, 0.38)
    if teal:
        x *= 1 + cheek * 0.055 + jaw * 0.092
        z += 0.069 * nose * front
    else:
        x *= 1 + jaw * 0.112
        z += 0.053 * nose * front * gaussian(y, 7.09, 0.27)
    return Vector((x * 0.103, 0.033 - z * 0.102, 1.46 + (y - 5.73) * 0.103))


def apply_uv(obj, source):
    uv = obj.data.uv_layers.new(name="MPFB UV")
    values = [value for face in source["faces"] for _, corner in face for value in source["uv"][corner]]
    uv.uv.foreach_set("vector", values)


def skin_tint(point, teal):
    x, y, z = point
    front = gaussian(z, 1.53, 0.46)
    cheek = gaussian(abs(x), 0.43, 0.19) * gaussian(y, 6.92, 0.32) * front
    lip = gaussian(x, 0, 0.29) * gaussian(y, 6.66, 0.105) * gaussian(z, 1.57, 0.19)
    lid = gaussian(abs(x), 0.32, 0.19) * gaussian(y, 7.27, 0.11) * front
    stubble = gaussian(y, 6.42, 0.33) * front * (0.27 if teal else 0.16)
    ear = gaussian(abs(x), 0.84, 0.17) * gaussian(y, 7.11, 0.36)
    variation = 0.98 + math.sin(x * 47 + y * 31 + z * 29) * 0.019
    return (variation + cheek * 0.056 - lid * 0.22 - stubble * 0.48,
            variation - cheek * 0.092 - lip * 0.26 - lid * 0.29 - stubble * 0.75 - ear * 0.12,
            variation - cheek * 0.044 - lip * 0.21 - lid * 0.24 - stubble * 0.61 - ear * 0.07, 1)


def add_beard(soldier, points, source, face_object):
    # Follow the cheek and jaw mesh, with an irregular raised edge and a longer chin.
    faces = []
    for face in source["faces"]:
        corners = [index for index, _ in face]
        matched = True
        for index in corners:
            x, y, z = source["vertices"][index]
            edge = 6.70 + min(0.39, abs(x) * 0.65) + math.sin(x * 43.1) * 0.031
            if not soldier.teal:
                edge -= 0.065
            if not (6.14 <= y <= edge and z > 0.66 and abs(x) < 0.70):
                matched = False
                break
        if matched:
            faces.append(corners)
    indices = sorted({index for face in faces for index in face})
    remap = {index: new for new, index in enumerate(indices)}
    vertices = []
    for index in indices:
        x, y, _ = source["vertices"][index]
        length = 0.0071 if soldier.teal else 0.0034
        puff = 0.0026 + length * gaussian(y, 6.38, 0.22) * gaussian(x, 0, 0.46)
        puff *= 1 + 0.16 * math.sin(x * 66 + y * 17)
        vertices.append(points[index] + face_object.data.vertices[index].normal * puff)
    soldier.mesh("Natural beard along the jaw", "Head", "hair", vertices,
                 [tuple(remap[index] for index in face) for face in faces], smooth=True)
    for sign in (-1, 1):
        x = sign
        soldier.tube("Mustache", "Head", "hair",
                     [(x * 0.003, -0.126, 1.565), (x * 0.012, -0.125, 1.564),
                      (x * 0.023, -0.119, 1.561), (x * 0.032, -0.111, 1.554)],
                     [0.0022, 0.0030, 0.0026, 0.0007], 8)


def add_head(soldier):
    parts = json.loads(SOURCE.read_text(encoding="utf-8"))["parts"]
    head = parts["body"]
    points = [fit(vertex, soldier.teal) for vertex in head["vertices"]]
    faces = [tuple(index for index, _ in face) for face in head["faces"]]
    face = soldier.mesh("Fitted adult face and neck", "Head", "face", points, faces, smooth=True)
    apply_uv(face, head)
    colors = face.data.color_attributes.new(name="Skin variation", type="FLOAT_COLOR", domain="POINT")
    rgba = [v for point in head["vertices"] for v in skin_tint(point, soldier.teal)]
    colors.data.foreach_set("color", rgba)
    face.data.color_attributes.active_color = colors
    add_beard(soldier, points, head, face)

    for label in ("helper-l-eye", "helper-r-eye"):
        eye = parts[label]
        points = [fit(vertex, soldier.teal) for vertex in eye["vertices"]]
        faces = [tuple(index for index, _ in face) for face in eye["faces"]]
        shell = soldier.mesh("Eye", "Head", "eye", points, faces, smooth=True)
        apply_uv(shell, eye)
        center = sum(points, Vector((0, 0, 0))) / len(points)
        center.y = min(point.y for point in points) + 0.0007
        center.z -= 0.0006
        soldier.ellipsoid("Dark iris", "Head", "iris", center, (0.0050, 0.0016, 0.0048), 18, 8)
        soldier.ellipsoid("Pupil", "Head", "hair", center - Vector((0, 0.0009, 0)),
                          (0.0027, 0.0012, 0.0027), 12, 8)
        sign = 1 if center.x > 0 else -1
        soldier.tube("Brow", "Head", "hair", [
            (sign * 0.016, -0.117, 1.635), (sign * 0.027, -0.111, 1.639),
            (sign * 0.039, -0.102, 1.639), (sign * 0.052, -0.087, 1.634)
        ], [0.0015, 0.0024, 0.0019, 0.0005], sides=7)
