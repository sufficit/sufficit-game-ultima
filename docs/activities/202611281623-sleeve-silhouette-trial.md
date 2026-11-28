# Sleeve silhouette trial

## Investigation

The [lowered-arm corrective](202611281613-shirt-pose-corrective.md)
reduced the armpit fold in the Toigo shirt. The next comparison addressed
the sleeve silhouette with the
[Blender sculpting skill](https://github.com/EL4CTEO/blender-skills/blob/main/skills/blender-sculpting/SKILL.md),
which prioritizes the primary forms and checking several views before
adding detail.

## Changes

Two local prototypes identified each cuff's boundary loop on the Toigo
mesh. They shaped that loop and three neighboring courses against the
body in the lowered-arm pose. Radial rays measured the upper arm.
The prototypes targeted 13 to 14 mm of sleeve clearance and included
up to 27 mm and 55 mm of axial shortening, respectively, tapered to
the shoulder. The inverse skin transform baked the result into the
existing topology and weights.

## Validation and delivery

Chromium renders from front, rear and side were compared in idle,
walking and crouching. The shorter cuff was visible in profile. In
front the main shoulder shape still read as bulky, and in rear view
the underarm still showed exposed skin. The visual gate failed on
both variants. The second prototype passed the glTF structural check
with zero errors, four hierarchy warnings and one unused UV note.
The comparison was retained as an experiment and the public garment
remains the lowered-arm corrective.
