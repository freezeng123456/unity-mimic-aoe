# 159 荷兰 Fluyt

荷兰从 II 时代可在完工码头付 300 木材和 200 钱币建造 Fluyt。该船占 4 人口，耗时 56 秒，同时最多拥有或排训三艘。18 人口的舱位可运送陆军。船体有鼓起的水线、内收的上部、三桅和升高的艉部，取材于荷兰历史上的 Fluyt。 [荷兰海运史](https://www.rijksmuseum.nl/en/collection/node/Transport-by-Water--0549b4fece1a448290a1949dd76f1e76) · [1642 年船型版画](https://www.rijksmuseum.nl/nl/collectie/object/Een-fluitschip-1642--08d94dac2aacb4dc0a88f63d8f094c83)

停船靠近可见且有空位的岸边后，选中 Fluyt 并点 **RECRUIT TROOPS**。可选荷兰当前时代能招募的兵营步兵和马厩骑兵，沿用各兵种费用、时间和人口。驻锚期间暂停航行与开火。岸边被堵或住房不足时，付费队列等候交付。可清出空位或取消未交付的队列，取消会退款并释放预留人口。新兵从同一片合法岸面登岸，现有载运命令可以再将他们运到对岸。 [原版荷兰文明](https://www.forgottenempires.net/age-of-empires-iii-definitive-edition/civilizations/dutch)

## 验收

受控 River 对局从 I 时代出发，预置资源后实际付费升 II 时代，工人步行至河边付费建码头，再从码头付费建成 Fluyt。原生输入选中船只并点开征募面板，付费征募一名长矛兵和一名骠骑兵。两人均实际登岸，之后同一名骠骑兵实际登船并在对岸下船。

定向检查覆盖文明、时代、三艘上限、在建占用、费用、锚定禁航和停火、岸面受堵、正常取消、读档与两岸载运。最终批次的 57 项 EditMode 和 15 项 PlayMode 检查通过，包括荷兰 AI 的定向付费造船。另有四项旧水军检查在 158 基线复现同样的失败，记录在 `Builds/AssetResearch159/baseline-water.xml`。

普通 macOS 客户端在 River 地图冷启动荷兰对英国，双方升至 II 时代，对局推进 296.31 秒后正常退出。这局的事件没有 Fluyt 下水记录，实际下水与征募证据来自上述受控对局。压缩包内容和应用签名复核通过。

- [验收数据](RESULTS.json)
- 三段实景位于 `Builds/AssetResearch159/Voyage/`，对照图为 `Builds/AssetResearch159/fluyt-voyage.jpg`
- macOS 包位于 `Builds/AssetResearch159/Frontier-Reckoning-159-macOS.zip`

可运行 `Frontier.Tests.DutchFluytTests` 与 `Frontier.Tests.DutchFluytInputTests` 复验。原生输入测试设置 `FRONTIER_FLUYT159_OUTPUT` 时会保存实景和行程数据。
