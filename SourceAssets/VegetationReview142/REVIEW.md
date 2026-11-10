# Tree Small 02 — 142 foliage review

**Recommend B_Complementary for map integration review.** It keeps the source tree's forked trunk, layered crown and all 2,438 Geometry Nodes cluster placements. The corrected front/RTS comparisons show open foliage without the large black patches seen in 141. B has **11,933 triangles**, 23,960 vertices and three meshes/materials; A has 13,251 triangles and a denser crown. This record covers offline asset authoring; native integration has its own review record.

## What changed

The author material includes tangent normals, Translucency 0.8, specular 0.1831 and HSV 0.45/0.9/0.8. Version 141 dropped the normals, translucency and color adjustment, and placed the complete cluster on both crossed cards. This review restores the author's leaf shading group and bakes original detail normals into each card's tangent basis. The 1K source images remain unchanged.

Only two candidates were made:

| Candidate | Leaf coverage | Triangles | Card rectangle area versus 141 |
| --- | --- | ---: | ---: |
| A_Lighting | Full source cluster on both cards; corrected normals and author lighting | 13,251 | −57.4% |
| B_Complementary | Each original leaf UV island appears on one card, chosen by projected surface area; same corrected lighting | **11,933** | **−64.4%** |

Both use the original placement matrices and 141 wood geometry. Wood vertices, indices, corner normals and original images remain unchanged; the final B export promotes the author's branch UV channel to UV0 as described below. Card rectangles fit their rendered alpha bounds with a two-pixel margin, without editing texture pixels. B removes 659 completely transparent secondary cards; every original cluster retains its visible leaves. Its 4,217 remaining cards contribute 8,434 triangles; wood contributes 3,499.

The large black patches were also traced to the offline renderer: 32 transparent path steps truncated rays crossing many empty card regions. Changing only that limit to 256 removed the patches. Final author/A/B comparisons all use **256 transparent steps**, identical camera framing, lights, exposure, 768 × 768 resolution, Cycles CPU/32 samples and AgX. This matches Blender's documented [separate transparent-bounce control](https://docs.blender.org/manual/en/4.3/render/cycles/render_settings/light_paths.html). Superseded probe images were removed.

## Deliverables

Paths are relative to `Builds/AssetResearch142/Trees/`.

- Recommended model: `B_Complementary/TreeSmall02_142.fbx` and `.blend`
- New leaf maps: `Textures/B_Complementary/LeafAlbedo.png` (sRGB RGBA) and `LeafNormal.png` (linear OpenGL +Y tangent normals), both **2048 × 1024**
- Six final images: `Comparison/{author-lod1,A_Lighting,B_Complementary}-{front,rts}.png`
- Material bindings and source references: `material-bindings.json`
- Geometry, texture and export readback: `candidates-report.json`, `texture-readback.json`, `fbx-readback.json`
- SHA256 manifest: `derived-files.json`

The six existing 1K wood maps are referenced from the 141 source package, without copying it. The leaf shader requires two-sided alpha cutout at 0.35, normal mapping and leaf-back translucency. The exact author parameters and node connections are retained in the Blend and `author-leaf-material.json`; **FBX does not serialize that custom shader group**, so the map's foliage shader must bind these features. Alpha-blended rectangular planes would recreate excessive overlap.

After choosing B, the replaceable A model/maps, diagnostic probe images and duplicate inspection log were removed; A's final comparison images, parameters and readback record remain. The selected model, its two new maps, final comparisons and audit data occupy less than 10 MiB. B's readback dimensions are 2.949 × 4.284 × 4.574 m in Blender X/Y/Z; Z is height. FBX is exported in meters with Y up, −Z forward and tangents.

## Source and checks

[Tree Small 02](https://polyhaven.com/a/tree_small_02) by Rico Cilliers / Poly Haven is free [CC0](https://polyhaven.com/license); no fee or purchase. Source package: `Builds/AssetResearch141/Trees/tree_small_02/tree_small_02_1k.blend` plus ten source maps. The 141 `source-files.json` records each source URL, byte count and hash. All 11 source SHA256 hashes were rechecked after this work.

Blender 5.2.1 LTS performed geometry/alpha rendering and normal baking from the original meshes, UVs and maps. Python generated meshes and inspected data; it did not repaint source images. The normal atlas follows Blender's [OpenGL tangent-space convention](https://docs.blender.org/manual/en/5.2/render/shader_nodes/displacement/normal_map.html). Its fully covered texels have median decoded normal length 0.998. FBX exports include normals, tangents and UVs; readback verifies three meshes and the recorded triangle counts.

The Unity import check exposed a source-channel mismatch on branches: in the author's joined LOD mesh, branch faces have zero coordinates in `UVMap`, while their material explicitly reads `Attribute("UV_map_01")`. The second layer survived 141 decimation, but the runtime shader reads UV0. The final B export copies every `UV_map_01` corner coordinate bit-for-bit into the first `UVMap` layer and recalculates tangents from it. The named source layer remains available to the Blender material. This changes no geometry or original image and does not re-unwrap the tree. FBX readback confirms branch U −0.000276731…1.000123024 and V −0.070662647…1.211830854; leaves/trunk UVs and bounds are unchanged. `branch-uv-repair.json` records the source diagnosis, geometry hashes, UV-copy hash and final FBX/Blend hashes. `material-bindings.json` and `derived-files.json` reference this corrected export.

Corrected FBX: **1,264,716 bytes**, SHA256 `edf729cfd6e67eb2ebc0ff5037a59705b458749534dc90a9baf197a4363c983d`.

Scripts here perform material inspection, cluster baking, candidate construction, shared-camera rendering and FBX readback. Run them from the project root using `Blender --background --disable-autoexec`; the source Blend and prior placement/frame metadata are reused from 141. This authoring work did not start Unity or modify runtime files. Native integration and test results are maintained separately in `UNITY-REVIEW.md`.
