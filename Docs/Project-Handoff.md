# 项目交接

这是 Unity 即时战略游戏源码项目。GitHub 的 `main` 已合入 `codex/land-rts-completion` 开发分支；项目仍是开发候选，不是经过完整发布验收的商业成品。

## 下载和运行

1. 克隆仓库，用 Unity Hub 打开项目目录，选择 Unity **6000.6.3f1**。
2. 打开 `Assets/Frontier/Scenes/FrontierSkirmish.unity` 并在编辑器运行；源码和项目设置在仓库中，Unity 包管理器可能需要网络获取依赖。
3. `Builds/`、`Library/`、`Logs/` 和用户设置不纳入 Git。当前普通客户端为 176，可用 175 回退。较早版本可从对应 ZIP 恢复。 [176 客户端与验收](Content-176.md)

2026-11-12 精简后，项目占用由 14.74 GiB 降至 13.23 GiB。147–149 的已解压应用已删除，每版 ZIP 都实际解包并核对文件哈希和应用签名。需要旧版时，到对应的 `Builds/AssetResearch147`、`148` 或 `149` 目录解压 ZIP。308 份重复历史测试输出合并为 100 份内容，原路径仍可读取。明细在本地 `Builds/StorageCleanup151/`。

本轮清理将项目占用从 15.91 GiB 降到 14.04 GiB。150–153 的解压应用和 7 张重复测试截图已删除。四版 ZIP 均重新解包，逐项比对 301 个应用成员并验证签名。旧版可在对应的 `Builds/AssetResearch150` 至 `153` 目录解压恢复。清理明细位于本地 `Builds/StorageCleanup156/`。

160 清理了 154–157 四个旧版的展开应用，各版 ZIP 均验证可以恢复签名通过的应用。178 份重复的旧测试文件合并为五份，原路径仍可读取。新客户端打包前，项目占用从 16.81 GiB 降至 14.61 GiB。恢复命令和校验记录位于本地 `Builds/StorageCleanup160/`。

164 清理了 158–161 的四个展开应用及 171 份有完整副本的旧测试产物，直接移除 2.13 GiB。四个 ZIP 均实际解包并核对全部应用文件与签名，测试产物的原件保存在 `Docs/Evidence/`。计入本轮新增客户端和压缩包后，项目占用约 16.22 GiB。恢复与校验明细位于本地 `Builds/StorageCleanup164/`。

后续保留当前版和上一版的已解压应用。较早的版本验证 ZIP 可恢复后只保留 ZIP。录像编码完成并核对帧数后，保留成片、关键帧和验收报告。

171 验收后清理了 169 的展开应用，项目占用减少 526 MiB。169 ZIP 已重新解包并逐项核对 301 个应用文件或链接及签名，校验记录在本地 `Builds/StorageCleanup171/`。

## 游戏素材在哪里

- `Assets/Frontier/Resources/Meadow085.bytes` 是草地 PNG 原始字节，随 Git 保存；`SourceAssets/Characters/Infantry024/FrontierInfantry.blend` 和游戏使用的 FBX、字体、shader 也在仓库。
- 140 的扫描岩石、地表贴图、142 阔叶树及 144 冷杉的网格、贴图和材质均随源码保存，来源为免费 CC0 资产。[最新树林实景](../SourceAssets/VegetationReview144/UNITY-REVIEW.md)和[来源许可](Asset-Licenses.md)记录修改与验收。
- 大部分人物、建筑、船只、材质与特效由仓库中的 C# 和 shader 在游戏内生成，不一定对应单独 PNG 或 Blender 文件。草地来源记录见[素材来源](Art-085-Asset-Provenance.json)，第三方材料见[素材许可](Asset-Licenses.md)。
- 本地英国火枪兵已启用[历史模型与9个远射/近战动作配置](../SourceAssets/CharacterImportReview/README.md)；法国 II–III 时代使用 [148 灰白长衣、三角帽与前装枪](../SourceAssets/CharacterImportReview/148/README.md)，IV–V 保留 [143 法国人物与夏塞波步枪](../SourceAssets/CharacterImportReview/FRENCH-INTEGRATION143.md)。奥斯曼 II–V 时代使用 [147 完整近卫军](../SourceAssets/CharacterImportReview/147/README.md)。法国早期安装写入 `Assets/LocalArt/FrenchEarly`，64 条文件处理记录通过，保留英军、法国晚期和奥斯曼目录选择。
- 人物只使用免费来源，模型与动作装在被 Git 忽略的 `Assets/LocalArt`，代码、来源与署名在 Git。法国猎民 I–V 使用 149 的模型、劳动工具及动作。奥斯曼村民 I–V 使用 156 的衣帽、腰带队色与劳动动作。荷兰商人 I–V 使用 160 的帽饰、褶领和肩部队色。英国定居者 I–V 使用 161 的三角帽、亚麻衫和队色马甲。英国长弓兵 II–V 使用 162 的护具、长弓和射击动作，游骑兵 II–V 使用本地英国火器兵的绿色军服变体。新军步兵 III–V 使用奥斯曼蒙皮的深蓝制服变体。171 包含新增十种兵的蒙皮人体。公开源码的干净克隆使用旧模型回退，需要本地安装这些素材才能获得新外观。
- [Showcase](Showcase/) 保存一段法国对奥斯曼视频及两张原始画面。它们是演示资料，不是游戏运行所需资源；其余历史截图、录像、构建包和运行输出分布在仓库证据目录、本地输出或私有云盘，不应假设全部包含在 Git 中。

