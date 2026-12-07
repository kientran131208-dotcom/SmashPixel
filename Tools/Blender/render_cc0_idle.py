"""Prepare the two Phase 03 source models and render their authored idle clips."""
import argparse
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

SOURCE = Path(__file__).resolve().parents[1] / "AssetSamples/Phase03"
PPU = 64
PIVOT_Y = 0.125
SAMPLE_COUNT = 12


def set_frame(scene, frame):
    integer = math.floor(frame)
    scene.frame_set(integer, subframe=frame - integer)


def vertices(objects):
    graph = bpy.context.evaluated_depsgraph_get()
    for original in objects:
        obj = original.evaluated_get(graph)
        yield from (obj.matrix_world @ vertex.co for vertex in obj.data.vertices)


def select_idle(objects, knight):
    matches = [a for a in bpy.data.actions if a.name.split("|")[-1].lower() == "idle"]
    if len(matches) != 1:
        raise ValueError("Expected exactly one source idle action")
    action = matches[0]
    bindings = []
    for obj in objects:
        data = obj.animation_data
        if data is None:
            continue
        slot = action.slots[0] if knight and obj.type == "ARMATURE" else next(
            (strip.action_slot for track in data.nla_tracks for strip in track.strips
             if strip.action == action), None
        )
        for track in data.nla_tracks:
            track.mute = True
        data.action = action if slot else None
        if slot:
            data.action_slot = slot
            bindings.append(obj.name)
    if not bindings:
        raise ValueError("Idle has no target bindings")
    return action, bindings


def add_sword(rig, scene):
    existing = set(scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE / "Quaternius/sword.fbx"))
    sword, = [obj for obj in scene.objects if obj not in existing and obj.type == "MESH"]
    scene.view_layers[0].update()
    # FBX geometry keeps the hilt near its origin and the blade extends along +Z.
    mesh_transform = sword.matrix_world.copy()
    sword.data.transform(mesh_transform)
    sword.parent = None
    sword.matrix_world = Matrix.Identity(4)
    hand = rig.pose.bones["Fist.R"]
    grip = rig.matrix_world @ hand.head.lerp(hand.tail, 0.5)
    orientation = Vector((-0.85, -0.10, 0.48)).to_track_quat("Z", "Y").to_matrix().to_4x4()
    sword_height = max(v.co.z for v in sword.data.vertices) - min(v.co.z for v in sword.data.vertices)
    placement = Matrix.Translation(grip) @ orientation @ Matrix.Scale(0.66 / sword_height, 4)
    sword.parent = rig
    sword.parent_type = "BONE"
    sword.parent_bone = hand.name
    scene.view_layers[0].update()
    sword.matrix_world = placement
    return sword, hand.name


def apply_cel(material, brightness):
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    base = shader.inputs["Base Color"]
    diffuse = nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    lighting = nodes.new("ShaderNodeShaderToRGB")
    bands = nodes.new("ShaderNodeValToRGB")
    bands.color_ramp.interpolation = "CONSTANT"
    bands.color_ramp.elements[0].color = (0.48, 0.48, 0.53, 1)
    bands.color_ramp.elements[1].position = 0.48
    bands.color_ramp.elements[1].color = (0.8, 0.8, 0.85, 1)
    bands.color_ramp.elements.new(0.83).color = (1, 1, 1, 1)
    multiply = nodes.new("ShaderNodeMixRGB")
    multiply.blend_type = "MULTIPLY"
    multiply.inputs[0].default_value = 1
    multiply.inputs[1].default_value = base.default_value
    if base.is_linked:
        source = base.links[0].from_socket
        links.new(source, multiply.inputs[1])
        if source.node.type == "TEX_IMAGE":
            source.node.interpolation = "Closest"
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = brightness
    output = next(node for node in nodes if node.type == "OUTPUT_MATERIAL" and node.is_active_output)
    links.new(diffuse.outputs[0], lighting.inputs[0])
    links.new(lighting.outputs[0], bands.inputs[0])
    links.new(bands.outputs[0], multiply.inputs[2])
    links.new(multiply.outputs[0], emission.inputs[0])
    links.new(emission.outputs[0], output.inputs["Surface"])


