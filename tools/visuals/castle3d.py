"""Blender side of the renders: assembles a scene of `GameAssets scene` and renders cameras in it (Cycles, GPU).

Run by Blender in background mode, the environment variable PYNIFLY naming the folder that holds PyNifly's io_scene_nifly:
    blender -b --factory-startup --python castle3d.py -- build  ASSETS PLACE OUT.blend [ASSETS]
    blender -b --factory-startup --python castle3d.py -- shoot  ASSETS IN.blend SHOTS.json OUT_DIR [--draft]

`build` turns every reference into an instance of its mesh, with the textures, vertex colours and transparency the game
gives it, its lights and its landscape; the second ASSETS holds the same place in another state, and what differs can fade
from one to the other (veil.py). `shoot` renders the shots of a JSON list: name, size, camera, target, lens...
Units: 1 Blender metre = 100 game units.
"""
import json
import math
import os
import sys
import time
from pathlib import Path

import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import veil  # noqa: E402

UNIT = 0.01
CELL = 4096
LAND_TILE = 2048 / 6  # game units covered by one repeat of a landscape texture

# Shader flags of the meshes (BSLightingShaderProperty / BSEffectShaderProperty).
F1_VERTEX_ALPHA, F1_PALETTE, F1_ENVMAP = 1 << 3, 1 << 4, 1 << 7
F1_MODEL_NORMALS, F1_REFRACTION, F1_FIRE_REFRACTION = 1 << 12, 1 << 15, 1 << 16
F1_DECAL, F1_DYNAMIC_DECAL = 1 << 26, 1 << 27
F2_VERTEX_COLORS, F2_GLOW, F2_TREE_ANIM, F2_EFFECT_LIT = 1 << 5, 1 << 6, 1 << 29, 1 << 30


def srgb(c):
    """8-bit sRGB components to linear."""
    return [(v / 255 / 12.92) if v <= 10 else ((v / 255 + 0.055) / 1.055) ** 2.4 for v in c]


def matrix(buf):
    r, t, s = buf.rotation, buf.translation, buf.scale
    return Matrix.Translation((t[0], t[1], t[2])) @ Matrix([[r[i][j] * s for j in range(3)] for i in range(3)]).to_4x4()


def placement(position, rotation, scale=1.0):
    """World matrix of a reference: clockwise angles, applied Z then Y then X."""
    return (Matrix.Translation(Vector(position) * UNIT)
            @ Euler([-a for a in rotation], "ZYX").to_matrix().to_4x4() @ Matrix.Scale(scale * UNIT, 4))


