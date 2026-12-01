# 烽岸纪元 · Frontier Reckoning

一款以近代早期战争与经营为主题的 Unity 即时战略游戏。采集资源、发展城镇、跨越五个时代，用步兵、骑兵、火炮与舰船争夺河岸和商路。

目前有 **17 个文明、25 张卡位的母城牌组**，支持单机遭遇战、2v2、四方混战、局域网合作、战役和地图工作坊。项目持续开发中。

## 目前能玩到什么

- **文明差异**：英国庄园、荷兰银行、法国猎民、奥斯曼自动招工，以及亚洲奇观、俄罗斯整批生产、非洲影响力和拉科塔仪式等。
- **经济与战争**：付费建造和训练、科技、升代路线、XP 船运、市场、工厂、侦察宝藏、驻军修理、指定目标攻击与混编指挥。
- **河流与商路**：蜿蜒河谷、热带河湾、支流、河口及种子地图。码头捕鱼、运输登陆、岸防与贸易站争夺，可升级驿马车和铁路。荷兰 Fluyt 从 II 时代起可驻锚招募步兵和骑兵。
- **多种玩法**：引导课程、原创战役、《断火围城》、莫农加希拉河撤退和约克镇围城；另有条约、独立和弑君模式。
- **操作界面**：紧凑命令图标、混编兵种筛选、模型头像、内联建造与研究、命名卡组和小地图遇袭提示。

十五个经典文明为英国、荷兰、法国、奥斯曼、葡萄牙、西班牙、德国、瑞典、日本、中国、印度、俄罗斯、豪萨、埃塞俄比亚、拉科塔；另有原创的远驿盟市与山岭工联。

当前规则目录包含 **219 种实体（单位、建筑和资源等）、435 项科技、394 张卡牌定义、178 条升代选择**。具体开放内容由文明、时代和模式决定，见[玩法与迭代路线](Docs/AoE3-Gap-Roadmap.md)。

奥斯曼与俄国在第三时代新增骑射手，可从马厩训练或从母城接收增援。奥斯曼的 Akincis 加快招募并加强袭扰，Flight Archery 改善弓兵输出。 [177 骑射与卡牌](Docs/Content-177.md)

## 最近的画面变化

- **军服剪裁**94 个单位定义和两套甲板船员身体采用新军服网格，按兵种区分外套、长袍、交襟衣、皮衣和绗缝衣，并补齐部分盔帽。 [176 同镜头对照](Docs/Content-176.md)

- **陆军人物与载具乘员**完成豪萨、埃塞俄比亚、拉科塔及中立和原创阵营的 34 个陆军模型，替换马车车夫、炮手与 12 个甲板席位。 [175 实景与验收](Docs/Content-175.md)
- **日本、中国与印度专属人物**新增 37 种蒙皮人体，包括明治新军、领事馆步骑兵、骆驼骑兵和象兵乘员。 [174 实景与验收](Docs/Content-174.md)
- **欧洲火枪兵与专属兵种**新增五套普通火枪兵制服和 15 个专属兵种的蒙皮人体。瑞典卡罗莱纳步兵完成近卫研究后自动换装。 [173 截图位置与验收](Docs/Content-173.md)
- **劳动者、侦察和治疗单位**已扩至 17 个文明的常规村民，以及探险家、使节、斥候、散兵和四种治疗单位。 [172 截图位置和验收](Docs/Content-172.md)
- **首批十种战斗人物**：Azap、Humbaracı、Abus、民兵、长矛兵、荷兰长戟兵及四种骑手已换成完整蒙皮身体。支持弓、长戟、手臼炮、施工锤及骑乘动作。 [171 截图位置和覆盖清单](Docs/Content-171.md)
- **英国火枪兵**：本地普通客户端已启用完整人物、原始贴图与九个远射、近战和移动动作槽，覆盖其所有可用时代。
- **法国火枪兵**：II–III 时代已安装 148 的灰白长衣、三角帽与前装燧发枪，九个动作槽和 28 秒受控实战通过；IV–V 保留 143 历史人物与夏塞波步枪。[早期人物接入](SourceAssets/CharacterImportReview/148/README.md) · [晚期人物接入](SourceAssets/CharacterImportReview/FRENCH-INTEGRATION143.md)
- **法国猎民**：I–V 时代使用新的衣帽和蒙皮模型，按任务换斧、镐、篮、锤与火枪。原生场景验证了实际采集、付费建造、修理和自卫。[猎民接入与录像](SourceAssets/CharacterImportReview/149/README.md)
- **英国长弓兵**使用尖顶盔、护胸和队色肩布，弓随手移动，拉弓、放箭和搭箭按实战阶段播放。 [同场景对照与动作验收](SourceAssets/CharacterImportReview/162/README.md)
- **英国定居者**穿三角毡帽、浅色亚麻衫和队色长马甲。开局、城镇中心招募和庄园完工产生的定居者共用这套模型。 [同场景对照与动作验收](SourceAssets/CharacterImportReview/161/README.md)
- **荷兰商人**穿宽檐帽、白褶领和带队色肩饰的深色上衣。招募与选中界面显示 Merchant，采集、施工与自卫时切换工具。 [同场景对照与动作验收](SourceAssets/CharacterImportReview/160/README.md)
- **奥斯曼村民**穿裹布头巾和条纹衣，空手步行，按任务换工具，腰带在战场和头像上显示队色。 [同场景对照与动作验收](SourceAssets/CharacterImportReview/156/README.md)
- **工位和施工**：村民会靠近树、矿、浆果及住宅工位，法国住宅与城镇中心有五个实际施工阶段。[站位对比与施工验收](SourceAssets/ConstructionReview150/README.md)
- **法国聚落**：住宅、城镇中心、兵营、市场、马厩和铸炮厂共用灰泥、石板和木料。附近完工的建筑从门前接出街巷，沿地形绕开地基和河岸。 [同场景对照](SourceAssets/ArchitectureReview154/README.md)
- **英国开局建筑**包含半木构庄园、三拱门廊城镇中心和八角市场。三座建筑均有五阶段施工，完工后入口接入街巷。 [同场景对照](SourceAssets/ArchitectureReview157/README.md)
- **荷兰开局建筑**包括钟形山墙银行、阶梯山墙住宅、圆顶塔城镇中心和称重市场。银行面板显示产币速率与名额，完工建筑的入口由红砖街巷连接。 [同场景对照](SourceAssets/ArchitectureReview158/README.md)
- **奥斯曼聚落**：住宅、城镇中心、清真寺和兵营有各自的轮廓、五阶段施工与浅土色街巷。普通客户端已拍到 AI 建好清真寺后接通城镇中心的街巷。 [同场景对照](SourceAssets/ArchitectureReview155/README.md)
- **战场环境**：自然阔叶树与冷杉、扫描岩石、实拍地表和柔化迷雾已进入普通地图。[树林实景](SourceAssets/VegetationReview144/UNITY-REVIEW.md)
- **奥斯曼近卫军 147**：II–V 时代已实装完整人物、长衣、高帽与前装火枪，复用九个完整动作槽；28 秒受控实战和普通客户端启动检查通过。[本轮接入与实景记录](SourceAssets/CharacterImportReview/147/README.md)