def prepare(scene, variant):
    knight = variant == "knight"
    source = "Quaternius/knight.fbx" if knight else "Kenney/character.glb"
    importer = bpy.ops.import_scene.fbx if knight else bpy.ops.import_scene.gltf
    importer(filepath=str(SOURCE / source))
    objects = list(scene.objects)
    meshes = [obj for obj in objects if obj.type == "MESH"]
    action, bindings = select_idle(objects, knight)
    start, end = action.frame_range
    set_frame(scene, start)
    body = list(vertices(meshes))
    ground = min(v.z for v in body)
    center = (min(v.x for v in body) + max(v.x for v in body)) / 2
    height = 1.10 if knight else 0.94
    scale = height / (max(v.z for v in body) - ground)
    root = bpy.data.objects.new("FighterFootPivot", None)
    scene.collection.objects.link(root)
    for obj in objects:
        if obj.parent is None:
            obj.parent = root
    root.scale = (scale,) * 3
    root.location = (-center * scale, 0, -ground * scale)
    scene.view_layers[0].update()
    socket = None
    sword = None
    if knight:
        rig, = [obj for obj in objects if obj.type == "ARMATURE"]
        sword, socket = add_sword(rig, scene)
        meshes.append(sword)
    # Pack the Kenney palette so the prepared scene can be opened independently.
    bpy.ops.file.pack_all()
    brightness = 2.1 if knight else 1.0
    materials = {slot.material for mesh in meshes for slot in mesh.material_slots if slot.material}
    for material in sorted(materials, key=lambda item: item.name):
        apply_cel(material, brightness)
    return meshes, sword, {
        "source": source, "action": action.name, "bindings": bindings,
        "source_range": [start, end], "source_fps": scene.render.fps / scene.render.fps_base,
        "body_height_world": height, "scale": scale, "foot_pivot": [0, 0, 0],
        "sword_socket": socket, "sword_source": "Quaternius/sword.fbx" if knight else None,
        "cel_brightness": brightness,
    }


def setup_render(scene):
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.film_transparent = True
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.dither_intensity = 0
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("IdlePreviewWorld")
    scene.world.color = (0.06,) * 3
    bpy.ops.object.camera_add(rotation=(math.pi / 2, 0, 0))
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    bpy.ops.object.light_add(type="AREA", location=(-2, -3, 4))
    light = bpy.context.object
    light.data.energy = 350
    light.data.size = 2
    light.rotation_euler = (Vector((0, 0, 0.5)) - light.location).to_track_quat("-Z", "Y").to_euler()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    for variant in ("robot", "knight"):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene = bpy.context.scene
        meshes, sword, report = prepare(scene, variant)
        setup_render(scene)
        start, end = report["source_range"]
        samples = [start + (end - start) * i / SAMPLE_COUNT for i in range(SAMPLE_COUNT)]
        scene.frame_start, scene.frame_end = math.floor(start), math.ceil(end)
        extents = []
        grips = []
        for frame in samples:
            set_frame(scene, frame)
            points = list(vertices(meshes))
            extents.append([min(v.x for v in points), min(v.z for v in points),
                            max(v.x for v in points), max(v.z for v in points)])
            if sword:
                grips.append(tuple(sword.matrix_world.translation))
        if sword and max((Vector(p) - Vector(grips[0])).length for p in grips) < 0.001:
            raise ValueError("Sword does not follow the animated hand")
        folder = output / variant
        for size in (96, 128, 192):
            frames = folder / str(size)
            frames.mkdir(parents=True)
            span = size / PPU
            lower = -span * PIVOT_Y
            margin = 2 / PPU
            if any(x0 < -span / 2 + margin or x1 > span / 2 - margin or
                   z0 < lower + margin or z1 > lower + span - margin
                   for x0, z0, x1, z1 in extents):
                raise ValueError(f"{variant}: idle geometry exceeds {size}px canvas margin: {extents}")
            scene.camera.location = (0, -8, span * (0.5 - PIVOT_Y))
            scene.camera.data.ortho_scale = span
            scene.render.resolution_x = scene.render.resolution_y = size
            for index, frame in enumerate(samples):
                set_frame(scene, frame)
                scene.render.filepath = str(frames / f"idle_{index:04d}.png")
                bpy.ops.render.render(write_still=True)
        set_frame(scene, start)
        scene.camera.data.ortho_scale = 128 / PPU
        scene.camera.location.z = (128 / PPU) * (0.5 - PIVOT_Y)
        scene.render.resolution_x = scene.render.resolution_y = 128
        scene.render.filepath = "//idle_preview"
        bpy.ops.wm.save_as_mainfile(filepath=str(folder / f"{variant}_idle.blend"))
        report.update({"sample_frames": samples, "sample_count": SAMPLE_COUNT,
                       "loop_seconds": (end - start) / report["source_fps"], "canvases": [96, 128, 192],
                       "pixels_per_unit": PPU, "normalized_pivot": [0.5, PIVOT_Y],
                       "bounds_xz": extents, "sword_grip_positions": grips,
                       "blender_version": bpy.app.version_string})
        (folder / "render_manifest.json").write_text(json.dumps(report, indent=2) + "\n")


if __name__ == "__main__":
    main()
