# 近卫军 145：约 1720 年造型与建模基底

可直接进入衣服建模：沿用 Andy Woodhead 模型的脸、双手、眼球和现有 67 骨架，新做近卫军长外衣、宽袖、腰带、宽裤和低鞋。高帽已有本轮取得原件并处理的独立配件，不必继续搜完整人物。

年代选约 1720 年，以 Rijksmuseum 的 Vanmour 工作室《A Soldier of the Janissaries》（1700–1737，SK-A-2027）为整身主参考。该图与 Pera Museum 的同期服饰肖像属于身份服饰资料；本次据此设计游戏近卫步兵，不将其说成全军统一战场着装。

## 应制作的可见轮廓

| 部位 | 本轮制作要求 |
| --- | --- |
| 高帽 | 白色毡帽、竖直冠形和明显后垂布，额前独立细直饰。保留布体与金属饰件的材质区别；不用钢盔、羽毛冠或满面金饰 |
| 外衣 | 红棕／砖红长衣，肩胸较贴合、腰部收束，腰以下向外展开；前方两片长衣摆延至踝部附近，开口露出裤与小腿。袖口有真实宽度与厚度，不能只改法国短军服的颜色 |
| 腰部 | 按主图保留清楚的蓝绿腰部束带和小金属扣；衣摆、腰带、内层之间有层次。腰带宽度是建模取舍，不宣称历史制式尺寸 |
| 裤与鞋 | 主图是深蓝绿宽裤，白色部分覆盖小腿，红棕低鞋。裤部应有松量，鞋头适度收尖；不做白色紧身长裤、欧洲高靴或夸张上卷鞋尖 |
| 火枪 | 选择长木托、钢制长管的 miquelet 燧发形式，整体约 1.5 m 可作初始尺寸。需要独立枪械制作；法国 Chassepot 的后膛枪机和装填动作不能直接当此时代装备 |

这些颜色来自实际查看主图，不是对历史染料的测量。材质应保持布、皮、木、金属的区别；阵营识别另用小面积标记，不覆盖整个历史配色。

## 五个关键馆藏依据

