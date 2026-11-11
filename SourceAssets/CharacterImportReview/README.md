# Licensed character import review

## Current local status, 2026-11-11

- **British: fully installed.** The imported musketeer has all nine ranged/melee motion slots, team colors and matching selection portraits.
- **French: installed for Ages II–V with separate early and late appearances.** [Study 148](148/README.md) supplies the grey-white coat, tricorn and muzzle-loading musket for Ages II–III; [study 143](FRENCH-INTEGRATION143.md) retains the later character and Chassepot for Ages IV–V. Study 148 passed 45 pose samples, a 28-second encounter and an ordinary-client startup/normal-quit check with 52.60 seconds of world progression.
- **Ottoman 147: installed for Ages II–V.** The complete Janissary character, clothing, headwear, weapon and nine motion slots passed the controlled in-game encounter and ordinary-client startup checks; see [147 integration](147/README.md).
- **Character sourcing is free-only.** Paid assets below are historical research, were not purchased and are excluded from current candidates. No purchase is recommended.

The licensed local packs live in ignored `Assets/LocalArt`; the public repository retains the import tools, attribution and fallback art. Study 148 installs 64 file-handling entries under `Assets/LocalArt/FrenchEarly` and shared dependencies. Its nine slots reuse the British muzzle-loading motion combination and retain the separate Kevin Iglesias and Laguna notices. The validated ordinary client is 148; 147 remains the accepted fallback. Older 143/144 application bundles and the 148 encounter-only app were removed after acceptance; recordings and evidence remain. Current local artifacts and the uploaded screenshot are listed in the [project handoff](../../Docs/Project-Handoff.md). See the installation sections below.

The following sections preserve each study's state at the time. Studies 134–135 were isolated import experiments: 134 used a modern Rocketbox character, and 135 used Andy Woodhead's historical British infantry with three reduced meshes. Neither installed faction units at that stage; later studies below completed the British and French installations. The rejected procedural French musketeer experiment has been removed from the default asset path.

Study 141 established the free [French 1870–71 character](FRENCH-REVIEW141.md): original textures, a 20,990-triangle LOD, 67-bone skin and native locomotion preview. Weapons and combat were completed for its local installation in 143. All further character sourcing is free-only. The [Ottoman candidate audit](OTTOMAN-CANDIDATE141.md) rejects the downloaded GLB because its UV coordinates are all zero.

Study 145 prepared a free [Janissary börk accessory](145/HAT-ASSET145.md) and a [circa-1720 clothing brief](145/JANISSARY-ART-BRIEF145.md). At that stage, the remaining Janissary work was its own long coat, sash, trousers and shoes around the validated head, hands and skeleton; studies 146–147 subsequently built that clothing. The Barbarossa captain's automatic contact-separation prototype failed its arm-pose visual check and is excluded from production.

## Source — study 134

[Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox), commit `0943055db6ec570bcef9f2c8b41c9e5467c808f9`, MIT license. `SOURCE-MANIFEST.json` records the original paths, URLs, sizes, SHA-256 hashes and Git blob IDs. `Rocketbox-LICENSE.md` retains the notice. Model and texture binaries are kept in the ignored local research cache, not the game Resources folder.

The sample is `Military_Male_01` with the supplied breathing, neutral walking and left-turn clips. The source model has 7,905 vertices, 15,387 triangles, 80 bones and five materials; Unity splits vertices at attribute seams, producing 12,415 vertices. All source vertices have skin weights. The three animation skeletons contain all character bones with matching names and parents.

## Import decisions — study 134

- Keep the FBX hierarchy and `SkinnedMeshRenderer`. Do not pass through `AuthoredInfantry` or `DetailedUnits.Bake`, which replace materials or produce rigid meshes.
- Reconnect the original color and normal maps by material filename. Keep original UV coordinates. This review uses URP Lit with fixed smoothness; the source specular maps are preserved in the cache but are not wired into this shader setup.
- Use the Generic rig with `Bip01` as the Rig tab's **Root Node**. In the editor this is `m_HumanDescription.m_RootMotionBoneName`; setting only `ModelImporter.motionNodeName` did not establish the rig's root in this sample.
- Extract walking displacement, keep vertical body motion and authored turning in the pose, and disable application of root motion to the review actor. The original walk advances about 1.496 m per cycle; its extracted version keeps the character centered without changing limb curves.
- Blend the original clips over 0.3 seconds. No procedural limb animation is used.

