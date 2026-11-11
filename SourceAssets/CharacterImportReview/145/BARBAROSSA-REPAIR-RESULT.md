# Barbarossa 接触分离原型：视觉失败，停用

**这版几何分离不能用于角色动画，已停止绑定路线。** 抬臂图出现肩袖撕裂、原左手残留腰间、移动臂仅带走部分手腕和手部，以及悬浮碎片。失败派生 Blend（31,635,188 bytes）完成读回后已删除，不作为后续修复基底。

原手背、指节和弯曲手指有真实可见表面；贴刀柄、腰带的掌侧没有完整独立壳体。原件的 UV 缝分块也不等于手、刀和衣服零件。仅凭空间区域与最近骨段无法可靠分出完整左手和连续袖子。

本次实际进行了网格面分离，尝试补手臂与衣服隐藏开口，再将三段诊断骨架限定在分出的臂网格内。没有减面、修改原图片或用整个身体的自动权重掩盖接触。失败来自**几何分区和补面不足**：掌指部分仍归属身体，肩腋边界没有形成连续封闭表面。不能继续给这一版加权重或安装到生产角色。

| 读回项 | 结果 |
| --- | --- |
| 原网格分析基线 | 按 1e-6 位置归并后有 32 条开放边、36 条多面共边 |
| 补面后身体 | 302 条开放边、34 条多面共边 |
| 补面后左臂 | 332 条开放边、2 条多面共边 |
| 分出刀组件 | 410 条开放边；补面尝试没有成功封闭 |
| 抬臂 / 支撑准备目标 | 臂顶点最大位移 0.4360 / 0.4342 m；外观均失败 |
| 身体、刀顶点实际位移 | 三个姿势逐顶点 evaluated mesh 读回为 0；这只说明错误选区与主体隔离，不代表解剖或动画合格 |
| 原件 GLB | 前后 SHA256 均 `4e55ddc98b458536cfbf60e0ffa050b1f15615de33d4d65f41730241e870873b` |
| 原嵌入贴图 | 三图 SHA256 与 144 审查一致；未改脸、原图或原 GLB |

证据保存在 `Builds/AssetResearch145/BarbarossaRepair/`：

- `original-contact-front.png`、`original-contact-left.png`：原手、刀和腰部接触近景
- `repair-neutral.png`、`repair-raised-arm.png`、`repair-support-ready.png`：失败原型三个姿势，后一张是左臂支撑目标测试，不是合格持枪动作
- `failure-audit.json`：开放边、原件基线、分区探针、实际顶点位移、原图与原件哈希、派生 Blend 删除记录
- `repair-report.json`、`repair.log`、`failure-audit.log`：分离、补面、诊断骨架与失败过程

角色主线改用已验证头手与新制近卫军长衣。如果日后重新使用 Barbarossa 整体角色，应从原 GLB 开始，人工沿完整肩—腋—袖—腕—掌指边界分区，重建连续掌侧和腰部隐藏表面，先通过独立抽离及闭合面检查，再做绑定和 LOD。本次失败分割不复用。

原来源与署名沿用 144 审查：[monomerr / Barbarossa](https://sketchfab.com/3d-models/barbarossa-90c4a3527fc540f7b45bf40a21df1438)，CC BY 4.0，作者标注 Meshy 来源。这里保留的是修改实验记录，没有生成可发布角色。

重现失败实验使用 `repair_barbarossa.py`；随后运行 `audit_failed_repair.py -- --cleanup` 测量并删除重建出的失败 Blend。均通过 Blender `--background --disable-autoexec -t 2 --python-exit-code 1 --python` 执行。本轮不涉及 Unity 运行资源。