1. [Rijksmuseum，SK-A-2027](https://www.rijksmuseum.nl/en/collection/object/A-Soldier-of-the-Janissaries--89564f3644da795142e0b5aa6c61e503)：1700–1737，提供整身轮廓与上述配色；本轮已查看馆方在 Google Arts & Culture 发布的完整图。图像标为公共领域。
2. [LACMA，M.2002.1.27](https://collections.lacma.org/object/114817)：17 世纪帽饰，25.55 × 9.52 cm；馆方说明毡帽与额前饰件的关系，并指出此华丽银鎏金例可能属于军官。普通步兵采用简朴饰件，不能把这一件满雕装饰照搬成全员冠帽。
3. [Pera Museum，《Portraits from the Empire》，印刷页 76](https://www.peramuseum.org/Images/pdf/digital-publications/potraits-from-the-empire.pdf)：Vanmour（?），1704（?），馆方明确称画中为 ceremonial costume，限定服饰肖像的使用范围。
4. [The Met，36.25.2167](https://www.metmuseum.org/art/collection/search/30608)：18 世纪土耳其 miquelet rifle，长 149.9 cm，支持枪型与长度级别；该条目没有照片，不能据此声称已复原枪托细节。
5. [The Met，36.25.2164](https://www.metmuseum.org/art/collection/search/30605)：馆方说明奥斯曼军队在 17 世纪末转用 miquelet 燧发机构。此件实物为 1784–85 年海军统帅用枪，只取机构沿革说明，不照搬其晚期豪华装饰。

两张实际查看的参考图保存在 [HistoricalReferences](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/Builds/AssetResearch145/HistoricalReferences/)。LACMA 照片标注 © Museum Associates/LACMA，仅保留作本地研究，不用作游戏贴图。精确 URL、文件哈希与路径见同目录 `reference-manifest.json`。

## 可立即使用的本地基底

已抽取可直接建衣的 [JanissaryBase145.blend](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend)，417,313 bytes，仅保留下表三部分和 `root` 骨架。来源 [FrenchCandidate141.blend](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/Builds/AssetResearch141/French/Bound/FrenchCandidate141.blend) 是完整着装人体，脸部原渲染正常；身体不是单独的裸模。

| 可保留部分 | 原对象名 | 当前三角数 | 处理 |
| --- | --- | ---: | --- |
| 脸与头 | `Head_1` | 3,400 | 保留原 `DiffuseUV`、头部贴图与权重 |
| 双手 | `Hands_1` | 2,598 | 保留左右独立手部几何、原 UV 与指骨权重 |
| 双眼 | `Eyeball1_1` | 300 | 保留原 UV、材质与头骨绑定 |

骨架为 Andy Woodhead 英国模型供体 `root`，67 骨、UE4 风格命名；包含 `pelvis`、`spine_01/02/03`、双侧肩／上臂／前臂／手／指骨及腿脚。精确供体是 [British_A_LOD0_18k.fbx](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/Builds/AssetResearch135/BritishLOD/British_A_LOD0_18k.fbx)。法国绑定报告确认这些部件 UV 未改变；绑定 FBX 导出没有烘焙动画。

抽取脚本 [extract_janissary_base145.py](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/SourceAssets/CharacterImportReview/145/extract_janissary_base145.py) 使用 Blender 2 线程运行，并保存后重开检查。6,298 三角、3 mesh、3 材质；5 张贴图外链至已有 `Builds/AssetResearch141/French/LOD/textures/`，与源 Blend 内嵌数据逐字节一致，需保留该纹理目录。几何、UV、corner normals、权重、变换与骨架 rest/pose 数据哈希一致，源文件 SHA 不变。来源中的头对象实际名为 `Head_1.001`、mesh 名为 `Head_1`，输出仅统一对象名为 `Head_1`。无动画、无打包图片、无悬空无关对象；头颈与完整双手之间故意留空，不制作裸体，也不作完成角色展示。审计见 [extraction-audit.json](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/Builds/AssetResearch145/JanissaryBase/extraction-audit.json)。

重现命令：

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python /Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/SourceAssets/CharacterImportReview/145/extract_janissary_base145.py
```

法国原服装的 `Jacket`、`Trousers_1` 可作贴身体积与权重参照，随后移除其可见军服轮廓；`Cap`、`Epps_04`、背包、毯卷、胸带与旧鞋不进入近卫军成品。新长衣和裤必须建独立几何、展开新 UV，不能把新 UV 硬贴到法国原衣 atlas。先检查宽袖抬枪和长衣摆行走开合，再做褶皱细节。

法国人体与英国供体的官方模型 API 本轮均返回 **CC BY 4.0**，作者 **Andy Woodhead**。许可允许修改和商业使用，交付保留两条来源、作者、许可链接及修改说明即可；[法国来源](https://sketchfab.com/3d-models/french-infantry-franco-prussian-war-b935801d58874c72a27a3bd371286811)、[骨架供体来源](https://sketchfab.com/3d-models/infantry-rigged-for-ue45-free-download-771050587ce248498178aee2c2f88f36)、[许可原文](https://creativecommons.org/licenses/by/4.0/)。Kevin 派生战斗动画仍沿现有本地使用边界管理，不能将模型许可扩展到动画。

现有 Rocketbox `Military_Male_01` 也有原 UV、贴图和 `Bip01` 80 骨，MIT 许可，但它是现代着装人体，未发现已审查的独立裸身基底；没有必要为此重新适配。Barbarossa 与 141 的退化 UV 候选均不作为本次人体基底。

## 已有高帽与下一步

帽作者 **icould**，[Janissary Helmet](https://sketchfab.com/3d-models/janissary-helmet-ec44541da0154e9ab3291e9810d40a96)，CC BY 4.0。本轮实际原件 `turenian börk2.fbx` 为 30,851 三角、无贴图；已处理的 [JanissaryBork145.blend](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/Builds/AssetResearch145/JanissaryHat/Prepared/JanissaryBork145.blend) 为 4,935 三角，具有效 UV、白色毡布和简朴黄铜材质及三张贴图。它仍是独立配件原型，尚未成为整兵或通过动作验收。

下一步在已抽取基底上围绕主图建真实外衣和下装，装配现有帽子，再检查袖口、腰部、膝与长衣摆的变形。本轮不需要继续搜索或下载完整角色。
