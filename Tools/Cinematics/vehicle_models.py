"""Lofted, panel-separated parked vehicles for the Academy approach.

The first density pass extruded a flat side silhouette, so every car read as a
slab from a three-quarter view and the wheels sat buried inside the body. Each
body is now swept as a closed cross-section loft with taper, shoulder rounding
and real arch cut-outs, then dressed with separate glazing, lamp, bumper, trim
and wheel assemblies. Geometry generation is pure Python so the topology can be
checked without Blender.
"""
import math

TAU = 2 * math.pi


def _clamp(value, low, high):
    return low if value < low else high if value > high else value


def top_curve(profile):
    """The upper silhouette only: the profile loops back along the underside."""
    curve = [profile[0]]
    for point in profile[1:]:
        if point[0] <= curve[-1][0]:
            break
        curve.append(point)
    return curve


def sample(curve, y):
    if y <= curve[0][0]:
        return curve[0][1]
    if y >= curve[-1][0]:
        return curve[-1][1]
    for (y0, z0), (y1, z1) in zip(curve, curve[1:]):
        if y0 <= y <= y1:
            span = y1 - y0
            return z0 if span <= 1e-9 else z0 + (z1 - z0) * (y - y0) / span
    return curve[-1][1]


def taper(y, half_length, nose_bias=.5):
    """Narrow the body towards the bumper ends without pinching the doors."""
    t = _clamp(abs(y) / max(half_length, .01), 0.0, 1.0)
    end = .16 + (.05 * nose_bias if y > 0 else 0.0)
    return 1.0 - end * t * t - .07 * t ** 4


def arch_lift(y, wheels, radius, clearance=.012):
    """Raise the sill inside each wheel arch, which cuts a real wheel opening."""
    lift = 0.0
    for wheel_y in wheels:
        dy = y - wheel_y
        if abs(dy) < radius:
            lift = max(lift, math.sqrt(radius * radius - dy * dy) - clearance)
    return lift


def _ring(y, half, sill, belt, shoulder, roof=None):
    """Closed cross-section from the bottom centre around the flank to the top."""
    span = max(belt - sill, .001)
    if roof is None:
        pts = [
            (half * .72, sill),
            (half * .97, sill + span * .30),
            (half, sill + span * .74),
            (half * .97, belt - .012),
            (half * .60, belt),
            (-half * .60, belt),
            (-half * .97, belt - .012),
            (-half, sill + span * .74),
            (-half * .97, sill + span * .30),
            (-half * .72, sill),
            (0.0, sill),
        ]
    else:
        pts = [
            (half * .72, sill),
            (half * .97, sill + span * .30),
            (half, sill + span * .74),
            (half * .97, belt - .010),
            (half * shoulder, belt),
            (half * shoulder * .98, roof - .055),
            (half * shoulder * .55, roof),
            (-half * shoulder * .55, roof),
            (-half * shoulder * .98, roof - .055),
            (-half * shoulder, belt),
            (-half * .97, belt - .010),
            (-half, sill + span * .74),
            (-half * .97, sill + span * .30),
            (-half * .72, sill),
            (0.0, sill),
        ]
    return [(x, y, z) for x, z in pts]


def loft(rings, cap_start=True, cap_end=True):
    """Quad strip between consecutive rings; every interior edge is shared twice."""
    count = len(rings[0])
    verts = []
    for ring in rings:
        verts.extend(ring)
    faces = []
    for index in range(len(rings) - 1):
        a = index * count
        b = a + count
        for i in range(count):
            j = (i + 1) % count
            faces.append((a + i, a + j, b + j, b + i))
    if cap_start:
        faces.append(tuple(range(count - 1, -1, -1)))
    if cap_end:
        base = (len(rings) - 1) * count
        faces.append(tuple(base + i for i in range(count)))
    # Rings wind counter-clockwise seen from +Y, so the strip above faces inward.
    return verts, [tuple(reversed(face)) for face in faces]


