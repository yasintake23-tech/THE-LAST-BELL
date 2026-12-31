"""Execute vehicle_models.build() against a stub bpy, without launching Blender.

The volume test proves the loft maths; this one proves the real build path does
not call a helper with the wrong signature or touch a missing context key. It
stubs only the Blender API surface that build_opening.py's primitives use, then
runs the production module unmodified.
"""
import math
import random
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import district_density as DD  # noqa: E402
import vehicle_models as VM  # noqa: E402


class Socket:
    def __init__(self, name):
        self.name = name
        self.default_value = None
        self.links = []


class Inputs(dict):
    def __init__(self):
        super().__init__({name: Socket(name) for name in (
            'Base Color', 'Metallic', 'Roughness', 'Coat Weight', 'Coat Roughness',
            'Transmission Weight', 'IOR')})


class Node:
    def __init__(self, name='Principled BSDF'):
        self.name = name
        self.inputs = Inputs()


class Nodes(list):
    def get(self, name):
        for node in self:
            if node.name == name:
                return node
        return None

    def new(self, kind):
        node = Node(kind)
        self.append(node)
        return node


class NodeTree:
    def __init__(self):
        self.nodes = Nodes([Node()])


class Material:
    def __init__(self, name):
        self.name = name
        self.node_tree = NodeTree()
        self.diffuse_color = (1, 1, 1, 1)
        self.props = {}
        self.use_nodes = True

    def __setitem__(self, key, value):
        self.props[key] = value

    def __getitem__(self, key):
        return self.props[key]


class Modifier:
    def __init__(self, name, kind):
        self.name = name
        self.type = kind
        self.width = self.thickness = self.segments = 0


class Modifiers(list):
    def new(self, name, kind):
        modifier = Modifier(name, kind)
        self.append(modifier)
        return modifier


class Polygon:
    def __init__(self, index, size):
        self.vertices = list(range(size))
        self.use_smooth = False


class Mesh:
    def __init__(self, name):
        self.name = name
        self.materials = []
        self.uv_layers = self
        self.vertices = []
        self.loops = []
        self.polygons = []

    def from_pydata(self, verts, edges, faces):
        self.vertices = list(range(len(verts)))
        self.polygons = [Polygon(i, len(face)) for i, face in enumerate(faces)]

    def update(self):
        pass


class Vec(tuple):
    """Minimal mathutils.Vector stand-in: tuple storage plus vector maths."""

    def __new__(cls, values=(0.0, 0.0, 0.0)):
        return super().__new__(cls, (float(values[0]), float(values[1]), float(values[2])))

    def __add__(self, other):
        return Vec((self[0] + other[0], self[1] + other[1], self[2] + other[2]))

    def __sub__(self, other):
        return Vec((self[0] - other[0], self[1] - other[1], self[2] - other[2]))

    def __mul__(self, scalar):
        return Vec((self[0] * scalar, self[1] * scalar, self[2] * scalar))

    __rmul__ = __mul__


class Euler(list):
    def __init__(self, values=(0, 0, 0)):
        super().__init__(values)

    @property
    def z(self):
        return self[2]

    @z.setter
    def z(self, value):
        self[2] = value

    @property
    def x(self):
        return self[0]

    @x.setter
    def x(self, value):
        self[0] = value


class Object:
    def __init__(self, name, data):
        self.name = name
        self.data = data
        self.parent = None
        self.location = (0, 0, 0)
        self.rotation_euler = Euler()
        self.scale = (1, 1, 1)
        self.modifiers = Modifiers()
        self.material_slots = []
        self._props = {}

    def __setitem__(self, key, value):
        self._props[key] = value

    def __getitem__(self, key):
        return self._props[key]

    def __contains__(self, key):
        return key in self._props


class Collection:
    def __init__(self):
        self.objects = Objects()


class Objects(list):
    def new(self, name, data):
        obj = Object(name, data)
        created.append(obj)
        return obj

    def link(self, obj):
        pass


created = []


class Data:
    def __init__(self):
        self.objects = Objects()
        self.meshes = self
        self.materials = self
        self.curves = self

    def new(self, name, kind=None):
        if kind == 'CURVE':
            return Mesh(name)
        if name in ('MESH',):
            return Mesh(name)
        if isinstance(kind, str) and kind == 'MESH':
            return Mesh(name)
        return Mesh(name)


class MeshOps:
    def __init__(self, bpy):
        self.bpy = bpy

    def primitive_cylinder_add(self, vertices=32, radius=.5, depth=1.0):
        obj = Object('Cylinder', Mesh('Cylinder'))
        obj.data.polygons = [Polygon(0, 4), Polygon(1, vertices)]
        self.bpy.context.object = obj
        created.append(obj)

    def primitive_uv_sphere_add(self, segments=24, ring_count=12):
        obj = Object('Sphere', Mesh('Sphere'))
        obj.data.polygons = [Polygon(0, 4), Polygon(1, 3)]
        self.bpy.context.object = obj
        created.append(obj)


class ObjectOps:
    @staticmethod
    def shade_smooth():
        pass


class Ops:
    def __init__(self, bpy):
        self.mesh = MeshOps(bpy)
        self.object = ObjectOps()


class Context:
    def __init__(self):
        self.object = None


class Bpy:
    def __init__(self):
        self.data = Data()
        self.ops = Ops(self)
        self.context = Context()


