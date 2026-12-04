# Analytic coily strand coverage

## Investigation

The [first coverage experiment](202612040338-coily-strand-coverage.md)
found that uniform half coverage reduced temporal luminance variation but
exposed the background through the groom. A tip-only variant produced
more speckle. This experiment keeps the saved coily groom and takes
coverage from the projected width of each strand.

## Changes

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

## Validation and delivery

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

### Isolated GPU pass

A synthetic 1280 × 800 scene draws 12 ribbon segments per strand into a
four-sample color and depth attachment. Each GPU duration is the median of
eight WebGPU timestamp pairs after one warm-up. Measurement order is
rotated per round. The Chromium adapter reported AMD RDNA 2 hardware and
the non-fallback path.

| Fragment and ribbon variant | 25,000 strands | 100,000 strands |
| --- | ---: | ---: |
| Physical width, opaque | 1.48 ms | 5.03 ms |
| Expanded by 0.75 pixels per side, opaque | 1.59 ms | 5.26 ms |
| Expanded, fixed rotated 3-of-4 sample mask | 2.86 ms | 10.20 ms |
| Expanded, analytic sample mask | 3.33 ms | 12.50 ms |
| Analytic, reject empty masks before lighting | 2.71 ms | 10.22 ms |

Ribbon expansion alone added 0.23 ms at 100,000 strands. A fixed partial
mask added 4.94 ms on top of the expanded opaque case. This contrast
includes the effect of partial samples on depth occupancy. It does not
isolate the output instruction alone. The full analytic mask added
another 2.30 ms. Rejecting empty masks recovered 2.28 ms. The synthetic
shader uses a simplified lighting loop and procedural ribbon paths, so
these timings describe one isolated pass, not the office frame.

For the full shader, the empty-mask check follows derivative-dependent
material sampling and precedes the lighting work. Placing it at fragment
entry caused Chromium to reject implicit texture derivatives in
nonuniform control flow. The revised shader compiled without diagnostics.

### Matched office sequence

The revised prototype completed the synthetic office-cast browser
scenario and captured all 26 planned frames at full density. Camera
poses, light, fixture and tint matched the saved groom. A separate
diagnostic set the nonempty analytic fragments to magenta and confirmed
that the coily fibres reached the analytic branch on this build. The
diagnostic ran in a separate capture after the comparison.

| Crown measurement | Saved groom | Analytic, reject empty masks |
| --- | ---: | ---: |
| Stationary luminance change | 13.86% | 13.88% |
| Moving luminance change | 14.74% | 14.53% |
| Stationary mean luminance on the 8-bit scale | 57.59 | 56.00 |

The variation metric is mean absolute frame-to-frame luminance difference
divided by mean luminance in a 52 × 24 crown patch. The moving comparison
aligns each frame to the face, with a roughly 368-pixel lateral shift
across the sequence. Two saved-groom runs differed by 0.63 percentage
points in the stationary measurement and 0.13 in motion. The
0.21 percentage-point moving difference with the prototype is small
relative to that variability and comes from a single candidate run.

The two angles retain similar crown density but still show speckle. The
matched sequence provides no material visual improvement to justify the
higher cost measured in the isolated pass. Full office GPU duration was
not measured in the matched sequence. Keep the saved groom in the game.
The renderer experiments stayed in local staged builds. This change only
records the results.
