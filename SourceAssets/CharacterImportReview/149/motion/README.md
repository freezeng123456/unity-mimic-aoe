# 149 村民劳动动作

本轮选用真实的砍木、挖土和锤击捕获，以及已有 Laguna 采集动画。动作先在原骨架预览，再转换到共用 67 骨架。原始动作、FBX、姿态矩阵与预览图保存在被 Git 忽略的 `Builds/AssetResearch149/Motion`；本目录提交转换代码、来源、许可和选段记录。

## 来源与许可

- [CMU Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/)：官方允许用于研究和商业产品，禁止把原数据或转换后的数据作为数据商品直接转售。不是 CC0。数据库由 NSF EIA-0196217 资助；本项目保留 CMU 来源说明
- [Subject 80 官方动作表](https://mocap.cs.cmu.edu/search.php?subjectnumber=80)：本次只下载 `80.asf` 和五个 AMC；表内明确标注 60 fps。`80_71` 为 chopping wood；`80_05` 为 digging a hole；`80_07` 为 hanging picture。`80_09` 和 `80_20` 是备查的种植动作，未列入本轮烘焙
- [CMU FAQ](https://mocap.cs.cmu.edu/faqs.php)：ASF 长度和 root 平移乘 `(1 / .45) × 2.54 / 100 = .056444444…` 转成米；手指未被捕获，不能把这些通道当成真实抓握记录
- [CMU 官方工具页](https://mocap.cs.cmu.edu/tools.php)链接的 [James McCann AMC viewer](https://graphics.cs.cmu.edu/software/amc_viewer.r1806.tar.gz)仅用于检查 ASF 旋转顺序；本项目自行编写转换器，没有运行该下载程序
- [Records of the Laguna Retreat](https://opengameart.org/content/records-of-the-laguna-retreat-assets)，作者 [ed3800](https://ed3800.itch.io) 与 [Croomfolk / YuriNikolai](https://opengameart.org/users/yurinikolai)，[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/)。本轮使用原始 `human_male_gathering`，修改为带约束求值的骨架 FBX、Humanoid 重定向、接地和站位校准。单独的 Laguna 身体动作及其改编继续按 CC BY-SA 4.0 管理；其余作者信息见 [既有 Laguna 署名](../../LAGUNA-ATTRIBUTION.md)
- 手指握持复用既有 [Kevin Iglesias Human Soldier Animations FREE](https://kevdev.itch.io/human-soldier-animations-free) 的 `Human@ObjectGripHands01`，仅覆盖左右手指。其许可与 CMU / Laguna 来源分别记录，含该层的混合动画继续留在本地忽略目录，不按 CC0 或统一 CC BY-SA 发布

## 实际选段

原 AMC 帧从 1 开始，Unity 的动画时间从 0 开始，换算为 `(frame - 1) / 60`。以下时间均为未变速源动画的秒数。

| 用途 | 源动作 | 原帧 | 起止时间 | 时长 | 循环末端混合 |
|---|---|---:|---:|---:|---:|
| GatherAxe | CMU 80_71 砍木 | 643–749 | 10.700–12.466667 | 1.766667 | 0.10 s |
| GatherPick | CMU 80_05 挖土 | 555–723 | 9.233333–12.033333 | 2.80 | 0.12 s |
| GatherBasket | Laguna gathering | 1–19，24 fps | 0–0.75 | 0.75 | 原循环末帧精确闭合 |
| BuildHammer | CMU 80_07 挂画前段锤击 | 625–652 | 10.400–10.850 | 0.45 | 0.05 s |
| AxeMeleePrepare | CMU 80_71 同一周期 | 643–721 | 10.700–12.000 | 1.30 | 不循环 |
| AxeMeleeStrike | CMU 80_71 同一周期 | 721–741 | 12.000–12.333333 | 0.333333 | 不循环 |
| AxeMeleeRecover | CMU 80_71 同一周期 | 741–749 | 12.333333–12.466667 | 0.133333 | 不循环 |

`80_71` 双手平均高度在帧 721 达峰值 1.787 m，最快下击约在 731–732；741 以后转为低位减速，到 749 达低点 0.774 m，因此在 721 和 741 切分近战三段。源没有工具接触记录，741 是观察到的下击终段界点，游戏命中仍由已有动作相位控制。

`GatherPick` 明确是挖土改编，有下探、提起和横向动作，不把它标成原生镐采矿捕获。`80_07` 使用前段连续小锤击，避开后面的弯腰和挂画。Laguna gathering 是低位弯腰采集循环。`80_09` 跪姿种植适合以后农田作业；`80_20` 站姿腰前种植的语义不如本次采集清楚。`80_02 chopping onions` 没有下载，也没有用于砍木。

左右手高度不能单独决定工具头方向：砍木两掌中心相距约 3–8 cm；挖土约 14–33 cm，举起和下放时相对方向变化。工具应在目标角色上校准轴向和两手接触，不能每帧无约束地把 `R-L` 当柄轴。

## 转换与检查

- ASF 原始 30 个骨段加 root 共 31 骨，保留原骨名和父子关系。Blender 采用米、Z 向上：`X = CMU X; Y = -CMU Z; Z = CMU Y`
- 原 ASF 上臂水平，腿各外展约 20°；Unity 导入器会建立 Humanoid 有效参考姿态。源 FBX 保留全部原动作帧，没有预先剪成循环
- 5 个 CMU FBX 均已在独立 Blender 进程重新导入，31 骨位置读回最大误差约 1.07 微米；源文件哈希保持不变。读回须设 `anim_offset=0`，避免 Blender 默认再加一帧
- 原骨架全段和选段 PNG 已逐张查看。文件名为 `80_71-cycle-preview.png`、`80_05-cycle-preview.png`、`80_07-cycle-preview.png`；Laguna 图位于 `LagunaGather/gather-*.png`
- [BakeWorkerMotions149.cs](../BakeWorkerMotions149.cs)按 30 fps 输出 7 个 Generic 动作，只写 67 骨及唯一 root 祖先。通过每个整周期的平均左右脚中心消除常量 XZ 偏置；三个斧近战片段共用完整砍木周期锚点，保留身体与脚的相对运动
- 脚底由最终 `Coureur149.prefab` 的新鞋网格求最低点，整体竖直平移至 3 mm；筛选静止姿态最低 20 cm、足骨权重至少 0.5 的鞋顶点。采集动作额外约束鞋底水平，保留原投影朝向和踝位置，修正 Humanoid 转换后脚尖竖立的问题。循环末段用局部位置插值和四元数插值接回首帧，运行报告记录时长
- 姿态读回直接求值已保存的骨位移和四元数曲线，并检查每段确有运动；避免把 Generic 动作交给仍带 Humanoid Avatar 的源模型后得到静止姿态
- 未加入程序化身体摆动、手臂 IK 或工具挂点，工具和角色视觉验收由整合步骤继续执行

在导入项目运行 `BakeWorkerMotions149.Run`，先设置绝对文件路径：

```text
FRONTIER_WORKER149_BAKE_REPORT=<Motion目录>/worker-body-bake.json
FRONTIER_WORKER149_LOOP_POSES=<Motion目录>/target-retarget-loop-poses.json
FRONTIER_WORKER149_REFERENCE_POSES=<Motion目录>/target-source-poses.json  # 可省，默认同目录
```

结果写入 `Assets/Review149/WorkerBaked`。姿态 JSON 沿用 146 的 `rest / frames / bones / world` 格式，7 动作各导出 0、.25、.5、.75、1 共 35 个相位，供服装变形和工具适配使用。检查记录与源哈希见 [SOURCES149.json](SOURCES149.json)。
