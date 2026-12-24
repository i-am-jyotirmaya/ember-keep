"""Bake all Emberkeep outfit pieces in one background Blender process."""
import os
from pathlib import Path
import runpy
import struct
import sys
import tempfile

import numpy as np

SCRIPTS = Path(__file__).resolve().parent
EXPECTED = {f"{skin}_{part}" for skin in range(8)
            for part in ("Pip", "Mortar", "Wheel", "Ward")
            if skin or part in ("Pip", "Mortar")}


def validate(name, data):
    count, length = struct.unpack_from("<ii", data)
    if (not 3 <= count <= 65535 or length < 3 or length % 3
            or len(data) != 8 + 28 * count + 4 * length):
        raise ValueError(f"Invalid mesh header in {name}")
    vertices = np.frombuffer(data, "<f4", count * 6, 8).reshape(-1, 6)
    colors = np.frombuffer(data, "u1", count * 4, 8 + 24 * count).reshape(-1, 4)
    indices = np.frombuffer(data, "<i4", length, 8 + 28 * count).reshape(-1, 3)
    normals = vertices[:, 3:]
    if not np.isfinite(vertices).all() or np.max(abs(np.linalg.norm(normals, axis=1) - 1)) > .001:
        raise ValueError(f"Invalid position or normal in {name}")
    if not set(colors[:, 3]).issubset({240, 255}):
        raise ValueError(f"Unsupported pigment alpha in {name}")
    if indices.min() < 0 or indices.max() >= count:
        raise ValueError(f"Index out of range in {name}")
    a, b, c = vertices[indices, :3].transpose(1, 0, 2)
    facing = np.cross(b - a, c - a)
    if (facing * normals[indices].mean(axis=1)).sum(axis=1).min() < -1.e-7:
        raise ValueError(f"Face winding disagrees with normals in {name}")


def bake():
    here = Path.cwd()
    with tempfile.TemporaryDirectory(prefix="wardrobe-") as workspace:
        try:
            os.chdir(workspace)
            Path("baked").mkdir()
            for script in ("Storm.py", "Grove.py", "Finish.py", "Trim.py"):
                runpy.run_path(str(SCRIPTS / script), run_name="__main__")
            meshes = {p.stem: p.read_bytes() for p in Path("baked").glob("*.bin")}
        finally:
            os.chdir(here)
    if set(meshes) != EXPECTED:
        raise ValueError(f"Wrong list of pieces: {sorted(set(meshes) ^ EXPECTED)}")
    for name, data in meshes.items():
        validate(name, data)
    return meshes


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(args) > 1:
        raise ValueError("Supply a single output directory after --")
    destination = Path(args[0]).expanduser().resolve() if args else SCRIPTS / "Outfits"
    meshes = bake()
    destination.mkdir(parents=True, exist_ok=True)
    changed = 0
    for name, data in sorted(meshes.items()):
        path = destination / (name + ".regalia")
        if path.exists() and path.read_bytes() == data:
            continue
        path.write_bytes(data)
        changed += 1
    print(f"Validated {len(meshes)} meshes. Wrote {changed} to {destination}")


if __name__ == "__main__":
    main()