# ---------------------------------------------------------------------------------------------------------- materials
class Materials:
    def __init__(self, data):
        self.data = Path(data).resolve()
        self.cache = {}

    def image(self, path, colour):
        if not path:
            return None
        file = self.data / path
        if not file.is_file():
            return None
        img = bpy.data.images.load(str(file), check_existing=True)
        img.colorspace_settings.name = "sRGB" if colour else "Non-Color"
        img.alpha_mode = "CHANNEL_PACKED"
        return img

    def get(self, key):
        """`key`: dict describing the surface (see Meshes.surface); one material per distinct surface."""
        token = json.dumps(key, sort_keys=True)
        if token not in self.cache:
            self.cache[token] = self.effect(key) if key["effect"] else self.lit(key)
        return self.cache[token]

    @staticmethod
    def new(name):
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        nodes.clear()
        out = nodes.new("ShaderNodeOutputMaterial")
        return mat, nodes, links, out

    def texture(self, nodes, path, colour, clamp=False):
        img = self.image(path, colour)
        if img is None:
            return None
        node = nodes.new("ShaderNodeTexImage")
        node.image = img
        node.extension = "EXTEND" if clamp else "REPEAT"
        return node

    @staticmethod
    def math(nodes, links, op, a, b):
        node = nodes.new("ShaderNodeMath")
        node.operation = op
        for socket, value in zip(node.inputs, (a, b)):
            if isinstance(value, (int, float)):
                socket.default_value = value
            else:
                links.new(value, socket)
        return node.outputs[0]

    @staticmethod
    def multiply(nodes, links, a, b):
        node = nodes.new("ShaderNodeVectorMath")
        node.operation = "MULTIPLY"
        for socket, value in zip(node.inputs, (a, b)):
            if isinstance(value, (tuple, list)):
                socket.default_value = value[:3]
            else:
                links.new(value, socket)
        return node.outputs[0]

    def normal(self, nodes, links, path):
        """Tangent-space normal map: the game's green channel points down."""
        tex = self.texture(nodes, path, colour=False)
        if tex is None:
            return None, None
        split = nodes.new("ShaderNodeSeparateColor")
        links.new(tex.outputs["Color"], split.inputs[0])
        join = nodes.new("ShaderNodeCombineColor")
        links.new(split.outputs[0], join.inputs[0])
        links.new(self.math(nodes, links, "SUBTRACT", 1.0, split.outputs[1]), join.inputs[1])
        links.new(split.outputs[2], join.inputs[2])
        node = nodes.new("ShaderNodeNormalMap")
        links.new(join.outputs[0], node.inputs["Color"])
        return node.outputs["Normal"], tex.outputs["Alpha"]

    def lit(self, k):
        mat, nodes, links, out = self.new("lit")
        bsdf = nodes.new("ShaderNodeBsdfPrincipled")
        diffuse = self.texture(nodes, k["diffuse"], colour=True)
        colour = diffuse.outputs["Color"] if diffuse else None
        alpha = diffuse.outputs["Alpha"] if diffuse else 1.0
        if k["colours"]:
            attr = nodes.new("ShaderNodeVertexColor")
            attr.layer_name = "Col"
            colour = self.multiply(nodes, links, colour or (0.5, 0.5, 0.5), attr.outputs["Color"])
            if k["vertexAlpha"] and diffuse:
                alpha = self.math(nodes, links, "MULTIPLY", alpha, attr.outputs["Alpha"])
        if colour is not None:
            links.new(colour, bsdf.inputs["Base Color"])
        normal, gloss = (None, None) if k["modelNormals"] else self.normal(nodes, links, k["normal"])
        if normal is not None:
            links.new(normal, bsdf.inputs["Normal"])
        rough = max(0.25, 1.0 - math.sqrt(max(k["glossiness"], 1.0) / 1000) * 1.6)
        bsdf.inputs["Roughness"].default_value = rough
        level = min(1.0, k["specular"]) * 0.5
        if gloss is not None:
            links.new(self.math(nodes, links, "MULTIPLY", gloss, level), bsdf.inputs["Specular IOR Level"])
        else:
            bsdf.inputs["Specular IOR Level"].default_value = level * 0.4
        if k["envmap"]:
            mask = self.texture(nodes, k["envMask"], colour=False)
            amount = min(0.85, k["envmap"] * 0.6)
            bsdf.inputs["Roughness"].default_value = min(rough, 0.4)
            source = mask.outputs["Color"] if mask else gloss
            if source is not None:
                links.new(self.math(nodes, links, "MULTIPLY", source, amount), bsdf.inputs["Metallic"])
        glow = self.texture(nodes, k["glow"], colour=True) if k["glow"] else None
        if glow is not None:
            links.new(self.multiply(nodes, links, glow.outputs["Color"], k["emissive"]), bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = min(k["emissiveMult"], 6.0)
        if k["alphaTest"] is not None:
            links.new(self.math(nodes, links, "GREATER_THAN", alpha, max(k["alphaTest"], 0.02)), bsdf.inputs["Alpha"])
        elif k["blend"]:
            links.new(self.math(nodes, links, "MULTIPLY", alpha, k["alpha"]), bsdf.inputs["Alpha"])
        links.new(bsdf.outputs[0], out.inputs["Surface"])
        return mat

    def effect(self, k):
        """Effect meshes: flames, glows, webs, mist. Seen by the camera; the light comes from the light references."""
        mat, nodes, links, out = self.new("effect")
        diffuse = self.texture(nodes, k["diffuse"], colour=True, clamp=False)
        transparent = nodes.new("ShaderNodeBsdfTransparent")
        if diffuse is None:
            links.new(transparent.outputs[0], out.inputs["Surface"])
            return mat
        colour, alpha = diffuse.outputs["Color"], diffuse.outputs["Alpha"]
        palette = self.texture(nodes, k["palette"], colour=True, clamp=True) if k["palette"] else None
        if palette is not None:
            split = nodes.new("ShaderNodeSeparateColor")
            links.new(colour, split.inputs[0])
            uv = nodes.new("ShaderNodeCombineXYZ")
            links.new(split.outputs[1], uv.inputs[0])
            uv.inputs[1].default_value = 0.5
            links.new(uv.outputs[0], palette.inputs["Vector"])
            colour = palette.outputs["Color"]
        colour = self.multiply(nodes, links, colour, k["emissive"])
        if k["colours"]:
            attr = nodes.new("ShaderNodeVertexColor")
            attr.layer_name = "Col"
            colour = self.multiply(nodes, links, colour, attr.outputs["Color"])
            alpha = self.math(nodes, links, "MULTIPLY", alpha, attr.outputs["Alpha"])
        alpha = self.math(nodes, links, "MULTIPLY", alpha, k["alpha"])
        if k["lit"]:
            surface = nodes.new("ShaderNodeBsdfTranslucent")
        else:
            surface = nodes.new("ShaderNodeEmission")
            surface.inputs["Strength"].default_value = min(k["emissiveMult"], 2.0)
        mat.cycles.emission_sampling = "NONE"
        if k["additive"]:
            scaled = nodes.new("ShaderNodeVectorMath")
            scaled.operation = "SCALE"
            links.new(colour, scaled.inputs[0])
            links.new(alpha, scaled.inputs["Scale"])
            links.new(scaled.outputs[0], surface.inputs["Color"])
            mix = nodes.new("ShaderNodeAddShader")
            links.new(transparent.outputs[0], mix.inputs[0])
            links.new(surface.outputs[0], mix.inputs[1])
        else:
            links.new(colour, surface.inputs["Color"])
            mix = nodes.new("ShaderNodeMixShader")
            links.new(alpha, mix.inputs[0])
            links.new(transparent.outputs[0], mix.inputs[1])
            links.new(surface.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], out.inputs["Surface"])
        return mat


