"""Blender 4.5: render original 3D fixtures to fixed-pivot orthographic PNG frames.

Run through Tools/run_visual_pipeline.py. These figures are pipeline fixtures,
not Mario/Link models or approved production art.
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


def cel_material(name, color):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    nodes.clear()
    diffuse = nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    shader_rgb = nodes.new("ShaderNodeShaderToRGB")
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    for element, threshold, factor in zip(
            [ramp.color_ramp.elements[0], ramp.color_ramp.elements[1],
             ramp.color_ramp.elements.new(0.8)], [0.0, 0.4, 0.8], [0.35, 0.7, 1.0]):
        element.position = threshold
        element.color = tuple(component * factor for component in color) + (1,)
    emission = nodes.new("ShaderNodeEmission")
    output = nodes.new("ShaderNodeOutputMaterial")
    links = material.node_tree.links
    links.new(diffuse.outputs[0], shader_rgb.inputs[0])
    links.new(shader_rgb.outputs[0], ramp.inputs[0])
    links.new(ramp.outputs[0], emission.inputs[0])
    links.new(emission.outputs[0], output.inputs[0])
    return material


def cube(name, location, dimensions, material, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    obj.data.materials.append(material)
    obj.parent = parent
    return obj


def create_figure(variant):
    height = 1.0 if variant == "striker" else 1.15
    body_color = (0.75, 0.16, 0.12) if variant == "striker" else (0.15, 0.55, 0.30)
    body = cel_material("Body", body_color)
    dark = cel_material("Dark", (0.10, 0.15, 0.24))
    visor = cel_material("Visor", (0.25, 0.75, 0.95))
    metal = cel_material("Metal", (0.64, 0.76, 0.91))
    root = bpy.data.objects.new("VisualBob", None)
    bpy.context.collection.objects.link(root)
    cube("Torso", (0, 0, height * 0.56), (0.34, 0.24, height * 0.34), body, root)
    cube("Helmet", (0, 0, height * 0.88), (0.28, 0.26, height * 0.24), body, root)
    cube("Visor", (0.03, -0.14, height * 0.88), (0.21, 0.035, height * 0.09), visor, root)
    for side in (-1, 1):
        cube(f"Leg_{side}", (side * 0.10, 0, height * 0.19),
             (0.13, 0.19, height * 0.28), dark)
        cube(f"Foot_{side}", (side * 0.11, -0.035, height * 0.045),
             (0.17, 0.29, height * 0.09), metal)
        cube(f"Arm_{side}", (side * 0.235, 0, height * 0.53),
             (0.12, 0.19, height * 0.30), body, root)
        cube(f"Hand_{side}", (side * 0.235, -0.025, height * 0.36),
             (0.14, 0.21, height * 0.12), metal, root)
    if variant == "sentinel":
        blade = cube("WeaponClearanceFixture", (0.43, -0.01, height * 0.36),
                     (0.055, 0.09, 0.58), metal, root)
        blade.rotation_euler[1] = -0.5
    return root


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--size", type=int, choices=(96, 128, 192), default=128)
    parser.add_argument("--variant", choices=("striker", "sentinel"), default="striker")
    parser.add_argument("--frames", type=int, default=4)
    parser.add_argument("--fps", type=int, default=8)
    parser.add_argument("--pixels-per-unit", type=float, default=64)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    if not 2 <= args.frames <= 16 or args.fps <= 0 or not math.isfinite(args.pixels_per_unit) or args.pixels_per_unit <= 0:
        parser.error("Use 2..16 sample frames, positive FPS and finite positive PPU")
    args.output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = scene.render.resolution_y = args.size
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"
    scene.render.dither_intensity = 0
    scene.render.fps = args.fps
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.world = bpy.data.worlds.new("World")
    scene.world.color = (0.05, 0.05, 0.05)
    root = create_figure(args.variant)
    for index in range(args.frames + 1):
        root.location.z = 0.012 * (1 - math.cos(2 * math.pi * index / args.frames))
        root.keyframe_insert(data_path="location", frame=index)
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.name = "FixedPivotOrthographicCamera"
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = args.size / args.pixels_per_unit
    center_z = (0.5 - 0.125) * camera.data.ortho_scale
    camera.location = (0, -8, center_z)
    camera.rotation_euler = (Vector((0, 0, center_z)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = camera
    bpy.ops.object.light_add(type="AREA", location=(-3, -4, 5))
    light = bpy.context.object
    light.data.energy = 450
    light.data.shape = "DISK"
    light.data.size = 3
    light.rotation_euler = (Vector((0, 0, 0.5)) - light.location).to_track_quat("-Z", "Y").to_euler()
    for index in range(args.frames):
        scene.frame_set(index)
        scene.render.filepath = str(args.output / f"idle_{index:04d}.png")
        bpy.ops.render.render(write_still=True)
    manifest = {
        "schema_version": 1, "blender_version": bpy.app.version_string,
        "source": "original_procedural_fixture", "character": args.variant,
        "production_art": False, "frames": args.frames, "fps": args.fps,
        "canvas": [args.size, args.size], "pixels_per_unit": args.pixels_per_unit,
        "pivot_normalized_bottom_left": [0.5, 0.125],
        "source_axes": "Blender X horizontal, Z vertical; Unity X horizontal, Y vertical",
        "camera": {"type": "ORTHO", "vertical_span": camera.data.ortho_scale,
                   "location": list(camera.location)},
        "transparent_background": True, "cel_shading": "EEVEE ShaderToRGB + constant ramp",
        "rig": "none; object transform animation only",
        "armatures": [obj.name for obj in scene.objects if obj.type == "ARMATURE"],
        "actions": [action.name for action in bpy.data.actions],
        "images": [image.filepath for image in bpy.data.images if image.source == "FILE"],
    }
    (args.output / "render_manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")


if __name__ == "__main__":
    main()
