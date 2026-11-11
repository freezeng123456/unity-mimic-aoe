# 156 奥斯曼村民

奥斯曼 I–V 时代的村民穿浅色裹布头巾、条纹交襟衣和短背心。战场模型与选中头像使用同一张腰带队色遮罩。砍木、采矿、采集浆果、建造、修理和近战各自选用对应工具和动作。空手待机与走路使用原有免费动作的徒手肩臂和手部轨迹，沿用已经校准的下肢。

《帝国时代 III：决定版》为奥斯曼 Yörük 设置了独立村民外观。这里从其布巾与服装轮廓取参考，另行制作衣物、贴图和腰带，继续使用 149 的免费骨骼、头手眼和劳动动作。当前每个奥斯曼村民使用同一套服装和体型。 [Yörük 官方说明](https://www.ageofempires.com/news/ageiii_de-update-13-27885/) · [奥斯曼服装史料](https://www.metmuseum.org/fr/essays/silks-from-ottoman-turkey) · [项目素材许可](../../../Docs/Asset-Licenses.md)

## 验收

在 Frontier 地图种子 42 运行奥斯曼对法国。两版使用同一组指令和镜头，首段移动 1.60 米，采集三类资源，实际支付 100 木材建房，修复 5.40 点生命，指定敌人后造成 19 点近战伤害。新版八个场景均选中新模型与对应动作，采集和战斗中没有动作回退。26 项定向 PlayMode 检查通过，包括原有队色、头像和显式遮罩。

普通 macOS 客户端从 I 时代进入奥斯曼对法国，实机窗口可看到新村民和清真寺。对局推进 57.70 秒后正常退出。压缩包的 622 个文件成员通过 CRC，应用签名与 301 个应用成员的哈希已核对。

- [验收数据](RESULTS.json)
- 对照图位于 `Builds/AssetResearch156/worker-comparison.jpg`
- macOS 包位于 `Builds/AssetResearch156/Frontier-Reckoning-156-macOS.zip`

## 复跑

以下命令从项目根目录运行。用 Blender 5.2.1 生成服装和贴图。源文件是 149 验收后的服装场景。

```sh
blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/156/build_ottoman_clothing.py -- \
    --source Builds/AssetResearch149/Clothing/CoureurClothed149-seams.blend \
    --output Builds/AssetResearch156/Clothing/OttomanClothed156.blend

blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/149/export_character149.py -- \
    --source Builds/AssetResearch156/Clothing/OttomanClothed156.blend \
    --output Builds/AssetResearch156/Character --family Ottoman156 \
    --team-mask-material Ottoman156_WovenSash
```

在含 149 工作资产及 136 免费动作的 Unity 审查工程中，把 FBX 和贴图置于 `Assets/LocalArt/Ottoman/Review156/` 与其中的 `Textures/`。把 `PrepareOttomanWorker156.cs` 放入 Editor 目录，设置 `FRONTIER_OTTOMAN156_PREPARE_RECEIPT` 为绝对路径，运行 `PrepareOttomanWorker156.Prepare`。

在新增奥斯曼目录条目前后各运行一次 `Frontier.Tests.CaptureOttomanWorker156.CaptureActualWorkerActions`。脚本放在审查工程的 PlayMode 测试目录。用 `FRONTIER_OTTOMAN156_OUTPUT` 指定两个不同的输出目录，新版额外设置 `FRONTIER_OTTOMAN156_VERIFY_ASSET=1`。核对两次 `scene.json` 和八个实际游戏场景。验收通过后，在关闭主 Unity 编辑器的情况下运行 `install_local.py <审查工程绝对路径> <prepare.json 绝对路径>` 安装本地资产。主项目和审查工程需要使用相同的底稿目录及共享 GUID。