# ------------------------------------------------------------------------------------------------------------- meshes
class Meshes:
    def __init__(self, data, materials):
        sys.path.insert(0, os.environ["PYNIFLY"])
        from io_scene_nifly.pyn.pynifly import NifFile
        self.open = NifFile
        self.data = Path(data).resolve()
        self.materials = materials
        self.cache = {}
        self.failed = {}

    def get(self, model, swaps=None, pose=None):
        """Blender mesh of a NIF with a reference's texture swaps, all its visible shapes joined; None if it has none.
        `pose` (see Poses) moves the skinned shapes of an actor."""
        key = (model, json.dumps(swaps) if swaps else "", id(pose) if pose else 0)
        if key not in self.cache:
            try:
                self.cache[key] = self.load(model, {s["shape"]: s["maps"] for s in swaps or []}, pose)
            except Exception as e:  # noqa: BLE001 - one unreadable mesh must not stop the scene; it is reported
                self.failed[model] = f"{type(e).__name__}: {e}"
                self.cache[key] = None
        return self.cache[key]

    def load(self, model, swaps, pose):
        nif = self.open(str(self.data / model))
        parts = [p for p in (self.shape(model, nif, s, swaps, pose) for s in nif.shapes) if p]
        return self.join(Path(model).stem, parts) if parts else None

    def shape(self, model, nif, shape, swaps, pose):
        node, xform = shape, matrix(shape.transform)
        while node is not None:
            name = (node.name or "").lower()
            if node.flags & 1 or "editormarker" in name or node.blockname == "NiBillboardNode":
                return None
            node = node.parent
            if node is not None and node.name != nif.rootName:
                xform = matrix(node.transform) @ xform
        surface = self.surface(shape, swaps.get(shape.name))
        if surface is None or not shape.verts or not shape.tris:
            return None
        if surface["diffuse"] and not (self.data / surface["diffuse"]).is_file():  # texture of a mod that is not read
            self.failed[f"{model} ({shape.name})"] = f"no {surface['diffuse']}"
            return None
        moves = self.skin(shape, pose) if pose and shape.bone_names else [xform] * len(shape.verts)
        verts = [m @ Vector(v) for m, v in zip(moves, shape.verts)]
        normals = [(m.to_3x3() @ Vector(n)).normalized() for m, n in zip(moves, shape.normals or [])] if not surface["modelNormals"] else []
        if surface.pop("decal") and len(normals) == len(verts):
            verts = [v + n * 0.4 for v, n in zip(verts, normals)]
        p = shape.shader.properties
        uvs = [(u * p.UV_Scale_U + p.UV_Offset_U, 1 - (v * p.UV_Scale_V + p.UV_Offset_V)) for u, v in shape.uvs]
        return verts, normals, uvs, shape.colors, shape.tris, self.materials.get(surface)

    @staticmethod
    def skin(shape, pose):
        """One matrix per vertex: the posed bones weighted by the shape's skin. Bones the pose lacks stay where the mesh
        was bound."""
        total = [Matrix.Diagonal((0, 0, 0, 0)) for _ in shape.verts]
        for bone, weights in shape.bone_weights.items():
            bind = matrix(shape.get_shape_skin_to_bone(bone))
            move = (pose[bone] if bone in pose else bind.inverted()) @ bind
            for vertex, weight in weights:
                total[vertex] += move * weight
        return total

    @staticmethod
    def surface(shape, swap):
        """What the game's shader does with the shape, reduced to what the renderer uses."""
        if not shape.shader_block_name:  # collision drawn as a shape
            return None
        shader, p = shape.shader, shape.shader.properties
        f1, f2 = p.Shader_Flags_1, p.Shader_Flags_2
        if f1 & (F1_REFRACTION | F1_FIRE_REFRACTION):
            return None
        tex = {k: norm(v) for k, v in shader.textures.items()}
        effect = shape.shader_block_name == "BSEffectShaderProperty"
        alpha = shape.alpha_property.properties if shape.has_alpha_property else None
        blend = bool(alpha and alpha.flags & 1)
        test = alpha.threshold / 255 if alpha and alpha.flags & (1 << 9) else None
        maps = (swap or []) + [None] * 3
        e = p.Emissive_Color
        return {
            "effect": effect,
            "lit": bool(effect and f2 & F2_EFFECT_LIT),  # webs, mist: shaded by the lights of the place
            "diffuse": maps[0] or tex.get("Diffuse"),
            "normal": maps[1] or tex.get("Normal"),
            "glow": (maps[2] or tex.get("Glow")) if f2 & F2_GLOW else None,
            "palette": tex.get("Greyscale") if f1 & F1_PALETTE else None,
            "envmap": round(p.Env_Map_Scale, 2) if f1 & F1_ENVMAP and not effect else 0,
            "envMask": tex.get("EnvMask"),
            "colours": bool(f2 & F2_VERTEX_COLORS and shape.properties.hasVertexColors),
            "vertexAlpha": bool(f1 & F1_VERTEX_ALPHA) and not f2 & F2_TREE_ANIM,  # trees: strength of the wind
            "modelNormals": bool(f1 & F1_MODEL_NORMALS),
            "decal": bool(f1 & (F1_DECAL | F1_DYNAMIC_DECAL)),
            "blend": blend,
            "additive": blend and (alpha.flags >> 5) & 0xF == 0,
            "alphaTest": round(test, 3) if test is not None and not effect else None,
            "alpha": round(e[3], 3) if effect else round(min(1.0, p.Alpha), 3),
            "emissive": [round(e[i], 3) for i in range(3)],
            "emissiveMult": round(p.Emissive_Mult, 3),
            "glossiness": 0 if effect else round(p.Glossiness, 1),
            "specular": 0 if effect else round(p.Spec_Str, 2),
        }

    @staticmethod
    def join(name, parts):
        verts, faces, materials, index, slots = [], [], [], [], {}
        for v, _, _, _, tris, mat in parts:
            base = len(verts)
            verts.extend(v)
            slot = slots.setdefault(mat.name, len(slots))
            if slot == len(materials):
                materials.append(mat)
            faces.extend((a + base, b + base, c + base) for a, b, c in tris)
            index.extend([slot] * len(tris))
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(verts, [], faces)
        for mat in materials:
            mesh.materials.append(mat)
        mesh.polygons.foreach_set("material_index", index)
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
        uvs = [uv for p in parts for uv in p[2]]
        layer = mesh.uv_layers.new(name="UV")
        layer.uv.foreach_set("vector", [c for loop in mesh.loops for c in uvs[loop.vertex_index]])
        colours = [c for p in parts for c in (p[3] or [(1, 1, 1, 1)] * len(p[0]))]
        attr = mesh.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        attr.data.foreach_set("color", [v for c in colours for v in c])
        normals = [n for p in parts for n in (p[1] if len(p[1]) == len(p[0]) else [Vector((0, 0, 0))] * len(p[0]))]
        mesh.normals_split_custom_set_from_vertices(normals)
        return mesh


