# 158 荷兰银行与开局聚落

银行用红砖、白石钟形山墙、深色屋顶和金色天平。住宅采用阶梯山墙与挑梁，城镇中心采用浅色石墙与圆顶塔，市场以带秤台的木廊连接称重塔。四座建筑分五阶段施工，完工后由随地形铺设的红砖路接通入口。

《帝国时代 III：决定版》的荷兰银行通过食物和木材投资取得自动钱币收入，荷兰村民以钱币训练。项目已有这条经济路线。银行选中面板现在显示产币速率和已占用名额，施工时显示进度。己方名额计入在建银行，与建造限制一致。 [原版荷兰文明](https://www.forgottenempires.net/age-of-empires-iii-definitive-edition/civilizations/dutch)

钟形和阶梯山墙参考阿姆斯特丹 17 世纪住宅。银行是为游戏绘制的独立建筑，历史上的阿姆斯特丹汇兑银行设在市政厅。市政厅与市场分别取材于达姆广场旧市政厅和 De Waag 称重所。 [阿姆斯特丹住宅](https://www.amsterdam.nl/stadsarchief/stukken/grachten-torens/gouden-bocht/) · [汇兑银行](https://www.amsterdam.nl/stadsarchief/canon-amsterdam-2008/1609-wisselbank/) · [市政厅](https://www.paleisamsterdam.nl/en/discover-palace/new-town-hall-amsterdam/) · [称重所](https://www.amsterdam.nl/stadsarchief/amsterdam-city-archives/exhibitions/amsterdam-work-art/do-you-see-what-they-saw-15-locations/kopie-uitzicht-waag/)

## 同局验收

Frontier 种子 42，荷兰对英国。从 I 时代出发，预置资源后实际付费建住宅与市场，选择 Banking Houses 升至 II 时代，再付 350 食物和 350 木材建银行。银行完工后，将初始钱币余额归零以隔离收入来源，等实际产币达到 100，再花这笔钱从城镇中心训练一名村民。两版的付款、进度、收入、单位身份、镜头与模拟步数一致。

39 项定向 PlayMode 检查覆盖四座建筑的施工、轮廓、占地和跨时代更新。实际对局检查四处入口均接入砖路，砖路没有碰撞体，银行面板从 `Construction 26 %` 变为 `Coin +2.7/s`，两个阶段均显示 `Banks 1 / 4`。

普通 macOS 客户端冷启动荷兰对英国，推进 304.61 秒后正常退出。AI 的银行于 277.91 秒完工，记录 28 次产币事件，合计 72.09 钱币。实机窗口可看到银行与红砖街巷。ZIP 的 622 个文件成员通过 CRC，应用签名和文件哈希复核通过。

- [验收数据](RESULTS.json)
- 聚落对照图位于 `Builds/AssetResearch158/dutch-settlement-comparison.jpg`
- 银行施工图位于 `Builds/AssetResearch158/dutch-bank-construction.jpg`
- macOS 包位于 `Builds/AssetResearch158/Frontier-Reckoning-158-macOS.zip`

复跑时将 `CaptureSettlement158.cs` 放进审查工程的 PlayMode 测试目录。分别设置 `FRONTIER_SETTLEMENT158_OUTPUT` 为基线和新版输出目录，运行 `Frontier.Tests.CaptureSettlement158.CaptureDutchOpening`。新版另设 `FRONTIER_DUTCH158_VERIFY=1`，检查建筑模型、入口铺路和实际选中面板。
