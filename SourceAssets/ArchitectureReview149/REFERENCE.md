# 城镇建筑后续美术参考

2026-11-11 只读研究。149 当前优先完成法国村民与劳动动作；本页建筑候选尚未下载或接入。

## 当前入口与可见差距

现有建筑并非只有基础几何：`Assets/Frontier/Presentation/DetailedArchitecture.cs` 已按文明和时代生成屋顶、门窗、烟囱、檐口与院落，`ArchitecturalGeometry` 合并网格，`ArchitectureModel` 保留施工阶段。法国 house/town 已采用灰蓝屋顶、浅墙面和独立饰边；不宜推倒重建这些结构与玩法接口。

主要可改善项是 `ArchitecturalMaterials.cs`：目前用 256² 程序颜色/法线生成砖、石板、灰泥、木料，共享纹理后乘文明颜色，粗糙度为每种材质常数。后续可先做 house + town 一组的灰泥、灰蓝石板、旧木材质研究，统一真实尺度、粗糙度层次与屋檐阴影，再用普通 RTS 镜头比较。

## 官方参考

[AoE3 DE 技术访谈](https://www.ageofempires.com/news/interview-joss-ellis/)介绍重建模型与纹理、PBR、SSAO、TAA、地表混合和破坏系统。文章中的[瑞典城镇原图](https://static.ageofempires.com/aoe/wp-content/uploads/2020/10/aoe3de-swedes-1080x608.png)已实际查看：屋顶是远距主要色块，檐下与门窗具有明显明暗分层，地基附近的裸土和路径将建筑连成聚落。这些是本轮看图判断，不把瑞典建筑直接称为法国建筑。

适用方向：保留项目法国建筑的体量与轮廓，使用独立免费材质提升表面，再加强建筑与地表的接合。官方图片只用于观察，不进入模型、贴图或成品包。

## 已核对的免费候选

| 部位 | 来源与选择理由 | 页面可选内容 |
| --- | --- | --- |
| 灰泥墙 | [Poly Haven — Painted Plaster Wall](https://polyhaven.com/a/painted_plaster_wall)，Amal Kumar；轻度褪色、磨损与斑驳，页面标示 2 m 宽 | 可选 1K；Diffuse、Normal (GL)、Rough、AO，优先下载需要的单张图 |
| 灰蓝石板屋顶 | [ambientCG — Roofing Tiles 002](https://ambientcg.com/view?id=RoofingTiles002)，页面标示圆端 slate、程序制作 | 1K JPG 包 7 MB、1K PNG 包 16 MB；只取所需颜色、OpenGL 法线及粗糙度，圆端排片需在房顶实景中选型 |
| 旧木门、百叶窗与少量梁柱 | [Poly Haven — Weathered Planks](https://polyhaven.com/a/weathered_planks)，Dario Barresi / Dimitrios Savva；暗棕木板、旧钉孔与磨损木纹，页面标示 2 m 宽 | 可选 1K；Diffuse、Normal (GL)、Rough、AO；不能把整片木板缝直接铺到细梁上 |

[Poly Haven 许可](https://polyhaven.com/license)与[ambientCG 许可](https://docs.ambientcg.com/license/)均已核对为 CC0；可修改、用于商业项目和随项目分发，仍建议保存来源及作者记录。上述公开资源页提供直接下载，无须购买或注册。本轮只保存来源研究，没有下载完整材质包，也没有修改运行时代码。

后续接受标准是一组普通地图建筑前后对照：相同镜头、光照、时代与文明，检查远距屋顶/墙面的区分、近距纹理尺度、施工分层和选中轮廓；先证明这组明显改善，再扩展到其他建筑。