class Poses:
    """Bone matrices of an actor in the first frame of an idle: {bone name: matrix in the actor's space}."""

    def __init__(self, data):
        from io_scene_nifly.hkx import anim_skyrim
        self.hkx = anim_skyrim
        self.data = Path(data).resolve()
        self.cache = {}

    def get(self, files):
        if files is None:
            return None
        key = (files["skeleton"], files["idle"])
        if key not in self.cache:
            self.cache[key] = self.load(*key)
        return self.cache[key]

    def load(self, skeleton, idle):
        bones = self.hkx.load_skyrim_skeleton(str(self.data / skeleton))
        anim = self.hkx.load_skyrim_animation(str(self.data / idle))
        local = [(p.translation, p.rotation, p.scale) for p in bones.reference_pose]
        for track, bone in enumerate(anim.track_to_bone_indices or range(len(anim.tracks))):
            t = anim.tracks[track]
            local[bone] = tuple(frames[0] if frames else rest
                                for frames, rest in zip((t.translations, t.rotations, t.scales), local[bone]))
        world, pose = [], {}
        for name, parent, (t, q, s) in zip(bones.bones, bones.parents, local):
            own = Matrix.LocRotScale(Vector(t[:3]), Quaternion((q[3], q[0], q[1], q[2])), Vector(s[:3]))
            world.append(world[parent] @ own if parent >= 0 else own)
            pose[name] = world[-1]
        return pose


def norm(path):
    if not path:
        return None
    path = path.replace("\\", "/").lower().strip()
    at = path.rfind("textures/")
    return path[at:] if at >= 0 else "textures/" + path.lstrip("/")


# ---------------------------------------------------------------------------------------------------------- landscape
QUADRANTS = {"BottomLeft": (0, 0), "BottomRight": (1, 0), "TopLeft": (0, 1), "TopRight": (1, 1)}


