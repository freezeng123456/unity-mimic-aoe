# 法国早期步兵 148

法国 II–III 时代已接入灰白及膝长衣、紫色翻袖、三角帽与前装燧发枪，IV–V 继续使用 143 的后膛枪人物。新衣帽武器采用本项目制作的免费资产，头、手、眼和骨架复用已有署名来源；实际战斗中使用九个完整动作槽。

造型依据为约 1750 年 Flandre 步兵图版及法国陆军博物馆 1717 型火枪馆藏。馆藏照片仅供研究，不进入游戏贴图。具体依据见 [年代与参考](FRENCH-EARLY-BRIEF.md)、[衣服](clothing/README.md)、[三角帽](hat/README.md)及[火枪](weapon/README.md)。

## 完整人物与动作

整人 21,690 三角，火枪 3,040 三角，共 24,730 三角；保留 67 骨架、原头手眼的几何和 UV。新外衣为连续肩袖和衣片，衣摆随腿部蒙皮，三角帽采用连续帽檐，枪长 1.59 m。

Unity 导入后的 9 组动作 × 5 相位全部通过，45 个姿态样本无骨骼比较失败。检查并实际查看了持枪行走、前装装填和游戏交战画面。极近视距的袖口和衣褶仍较粗，后续材质与轮廓细修继续处理。

## 实景验收

28 秒、840 帧的受控法国对奥斯曼交战通过真实游戏命令和正常战斗模拟推进：72 条命令接受，0 拒绝，0 模型或动作回退，HP 核对 0 错误。新法军实际移动、射击、装填、近战和死亡，远射与近战均造成实际伤害；双方指定单位和建筑攻击继续有效。

录像是脚本下达真实命令的受控片段。它覆盖整人动作与战斗呈现，普通经济生产到整局结束、400 人规模另行验收；后者继续按用户要求暂缓。

普通 148 客户端冷启动通过：法国对奥斯曼，1280×720，Autoplay ×4；墙钟 21.11 秒、对局推进 52.60 秒、1,117 个事件，正常 Quit、退出码 0。实际窗口和退出报告已读回；退出时 Unity 清理遥测记录 2,100,984 bytes，保存于 `NormalSmoke/smoke.json`。

原始记录保存在本地忽略目录 `Builds/AssetResearch148/`：`UnityAudit/key-poses.json`、`Native/Encounter/acceptance.json`、`local-acceptance.json` 和 `installation.json`。受控应用 GUID 为 `6e711a57b2534a028404a2a19eff4b50`，普通应用 GUID 为 `5c41b2c100bc4a63a0c2f2feab52cfbd`。关键结果汇总见 [RESULTS.json](RESULTS.json)。

录像全量解码 840 帧通过并查看解码样本后，已清除原始逐帧 PNG，保留 MP4、关键截图和命令/伤害记录。[交战截图](https://drive.google.com/file/d/1dEPaFsn-4yCm8nCjox0egVtyDIjcek84/view?usp=drivesdk)已上传原项目下的[私有 Google Drive 148 目录](https://drive.google.com/drive/folders/1vnOzk1MX9KBS0gZflu5QtWdv9MlHOvqC)，元数据读回大小与父目录一致，保持非共享。

本地录像为 `Builds/AssetResearch148/French-Ottoman-Battle148.mp4`；连接器传输在 300 秒超时，尚无云端视频文件。普通客户端包 `Builds/AssetResearch148/Frontier-Reckoning-148-macOS.zip` 为 169,301,741 bytes，622 个非目录 ZIP 成员 CRC 与 301 个 App 文件/链接哈希全部通过，保留本地交付。旧 143/144 客户端和 148 受控播放器已退役，当前普通客户端 148、回退 147；源模型、动作、贴图和复现脚本保留。

## 安装与复现

`assemble_character148.py` 组合衣服和帽子，`export_character148.py` 烘焙图集并导出完整人物；`stage_review148.py` 复用已有 warm Unity 工程和 146 导入器。先完成导入/动作准备，再用独立 Unity 进程执行 `PrepareNative148.ReviewAndBuild`，避免新生成动作的内存缓存影响检查。

`InstallFrenchEarly148.cs` 在实景验收后安装到忽略目录 `Assets/LocalArt/FrenchEarly`，以 GUID 和文件哈希复用既有依赖；只替换法国 II–III 时代，保留英国、奥斯曼与法国 IV–V 的既有映射。64 条文件处理记录通过读回检查。

头手眼和英国骨架沿用 Andy Woodhead 的 CC BY 4.0 来源及署名；前装动作复用 `BritishComplete138` 中的既有 Kevin Iglesias 与 Laguna 派生片段，各自通知继续有效。Kevin 原始及派生动作二进制只留本地，公开仓库保留适配脚本和来源说明。人物许可不会替代动作许可；公开源码干净克隆仍使用旧外观回退。
