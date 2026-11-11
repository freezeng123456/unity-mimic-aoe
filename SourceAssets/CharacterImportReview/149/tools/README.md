# 149 劳动工具

斧、镐、锤和采集篮为本项目原创网格与 1K 图集，分别为 476、228、316、4,356 三角。弯曲木柄、带刃口的锻铁头、篮壁、编织条和提手合并为每工具一个网格，使用共享木、铁、藤和皮革图集。没有新增下载或采购。

源文件与 FBX 在本地 `Builds/AssetResearch149/Tools`。四个根分别为 `ToolAxe149`、`ToolPick149`、`ToolHammer149`、`ToolBasket149`，握持点 `Grip0` 在原点，`HandleUp` 和 `BladeOut` 标记分别位于 Blender +Z 和 +X 方向 10 cm 处；同名标记带 Blender 自动数字后缀。米制，FBX `forward=-Z/up=Y`，Unity 根据标记实测转换方向和尺度。斧/镐/锤挂右手，篮挂左手；实际握持位置和动作接触由人物整合流程检查。

保存重开和 FBX 独立读回通过，最大顶点往返误差 8.95e-8 m，四工具的三角数、UV 和源文件哈希一致。已经查看实际渲染并修正篮壁中部编织条被遮盖的问题。原始记录为 `authored.json`、`readback.json` 和 `tools-preview.png`。

以 Blender 后台、2 线程运行 `build_tools149.py` 生成，独立运行 `verify_tools149.py` 复核；源 Blend 保存时四工具均位于原点，排列展示只发生于临时渲染场景。
