"""Connected garment surfaces in Innerscene's metre-scale A-pose coordinates."""

import numpy as np


class Surface:
    sides = 32

    def __init__(self, name):
        self.name = name
        self.positions = []
        self.morph = []
        self.settle = []
        self.faces = []

    def ring(self, points):
        start = len(self.positions)
        self.positions.extend(points)
        for x, y, z in points:
            free = (max(0, min(1, (1.11 - y) / .20)) if self.name == "outfit-shirt"
                    else max(0, min(1, (.48 - y) / .34)))
            movement = free * (.022 if self.name == "outfit-shirt" else .013)
            self.morph.append((movement * .40 * np.sin(x * 21 + y * 31),
                               movement * .20, -movement * (.70 + .22 * np.cos(x * 28))))
            back = max(0, min(1, (-z - .015) / .09))
            hips = 1 if self.name == "outfit-shirt" else max(0, min(1, (y - .60) / .23))
            # Give the back its own compression when it bears the body against the floor.
            self.settle.append((0, 0, .026 * back * hips))
        return start

    def bridge(self, a, b, reverse=False):
        for j in range(self.sides):
            k = (j + 1) % self.sides
            for tri in ((a + j, b + j, b + k), (a + j, b + k, a + k)):
                self.faces.append(tri[::-1] if reverse else tri)

    def cap(self, ring, reverse):
        center = len(self.positions)
        self.positions.append(tuple(np.mean(self.positions[ring:ring + self.sides], axis=0)))
        self.morph.append((0, 0, 0))
        self.settle.append((0, 0, 0))
        for j in range(self.sides):
            triangle = (center, ring + j, ring + (j + 1) % self.sides)
            self.faces.append(triangle[::-1] if reverse else triangle)

    def regular(self, profiles, flip=False, axis=(0, 1, 0), cap_bottom=False, initial=None):
        # Each row contains center X, Y, Z followed by the two cross-section radii.
        axis = np.array(axis) / np.linalg.norm(axis)
        across = np.cross(axis, (0, 0, 1))
        angles = np.arange(self.sides) * 2 * np.pi / self.sides
        previous = initial
        for x, y, z, width, depth in profiles:
            # Small continuous radial folds break up the otherwise smooth tube.
            wrinkle = .0025 * np.sin(angles * 5 + y * 21) + .0015 * np.cos(angles * 9 - y * 12)
            oval = (np.cos(angles) * (width + wrinkle))[:, None] * across
            oval[:, 2] = np.sin(angles) * (depth + wrinkle)
            ring = self.ring(oval + (x, y, z))
            if previous is not None:
                self.bridge(previous, ring, reverse=flip)
            elif cap_bottom:
                self.cap(ring, flip)
            previous = ring
        return previous

    def normals(self):
        points = np.asarray(self.positions)
        faces = np.asarray(self.faces)
        weighted = np.cross(points[faces[:, 1]] - points[faces[:, 0]], points[faces[:, 2]] - points[faces[:, 0]])
        result = np.zeros_like(points)
        for i in range(3):
            np.add.at(result, faces[:, i], weighted)
        # Weld normals across the pant's shared crotch seam. The paired tubes
        # have distinct skinning ranges below that common ring.
        groups = {}
        for i, p in enumerate(points):
            key = tuple(np.round(p, 6))
            groups.setdefault(key, []).append(i)
        for group in groups.values():
            if len(group) > 1:
                result[group] = np.sum(result[group], axis=0)
        return result / np.maximum(1e-9, np.linalg.norm(result, axis=1, keepdims=True))


def make_shirt():
    s = Surface("outfit-shirt")
    s.regular([
        (0, .907, .019, .190, .155), (0, .939, .019, .186, .151),
        (0, .995, .028, .176, .144), (0, 1.060, .041, .166, .127),
        (0, 1.130, .034, .163, .132), (0, 1.197, .029, .184, .145),
        (0, 1.258, .026, .203, .147), (0, 1.317, .020, .213, .133),
        (0, 1.365, .014, .209, .111), (0, 1.397, .011, .171, .092),
        (0, 1.423, .010, .119, .073), (0, 1.448, .011, .079, .066),
    ])
    for sign in (-1, 1):
        # The shoulder bell nests under the body panel and the cuff is cut
        # perpendicular to the upper arm instead of across world-height faces.
        s.regular([
            (sign * .085, 1.381, .015, .074, .078),
            (sign * .143, 1.365, .016, .089, .091),
            (sign * .189, 1.332, .017, .089, .098),
            (sign * .242, 1.284, .019, .088, .091),
            (sign * .286, 1.232, .018, .078, .081),
            (sign * .325, 1.187, .022, .071, .077),
            (sign * .360, 1.146, .039, .069, .080),
        ], axis=(-sign * .66, .75, 0), flip=True, cap_bottom=True)
    return s


