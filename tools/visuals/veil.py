"""Things that appear or vanish in a view: each group of objects shows below a height that moves, with a bright edge there.

A group is a set of objects that carry the same "veil" property. At level 1 it is whole and keeps its own materials, at
level 0 it is gone; between the two, its materials are copies that fade by height. Used by castle3d.py and by the film.
"""
import bpy
from mathutils import Vector

GRAIN = 0.12  # part of the height over which the edge is ragged
GLOW = 0.03  # part of the height that shines under the edge


class Veil:
    def __init__(self, name, objects, colour, strength):
        self.name, self.objects, self.level = name, objects, 1.0
        self.whole = {o: o.data for o in objects}
        heights = {o: [(o.matrix_world @ Vector(c)).z for c in o.bound_box] for o in objects}
        self.span = {o: (min(z), max(z)) for o, z in heights.items()}
        self.foot, self.top = min(low for low, _ in self.span.values()), max(high for _, high in self.span.values())
        self.group, self.height = self.fade(colour, strength)
        materials, meshes, self.fading = {}, {}, {}
        for obj in objects:
            if obj.data not in meshes:
                meshes[obj.data] = mesh = obj.data.copy()
                for i, mat in enumerate(mesh.materials):
                    if mat not in materials:
                        materials[mat] = self.fading_copy(mat)
                    mesh.materials[i] = materials[mat]
            self.fading[obj] = meshes[obj.data]

    def fade(self, colour, strength):
        """A node group that gives, at a point of the group, whether it shows and how much it shines."""
        tree = bpy.data.node_groups.new(f"veil {self.name}", "ShaderNodeTree")
        for socket in ("Shown", "Shine"):
            tree.interface.new_socket(socket, in_out="OUTPUT", socket_type="NodeSocketFloat")
        tree.interface.new_socket("Colour", in_out="OUTPUT", socket_type="NodeSocketColor")
        nodes, links, tall = tree.nodes, tree.links, self.top - self.foot

        def maths(operation, *values):
            node = nodes.new("ShaderNodeMath")
            node.operation = operation
            for socket, value in zip(node.inputs, values):
                if isinstance(value, bpy.types.NodeSocket):
                    links.new(value, socket)
                else:
                    socket.default_value = value
            return node.outputs[0]

        place, split, noise = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeTexNoise")
        links.new(place.outputs["Position"], split.inputs[0])
        links.new(place.outputs["Position"], noise.inputs["Vector"])
        noise.inputs["Scale"].default_value, noise.inputs["Detail"].default_value = 9 / tall, 4.0
        level = nodes.new("ShaderNodeValue")
        ragged = maths("MULTIPLY", maths("SUBTRACT", noise.outputs[0], 0.5), GRAIN * tall)
        under = maths("SUBTRACT", level.outputs[0], maths("ADD", split.outputs[2], ragged))  # metres below the edge
        near = maths("MAXIMUM", 0.0, maths("SUBTRACT", 1.0, maths("DIVIDE", under, GLOW * tall)))
        out, tint = nodes.new("NodeGroupOutput"), nodes.new("ShaderNodeRGB")
        tint.outputs[0].default_value = (*colour, 1)
        links.new(maths("GREATER_THAN", under, 0.0), out.inputs["Shown"])
        links.new(maths("MULTIPLY", maths("POWER", near, 2.0), strength), out.inputs["Shine"])
        links.new(tint.outputs[0], out.inputs["Colour"])
        return tree, level.outputs[0]

    def fading_copy(self, mat):
        mat = mat.copy()
        mat.cycles.emission_sampling = "NONE"
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        out = next(n for n in nodes if n.bl_idname == "ShaderNodeOutputMaterial").inputs["Surface"]
        surface = out.links[0].from_socket
        group = nodes.new("ShaderNodeGroup")
        group.node_tree = self.group
        shine, both, mix = nodes.new("ShaderNodeEmission"), nodes.new("ShaderNodeAddShader"), nodes.new("ShaderNodeMixShader")
        links.new(group.outputs["Colour"], shine.inputs["Color"])
        links.new(group.outputs["Shine"], shine.inputs["Strength"])
        links.new(surface, both.inputs[0])
        links.new(shine.outputs[0], both.inputs[1])
        links.new(group.outputs["Shown"], mix.inputs[0])
        links.new(nodes.new("ShaderNodeBsdfTransparent").outputs[0], mix.inputs[1])
        links.new(both.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], out)
        return mat

    def set(self, level):
        """0: nothing shows, 1: all of it."""
        self.level = level = min(1.0, max(0.0, level))
        tall = self.top - self.foot
        margin = (GRAIN / 2 + GLOW) * tall
        edge = self.foot - margin + level * (tall + 2 * margin)
        self.height.default_value = edge
        for obj, (low, _) in self.span.items():
            mesh = self.whole[obj] if level >= 1 else self.fading[obj]
            if obj.data is not mesh:
                obj.data = mesh
            hidden = level <= 0 or low - GRAIN / 2 * tall > edge
            if obj.hide_render != hidden:
                obj.hide_render = hidden


class Veils:
    """Every group of a place, by name. "NAME-absent" is what stands there while NAME does not: it shows the other way round."""

    COLOURS = {"castle": ((0.42, 0.07, 1.0), 3.5), "castle-absent": ((0.55, 0.12, 1.0), 0.0)}
    DEFAULT = ((0.55, 0.15, 1.0), 5.0)

    def __init__(self):
        groups = {}
        for obj in bpy.data.objects:
            if obj.get("veil") and obj.type == "MESH":
                groups.setdefault(obj["veil"], []).append(obj)
        self.known = {name: Veil(name, objects, *self.COLOURS.get(name, self.DEFAULT)) for name, objects in groups.items()}

    def level(self, name):
        return self.known[name].level if name in self.known else 1.0

    def set(self, levels):
        """The groups that are not named show whole."""
        unknown = set(levels) - set(self.known)
        if unknown:
            raise SystemExit(f"no veil {sorted(unknown)} in this place (veils: {sorted(self.known)})")
        for name, veil in self.known.items():
            of = name.removesuffix("-absent")
            veil.set(levels.get(name, 1.0) if of == name else 1.0 - levels.get(of, 1.0))
