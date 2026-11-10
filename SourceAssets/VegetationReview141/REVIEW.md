# Tree Small 02 — offline review 141

The derived tree is **13,251 triangles** and preserves the author's forked trunk and clustered crown. The paired front/RTS renders show denser, darker foliage and reduced internal gaps compared with the author's lowest whole-tree LOD. Keep this as an offline candidate for visual selection; no runtime files were changed.

## Source selection

All three candidates are free Poly Haven assets under [CC0](https://polyhaven.com/license), with no purchase or fee. Only Tree Small 02's source package was downloaded. Candidate URLs, official previews, file/API metadata and format checks are in `Builds/AssetResearch141/Trees/candidates.json` and `gltf-inspection.json`.

| Candidate | Actual default glTF triangles | 1K source package | Assessment |
| --- | ---: | ---: | --- |
| [Tree Small 02](https://polyhaven.com/a/tree_small_02), Rico Cilliers | 2,062,487 | Blend + maps: 84,114,593 bytes | Selected: natural trunk forks and clustered foliage, roughly 4.6 m tall |
| [Jacaranda Tree](https://polyhaven.com/a/jacaranda_tree) | 3,863,832 | Blend + maps: 213,178,295 bytes; FBX + maps: 165,387,427 bytes | Broad crown; larger source and geometry cost |
| [Quiver Tree 02](https://polyhaven.com/a/quiver_tree_02) | 82,074 | Blend + maps: 8,988,493 bytes | Desert rosette form, unsuitable for ordinary forest |

Tree Small 02's author LOD1 is still **495,533 triangles**, with 386,574 leaf, 94,814 branch and 14,145 trunk triangles. No lower whole-tree LOD is supplied. The 1K Blend and ten source maps are retained unchanged under `Trees/tree_small_02/`; all 11 SHA256 hashes passed readback after derivation. Exact download URLs, sizes, SHA256 and provider MD5 values are in `Trees/source-files.json`.

## Derivation

The author's Geometry Nodes placement contains **2,438 leaf-cluster instances**: A 462, B 843, C 474, D 659. A whole-cluster UV rectangle cannot represent these meshes: UV-to-position fitting deviates by 0.087–0.197 m, about half each cluster's largest dimension. Individual UV islands would still cost 223,756 triangles as two-triangle cards.

Blender instead renders each original LOD1 cluster from two perpendicular principal-plane views into a transparent **1024 × 512 RGBA atlas**. The bake uses the original geometry, UVs, albedo and alpha to exclude padded texture regions. This is a 3D render; the original images were not edited. Two perpendicular cards per cluster follow the original Geometry Nodes positions and transforms. Only the branch/trunk meshes undergo collapse decimation, retaining their source materials and UVs.

| Derived part | Triangles | Vertices |
| --- | ---: | ---: |
| Leaves, 4,876 cards | 9,752 | 19,504 |
| Branches | 2,100 | 6,389 |
| Trunk | 1,399 | 703 |
| Total, 3 meshes/materials | **13,251** | **26,596** |

The leaf material uses alpha cutoff 0.35. Two overlapping cards increase foliage density and shadowing; this is visible in the paired renders and remains the selection issue. The card bounds extend the full tree by about 6 cm vertically. Geometry Nodes placements are preserved, while the baked author LOD1 has a slightly different leaf total from the current node evaluation.

## Review artifacts

Paths below are relative to `Builds/AssetResearch141/Trees/`.

- Source: `tree_small_02/tree_small_02_1k.blend` and `tree_small_02/textures/`
- Final derived model: `Derived/TreeSmall02Cards141.blend` and `.fbx`; statistics in `Derived/derived-tree-report.json`
- Final derived leaf texture: `Baked/leaf-clusters-atlas.png`; projection/UV frames in the adjacent JSON
- Front pair: `Comparison/author-lod1-front.png` and `Comparison/cards141-front.png`
- RTS pair: `Comparison/author-lod1-rts.png` and `Comparison/cards141-rts.png`
- Source/derived hashes: `source-files.json` and `derived-files.json`

Both comparisons use identical camera bounds, 768 × 768 resolution, Cycles CPU/32 samples, AgX, lights and exposure; the adjacent review JSON records the settings and actual bounds. The complete research directory is about **91.6 MB**, below the 200 MB cap. No Unity process or runtime import was used.

The scripts in this directory retain the inspection, original-instance extraction, atlas bake, derived model export and paired render procedures. Blender 5.2.1 LTS was run with `--background --disable-autoexec`. Rendering opens the author `tree_small_02_LOD1` or derived `tree_small_02_cards141` collection; pass the author review JSON as the fourth render argument to reuse its exact framing.
