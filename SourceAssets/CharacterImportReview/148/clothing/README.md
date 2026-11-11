# 法国早期步兵服装 148

交付文件是 `Builds/AssetResearch148/Clothing/FrenchEarlyClothed148.blend`，保留原 A 姿势与 67 骨架，供整合帽子、火枪、图集和前装动作。服装 11,504 三角，含原头、双手和眼睛共 17,802 三角。全部新网格使用 `FrenchEarly148_` 前缀。

灰白收腰及膝长衣、紫色宽翻袖、膝裤、浅色长绑腿和黑低鞋采用已实际查看的 NYPL **Flandre — Fusilier en 1750** 图版；背侧挂带、腰包与剑鞘的关系参考 **Touraine — Soldat en 1750**，颜色继续统一采用 Flandre。来源和图像保管见上级 `FRENCH-EARLY-BRIEF.md`。两张图版仅用于研究，不作为贴图。

长衣由连续四边形衣片构造，肩袖共享臂孔边界；袖口由袖子末端向外折回，紫色外层与袖子连续。前开衣摆和后部褶形随髋腿权重走动，毛呢厚度 3.5 mm。短裤、贴腿绑腿、低鞋与棕皮装备分别建模，避免把外衣和下装做成长袍。两条肩带贴合外衣曲面，并共享局部权重。

原 `Head_1`、`Hands_1`、`Eyeball1_1` 的几何、UV、法线、材质槽和权重保持；`root` 的 67 根骨骼、层级、rest/pose 与变换保持。没有加载或使用 1870 法国外衣几何。上衣只从已完成的 146 连续衣服读取数值蒙皮权重，再局部平滑；袖口和下装采用解剖分区权重。每点最多四个骨骼影响。源头手眼沿用 Andy Woodhead 的 CC BY 4.0 免费资产，完整出处沿用 145/146 许可记录。

`GarmentUV` 用于布纹，`AtlasUV148` 对全部新衣共同打包。程序材质可直接烘焙：灰白毛呢、紫色毛呢、浅色亚麻、棕皮、黑鞋皮和少量黄铜。`material-bindings.json` 给出各材质槽及颜色/粗糙度；原头手眼图像仍引用已有本地贴图，原图没有改写。

正侧背检查图为 `neutral-front.png`、`neutral-side.png`、`neutral-back.png`。`actual-walk.png`、`actual-raise.png`、`actual-reload.png`、`actual-melee.png` 使用 146 已测得的实际游戏动作关节矩阵；四个动作对应 Move/Common/0.25、PreparingAttack/Ranged/1、Reloading/Ranged/0.5、Fire/Melee/0.5。中性站姿为检查摆姿，保存的 Blend 仍是 A 姿势。检查图中的镜头、灯光与地面不进入交付 Blend。

重现先运行 `build_clothing148.py`，再用独立 Blender 进程运行 `verify_clothing148.py`。使用 `/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python <script>`。前者生成唯一可编辑 Blend 和 7 张检查图，后者重开保存文件，比较原部件与骨架，检查三角数、UV、权重、拓扑和贴图引用，写入 `readback.json`、`material-bindings.json`。没有启动 Unity、复制 Library、改动生产资产或写入供体文件。
