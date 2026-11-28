"""Shirt panels and paired seam vertices in the Innerscene bind pose, in metres."""

import math


# Each torso course is (height, centre depth, half-width, half-depth).
# The hem clears the waistband and the upper courses follow the chest.
TORSO = [
    (.919, .024, .196, .149), (.951, .026, .184, .141),
    (.989, .034, .171, .134), (1.025, .042, .160, .116),
    (1.064, .038, .155, .117), (1.104, .035, .155, .121),
    (1.145, .026, .159, .129), (1.185, .024, .173, .135),
    (1.222, .025, .181, .135), (1.258, .022, .188, .132),
    (1.292, .020, .195, .125), (1.325, .016, .196, .113),
    (1.357, .014, .194, .102), (1.384, .010, .181, .095),
    (1.406, .010, .152, .086), (1.426, .010, .112, .073),
    (1.447, .009, .078, .065),
]
SIDES = 32
ARMHOLE = (7, 14, 4)


def torso():
    angle = [i * math.tau / SIDES for i in range(SIDES)]
    vertices = [(width * math.cos(a), y, center + depth * math.sin(a))
                for y, center, width, depth in TORSO for a in angle]
    panels = [[], [], [], []]
    lo, hi, half = ARMHOLE
    for row in range(len(TORSO) - 1):
        for col in range(SIDES):
            distance = min(col % (SIDES // 2), SIDES // 2 - 1 - col % (SIDES // 2))
            if lo <= row < hi and distance < half:
                continue
            nxt = (col + 1) % SIDES
            panels[int(col >= SIDES // 2)].append((row * SIDES + col, (row + 1) * SIDES + col,
                                                    (row + 1) * SIDES + nxt, row * SIDES + nxt))
    return vertices, panels


def opening(col):
    lo, hi, half = ARMHOLE
    start, end = col - half, col + half
    path = [(lo, n) for n in range(end, start, -1)]
    path += [(r, start) for r in range(lo, hi)]
    path += [(hi, n) for n in range(start, end)]
    path += [(r, end) for r in range(hi, lo, -1)]
    return [row * SIDES + n % SIDES for row, n in path]


def sleeves(vertices, panels):
    for sign, col in ((1, 0), (-1, SIDES // 2)):
        previous = opening(col)
        # The sleeve axis follows the A-pose upper arm. The seam follows
        # the torso's actual armhole, so both panels share the same edge.
        across_x, across_y = -.75, -sign * .66
        angles = [math.atan2(vertices[i][2] - .017,
                             (vertices[i][0] - sign * .191) * across_x +
                             (vertices[i][1] - 1.296) * across_y) for i in previous]
        unwrapped = [angles[0]]
        for angle in angles[1:]:
            unwrapped.append(unwrapped[-1] + math.remainder(angle - unwrapped[-1], math.tau))
        orientation = math.copysign(1, unwrapped[-1] - unwrapped[0])
        # Redistribute the cut edge into even sleeve courses. Retain its
        # angular alignment with the shoulder instead of twisting the seam.
        angles = [.55 * a + .45 * (unwrapped[0] + orientation * i * math.tau / len(angles))
                  for i, a in enumerate(unwrapped)]
        for x, y, z, width, depth in [
            (.218, 1.298, .016, .074, .082),
            (.237, 1.276, .017, .066, .076),
            (.253, 1.260, .018, .061, .071),
            (.275, 1.237, .020, .057, .067),
            (.297, 1.217, .021, .055, .064),
        ]:
            ring = []
            for angle in angles:
                radial = width * math.cos(angle)
                ring.append(len(vertices))
                vertices.append((sign * x + radial * across_x, y + radial * across_y,
                                 z + depth * math.sin(angle)))
            for j, a in enumerate(previous):
                k = (j + 1) % len(previous)
                panels[2 + int(sign == -1)].append((a, previous[k], ring[k], ring[j]))
            previous = ring


def make_pattern():
    vertices, panels = torso()
    sleeves(vertices, panels)
    # Split the rest shape into front, back and two sleeve panels. A seam
    # is a loose Blender edge between copies of the same pattern point.
    points, faces, stitches, source = [], [], [], []
    first = {}
    for panel in panels:
        local = {}
        for face in panel:
            for index in face:
                if index in local:
                    continue
                new = local[index] = len(points)
                points.append(vertices[index])
                source.append(index)
                if index in first:
                    stitches.append((first[index], new))
                else:
                    first[index] = new
            faces.append(tuple(local[i] for i in face))
    return vertices, panels, points, faces, stitches, source
