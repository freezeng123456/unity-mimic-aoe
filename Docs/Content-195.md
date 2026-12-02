# 195 小地图的探索和战争迷雾

单位走出去时，当前视野照亮地形，并显示视野里的敌军。单位离开后，地形保留为较暗的已探索区域，敌军标记随视野消失。此前普通小地图已区分三个状态，高对比模式把已探索区和当前视野画成了同样的颜色。本次在高对比模式中分别为陆地和水域设置了两档亮度。

![上排普通小地图，下排高对比模式。每排从左到右是出发前、到达时、返回后。](Showcase/minimap195-exploration.jpg)

测试从开局选中一名村民，在小地图上右键派他到未探索区，再右键派回。到达时能看到敌方长矛兵，返回后敌军标记消失，经过的地形仍能辨认。普通和高对比两种模式均读取了同一位置的小地图纹理。额外检查中的两项荷兰使者界面用例在 194 原代码上也以同样断言失败。

《帝国时代 3》将未揭开的黑区和已探索但失去视野的迷雾区分开来，原版说明书也描述了侦察者离开后敌方建筑的后续变化会被遮住。《烽岸纪元》目前在失去视野后隐藏敌方建筑，仍缺少对上次所见建筑状态的保留。 [决定版编辑器官方说明](https://support.ageofempires.com/hc/en-us/articles/8476566769556-Scenario-Editor-Interface) · [原版手册的探索与战争迷雾](https://manualzz.com/doc/54343380/games-pc-age-of-empires-iii-owner-manual#:~:text=Whenever%20your%20Explorer%20party)

48 项定向 PlayMode 检查通过。普通 Mac 客户端启动后运行舰队演练，并正常退出。应用签名与 ZIP 文件内容已核对。本地候选包为 `Builds/Minimap195/Frontier-Reckoning-195-macOS.zip`。 [195 验收记录](Evidence/195/acceptance.json)
