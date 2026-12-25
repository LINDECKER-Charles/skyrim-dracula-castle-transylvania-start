"""The emblem of the add-on: the castle and its hanging towers in a crescent moon, modelled here, without any file of the game
or of the mods.

Run by Blender in background mode, writes emblem.png with a transparent background:
    blender -b --factory-startup --python-exit-code 3 --python tools/visuals/emblem.py -- docs/images [--device cpu|gpu]
"""
import argparse
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SIZE, SAMPLES = 900, 96
TARGET, LIFT, SPAN = Vector((0, 0, 0.16)), 6, 3.7  # what the camera looks at, its angle in degrees, the width it sees
LENS, SENSOR = 85, 36
# Place, size, power and colour of the lamps: key, cold edge, warm edge, fill.
LAMPS = [((-4, -5, 4.5), (3, 3), 620, (1.0, 0.86, 0.66)), ((5, 1.5, 2), (1.2, 5), 520, (0.60, 0.80, 1.0)),
         ((-3.5, 4, 3), (1.5, 4), 380, (1.0, 0.92, 0.8)), ((1.5, -6, -1.5), (4, 1), 70, (1.0, 0.8, 0.6))]

GROUND = -1.02  # height of the rock the castle stands on
# Side, foot and top of each tower, its radius, the height of its roof, the length of the point it hangs by.
TOWERS = [(-0.27, GROUND, 0.34, 0.15, 0.62, 0), (0.27, GROUND, 0.62, 0.15, 0.62, 0),
          (-0.80, -0.42, 0.74, 0.14, 0.58, 0.42), (0.82, -0.14, 1.02, 0.14, 0.58, 0.42)]
BRIDGES = [((-0.68, 0.04), (-0.40, 0.0)), ((0.40, 0.30), (0.70, 0.36))]


# ---------------------------------------------------------------------------------------------------------- materials
def add(tree, kind, inputs=None, **props):
    """A node; `inputs` holds values or sockets to link."""
    node = tree.nodes.new(kind)
    for key, value in props.items():
        setattr(node, key, value)
    for key, value in (inputs or {}).items():
        if isinstance(value, bpy.types.NodeSocket):
            tree.links.new(value, node.inputs[key])
        else:
            node.inputs[key].default_value = value
    return node


def ramp(tree, value, low, high):
    return add(tree, "ShaderNodeMapRange", {"Value": value, "From Min": low, "From Max": high}).outputs[0]


def blend(tree, factor, a, b):
    a, b = ((*c, 1) if isinstance(c, tuple) else c for c in (a, b))
    return add(tree, "ShaderNodeMix", {0: factor, 6: a, 7: b}, data_type="RGBA").outputs[2]


def shader(name):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    return material, material.node_tree, material.node_tree.nodes["Principled BSDF"]


def metal(name, colour, patina, edge, roughness):
    """Worn metal: patina in patches and in the hollows, bare on the edges."""
    material, tree, surface = shader(name)
    where = add(tree, "ShaderNodeTexCoord").outputs["Object"]
    patches = add(tree, "ShaderNodeTexNoise", {"Vector": where, "Scale": 5.5, "Detail": 12.0, "Roughness": 0.78}).outputs[0]
    grain = add(tree, "ShaderNodeTexNoise", {"Vector": where, "Scale": 26.0, "Detail": 6.0, "Roughness": 0.7}).outputs[0]
    hollow = add(tree, "ShaderNodeAmbientOcclusion", {"Distance": 0.22}, samples=8).outputs["AO"]
    rounded = add(tree, "ShaderNodeBevel", {"Radius": 0.035}, samples=6).outputs[0]
    facing = add(tree, "ShaderNodeVectorMath", {0: add(tree, "ShaderNodeNewGeometry").outputs["Normal"], 1: rounded},
                 operation="DOT_PRODUCT").outputs["Value"]

    stained = tuple(c * 0.34 + p * 0.66 for c, p in zip(colour, patina))
    base = blend(tree, ramp(tree, patches, 0.62, 0.36), colour, stained)
    base = blend(tree, ramp(tree, hollow, 0.75, 0.25), base, patina)
    base = blend(tree, ramp(tree, facing, 0.995, 0.90), base, edge)
    tree.links.new(base, surface.inputs["Base Color"])
    rough = add(tree, "ShaderNodeMapRange", {"Value": grain, "From Min": 0.3, "From Max": 0.7,
                                             "To Min": roughness, "To Max": roughness + 0.26}).outputs[0]
    tree.links.new(rough, surface.inputs["Roughness"])
    bump = add(tree, "ShaderNodeBump", {"Height": grain, "Strength": 0.16, "Distance": 0.03}).outputs[0]
    tree.links.new(bump, surface.inputs["Normal"])
    surface.inputs["Metallic"].default_value = 1.0
    return material


