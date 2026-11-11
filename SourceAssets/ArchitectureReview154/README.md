# 154 法国聚落街巷

附近完工的法国建筑会自动连出街巷。城镇中心与市场周边优先使用较宽的路，普通建筑之间使用窄路。街巷从门前土径接出，沿地形贴合，绕开已知地基、树木、矿石和桥头。分隔的河岸各自成片。拆除端点会撤掉相应路段。敌方街巷需要两端建筑同时处于视野内。

《帝国时代 III：决定版》改进了地表材质的混合。本项目用相同的视觉思路处理街巷与草地的过渡。街巷由展示层根据完工建筑生成，单位沿用现有寻路规则。 [官方地形访谈](https://www.ageofempires.com/news/interview-joss-ellis/)

## 验收

以 153 版的 Frontier 种子 42 法国对奥斯曼 III 时代聚落为基准。新版沿用相同的付费升时代、建造和训练指令，建筑坐标、资源扣除、单位编号、模拟步数和镜头一致。图中可看到城镇中心通向铸炮厂的街巷，以及住宅、兵营和市场一侧的窄路。

6 项定向 PlayMode 检查通过。新增检查覆盖施工地基绕行、拆除后回收街巷网格、敌方可见性、13 米近邻隔河和同岸坡地的贴合。测试同时核对街巷无碰撞体，生成时单位寻路版本保持一致。

普通 macOS 客户端冷启动法国对奥斯曼开局，推进 61.10 个对局秒后正常退出。安装包的 622 个文件成员通过 CRC 校验，解包后的应用内容与本地应用哈希相符。

- [验收数据](RESULTS.json)
- 153 基准画面位于 `Builds/AssetResearch153/Final`，154 画面与两张对照位于 `Builds/AssetResearch154`
- macOS 包位于 `Builds/AssetResearch154/Frontier-Reckoning-154-macOS.zip`

重跑画面时，将 153 场景脚本复制到审查工程的 PlayMode 测试目录。把最后一批单位训练完成后的 `yield return null` 改为 `yield return new WaitForSecondsRealtime(.42f)`，让展示层完成一次街巷刷新。模拟在等待时保持相同状态。设置 `FRONTIER_SETTLEMENT153_OUTPUT` 并执行 `Frontier.Tests.CaptureSettlement153.CaptureFrenchCavalryAndArtillery`。 [153 场景脚本](../ArchitectureReview153/CaptureSettlement153.cs)
