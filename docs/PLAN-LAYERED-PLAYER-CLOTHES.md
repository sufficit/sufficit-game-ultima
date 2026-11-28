# Layered player clothes

Build independent opaque garments with room to drape over the complete
skinned body. Verify the garment layers and motion in both renderers.

1. Complete — identify the existing surface partition and material setup.
2. Complete — build layered and deformable clothes on the existing rig.
3. In progress — validate the dressed avatar, publish and verify production.

Next action: verify the signed asset and outfit scenario on GitHub Pages.

The original body now retains all 18,000 triangles. Independent cloth
surfaces add 4,096 skinned triangles, with opaque materials and shared rig
weights. Airflow moves the hems and the floor-compression target relieves
contact around the back and hips.

The final GLB passed validation with no errors. Chromium verified the
complete body, opaque garment layers, fabric motion and resting contacts
in both local renderers.
