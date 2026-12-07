"""Inspect trusted GLB/FBX model imports with Blender's actual importers."""
import argparse
import hashlib
import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector


def inspect(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.suffix.lower() == ".glb":
        result = bpy.ops.import_scene.gltf(filepath=str(path.resolve()))
    else:
        result = bpy.ops.import_scene.fbx(filepath=str(path.resolve()))
    if "FINISHED" not in result:
        raise RuntimeError(f"Importer returned {result}")
    objects = bpy.context.scene.objects
    meshes = [obj for obj in objects if obj.type == "MESH"]
    if not meshes or not any(obj.data.polygons for obj in meshes):
        raise ValueError("No mesh faces imported")
    images = [img for img in bpy.data.images if img.source == "FILE" or img.packed_file]
    # Reading dimensions causes Blender to decode images that are loaded lazily.
    image_sizes = {img.name: list(img.size) for img in images}
    missing_images = [img.name for img in images if not all(image_sizes[img.name])]
    if missing_images:
        raise ValueError(f"Missing image data: {', '.join(missing_images)}")
    corners = [obj.matrix_world @ Vector(corner) for obj in meshes for corner in obj.bound_box]
    return {
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
        "format": path.suffix[1:].upper(),
        "mesh_count": len(meshes),
        "polygon_count": sum(len(obj.data.polygons) for obj in meshes),
        "bounds_xyz": [[round(reduce(v[axis] for v in corners), 5) for axis in range(3)]
                       for reduce in (min, max)],
        "materials": sorted(mat.name for mat in bpy.data.materials),
        "images": [
            {"name": img.name, "size": image_sizes[img.name], "packed": bool(img.packed_file),
             "available": True}
            for img in sorted(images, key=lambda item: item.name)
        ],
        "armatures": [{"name": obj.name, "bones": len(obj.data.bones)}
                      for obj in objects if obj.type == "ARMATURE"],
        "actions": [{"name": action.name, "frame_range": list(action.frame_range)}
                    for action in sorted(bpy.data.actions, key=lambda item: item.name)],
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("models", nargs="+", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    report = {"blender": bpy.app.version_string, "models": {}}
    failed = False
    for path in args.models:
        try:
            if path.suffix.lower() not in {".glb", ".fbx"}:
                raise ValueError("Expected a GLB or FBX file")
            report["models"][str(path)] = inspect(path)
        except Exception as error:
            report["models"][str(path)] = {"error": str(error)}
            failed = True
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    if failed:
        raise RuntimeError(f"One or more imports failed. See {args.output}")


if __name__ == "__main__":
    main()
