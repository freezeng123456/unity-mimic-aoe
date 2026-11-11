# 法国步兵接入 143

法国火枪兵在工业时代和帝国时代使用 Andy Woodhead 的 1870–71 年法国步兵与夏塞波步枪，早期时代保留原外观。新角色已安装到本地普通客户端，单位模型和选中头像按所属玩家的文明、时代一起切换。

角色包含九个动作槽：待机、行走、死亡，以及远射和近战各自的准备、攻击、恢复。远射沿用 142 的瞄准、射击和后膛装填；近战增加枪托打击，没有给模型虚构刺刀。队色只作用于袖部金色饰带，脸部和制服使用原贴图。

## 来源与修改

- 人物、步枪和骨架：Andy Woodhead，[French infantry](https://sketchfab.com/3d-models/french-infantry-franco-prussian-war-b935801d58874c72a27a3bd371286811)、[Chassepot 1866](https://sketchfab.com/3d-models/chassepot-1866-rifle-free-game-asset-9f81b7f0da6346e7ae06ff90aedbbdc1)，CC BY 4.0。沿用 141/142 的减面、原 UV/贴图和蒙皮结果，组合 24,941 三角面；[142 说明](FRENCH-COMBAT142.md)保留完整来源与处理记录。
- 六个共用/远射动作槽：[Kevin Iglesias — Human Soldier Animations FREE](https://kevdev.itch.io/human-soldier-animations-free)，沿用 142 已适配的独立动作文件。原始和派生动作二进制继续保存在被 Git 忽略的本地素材目录。
- 三个近战动作槽：[ed3800、Croomfolk/YuriNikolai — Records of the Laguna Retreat](https://opengameart.org/content/records-of-the-laguna-retreat-assets)，CC BY-SA 4.0。重定向原 `human_male_cast_two_handed_melee_4` 身体动作，取至原动作 92%，增加枪托朝向、双臂接触拟合与脚底高度校正。恢复阶段反向使用选定片段，属于本项目适配；未混入 Kevin 的手指动作。[原始清单](LAGUNA-MELEE138.json)与[完整署名](LAGUNA-ATTRIBUTION.md)继续保留，三个派生近战片段使用 CC BY-SA 4.0。

全部角色来源免费。本地 `Assets/LocalArt/French` 与唯一的 British catalog 共同提供新外观，公开源码只保存运行逻辑、适配工具和署名。干净克隆没有这些本地角色素材时仍可用原模型运行。

## 选择规则与验证

`SkinnedUnitCatalog.Entry` 新增含端点的 `minAge` / `maxAge`，默认 0 表示不限制该端。文明专属条目优先，同文明时较窄时代区间优先，完全同级时后条目覆盖。法国条目设置 `minAge=4`；英国条目保留全时代适用。

31 项 EditMode 和 13 项 PlayMode 检查通过，覆盖旧条目兼容、文明隔离、所属玩家时代、同一实体升代后的换模与回收，以及 HUD 头像随新资产更新。安装的 130 个文件逐一读回 SHA-256，主项目 GUID 无冲突。

本地普通客户端：`Builds/macOS/Frontier-Reckoning-143.app`，构建 GUID `44a746133c0d4151af1ae03f1b6d339b`。构建成功，ad-hoc 签名严格检查通过。

## 遭遇战录像

录像与预览存入[原项目的私有 Google Drive 143 目录](https://drive.google.com/drive/folders/1d_2Ke7qPg8gFM0R-F2JBlwS6a4S7M0Zb)。受控场景为六名法国火枪兵对四名奥斯曼禁卫军及两名长戟兵，直接设置第四时代，由脚本下达正常游戏命令，按真实模拟结算伤害。它用于检查模型、动作和战斗呈现，不代表鼠标实操、自然升代流程或整局性能。

最终片段 30 秒、1280×720、30 fps，共 900 帧，完整解码通过。法国远射实际扣血 299、近战扣血 168，伤害事件与每步 HP 变化一致；移动、指定攻击与模式切换均被接受。4,284 个角色采样无错误模型、动画回退或枪口缺失，145 个握持采样均解析到真实骨骼和武器标记；暂停期间模拟时钟与骨骼位姿不变。

首次固定镜头在近战阶段丢失交战双方，最终改为平滑跟随并检查 HUD 之外的可见区域，690 个近景帧均容纳交战对象。两次录制的初始/最终世界哈希、命令和伤害序列相同，修正仅影响取景与采样诊断。

录像仍能看到奥斯曼旧几何人物与法国新模型的比例、轮廓不一致，这是下一轮角色替换的重点。装填中途转移动时曾记录右掌距握把最多 20.6 厘米；后续 [144 真实资产密集采样](FRENCH-TRANSITION144.md)确认该值处于切换首帧的原装填姿势，100 毫秒混合后正常完成，不需要修改运行时。

复现工具为 `BakeFrenchMelee143.cs`、`InstallFrench143.cs`、`BuildFrenchBattle143.cs` 和 `NativeFrenchBattle143.cs`，使用现有 warm Unity 项目。时代测试 XML、安装清单、构建日志及原生战斗回执保存在 `Builds/AssetResearch143`。原始 PNG 序列在最终视频完整解码和预览检查后清理，保留视频、关键预览和回执。
