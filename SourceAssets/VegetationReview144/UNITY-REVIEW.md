# 144 针叶树林实景接入

普通地图中的旧层叠几何松树已换成 Poly Haven 的免费冷杉原模。采用作者 C_LOD1 的自然分枝和针叶，每棵 11,074 三角面、两个共享网格；七张原贴图、网格与材质随源码保存。142 阔叶树和萨赫勒相思树继续沿用各自外观。[来源与处理](REVIEW.md)记录 CC0 许可、原包与导出步骤。

同一正常开局、seed 42、时间 0 的前后对照已完成。林缘近景和常规 RTS 视距均为 1280×720；相机矩阵、灯光、迷雾、规则和完整模拟状态一致，129 个实体、105 个资源没有改变。两个镜头各有 12 棵逻辑可见且与视锥相交的树，总三角面由 112,287 增至 140,619。该计数用于描述画面几何量，不是性能成绩。

旧资源构建 GUID `09d672afe5524dff854a7394369a196a`，新资源构建 GUID `03ceced5f1264e55a24eeae1b268d783`。共同世界 SHA-256 为 `692e8d084400faaab0bd319503de63a11b28a6751b8b22dea3663e36470e03a7`，新资源回执 `referenceMatched=true`。运行资源与主工程逐文件读回一致。

46 项定向检查最终通过：13 项 EditMode、33 项不同 PlayMode 用例，覆盖实际导入的 UV、法线、切线、独立针叶透明覆盖、共享资源销毁安全、环境资源与真实输入。新增输入用例明确找到 `Authored conifer 144` 实例，验证近远树冠点选、探索迷雾遮挡和右键采木，避免只测到阔叶树。

首轮一项面积断言使用了 FBX 网格的局部坐标，忽略导入节点的单位变换。检查改为统一的模型空间米制后通过，保留原 `>1e-17` 阈值和源网格；其余资源阈值未改，首次失败 XML 保留。最终去重结果与各 XML 哈希见 `UNITY-REVIEW.json`。

前后截图和说明存入[原项目私有 Google Drive 的 144 目录](https://drive.google.com/drive/folders/1nRTEYcN1xpxCW4OYTH8MkxUwMLrmLh3b)。本地原图及相机、材质、网格和世界回执在 `Builds/AssetResearch144/Conifers/native-before`、`native-after`；使用既有 `BuildVegetationReview142` / `NativeVegetationReview142` 工具，仅更换资源和输出路径。

普通客户端已构建为 `Builds/macOS/Frontier-Reckoning-144.app`，GUID `d5bfb417fb9b49608f17b03e7e65b0c4`，本地 ad-hoc 签名严格检查通过。云盘六个文件的名称、字节数、父目录和私有状态已读回；记录在 `Builds/AssetResearch144/drive-delivery-readback.json`。客户端保留当前 144 和上一版 143，重复审查程序在证据保存后清理。

[并行空间清理](../../Docs/Storage-Cleanup144.md)删除 8 个过期或重复目标，共 0.964 GiB；原模型、原图、截图、视频和测试回执保留。

同轮法国装填转移动的[真实资产密集采样](../CharacterImportReview/FRENCH-TRANSITION144.md)确认原 100 毫秒混合正常，无需修改动画运行时。奥斯曼 [Barbarossa 原包](../CharacterImportReview/OTTOMAN-AUDIT144.md)的脸、纹理和 UV 可用，但左手扶刀处连着衣服，仍需拆接触、补面和绑定，未替换游戏人物。