def body_geometry(spec, curve, stations=46):
    """Closed body shell: tapered loft with arch cut-outs at both axles."""
    length = spec['length']
    half_length = length / 2
    half = spec['width'] / 2
    sill = spec['sill']
    radius = spec['wheel'] * 1.13
    wheels = (-spec['wheelbase'] / 2, spec['wheelbase'] / 2)
    rings = []
    for index in range(stations):
        y = -half_length + length * index / (stations - 1)
        belt = sample(curve, y)
        if belt < sill + .10:
            belt = sill + .10
        lift = arch_lift(y, wheels, radius)
        rings.append(_ring(y, half * taper(y, half_length), sill + lift, belt, .95))
    return loft(rings)


def cabin_geometry(spec, curve):
    """Greenhouse volume with rake at both ends and tumblehome towards the roof."""
    front, rear, roof, tumble = spec['cabin']
    front *= spec['length_scale']
    rear *= spec['length_scale']
    roof *= spec['height_scale']
    half = spec['width'] / 2
    shoulder = 1.0 - tumble
    stations = 22
    rings = []
    for index in range(stations):
        t = index / (stations - 1)
        y = rear + (front - rear) * t
        belt = max(sample(curve, y), spec['sill'] + .12)
        rise = min(1.0, t / .16) * min(1.0, (1.0 - t) / .18)
        rise = rise * rise * (3 - 2 * rise)
        top = belt + (roof - belt) * (.10 + .90 * rise)
        rings.append(_ring(y, half * taper(y, spec['length'] / 2) * .995, belt,
                           belt, shoulder, top))
    return loft(rings)


def wheel_geometry(spec):
    """Tyre, rim and disc positions in body-local space, flush with the flank."""
    half = spec['width'] / 2
    width = spec['tyre_width']
    axle = spec['wheelbase'] / 2
    x = half - width * .55
    out = []
    for side in (-1, 1):
        for sign in (-1, 1):
            out.append(dict(side=side, sign=sign, x=side * x, y=sign * axle,
                            radius=spec['wheel'], width=width))
    return out


def panel_layout(spec):
    """Distinct panel bands so no two bodies share one uninterrupted shell."""
    length = spec['length']
    belt = spec['sill'] + spec['height'] * .52
    return dict(door_seam=spec['wheelbase'] * .5, handle=belt + .10,
                rub_strip=belt - .14, shoulder=spec['width'] / 2 - .01)