![蜿蜒河谷和港口](Showcase/winding-river.png)

[法国对奥斯曼：24 秒指挥演示](Showcase/france-ottoman-gameplay.mp4)是较早版本的受控静音片段，保留其原始[截图](Showcase/france-ottoman-frame.png)和[文件摘要](Showcase/manifest.json)。147、148 各自的 28 秒实景记录见对应接入说明。

## 当前验收与已知限制

176 为 94 个单位定义和两套船员身体重做军服、袖子和面料，并补齐部分盔帽。41 项 PlayMode 与 81 项 EditMode 定向检查通过，普通客户端推进 296.91 秒并正常退出。基础脸型和多数下肢继续共用。 [176 军服与验收](Content-176.md)

175 接入其余 34 个陆军人体、两种战车乘员与 12 个船员席位。全名册检查覆盖 123 个带可见人物的单位定义。 [175 验收与覆盖](Content-175.md)

174 接入 37 个亚洲兵种的蒙皮人物，实测骑射定向命中、象轿弓手备射、火炮象乘员后坐动作和明治换装。43 项 PlayMode 和 77 项 EditMode 检查通过，印度对日本在普通 macOS 客户端推进 315.91 秒后正常退出。 [174 验收与覆盖](Content-174.md)

173 完成普通火枪兵的文明外观覆盖及 15 个欧洲和革命兵种的蒙皮替换。实测瑞典近卫研究换装、武器握持和定向射击。37 项 PlayMode 和 78 项 EditMode 检查通过，普通 macOS 客户端推进 299.81 秒并正常退出。 [173 验收与覆盖](Content-173.md)

172 覆盖 17 个文明的常规村民，并替换探险家、使节、斥候、散兵和四种治疗单位。53 项 PlayMode 与 52 项 EditMode 检查通过，普通 macOS 客户端推进 301.01 秒并正常退出。 [172 验收与覆盖](Content-172.md)

171 为十种步兵和骑手接入完整蒙皮人体，验证了移动、骑乘、武器切换与军事施工。40 项 PlayMode 与 63 项 EditMode 检查通过，普通 macOS 客户端推进 289.31 秒并正常退出。其他文明的专属单位、侦察者、治疗者和载具乘员继续纳入人物替换。 [171 验收与覆盖](Content-171.md)

170 验证奥斯曼母城学派的前线建造、训练加速、补员折扣、原价与折扣退款，以及手持臼炮定向攻城。55 项 EditMode 与 47 项 PlayMode 通过，普通 macOS 客户端推进 296.31 秒并正常退出。 [170 验收](Content-170.md)

169 验证城镇付费征召、第二轮解锁、存档和人口预约，以及 Yörük 免费到达、清真寺提速和城镇施工。84 项 EditMode 与 49 项 PlayMode 定向测试通过，普通 macOS 客户端推进 300.91 秒并正常退出。 [169 验收](Content-169.md)

168 验证奥斯曼三种 II 时代兵的付费招募、母城支援、晋阶与定向攻击。59 项 EditMode 与 37 项 PlayMode 检查通过，普通 macOS 客户端推进 305.01 秒并正常退出。 [168 验收](Content-168.md)

167 验证奥斯曼三项清真寺改革、在途折扣、20 人上限、新军姿态与刺刀冲锋、旧重炮人口调整和工厂新炮入账。48 项 EditMode 与 43 项 PlayMode 检查通过，普通 macOS 客户端开局推进 289.21 秒并正常退出。 [167 验收](Content-167.md)

166 验证四项教堂改革、30 人增援因住房不足等待并在冷恢复后交付，以及付费建酒馆与高地兵招募。167 项 EditMode 与 41 项 PlayMode 检查通过，普通 macOS 客户端开局推进 297.41 秒并正常退出。 [166 验收](Content-166.md)

165 通过 Rangers 母城发送、原地换装、已付费训练与船运转换、指定重步兵射击、旧火箭冷恢复和局域网同步。46 项 EditMode 与 38 项 PlayMode 检查通过。 [165 验收](Content-165.md)

