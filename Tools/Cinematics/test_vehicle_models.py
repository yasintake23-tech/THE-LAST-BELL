"""Offline checks for the lofted vehicle bodies.

Pure geometry only, so the topology, winding and proportions can be verified in
CI without Blender. Any regression here would surface as holes or inside-out
panels in the shipped opening.
"""
import math
import sys

import district_density as DD
import vehicle_models as VM

FAILURES = []


def check(condition, message):
    if not condition:
        FAILURES.append(message)


def frame_point(frame, s, lateral):
    return frame(s, lateral)


def street_frame(station):
    return (station, 0.0, 0.0), (1.0, 0.0, 0.0)


def edge_use(faces):
    counts = {}
    for face in faces:
        for index in range(len(face)):
            a, b = face[index], face[(index + 1) % len(face)]
            key = (a, b) if a < b else (b, a)
            counts[key] = counts.get(key, 0) + 1
    return counts


def signed_volume(verts, faces):
    total = 0.0
    for face in faces:
        a = verts[face[0]]
        for i in range(1, len(face) - 1):
            b, c = verts[face[i]], verts[face[i + 1]]
            total += (a[0] * (b[1] * c[2] - b[2] * c[1])
                      - a[1] * (b[0] * c[2] - b[2] * c[0])
                      + a[2] * (b[0] * c[1] - b[1] * c[0])) / 6.0
    return total


def face_area(verts, face):
    a = verts[face[0]]
    area = 0.0
    for i in range(1, len(face) - 1):
        b, c = verts[face[i]], verts[face[i + 1]]
        u = (b[0] - a[0], b[1] - a[1], b[2] - a[2])
        v = (c[0] - a[0], c[1] - a[1], c[2] - a[2])
        cx = u[1] * v[2] - u[2] * v[1]
        cy = u[2] * v[0] - u[0] * v[2]
        cz = u[0] * v[1] - u[1] * v[0]
        area += math.sqrt(cx * cx + cy * cy + cz * cz) / 2.0
    return area


def main():
    def kerb(index, random_):
        return 16.0 + index * 27.0, -4.9 if index % 2 else 4.8

    def court(index, random_):
        return 132.0 + index * 8.5, 12.6

    specs = DD.vehicle_plan(street_frame, 103, kerb, court)
    check(len(specs) >= 10, 'fewer than ten vehicles planned')
    check(len({s['style'] for s in specs}) >= 10, 'fewer than ten distinct body styles')
    check(len({tuple(s['colour']) for s in specs}) == len(specs), 'duplicate vehicle colours')

    for spec in specs:
        curve = VM.top_curve(spec['profile'])
        verts, faces = VM.body_geometry(spec, curve)
        label = spec['id']

        counts = edge_use(faces)
        open_edges = [k for k, v in counts.items() if v != 2]
        check(not open_edges, f'{label}: body shell not closed ({len(open_edges)} bad edges)')

        tiny = [f for f in faces if face_area(verts, f) < 1e-6]
        check(not tiny, f'{label}: {len(tiny)} degenerate body faces')

        volume = signed_volume(verts, faces)
        check(volume > 0.25, f'{label}: implausible or inverted body volume {volume:.3f} m3')

        ys = [v[1] for v in verts]
        xs = [v[0] for v in verts]
        zs = [v[2] for v in verts]
        check(abs((max(ys) - min(ys)) - spec['length']) < spec['length'] * .01,
              f'{label}: body length {max(ys) - min(ys):.3f} != {spec["length"]:.3f}')
        check(max(xs) - min(xs) <= spec['width'] + 1e-6,
              f'{label}: body wider than {spec["width"]:.2f} m')
        check(min(zs) >= spec['sill'] - 1e-6, f'{label}: body dips below the sill')
        check(max(zs) <= VM.sample(curve, 0.0) + .05, f'{label}: belt line overshoots')

        # The arch cut must clear the tyre at both axles.
        for sign in (-1, 1):
            wheel_y = sign * spec['wheelbase'] / 2
            sill_at_wheel = min(v[2] for v in verts if abs(v[1] - wheel_y) < spec['length'] / 44)
            check(sill_at_wheel > spec['wheel'] * 1.02,
                  f'{label}: arch at y={wheel_y:.2f} leaves the tyre buried ({sill_at_wheel:.3f})')
            check(wheel_y + spec['wheel'] < spec['length'] / 2 + .02,
                  f'{label}: wheel sits outside the body')

        cabin_verts, cabin_faces = VM.cabin_geometry(spec, curve)
        counts = edge_use(cabin_faces)
        check(all(v == 2 for v in counts.values()), f'{label}: greenhouse not closed')
        check(abs(max(v[2] for v in cabin_verts) - spec['height']) < spec['height'] * .06,
              f'{label}: greenhouse roof {max(v[2] for v in cabin_verts):.2f} != {spec["height"]:.2f}')

        wheels = VM.wheel_geometry(spec)
        check(len(wheels) == 4, f'{label}: expected four wheels')
        for wheel in wheels:
            check(abs(wheel['x']) + wheel['width'] / 2 <= spec['width'] / 2 + .02,
                  f'{label}: wheel protrudes past the flank')

    if FAILURES:
        for failure in FAILURES:
            print('FAIL', failure)
        print(f'{len(FAILURES)} vehicle geometry failures')
        return 1
    print(f'OK {len(specs)} vehicles, {len({s["style"] for s in specs})} styles, closed lofted bodies')
    return 0


if __name__ == '__main__':
    sys.exit(main())
