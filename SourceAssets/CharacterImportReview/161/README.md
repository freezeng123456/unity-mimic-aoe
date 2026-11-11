# 161 英国定居者

英国 I–V 时代定居者使用棕色三角毡帽、浅色亚麻工作衫、膝裤和长马甲。马甲前片与肩部显示队色。开局、城镇中心招募和庄园完工产生的定居者都走同一套模型目录，战场和界面头像使用相同的蒙皮资产。

原版的英国庄园完工后产生一名定居者。本轮在现有玩法上补齐人物外观与工作姿态。服装参考 18 世纪工作服和英国式三角帽，采用一套男性外观。衣帽、鞋和贴图由项目制作，使用免费头手眼、骨骼与既有的 11 个徒手、工具和近战动作槽。 [原版英国文明说明](https://www.forgottenempires.net/age-of-empires-iii-definitive-edition/civilizations/british) · [工作服](https://podcast.history.org/2007/01/29/clothing-speaks/) · [三角毡帽馆藏](https://emuseum.history.org/objects/17127/cocked-hat) · [项目素材许可](../../../Docs/Asset-Licenses.md)

## 验收

在 Frontier 地图种子 42 运行英国对奥斯曼。使用正常开局资源，实际支付 100 食物训练定居者，支付 135 木材造庄园。两名定居者都使用新模型，庄园完工产生的定居者随后采集食物并入账。对照覆盖步行、砍木、采矿、采浆果、施工、修理和指定近战。候选版验证招募按钮、训练队列、选中名称与实时头像。对照局的模拟数据逐字节一致，并复跑了荷兰商人对照。27 项定向 PlayMode 检查通过。

普通 macOS 客户端从空数据目录启动河图上的英国对奥斯曼。对局推进 303.61 秒后正常退出。应用签名、301 个应用成员和 ZIP 中 622 个文件的 CRC 均通过校验。

- [验收数据](RESULTS.json)
- 同场景画面在 `Builds/AssetResearch161/settler-comparison.jpg`
- macOS 包在 `Builds/AssetResearch161/Frontier-Reckoning-161-macOS.zip`

## 复跑

从项目根目录用 Blender 5.2.1 生成衣帽与贴图。

```sh
blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/156/build_ottoman_clothing.py -- \
    --style british --source Builds/AssetResearch149/Clothing/CoureurClothed149-seams.blend \
    --output Builds/AssetResearch161/Clothing/BritishClothed161.blend

blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/149/export_character149.py -- \
    --source Builds/AssetResearch161/Clothing/BritishClothed161.blend \
    --output Builds/AssetResearch161/Character --family British161 \
    --team-mask-material British161_WoolWaistcoat
```

在含 149 法国猎民与 156 奥斯曼村民的 Unity 审查工程中，将 FBX 与贴图分别放入 `Assets/LocalArt/British/Review161/` 和其中的 `Textures/`。用 156 目录下最新的 `PrepareOttomanWorker156.cs` 替换 Editor 目录中的同名脚本，设置 `FRONTIER_BRITISH161_PREPARE_RECEIPT` 为绝对路径，再执行 `PrepareOttomanWorker156.PrepareBritishSettler`。

把 160 的 `CaptureDutchMerchant160.cs` 放入审查工程 PlayMode 测试目录。接入前后各运行 `Frontier.Tests.CaptureDutchMerchant160.CaptureBritishSettlerAndManorBirth`，用 `FRONTIER_BRITISH161_OUTPUT` 指定各自输出目录，候选版额外设置 `FRONTIER_BRITISH161_VERIFY_ASSET=1`。对照 `scene.json`、`manor.json`、八个动作画面及庄园出生场景。验收后关闭主工程 Unity Editor，运行 156 目录下的 `install_local.py <审查工程绝对路径> <prepare.json 绝对路径>`。