def landscape(land, materials, collection):
    """One mesh per quadrant: its base texture, then each painted layer mixed in by the opacity of its vertices."""
    for quadrant, (qx, qy) in QUADRANTS.items():
        layers = sorted((l for l in land["layers"] if l["quadrant"] == quadrant), key=lambda l: (l["opacity"] is not None, l["number"]))
        verts, uvs = [], []
        for y in range(17):
            for x in range(17):
                gx, gy = qx * 16 + x, qy * 16 + y
                wx, wy = land["x"] * CELL + gx * 128, land["y"] * CELL + gy * 128
                verts.append((wx * UNIT, wy * UNIT, land["heights"][gy][gx] * UNIT))
                uvs.append((wx / LAND_TILE, wy / LAND_TILE))
        faces = [(y * 17 + x, y * 17 + x + 1, (y + 1) * 17 + x + 1, (y + 1) * 17 + x) for y in range(16) for x in range(16)]
        mesh = bpy.data.meshes.new(f"land {land['x']},{land['y']} {quadrant}")
        mesh.from_pydata(verts, [], faces)
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
        layer = mesh.uv_layers.new(name="UV")
        layer.uv.foreach_set("vector", [c for loop in mesh.loops for c in uvs[loop.vertex_index]])
        mat, nodes, links, out = materials.new("land")
        bsdf = nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.inputs["Roughness"].default_value = 0.95
        bsdf.inputs["Specular IOR Level"].default_value = 0.1
        colour = None
        for i, l in enumerate(layers):
            tex = materials.texture(nodes, l["maps"][0] if l["maps"] else "textures/landscape/dirt02.dds", colour=True)
            if tex is None:
                continue
            if colour is None:
                colour = tex.outputs["Color"]
                continue
            attr = mesh.attributes.new(f"layer{i}", "FLOAT", "POINT")
            attr.data.foreach_set("value", l["opacity"] or [1.0] * 289)
            weight = nodes.new("ShaderNodeAttribute")
            weight.attribute_name = f"layer{i}"
            mix = nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            links.new(weight.outputs["Fac"], mix.inputs[0])
            links.new(colour, mix.inputs[6])
            links.new(tex.outputs["Color"], mix.inputs[7])
            colour = mix.outputs[2]
        if colour is not None:
            links.new(colour, bsdf.inputs["Base Color"])
        links.new(bsdf.outputs[0], out.inputs["Surface"])
        mesh.materials.append(mat)
        collection.objects.link(bpy.data.objects.new(mesh.name, mesh))


