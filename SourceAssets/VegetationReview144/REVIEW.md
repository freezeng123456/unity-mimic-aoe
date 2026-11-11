# 144 针叶树：Fir Sapling Medium C / 作者 LOD1

采用 Poly Haven 的 **Fir Sapling Medium C_LOD1** 替换普通地图中 `id % 3 == 2` 的旧针叶外观。成品为 **11,074 三角面、两组共享网格、七张原始 1K 贴图**；保持自然比例，目标高度 5.1 m ± 5%。142 阔叶和 Sahel 相思树的选择保持原样，资源数量、位置、导航和模拟规则没有变化。

官方来源：[Fir Sapling Medium](https://polyhaven.com/a/fir_sapling_medium)，作者 Rico Cilliers（建模）、Rob Tuytel（摄影）。资产为免费 **CC0-1.0**，允许商用、修改和再分发，不需购买或付费；依据 [Poly Haven 许可页](https://polyhaven.com/license) 和 [CC0 法律文本](https://creativecommons.org/publicdomain/zero/1.0/legalcode)。本次只下载这一套原始 Blend 包及其九张配套图，63,059,221 bytes。逐文件官方 URL、MD5、SHA256 和体积见 `Builds/AssetResearch144/Pine/source-files.json`。

选择过程只比较同包作者变体。A_LOD1 / A_LOD2 分别为 19,016 / 14,752 三角面，两者针叶覆盖接近，A 的疏松冠层远看偏稀；C_LOD1 的冠层更集中，选为本轮实景对照资源。所有离线图使用同样光照、曝光、两个相机和统一显示高度；没有加粗、复制针叶或重新拼树。四张 A 对照与两张 C 对照保存在 `Builds/AssetResearch144/Pine/author-*.png`；其中 **author-c-lod1-front.png / author-c-lod1-rts.png** 对应最终形状。离线图使用作者材质；URP 材质的实景效果由 root 的固定相机森林前后对照验收。

| 项目 | 最终数据 |
| --- | --- |
| 源对象 | `fir_sapling_medium_c_LOD1` |
| 针叶节点、mesh | `Conifer144_Needles_LOD1`：5,484 tri / 6,671 源顶点 |
| 木质节点、mesh | `Conifer144_Wood_LOD1`：5,590 tri / 3,128 源顶点 |
| FBX 读回总数 | 11,074 tri / 9,799 顶点；Unity 可因法线、UV 接缝拆分顶点 |
| 原始尺寸 | Blender X/Y/Z = 4.31772 / 4.04663 / 5.93910 m；Z 为高度 |
| 真实顶点水平半径 | 2.451312 m；统一缩放至最高 5.355 m 时为 2.210230 m |
| 导出轴向 | FBX Y up、−Z forward，单位米；导入尊重 FBX 文件单位 |
| 固定 variation | `unchecked((uint)id * 2654435761u)` 决定 yaw 与 ±5% 等比缩放 |
| 场景标记 | `Authored conifer 144`、`Trunk`、`Crown`、`Layered evergreen silhouette` |

源 LOD 直接使用作者网格，没有减面、重建叶卡或修改原图片。原 `UVMap` 是 CORNER 域的 FLOAT_VECTOR 属性，源文件没有普通 UV layer。导出逐角提升到 UV0，并按原材质节点只应用一次映射尺度：针叶 `(1,1)`，主枝干 `(1.2,0.1)`，枯枝 `(0.8,0.8)`。针叶和木质按材质分组，木质两组共用同一套树皮原图；网格只平移到树根落地，保持原顶点、面、分叉和法线。记录见 `source-uv-materials.json`、`export-report.json`、`fbx-readback.json`。

运行路径 `Assets/Frontier/Resources/Environment144/`：

- `FirSapling144.fbx`：上述两组网格
- `NeedleAlbedo/Normal/Roughness/Coverage.png`：作者 twig diffuse、OpenGL normal、roughness、独立 alpha 原图
- `WoodAlbedo/Normal/Roughness.png`：作者 branches 原图
- `Needles.mat`、`Wood.mat`、`Conifer144.shader`

所有贴图均为 1024 × 1024，运行副本和源图 SHA256 一致。`Frontier/Conifer144` 基于现有 Foliage142 光照路径，额外读取原独立 alpha 的红通道；使用该覆盖值替代 diffuse alpha，避免重复相乘变薄。ForwardLit、ShadowCaster、DepthOnly、DepthNormals 共用同一个 cutout 函数。针叶 cutoff 0.35、双面，木材不裁剪且背面剔除；原色 Hue 0.5 / Saturation 1 / Value 1，原 normal 与 roughness 直接绑定。针叶薄层透光系数为 0.25，镜面水平沿用源针叶 0.02238806 / 主枝干 0.02338308；木质枯枝与主枝干合并为共享树皮材质。材质参数和原图绑定见 `runtime-map-bindings.json`、导入器和 `.mat`。

`AuthoredConifers144` 只创建实例 GameObject，复用 Resources 网格/材质，不添加 Collider 或 ProceduralMeshLifetime。`DetailedEnvironment.cs` 只有一行新增入口，源资产未安装时仍可走已有资源外观。

root 将 `ImportConifers144.cs` 放入 warm 项目 `Assets/Review144/Editor/` 并执行 **ImportConifers144.Run**。该方法配置模型和 1K 纹理，校验 shader、独立覆盖图、两材质角色、UV/normal/tangent、11,074 三角面与 5.939 m 源高度。运行代码与导入器静态 C# 编译通过；Blender 5.2.1 LTS FBX 读回确认有限 UV/normal/tangent、无退化三角。本文不写入 Unity 结果，root 的 native-before/native-after 和测试回执单独保存。

最终 FBX SHA256：`6530bce4eb51fd894f55a925e4d4fade2bbd6dbb1eaa3e2e3ed3bc45a2f2b431`。

重建命令（项目根目录，所有 Blender 运行限定 2 线程）：

```sh
python3 SourceAssets/VegetationReview144/download_source.py
/Applications/Blender.app/Contents/MacOS/Blender --background --disable-autoexec -t 2 --python-exit-code 1 --python SourceAssets/VegetationReview144/export_conifer.py
python3 SourceAssets/VegetationReview144/install_source_maps.py
/Applications/Blender.app/Contents/MacOS/Blender --background --disable-autoexec -t 2 --python-exit-code 1 --python SourceAssets/VegetationReview144/verify_fbx.py
/Applications/Blender.app/Contents/MacOS/Blender --background --disable-autoexec -t 2 --python-exit-code 1 --python SourceAssets/VegetationReview144/render_review.py -- 1 c
```

原 A 对照可用 `export_conifer.py -- a` 后分别 `render_review.py -- 1 a`、`-- 2 a` 重建。保留一套原包、一份最终派生 Blend、运行 FBX/原图、六张对照和小型诊断记录；可替代的 A/C review Blend 已清理。SHA256 清单和本轮目录总大小见 `derived-files.json`。
