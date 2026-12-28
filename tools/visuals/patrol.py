"""Render the east and west patrols from the existing Solitude scene with Blender and PyNifly.

Prepare the cache as in scenes.py with --only solitude-after --no-render, or reuse its work/scenes folder.
In Blender's background mode with PYNIFLY set as for castle3d.py, run from the project root:

    blender -b --factory-startup --python-exit-code 3 --python tools/visuals/patrol.py -- work/scenes --extract --final

--extract reads the actors from the vanilla archives using the Release build of GameAssets.
An optional --game DIR overrides its auto-detection. Without --final the output is a small draft.
All new files go in work/renders. The .blend and its textures stay untouched.

The game chooses clothing from DLC1vampireOutfit. These views use DLC1ArmorVampireArmorRed and
DLC1ArmorVampireBoots with the vanilla female meshes at weight 100. Hair, skin, eyes and lighting
are approximated for Cycles. The tome stays in inventory. Hounds turn slightly toward the leader.
"""

import argparse
import json
import math
import subprocess
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import castle3d as c

ROOT = HERE.parents[1]
OUT = ROOT / "work" / "renders"
DATA = OUT / "data"


def extract(game, exporter):
    """Read only the art and movement tracks used for these views."""
    patterns = [
        r"^meshes/actors/character/(character assets female/skeleton_female|animations/female/mt_walkforward)\.hkx$",
        r"^meshes/actors/canine/(character assets wolf/skeleton|animations/walkforward_wolf)\.hkx$",
        r"^meshes/actors/character/facegendata/facegeom/skyrim\.esm/00033(424|15a)\.nif$",
        r"^meshes/actors/character/character assets/femalehands_1\.nif$",
        r"^meshes/dlc01/actors/vampiredog/vampiredog\.nif$",
        r"^meshes/dlc01/clothes/vampire/vampire(bootsf|robesf_alt)_1\.nif$",
        r"^textures/dlc01/clothes/vampire/(boots|robesf_alt)(_n|_v3)?\.dds$",
        r"^textures/dlc01/actors/vampiredog/vampiredog(_[mng])?\.dds$",
        r"^textures/effects/(fxbrightfash01_blur|candleglow01)\.dds$",
        r"^textures/actors/character/female/female(head(vampire)?|hands_1|body_1)(_(msn|s|sk))?\.dds$",
        r"^textures/actors/character/eyes/(eyevampire_0[12]|eyebrown_n|eyeenvironmentmask_m)\.dds$",
        r"^textures/actors/character/femalebrows/femalebrow_(01|05|n)\.dds$",
        r"^textures/actors/character/(mouth/mouthhuman|hair/hairlong)(_n)?\.dds$",
    ]
    exe = exporter or HERE / "GameAssets/bin/Release/net10.0/GameAssets.exe"
    subprocess.run(
        [exe, "extract", "--out", DATA, *(["--game", game] if game else []), *patterns], check=True, cwd=ROOT
    )


parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("cache", type=Path)
parser.add_argument("--extract", action="store_true")
parser.add_argument("--game", type=Path)
parser.add_argument("--exporter", type=Path, help="override GameAssets.exe, e.g. for an existing build")
parser.add_argument("--final", action="store_true")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
if args.extract:
    extract(args.game, args.exporter)
cache = args.cache
draft = not args.final
place = c.Place(cache / "solitude", cache / "solitude.blend", draft)
scene = place.scene
meshes = c.Meshes(DATA, c.Materials(DATA))
poses = c.Poses(DATA)
base = json.loads((HERE / "shots.json").read_text())["solitude"]["shots"][1]
place.show(base, {"castle": 0})
bpy.context.view_layer.update()


