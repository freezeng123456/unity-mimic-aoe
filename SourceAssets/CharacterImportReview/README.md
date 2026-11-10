# Licensed character import review

This isolated study checks whether Unity can retain a third-party character's skinning, original texture coordinates, materials and supplied animation. It is not a historical soldier or a replacement for game factions. The rejected procedural French musketeer experiment has been removed from the default asset path.

## Source

[Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox), commit `0943055db6ec570bcef9f2c8b41c9e5467c808f9`, MIT license. `SOURCE-MANIFEST.json` records the original paths, URLs, sizes, SHA-256 hashes and Git blob IDs. `Rocketbox-LICENSE.md` retains the notice. Model and texture binaries are kept in the ignored local research cache, not the game Resources folder.

The sample is `Military_Male_01` with the supplied breathing, neutral walking and left-turn clips. The source model has 7,905 vertices, 15,387 triangles, 80 bones and five materials; Unity splits vertices at attribute seams, producing 12,415 vertices. All source vertices have skin weights. The three animation skeletons contain all character bones with matching names and parents.

## Import decisions

- Keep the FBX hierarchy and `SkinnedMeshRenderer`. Do not pass through `AuthoredInfantry` or `DetailedUnits.Bake`, which replace materials or produce rigid meshes.
- Reconnect the original color and normal maps by material filename. Keep original UV coordinates. This review uses URP Lit with fixed smoothness; the source specular maps are preserved in the cache but are not wired into this shader setup.
- Use the Generic rig with `Bip01` as the Rig tab's **Root Node**. In the editor this is `m_HumanDescription.m_RootMotionBoneName`; setting only `ModelImporter.motionNodeName` did not establish the rig's root in this sample.
- Extract walking displacement, keep vertical body motion and authored turning in the pose, and disable application of root motion to the review actor. The original walk advances about 1.496 m per cycle; its extracted version keeps the character centered without changing limb curves.
- Blend the original clips over 0.3 seconds. No procedural limb animation is used.

