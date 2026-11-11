# 151 法国建筑材质来源

法国住宅和城镇中心使用四组 Poly Haven 的 CC0 贴图。来源页面提供原作者、尺寸和下载入口。各图由供应商 1K JPEG 生成 512 × 512 的运行贴图，共 3,817,644 字节。[Poly Haven 授权](https://polyhaven.com/license)

| 运行名称 | 来源和作者 | 供应商尺寸 | 裁切后纹理周期 |
| --- | --- | ---: | ---: |
| Plaster | Amal Kumar，[Painted Plaster Wall](https://polyhaven.com/a/painted_plaster_wall) | 2 m 宽 | 2.00 × 2.00 m |
| Slate | Rob Tuytel，[Roof Slates 03](https://polyhaven.com/a/roof_slates_03) | 3 m 宽 | 3.00 × 2.73 m |
| Wood | Dimitrios Savva 摄影，Dario Barresi 处理，[Weathered Planks](https://polyhaven.com/a/weathered_planks) | 2 m 宽 | 2.00 × 2.00 m |
| Stone | Charlotte Baglioni，[Stone Tile Wall](https://polyhaven.com/a/stone_tile_wall) | 2 m 宽 | 2.00 × 1.67 m |

运行图位于 `Assets/Frontier/Resources/Architecture151`。灰度细节保留在 Albedo 中，统一中位亮度后可继续乘建筑自身配色。Normal 使用供应商的 OpenGL 切线法线，缩小后重新归一化，Unity 导入为线性法线贴图。Mask 采用线性采样，R 为 0 金属度，G 为环境遮蔽，A 为 1 减粗糙度。四种材质均开启重复和多级纹理采样。石板瓦原粗糙度为 1。

石板瓦去掉了顶部浅色屋脊，石块裁齐横向砂浆缝。贴图在 6 像素边缘内做平滑过渡，对边像素一致。材质按原图实物周期设置 UV，石板瓦在游戏中放大 35% 以便俯视时看清瓦排。瓦缝和石缝采用少量原遮蔽图加深，缩小后仍可辨认。

项目根目录运行 `python3 SourceAssets/ArchitectureReview151/prepare_surfaces.py` 可重建贴图。脚本需要 Pillow 与 NumPy，按 Poly Haven API 文件清单校验 16 张原图的大小和 MD5，随后记录原图及运行图的 SHA-256 到 `Builds/AssetResearch151/texture-manifest.json`。原图下载缓存留在 `Builds/AssetResearch151/SourceDownloads`。
