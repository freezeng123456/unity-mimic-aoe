# 151 法国聚落材质

法国住宅和城镇中心采用灰泥、石板瓦、旧木和基石四组贴图。瓦片按屋坡和檐口排布，住宅增设木檐。墙脚以渐隐土层接到草地，门前土径贴合实际地形。原有五个施工阶段也使用新的木料和石材。[免费素材来源与转换](SOURCES.md)

《帝国时代 III：决定版》的团队将伸出轮廓的屋檐、材质和照明用于增强沙盘视角下的建筑辨识度。本轮用法国开局检验这三点，并以门前土径衔接草地。[官方美术访谈](https://www.ageofempires.com/news/the-art-of-aoe3de/)

## 验收

同一份审查脚本分别运行于 150 和 151。两次都从 Frontier 地图种子 42 的法国对奥斯曼开局出发，由同一名工人正常支付 100 木材建房，均在第 264 步完工。城镇中心、房屋、时代、灯光和固定镜头一致。分别采集住宅施工、完工住宅、城镇中心及游戏缩放下的聚落画面。

10 项 PlayMode 检查通过，覆盖对照场景、两种法国建筑的施工和回退、六个文明的建筑网格以及运行时网格回收。另以普通 macOS 客户端冷启动法国对奥斯曼开局，检查运行和正常退出。

墙面变化主要在近景可见。游戏距离下更容易看到瓦排、檐口和门前土径。此次对照覆盖法国住宅和城镇中心，其他建筑的材质与聚落风格留在差距路线图。

- 对照原图位于 `Builds/AssetResearch151/BaselineOpening` 和 `Builds/AssetResearch151/Final`
- macOS 包位于 `Builds/AssetResearch151/Frontier-Reckoning-151-macOS.zip`，150 可用于回退
- [验收数据](RESULTS.json)

重跑时将 `CaptureSettlement151.cs` 放入现有审查工程的 PlayMode 测试目录。设置 `FRONTIER_SETTLEMENT151_OUTPUT`，执行 `Frontier.Tests.CaptureSettlement151.CaptureActualFrenchOpening`。对照两边使用同一脚本。
