# 近卫军 146 着装主体

完整着装主体位于 `Builds/AssetResearch146/Clothing/JanissaryClothed146.blend`：红棕前开长外衣、内襟、软领、蓝绿腰带与宽裤、白色小腿包覆和红棕低鞋。帽与火枪由整合流程装配。衣服 7,916 三角，连同原头、双手和双眼为 14,214 三角。

造型依据是 Rijksmuseum 的 Vanmour 工作室《A Soldier of the Janissaries》（1700–1737，SK-A-2027），已实际查看本地完整参考图 `Builds/AssetResearch145/HistoricalReferences/rijksmuseum-SK-A-2027-partner-preview.jpg`。它用于约 1720 年游戏近卫步兵的造型设计，不作为全军统一战场制服的断言。参考来源与解释沿用 `SourceAssets/CharacterImportReview/145/JANISSARY-ART-BRIEF145.md`。

## 网格与绑定

- 新长衣用连续四边形衣片构造，肩袖共享臂孔边界；门襟、领口、袖口有实际厚度，前方衣摆开口保留步行空间
- 新衣几何没有使用法国短军服、肩穗、背包或原鞋；法国 `Jacket.001` 只提供临时碰撞体与已验证的肩袖蒙皮权重，碰撞体在输出前删除
- 外衣经过 14 帧离线重力松弛，领肩、腰口、袖口约束，实际内襟和宽裤作碰撞体；结果应用到网格，不保存 cloth modifier 或模拟缓存；长衣厚度固定沿法线 4.5 mm，关闭会在凹折处产生超长尖点的 even-offset
- 上身蒙皮从原 `Jacket.001` 的最近三角形做重心插值，每点最多四个骨骼影响；肩袖权重局部平滑，厚衣两层权重完全一致；长衣与宽裤使用一致的髋部过渡，膝下衣摆跟随小腿
- `GarmentUV` 保留布纹参数坐标，`AtlasUV146` 将全部新衣共同打包；头手眼原 `DiffuseUV`、材质、权重、法线和 67 骨架保持原样
- 带头手和骨架的 Blend 保存于原 A 姿势。渲染中的自然站立为检查姿势；走步、抬枪、装填、近战使用 `apply_unity_pose146.py` 读入的真实游戏动作关节姿态

## 材质与整合接口

新衣使用独立布、皮和小面积黄铜材质。每件网格材质槽、线性 baseColor、roughness、metallic、sheen 见 `Builds/AssetResearch146/Clothing/material-bindings.json`。程序布纹需要整合时烘焙到 `AtlasUV146`；原头手眼的五张贴图仍外链至既有 `Builds/AssetResearch141/French/LOD/textures/`，不复制、不重新打包。

检查图为 `neutral-front.png`、`neutral-side.png`、`neutral-back.png`、`walk.png`、`raised-arms.png`、`actual-reload.png`、`actual-melee.png`。`clothing-report.json` 记录网格和实际动作关节读回；`readback.json` 比较保存后重开时的原部件、骨架、UV、权重与材质绑定。角色已完成本轮衣服的正侧背与四个真实动作关键姿态审查，进入帽、枪、图集和正常地图的整合检查。`spike-inspection.json` 是关闭 even-offset 之前的局部尖点定位记录；交付读回以 `readback.json` 为准。

## 来源与许可

保留的脸、手、眼来自 **Andy Woodhead** 的 [French Infantry, Franco-Prussian War](https://sketchfab.com/3d-models/french-infantry-franco-prussian-war-b935801d58874c72a27a3bd371286811)，骨架来自同作者的 [Infantry rigged for UE4/5](https://sketchfab.com/3d-models/infantry-rigged-for-ue45-free-download-771050587ce248498178aee2c2f88f36)，两者均为 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)。修改说明：保留头手眼与骨架，新做近卫军衣服，并参照原上衣的蒙皮权重。馆藏参考图不进入游戏贴图，未使用付费资源。

实际动作关节样本来自项目既有的受限派生动画，只用于本地姿态检查；模型许可不扩大动画使用范围。

## 重现

使用 Blender 2 线程运行 `build_clothing146.py`，生成唯一可编辑 Blend 与检查图，再运行 `verify_clothing146.py` 重开读回。两个脚本均从项目路径读取原件，原件不写入。`inspect_base146.py` 记录初始骨骼世界坐标；其中未链接场景的法国衣服对象 bounds 是供体局部厘米坐标，不用于交付尺寸。

冻结文件 SHA-256：`894401c2e3465bcd86999c56354a6fb8c3c831167a085e01959a9a0ec6375bde`。保存后读回为 `TECHNICAL_PASS`，三份原部件状态与原骨架一致，原件 SHA 均未改变；长衣内外层最大间距为 0.004500056 m。
