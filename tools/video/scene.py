"""Blender side of the film: opens a place assembled by ../visuals/scenes.py, then computes the pictures of its shots.

    blender -b --factory-startup --python scene.py -- OUT --place forge [--draft] [--samples N] [--shots a,b] [--check]

The shots are those of film.py. One file for each picture of the film: a picture that is already there is not computed
again, so that a stopped run goes on where it was. --check goes through every picture and computes none. The exit code is
PAUSED when the game starts: it needs the whole machine.
"""
import argparse
import os
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "visuals")]

import bpy  # noqa: E402
from bpy_extras.object_utils import world_to_camera_view  # noqa: E402
from mathutils import Vector, noise  # noqa: E402

import castle3d  # noqa: E402
import film  # noqa: E402
from castle3d import UNIT  # noqa: E402

GAP = 1000  # Blender frames between two shots: the motion blur of one never meets the camera of the other
PAUSED = 4
DRIFT = (0.006, 0.0022, 0.0)  # how far the clouds go in one second


class Stage:
    """A place and all that moves in it."""

    def __init__(self, name, draft):
        self.name = name
        self.place = castle3d.Place(film.SCENES / name, film.SCENES / f"{name}.blend", draft)
        self.scene, self.camera = self.place.scene, self.place.camera
        self.camera.data.clip_start = 0.02
        self.camera.rotation_mode = "QUATERNION"
        self.flames, self.clouds = [], None

    def film_camera(self, shots):
        """One key for each picture, and one on each side: the motion blur needs to know where the camera goes."""
        before = None
        for index, shot in shots:
            for i in range(-1, shot.count + 1):
                eye, target, lens = film.camera(shot, i / film.FPS)
                eye, target = Vector(eye) * UNIT, Vector(target) * UNIT
                turn = (target - eye).to_track_quat("-Z", "Y")
                if before:
                    turn.make_compatible(before)
                before = turn
                self.camera.location, self.camera.rotation_quaternion, self.camera.data.lens = eye, turn, lens
                frame = GAP * index + i
                self.camera.keyframe_insert("location", frame=frame)
                self.camera.keyframe_insert("rotation_quaternion", frame=frame)
                self.camera.data.keyframe_insert("lens", frame=frame)
        for owner in (self.camera, self.camera.data):
            bags = (b for layer in owner.animation_data.action.layers for strip in layer.strips for b in strip.channelbags)
            for key in (k for bag in bags for curve in bag.fcurves for k in curve.keyframe_points):
                key.interpolation = "LINEAR"

    def open(self, shot):
        """What stays the same during a shot."""
        self.place.light(shot.light)
        self.camera.data.shift_x, self.camera.data.shift_y = shot.light.get("shift", (0, 0))
        self.flames = [(o, o.data.energy) for o in bpy.data.objects if o.get("fill") and o.data.color[0] > 2 * o.data.color[2]]
        tree = self.scene.world.node_tree
        clouds = next(n for n in tree.nodes if n.bl_idname == "ShaderNodeTexNoise")
        source = clouds.inputs["Vector"].links[0].from_socket
        drift = tree.nodes.new("ShaderNodeVectorMath")
        tree.links.new(source, drift.inputs[0])
        tree.links.new(drift.outputs[0], clouds.inputs["Vector"])
        self.clouds = drift.inputs[1]

    def pose(self, index, shot, i):
        """Puts the place in the state of a picture of the shot."""
        second = i / film.FPS
        clock = shot.start + second
        self.scene.frame_set(GAP * index + i)
        self.place.show(shot.light, film.levels(shot, second))
        self.clouds.default_value = [d * second for d in DRIFT]
        for n, (lamp, energy) in enumerate(self.flames):  # fire light
            lamp.data.energy = energy * (1 + 0.14 * noise.noise(Vector((clock * 3.1, n * 7.7, 0))) + 0.07 * noise.noise(Vector((clock * 9.0, n * 7.7, 5))))


def quality(scene, draft, samples):
    """castle3d.set_up has set the rest."""
    scene.render.resolution_x, scene.render.resolution_y = film.SIZE
    scene.render.resolution_percentage = 50 if draft else 100
    scene.render.fps = film.FPS
    scene.render.use_motion_blur, scene.render.motion_blur_shutter = True, 0.5
    scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGB"
    scene.render.image_settings.compression, scene.render.dither_intensity = 30, 1.0
    cycles = scene.cycles
    cycles.samples, cycles.use_adaptive_sampling, cycles.adaptive_threshold = samples, True, 0.1 if draft else 0.02
    cycles.use_animated_seed = True
    cycles.transparent_max_bounces = 64  # a fading castle is many walls that let the light through
    cycles.denoiser, cycles.denoising_use_gpu = "OPENIMAGEDENOISE", True
    cycles.denoising_prefilter = "FAST" if draft else "ACCURATE"