164 通过 Siege Archery 母城发送、与 Yeomen 叠加的指定攻城、逐箭灼烧、磁盘恢复、局域网同步和火箭画面检查。35 项 EditMode 与 36 项 PlayMode 检查通过。 [164 验收](Content-164.md)

163 通过 Yeomen 母城发送、在途及送达后的磁盘恢复，以及两种攻击方式的实际命中。59 项 EditMode 与 27 项 PlayMode 检查通过。 [163 验收](Content-163.md)

162 的 26 项定向 PlayMode 检查通过，覆盖付费训练、行军、三段射击姿态、飞行箭发射点和对指定近卫军的实际伤害。普通 macOS 客户端推进 303.91 秒后正常退出。 [162 验收数据](../SourceAssets/CharacterImportReview/162/RESULTS.json)

161 的 27 项定向 PlayMode 检查通过，包含英国正常开局付费招募、庄园完工招募和荷兰商人回归。普通 macOS 客户端推进 303.61 秒后正常退出。 [161 验收数据](../SourceAssets/CharacterImportReview/161/RESULTS.json)

160 的 26 项定向 PlayMode 检查通过。对照局完成实际付费招募、移动、采集、建造、修理和指定近战，招募和选中界面的名称与头像均通过检查。普通 macOS 客户端推进 298.31 秒后正常退出。 [160 验收数据](../SourceAssets/CharacterImportReview/160/RESULTS.json)

159 通过实际付费造 Fluyt、原生输入征募、登岸和二次渡运。普通客户端推进 296.31 秒后正常退出。 [159 验收数据](../SourceAssets/NavalReview159/RESULTS.json)

158 对照局验证了付费建银行、银行产币、用银行收入募一名村民，以及四座建筑的入口砖路。普通客户端推进 304.61 秒后正常退出，事件记录了 AI 银行完工和产币。 [158 验收数据](../SourceAssets/ArchitectureReview158/RESULTS.json)

157 对照局验证了英国庄园完工招工、付费建市场、买木，以及三座建筑入口接通街巷。普通客户端推进 104.50 秒后正常退出。 [157 验收数据](../SourceAssets/ArchitectureReview157/RESULTS.json)

156 的 26 项定向检查通过。新版与 155 的同局数据一致，覆盖移动、资源入账、付费建屋、恢复生命和近战伤害。普通客户端推进 57.70 秒后正常退出。[156 验收数据](../SourceAssets/CharacterImportReview/156/RESULTS.json)

150 的 54 秒原生场景验证村民靠近后实际采集、付费施工和修理。法国住宅在真实施工进度上捕获五个阶段，城镇中心的同类阶段通过 PlayMode 检查。普通客户端推进 63 秒并正常退出。[150 数据](../SourceAssets/ConstructionReview150/RESULTS.json)

149 的 54 秒原生场景通过，包含 42 条有效命令、五类实际劳动、远近战及死亡。普通客户端以 1280×720、Autoplay ×4 推进 54.10 秒，正常退出。采集站位距资源过远及衣袖局部穿插仍影响近景观感。[149 验收数据](../SourceAssets/CharacterImportReview/149/RESULTS.json)

148 的 45 个姿态样本和 28 秒受控实战通过：840 帧、72 条接受命令、0 拒绝、0 动作回退，移动、远射、装填、近战、死亡及真实伤害均已检查。普通客户端以 1280×720、Autoplay ×4 进入法国对奥斯曼开局，墙钟 21.108 秒、对局推进 52.60 秒、1117 个事件，正常 Quit、退出码 0；build GUID 为 `5c41b2c100bc4a63a0c2f2feab52cfbd`。147 保留此前 45 姿态、28 秒/840 帧/75 条命令/0 回退的实战，以及普通开局推进 42.50 秒并正常退出的结果。两轮记录各自保留构建身份。

历史 085 兵种、建筑、船只和河流画面、087 道路与开火反馈，以及 089 中立盟友、AI、道路软肩和迷雾改动已进入开发分支。089 的 50 项 EditMode 和 10 项 PlayMode 是同一源码版本的定向检查，见[089 说明](Neutral-089.md)。此前 237 项检查和 Preview91 属于更早源码，不能用来证明后续改动的完整回归。

当前版的完整回归、正常开局到结束的原生试玩、长期性能与签名公证发布尚未验收；用户要求的 400 人验收已暂缓。普通旧存档的复制仅覆盖已验证的 0.25.0 规则；更早存档、旧场景、引导存档和录像需要各自原版本或构建。147/148 实景检查覆盖受控战斗，普通经济自然训练至完整终局另行验收。更多限制见[已知限制](Known-Issues.md)。
