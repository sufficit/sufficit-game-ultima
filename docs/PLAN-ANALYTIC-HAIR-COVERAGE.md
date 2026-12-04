# Analytic coily strand coverage

Test screen-space fibre coverage against the saved coily groom. Preserve
root positions, motion, material tint and the physical-width shadow caster.

1. Done. Trace the vertex, fragment and shadow paths of the pinned renderer.
2. Done. Prototype analytic coverage with decorrelated masks on the office cast.
3. Blocked. The prototype produced the two stills. The matched frame sequence and GPU timing are pending.

Next action: isolate sample mask cost in a minimal scene before repeating the full-density office sweep.

## Investigation

The [first coverage experiment](activities/202612040338-coily-strand-coverage.md)
found that uniform half coverage reduced temporal luminance variation but
exposed the background through the groom. A tip-only variant produced
more speckle. This experiment keeps the saved coily groom and takes
coverage from the projected width of each strand.

## Prototype

The temporary Ultima worker carries signed physical half-width and a
stable strand ID on the coily mesh. The staged Sufficit.Graphics 1.0.123
WebGPU executor pads the projected ribbon by 0.75 pixels on each side.
The fragment shader measures the overlap between the original width and a
pixel interval. It quantizes the overlap to four MSAA samples using a
per-strand rounding threshold and rotates the resulting sample mask by a
hash of the strand ID. Shadow geometry keeps its physical width.

The prototype assumes a 1280 × 800 viewport, transports its test data in
the first texture-coordinate stream and selects the pipeline through
existing shading feature bits. A production implementation would require
explicit strand data, a named renderer feature and the actual viewport.

## Current evidence

The AOT worker built successfully and Chromium compiled the modified
WGSL without diagnostics. At the front and oblique viewpoints, the
candidate retained visible crown volume. Grain remained on the surface
and along the silhouette. These stills are insufficient to assess
temporal stability.

The candidate did not finish the full-density office capture in the
100-second run. It produced both stills, then reached the sweep without
saving its first frame. That run omitted the GPU timing loop to isolate
the capture from statistics collection. The unmodified renderer ran
through the same harness and supplied the control sequence. The
protocol records six stationary frames and twenty positions in the
lateral camera sweep, all with 100,000 strands.

The timeout measures elapsed browser test time. It does not yield a GPU
frame time or establish the cause of the delay. In particular, padding
ribbons before shading can increase fragment work, and this run did not
separate that work from browser scheduling and readback. No candidate
flicker or frame-cost figure is available. Keep the saved groom in the
application and the analytic shader in local test artifacts.