def game_runs():
    return b"skyrimse" in subprocess.run(["tasklist", "/fi", "imagename eq SkyrimSE.exe", "/nh"], capture_output=True).stdout.lower()


def compute(stage, shots, out):
    """Computes the pictures that are not there yet. A picture gets its name once it is whole."""
    out.mkdir(parents=True, exist_ok=True)
    todo = [(index, shot, i) for index, shot in shots for i in range(shot.count) if not (out / f"{shot.first + i:04d}.png").exists()]
    print(f"{stage.name} : {len(todo)} images à calculer", flush=True)
    opened, start, looked = None, time.time(), 0.0
    for n, (index, shot, i) in enumerate(todo, 1):
        if time.time() - looked > 10:
            looked = time.time()
            if game_runs():
                print("Skyrim tourne : la machine est à lui", flush=True)
                sys.exit(PAUSED)
        if opened is not shot:
            stage.open(shot)
            opened = shot
        stage.pose(index, shot, i)
        partial = out / f"partial-{stage.name}.png"
        stage.scene.render.filepath = str(partial.resolve())
        bpy.ops.render.render(write_still=True)
        os.replace(partial, out / f"{shot.first + i:04d}.png")
        each = (time.time() - start) / n
        left = round(each * (len(todo) - n) / 60)
        print(f"[{n}/{len(todo)}] {shot.name}, image {shot.first + i:04d} : {each:.1f} s par image, reste {left // 60} h {left % 60:02d}", flush=True)


def check(stage, shots):
    """Goes through every picture without computing it. Returns what is wrong."""
    wrong = [f"texture illisible : {i.filepath}" for i in bpy.data.images if i.source == "FILE" and not i.size[0]]
    camera, scene = stage.camera, stage.scene
    grid = [(x / 8 - 0.5, (y / 4 - 0.5) * 9 / 16) for x in range(9) for y in range(5)]
    for index, shot in shots:
        stage.open(shot)
        nearest = (1e9, "", 0)
        for i in range(shot.count):
            stage.pose(index, shot, i)
            eye, turn = camera.matrix_world.translation, camera.matrix_world.to_3x3()
            expected = Vector(film.camera(shot, i / film.FPS)[0]) * UNIT
            if (eye - expected).length > 1e-3:
                wrong.append(f"{shot.name} image {i} : caméra à {(eye - expected).length:.4f} m de sa place")
            for x, y in grid if i % 15 == 0 else ():
                way = (turn @ Vector((x + camera.data.shift_x, y + camera.data.shift_y, -camera.data.lens / camera.data.sensor_width))).normalized()
                hit, at, _, _, obj, _ = scene.ray_cast(bpy.context.evaluated_depsgraph_get(), eye, way)
                if hit and not obj.get("night") and (at - eye).length < nearest[0]:
                    nearest = ((at - eye).length, obj.name, i)
        ends = {name: round(veil.level, 2) for name, veil in stage.place.veils.known.items()}
        if nearest[0] < 0.15:
            wrong.append(f"{shot.name} : {nearest[1]} à {nearest[0]:.2f} m de la caméra, image {nearest[2]}")
        if shot.name == "forge":
            tome = next(o for o in stage.place.veils.known["tome"].objects)
            for corner in tome.bound_box:
                p = world_to_camera_view(scene, camera, tome.matrix_world @ Vector(corner))
                if not (0.02 < p.x < 0.98 and 0.02 < p.y < 0.98):
                    wrong.append(f"le tome sort de l'image à la fin du plan ({p.x:.2f}, {1 - p.y:.2f})")
        for mat in [*bpy.data.materials, scene.world]:
            wrong += [f"{mat.name} : lien refusé vers {link.to_node.name}" for link in (mat.node_tree.links if mat.node_tree else ()) if not link.is_valid]
        print(f"{shot.name} : {shot.count} images, au plus près {nearest[1]} à {nearest[0]:.2f} m ; à la fin {ends}", flush=True)
    return wrong


def main():
    parser = argparse.ArgumentParser(prog="scene.py")
    parser.add_argument("out", type=Path)
    parser.add_argument("--place", required=True, choices=sorted({s.place for s in film.SHOTS}))
    parser.add_argument("--shots", type=lambda v: v.split(","))
    parser.add_argument("--samples", type=int)
    parser.add_argument("--draft", action="store_true")
    parser.add_argument("--check", action="store_true")
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    shots = [(n, s) for n, s in enumerate(film.SHOTS, 1) if s.place == options.place and (not options.shots or s.name in options.shots)]
    stage = Stage(options.place, options.draft)
    quality(stage.scene, options.draft, options.samples or (16 if options.draft else 96))
    stage.film_camera(shots)
    if options.check:
        wrong = check(stage, shots)
        print("\n".join(f"ERREUR {w}" for w in wrong) or f"{options.place} : rien à signaler", flush=True)
        sys.exit(1 if wrong else 0)
    compute(stage, shots, options.out.resolve())


if __name__ == "__main__":
    main()
