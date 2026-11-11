# 152 法国兵营和市场

兵营以低宽石板屋顶、宽门和成对器械架区分住宅。市场用两片不同颜色的布棚围出中央通道，棚下各设柜台。两栋楼与住宅、城镇中心共用灰泥、石板和旧木材质，入口沿地形接入土径。建造时依次显示备料、木架、半墙与屋架、封顶和完工。

《帝国时代 III：决定版》的美术团队用突出的屋檐和略夸张的轮廓提高俯视辨识度。本轮借鉴这项原则，让市场的布棚和兵营的低屋顶在普通镜头下可见。 [官方美术访谈](https://www.ageofempires.com/news/the-art-of-aoe3de/)

## 验收

同一脚本分别运行于 151 和 152。在 Frontier 地图种子 42 的法国对奥斯曼开局中，预置资源后实际升到 II 时代，支付 200 木材建兵营、100 木材建市场。再用市场支付 130 钱币买入 100 木材，通过兵营训练出火枪兵。两次的建筑位置、模拟步数、光照和镜头相同。四张对照覆盖施工中、兵营近景、市场近景与聚落远景。

14 项 PlayMode 检查通过，覆盖四类法国建筑的施工和回退、六个文明建筑的几何边界、时代变更时建筑刷新、指定建筑攻击和网格回收。普通 macOS 客户端冷启动法国对奥斯曼开局，推进 51.60 个对局秒并正常退出。

市场布棚在远景最容易辨认，兵营的器械架主要在近景可见。建筑入口各有土径，聚落仍缺少连续街巷。

- [验收数据](RESULTS.json)
- 截图保存在 `Builds/AssetResearch152/Baseline` 和 `Builds/AssetResearch152/Final`
- macOS 包位于 `Builds/AssetResearch152/Frontier-Reckoning-152-macOS.zip`

重跑时将 `CaptureSettlement152.cs` 放入现有审查工程的 PlayMode 测试目录。设置 `FRONTIER_SETTLEMENT152_OUTPUT`，执行 `Frontier.Tests.CaptureSettlement152.CaptureActualFrenchProduction`。