def build_scene():
    bpy = Bpy()
    scene = type('Scene', (), {'collection': Collection()})()
    materials = {}

    def mat(name, colour, rough=.5, metal=0.0, noise=None, grain=None, emit=0):
        if name not in materials:
            material = Material(name)
            bsdf = material.node_tree.nodes.get('Principled BSDF')
            bsdf.inputs['Base Color'].default_value = tuple(colour)
            materials[name] = material
        return materials[name]

    def empty(n, loc=(0, 0, 0), parent=None):
        obj = bpy.data.objects.new(n, None)
        obj.parent, obj.location = parent, loc
        return obj

    def box(n, loc, dim, m, parent=None, bevel=.018, rot=None):
        mesh = bpy.data.meshes.new(n)
        mesh.from_pydata([(0, 0, 0)] * 8, [], [(0, 1, 2, 3)] * 6)
        obj = bpy.data.objects.new(n, mesh)
        obj.parent, obj.location = parent, loc
        if rot:
            obj.rotation_euler = rot
        mesh.materials.append(m)
        if bevel:
            obj.modifiers.new('Worn edge radius', 'BEVEL').width = min(bevel, min(dim) * .45)
            obj.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
        return obj

    def cylinder(n, loc, r, depth, m, parent=None, rot=None, verts=40):
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth)
        obj = bpy.context.object
        obj.name, obj.parent, obj.location = n, parent, loc
        obj.rotation_euler = rot or (0, 0, 0)
        obj.data.materials.append(m)
        obj.modifiers.new('Rounded lip', 'BEVEL').width = min(.008, depth * .08)
        obj.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
        return obj

    def sphere(n, loc, scale, m, parent=None):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12)
        obj = bpy.context.object
        obj.name, obj.parent, obj.location, obj.scale = n, parent, loc, scale
        obj.data.materials.append(m)
        return obj

    def tube(n, points, r, m, parent=None, closed=False):
        curve = bpy.data.curves.new(n, 'CURVE')
        obj = bpy.data.objects.new(n, curve)
        obj.parent = parent
        curve.materials.append(m)
        for point in points:
            if len(point) != 3:
                raise AssertionError(f'{n}: tube point {point!r} is not 3D')
            if not all(isinstance(value, (int, float)) for value in point):
                raise AssertionError(f'{n}: tube point {point!r} is not numeric')
        return obj

    def line(n, a, b, r, m, parent=None):
        return tube(n, [a, b], r, m, parent)

    def mesh_object(name, verts, faces, material, parent=None, smooth=True, bevel=0.0):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(verts, [], faces)
        mesh.materials.append(material)
        obj = bpy.data.objects.new(name, mesh)
        obj.parent = parent
        return obj

    def surface(role, index, tile, tone, label):
        material = Material(f'{label} {role} {index}')
        material['tlb_surface'] = role
        return material

    ctx = dict(bpy=bpy, S=scene, seed=103, mat=mat, empty=empty, box=box, cylinder=cylinder,
               sphere=sphere, tube=tube, line=line, mesh_object=mesh_object,
               surface=surface, load_mesh=lambda key: Mesh(key), Vector=Vec,
               random=random.Random(103),
               glass_variants=[
                   dict(name='Laminated car glazing', roughness=.06, metal=0.0,
                        transmission=1.0, coat=.30),
                   dict(name='Factory tinted glazing', roughness=.10, metal=0.0,
                        transmission=.92, coat=.22),
                   dict(name='Sun hazed glazing', roughness=.28, metal=0.0,
                        transmission=.80, coat=.10)],
               grille=mat('Grille satin', (.10, .105, .11), .38, .85),
               tyre=mat('Worn tyre rubber', (.02, .019, .018), .74, 0, 240),
               rim=mat('Pitted alloy wheel', (.34, .35, .36), .42, .78, 60),
               trim=mat('Faded black plastic trim', (.035, .034, .033), .62, 0, 180),
               lens=mat('Clouded headlamp lens', (.72, .70, .62), .28, 0, emit=.05),
               chassis=mat('Underbody and suspension', (.028, .027, .026), .78, .35, 90),
               scratch=mat('Scuffed bare metal', (.34, .33, .30), .34, .68, 210))
    return ctx, bpy, scene


def main():
    ctx, bpy, scene = build_scene()
    frame = lambda s: ((0.0, -s, 18.0 - 17.7 * math.sin(min(s, 255.0) / 255.0 * math.pi / 2)),
                       (1.0, 0.0, 0.0))
    kerb = lambda index, random_: (12.0 + index * 26.0, 6.6)
    court = lambda index, random_: (150.0 + index * 7.0, 16.5)
    plan = DD.vehicle_plan(frame, 103, kerb, court)
    total = 0
    for spec in plan:
        spec['profile'] = DD.PROFILES[spec['style']]
        spec['cabin'] = DD.CABINS[spec['style']]
        before = len(created)
        root = VM.build(ctx, spec)
        built = len(created) - before
        total += built
        if built < 40:
            raise AssertionError(f"{spec['id']} produced only {built} objects")
        if root is None or root.parent is not None:
            raise AssertionError(f"{spec['id']} root is not a scene-level empty")
        if not root['tlb_vehicle']:
            raise AssertionError(f"{spec['id']} root carries no vehicle tag")
        if abs(root['tlb_length'] - spec['length']) > 1e-6:
            raise AssertionError(f"{spec['id']} root length does not match its plan")
        # Every mesh child must be parented to the vehicle root, never orphaned.
        for obj in created[before:]:
            if obj.data is not None and obj.parent is None and obj is not root:
                raise AssertionError(f"{spec['id']}: {obj.name} escaped the root")
    print(f'OK {len(plan)} vehicles built, {total} objects, '
          f'{total / len(plan):.1f} objects per body, '
          f'{len({spec["style"] for spec in plan})} styles')
    return 0


if __name__ == '__main__':
    sys.exit(main())
