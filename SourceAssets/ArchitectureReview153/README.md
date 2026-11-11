# 153 法国马厩和铸炮厂

马厩有横向屋脊、两个开敞马位、饲料堆和饮水槽，侧栏围住院子，中央留出入口。铸炮厂用高低两座砖烟囱、石拱装卸口和院内车轮表达用途。两座建筑的木架、半墙和横向屋架按施工进度出现，入口土径沿地形渐隐。

《帝国时代 III：决定版》通过屋檐和略夸张的轮廓区分沙盘视角中的建筑。本轮让马厩的开间和铸炮厂的烟囱在同一个法国聚落中各有明确的形状。 [官方美术访谈](https://www.ageofempires.com/news/the-art-of-aoe3de/)

## 同局验收

同一脚本分别运行在 152 和 153。Frontier 种子 42，法国对奥斯曼。预置资源后用正常指令升到 II、III 时代，支付 200 木材建马厩、300 木材建铸炮厂，再分别训练出胸甲骑兵和火炮。两次的建筑坐标、施工进度、资源扣除、单位编号、模拟步数、光照与镜头一致。两座建筑各在约 62% 时截图，完工后拍摄两张近景和一张聚落远景。

16 项 PlayMode 检查通过，覆盖法国六类建筑的施工与回退、六个文明建筑的几何边界、建筑随时代刷新、指定建筑攻击及网格回收。对照画面中的成品炮和骑兵均来自付费生产。近景中的马位、石拱和炉台较清楚，远景主要依靠开敞正面和双烟囱区分。

普通 macOS 客户端从 I 时代冷启动法国对奥斯曼开局，推进 61.40 个对局秒并正常退出。ZIP 的 622 个文件成员通过 CRC 核对，包内应用文件哈希与应用一致。

- [验收数据](RESULTS.json)
- 截图原图位于 `Builds/AssetResearch153/Baseline` 和 `Builds/AssetResearch153/Final`
- macOS 包位于 `Builds/AssetResearch153/Frontier-Reckoning-153-macOS.zip`

重跑时将 `CaptureSettlement153.cs` 放入现有审查工程的 PlayMode 测试目录。设置 `FRONTIER_SETTLEMENT153_OUTPUT`，执行 `Frontier.Tests.CaptureSettlement153.CaptureFrenchCavalryAndArtillery`。
