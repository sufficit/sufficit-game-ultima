"""An original folded hood for the Innerscene long-sleeve outfit, in metres."""

import math


def make_hood():
    # Build a pocket from the lower outside through the rounded opening
    # and back down its lining. The rim above the back of the neck stays open.
    sides = 32
    courses = (
        (.026, .019, 1.275, -.117, .004),
        (.073, .040, 1.292, -.111, .014),
        (.099, .060, 1.330, -.104, .024),
        (.103, .070, 1.379, -.100, .065),
        (.096, .064, 1.384, -.101, .065),
        (.084, .055, 1.362, -.103, .048),
        (.061, .036, 1.326, -.109, .024),
        (.023, .016, 1.311, -.111, .007),
    )
    points, faces = [], []
    for width, depth, height, back, rise in courses:
        for side in range(sides):
            angle = math.tau * side / sides
            x, front = math.cos(angle), math.sin(angle)
            points.append((width * x, height + rise * front, back + depth * front))
    for row in range(len(courses) - 1):
        for side in range(sides):
            a = row * sides + side
            b = row * sides + (side + 1) % sides
            faces.extend(((a, b, a + sides), (b, b + sides, a + sides)))
    for ring, flip in ((0, True), ((len(courses) - 1) * sides, False)):
        center = len(points)
        _, _, height, back, _ = courses[ring // sides]
        points.append((0, height, back))
        for side in range(sides):
            tri = (center, ring + side, ring + (side + 1) % sides)
            faces.append(tri[::-1] if flip else tri)
    return dict(positions=points, faces=faces)