References: [Unity Generic root motion](https://docs.unity3d.com/6000.0/Documentation/Manual/RootMotion.html), [Unity Rig Inspector implementation](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Modules/AssetPipelineEditor/ImportSettings/ModelImporterRigEditor.cs).

## Reproduction

Use a separate disposable Unity project copied from the game's current project settings and URP assets. Do not install the review scene into the production game. The recorded run used Unity 6000.6.3f1 on macOS.

1. Download the exact files in `SOURCE-MANIFEST.json` into a local cache and verify their recorded SHA-256 values. Preserve the MIT notice.
2. Under the disposable project's `Assets/Review134/Rocketbox`, copy the model's `Avatars/Professions/Military_Male_01` subtree from the source `Assets/Avatars`. Copy the three animation FBXs into `Assets/Review134/Rocketbox/Animations`, retaining their filenames.
3. Copy `SourceCharacterReview.cs` into `Assets/Review134` and `BuildCharacterReview.cs` into `Assets/Review134/Editor`.
4. Set `FRONTIER_REVIEW_APP` to the output `.app` path and run Unity in batch mode with `-executeMethod BuildCharacterReview.Build`. It creates the review materials and scene and builds the native player.
5. On macOS, ad-hoc sign the local app if required. Launch its executable with `-noaudio -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -reviewOutput <fresh-output-folder> -logFile <player-log>`.
6. Encode the captured PNG sequence with `xcrun swift encode.swift <output>/frames <output>/review.mp4`. Decode frames and inspect metadata with `xcrun swift verify-video.swift <output>/review.mp4 <output>/decoded`.

The scripts deliberately live outside `Assets`; the production build does not compile or include this experiment. The upstream automatic importer is not installed because it applies broadly to unrelated models.

## Recorded result and next gate

The native player rendered 420 frames into a 14-second, 1280×720, 30 fps video and exited successfully. Original textures and deformation are visible in the decoded video. Sampled walking pelvis displacement spans 2.24 cm laterally and 3.81 cm forward/back after motion extraction, instead of the original approximately 1.5 m travel per cycle. `review-audit.json` records the output hashes and exact local evidence path.

This establishes a usable import path. Historical clothing, musket grip, aiming, firing, reload, death, and the normal RTS camera still require a suitable historical asset and their own visual review. Functional checks do not satisfy that art gate.

## Combat animation sourcing, 2026-11-10

The historical character candidate does not contain animations, so a separate complete-body musket set is needed. [Mythforge Games' Blunderbuss Musket Rifle Animation Pack](https://www.fab.com/listings/6d629bd1-cae2-434e-a716-ccdc2e887f90) explicitly lists idle, aim transitions, recoil, reload, walking, melee and death clips, in FBX and Unreal formats using the Unreal mannequin. Its [author preview](https://youtu.be/Oi8t47wyxEI) must be visually reviewed before selecting it: a clip named `reload` alone does not establish a suitable long-musket loading sequence or correct hand placement. No purchase has been made.

The [Fab Standard License](https://www.fab.com/eula) allows incorporation in games and use with compatible tools, including Unity, but prohibits standalone redistribution. If selected, its raw animation assets must stay outside the public source repository; collaborators need the permitted private project delivery. This differs from the CC BY character candidate.

Reject weapon-only packages as a substitute for body animation. For example, [Weapon Pack 01](https://www.fab.com/listings/4ede68f1-b60b-45df-8ea7-e260f74f2382) explicitly excludes character arms and character animation despite advertising animated weapon mechanisms. The OpenGameArt musket search results inspected in this pass are 2D sprites, unsuitable for this 3D character pipeline.

For the eventual in-game adapter, keep simulation-owned movement and firing times. Consume `UnitAnimation.Evaluate` as presentation state, play authored clips with blending, and drive muzzle effects from the existing simulation events. A continuous skin must bypass rigid-part pose restoration, artificial whole-body bobbing and the old per-joint procedural arm targets. Validate stop/start, interrupted reload, turning, pause and fog with the selected historical model before enabling it in normal games.

## British source acquired and inspected, 2026-11-10

The signed-in author download now succeeds. `BRITISH-SOURCE-MANIFEST.json` records the original 47,949,022-byte archive and the two FBX variants; `BRITISH-ATTRIBUTION.md` retains the author, CC BY 4.0 link and preview changes. Files remain in `Builds/AssetResearch134/AndyWoodheadBritish`, outside production Resources.

Blender inspection found 134,235 triangles in variant A and 132,399 in B, each with 11 mesh parts/materials, 67 bones and all vertices weighted. Each variant's 21 embedded 2048×2048 color/normal textures loaded. The musket's nonzero weights belong entirely to `hand_r`. There are no animation clips or additional detected LOD mesh sets in the original FBX files, so the author's description of three LODs does not provide ready-to-use lower-detail meshes in this download. See `BRITISH-IMPORT-AUDIT.json` for the per-part counts.

To repeat the structural inspection, extract the original archive, then its `source/B inf fig.zip` into a separate `source` directory under the research folder. Run Blender in background mode with `--python SourceAssets/CharacterImportReview/inspect_british.py -- --source-root <research-folder> --output <audit.json>`. The importer extracts embedded textures alongside the FBX files; it does not overwrite the originals. Verify the preserved files against `BRITISH-SOURCE-MANIFEST.json`.

The first Blender import set every material to alpha 0 and metallic 1. The static preview repairs those material flags and reconnects the supplied metal maps while retaining the source mesh, UV, skinning and bind pose. Its image is `Builds/AssetResearch134/AndyWoodheadBritish/source-bind-pose.png`; it is a source inspection, not in-game combat acceptance. Reduced meshes, complete authored musket animations and their visual comparison at the normal RTS camera remain the next asset work.

## Optional game playback path

`SkinnedUnitAsset` references an intact prefab, placement correction and authored animation clips. `SkinnedUnitAnimation` samples them through a manual PlayableGraph at simulation time, so pause and pool reset do not depend on the rendering frame rate. It preserves source meshes, materials and UVs and bypasses the old rigid-part animation and whole-model bob/tilt. Idle and Move are required; an unassigned optional state falls back to Idle. That fallback permits import experiments, not acceptance of incomplete combat animation.

`SkinnedUnitCatalog` maps unit IDs and optional civilization IDs; an exact civilization entry wins over a common entry. `WorldView` can receive the catalog explicitly or load `Resources/UnitVisuals/SkinnedUnits`. No production catalog or historical model has been installed. Unconfigured units retain their existing visual path. An optional muzzle path supplies a fixed origin for each visible shot's flash, smoke and projectile, rather than moving existing shots with the character.

The focused tests use a tiny test-only skin and real nonlegacy animation curves to verify deformation, original asset retention, pause, state changes, death timing, pooling, civilization mapping, fog and muzzle positions. These are behavior checks; they do not replace visual review of the historical character.

On 2026-11-11, the final Unity 6000.6.3f1 run passed all 13 `SkinnedUnitCatalog134Tests` EditMode cases and all 16 selected PlayMode cases (`SkinnedUnitAnimation134Tests`, `SkinnedUnitWorldView134Tests`, `SkinnedUnitMuzzle134Tests`, `AnimationLifecycleTests`). The final run used a graphics device because selection portraits require a RenderTexture. Reports are `Builds/Tests/native-smoke-134-assets-nfm06274/skinned-catalog-mesh-tests.xml` and `skinned-integration-mesh-tests.xml`; the tested runtime and test files matched the working project by SHA-256. Empty/missing meshes are rejected before they can replace the old visual.
