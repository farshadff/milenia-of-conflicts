"""Extract the visible head and eye geometry from the CC0 MPFB hm08 base OBJ.

Run this with Python and the original base.obj as the only argument. The
extracted source is committed beside the Blender scripts for offline rebuilds.
"""

import json
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SOURCE = "https://github.com/makehumancommunity/mpfb2/blob/d9648f3257a0b9712281d466245f30d656250154/src/mpfb/data/3dobjs/base.obj"
PARTS = {"body", "helper-l-eye", "helper-r-eye"}


def main(path):
    vertices, uv = [], []
    faces = {name: [] for name in sorted(PARTS)}
    group = None
    for line in Path(path).read_text(encoding="utf-8").splitlines():
        fields = line.split()
        if not fields:
            continue
        if fields[0] == "v":
            vertices.append([float(value) for value in fields[1:4]])
        elif fields[0] == "vt":
            uv.append([float(value) for value in fields[1:3]])
        elif fields[0] == "g":
            group = fields[1]
        elif fields[0] == "f" and group in PARTS:
            corners = [tuple(int(value) - 1 for value in item.split("/")[:2]) for item in fields[1:]]
            if group == "body" and any(vertices[index][1] < 5.73 for index, _ in corners):
                continue
            faces[group].append(corners)

    subsets = {}
    for group, items in faces.items():
        points = sorted({index for face in items for index, _ in face})
        texels = sorted({index for face in items for _, index in face})
        index_map = {index: new for new, index in enumerate(points)}
        uv_map = {index: new for new, index in enumerate(texels)}
        subsets[group] = {
            "vertices": [vertices[i] for i in points],
            "uv": [uv[i] for i in texels],
            "faces": [[(index_map[v], uv_map[t]) for v, t in face] for face in items],
        }
    if not all(subset["faces"] for subset in subsets.values()):
        raise ValueError("The expected MPFB body and eye groups are missing")

    output = ROOT / "references" / "ford_head_source.json"
    output.parent.mkdir(exist_ok=True)
    output.write_text(json.dumps({"source": SOURCE, "license": "CC0-1.0", "parts": subsets},
                                 separators=(",", ":")) + "\n", encoding="utf-8")
    print(output)


if __name__ == "__main__":
    main(sys.argv[1])
