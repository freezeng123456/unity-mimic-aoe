# 157 英国庄园、城镇中心与市场

英国庄园改为石基上的半木构住宅，包含外挑二层、横翼、双砖烟囱与陡坡陶瓦。城镇中心用三拱门廊、红砖上层和钟楼表达公共建筑的尺度。市场改为八角木亭，挑檐下摆布卷和柜台。三座建筑都显示备料、立架、半墙与屋架、封顶、完工五个阶段，完工后入口能接入同一条随地形铺设的街巷。

《帝国时代 III：决定版》的英国庄园完工送一名村民。项目原有这条规则，本轮给庄园独立轮廓，并用真实建造和招工复验。庄园参考德比郡半木构住宅和 Pevensey Old Mint House 的横翼及砖烟囱。市场参考 1609 年的 Dunster 八角羊毛市场。城镇中心的下层拱廊参考 Abingdon County Hall。建筑网格为项目制作，使用现有材质。 [原版英国文明](https://www.forgottenempires.net/age-of-empires-iii-definitive-edition/civilizations/british) · [德比郡 The Hall](https://historicengland.org.uk/education/schools-resources/educational-images/the-hall-church-lane-somersal-herbert-derbyshire-ioe01-12209-24) · [Old Mint House](https://historicengland.org.uk/listing/the-list/list-entry/1284471) · [Dunster Yarn Market](https://www.english-heritage.org.uk/visit/places/dunster-yarn-market/history/) · [Abingdon County Hall](https://www.english-heritage.org.uk/visit/places/abingdon-county-hall-museum/history/)

## 同局验收

Frontier 地图种子 42，英国对荷兰。两版在相同坐标、灯光和镜头下分别运行同一组指令。预置资源后，实际扣 135 木材建庄园并招来一名村民，扣 100 木材建市场，再以 130 钱币购入 100 木材。两次的建造进度、出生点、资源变化和模拟步数一致。新版三座建筑入口都能接入街巷，街巷没有碰撞体。

35 项定向 PlayMode 检查通过，覆盖三座建筑的五阶段施工、各时代建筑占地、六文明轮廓、升时代外观变化、指定建筑攻击以及街巷绕行和迷雾规则。旧地面测试对 `_NORMALMAP` 的断言在 156 基线同样失败，独立记录在 `Builds/AssetResearch157/baseline-ground.xml`。

普通 macOS 客户端从 I 时代冷启动英国对荷兰，在实机窗口显示新城镇中心，对局推进 104.50 秒后正常退出。ZIP 的 622 个文件成员通过 CRC，应用文件哈希与签名复核通过。

- [验收数据](RESULTS.json)
- 对照图位于 `Builds/AssetResearch157/british-settlement-comparison.jpg`
- 庄园施工图位于 `Builds/AssetResearch157/british-manor-construction.jpg`
- macOS 包位于 `Builds/AssetResearch157/Frontier-Reckoning-157-macOS.zip`

复跑时将 `CaptureSettlement157.cs` 放进审查工程的 PlayMode 测试目录。分别设置 `FRONTIER_SETTLEMENT157_OUTPUT` 为基线和新版输出路径，运行 `Frontier.Tests.CaptureSettlement157.CaptureBritishOpening`。新版额外设置 `FRONTIER_BRITISH157_VERIFY=1` 检查三座建筑的模型和路面。
