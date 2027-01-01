"""Real geometry for the environmental density pass of the Academy approach.

Called from build_opening.drive() with the project's own Blender primitives, so
the authored road, terrain, car and gate stay untouched. Three layers are added:
a species-mixed tree line with understorey, deadwood and rocks; street furniture
with utility poles, sagging cables, drainage and clutter; and ten distinct parked
vehicles built from side silhouettes. Every material comes from the verified CC0
surface library in surfaces.json.
"""
import math

import district_density as DD
import vehicle_assets as VA
import vehicle_models as VM


def build(ctx):
    frame, ground = ctx['frame'], ctx['ground']
    street_z = ctx['street_z']
    random_ = ctx['random'].Random(ctx['seed'] ^ 0x2026)
    start, end, road_half = ctx['start'], ctx['end'], ctx['road_half']
    empty, box = ctx['empty'], ctx['box']
    cylinder, sphere = ctx['cylinder'], ctx['sphere']
    tube, line, mat = ctx['tube'], ctx['line'], ctx['mat']
    pi = math.pi

    quiet = ctx.get('quiet_drive', False)
    occupied = list(ctx['occupied'])
    density = dict(trees=[], understorey=[], grass=[], debris=[], rocks=[], vehicles=[],
                   props=[], poles=0, spans=0, drains=0, covers=0, surfaces=[],
                   litter=[], leaves=[], moss=[], vehicle_assets=[], vehicle_fallbacks=[])

    def blocked(x, y, margin=0.0):
        for ox, oy, radius in occupied:
            if math.hypot(x - ox, y - oy) < radius + margin:
                return True
        return False

    # ---- Distinct parked vehicles ----------------------------------------------
    def glass_material(name, tint, roughness, transmission, coat, clear_mix):
        material = mat(name, tint, roughness)
        nodes = material.node_tree
        bsdf = nodes.nodes.get('Principled BSDF')
        bsdf.inputs['Transmission Weight'].default_value = transmission
        bsdf.inputs['Coat Weight'].default_value = coat
        transparent = nodes.nodes.new('ShaderNodeBsdfTransparent')
        mix = nodes.nodes.new('ShaderNodeMixShader')
        mix.inputs[0].default_value = clear_mix
        nodes.links.new(bsdf.outputs[0], mix.inputs[1])
        nodes.links.new(transparent.outputs[0], mix.inputs[2])
        nodes.links.new(mix.outputs[0], nodes.nodes.get('Material Output').inputs['Surface'])
        return material

    # Three glazing families so the parked row never shares one window look.
    vehicle_materials = dict(
        glass_variants=[
            glass_material('Laminated car glazing', (.90, .94, .97), .06, 1.0, .30, .90),
            glass_material('Factory tinted glazing', (.60, .68, .66), .10, .92, .22, .84),
            glass_material('Sun hazed glazing', (.76, .77, .74), .28, .80, .10, .74),
        ],
        tyre=mat('Worn tyre rubber', (.020, .019, .018), .74, 0, 240),
        rim=mat('Pitted alloy wheel', (.34, .35, .36), .42, .78, 60),
        trim=mat('Faded black plastic trim', (.035, .034, .033), .62, 0, 180),
        lens=mat('Clouded headlamp lens', (.72, .70, .62), .28, 0, emit=.05),
        chassis=mat('Underbody and suspension', (.028, .027, .026), .78, .35, 90),
        scratch=mat('Scuffed bare metal', (.34, .33, .30), .34, .68, 210),
        grille=mat('Grille satin', (.30, .31, .32), .34, .8),
    )

    def kerb(index, random__):
        station = 16.0 + index * 27.0 + random__.uniform(-4, 4)
        lateral = -4.95 if index % 2 else 4.85
        return station, lateral

    def court(index, random__):
        return 132.0 + index * 8.5, 12.6 + random__.uniform(-.7, .7)

    vehicles = [] if quiet else DD.vehicle_plan(frame, ctx['seed'], kerb, court)
    vehicle_ctx = dict(ctx, **vehicle_materials)
    for spec in vehicles:
        # Hull and greenhouse silhouettes live with the plan so the checker can
        # assert every style has one; the builder only consumes them.
        spec['profile'] = DD.PROFILES[spec['style']]
        spec['cabin'] = DD.CABINS[spec['style']]
        spec['x'] += random_.uniform(-.5, .5)
        surface_z = street_z(spec['x'], spec['y'])
        if surface_z is not None:
            spec['z'] = surface_z
        # Authored, checksum-pinned meshes carry the fleet. The procedural loft
        # stays only as an offline fallback for a cache-less machine.
        try:
            VA.build(vehicle_ctx, spec)
            density['vehicle_assets'].append(spec['style'])
        except Exception as error:
            print(f'vehicle asset fallback for {spec["id"]}: {error}', flush=True)
            VM.build(vehicle_ctx, spec)
            density['vehicle_fallbacks'].append(spec['id'])
        occupied.append((spec['x'], spec['y'], spec['length'] * .55))
        density['vehicles'].append(spec['id'])

    # ---- Street furniture ------------------------------------------------------
    street = DD.street_plan(frame, start, end, road_half, ctx['seed'], ground,
                            lambda x, y: blocked(x, y, 1.2))
    pole_mesh = ctx['load_mesh']('modular_electricity_poles')
    transformer_mat = ctx['surface']('metal', 1, (1.4, 1.4, 1.4), (.62, .62, .60),
                                     'Weathered transformer tank')
    insulator = ctx['mat']('Porcelain insulator', (.62, .58, .50), .30, 0)
    for pole in street['poles']:
        obj = ctx['bpy'].data.objects.new('Utility pole', pole_mesh)
        ctx['S'].collection.objects.link(obj)
        obj['tlb_sku'] = pole['asset']
        obj.location = (pole['x'], pole['y'], pole['z'])
        obj.rotation_euler.z = math.radians(pole['yaw'])
        obj.scale = (pole['scale'],) * 3
        top = pole['z'] + 8.6 * pole['scale']
        if pole['transformer']:
            cylinder('Distribution transformer', (pole['x'] + .55, pole['y'], top - 2.2),
                     .34, 1.15, transformer_mat)
            for dx in (-.16, .16):
                cylinder('Transformer bushing', (pole['x'] + .55 + dx, pole['y'], top - 1.5),
                         .07, .34, insulator)
            box('Transformer mount bracket', (pole['x'] + .3, pole['y'], top - 1.75),
                (.9, .12, .1), transformer_mat)
        for arm in range(2):
            z = top - .3 - arm * .55
            box('Crossarm', (pole['x'], pole['y'], z), (1.9, .09, .09), transformer_mat)
            for dx in (-.75, 0, .75):
                cylinder('Pin insulator', (pole['x'] + dx, pole['y'], z + .12), .05, .16, insulator)
        pole['top'] = (pole['x'], pole['y'], top - .18)
    density['poles'] = len(street['poles'])
    cable_mat = ctx['mat']('Sagged service cable', (.030, .029, .027), .62, .1)
    for span in street['spans']:
        a, b = span['a']['top'], span['b']['top']
        for lane in range(span['cables']):
            offset = (lane - (span['cables'] - 1) / 2) * .62
            points = []
            for step in range(13):
                t = step / 12
                x = a[0] + (b[0] - a[0]) * t
                y = a[1] + (b[1] - a[1]) * t + offset
                z = a[2] + (b[2] - a[2]) * t - span['sag'] * 4 * t * (1 - t)
                points.append(ctx['Vector']((x, y, z)))
            tube('Overhead cable', points, .017, cable_mat)
    density['spans'] = len(street['spans'])
    cover_mesh = ctx['load_mesh']('water_manhole_cover')
    for group, label, sink in (('drains', 'Kerb gully cover', .035), ('covers', 'Access cover', 0.0)):
        for item in street[group]:
            obj = ctx['bpy'].data.objects.new(label, cover_mesh)
            ctx['S'].collection.objects.link(obj)
            obj['tlb_sku'] = item['asset']
            obj.location = (item['x'], item['y'], item['z'] - sink)
            obj.rotation_euler.z = math.radians(item['yaw'])
            obj.scale = (item['scale'], item['scale'], item['scale'])
        density[group] = len(street[group])
    gutter = ctx['surface']('concrete', 1, (.4, .4, .4), (.72, .70, .66), 'Kerbside drainage channel')
    for s in DD.bands(start, end, 17.0, ctx['seed'] + 77):
        for side in (-1, 1):
            x, y, z = DD.frame_point(frame, s, (road_half - .30) * side)
            box('Kerbside gully', (x, y, z + .02), (.34, 1.05, .10), gutter, bevel=.012,
                rot=(0, 0, math.atan2(ctx['tangent'](s).x, -ctx['tangent'](s).y)))
    for prop in ([] if quiet else street['props']):
        obj = ctx['bpy'].data.objects.new('Roadside ' + prop['asset'], ctx['load_mesh'](prop['asset']))
        ctx['S'].collection.objects.link(obj)
        obj['tlb_sku'] = prop['asset']
        obj.location = (prop['x'], prop['y'], prop['z'] - .02)
        obj.rotation_euler = (random_.uniform(-.05, .05), random_.uniform(-.05, .05),
                              math.radians(prop['yaw']))
        obj.scale = (prop['scale'],) * 3
        density['props'].append(prop['asset'])

    # ---- Vegetation ------------------------------------------------------------
    species = {}

    def leaf_variant(material, tint):
        key = (material.name, round(tint, 2))
        if key in leaf_cache:
            return leaf_cache[key]
        copy = material.copy()
        copy.name = material.name + ' tint %+03d' % round(tint * 100)
        tree_nodes = copy.node_tree if copy.use_nodes else None
        if tree_nodes:
            bsdf = next((n for n in tree_nodes.nodes if n.type == 'BSDF_PRINCIPLED'), None)
            if bsdf and bsdf.inputs['Base Color'].is_linked:
                link = bsdf.inputs['Base Color'].links[0]
                source = link.from_socket
                tree_nodes.links.remove(link)
                hue = tree_nodes.nodes.new('ShaderNodeHueSaturation')
                hue.inputs['Hue'].default_value = .5 + tint * .035
                hue.inputs['Saturation'].default_value = 1 + tint * .20
                hue.inputs['Value'].default_value = 1 + tint * .12
                tree_nodes.links.new(source, hue.inputs['Color'])
                tree_nodes.links.new(hue.outputs[0], bsdf.inputs['Base Color'])
        leaf_cache[key] = copy
        return copy

    leaf_cache = {}

    def specimen(asset, name):
        if asset in species:
            return species[asset]
        mesh = ctx['load_mesh'](asset)
        coordinates = [v.co for v in mesh.vertices]
        native = max(.001, max(c.z for c in coordinates) - min(c.z for c in coordinates))
        variants = []
        for tint in (-1.0, 0.0, 1.0):
            variant = mesh
            if tint:
                variant = mesh.copy()
                for index, material in enumerate(list(mesh.materials)):
                    variant.materials[index] = leaf_variant(material, tint) if material else None
            variants.append(variant)
        species[asset] = dict(asset=asset, name=name, variants=variants, native=native)
        return species[asset]

    def plant(plan_item, kind, label):
        spec = specimen(plan_item['asset'], label)
        yaw = math.radians(plan_item['yaw'])
        variant = spec['variants'][int(abs(plan_item['yaw']) * 7.31) % len(spec['variants'])]
        obj = ctx['bpy'].data.objects.new(f'TLB {label} {plan_item["asset"]}', variant)
        ctx['S'].collection.objects.link(obj)
        obj['tlb_sku'] = plan_item['asset']
        obj['tlb_lod'] = plan_item.get('lod', 'near')
        lean = math.radians(plan_item.get('lean', 0.))
        direction = random_.uniform(0, 2 * pi)
        obj.rotation_euler = (lean * math.cos(direction), lean * math.sin(direction), yaw)
        obj.location = (plan_item['x'], plan_item['y'], plan_item['z'] - .05)
        obj.scale = (plan_item['height'] / spec['native'],) * 3
        return obj

    vegetation = DD.vegetation_plan(frame, start, end, road_half, ctx['seed'], ground,
                                    lambda x, y: blocked(x, y, 2.2))
    # Keep every species at least once, with deterministic thinning of the
    # rest. Prefer the near trees, and avoid costly invisible far canopy meshes.
    def thin(items, stride):
        seen = set()
        for index, item in enumerate(items):
            asset = item['asset']
            if asset not in seen or index % stride == 0:
                seen.add(asset)
                yield item

    for item in (thin(vegetation['trees'], 2) if quiet else vegetation['trees']):
        # Keep the Academy approach clear of the gate piers and parking court.
        if -item['y'] > 258 and abs(item['lateral']) < 15:
            continue
        plant(item, 'tree', 'tree')
        occupied.append((item['x'], item['y'], 1.6))
        density['trees'].append(item['asset'])
    for item in (thin(vegetation['understorey'], 3) if quiet else vegetation['understorey']):
        plant(item, 'understorey', 'understorey')
        density['understorey'].append(item['asset'])
    for item in (vegetation['grass'][::2] if quiet else vegetation['grass']):
        plant(item, 'grass', 'grass')
        density['grass'].append(item['asset'])
    for item in ([] if quiet else vegetation['debris']):
        obj = ctx['bpy'].data.objects.new('Fallen timber ' + item['asset'],
                                          ctx['load_mesh'](item['asset']))
        ctx['S'].collection.objects.link(obj)
        obj['tlb_sku'] = item['asset']
        obj.location = (item['x'], item['y'], item['z'])
        obj.rotation_euler = (random_.uniform(-.08, .08), random_.uniform(-.08, .08),
                              math.radians(item['yaw']))
        obj.scale = (item['scale'],) * 3
        density['debris'].append(item['asset'])
    for item in (thin(vegetation['rocks'], 3) if quiet else vegetation['rocks']):
        obj = ctx['bpy'].data.objects.new('Scattered boulder ' + item['asset'],
                                          ctx['load_mesh'](item['asset']))
        ctx['S'].collection.objects.link(obj)
        obj['tlb_sku'] = item['asset']
        obj.location = (item['x'], item['y'], item['z'] - .06)
        obj.rotation_euler = (random_.uniform(-.12, .12), random_.uniform(-.12, .12),
                              math.radians(item['yaw']))
        obj.scale = (item['scale'],) * 3
        density['rocks'].append(item['asset'])

    # Litter carpets follow the terrain instead of floating over it; the draped
    # grid lives in district_density so the checker can validate the geometry.
    def ground_cover(name, patch, material):
        verts, faces, uvs = DD.litter_mesh(patch, ground)
        mesh = ctx['bpy'].data.meshes.new(name)
        mesh.from_pydata(verts, [], faces)
        mesh.update()
        layer = mesh.uv_layers.new(name='UVMap')
        for loop in mesh.loops:
            layer.data[loop.index].uv = uvs[loop.vertex_index]
        mesh.materials.append(material)
        obj = ctx['bpy'].data.objects.new(name, mesh)
        ctx['S'].collection.objects.link(obj)
        return obj

    for index, patch in enumerate(vegetation['litter'][::5] if quiet else vegetation['litter']):
        ground_cover('Leaf litter carpet %d' % index, patch,
                     ctx['surface']('litter', index, (2.2, 2.2, 1),
                                    (1. + patch['tint'],) * 3, 'Fallen leaf litter'))
        density['litter'].append(index)
    for item in ([] if quiet else vegetation['leaves']):
        obj = ctx['bpy'].data.objects.new('Fallen leaf ' + item['asset'],
                                          ctx['load_mesh'](item['asset']))
        ctx['S'].collection.objects.link(obj)
        obj['tlb_sku'] = item['asset']
        obj.location = (item['x'], item['y'], item['z'] + .004)
        obj.rotation_euler = (math.radians(item['tilt']), math.radians(item['roll']),
                              math.radians(item['yaw']))
        obj.scale = (item['scale'],) * 3
        density['leaves'].append(item['asset'])

    # Moss on the damp ground under the canopies, using the pinned moss scans.
    for index, patch in enumerate(vegetation['moss'][::4] if quiet else vegetation['moss']):
        ground_cover('Moss patch %d' % index, patch,
                     ctx['surface']('moss', index, (3.4, 3.4, 1),
                                    (1. + patch['tint'],) * 3, 'Moss on damp ground'))
        density['moss'].append(index)

    density['treeSpecies'] = sorted(set(density['trees']))
    density['treeLods'] = sorted({item['lod'] for item in vegetation['trees']})
    density['vehicleStyles'] = sorted({spec['style'] for spec in vehicles})
    density['quiet_drive'] = quiet
    density['counts'] = dict(trees=len(density['trees']), understorey=len(density['understorey']),
                             grass=len(density['grass']),
                             debris=len(density['debris']), rocks=len(density['rocks']),
                             litter=len(density['litter']), leaves=len(density['leaves']),
                             moss=len(density['moss']),
                             vehicles=len(vehicles), props=len(density['props']),
                             poles=density['poles'], spans=density['spans'],
                             drains=density['drains'], covers=density['covers'])
    return density