def lit_glass(name, colour, strength):
    material, _, surface = shader(name)
    surface.inputs["Base Color"].default_value = surface.inputs["Emission Color"].default_value = (*colour, 1)
    surface.inputs["Emission Strength"].default_value = strength
    surface.inputs["Roughness"].default_value, surface.inputs["Metallic"].default_value = 0.22, 0.6
    return material


def materials():
    return {"brass": metal("brass", (0.83, 0.52, 0.17), (0.16, 0.085, 0.03), (1.0, 0.80, 0.42), 0.24),
            "gold": metal("gold", (0.95, 0.62, 0.20), (0.32, 0.17, 0.05), (1.0, 0.86, 0.50), 0.20),
            "iron": metal("iron", (0.20, 0.20, 0.21), (0.05, 0.045, 0.04), (0.62, 0.62, 0.64), 0.36),
            "moon": metal("moon", (0.78, 0.25, 0.11), (0.22, 0.06, 0.03), (1.0, 0.55, 0.36), 0.30),
            "ruby": lit_glass("ruby", (0.38, 0.003, 0.005), 0.22)}


# ----------------------------------------------------------------------------------------------------------- geometry
def turn(x=0, y=0, z=0):
    return Euler([math.radians(v) for v in (x, y, z)]).to_matrix().to_4x4()


def move(x=0, y=0, z=0):
    return Matrix.Translation((x, y, z))


def solid(verts, faces, material, place, bevel):
    mesh = bpy.data.meshes.new("part")
    mesh.from_pydata(verts, [], faces)
    work = bmesh.new()
    work.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(work, faces=work.faces)
    work.to_mesh(mesh)
    work.free()
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.materials.append(material)
    part = bpy.data.objects.new("part", mesh)
    part.matrix_world = place
    bpy.context.scene.collection.objects.link(part)
    edges = part.modifiers.new("bevel", "BEVEL")
    edges.width, edges.segments, edges.limit_method, edges.angle_limit = bevel, 3, "ANGLE", math.radians(32)
    part.modifiers.new("normals", "WEIGHTED_NORMAL").keep_sharp = True


def lathe(profile, material, place, ring=False, turns=128, bevel=0.012):
    """`profile`: (radius, height) points turned around Z, joined end to end for a ring, capped otherwise."""
    count = len(profile)
    angles = [math.tau * i / turns for i in range(turns)]
    verts = [(r * math.cos(a), r * math.sin(a), z) for a in angles for r, z in profile]
    faces = [(i * count + j, (i + 1) % turns * count + j, (i + 1) % turns * count + (j + 1) % count, i * count + (j + 1) % count)
             for i in range(turns) for j in range(count if ring else count - 1)]
    if not ring:
        faces += [tuple(i * count + end for i in range(turns)) for end in (0, count - 1)]
    solid(verts, faces, material, place, bevel)


