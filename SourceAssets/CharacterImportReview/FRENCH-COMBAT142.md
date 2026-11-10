# 法国步兵与夏塞波步枪动作审查 142

法国 1870–71 步兵已完成持枪待机、行走、瞄准、射击、后膛装填和死亡的独立动作审查。最终原生录像为 **24 秒、1280×720、30 fps、720 帧**，全流解码通过，暂停位姿变化为 **0**。本轮尚未安装到生产角色目录；下一步是近战动作和按时代选择角色的 catalog。

角色与步枪均来自 [Andy Woodhead](https://sketchfab.com/Andywoodhead) 的免费作者资产：[French infantry — Franco-Prussian War](https://sketchfab.com/3d-models/french-infantry-franco-prussian-war-b935801d58874c72a27a3bd371286811) 与 [Chassepot 1866 rifle](https://sketchfab.com/3d-models/chassepot-1866-rifle-free-game-asset-9f81b7f0da6346e7ae06ff90aedbbdc1)，许可均为 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)。保留作者署名、来源、许可链接及减面、绑定和动作适配说明。人物沿用 141 的 **13 个身体网格、20,990 三角面、67 骨骼**；步枪由 26,318 面降至 **3,951 面（Body 3,131、Bolt 820）**，角色组合共 **24,941 面**，保留原颜色图与法线图。

步枪按 [法国陆军博物馆说明，第 1 页](https://musee-armee.fr/fileadmin/user_upload/Documents/Support-Visite-Fiches-Objets/Fiches-1815-1870/MA_fiche-chassepot.pdf) 的无刺刀长度 **1.31 米**等比归一化；该资料同时确认 1866 型和后膛装填。LOD 读回长度为 1.309758 米，原 UV 与纹理哈希通过读回检查，枪身与枪机保持独立。源 ZIP、FBX 和减面 FBX 的哈希分别保存在 `FRENCH-SOURCE-MANIFEST141.json`、`CHASSEPOT-SOURCE142.json`，未改写作者原件。

动作基础来自 [Kevin Iglesias 的 Human Soldier Animations FREE](https://kevdev.itch.io/human-soldier-animations-free)：待机、步行、持枪、手指握持、瞄准、射击和死亡通过现有 Humanoid 骨架重定向。手臂持枪与手指层叠加在原运动之上。装填是本项目在作者 Idle 躯干与腿部动作基础上，为单发后膛枪加入双臂 IK 和枪机曲线的适配；右手依次操作枪机、取弹、送弹和复位，枪机最大后退 95 毫米、抬柄 90°。这不是 Kevin 或模型作者提供的 Chassepot 装填动作。动画源与派生二进制按单独的受限许可留在本地，不发布。

## 最终接触指标

`FrenchCombat/receipt.json` 每 10 帧记录一次，共 72 组样本；下表单位为毫米，包含各状态起始过渡。脚底高度是鞋网格最低点到审查地面的距离，握枪与支撑距离分别使用右掌、左掌的接触参考点。

| 状态 | 样本数 | 脚底高度范围 | 右掌至握把最大距离 | 左掌至前托最大距离 | 枪机行程 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 待机 | 6 | 3.000–3.000 | <0.001 | <0.001 | 0 |
| 移动 | 16 | 0.998–3.001 | **7.193** | **1.419** | 0 |
| 瞄准 | 12 | 3.000–3.000 | <0.001 | <0.001 | 0 |
| 射击 | 5 | 3.000–3.000 | <0.001 | <0.001 | 0 |
| 装填 | 24 | 2.989–3.333 | 388.503（右手离开握把） | 102.545（进入装填过渡） | 0–95.000 |
| 死亡 | 9 | 3.000–77.767 | 14.100 | 1,440.333（左手释放） | 0 |

装填结束时已把枪恢复到待机、移动共用的携行坐标；reload→move 的第 560 帧，右手由首轮 105.537 毫米降至 **7.193 毫米**，左手由 98.700 毫米降至 **1.419 毫米**。这也是最终全部 Move 样本的最大值。移动初始 0.18 秒混合结束后，两手接触距离都小于 0.001 毫米。

装填右手取弹、送弹时不要求持续贴住握把或枪机。只在脚本规定的操栓窗口（phase 0.10–0.32、0.70–0.94）计算枪机接触误差，8 个样本最大为 **0.837 毫米**；初始混合结束后的装填左手支撑距离最大为 **0.818 毫米**。102.545 毫米出现在第 410 帧、进入装填约 0.067 秒的混合中，单独保留。死亡时左手释放和脚底抬起按倒地动作解释，不套用站立双手持枪约束。

[私有 Google Drive 录像与预览](https://drive.google.com/drive/folders/1EzpNjMhSFRXAH66C_NU_ap_SbkX0363K)。

## 保留记录

- `FRENCH-COMBAT142.json`：角色与动作来源、源文件身份、各状态指标、录像哈希和后续范围
- `CHASSEPOT-SOURCE142.json`：步枪作者原 ZIP/FBX/纹理哈希、尺寸依据与 LOD 读回结果
- `Builds/AssetResearch142/french-metrics-summary.json`：从最终回执计算的逐状态、初始过渡、过渡后及操栓窗口统计，保留极值帧号
- `Builds/AssetResearch142/FrenchCombat/receipt.json` 与 `french-motion-final.log`：720 帧原生审查完成，660 次实际姿势应用，暂停区间保持不变
- `Builds/AssetResearch142/french-combat142.mp4` 与 `french-video-full-decode.log`：`FULL_DECODE_PASS frames=720 duration=24.0`

复现使用 `BakeFrenchCombat142.cs`、`BuildFrenchCombat142.cs` 和 `FrenchCombatReview142.cs`，只在已有 disposable 审查项目中生成资产。设置 `FRONTIER_FRENCH_COMBAT_APP` 后执行 `BuildFrenchCombat142.Build`，生成播放器以 `-reviewOutput` 指向新的输出目录；受限动作派生文件继续留在该本地项目。
