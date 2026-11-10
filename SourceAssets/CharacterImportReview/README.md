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
