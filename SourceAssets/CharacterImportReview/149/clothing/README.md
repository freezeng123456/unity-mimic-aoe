# 149 法国森林猎人 / 劳动村民衣帽鞋

`Builds/AssetResearch149/Clothing/CoureurClothed149.blend` 是本轮可整合的完整着装人物：浅亚麻宽袖衬衣、深蓝灰短无袖马甲、棕灰膝裤与布绑腿、软皮鞋、暗红侧塌羊毛便帽、布腰带和腰侧小袋。所有衣帽鞋均为新制几何，不是 148 军服改色。新服装 11,660 三角面，连同原头、手、眼共 17,958 三角面。

## 参考观察与设计

[Francis Back 2004 服装研究](https://www.erudit.org/fr/revues/cd/2004-n76-cd1046045/7299ac.pdf)讨论了流行的全皮衣、流苏与皮帽形象和历史服饰之间的差异，涉及亚麻、羊毛、便帽、腰带与布绑腿。文章正文已通过搜索索引中的 PDF 文本读取；出版站的 PDF 图页访问被 Anubis 阻挡。本轮实际看的 Francis Back 图像来自 [CND / Marguerite-Bourgeoys 档案](https://www.archivesvirtuelles-cnd.org/en/archives-gallery/young-coureur-des-bois-wood-runner-0)：宽松浅色衬衣、饱满长袖、红腰带、布腿套和软鞋是本次衣料体积的依据。

[C. W. Jefferys 的 1942 年插画](https://www.cwjefferys.ca/coureur-de-bois-men-of-the-carignan-salieres-regiment?mid=0)通过 [Alloprof 的教育转载](https://www.alloprof.qc.ca/en/students/vl/history/the-fur-trade-after-1663-h1560)实际查看：长须人物穿流苏皮衣、皮腿套并戴皮帽。它是二十世纪历史题材作品，也是 Back 文中讨论的形象，未用作服装构造图。图片、网址、观察和本地 SHA 见 [reference-manifest.json](reference-manifest.json)。

本角色为法国森林猎人及劳动村民的游戏改编。原人物胡须保留，短马甲、膝裤与暗红便帽按游戏辨识度组合，不宣称严格重建某一年代的统一装束。参考图片只用于观察，不进入纹理；没有军服大翻袖、三角帽、高帽或军用斜跨弹带。

## 网格、材质与蒙皮接口

- 所有新网格及材质前缀为 `Coureur149_`，保留 `GarmentUV` 程序布纹坐标与共同打包的 `AtlasUV149`，可直接接根流程的 149 图集烘焙
- 衬衣衣身与袖子为一个连续网格，袖口窄、上臂宽松；马甲采用对应的躯干顶点和相同权重，向外留 18 mm 布料空间，修正抬臂和弯腰时的肩背穿插；固定厚度不使用 Solidify even offset
- 上身数值权重来自 146 已验证蒙皮场并局部平滑，原供体衣服几何不保留；腿部与帽子使用新绑定，每点最多四个归一化权重；帽子及帽边为 `head` 单权重
- 原 `Head_1`、`Hands_1`、`Eyeball1_1`、`root` 67 骨架、原 UV / 法线 / 贴图 / 材质和权重保持不变；Blend 保存在原 A 姿势，材质槽见 `Builds/AssetResearch149/Clothing/material-bindings.json`
- 原头手眼五张贴图继续通过相对路径引用既有本地 141 贴图目录；工程导出后由整合流程收集运行所需图片

## 保存重开与动作检查

`readback.json` 为 `TECHNICAL_PASS`：三个原部件状态、材质和完整骨架与 145 基底一致；新衣权重无空点、每点不超过四骨，UV 有限且在 0–1 内，无多重面共用边或孤立边；连续衬衣保持一个连通部件。基底 SHA 保持 `79db819bfd3ae274461fcde3d4062a47931ef5651c92e49280536f84d06a4742`。

`all-labor-pose-checks.json` 对 `Builds/AssetResearch149/Motion/target-source-poses.json` 中 30 个真实目标骨架姿态逐个应用，全部为有限且合理范围的变形网格，关节转换最大位置误差约 0.00000506 m。`pose-checks.json` 记录四张实际渲染采用的动作和相位：CMU 80_71 砍木 0.10、80_05 挖土 0.55、80_07 挂画动作中的抬臂段 0.25，以及 Laguna 采集 0.40。

检查图在本地 Clothing 目录：`neutral-front.png`、`neutral-side.png`、`neutral-back.png`、`actual-chop-raised.png`、`actual-dig.png`、`actual-hammer.png`、`actual-gather-bend.png`。自然站立是展示姿势，四张劳动图是实际导出的骨骼变换。劳动采集源姿态的整体脚高由整合流程处理根高，衣服检查不改变腿长。游戏动作切片、工具握持、落地与运行验收由根流程完成。

冻结 Blend SHA-256：`c4e7aaa2af7f6eb669a2d3dacdc1e54159f39afbf5f06cbeca8efa9674022c73`。

## 来源与重现

头、手、眼继续来自 Andy Woodhead 的 [French Infantry, Franco-Prussian War](https://sketchfab.com/3d-models/french-infantry-franco-prussian-war-b935801d58874c72a27a3bd371286811)，骨架来自同作者的 [Infantry rigged for UE4/5](https://sketchfab.com/3d-models/infantry-rigged-for-ue45-free-download-771050587ce248498178aee2c2f88f36)，沿用 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) 与 [145 部件记录](../../145/JANISSARY-BASE145.json)、[146 来源说明](../../146/clothing/README.md)。本轮新增衣帽鞋的几何、UV、程序材质由项目脚本制作，没有新增采购，也没有使用第三方帽鞋模型。CMU 与 Laguna 动作继续由各自动作来源记录管理，动作本体及骨矩阵样本保存在本地忽略目录。

依次用 Blender 两线程运行 `build_clothing149.py`、`verify_clothing149.py`、`verify_pose149.py`、`render_clothing149.py`。这些脚本只写 149 Clothing，读取既有基底与动作样本；不运行 Unity，不修改 145–148 原件。
