# 150 村民工位与法国建筑施工

村民进入劳动范围后，会沿可通行的方向向树干、矿石、浆果或建筑边缘靠近，停步后开始劳动。如果地形或其他工人挡住近处，村民可以在可达位置继续劳动。AI 的资源和施工路线检查也覆盖最后一段靠近动作。

法国住宅和城镇中心按实际施工进度显示石基备料、木骨、半高石墙与敞开屋架、封顶粗装和完工。施工模型沿用原建筑的尺度，录像回退时会恢复对应阶段。

## 同一对局条件下的站位

| 工作 | 测量基准 | 149 | 150 |
| --- | --- | ---: | ---: |
| 砍木 | 工人到资源中心 | 2.40 m | 0.96 m |
| 采矿 | 工人到资源中心 | 2.40 m | 1.44 m |
| 采食物 | 工人到资源中心 | 2.40 m | 1.24 m |
| 建造住宅 | 工人到建筑占地边缘 | 1.70 m | 0.56 m |
| 修理住宅 | 工人到建筑占地边缘 | 1.70 m | 0.56 m |

数值取自五个分镜内对应工人的有效劳动样本。测量的是站位距离。不同地图树木与矿石的外形会影响实际工具接触。

## 验收和本地文件

- EditMode 43 项通过，涵盖站位、工位阻塞、恢复和 AI 采集及施工路径。PlayMode 9 项通过，涵盖法国两种建筑的施工与回退，以及原有装备切换
- 54 秒原生场景执行 42 条有效命令，验证资源耗减与收入、付费建房、受损修理和自卫。住宅在实际进度 10%、30%、65%、85%、100% 时用固定镜头记录
- 普通 macOS 客户端以法国对奥斯曼开局推进 63 秒并正常退出。应用签名与 ZIP 成员哈希通过，可用 149 回退

复用已有 Unity 审查工程。在项目根目录运行 `stage_native.py`，然后用 Unity 执行 `BuildCoureurWork150.Build`。设置 `FRONTIER_COUREUR150_APP` 指向 `Builds/AssetResearch150/Native/CoureurWork150.app` 的绝对路径。原生参数沿用 [149 的审查流程](../CharacterImportReview/149/native/README.md)，输出放到 `Builds/AssetResearch150/Native/Encounter`。

- `Builds/AssetResearch150/Frontier-Reckoning-150-macOS.zip`
- `Builds/AssetResearch150/French-Worksites150.mp4`
- `Builds/AssetResearch150/Native/Encounter` 中的五阶段原图、前后对照和劳动账本

[验收数据](RESULTS.json)
