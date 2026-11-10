# 142 阔叶树实景接入

普通地图的两种阔叶树外观已换成 Poly Haven 的免费 Tree Small 02。分叉树干、层叠树冠与细叶使用原模型和贴图，替代原来的球状树冠；针叶树与萨赫勒金合欢保留原外观。运行资源位于 `Assets/Frontier/Resources/Environment142`，随源码保存。[来源和处理记录](REVIEW.md)及[运行文件哈希](PROVENANCE.json)一并保留。

每棵阔叶树共 11,933 三角面，三个网格与三种材质在实例间共享。树高等比设为 5.1 米、变化范围 ±5%，旋转由实体 ID 决定；没有修改资源量、寻路半径、实体坐标或随机数状态。叶片采用双面透明裁剪、法线、背光与覆盖率 mipmap。树枝原材质实际使用第二 UV 通道，导出时已把该有效坐标提升到 UV0；Unity 导入也已启用 FBX 原文件单位换算。

## 同机位实景对照

使用正常开局的 seed 42 边境地图，在时间 0 暂停后预热 30 帧，拍摄林缘近景和常规 RTS 视距各一张。前后客户端使用相同工具、镜头矩阵、灯光、规则、视野与完整模拟状态；129 个实体、105 个资源保持一致，没有为截图额外生成树木。两镜头分别为 6.8 和 26 的正交尺寸，均为 1280×720。

最终审查构建 GUID 为 `95c3b71dad4f4557a26a83bb0c5b895b`，回执 `referenceMatched=true`；完整世界摘要为 `692e8d084400faaab0bd319503de63a11b28a6751b8b22dea3663e36470e03a7`。各镜头包含 12 棵逻辑可见且与视锥相交的树，总三角面由 19,020 增至 112,287。这个计数包含原有针叶树，表示视锥相交对象的几何量，不是屏幕遮挡查询或性能成绩。

[私有 Google Drive：前后截图与法国步兵动作录像](https://drive.google.com/drive/folders/1EzpNjMhSFRXAH66C_NU_ap_SbkX0363K)。本地完整 PNG、相机、材质、网格、世界与模拟回执在 `Builds/AssetResearch142/Trees/native-before` 和 `native-after`。

## 验收与客户端

- 9 项 EditMode 检查通过：实际导入的网格、UV、法线、透明区域、材质通道、共享资源销毁安全和地图分支兼容。
- 22 项环境 PlayMode 检查通过：资源几何、树冠范围、点选标记、确定性变化及原有资源外观约束。
- 10 项输入点选检查通过：树冠近远点选、右键采木、迷雾、死亡资源与模型复用、单位和建筑选择。首轮 9 项通过，HUD 用例改从真实资源栏内部取点后单独复测通过；旧固定坐标已落在允许穿透的底部空白区，运行时输入逻辑没有修改。
- 普通客户端 `Builds/macOS/Frontier-Reckoning-142.app` 已构建，GUID `e904010540f24baba81700e3364f5c89`，本地临时签名的严格完整性检查通过。306 份运行代码与资源在审查工程和主工程间逐文件哈希一致。

第一次导入发现 FBX 单位与树枝 UV 通道问题，均保留失败日志并修复。EditMode 的通道检查改用 Unity 的 [ShaderUtil.GetShaderData](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/shaderutil)，直接检查已导入 shader 的通道，避免依赖尚未启用的渲染管线。最终结果分别见 `trees-editmode-complete.xml`、`trees-playmode.xml`、`trees-picking.xml` 中九项通过用例及 `trees-hud-picking-final.xml`。400 人性能验收仍按约定暂缓。

复现时把两份 `*VegetationReview142.cs` 放入现有可丢弃审查工程，其中构建脚本放 Editor 子目录。先执行 `ImportTrees142.Run`，再设置 `FRONTIER_VEGETATION_APP` 并执行 `BuildVegetationReview142.Build`。客户端接收 `-reviewOutput`；新版另传 `-reviewReference <旧回执>` 自动检查对照状态。原生截图完成后保留 PNG、回执与日志，删除一次性审查应用。

本轮专员分两批删除 42 个无用应用、符号备份和中间帧目录，合计约 4.33 GiB 文件数据；最终项目占用约 23.43 GiB。源码、原始素材、当前与回退客户端及验收记录保留。明细见本地 `Builds/Cleanup142-history-report.json` 和 `Cleanup142-final-review-report.json`。