References: [Unity Generic root motion](https://docs.unity3d.com/6000.0/Documentation/Manual/RootMotion.html), [Unity Rig Inspector implementation](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Modules/AssetPipelineEditor/ImportSettings/ModelImporterRigEditor.cs).

## Reproduction — study 134

Use a separate disposable Unity project copied from the game's current project settings and URP assets. Do not install the review scene into the production game. The recorded run used Unity 6000.6.3f1 on macOS.

1. Download the exact files in `SOURCE-MANIFEST.json` into a local cache and verify their recorded SHA-256 values. Preserve the MIT notice.
2. Under the disposable project's `Assets/Review134/Rocketbox`, copy the model's `Avatars/Professions/Military_Male_01` subtree from the source `Assets/Avatars`. Copy the three animation FBXs into `Assets/Review134/Rocketbox/Animations`, retaining their filenames.
3. Copy `SourceCharacterReview.cs` into `Assets/Review134` and `BuildCharacterReview.cs` into `Assets/Review134/Editor`.
4. Set `FRONTIER_REVIEW_APP` to the output `.app` path and run Unity in batch mode with `-executeMethod BuildCharacterReview.Build`. It creates the review materials and scene and builds the native player.
5. On macOS, ad-hoc sign the local app if required. Launch its executable with `-noaudio -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -reviewOutput <fresh-output-folder> -logFile <player-log>`.
6. Encode the captured PNG sequence with `xcrun swift encode.swift <output>/frames <output>/review.mp4`. Decode frames and inspect metadata with `xcrun swift verify-video.swift <output>/review.mp4 <output>/decoded`.

The scripts deliberately live outside `Assets`; the production build does not compile or include this experiment. The upstream automatic importer is not installed because it applies broadly to unrelated models.

## Recorded result and next gate — study 134

The native player rendered 420 frames into a 14-second, 1280×720, 30 fps video and exited successfully. Original textures and deformation are visible in the decoded video. Sampled walking pelvis displacement spans 2.24 cm laterally and 3.81 cm forward/back after motion extraction, instead of the original approximately 1.5 m travel per cycle. `review-audit.json` records the output hashes and exact local evidence path.

This establishes a usable import path. Historical clothing, musket grip, aiming, firing, reload, death, and the normal RTS camera still require a suitable historical asset and their own visual review. Functional checks do not satisfy that art gate.

## Historical combat animation sourcing, 2026-11-11

This records earlier research before the free-only decision. No commercial pack was purchased; the paid entries and recorded prices below are historical comparisons, not current candidates or purchase recommendations. WDallgraphics' complete redcoat was compared because it combined a historical character, long musket and armed movement, but its loading action was not resolved in that review. Acceptance requires natural full-body armed idle/walk, aiming/firing and a readable muzzle-loading gesture with plausible hand contacts; exact reconstruction of every period drill step is unnecessary. The existing Rocketbox idle/walk/turn clips remain unarmed deformation tests. The fixed Microsoft animation tree contains no named rifle, musket, shooting, aiming or reload set.

| Historical candidate | Recorded price and contents | Recorded visual finding |
| --- | --- | --- |
| [WDallgraphics British Redcoat Soldier, Unity](https://marketplace.unity.com/packages/3d/characters/british-redcoat-soldier-109148) / [CGTrader](https://www.cgtrader.com/3d-models/character/man/british-redcoat-soldier) | Unity **US$24.99**, taxes added at checkout; CGTrader **US$75.00**. The author lists 13 root-motion clips, a rigged soldier and musket, and eight color/normal textures. CGTrader supplies FBX 2016 and Blender 3.4; Unity's 33 MB package targets Unity 5.3.8. | The author's [99-second animation demo](https://www.youtube.com/watch?v=8pR0kenfzrQ) has been inspected through its official one-second storyboard frames. These show long-musket idle, shoulder-carry walking/running, combat and death. Shooting appears around **35–38 s, 59–62 s and 92–95 s**. The published list has `shot`, but no separate `reload`; the sampled images show return to a holding pose and do not establish muzzle loading. Full-resolution continuous playback of those windows was the unresolved check in that historical review. This paid pack is outside the current free-only plan. |
| [Mythforge Blunderbuss Musket Rifle Animation Pack](https://www.fab.com/listings/6d629bd1-cae2-434e-a716-ccdc2e887f90) | **US$14.99 Personal / US$19.99 Professional**, before tax, with no discount recorded at the time; verified from the [official listing data](https://www.fab.com/i/listings/6d629bd1-cae2-434e-a716-ccdc2e887f90). Unreal mannequin, FBX and Unreal formats; authored idle, aim, recoil, reload, walk, melee and death are listed. | The [author's YouTube preview](https://youtu.be/Oi8t47wyxEI) also has a [public Fab video](https://epic-games-store-cdn.qstv.on.epicgames.com/output/05dd1831-78ab-4b26-bca7-7f0b5aefd8e7/output.mp4). The 33.834-second Fab video was decoded and inspected, including close hand-action frames. It shows complete bodies using a short, flared blunderbuss, with standing/kneeling firing and aim-offset poses. It does not clearly demonstrate a loading sequence suitable for the long musket. The `reload` filename did not establish suitable long-gun grip and loading. This paid pack is outside the current free-only plan. |
| [Croomfolk / ed3800: Records of the Laguna Retreat assets](https://opengameart.org/content/records-of-the-laguna-retreat-assets) | **Free, CC BY-SA 4.0**. The author's [repository](https://codeberg.org/ed3800/RecordsOfTheLagunaRetreat) contains an actual Blender character source as well as rendered sprites. | Study 136 recovered the actual muzzle-load from the old `human_male_idle_combat_two_handed_melee` name, paired with `MosqueteAction.001`. Contact occurs at source frames 7–8, which the earlier 0/10/20-frame inspection missed. Historical source snapshots also restore idle, run and death body motions. Fire has no confirmed source body/weapon pairing. See the 136 study below and `LAGUNA-VERIFIED-CLIPS.json`. |

The WDallgraphics clip list is `attack`, `die`, `idle`, `idle2`, `run`, `runleft`, `runright`, `shot`, `shoulder`, `turnleft`, `turnright`, `walk`, `guard`. This comparison did not lead to a purchase. The later free-only decision superseded the paid-package route; the implemented British model and motion sources are documented below.

Commercial source assets must remain outside the public repository. The [Unity Asset Store EULA](https://unity.com/legal/as-terms) and [CGTrader Royalty Free License](https://help.cgtrader.com/hc/en-us/articles/360015124437-Royalty-Free-License) permit incorporated game use, not public redistribution of the original FBX/textures/clips. The [Fab Standard License](https://www.fab.com/eula) permits Unity-compatible use and sharing with project collaborators, but prohibits standalone redistribution; Personal and Professional grant the same use rights. [Fab's pricing rules](https://dev.epicgames.com/documentation/en-us/fab/licenses-and-pricing-in-fab) set the Personal threshold at US$100,000 gross commercial revenue over the preceding 12 months. The open Laguna artwork may be redistributed with Croomfolk/ed3800 attribution, retained source credits and [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) licensing for adaptations; its repository's GPL code license is separate from the artwork license.

## British source acquired and inspected, 2026-11-10

The signed-in author download now succeeds. `BRITISH-SOURCE-MANIFEST.json` records the original 47,949,022-byte archive and the two FBX variants; `BRITISH-ATTRIBUTION.md` retains the author, CC BY 4.0 link and preview changes. Files remain in `Builds/AssetResearch134/AndyWoodheadBritish`, outside production Resources.

Blender inspection found 134,235 triangles in variant A and 132,399 in B, each with 11 mesh parts/materials, 67 bones and all vertices weighted. Each variant's 21 embedded 2048×2048 color/normal textures loaded. The musket's nonzero weights belong entirely to `hand_r`. There are no animation clips or additional detected LOD mesh sets in the original FBX files, so the author's description of three LODs does not provide ready-to-use lower-detail meshes in this download. See `BRITISH-IMPORT-AUDIT.json` for the per-part counts.

To repeat the structural inspection, extract the original archive, then its `source/B inf fig.zip` into a separate `source` directory under the research folder. Run Blender in background mode with `--python SourceAssets/CharacterImportReview/inspect_british.py -- --source-root <research-folder> --output <audit.json>`. Blender loads embedded textures as packed image data; the reported `.fbm` paths are not necessarily files on disk. Export the packed bytes explicitly when another importer needs separate textures. The inspection does not overwrite the originals. Verify the preserved files against `BRITISH-SOURCE-MANIFEST.json`.

The first Blender import set every material to alpha 0 and metallic 1. The static preview repairs those material flags and reconnects the supplied metal maps while retaining the source mesh, UV, skinning and bind pose. Its image is `Builds/AssetResearch134/AndyWoodheadBritish/source-bind-pose.png`. Study 135 below adds reduced meshes and an animated Unity comparison. At that study 134 stage, complete authored musket actions were the next asset work.

## Game playback path — study 134 research stage

`SkinnedUnitAsset` references an intact prefab, placement correction and authored animation clips. `SkinnedUnitAnimation` samples them through a manual PlayableGraph at simulation time, so pause and pool reset do not depend on the rendering frame rate. It preserves source meshes, materials and UVs and bypasses the old rigid-part animation and whole-model bob/tilt. Idle and Move are required; an unassigned optional state falls back to Idle. That fallback permits import experiments, not acceptance of incomplete combat animation.

`SkinnedUnitCatalog` maps unit IDs and optional civilization IDs; an exact civilization entry wins over a common entry. `WorldView` can receive the catalog explicitly or load `Resources/UnitVisuals/SkinnedUnits`. At the study 134 research stage, no production catalog or historical model had been installed; later British and French installations are summarized at the top. Unconfigured units retain their existing visual path. An optional muzzle path supplies a fixed origin for each visible shot's flash, smoke and projectile, rather than moving existing shots with the character.

The focused tests use a tiny test-only skin and real nonlegacy animation curves to verify deformation, original asset retention, pause, state changes, death timing, pooling, civilization mapping, fog and muzzle positions. These are behavior checks; they do not replace visual review of the historical character.

On 2026-11-11, the final Unity 6000.6.3f1 run passed all 13 `SkinnedUnitCatalog134Tests` EditMode cases and all 16 selected PlayMode cases (`SkinnedUnitAnimation134Tests`, `SkinnedUnitWorldView134Tests`, `SkinnedUnitMuzzle134Tests`, `AnimationLifecycleTests`). The final run used a graphics device because selection portraits require a RenderTexture. Reports are `Builds/Tests/native-smoke-134-assets-nfm06274/skinned-catalog-mesh-tests.xml` and `skinned-integration-mesh-tests.xml`; the tested runtime and test files matched the working project by SHA-256. Empty/missing meshes are rejected before they can replace the old visual.

## British reduced meshes and native motion review, 2026-11-11

The British A source now has three reduced-mesh candidates. Each retains the 67-bone hierarchy, 11 named mesh/material parts, original texture atlas and weighted vertices. Mesh collapse interpolates UVs and skin weights; the original archive and FBX remain unchanged. Embedded texture bytes are extracted without re-encoding, and materials are converted to opaque URP Lit. `british-lod-review.json` records counts, output hashes and native playback observations.

| Version | Triangles | Vertices | Intended view |
| --- | ---: | ---: | --- |
| Original A | 134,235 | 67,324 | Reference |
| LOD0 | 17,996 | 9,196 | Near view |
| LOD1 | 7,979 | 4,188 | Normal RTS distance; close equipment faceting remains |
| LOD2 | 3,488 | 1,921 | Far view; small hat, shoulder and pack details are reduced |

Fresh FBX imports retain the bone hierarchy and triangle counts. Unity imports all four models and three source motions as valid Humanoid rigs. The review plays the existing Rocketbox breathing and neutral walk clips through the production `SkinnedUnitAnimation` component with 0.25-second blending. World translation remains under game control. Vertical root motion uses the lowest foot reference ([Unity root motion](https://docs.unity3d.com/6000.0/Documentation/Manual/RootMotion.html)).

The native macOS player produced a 20-second, 1280×720, 30 fps recording: original/LOD0 close comparison, idle, walking, stopping, pause/resume, then all four versions at RTS distance. The final MP4 was decoded at 1, 4.7, 11.5 and 16.7 seconds and visually checked. All four meshes deform under the clips; sampled poses remain identical during pause. These clips are unarmed: hand-to-musket contact is wrong, and sampled soles remain about 1.8–6.5 cm above the floor. Select authored armed idle/walk, aim/fire/reload and death before tuning contact and enabling a production unit. This run makes no crowd-performance claim; the deferred 400-person test was not run.

[Google Drive review folder](https://drive.google.com/drive/folders/1mRKMRh7nlvujgUeci9QuP69X-IAss-C7) contains the recording, screenshots and attribution. Local results are under `Builds/AssetResearch135`; generated model binaries remain in the ignored research cache.

### Reproduce study 135

1. Verify and extract the British source as above. Run Blender 5.2.1 with `--background --python-exit-code 1 --python SourceAssets/CharacterImportReview/build_british_lods.py -- --source <source/A Inf fig.fbx> --output <lod-output>`. The output includes the three FBXs, extracted textures, bind-pose comparisons and a mesh audit.
2. In a disposable copy of the Unity project, create `Assets/Review135/British/Textures`, `Animations`, `Materials` and `Editor`. Put the original A FBX and three output FBXs in `British`, and copy the extracted textures into `British/Textures`. Copy the three Rocketbox motion FBXs named in study 134 into `Animations`, retaining their filenames.
3. Copy `BritishCharacterReview135.cs` into `Assets/Review135` and `BuildBritishReview135.cs` into its `Editor` directory. Set `FRONTIER_BRITISH_OUTPUT` to an audit directory and `FRONTIER_BRITISH_APP` to a new `.app` path. Run Unity 6000.6.3f1 with `-batchmode -projectPath <disposable-project> -executeMethod BuildBritishReview135.Build -quit -logFile <build-log>`.
4. Ad-hoc sign the app if required and launch its executable with `-noaudio -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -reviewOutput <fresh-output> -logFile <player-log>`. A successful run writes 600 frames, four previews and `receipt.json`, then exits.
5. Encode with `xcrun swift encode.swift <fresh-output>/frames <fresh-output>/british-lod-motion-review.mp4`; verify with `xcrun swift verify-video.swift <video> <decoded-output> 1,4.7,11.5,16.7`. Keep the final video, previews and receipts; generated frame sequences can be removed after successful verification.

Retain [British attribution](BRITISH-ATTRIBUTION.md) and [Rocketbox's MIT notice](Rocketbox-LICENSE.md) with derivative deliveries. FBX exporter metadata can change binary hashes on regeneration; use geometry/hierarchy checks for reproduction and the recorded hashes for the exact reviewed files.


## British authored combat-motion study 136, 2026-11-11

The isolated British sample now plays armed idle/walk, aim, fire, a simplified muzzle-load and death through the existing `SkinnedUnitAnimation`. It preserves Andy Woodhead's mesh, UVs and textures. The gun's original geometry becomes an independently animated attachment, with separate firing and loading grip positions. At the study 136 stage, no production civilization catalog was enabled.

Two author-supplied motion sources were checked:

- [Kevin Iglesias, Human Soldier Animations FREE](https://kevdev.itch.io/human-soldier-animations-free): the free package supplies authored locomotion, armed hold, finger grip, aim/fire and death. Its [documentation](https://www.keviniglesias.com/documentation/Human%20Soldier%20Animations%20FREE.pdf) layers arms and fingers over locomotion; applying the hold clip to the whole body would freeze the walk. The modern rifle reload was inspected and excluded. These source and derived animation binaries remain outside public Git under the package's Standard Unity Asset Store EULA.
- [Records of the Laguna Retreat](https://opengameart.org/content/records-of-the-laguna-retreat-assets): the original scene contains a simplified muzzle-load hidden under an old melee action name. Body and separate gun rotation must play together. Source frames 7–8 / 32–36% contain muzzle contact; 50% is already the return stroke. This is a short game gesture without a separate ramrod or cartridge. Attribution and CC BY-SA 4.0 adaptation notice are retained in `LAGUNA-ATTRIBUTION.md`; all upstream credits are in `LAGUNA-UPSTREAM-CREDITS.csv`.

The initial Laguna Humanoid reference used the FBX scene's posed frame rather than its actual bind pose. `LagunaImport136.cs` now samples the bind pose before enforcing the reference T-pose, preserving the skeleton parent metadata. It uses Unity 6000.6.3f1 editor helpers, so another Unity version needs a fresh import check. The independent gun transform was not following the humanoid playback in this setup. `export_laguna_reload.py` retains the author's evaluated gun and hand transforms; `convert_laguna_track.py` converts those samples into Unity coordinates. `BakeCombat136.cs` retargets the body, preserves the separate gun motion, calibrates the loading grip and corrects left-arm contact before baking generic bone curves. No Kevin finger layer is applied to the Laguna reload.

The final native preview contains 720 frames / 24 seconds at 1280×720 and 30 fps. It exercises idle → walk → aim → fire → reload twice, a two-second pause/resume, a more distant view and death. All six configured states ran; the sampled skeleton stayed unchanged during pause. This is a staged single-actor review with extended action timings, not a gameplay battle or performance benchmark. Shoulder seating, finger grip, ground contact and state transitions still require visual refinement before enabling a production unit. The deferred 400-person test was not run.

The review uses Kevin clips for all states except reload. Additional Laguna idle/run/death source exports have identical 43-bone rest matrices and were roundtrip-checked, but are not yet substituted into this British preview. No matching open-source firing body/weapon set was recovered. `COMBAT-SOURCE-MANIFEST.json` records selected inputs; `LAGUNA-VERIFIED-CLIPS.json` records the recovered source clips and their checks.

[Google Drive preview and credits](https://drive.google.com/drive/folders/1ZnGueorduEJMRC-i-2HLHqKXbpZkXFwg). Local video: `Builds/AssetResearch136/native-v2/british-combat-motion-review.mp4`. The downloaded sources, baked clips, review app and intermediate renders stay in the ignored research cache.

### Reproduce study 136

1. Reuse the disposable study 135 project, British LOD0 and original texture remaps. Import the selected Kevin FBXs from `COMBAT-SOURCE-MANIFEST.json`, with their original `.meta` files and `HumanM_Model.fbx` shared Avatar, into `Assets/Review136/Motions` and `Models`.
2. Open the exact Laguna reload source from `LAGUNA-SOURCE-MANIFEST.json` in Blender with auto-execution disabled. Run `export_laguna_reload.py -- <export-directory>` and `verify_laguna_export.py -- <export-directory>`. Preserve the source `.blend` unchanged. Copy `LAGUNA-WEAPON-ANCHORS.json` to that directory as `weapon-anchors.json`.
3. Copy the exported reload FBX into `Assets/Review136/Motions`. Run `convert_laguna_track.py <export-directory> <disposable-project>/Assets/Review136/Motions/LagunaReloadTrajectory.json`. Put `LagunaImport136.cs`, `ProbeCombat136.cs`, `BakeCombat136.cs` and `BuildCombatReview136.cs` in its `Editor` folder; put `BritishCombatReview136.cs` outside `Editor`.
4. Run Unity batch methods `LagunaImport136.Run`, then `BakeCombat136.Run`, with `FRONTIER_COMBAT_OUTPUT` naming separate output folders. The latter creates `Baked/BritishArmed.asset` and keyed contact snapshots, including 32% and 36% of reload.
5. Set `FRONTIER_COMBAT_APP` to a new app path and run `BuildCombatReview136.Build`. Sign the local app, run it at 1280×720 with `-reviewOutput <output-directory>`, and require normal exit plus `BRITISH_COMBAT136_PASS`.
6. Encode `frames/` using `encode.swift`, then decode exact timestamps with `verify-video.swift`. Its seek tolerance is now zero, so a requested reload frame cannot silently resolve to a nearby keyframe.

## British in-game combat review 137, 2026-11-11

The British LOD0 now runs in the actual `WorldView` of a disposable game build. Its generated catalog replaces only `coast/musketeer`; Ottoman figures retain the legacy art. The 40-second native recording shows movement, an explicit enemy-unit target, a switch to an enemy building, pause/resume, incoming reinforcements and retreat. `RtsInput.IssueOrder` submits the commands and `MatchSimulation.Step` computes movement, damage and deaths. This controlled encounter spawns the actors and targets; it is not a full economic match or a crowd benchmark.

All five commands were accepted. The selected enemy received 10 damage events, the building 34, and three British soldiers died. Playback reached Idle, Move, PreparingAttack, Fire, Reloading and Death; the two-second pause produced zero sampled transform displacement. The MP4 was decoded at exact seconds 2, 8, 14, 17, 26 and 35. `SKIRMISH-REVIEW137.json` records the build identity, receipts, media hash and checks.

Two optional bake corrections improve the contact seen in study 136. `FRONTIER_SHOULDER_CONTACT=1` seats the actual butt end at the shoulder pocket while retaining the authored firing displacement, and fits both palms. `FRONTIER_GROUND_CONTACTS=1` shifts the hips by the lowest evaluated shoe point, or whole body during death, before curves are baked. Live standing/walking samples range from -0.8 mm to 6.2 mm relative to the entity's ground position. These measurements concern contact, not foot-slip quality or every terrain slope. The native review uses the original Rifle aim family and 0.1-second blends.

Separately, runtime motion slots now distinguish Common, Ranged and Melee for preparation, firing and recovery. Existing assets retain Common behavior. Exact variants fall back to Common and then Idle. Changing combat mode during a committed shot no longer changes its animation before that shot and recovery finish. The final 24 EditMode and 24 PlayMode tests passed, including a real-command, real-damage Ranged → Melee → Ranged WorldView test, muzzle placement, pause, pooling and the legacy rig lifecycle. Tested files matched the main workspace. These changes were tested after the native recording; its Common clips and zero melee shots do not establish authored melee quality.

The remaining visual work is concrete: complete and review the musket's close-combat attack/recovery, then unify the new British proportions with the other armies. A Laguna forward-stroke body candidate was exported with its original 43-bone skeleton, but it has no authored return and the hands cross near the end. It is not yet a complete bayonet animation. At the study 137 stage, the production catalog remained uninstalled; restricted source/derived animation binaries remained local. The deferred 400-person test was not run.

[Google Drive recording, screenshot and credits](https://drive.google.com/drive/folders/15gTxHdMGz92-kc6w9cnmFdomzg9TRfkU). The original video is `Builds/AssetResearch137/native-1/british-skirmish-review.mp4`; the smaller sharing copy preserves its resolution, duration and frame rate.

### Reproduce study 137

1. Reuse the disposable study 136 project and assets. Copy the current `BakeCombat136.cs`; run its `Run` method with `FRONTIER_GROUND_CONTACTS=1`, `FRONTIER_SHOULDER_CONTACT=1`, `FRONTIER_AIM_FAMILY=Rifle` and a fresh `FRONTIER_COMBAT_OUTPUT` directory.
2. Copy `BritishSkirmishReview137.cs` into `Assets/Review137` and `BuildSkirmishReview137.cs` into its `Editor` directory. Set `FRONTIER_SKIRMISH_APP` and run `BuildSkirmishReview137.Build` in Unity 6000.6.3f1. This prepares a separate scene and generates the British catalog only in that disposable project.
3. Sign and launch the local app at 1280×720 with a fresh `-reviewOutput` directory and isolated `-frontierDataDirectory`, `-frontierReportDirectory` and `-frontierReplayDirectory`. Require normal exit, 1,200 frames, the order/damage receipt and no `failure.txt`.
4. Encode and inspect the video as in study 136. `encode.swift` accepts an optional third argument for the target bit rate; the default remains 5,000,000. Keep the study 136 source notices with delivered media. Never copy restricted motion binaries into public Git.

## British melee and local game installation 138, 2026-11-11

The British unit now has three additional melee slots: preparation, long-gun forward strike and recovery. `BakeMusketMelee138.cs` retargets the Laguna `human_male_cast_two_handed_melee_4` body onto the British model, fixes the gun's orientation and 28 cm hand spacing, and fits both arms within their reach. The strike stops at 92% of the source before its deep final bow. Recovery reverses the selected segment over 0.45 seconds and then holds ready for the remaining cooldown; it is an adaptation, not an upstream bayonet recovery. `LAGUNA-MELEE138.json` and `LAGUNA-ATTRIBUTION.md` retain the source, changes and CC BY-SA notice.

The 40-second native run uses real commands, opponent AI, combat and WorldView. Three British soldiers shoot, close on a selected enemy, attack a building at melee range, disengage, shoot a new reinforcement and retreat. It records 3 melee damage events on the selected unit, 10 building hits, 5 ranged hits on the new reinforcement and 1 British death. All ranged/melee preparation, fire and recovery variants were observed without a missing-motion fallback. The first attempt failed its final ranged-target gate because the AI had already moved that target into contact; the accepted second run introduces the reinforcement after disengagement. No AI was disabled to obtain the result.

Melee building attacks keep their existing Siege damage category. A frozen optional Fire-mode field now tells animation, muzzle effects, audio and captions whether that particular attack was melee. It prevents an older event from borrowing a newer unit's weapon preference. Event copies preserve the field; the existing simulation event hash excludes the new presentation metadata so older event JSON still replays. The selected 34 EditMode and 31 PlayMode cases passed, covering real siege attacks, ranged/melee feedback, network event copies, replay, skin deformation, pooling and legacy units. The video is silent; audio routing is checked by the runtime tests.

After that encounter passed, `ExportBritishLocal138.cs` exported the catalog's 100 referenced asset/meta files, totaling 40,565,924 bytes. They were copied with their GUIDs into `Assets/LocalArt/British`, checked for collisions, and hash-checked again after Unity imported them. The main project's actual Resources lookup resolves only `coast/musketeer`; all nine motion slots loaded and played, while French musketeers and Ottoman janissaries retain their own existing models. The normal project scene also built successfully as `Builds/macOS/Frontier-Reckoning-138.app`, without the recording component. This establishes local integration; it is not a full-match or 400-person acceptance.

The local pack contains separately licensed Kevin source-derived clips, so `.gitignore` excludes it. A clean public checkout uses the existing fallback art unless a license holder installs the pack locally. The normal app embeds the assets as part of the game. [Google Drive video, close view and attribution](https://drive.google.com/drive/folders/1kbEsHF8Op8B-9FDSO7gRlgTIcPgAa-JB); `MELEE-REVIEW138.json` records the checks and exact media identity.

### Reproduce study 138 and install locally

1. Export the original Laguna forward-stroke skeleton/clip described in `LAGUNA-MELEE138.json`, and place it in the disposable project at `Assets/Review138/Motions/LagunaForwardStroke.fbx`. Reuse the verified study 137 British asset and sources. Copy the current `LagunaImport136.cs`, `BakeMusketMelee138.cs` and `ExportBritishLocal138.cs` into Editor directories.
2. Set `FRONTIER_MELEE_OUTPUT` to a fresh output folder and run `BakeMusketMelee138.Run`. Inspect the contact report and front/side keyframes before building. Its output is `Assets/Review138/Baked/BritishComplete.asset`.
3. Copy `BritishMeleeReview138.cs` and its Editor build helper into `Assets/Review138`. Set `FRONTIER_MELEE_APP` and run `BuildMeleeReview138.Build`. This reuses the study 137 Resources catalog path to avoid duplicate Resources names. Launch with isolated output/data/report/replay directories as in study 137; require the receipt's three damage categories, all melee states and no `failure.txt`.
4. Encode at the optional 1,800,000 bit rate and decode exact seconds 3, 9.3, 15.3, 28 and 35. Retain the original source attribution with the result.
5. Set `FRONTIER_LOCAL_ART_OUTPUT` to a fresh directory and run `ExportBritishLocal138.Run`. Verify every manifest hash and that none of its GUIDs collide with the destination project. With `Assets/LocalArt/` and `Assets/LocalArt.meta` ignored by Git, copy the exported `British` folder there; retain the model/motion attribution alongside it. Do not overwrite an existing local install blindly.
6. Copy the validation helper into the ignored `Assets/LocalArt/Editor` directory. In the main project, set `FRONTIER_EXPECTED_PROJECT` and `FRONTIER_LOCAL_ART_VALIDATION`, then run `ExportBritishLocal138.ValidateInstalled`. Build the normal game with `Frontier.Editor.BuildTools.BuildMac` and a fresh `FRONTIER_BUILD_PATH`. Never include the local asset pack in a public source commit.

### Visual work identified after study 138

At the study 138 stage, other armies still used the older style. Selection portraits and player-color markings were aligned with the British model in study 139 below. The user requires **free character assets only**; paid candidates from earlier research are no longer part of the implementation plan and no purchase was made. Free candidates must be checked from their actual packages for usable UVs, textures, anatomy and animation support before replacing an army. French and Ottoman uniforms need their own shapes and equipment; changing the British coat color is insufficient.

## British team colors and matching portraits 139, 2026-11-11

The HUD now passes the live WorldView catalog to EntityPortraits. A configured unit is sampled at one fixed Idle pose, baked into temporary meshes with the original UVs and textures, and rendered with stable portrait lighting. Catalog replacement releases the old cache; civilization/unit entries without a configured skin retain their existing models. Temporary meshes, materials and playback graphs are released without touching the imported source assets.

SkinnedUnitAsset.Create accepts an optional owner. SkinnedUnitAnimation applies owner color through per-material-slot property blocks only on opted-in surfaces, including pool reuse. SkinnedTeamLit wraps URP Lit surface initialization so the original normal maps, lighting and shadows remain in use. The common SkinnedTeamTint include replaces saturated yellow in an sRGB hue band of 50–80 degrees; red cloth, white braid and skin remain outside the mask. Only the local Jacket material opts in. Its cuffs, collar and small shoulder edges provide supplementary owner identification; this does not recolor the whole redcoat or make small trim sufficient on its own at distant zoom.

All 34 selected PlayMode cases passed: five portrait tests with actual pixels, three team-isolation/pooling tests and the existing skin, muzzle, WorldView and animation-lifecycle coverage. The first portrait fixture collapsed into a line because it keyed only the generic joint's x coordinate; adding the intended y/z bind values corrected the fixture. The mask fixture uses an explicit RGB yellow rather than assuming the engine's named Color.yellow equals RGB(1,1,0). Runtime code and strict pixel assertions were retained. Initial shader-import warnings did not recur as a supported-shader error: both resource shaders reported supported with no ShaderUtil messages, and native rendering and builds succeeded.

The 18-second native same-civilization encounter uses three British musketeers on each side, real AI, commands, navigation, ranged damage and retreat. It records 540 frames / 180 simulation steps, nine blue-team hits and six red-team hits, six configured models, an actual selected HUD portrait and unchanged shared source materials. The camera follows the visible encounter, then follows the controlled retreating squad; it does not track opponents through fog. The video is silent. This is a controlled presentation/combat check, not a full economic match or a crowd benchmark.

The normal main-project client builds as Builds/macOS/Frontier-Reckoning-139.app. The local pack retains all 100 referenced asset/meta files: only Jacket.mat changed from the verified 138 manifest; its final bytes match the accepted native review material. All nine configured motion slots still load and play. The restricted local source pack remains ignored by Git. [Google Drive media and credits](https://drive.google.com/drive/folders/1YQWKQ-gcpGtTuCSeYc_v0NjHylQi5DJL); TEAM-REVIEW139.json records the accepted media and checks.

### Reproduce study 139

1. Reuse the verified local study 138 assets and current presentation code. Copy BritishTeamReview139.cs into a disposable runtime directory and BuildTeamReview139.cs / ConfigureBritishTeam139.cs into an Editor directory alongside ExportBritishLocal138.cs.
2. Set FRONTIER_TEAM_JACKET to Assets/Review135/Materials/Jacket.mat, FRONTIER_TEAM_APP to a fresh output app, and run BuildTeamReview139.Build. This changes only the local Jacket material and creates an isolated review scene.
3. Launch the signed app with -reviewOutput and isolated data/report/replay paths, at 1280x720. Require BRITISH_TEAM139_PASS, the receipt checks and no failure.txt. Encode the original frames with encode.swift and decode representative timestamps with verify-video.swift.
4. In the main project, copy ConfigureBritishTeam139.cs into the ignored Assets/LocalArt/Editor directory. Set FRONTIER_TEAM_JACKET to Assets/LocalArt/British/Review135/Materials/Jacket.mat, FRONTIER_EXPECTED_PROJECT, FRONTIER_LOCAL_ART_VALIDATION and a fresh FRONTIER_BUILD_PATH. Run ConfigureBritishTeam139.BuildInstalled to configure the local material, validate the installed catalog and build the ordinary scene. The review component is not attached to that scene.
