Environment 140 uses three Poly Haven assets under **CC0 1.0**. Download and license fees: **0**. The [official license](https://polyhaven.com/license) permits modification, commercial use and redistribution; attribution is optional. [CC0 legal text](https://creativecommons.org/publicdomain/zero/1.0/legalcode).

| Asset | Author | Imported use |
| --- | --- | --- |
| [Aerial Grass Rock](https://polyhaven.com/a/aerial_grass_rock) | Rob Tuytel | `GrassAlbedo.jpg`, `GrassNormal.jpg` |
| [Grass Path 2](https://polyhaven.com/a/grass_path_2) | Rob Tuytel | `SoilAlbedo.jpg`, `SoilNormal.jpg` |
| [Rock Moss Set 01](https://polyhaven.com/a/rock_moss_set_01) | Kless Gyzen | Two rock meshes, `RockAlbedo.jpg`, `RockNormal.jpg` |

All six adopted maps are **1024 × 1024 JPGs**, copied byte-for-byte into `Assets/Frontier/Resources/Environment140/`. Albedo imports use sRGB. Grass/soil normals retain linear RGB data for the terrain shader; the rock normal uses Unity's NormalMap importer. Imports enable mipmaps, repeat wrapping, trilinear filtering, anisotropy 4 and high-quality texture compression.

The [rock export script](export_rocks.py) selects two existing meshes, bakes their source transforms, applies collapse decimation and triangulation, and exports a Y-up FBX with one retained UV layer per mesh:

| Source object | Source triangles | Exported mesh | Exported triangles | Blender vertices |
| --- | ---: | --- | ---: | ---: |
| `rock_moss_set_01_rock03` | 5,000 | `RockA_Low` | 2,000 | 1,000 |
| `rock_moss_set_01_rock04` | 10,589 | `RockB_Low` | 1,999 | 1,006 |

Unity imports the meshes as readable, preserves imported normals and calculates MikkTSpace tangents. Runtime clones retain UVs, rotate normals/tangents with the mesh, and fit uniformly inside the existing navigation footprint. Both variants share one material. Terrain surfaces use world-space photographic sampling and preserve the existing bank layer weights; no terrain heights, navigation or shoreline geometry are changed by these assets. Import settings are recorded in [ImportEnvironment140.cs](ImportEnvironment140.cs).

Source file sizes and SHA-256 hashes were checked against the downloaded bytes on **2026-11-11**. Each filename below links directly to the official download. The complete acquisition manifest is [source-files.json](../../Builds/AssetResearch140/source-files.json).

| Official source file | Bytes | SHA-256 |
| --- | ---: | --- |
| [aerial_grass_rock_diff_1k.jpg](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/aerial_grass_rock/aerial_grass_rock_diff_1k.jpg) | 666655 | `57b8041bfe0d0f01430e4dbaad45e7ddddf0a9fc97317f90dbc51f7b0d9e1b5d` |
| [aerial_grass_rock_nor_gl_1k.jpg](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/aerial_grass_rock/aerial_grass_rock_nor_gl_1k.jpg) | 904956 | `1aa3e23bff453f152e089b9f83aa36b4901651e019f7e2ca01d5331a9bbbda78` |
| [grass_path_2_diff_1k.jpg](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/grass_path_2/grass_path_2_diff_1k.jpg) | 716010 | `7f30b163739435c11f500f3818c7bb4922bab5f2734cc9ba6dd36817f0c9a8ab` |
| [grass_path_2_nor_gl_1k.jpg](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/grass_path_2/grass_path_2_nor_gl_1k.jpg) | 831959 | `4f6e911619d4c79a6bc340a64eac1e5fcbae8e54ea2674ed1892f6a9a1dfb5fa` |
| [rock_moss_set_01_diff_1k.jpg](https://dl.polyhaven.org/file/ph-assets/Models/jpg/1k/rock_moss_set_01/rock_moss_set_01_diff_1k.jpg) | 168099 | `40cea65d8aa4ee73a93b04af19963834d061eee9779c3fc2c1cba76eef812ccc` |
| [rock_moss_set_01_nor_gl_1k.jpg](https://dl.polyhaven.org/file/ph-assets/Models/jpg/1k/rock_moss_set_01/rock_moss_set_01_nor_gl_1k.jpg) | 209975 | `eb4aad3f207f1dc5b624d74ae240372171626a66912bd71adf7bd3e518181d6e` |
| [rock_moss_set_01_1k.fbx](https://dl.polyhaven.org/file/ph-assets/Models/fbx/1k/rock_moss_set_01/rock_moss_set_01_1k.fbx) | 2652988 | `8fa2a2666ecc4591f59e1d45db05d86857115b55492c8522917f3de5e650e6f9` |

Derived [RockMossLODs.fbx](../../Assets/Frontier/Resources/Environment140/RockMossLODs.fbx): **164236 bytes**, SHA-256 `af5db05b6e3bad4bdb8ed6640f4711d5efc353a18d3a4d5aa8833ccc987551c4`. Export counts are recorded in [rock-export.json](../../Builds/AssetResearch140/rock-export.json).
