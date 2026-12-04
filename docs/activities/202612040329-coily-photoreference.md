# Photo-referenced coily hair in Graphics

## Investigation

The previous groom had a high, regular front arch and a dark skirt around
the temples. The reference [short portrait by Alef Morais](https://www.pexels.com/photo/intense-portrait-of-a-young-man-in-studio-lighting-29881401/)
shows small interruptions along the frontal edge. In
[Kordanalev's oblique portrait](https://www.pexels.com/photo/close-up-photo-of-a-man-with-kinky-hair-13310925/),
shorter temple hair connects to overlapping locks, with shadows under the
outer coils and sparse backlit tips.

## Changes

- Use an asymmetric, interpolated 20-point growth mask in scalp coordinates
  for coily roots. Weight triangle sampling by the feathered density near
  the edge. The shafts still start on the verified bind surface.
- Shorten bends and coils near the frontal edge and temples. Keep the
  inner coils darker below the outer fibres and use a restrained tinted
  transmission term for backlighting, alongside the existing directional
  specular and weather response.
- Add an opt-in comparison sweep to the office browser scenario. It uses
  a fixed dark-brown profile and existing lateral light, then captures
  six stationary samples and twenty equally spaced camera poses. Every
  sample checks that the groom still draws its full 100,000 shafts.

## Validation and delivery

- Reviewed front, oblique and lateral-motion captures from Release AOT
  Chromium, with the same office fixture, framing, profile and render settings.
  The new edge breaks up the forehead and sits closer to the temples.
- In a 52 × 24 pixel patch on the crown across six stationary samples,
  frame-to-frame mean luminance change relative to the patch mean fell from
  14.5% to 13.8%. This is a local visual measurement, which includes small
  wind movement. The moving sequence stays qualitative and still shows
  grain at the outer edge.
- The short GPU timing samples were about 101 ms before and 105 ms after on
  Radeon RDNA 2 at 1280 × 800. Neither sample meets the default frame target.
- Release publish, the AOT worker build, RulesSmoke, 44 JavaScript tests, and
  the covered and roofless Graphics office scenarios passed.