def build(ctx, spec):
    """Create the complete vehicle and return its root empty."""
    bpy = ctx['bpy']
    collection = ctx['S'].collection
    box, cylinder, sphere = ctx['box'], ctx['cylinder'], ctx['sphere']
    tube, line, mat, surface = ctx['tube'], ctx['line'], ctx['mat'], ctx['surface']
    vector = ctx['Vector']
    random_ = ctx['random']
    pi = math.pi

    style = spec['style']
    profile = spec['profile']
    curve = top_curve(profile)
    length = spec['length']
    half = spec['width'] / 2
    # The profile is authored at its own length/height, so each body stretches to
    # the plan's real dimensions rather than being modelled per car.
    scale_y = length / (max(y for y, _ in profile) - min(y for y, _ in profile))
    scale_z = spec['height'] / max(z for _, z in profile)

    paint = surface('painted', int(abs(spec['x'] * 37)) % 3, (.55, .55, .55),
                    tuple(spec['colour']), 'Automotive paint ' + spec['id'])
    paint.name = 'Vehicle paint ' + spec['id']
    bsdf = paint.node_tree.nodes.get('Principled BSDF')
    if bsdf:
        bsdf.inputs['Coat Weight'].default_value = .55 - spec['wear'] * .45
        bsdf.inputs['Coat Roughness'].default_value = .22 + spec['wear'] * .55

    glass = ctx['glass_variants'][int(abs(spec['x'] * 13 + spec['y'] * 7)) % len(ctx['glass_variants'])]
    tyre, rim, trim, lens = ctx['tyre'], ctx['rim'], ctx['trim'], ctx['lens']
    rust = surface('rust', 0, (.9, .9, .9), (.72, .58, .48), 'Weathered body corrosion')
    dirt = surface('soil', 0, (.9, .9, .9), (.52, .47, .40), 'Road film on sills')
    mud = surface('soil', 1, (.8, .8, .8), (.30, .26, .21), 'Caked road mud')
    chassis, scratch = ctx['chassis'], ctx['scratch']

    root = ctx['empty']('Parked vehicle ' + spec['id'], (spec['x'], spec['y'], spec['z']))
    root.rotation_euler.z = math.radians(spec['yaw'])
    root['tlb_vehicle'] = spec['style']
    root['tlb_length'] = length

    def mesh_object(name, verts, faces, material, smooth=True, bevel=.02, solidify=None):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(verts, [], faces)
        mesh.update()
        mesh.materials.append(material)
        for polygon in mesh.polygons:
            polygon.use_smooth = smooth and len(polygon.vertices) == 4
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        obj.parent = root
        if bevel:
            mod = obj.modifiers.new('Panel radius', 'BEVEL')
            mod.width = min(bevel, spec['width'] * .02)
            mod.segments = 3
            mod.limit_method = 'ANGLE'
        if solidify:
            obj.modifiers.new('Panel thickness', 'SOLIDIFY').thickness = solidify
        obj.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
        return obj

    verts, faces = body_geometry(spec, curve)
    mesh_object('Body ' + spec['id'], verts, faces, paint, bevel=.028)

    cabin_verts, cabin_faces = cabin_geometry(spec, curve)
    mesh_object('Greenhouse ' + spec['id'], cabin_verts, cabin_faces, paint, bevel=.022)

    front, rear, roof, tumble = spec['cabin']
    front *= scale_y
    rear *= scale_y
    roof *= scale_z
    glass_half = half * (1.0 - tumble)
    belt_front = sample(curve, front)
    belt_rear = sample(curve, rear)
    pillar = (front + rear) / 2

    for side in (-1, 1):
        for index, (y0, y1) in enumerate(((rear + .04, pillar - .05),
                                          (pillar + .05, front - .04))):
            low = max(sample(curve, y0), sample(curve, y1)) + .045
            verts = [(side * glass_half * 1.005, y0, low),
                     (side * glass_half * 1.005, y1, low),
                     (side * glass_half * .965, y1, roof * .965),
                     (side * glass_half * .965, y0, roof * .965)]
            faces = [(0, 1, 2, 3)] if side > 0 else [(3, 2, 1, 0)]
            mesh_object(f'Side glazing {index} ' + spec['id'], verts, faces, glass,
                        smooth=False, bevel=.004, solidify=.006)

    mesh_object('Windscreen ' + spec['id'],
                [(-glass_half * .95, front + .01, belt_front + .03),
                 (glass_half * .95, front + .01, belt_front + .03),
                 (glass_half * .86, front - (front - rear) * .20, roof - .01),
                 (-glass_half * .86, front - (front - rear) * .20, roof - .01)],
                [(0, 1, 2, 3)], glass, smooth=False, bevel=.004, solidify=.006)
    mesh_object('Rear screen ' + spec['id'],
                [(-glass_half * .95, rear - .01, belt_rear + .03),
                 (glass_half * .95, rear - .01, belt_rear + .03),
                 (glass_half * .86, rear + (front - rear) * .20, roof - .01),
                 (-glass_half * .86, rear + (front - rear) * .20, roof - .01)],
                [(3, 2, 1, 0)], glass, smooth=False, bevel=.004, solidify=.006)

    layout = panel_layout(spec)
    for sign, name in ((1, 'front'), (-1, 'rear')):
        y = sign * (length / 2 - .09)
        box(f'{name} bumper ' + spec['id'], (0, y, spec['sill'] + .16),
            (spec['width'] * .985, .15, .20), trim, root, bevel=.026)
        box(f'{name} plate ' + spec['id'], (0, y + sign * .085, spec['sill'] + .24),
            (.44, .012, .12), mat('Plate enamel', (.78, .77, .70), .5), root, bevel=.002)
        for side in (-1, 1):
            x = side * spec['width'] * .30
            lit = lens if (spec['lights'] and sign > 0) else trim
            if spec['wear'] > .82 and side < 0 and sign > 0:
                lit = trim
            box(f'{name} lamp ' + spec['id'], (x, y + sign * .02, spec['sill'] + .34),
                (.30, .05, .14), lit, root, bevel=.014)
            box(f'{name} lamp surround ' + spec['id'],
                (x, y + sign * .002, spec['sill'] + .34),
                (.335, .03, .175), trim, root, bevel=.01)
            if sign > 0:
                box(f'fog lamp ' + spec['id'], (side * spec['width'] * .34,
                                               y + .01, spec['sill'] + .11),
                    (.13, .03, .07), lens, root, bevel=.01)
        if sign > 0:
            box(f'{name} grille ' + spec['id'], (0, y + sign * .015, spec['sill'] + .30),
                (spec['width'] * .40, .03, .15), trim, root, bevel=.008)
            for slat in range(5):
                offset = (slat - 2) * spec['width'] * .072
                box(f'grille slat {slat} ' + spec['id'],
                    (offset, y + sign * .03, spec['sill'] + .30),
                    (.018, .02, .13), ctx['grille'], root, bevel=.004)

    for side in (-1, 1):
        for y in (layout['door_seam'], -length * .02):
            box(f'door seam {spec["id"]} {side} {y:+.2f}',
                (side * layout['shoulder'], y, spec['sill'] + .38),
                (.010, .022, .70), trim, root, bevel=0)
        box(f'door handle {spec["id"]} {side}',
            (side * (layout['shoulder'] - .004), layout['handle'], spec['sill'] + .60),
            (.026, .14, .034), trim, root, bevel=.006)
        box(f'side rub strip {spec["id"]} {side}',
            (side * (layout['shoulder'] + .004), -length * .02, layout['rub_strip']),
            (.016, length * .80, .045), trim, root, bevel=.006)
        stalk = vector((side * (half + .035), front - .05, belt_front + .12))
        box(f'mirror arm {spec["id"]} {side}', stalk, (.10, .03, .028), trim, root, bevel=.004)
        box(f'mirror housing {spec["id"]} {side}',
            stalk + vector((side * .10, 0, .015)), (.05, .125, .095), paint, root, bevel=.014)
        for k, offset in enumerate((-.30, .28)):
            base = vector((offset * glass_half, front - .02, belt_front + .05))
            tip = base + vector((-.16 * glass_half, -.16 * scale_y, .20 * scale_z))
            line(f'wiper {k} {spec["id"]} {side}', base, tip, .008, trim, root)

    box('Rocker corrosion ' + spec['id'], (0, 0, spec['sill'] + .08),
        (spec['width'] * 1.005, length * .78, .12), rust, root, bevel=.02)
    box('Road film band ' + spec['id'], (0, 0, spec['sill'] + .02),
        (spec['width'] * 1.01, length * .82, .07), dirt, root, bevel=.014)
    box('Underbody ' + spec['id'], (0, 0, spec['sill'] + .06),
        (spec['width'] * .84, length * .72, .10), chassis, root, bevel=.01)

    for wheel in wheel_geometry(spec):
        x, y, radius, side = wheel['x'], wheel['y'], wheel['radius'], wheel['side']
        cylinder(f'tyre {spec["id"]} {side} {y:+.2f}', (x, y, radius), radius,
                 wheel['width'], tyre, root, rot=(0, pi / 2, 0), verts=32)
        cylinder(f'rim {spec["id"]} {side} {y:+.2f}', (x + side * .012, y, radius),
                 radius * .60, wheel['width'] + .012, rim, root, rot=(0, pi / 2, 0), verts=26)
        cylinder(f'brake disc {spec["id"]} {side} {y:+.2f}', (x + side * .006, y, radius),
                 radius * .48, wheel['width'] * .9, chassis, root, rot=(0, pi / 2, 0), verts=20)
        hub = vector((x + side * .02, y, radius))
        for spoke in range(5):
            angle = spoke * TAU / 5 + spec['wear']
            tip = hub + vector((0, math.cos(angle) * radius * .52, math.sin(angle) * radius * .52))
            line(f'rim spoke {spec["id"]} {spoke} {y:+.2f}', hub, tip, .012, rim, root)
        if spec['wear'] < .55:
            cylinder(f'hub cap {spec["id"]} {side} {y:+.2f}', (x + side * .022, y, radius),
                     radius * .22, wheel['width'] + .03, rim, root, rot=(0, pi / 2, 0), verts=18)
        box(f'wheel well {spec["id"]} {side} {y:+.2f}',
            (side * (half - .16), y, radius * 1.02),
            (spec['width'] * .28, radius * 1.55, radius * 1.0), chassis, root, bevel=.02)
        box(f'mud flap {spec["id"]} {side} {y:+.2f}',
            (side * (half - .04), y - radius * .95, radius * .62),
            (.16, .02, .22), trim, root, bevel=.008)
        arch = [vector((side * (half * taper(y, length / 2) + .012),
                        y + math.cos(a) * radius * 1.16,
                        radius + math.sin(a) * radius * 1.16))
                for a in (0.15 * pi + i * (0.7 * pi / 7) for i in range(8))]
        tube(f'wheel arch {spec["id"]} {side} {y:+.2f}', arch, .016, paint, root)

    if style in ('estate', 'suv', 'van', 'minibus'):
        for side in (-1, 1):
            box(f'roof rail {spec["id"]} {side}',
                (side * glass_half * .82, (front + rear) / 2, roof * .995),
                (.05, abs(front - rear) * .92, .05), trim, root, bevel=.012)
    if style in ('truck', 'pickup'):
        box('Cargo box ' + spec['id'], (0, -length * .18, spec['height'] * .62),
            (spec['width'] * .96, length * .52, spec['height'] * .58),
            surface('metal', 2, (1.2, 1.2, 1.2), (.80, .82, .80), 'Galvanised cargo body'),
            root, bevel=.03)
    if style == 'van':
        for side in (-1, 1):
            line(f'ladder rail {spec["id"]} {side}',
                 (side * glass_half * .7, rear + .2, roof + .12),
                 (side * glass_half * .7, front - .4, roof + .12), .022, trim, root)
    if style == 'pickup':
        line('Tow ball ' + spec['id'], (0, -length / 2 + .02, spec['sill'] + .10),
             (0, -length / 2 - .10, spec['sill'] + .06), .028, chassis, root)

    for sign in (-1, 1):
        cylinder(f'exhaust {spec["id"]}', (sign * .3, sign * (length / 2 - .03), .20),
                 .035, .10, chassis, root, rot=(pi / 2, 0, 0), verts=12)
    line('Antenna ' + spec['id'], (glass_half * .55, rear + .35, roof),
         (glass_half * .62, rear + .55, roof + .34), .006, trim, root)

    # Age is carried by real damage: scuffed paint over the doors and mud thrown
    # behind the driven wheels, never a single uniform tint.
    if spec['wear'] > .30:
        for k in range(3 + int(spec['wear'] * 4)):
            side = -1 if k % 2 else 1
            box(f'Paint scuff {k} {spec["id"]}',
                (side * (half * taper(0, length / 2) + .0016),
                 random_.uniform(-.30, .34) * length,
                 random_.uniform(.50, .92) * spec['height']),
                (.008, random_.uniform(.16, .40), random_.uniform(.010, .030)),
                scratch, root, bevel=0)
    for side in (-1, 1):
        for k in range(4):
            behind = rear - .10 - k * .19
            if behind < -length / 2 + .14:
                break
            sphere(f'Mud thrown behind the wheel {k} {spec["id"]}',
                   (side * (half + .004), behind, spec['wheel'] + .13 + k * .045),
                   (.055 - k * .010, .075 - k * .012, .040 - k * .007), mud, root)
    return root