# ----------------------------------------------------------------------------------------------------------- outdoors
def ocean(scene, materials, collection):
    """The sea around the loaded cells, at the water level of the worldspace."""
    xs, ys = [l["x"] for l in scene["land"]], [l["y"] for l in scene["land"]]
    sea = bpy.data.meshes.new("sea")
    cx, cy, reach = (min(xs) + max(xs) + 1) / 2 * CELL * UNIT, (min(ys) + max(ys) + 1) / 2 * CELL * UNIT, 28 * CELL * UNIT
    level = scene["water"] * UNIT
    sea.from_pydata([(cx + a * reach, cy + b * reach, level) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [], [(0, 1, 2, 3)])
    mat, nodes, links, out = materials.new("sea")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (0.004, 0.008, 0.012, 1)
    bsdf.inputs["Roughness"].default_value = 0.12
    where = nodes.new("ShaderNodeNewGeometry")
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 0.35
    noise.inputs["Detail"].default_value = 6
    links.new(where.outputs["Position"], noise.inputs["Vector"])
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.35
    links.new(noise.outputs[0], bump.inputs["Height"])
    links.new(bump.outputs[0], bsdf.inputs["Normal"])
    links.new(bsdf.outputs[0], out.inputs["Surface"])
    sea.materials.append(mat)
    collection.objects.link(bpy.data.objects.new("sea", sea))


def night(shot, materials_data):
    """Sky, moon, moonlight and mist of an outdoor shot; replaces those of the previous shot."""
    for obj in [o for o in bpy.data.objects if o.get("night")]:
        bpy.data.objects.remove(obj)
    sky = shot["sky"]
    scene = bpy.context.scene

    def angles(azimuth, height):
        a, h = math.radians(azimuth), math.radians(height)
        return Vector((math.sin(a) * math.cos(h), math.cos(a) * math.cos(h), math.sin(h)))

    def add(name, data):
        obj = bpy.data.objects.new(name, data)
        obj["night"] = True
        scene.collection.objects.link(obj)
        return obj

    for i, (azimuth, height, energy, colour) in enumerate(sky["lights"]):
        lamp = bpy.data.lights.new(f"moonlight{i}", "SUN")
        lamp.energy, lamp.color, lamp.angle = energy, colour, 0.02
        add(lamp.name, lamp).rotation_euler = angles(azimuth, height).to_track_quat("Z", "Y").to_euler()

    moon = angles(*sky["moon"])
    nt = scene.world.node_tree
    nodes, links = nt.nodes, nt.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputWorld")

    def op(kind, *values, operation=None, output=0):
        node = nodes.new(kind)
        if operation:
            node.operation = operation
        for socket, value in zip(node.inputs, values):
            if hasattr(value, "is_output"):
                links.new(value, socket)
            else:
                socket.default_value = value
        return node.outputs[output]

    direction = nodes.new("ShaderNodeTexCoord").outputs["Generated"]
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(direction, split.inputs[0])
    up = op("ShaderNodeMath", split.outputs[2], 0.0, operation="MAXIMUM")
    ramp = nodes.new("ShaderNodeValToRGB")
    links.new(up, ramp.inputs[0])
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*sky["horizon"], 1), (*sky["zenith"], 1)
    ramp.color_ramp.elements[1].position = 0.6
    flat = op("ShaderNodeMath", 1.0, op("ShaderNodeMath", up, 0.22, operation="ADD"), operation="DIVIDE")
    plane = nodes.new("ShaderNodeVectorMath")
    plane.operation = "SCALE"
    links.new(direction, plane.inputs[0])
    links.new(flat, plane.inputs["Scale"])
    noise = nodes.new("ShaderNodeTexNoise")
    links.new(plane.outputs[0], noise.inputs["Vector"])
    noise.inputs["Scale"].default_value, noise.inputs["Detail"].default_value = sky.get("cloudScale", 1.3), 9
    noise.inputs["Roughness"].default_value, noise.inputs["Distortion"].default_value = 0.58, 0.35
    cloud = nodes.new("ShaderNodeMapRange")
    cloud.interpolation_type = "SMOOTHSTEP"
    links.new(noise.outputs[0], cloud.inputs[0])
    cloud.inputs[1].default_value, cloud.inputs[2].default_value = 0.42, 0.72
    toward = op("ShaderNodeVectorMath", direction, moon, operation="DOT_PRODUCT", output=1)
    near = op("ShaderNodeMath", op("ShaderNodeMath", toward, 0.0, operation="MAXIMUM"), 14.0, operation="POWER")
    halo = op("ShaderNodeMath", op("ShaderNodeMath", toward, 0.0, operation="MAXIMUM"), 160.0, operation="POWER")
    shine = op("ShaderNodeMath", op("ShaderNodeMath", near, 1.6, operation="MULTIPLY"), 0.25, operation="ADD")
    lit = op("ShaderNodeMath", cloud.outputs[0], shine, operation="MULTIPLY")
    glow = op("ShaderNodeMath", lit, op("ShaderNodeMath", halo, 0.7, operation="MULTIPLY"), operation="ADD")
    clouds = nodes.new("ShaderNodeVectorMath")
    clouds.operation = "SCALE"
    clouds.inputs[0].default_value = sky["cloud"]
    links.new(glow, clouds.inputs["Scale"])
    seen = op("ShaderNodeVectorMath", ramp.outputs[0], clouds.outputs[0], operation="ADD")
    camera = nodes.new("ShaderNodeBackground")
    links.new(seen, camera.inputs[0])
    ambient = nodes.new("ShaderNodeBackground")
    ambient.inputs[0].default_value = (*sky["ambient"], 1)
    mix = nodes.new("ShaderNodeMixShader")
    path = nodes.new("ShaderNodeLightPath")
    links.new(path.outputs["Is Diffuse Ray"], mix.inputs[0])
    links.new(camera.outputs[0], mix.inputs[1])
    links.new(ambient.outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], out.inputs["Surface"])

    eye = Vector(shot["camera"]) * UNIT
    distance = 3500
    half = distance * math.tan(math.radians(sky.get("moonSize", 5) / 2))
    disc = bpy.data.meshes.new("moon")
    disc.from_pydata([(-half, -half, 0), (half, -half, 0), (half, half, 0), (-half, half, 0)], [], [(0, 1, 2, 3)])
    disc.uv_layers.new(name="UV").uv.foreach_set("vector", [0, 0, 1, 0, 1, 1, 0, 1])
    mat, mn, ml, mo = materials_data.new("moon")
    tex = materials_data.texture(mn, "textures/sky/masser_full.dds", colour=True)
    emission, clear, blend = mn.new("ShaderNodeEmission"), mn.new("ShaderNodeBsdfTransparent"), mn.new("ShaderNodeMixShader")
    tint = materials_data.multiply(mn, ml, tex.outputs["Color"], sky.get("moonColour", (1.0, 0.95, 0.9)))
    ml.new(tint, emission.inputs["Color"])
    emission.inputs["Strength"].default_value = sky.get("moonStrength", 6)
    mat.cycles.emission_sampling = "NONE"
    ml.new(tex.outputs["Alpha"], blend.inputs[0])
    ml.new(clear.outputs[0], blend.inputs[1])
    ml.new(emission.outputs[0], blend.inputs[2])
    ml.new(blend.outputs[0], mo.inputs["Surface"])
    disc.materials.append(mat)
    obj = add("moon", disc)
    obj.location, obj.rotation_euler = eye + moon * distance, (-moon).to_track_quat("Z", "Y").to_euler()

    if sky.get("mist"):
        density, falloff = sky["mist"]
        box = bpy.data.meshes.new("mist")
        c = Vector(shot["target"]) * UNIT
        water = scene.get("water", c.z)  # a walled city has no water level of its own
        r, low, high = 1200, water - 10, water + 640
        corners = [(c.x + a * r, c.y + b * r, z) for z in (low, high) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        box.from_pydata(corners, [], [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
        mat, mn, ml, mo = materials_data.new("mist")
        scatter = mn.new("ShaderNodeVolumeScatter")
        scatter.inputs["Color"].default_value = (*sky.get("mistColour", (0.6, 0.7, 1.0)), 1)
        scatter.inputs["Anisotropy"].default_value = 0.35
        where, z = mn.new("ShaderNodeNewGeometry"), mn.new("ShaderNodeSeparateXYZ")
        ml.new(where.outputs["Position"], z.inputs[0])
        above = materials_data.math(mn, ml, "MAXIMUM", materials_data.math(mn, ml, "ADD", z.outputs[2], -water), 0.0)
        fade = materials_data.math(mn, ml, "EXPONENT", materials_data.math(mn, ml, "MULTIPLY", above, -1.0 / falloff), 0.0)
        ml.new(materials_data.math(mn, ml, "MULTIPLY", fade, density), scatter.inputs["Density"])
        ml.new(scatter.outputs[0], mo.inputs["Volume"])
        box.materials.append(mat)
        add("mist", box)


# -------------------------------------------------------------------------------------------------------------- build
def states(assets, place, other):
    """The export of a place. With that of its other state: what only the first one has is veiled as "castle", what only
    the other one has joins it as "castle-absent"."""
    scene, *others = (json.loads((Path(a) / "scenes" / f"{place}.json").read_text(encoding="utf-8")) for a in (assets, other) if a)
    for kind in ("objects", "actors") if others else ():
        here, there = ({thing["formKey"] for thing in s[kind]} for s in (scene, others[0]))
        for thing in scene[kind]:
            if thing["formKey"] not in there:
                thing["veil"] = "castle"
        scene[kind] += [{**thing, "veil": "castle-absent"} for thing in others[0][kind] if thing["formKey"] not in here]
    return scene


def build(assets, place, target, other=None):
    scene = states(assets, place, other)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    materials = Materials(Path(assets) / "data")
    meshes = Meshes(Path(assets) / "data", materials)
    root = bpy.context.scene.collection
    groups = {}
    for name in ("objects", "actors", "lights", "land"):
        groups[name] = bpy.data.collections.new(name)
        root.children.link(groups[name])
    for o in scene["objects"]:
        world = placement(o["position"], o["rotation"], o["scale"])
        if o["model"]:
            mesh = meshes.get(o["model"], o["textures"])
            if mesh is not None:
                obj = bpy.data.objects.new(o["formKey"], mesh)
                obj.matrix_world = world
                obj["model"], obj["editorId"], obj["veil"] = o["model"], o["editorId"] or "", o.get("veil") or ""
                groups["objects"].objects.link(obj)
        if o["light"]:
            light = bpy.data.lights.new(o["formKey"], "POINT")
            radius = o["light"]["radius"] * UNIT
            light.color = srgb(o["light"]["color"])
            light.energy = 12.0 * max(o["light"]["fade"], 0.1) * radius ** 2
            light.shadow_soft_size = 0.12
            obj = bpy.data.objects.new(o["formKey"], light)
            obj.location = world.translation
            obj["editorId"], obj["veil"] = o["editorId"] or "", o.get("veil") or ""
            groups["lights"].objects.link(obj)
    poses = Poses(Path(assets) / "data")
    for a in scene["actors"]:
        pose = poses.get(a["pose"])
        for model in a["models"]:
            mesh = meshes.get(model, a["skins"], pose)
            if mesh is not None:
                obj = bpy.data.objects.new(f"{a['formKey']} {Path(model).stem}", mesh)
                obj.matrix_world = placement(a["position"], [0, 0, a["rotation"][2]], a["scale"])
                obj["model"], obj["editorId"], obj["veil"] = model, a["editorId"] or "", a.get("veil") or ""
                groups["actors"].objects.link(obj)
    for land in scene["land"]:
        landscape(land, materials, groups["land"])
    if scene["water"] is not None:
        ocean(scene, materials, groups["land"])
        bpy.context.scene["water"] = scene["water"] * UNIT
    world = bpy.data.worlds.new("world")
    world.use_nodes = True
    ambient = srgb(scene["ambient"]["color"]) if scene["ambient"] else (0.02, 0.025, 0.04)
    world.node_tree.nodes["Background"].inputs[0].default_value = (*ambient, 1)
    bpy.context.scene.world = world
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(target).resolve()))
    print(f"built {place}: {len(groups['objects'].objects)} objects, {len(groups['actors'].objects)} actor parts, {len(meshes.cache)} meshes, "
          f"{len(materials.cache)} materials, {len(groups['lights'].objects)} lights -> {target}")
    for model, why in meshes.failed.items():
        print(f"  unread {model}: {why}")


# -------------------------------------------------------------------------------------------------------------- shoot
def set_up(scene, draft):
    """Cycles, as every view and the film use it."""
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "OPTIX"
    prefs.get_devices()
    for device in prefs.devices:
        device.use = device.type == "OPTIX"
    scene.render.engine = "CYCLES"
    scene.cycles.device = "GPU"
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.cycles.transparent_max_bounces = 32
    scene.cycles.sample_clamp_indirect = 4.0
    scene.cycles.fast_gi_method = "ADD"
    scene.render.use_persistent_data = True
    scene.render.use_simplify = True
    scene.cycles.texture_limit_render = "1024" if draft else "2048"
    scene.view_settings.view_transform = "AgX"


class Place:
    """An assembled place, open in Blender, and what a shot changes in it."""

    def __init__(self, assets, blend, draft):
        bpy.ops.wm.open_mainfile(filepath=str(Path(blend).resolve()))
        self.scene = bpy.context.scene
        set_up(self.scene, draft)
        self.lights = {o: o.data.energy for o in bpy.data.objects if o.type == "LIGHT"}
        self.materials = Materials(Path(assets) / "data")
        self.veils = veil.Veils()
        self.camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
        self.camera.data.clip_end = 5000
        self.scene.collection.objects.link(self.camera)
        self.scene.camera = self.camera
        self.scene.world.light_settings.distance = 4.0

    def light(self, shot):
        """Lamps, sky, exposure and what shows: all that a shot sets but the camera."""
        scene = self.scene
        for lamp in [o for o in bpy.data.objects if o.get("fill")]:
            bpy.data.objects.remove(lamp)
        for position, watts, colour in shot.get("fill", []):
            data = bpy.data.lights.new("fill", "POINT")
            data.energy, data.color, data.shadow_soft_size = watts, colour, 0.5
            lamp = bpy.data.objects.new("fill", data)
            lamp.location, lamp["fill"] = Vector(position) * UNIT, True
            scene.collection.objects.link(lamp)
        scene.cycles.use_fast_gi = "sky" not in shot  # the cell's ambient light, which walls would block as real light
        if "sky" in shot:
            night(shot, self.materials)
        else:
            scene.world.node_tree.nodes["Background"].inputs[1].default_value = shot.get("ambient", 1.0)
            scene.world.light_settings.ao_factor = shot.get("ambient", 1.0)
        scene.view_settings.exposure = shot.get("exposure", 0.0)
        scene.view_settings.look = shot.get("look", "AgX - Medium High Contrast")
        self.show(shot, shot.get("veils", {}))

    def show(self, shot, levels):
        """How much of each veiled group shows; its lights go with it."""
        self.veils.set(levels)
        for lamp, energy in self.lights.items():
            lamp.data.energy = energy * shot.get("lights", 1.0) * self.veils.level(lamp.get("veil"))

    def aim(self, shot):
        eye, look = Vector(shot["camera"]) * UNIT, Vector(shot["target"]) * UNIT
        self.camera.location = eye
        self.camera.rotation_euler = (look - eye).to_track_quat("-Z", "Y").to_euler()
        self.camera.data.lens = shot.get("lens", 24)
        self.camera.data.shift_x, self.camera.data.shift_y = shot.get("shift", (0, 0))  # view camera: keeps verticals vertical


def shoot(assets, blend, shots, output, draft):
    place = Place(assets, blend, draft)
    scene = place.scene
    for shot in json.loads(Path(shots).read_text(encoding="utf-8")):
        w, h = shot.get("size", [1920, 1080])
        scale = 0.4 if draft else 1.0
        scene.render.resolution_x, scene.render.resolution_y = round(w * scale), round(h * scale)
        scene.cycles.samples = 48 if draft else shot.get("samples", 256)
        place.aim(shot)
        place.light(shot)
        scene.render.filepath = str((Path(output) / f"{shot['name']}.png").resolve())
        started = time.time()
        bpy.ops.render.render(write_still=True)
        print(f"rendered {shot['name']} in {time.time() - started:.0f} s")


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    if args[0] == "build":
        build(*args[1:5])
    elif args[0] == "shoot":
        shoot(*args[1:5], draft="--draft" in args)
    else:
        sys.exit(f"unknown command: {args[0]}")


if __name__ == "__main__":
    main()