def stride(animal, phase):
    """Sample local bone tracks, then compose the pose in model coordinates."""
    folder = DATA / "meshes/actors" / ("canine" if animal else "character")
    skeleton, movement = (
        ("character assets wolf/skeleton.hkx", "walkforward_wolf")
        if animal
        else ("character assets female/skeleton_female.hkx", "female/mt_walkforward")
    )
    bones = poses.hkx.load_skyrim_skeleton(str(folder / skeleton))
    anim = poses.hkx.load_skyrim_animation(str(folder / "animations" / (movement + ".hkx")))
    local = [(p.translation, p.rotation, p.scale) for p in bones.reference_pose]
    for track, bone in enumerate(anim.track_to_bone_indices or range(len(anim.tracks))):
        t = anim.tracks[track]
        local[bone] = tuple(
            seq[round((len(seq) - 1) * phase)] if seq else rest
            for seq, rest in zip((t.translations, t.rotations, t.scales), local[bone])
        )
    world = []
    pose = {}
    for name, parent, (t, q, s) in zip(bones.bones, bones.parents, local):
        own = Matrix.LocRotScale(Vector(t[:3]), Quaternion((q[3], q[0], q[1], q[2])), Vector(s[:3]))
        world.append(world[parent] @ own if parent >= 0 else own)
        pose[name] = world[-1]
    return pose


def ground(x, y):
    top = Vector((x * 0.01, y * 0.01, -128))
    for obj in bpy.data.collections["land"].objects:
        if obj.name == "sea":
            continue
        hit, p, _, _ = obj.ray_cast(top, (0, 0, -1))
        if hit:
            return p.z * 100
    raise ValueError((x, y))


