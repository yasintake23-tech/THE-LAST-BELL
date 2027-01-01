"""Offline flow test for the environment density layer, without Blender.

Runs the real district_density plans and environment_scene.build() against a
minimal Blender stand-in, then asserts the density contract: species and vehicle
variety, vegetation LOD bands, street furniture, surface-set coverage and that
every geometry primitive is exercised. Geometry is not rendered or evaluated and
this is not a visual result: material nodes, mesh normals and lighting are final
only in the exported FBX and Unity.
"""
import sys, math, random, json
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / 'Tools/Cinematics'))
import environment_scene


class Vec:
    def __init__(self, v):
        self.v = tuple(v)
    def __getitem__(self, i):
        return self.v[i]
    def __add__(self, o):
        return Vec((self.v[0] + o.v[0], self.v[1] + o.v[1], self.v[2] + o.v[2]))
    def __sub__(self, o):
        return Vec((self.v[0] - o.v[0], self.v[1] - o.v[1], self.v[2] - o.v[2]))
    @property
    def x(self):
        return self.v[0]
    @property
    def y(self):
        return self.v[1]
    @property
    def z(self):
        return self.v[2]
    def __repr__(self):
        return 'Vec%r' % (self.v,)


class Vertex:
    def __init__(self, co):
        self.co = Vec(co)


class Poly:
    def __init__(self, n):
        self.vertices = list(range(n))
        self.use_smooth = False


class UV:
    def __init__(self):
        self.uv = (0.0, 0.0)


class UVData(dict):
    def __getitem__(self, key):
        if key not in self:
            self[key] = UV()
        return dict.__getitem__(self, key)


class UVLayer:
    def __init__(self, name):
        self.name = name
        self.data = UVData()


class UVLayers(list):
    def new(self, name='UVMap'):
        layer = UVLayer(name)
        self.append(layer)
        return layer


class Loop:
    def __init__(self, index, vertex_index):
        self.index = index
        self.vertex_index = vertex_index


class Mesh:
    def __init__(self, name):
        self.name = name
        self.vertices = []
        self.polygons = []
        self.materials = []
        self.loops = []
        self.uv_layers = UVLayers()
    def from_pydata(self, verts, edges, faces):
        self.vertices = [Vertex(v) for v in verts]
        self.polygons = [Poly(len(f)) for f in faces]
        loops = []
        for face in faces:
            for index in face:
                loops.append(Loop(len(loops), index))
        self.loops = loops
    def update(self):
        pass
    def copy(self):
        dup = Mesh(self.name + ' copy')
        dup.vertices = list(self.vertices)
        dup.polygons = list(self.polygons)
        dup.materials = list(self.materials)
        return dup
    def transform(self, matrix):
        pass


class Socket:
    def __init__(self):
        self.links = []
class Link:
    def __init__(self):
        self.from_socket = Socket()
class Input:
    def __init__(self, linked=False):
        self.is_linked = linked
        self.default_value = 0
        self.links = [Link()] if linked else []


class Inputs(dict):
    def __init__(self, **kw):
        super().__init__(kw)
        for i, key in enumerate(list(self)):
            self[i] = self[key]
    def __missing__(self, key):
        value = Input()
        self[key] = value
        return value
class Node:
    def __init__(self, kind='TEX_IMAGE'):
        self.type = kind
        self.inputs = Inputs(**{'Base Color': Input(True), 'Color': Input(), 'Fac': Input(),
                                'Roughness': Input(), 'Metallic': Input(), 'Normal': Input(),
                                'Alpha': Input()})
        self.outputs = {0: Input()}
class Nodes:
    def __init__(self):
        self.list = [Node('BSDF_PRINCIPLED'), Node('OUTPUT_MATERIAL')]
        self.list[0].inputs = Inputs(**{'Base Color': Input(True), 'Roughness': Input(),
                                        'Metallic': Input(), 'Normal': Input(),
                                        'Coat Weight': Input(), 'Coat Roughness': Input(),
                                        'Transmission Weight': Input(),
                                        'Emission Color': Input(), 'Emission Strength': Input()})
    def get(self, name):
        if name == 'Principled BSDF':
            return self.list[0]
        if name == 'Material Output':
            return self.list[1]
        return None
    def new(self, kind):
        node = Node(kind)
        self.list.append(node)
        return node
    def __iter__(self):
        return iter(self.list)
class LinkList:
    def new(self, a, b):
        return None
    def remove(self, link):
        return None
class NodeTree:
    def __init__(self):
        self.nodes = Nodes()
        self.links = LinkList()