def plate(outline, thick, material, place=Matrix(), bevel=0.02):
    """`outline`: (x, z) points, given a thickness along Y."""
    n = len(outline)
    verts = [(x, y, z) for y in (-thick / 2, thick / 2) for x, z in outline]
    faces = [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    solid(verts, faces, material, place, bevel)


def arc(x, z, radius, start, end, steps=120):
    angles = [math.radians(start + (end - start) * i / steps) for i in range(steps + 1)]
    return [(x + radius * math.cos(a), z + radius * math.sin(a)) for a in angles]


def crescent(material, outer=1.42, inner=1.23, shift=Vector((0.24, 0.27))):
    """A disc cut by a smaller one, `shift` away: both arcs end where the circles cross."""
    apart, toward = shift.length, math.degrees(math.atan2(shift.y, shift.x))
    along = (outer ** 2 - inner ** 2 + apart ** 2) / (2 * apart)
    a, b = (math.degrees(math.acos(v)) for v in (along / outer, (along - apart) / inner))
    rim = arc(0, 0, outer, toward + a, toward + 360 - a)
    cut = arc(*shift, inner, toward + 360 - b, toward + b)[1:-1]
    plate(rim + cut, 0.20, material, move(y=0.12), 0.035)


def tower(kit, x, low, high, radius, peak, hang):
    place, eaves = move(x), high + 0.24
    foot = ([(0.004, low - hang), (radius * 0.55, low - hang * 0.35), (radius * 1.28, low)] if hang else
            [(radius * 1.12, low), (radius * 1.12, low + 0.06)])
    lathe(foot + [(radius, low + 0.09), (radius, high), (radius * 1.32, high + 0.12), (radius * 1.32, eaves), (radius * 1.05, eaves)],
          kit["brass"], place, turns=48)
    lathe([(radius * 1.18, eaves), (radius * 0.42, eaves + peak * 0.52), (0.006, eaves + peak)], kit["iron"], place, turns=48, bevel=0.004)
    for i in range(8):
        half = radius * 0.24
        plate([(-half, 0), (half, 0), (half, 0.11), (-half, 0.11)], 0.05, kit["brass"],
              place @ turn(z=45 * i + 22.5) @ move(0, -radius * 1.27, high + 0.22), 0.006)
    for i in range(math.ceil((high - low - 0.44) / 0.42)):
        plate([(-0.035, 0), (0.035, 0), (0.035, 0.13), (0, 0.19), (-0.035, 0.13)], 0.04, kit["ruby"],
              place @ move(0, -radius, low + 0.34 + 0.42 * i), 0.004)


def bridge(material, start, end):
    """A deck between two towers, over an arch."""
    (x0, z0), (x1, z1) = start, end
    steps = [i / 16 for i in range(17)]
    under = [(x0 + (x1 - x0) * t, z0 + (z1 - z0) * t - 0.17 + 0.10 * math.sin(math.pi * t)) for t in steps]
    plate([*under, end, start], 0.12, material, bevel=0.008)


def castle(kit):
    crescent(kit["moon"])
    lathe([(0.10, GROUND - 0.24), (0.44, GROUND - 0.16), (0.66, GROUND), (0.60, GROUND + 0.06)], kit["brass"], Matrix())
    for x, low, high, radius, peak, hang in TOWERS:
        tower(kit, x, low, high, radius, peak, hang)
    for start, end in BRIDGES:
        bridge(kit["brass"], start, end)
    plate([(-0.24, GROUND), (0.24, GROUND), (0.24, -0.34), (0, 0.10), (-0.24, -0.34)], 0.30, kit["brass"], move(y=-0.06))
    plate([(-0.09, 0), (0.09, 0), (0.09, 0.20), (0, 0.31), (-0.09, 0.20)], 0.05, kit["iron"], move(0, -0.21, GROUND + 0.05), 0.01)
    lathe([(0.135, 0), (0.135, 0.05), (0.001, 0.05)], kit["ruby"], move(0, -0.20, -0.40) @ turn(x=90), bevel=0.006)
    lathe([(0.1325, -0.05), (0.1675, -0.05), (0.1675, 0.05), (0.1325, 0.05)], kit["gold"], move(0, -0.22, -0.40) @ turn(x=90),
          ring=True, bevel=0.014)


# ------------------------------------------------------------------------------------------------------------- studio
def aim(thing, at, target):
    thing.location = at
    thing.rotation_euler = (target - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(thing)


def studio():
    scene = bpy.context.scene
    lift = math.radians(LIFT)
    scene.camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.camera.data.lens, scene.camera.data.sensor_width = LENS, SENSOR
    aim(scene.camera, TARGET + Vector((0, -math.cos(lift), math.sin(lift))) * SPAN * LENS / SENSOR, TARGET)
    for at, size, power, colour in LAMPS:
        lamp = bpy.data.lights.new("lamp", "AREA")
        lamp.shape, lamp.size, lamp.size_y, lamp.energy, lamp.color = "RECTANGLE", *size, power, colour
        aim(bpy.data.objects.new("lamp", lamp), at, TARGET)
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    tree = scene.world.node_tree
    up = add(tree, "ShaderNodeSeparateXYZ", {"Vector": add(tree, "ShaderNodeTexCoord").outputs["Generated"]}).outputs[2]
    sky = blend(tree, ramp(tree, up, -0.25, 0.55), (0.030, 0.020, 0.012), (0.42, 0.46, 0.52))
    tree.links.new(sky, tree.nodes["Background"].inputs["Color"])
    tree.nodes["Background"].inputs["Strength"].default_value = 0.7


def settings(device):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    if device == "gpu":
        cycles = bpy.context.preferences.addons["cycles"].preferences
        cycles.compute_device_type = "OPTIX"
        cycles.get_devices()
        for found in cycles.devices:
            found.use = found.type == "OPTIX"
    scene.cycles.device = device.upper()
    scene.cycles.samples, scene.cycles.use_denoising, scene.cycles.max_bounces = SAMPLES, True, 6
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGBA"
    scene.view_settings.look, scene.view_settings.exposure = "AgX - Medium High Contrast", 0.35


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("out", type=Path)
    parser.add_argument("--device", choices=("cpu", "gpu"), default="cpu")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    args.out.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    settings(args.device)
    studio()
    castle(materials())
    bpy.context.scene.render.filepath = str((args.out / "emblem.png").resolve())
    bpy.ops.render.render(write_still=True)
    print("rendered emblem", flush=True)


main()