def actor(name, files, point, heading, phase, scale=1, *, dunmer=False):
    pose = stride(len(files) == 1, phase)
    active.append(pose)  # Meshes.get keys the cache by the identity of this dictionary.
    parts = []
    for model in files:
        swaps = (
            [{"shape": "vampire_robes_alt", "maps": ["textures/dlc01/clothes/vampire/robesf_alt_v3.dds"]}]
            if "robes" in model
            else []
        )
        mesh = meshes.get("meshes/" + model + ".nif", swaps, pose)
        if mesh is None:
            raise ValueError(meshes.failed)
        obj = bpy.data.objects.new(name + " " + Path(model).stem, mesh)
        scene.collection.objects.link(obj)
        parts.append(obj)
        for i, material in enumerate(mesh.materials):
            if material.get("styled"):
                continue
            mat = material.copy()
            mat["styled"] = True
            mesh.materials[i] = mat
            nodes, links = mat.node_tree.nodes, mat.node_tree.links
            bsdf = next((n for n in nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bsdf is None:
                continue
            names = [node.image.filepath.lower() for node in nodes if node.type == "TEX_IMAGE"]
            tint = None
            if any("hairlong.dds" in p for p in names):
                tint = (0.058, 0.065, 0.08) if dunmer else (0.35, 0.39, 0.45)
            if any(any(k in p for k in ("femalehead", "femalebody", "femalehands")) for p in names):
                tint = (0.50, 0.49, 0.50) if dunmer else (0.97, 0.86, 0.81)
            if tint:
                colour = bsdf.inputs["Base Color"]
                links.new(c.Materials.multiply(nodes, links, colour.links[0].from_socket, tint), colour)
            if any("eyevampire_" in p for p in names):
                links.new(bsdf.inputs["Base Color"].links[0].from_socket, bsdf.inputs["Emission Color"])
                bsdf.inputs["Emission Strength"].default_value = 2.2
            if any("vampiredog.dds" in p for p in names):
                bsdf.inputs["Roughness"].default_value = 0.59
                for link in list(bsdf.inputs["Metallic"].links):
                    links.remove(link)
                bsdf.inputs["Metallic"].default_value = 0.06
    # Orient the paws on the slope, then set the lowest contact just inside the LAND mesh.
    x0, y0 = point
    world = c.placement((x0, y0, 0), (0, 0, math.radians(heading)), scale)
    if len(files) == 1:
        gradient = [(ground(x0 + a, y0 + b) - ground(x0 - a, y0 - b)) / 90 for a, b in [(45, 0), (0, 45)]]
        slope = Vector((0, 0, 1)).rotation_difference(Vector((-gradient[0], -gradient[1], 1)))
        world = (
            Matrix.Translation(world.translation)
            @ slope.to_matrix().to_4x4()
            @ Matrix.Translation(-world.translation)
            @ world
        )
    contacts = [world @ v.co for obj in parts for v in obj.data.vertices if v.co.z < 3.8]
    z = max(ground(v.x * 100, v.y * 100) - v.z * 100 for v in contacts) - 1.5
    world.translation.z = z * 0.01
    for obj in parts:
        obj.matrix_world = world
    print(name, point, z, flush=True)


active = []
dog = ["dlc01/actors/vampiredog/vampiredog"]
woman = [
    "dlc01/clothes/vampire/vampirerobesf_alt_1",
    "dlc01/clothes/vampire/vampirebootsf_1",
    "actors/character/character assets/femalehands_1",
]
# Replace flat cloud effects that intersect the camera with the volumetric mist of the shot.
for o in bpy.data.objects:
    if any(key in o.get("editorId", "").lower() for key in ("mist", "cloudshape", "fog")):
        o.hide_render = True


# EncVampire01DarkElfF and EncVampire01NordF with the two DLC1encDeathHound flanking each.
def render_group(face, x, y, heading, scale):
    z = ground(x, y)
    actor(
        "Courier",
        woman + ["actors/character/facegendata/facegeom/skyrim.esm/" + face],
        (x, y),
        heading,
        0.13,
        scale,
        dunmer=face == "0003315a",
    )

    def loc(dx, dy, dz=0):
        return [x + dx, y + dy, z + dz] if heading == 180 else [x - dy, y + dx, z + dz]

    actor("West", dog, loc(-90, 160)[:2], heading - 17, 0.48)
    actor("East", dog, loc(100 if heading == 180 else 90, 160)[:2], heading + 19, 0.79)
    if meshes.failed:
        raise ValueError(meshes.failed)
    base["sky"].update(
        moon=([1, 25] if heading == 180 else [-68, 21]),
        moonSize=4.8,
        lights=[[heading - 53, 35, 3.2, [0.62, 0.73, 1]], [heading - 166, 24, 2.6, [0.66, 0.78, 1]]],
        mist=[0.0015, 14],
    )
    base.update(
        shift=[0, 0],
        exposure=0.52,
        fill=[
            [loc(-80, -105, 155), 150, [1, 0.57, 0.36]],
            [loc(105, -100, 100), 85, [0.56, 0.75, 1]],
            [loc(-140, 36, 93), 110, [1, 0.53, 0.32]],
            [loc(154, 35, 95), 100, [1, 0.52, 0.33]],
            [loc(52, 78, 158), 195, [0.38, 0.54, 1.0]],
            [loc(-32, -93, 115), 31, [1, 0.65, 0.52]],
        ],
    )
    for name, camera, target, lens in (
        ("patrol", loc(23, -545, 107), loc(0, 25, 66), 60),
        ("solitude", loc(15, -610, 135), loc(28, 0, 216), 21),
    ):
        shot = dict(base, camera=camera, target=target, lens=lens)
        place.aim(shot)
        place.light(shot)
        place.camera.data.dof.use_dof = name == "patrol"
        place.camera.data.dof.focus_distance = (Vector(camera) - Vector(loc(0, 65, 68))).length * 0.01
        place.camera.data.dof.aperture_fstop = 2.8
        scene.render.resolution_x, scene.render.resolution_y = (896, 504) if draft else (1920, 1080)
        scene.cycles.samples = 24 if draft else 144
        scene.render.filepath = str(
            OUT / (name + ("-east" if heading == 180 else "-west") + ("-draft" if draft else "") + ".png")
        )
        bpy.ops.render.render(write_still=True)


render_group("0003315a", -57800, 87400, 180, 1)
render_group("00033424", -59900, 86650, 90, 1.03)