def make_trousers():
    s = Surface("outfit-trousers")
    count = s.sides
    angle = np.arange(count) * 2 * np.pi / count
    waist_width, waist_depth, waist_z = .217, .134, .015
    for sign in (-1, 1):
        # Each leg joins a half-oval at the hips. Their inner edges meet on
        # the same centerline, with a shared row and no visible crotch gap.
        previous = s.regular([
            (sign * .187, .142, .011, .058, .070), (sign * .187, .185, .012, .063, .073),
            (sign * .177, .265, .006, .075, .078), (sign * .165, .342, .004, .088, .083),
            (sign * .153, .422, .009, .088, .093), (sign * .142, .493, .024, .083, .095),
            (sign * .132, .562, .031, .095, .098), (sign * .120, .625, .033, .098, .100),
            (sign * .108, .688, .032, .106, .110), (sign * .102, .744, .025, .107, .115),
        ])
        external = sign * np.cos(angle) >= -1e-9
        branch = s.ring([(waist_width * c if outside else 0, .793 if outside else .768, waist_z + waist_depth * u)
                         for c, u, outside in zip(np.cos(angle), np.sin(angle), external)])
        s.bridge(previous, branch)
    outer = s.ring([(waist_width * c, .793, waist_z + waist_depth * u)
                    for c, u in zip(np.cos(angle), np.sin(angle))])
    s.regular([
        (0, .825, .020, .214, .135), (0, .864, .018, .195, .139),
        (0, .907, .020, .183, .136), (0, .952, .028, .168, .125),
        (0, .996, .031, .157, .116),
    ], initial=outer)
    return s


def make_boots():
    s = Surface("outfit-boots")
    for sign in (-1, 1):
        s.regular([
            (sign * .194, .001, .082, .059, .136),
            (sign * .194, .017, .082, .061, .139),
            (sign * .194, .034, .080, .062, .138),
            (sign * .193, .052, .059, .058, .126),
            (sign * .193, .078, .026, .051, .091),
            (sign * .192, .104, .014, .048, .068),
            (sign * .190, .139, .013, .050, .066),
            (sign * .188, .167, .011, .050, .066),
        ], cap_bottom=True)
    return s


def transfer_weights(surface, body, joint_names):
    points, joints, weights = (np.asarray(a) for a in body)
    result_ids, result_weights = [], []
    arm = arm_candidates(joints, weights, joint_names)
    for point in surface.positions:
        x, y, _ = point
        distance = np.sum((points - point) ** 2, axis=1)
        if surface.name == "outfit-shirt":
            is_arm = y > 1.02 and abs(x) > .22
            # Near the shoulder use neighboring surfaces. Farther out,
            # avoid binding a sleeve to the ribcage or the hip.
            if is_arm:
                distance = np.where(arm, distance, distance + .035)
            else:
                distance = np.where(arm, distance + .025, distance)
        closest = np.argpartition(distance, 7)[:8]
        falloff = 1 / np.maximum(distance[closest], .000025)**2
        merged = np.bincount(joints[closest].ravel(), (weights[closest] * falloff[:, None]).ravel(), minlength=len(joint_names))
        ids = np.argsort(-merged)[:4]
        amount = merged[ids]
        result_ids.append(tuple(np.where(amount > 0, ids, 0)))
        result_weights.append(tuple(amount / np.sum(amount)))
    return result_ids, result_weights


def arm_candidates(joints, weights, joint_names):
    is_arm = np.array([name.startswith(('upperarm', 'lowerarm', 'hand')) for name in joint_names])
    return np.sum(weights * is_arm[joints], axis=1) > .5