167 接入奥斯曼 II 时代 Palace Intrigue。清真寺开放步兵、骑兵和重炮三项改革。新军步兵可以切换射击姿态，IV 时代可在兵营招募。 [玩法与验收](Docs/Content-167.md)

168 补上奥斯曼 II 时代的 Azap、Deli 和 Humbaracı，三种兵分别承担反骑、突袭和反炮攻城，均有付费招募、晋阶和母城增援。 [兵种与验收](Docs/Content-168.md)

169 为奥斯曼及其他适用欧洲文明加入城镇征召和母城防御卡。Yörük 可在升时代期间继续免费到达，清真寺三项研究把间隔从 48 秒缩短至 30 秒。 [城镇征召与验收](Docs/Content-169.md)

170 增加六张奥斯曼军事母城卡。近卫军和 Azap 可建造前进兵营、马厩和铸炮厂，Humbaracı 可换装手持臼炮。 [军事学派与验收](Docs/Content-170.md)

400 人规模验收继续暂缓。

## 下载与运行

**当前本地 macOS 客户端为 177，可用 176 回退。** 完整包为 `Builds/Content177/Frontier-Reckoning-177-macOS.zip`，已核对应用签名和归档内容。

[148 实景截图](https://drive.google.com/file/d/1dEPaFsn-4yCm8nCjox0egVtyDIjcek84/view?usp=drivesdk)已上传[本轮私有 Google Drive](https://drive.google.com/drive/folders/1vnOzk1MX9KBS0gZflu5QtWdv9MlHOvqC)。28 秒录像保存在 `Builds/AssetResearch148/French-Ottoman-Battle148.mp4`；连接器传输超时，录像与客户端包继续保存在本地。

源码使用 **Unity 6000.6.3f1**。用 Unity Hub 打开仓库目录，加载 `Assets/Frontier/Scenes/FrontierSkirmish.unity` 后运行；首次导入需获取 Unity 包依赖。

自由对战选择文明、难度、地图、时代上限和牌组，点击 **BEGIN SKIRMISH**。**MAP, SEED & OBJECTIVES** 可设置种子、目标及 10/20/40 分钟条约；**LOCAL PLAYERS & TEAMS** 配置各槽文明，2v2 默认槽 1+3、槽 2+4 同队。

初次游玩可从 **GUIDED LESSONS** 或 **CLASSIC CIVILIZATIONS** 开始。**RIVER CAMPAIGN** 打开原创战役，**HISTORICAL BATTLES** 打开历史战斗，**SETTINGS** 调整音频、可访问性和快捷键。

## 基础操作

| 操作 | 功能 |
| --- | --- |
| 左键 / 框选 / 双击 | 选择对象 / 多选 / 选中画面内同类 |
| 右键 | 按目标移动、攻击、采集、施工或修理 |
| T / V / M / F | 城镇中心 / 空闲村民 / 逐个军队单位 / 聚焦选择 |
| B / H | 村民建造 / 母城船运 |
| A 后左键 / J / S | 攻击移动或攻击 / 原地守卫 / 停止 |
| R 后左键 | 指定修理 |
| G 后点击己方建筑 / UNGARRISON | 驻军 / 撤出驻军 |
| E / U / K | 登船 / 指定岸段卸载 / 靠己方码头付费修船 |
| Ctrl 或 Command + 数字 / 数字 | 保存编组 / 召回编组 |
| 混编头像 / Shift + 混编头像 | 保留该兵种组 / 移除该兵种组 |
| Esc | 取消操作、关闭面板或暂停 |

开局先采资源箱，再维持食物、木材与钱币收入。资源箱和时代奖励要由工人实际搬取；驻军工人不会采集。奥斯曼城镇中心的 **AUTO SETTLERS: ON/OFF** 可暂停或恢复自动招工。火炮需要护卫，部队可用右键指定攻击某名敌人或某座建筑。

完工市场的 **RESOURCE EXCHANGE** 提供食物、木材与钱币兑换，**100 / 500 UNITS** 切换批量；每次成交重新核价。四个初始经典文明在 IV 时代可选择革命，之后可通过 **CIVILIAN GOVERNMENT** 恢复正常工人来源。

单机失焦会暂停，返回后手动恢复。**SAVE MATCH** 保存三个手动槽，**LOAD SAVED MATCH / LOAD MATCH** 读取后先暂停；选择已有槽会替换该槽。旧存档按应用版本和规则匹配，录像还绑定原构建，旧对局请使用对应客户端。

**SAVE REPLAY** 保存录制片段，**RECORDING LIBRARY** 打开录像；支持暂停、倍速、时间轴与 P1–P4 视角。操作详情见[录像指南](Docs/Player-Guide-067.md)。

**LAN CO-OP** 中由房主 **HOST CO-OP**，另一端输入局域网地址与端口 **JOIN HOST**，双方 **READY** 后开始。Esc/失焦只打开本地菜单，共享暂停使用 **PAUSE MATCH / RESUME MATCH**。这是可信局域网合作，尚无公网匹配与中继；双方使用同一构建。[合作指南](Docs/Player-Guide-068.md)

**SCENARIO WORKSHOP** 可编辑地图与任务，**VALIDATE** 检查、**PLAYTEST** 试玩副本、**RETURN TO EDITOR** 返回草稿；支持保存、导入、导出和会话内撤销。[工作坊指南](Docs/Scenario-Editor-069.md)

## 文明玩法节选

| 文明 | 经济与战术特点 |
| --- | --- |
| 英国 | 庄园完工赠村民；长弓兵、火枪兵与骠骑兵配合 |
| 荷兰 | 用钱币训练村民，银行持续产币；散兵、Ruyter 与戟兵 |
| 法国 | 猎民采集较快；胸甲骑兵范围近战，Native Scout 潜行侦察 |
| 奥斯曼 | 城镇中心免费自动招工，清真寺扩展；近卫军、Abus 与船运 Spahi |
| 日本 | 村民禁猎，神社择产，施工完成奇观升代；大名前线增援 |
| 远驿盟市 | 商车先付货本再运输，护商与拦截会影响真实收入 |
| 山岭工联 | 村民在工坊制造预制件，加快已付费施工；工兵修炮、盾枪防御 |

## 源码与素材

代码、项目设置、运行用自然环境网格和贴图、原创模型、字体与 shader 随 GitHub 保存。`Builds/`、`Library/`、日志和用户设置不纳入 Git。

人物只采用免费来源。英国、法国与奥斯曼的新角色组合目前安装在被忽略的 `Assets/LocalArt`，包括模型与动作；公开仓库保存适配工具、作者署名和来源，干净克隆会使用原模型回退。

免费不等于可以再分发原文件：Kevin Iglesias 原始及派生动作二进制留在本地；CC BY / CC BY-SA 模型与动作按各自署名和许可处理。素材位置、来源与安装方式见[角色说明](SourceAssets/CharacterImportReview/README.md)和[素材许可](Docs/Asset-Licenses.md)。

## 开发与历史

当前重点是统一常用部队的模型、动画与实际对局画面。代码检查、角色预览、自然对局和性能分别按实际完成范围记录；本轮下载说明列出对应客户端的结果。

[完整玩法与后续路线](Docs/AoE3-Gap-Roadmap.md) · [项目结构与交接](Docs/Project-Handoff.md) · [历史版本与验收档案](Docs/Archive/) · [本次改版前首页](Docs/Archive/README-before-147.md)