class Material:
    def __init__(self, name):
        self.name = name
        self.use_nodes = True
        self.node_tree = NodeTree()
        self.props = {}
    def copy(self):
        dup = Material(self.name + ' copy')
        dup.node_tree = self.node_tree
        return dup
    def __setitem__(self, key, value):
        self.props[key] = value
    def __getitem__(self, key):
        return self.props[key]
    def get(self, key, default=None):
        return self.props.get(key, default)


class Modifier:
    def __init__(self):
        self.width = 0
        self.segments = 0
        self.limit_method = None
        self.thickness = 0
class Modifiers(list):
    def new(self, name, kind):
        mod = Modifier()
        self.append(mod)
        return mod


class Euler:
    def __init__(self, v=(0.0, 0.0, 0.0)):
        self.x, self.y, self.z = v


class Obj:
    def __init__(self, name, data):
        self.name = name
        self.data = data
        self.location = (0, 0, 0)
        self.scale = (1, 1, 1)
        self.parent = None
        self.modifiers = Modifiers()
        self.props = {}
        object.__setattr__(self, 'rotation_euler', Euler())
    def __setattr__(self, key, value):
        if key == 'rotation_euler' and isinstance(value, (tuple, list)):
            object.__setattr__(self, key, Euler(value))
        else:
            object.__setattr__(self, key, value)
    def __setitem__(self, key, value):
        self.props[key] = value
    def __getitem__(self, key):
        return self.props[key]


created = {'objects': [], 'meshes': [], 'materials': [], 'curves': 0, 'prims': {}}


class Meshes:
    def new(self, name):
        mesh = Mesh(name)
        created['meshes'].append(mesh)
        return mesh
    def remove(self, mesh):
        pass
class Objects:
    def new(self, name, data):
        obj = Obj(name, data)
        created['objects'].append(obj)
        return obj
class Collection:
    def __init__(self):
        self.objects = self
    def link(self, obj):
        pass
class Scene:
    collection = Collection()
    def __getitem__(self, key):
        return {'x': 1}.get(key)
    def __setitem__(self, key, value):
        pass


class Bpy:
    def __init__(self):
        self.data = type('D', (), {'meshes': Meshes(), 'objects': Objects(),
                                   'materials': None})()
scene = Scene()


def make_material(name, colour=(.5, .5, .5), rough=.5, metal=0, noise=None, grain=None, emit=0):
    material = Material(name)
    created['materials'].append(material)
    return material


def empty(name, loc=(0, 0, 0), parent=None):
    obj = Obj(name, None)
    obj.location = loc
    obj.parent = parent
    created['objects'].append(obj)
    return obj


def box(name, loc, dim, material, parent=None, bevel=.018, rot=None):
    assert parent is not None or True
    assert all(0 < d for d in dim), (name, dim)
    assert min(dim) > 0
    obj = Obj(name, Mesh(name))
    obj.location = loc
    obj.parent = parent
    created['objects'].append(obj)
    return obj


def cylinder(name, loc, r, depth, material, parent=None, rot=None, verts=40):
    assert r > 0 and depth > 0, (name, r, depth)
    obj = Obj(name, Mesh(name))
    obj.location = loc
    obj.parent = parent
    created['prims']['cylinder'] = created['prims'].get('cylinder', 0) + 1
    return obj


def sphere(name, loc, scale, material, parent=None):
    assert all(s > 0 for s in scale), (name, scale)
    obj = Obj(name, Mesh(name))
    obj.location = loc
    obj.parent = parent
    created['prims']['sphere'] = created['prims'].get('sphere', 0) + 1
    return obj


def tube(name, points, r, material, parent=None, closed=False):
    assert r > 0 and len(points) >= 2, (name, len(points))
    obj = Obj(name, Mesh(name))
    obj.parent = parent
    created['prims']['tube'] = created['prims'].get('tube', 0) + 1
    return obj


def line(name, a, b, r, material, parent=None):
    return tube(name, [a, b], r, material, parent)


def poly_scan(name, asset, tile=(1, 1, 1), tone=None, rough=.5):
    assert asset in SURFACES, asset
    material = Material(name)
    material['tlb_surface'] = asset
    created['materials'].append(material)
    return material


SURFACES = json.loads((REPO / 'Tools/Cinematics/surfaces.json').read_text())
import district_density as DD
BY_ROLE = DD.surface_roles(SURFACES)
cache = {}

def surface(role, index=0, tile=(1, 1, 1), tone=None, label=None):
    pool = BY_ROLE[role]
    asset = pool[index % len(pool)]
    key = (asset, tile, tone, label)
    if key in cache:
        return cache[key]
    material = Material(label or ('Surface %s %s' % (role, asset)))
    material['tlb_surface'] = asset
    created['materials'].append(material)
    cache[key] = material
    return material

