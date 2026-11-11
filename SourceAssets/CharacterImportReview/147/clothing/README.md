# 147 右肘局部候选

真实 Idle 0.50 的近肘对照中，袖子上缘小黑缝已闭合，下缘折角减小；本候选交由 147 Unity 流水线核对近景灰白片。

定位使用 146 ArmedIdle-50/Aim-50 截图、146 原始/烘焙 Blend、真实 Unity 骨骼变换与对象分色渲染。可见折边来自长袖肘段折叠，Hands_1 没有从该处穿出。Blender 的原材质和烘焙材质没有出现独立灰白面。

只平滑右袖肘附近四圈，共 72 个外层顶点及对应 72 个内层顶点；两次有界迭代同时平滑局部权重，内外层同步位移及权重，最大位移 14.84 mm。肩口、袖口、左袖和其余服装保持原样，不增加网格或骨骼。

交付：

- `Builds/AssetResearch147/Clothing/JanissaryClothed147.blend`
- `Builds/AssetResearch147/Clothing/idle-elbow-comparison147.png`（左 146，右 147，同姿势和相机）
- `Builds/AssetResearch147/Clothing/elbow-fix-report.json`
- `fix_elbow147.py`：从冻结 146 原始服装创建本候选，保存后重开检查并渲染
- `inspect_elbow147.py`：原材质与对象分色定位

保存后重新打开通过。Head_1、Hands_1、Eyeball1_1 及其余网格的几何、面材质索引、UV、顶点组和权重完整摘要相同；服装 AtlasUV146/GarmentUV 哈希相同，材质名与 Janissary146_ 对象前缀保留。骨架 67 骨，每顶点最多四个权重；真实 Idle/Aim 关节点位置误差约 5 μm。146 文件保持冻结。

候选 SHA-256：`b92c11c392a136736e14a5433dc3b22b19120cf9027c7bff4b6256c40a64d982`

本轮只交付上述一个候选，完成后冻结 Blend，未启动 Unity、未改生产源码、未提交 Git。
