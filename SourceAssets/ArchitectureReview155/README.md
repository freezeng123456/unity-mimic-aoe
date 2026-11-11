# 155 奥斯曼开局建筑与街巷

奥斯曼住宅采用外挑木窗，城镇中心使用红瓦低拱廊，兵营门口配有器械架与操练靶，清真寺使用细塔和分片铅灰穹顶。四类建筑按进度显示备料、立架、半墙与屋架、封顶和完工。清真寺的施工阶段可看到穹顶木肋与下方支撑。浅土色街巷连接这些完工建筑，门口被相邻地基挤窄时可从入口一侧绕行。

奥斯曼清真寺的中心穹顶、细长宣礼塔和有顶拱廊参考了大都会艺术博物馆的建筑史资料。《帝国时代 III：决定版》将专属村民改良放在奥斯曼清真寺，本项目用同一开局验证建筑与这一经济路线。 [大都会艺术博物馆](https://www.metmuseum.org/essays/the-art-of-the-ottomans-before-1600) · [《帝国时代 III：决定版》奥斯曼更新说明](https://www.ageofempires.com/news/aoe3de-baseline-update/)

## 同局验收

同一脚本分别运行于 154 与 155。Frontier 种子 42，奥斯曼对法国。预置资源后实际支付 100 木材建清真寺、100 木材建住宅，支付 75 木材完成 Millet System。升级将本项目的自动招工间隔从 55 秒降到 50 秒，城镇中心随后自动招来一名村民。升至 II 时代后，支付 200 木材建兵营并训练出一名奥斯曼近卫军。两次的建筑坐标、阶段、灯光、镜头、单位编号与模拟步数一致。

22 项定向 PlayMode 检查通过。画面脚本核对四座建筑入口都有街巷覆盖，其他检查覆盖四类奥斯曼建筑与六类法国建筑的施工、建筑边界、建筑随时代刷新、攻击选定建筑，以及法国街巷的地基绕行、隔河与迷雾表现。奥斯曼村民仍使用旧人物外观。

普通 macOS 客户端从 I 时代冷启动奥斯曼对法国。约 1 分钟时，实机画面显示 AI 建好的清真寺与城镇中心之间已有街巷。对局推进 61.10 秒后正常退出。ZIP 的 622 个文件成员通过 CRC 检查，应用文件哈希与签名复核通过。

- [验收数据](RESULTS.json)
- 原图位于 `Builds/AssetResearch155/Baseline` 与 `Builds/AssetResearch155/Final`
- macOS 包位于 `Builds/AssetResearch155/Frontier-Reckoning-155-macOS.zip`

重跑时将 `CaptureSettlement155.cs` 放入现有审查工程的 PlayMode 测试目录。设置 `FRONTIER_SETTLEMENT155_OUTPUT` 并运行 `Frontier.Tests.CaptureSettlement155.CaptureOttomanOpening`。在新版加上 `FRONTIER_REQUIRE_OTTOMAN_STREETS=1`，启用四处入口的街巷检查。