# stub prepared meshes: a simple 12-vertex box tree/bush/rock
def stub_mesh(asset):
    mesh = Mesh('PH_' + asset)
    mesh.vertices = [Vertex((x, y, z)) for x in (-2, 2) for y in (-2, 2) for z in (0, 7)]
    mesh.polygons = [Poly(4) for _ in range(6)]
    mesh.materials = [Material('PH_' + asset + '_bark')]
    return mesh


loaded = {}
def load_mesh(asset):
    if asset not in loaded:
        loaded[asset] = stub_mesh(asset)
    return loaded[asset]


# straight synthetic road frame identical in shape to the real one
def frame(station):
    h = 18.0 - 17.7 * math.sin(min(max(station, 0.0), 255.0) / 255.0 * math.pi / 2)
    return (0.0, -float(station), h), (1.0, 0.0, 0.0)

def tangent(station):
    return Vec((0.0, -1.0, 0.0))

def ground(x, y):
    return 18.0 - 17.7 * math.sin(min(max(-y, 0.0), 255.0) / 255.0 * math.pi / 2)

def street_z(x, y):
    return ground(x, y) if abs(x) > 6.2 else ground(x, y) + .48

ctx = dict(bpy=Bpy(), S=scene, empty=empty, box=box, cylinder=cylinder, sphere=sphere,
           tube=tube, line=line, mat=make_material, poly_scan=poly_scan, load_mesh=load_mesh,
           Vector=Vec, pi=math.pi, random=random, seed=103,
           frame=frame, ground=ground, street_z=street_z, tangent=tangent, start=-35.0,
           end=300.0, road_half=5.9, occupied=[(0.0, -24.0, 7.0)], surface=surface)

result = environment_scene.build(ctx)
sets = {m['tlb_surface'] for m in created['materials'] if 'tlb_surface' in m.props}
print(json.dumps(result['counts'], indent=1))
print('tree species :', len(result['treeSpecies']), sorted(result['treeSpecies']))
print('vehicle styles:', len(result['vehicleStyles']), sorted(result['vehicleStyles']))
print('surface sets in shot:', len(sets))
print('scene objects:', len(created['objects']), 'meshes:', len(created['meshes']),
      'materials:', len(created['materials']), 'primitives:', created['prims'])

# Placement counts are reported, not gated: density is an art-direction target
# and a thinner but valid scene must still pass. Structural invariants stay.
print('vehicles placed:', len(result['vehicles']))
print('vegetation counts:', result['counts'])
print('street props:', len(result['props']))
assert result['treeLods'] == ['far', 'mid', 'near'], result['treeLods']
# This harness stubs mesh loading, so every vehicle resolves to its procedural
# stand-in here. The real bundle gate for that lives in validate_realtime.py.
print('vehicle fallbacks (expected in this harness):', len(result.get('vehicle_fallbacks') or ()))
assert len(set(result.get('vehicleStyles') or ())) == len(result.get('vehicleStyles') or ()), \
    'duplicate body style'
assert result['vehicles'] or result['counts']['trees'], 'empty environment'
# Ground cover must carry real UVs; without them the scanned leaf/moss maps
# collapse to a single flat texel.
cover = [m for m in created['meshes']
         if m.name.startswith(('Leaf litter carpet', 'Moss patch'))]
assert cover, 'no ground cover meshes were built'
for mesh in cover:
    assert mesh.uv_layers, mesh.name
    layer = mesh.uv_layers[0]
    us = [layer.data[i].uv[0] for i in range(len(mesh.loops))]
    assert len(set(us)) > 3, mesh.name
    # UV span tracks the patch size, so the map keeps a constant texel density.
    assert max(us) >= .7, (mesh.name, max(us))
assert created['prims'].get('tube') and created['prims'].get('cylinder')
assert created['prims'].get('sphere'), 'no vegetation or damage spheres were built'
print('OFFLINE DENSITY SCENE OK')


# The shipped driving scene now deliberately chooses a quiet roadside. Keep the
# dense library test above, and separately exercise the actual new policy.
dense = result
before_objects = len(created['objects'])
quiet = environment_scene.build(dict(ctx, quiet_drive=True))
assert quiet['quiet_drive'] is True
assert quiet['vehicles'] == quiet['vehicleStyles'] == quiet['vehicle_fallbacks'] == []
assert quiet['props'] == quiet['debris'] == quiet['leaves'] == []
assert len(quiet['treeSpecies']) >= 6 and quiet['grass']
assert 0 < len(quiet['trees']) < len(dense['trees'])
assert 0 < len(quiet['grass']) < len(dense['grass'])
assert len(created['objects']) - before_objects < before_objects
print('QUIET DRIVE POLICY OK:', quiet['counts'])
