# Visible boot prints on the dirt path

1. Complete — Compare actual terrain pixels with boot marks enabled and disabled.
2. Complete — Correct visibility and validate rendered prints on both browser renderer paths.
   Chromium WebGL main and worker runs raised mean per-print contrast from
   under 2 to 24–28 RGB levels in the projected sole rectangles.
3. In progress — Publish and confirm the correction in the production garden.

The original production comparison found less than two 8-bit RGB levels of
mean change inside each projected print. A bright material override confirmed
that depth and projection already placed the prints on the path.

Acceptance requires readable boot impressions behind the walking avatar on the
dark path, with marks attached to the terrain and the existing fade intact.

Next action: publish the change and compare pixels on the live garden path.
