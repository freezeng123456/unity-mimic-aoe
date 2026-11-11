# 近卫军 147：本地实装与实景验收

奥斯曼近卫军已接入本地普通客户端，从可训练的 II 时代使用至 V 时代。完整人物包含长衣、束带、裤鞋、高帽与前装火枪，保留原头、手、眼和 67 骨架，九个移动、远射与近战动作槽已配置。造型以约 1720 年为设计依据。

本轮仅采用免费来源。运行资产安装在被 Git 忽略的 `Assets/LocalArt/Janissary`，复用已有法国部件材质和英国动作来源；公开仓库保留适配工具、作者署名与来源说明。付费候选不在本轮方案内。

## 已完成的检查

| 检查 | 结果与范围 | 原始记录 |
| --- | --- | --- |
| 角色与姿态 | 9 组动作 × 5 相位，共 45 个姿态样本通过；完整人物在正常 RTS 和交战近视距获准接入 | `local-acceptance.json` |
| 受控实战 | 28 秒、840 帧、280 步；75 条命令接受，0 拒绝，0 动作回退；远射、近战、攻楼及死亡均发生，HP 核对 0 错误 | `Native/Final/acceptance.json` |
| 本地安装 | 68 条文件处理记录，复用已有 GUID；`minAge=2`，9 个动作槽，沿用实际 Resources 目录 | `installation.json` |
| 普通客户端 | 1280×720 奥斯曼对法国普通开局，Autoplay ×4；墙钟 21.29 秒，对局推进 42.50 秒、921 个事件；正常 Quit、退出码 0，无运行异常 | `NormalSmoke/smoke.json` |

上表原始记录保存在本地忽略目录 `Builds/AssetResearch147/`。

受控战斗通过真实游戏命令与正常战斗模拟推进；普通启动检查覆盖冷启动和世界推进，新兵由普通经济自然训练的完整流程另行检查。400 人规模验收继续暂缓。

| 应用 | build GUID |
| --- | --- |
| 受控战斗审查应用 | `8d21a12eb0b943c6b9a67d9f07f0c4f2` |
| 普通客户端 `Frontier-Reckoning-147.app` | `145903f87adc4d929d5aa22a565868ed` |

两种应用保留各自的运行记录。普通客户端退出时的 Unity 清理遥测记录 `MemoryLeaks` / 2,100,589 bytes，详见冷启动 JSON 和 player.log。

## 画面与后续细修

[28 秒实际战斗录像](https://drive.google.com/file/d/1Dym2LPoyME4neP8ZUZZSXYNIsUxH4iIM/view?usp=drivesdk)与[近战截图](https://drive.google.com/file/d/1bAdwnCJQKF7SJGsF7o1r-N-SOrLitBSr/view?usp=drivesdk)已上传原私有 Google Drive。视频完整解码 840 帧并查看关键画面后，逐帧 PNG 已清理；普通客户端窗口截图保存在本地 `NormalSmoke/normal-client-window.png`。

右肘在极近的独立 Idle 特写中仍有一小片浅色折边，列为后续局部衣料细修。147 只平滑了右肘四圈的几何与权重；[局部对照](clothing/README.md)记录保真检查，本轮接入不将该折边标为已消除。

[本轮私有 Drive 目录](https://drive.google.com/drive/folders/1m2h3eHXd1QPwJ65PUvDfntvnmJGwggT3)已有录像、截图和说明。客户端 ZIP 全成员校验通过，保存在本地 `Builds/AssetResearch147/Frontier-Reckoning-147-macOS.zip`；连接器传输超过 300 秒超时，尚未生成云端文件。

## 来源与复现

- 头、手、眼来自 Andy Woodhead 的法国步兵，骨架来自同作者的英国步兵，两者均沿用既有 CC BY 4.0 署名；新衣与蒙皮处理见 [146 服装说明](../146/clothing/README.md)和[145 原部件清单](../145/JANISSARY-BASE145.json)
- 高帽来自 icould 的免费 CC BY 4.0 `Janissary Helmet`，减面、UV、材质和拟合沿用 [145 高帽来源](../145/HAT-ASSET145.md)
- 长衣造型沿用 [145 年代与馆藏依据](../145/JANISSARY-ART-BRIEF145.md)，1.50 m miquelet 火枪为本项目制作，见 [146 火枪来源与结构](../146/weapon/README.md)；馆藏图只作参考，不进入游戏贴图
- 九动作沿用既有英国前装枪动作适配及其各自来源通知；Kevin Iglesias 原始/派生动作二进制留在本地忽略目录，Laguna 来源与修改见 [Laguna 署名](../LAGUNA-ATTRIBUTION.md)。人物许可不改变动作素材的既有许可

复现先执行 [局部修复脚本](clothing/fix_elbow147.py)，然后沿用 [146 装配与图集导出](../146/README.md)，将输入/输出指向 `Builds/AssetResearch147`。`stage_review147.py`、`PrepareNative147.cs` 和 `native/` 完成隔离审查；`InstallJanissary147.cs` 负责验收后的本地安装。146 冻结文件保留，147 保存后读回保持头手眼、UV 与骨架。
