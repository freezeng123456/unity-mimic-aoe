# Barbarossa 原包审查 144

**原人脸、纹理和 UV 通过；左手扶刀处与腰部衣服相连，暂不用于运行角色。** 这个模型保留为奥斯曼军官/探险者候选，后续需拆开接触处、补齐隐藏表面并重拓扑，再做 LOD 和绑定。本轮没有修改生产角色、自动绑定或生成 LOD。

来源为 [monomerr 的 Barbarossa](https://sketchfab.com/3d-models/barbarossa-90c4a3527fc540f7b45bf40a21df1438)，作者采用 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) 并在说明中标注 Meshy 生成来源。使用派生资产时须保留作者、原链接、许可和修改说明。它不是高帽近卫军，不以该身份替代 Janissary。

2026-11-11 通过已登录的官方页面取得完整原始包；ZIP CRC 检查通过。原包与展开原件保留本地，不加入公开源码。

| 原件 | 字节 | SHA-256 |
| --- | ---: | --- |
| `barbarossa-original.zip` | 40,343,627 | `6d97c337e6c4fcdcdc124b13a7456585894fd1dfff1763eac5a2f8242cc8ff2f` |
| `original/source/model.glb` | 28,410,444 | `4e55ddc98b458536cfbf60e0ffa050b1f15615de33d4d65f41730241e870873b` |

实际导入为 1 个网格、677,781 三角。2,033,343 个 UV 循环全部有限，退化 UV 三角为 0（UV 双倍面积阈值 `1e-12`）；GLB 内三张 2048×2048 原纹理解码正常，并连接到原材质。原 ZIP 另有四张 JPEG，未覆盖或重制。角色没有骨骼、顶点权重或动作。

原纹理前、侧、后三张 768×768 图可见正常眼鼻口、胡须、缠头、衣服花纹和左右手。渲染只配置中性灯光与相机，没有替换贴图、改材质或修改原几何。这些是静态原包检查图，不是游戏截图或动作验收。

连通检查先保留原始索引，再仅在分析数组中按 `1e-6` 世界单位归并重合位置。原索引的 602 块主要来自 UV 缝；归并后得到 338,854 个位置和 1 个连通体，不能把 602 块当作可直接拆用的零件。为排除正常肩部/腋下连接，进一步只保留 `-.08 ≤ z ≤ .24` 的下部区域：左手和刀柄采样点仍经网格连到躯干。右侧下垂前臂在 `.32/.28/.24/.18` 四个高度截面均与躯干分离。实际采样位置、吸附距离和分量编号保存在 `source-audit.json`，最终右前臂点位于可见前臂，距离查询点约 6.4 mm。

这意味着左手不能直接交给自由挥刀、双手持枪动画；需要先分离手/刀/衣服接触处并补面。右臂没有同样的下部连接问题。修复之后再生成 18–22k 三角 LOD，检查脸部轮廓和原 UV/贴图，最后绑定和验证动作；当前不继续做局部修补。

本地证据根目录为 `Builds/AssetResearch144/Barbarossa/`：

- `download-manifest.json`：来源和原包/原件哈希
- `Audit/source-audit.json`：几何、UV、贴图、骨骼、连通与切片数据
- `Audit/front.png`、`side.png`、`back.png`：原材质三视图
- `Audit/visual-review.json`、`manifest-sha256.json`：表观结论及证据校验
- `audit-blender.log`、`audit-contact-final.log`：Blender 执行记录

最小复现工具为 [inspect_ottoman144.py](inspect_ottoman144.py)，使用 Blender 5.2.1、CPU 两线程和 `--disable-autoexec`。新增审查输出约 1.9 MiB，未保存重复 `.blend`；源 GLB 结束时重新计算 SHA，保持原样。
