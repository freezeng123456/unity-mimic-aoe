# 160 荷兰商人

荷兰 I–V 时代的商人穿深色双排扣上衣、白色褶领和宽檐帽。肩部显示队色，选中头像与城镇中心招募按钮从同一套模型生成。荷兰继续用 100 钱币招募商人。

服装轮廓参考原版 Dutch Merchant 与 17 世纪荷兰肖像。本轮重新制作衣帽、鞋和贴图，沿用免费骨架、头手眼以及奥斯曼村民已经验收的 11 个动作槽和 4 件工具。当前使用一套男性外观。 [原版更新说明](https://www.ageofempires.com/news/ageiii_de-update-13-27885/) · [荷兰商人肖像](https://www.rijksmuseum.nl/nl/collectie/object/Portret-van-Dirck-Hendrick-Meulenaer-1620-in-of-na-1649--e3355828617e3c1fd1bc640acc955c7b) · [素材许可](../../../Docs/Asset-Licenses.md)

## 验收

在 Frontier 地图种子 42 运行荷兰对法国，从城镇中心实际花费 100 钱币，随后使用同一名受训商人移动、砍木、采矿、采浆果、付费造屋、修屋和指定近战。159 与 160 的对照局数据一致。候选版另检查招募、队列、选中名称和实时模型头像。26 项定向 PlayMode 检查通过。

普通 macOS 客户端从空数据目录启动河图上的荷兰对法国。对局推进 298.31 秒后正常退出。应用签名、301 个应用成员和 ZIP 中 622 个文件的 CRC 均通过校验。

- [验收数据](RESULTS.json)
- 对照图在 `Builds/AssetResearch160/dutch-merchant-comparison.jpg`
- macOS 包在 `Builds/AssetResearch160/Frontier-Reckoning-160-macOS.zip`

## 复跑

从项目根目录用 Blender 5.2.1 生成衣帽与贴图。

```sh
blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/156/build_ottoman_clothing.py -- \
    --style dutch --source Builds/AssetResearch149/Clothing/CoureurClothed149-seams.blend \
    --output Builds/AssetResearch160/Clothing/DutchClothed160.blend

blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/149/export_character149.py -- \
    --source Builds/AssetResearch160/Clothing/DutchClothed160.blend \
    --output Builds/AssetResearch160/Character --family Dutch160 \
    --team-mask-material Dutch160_Yoke
```

在含 149 法国猎民与 156 奥斯曼村民的 Unity 审查工程中，将 FBX 与贴图分别放入 `Assets/LocalArt/Dutch/Review160/` 和其中的 `Textures/`。用 156 目录下最新的 `PrepareOttomanWorker156.cs` 替换审查工程 Editor 目录中的同名脚本，设置 `FRONTIER_DUTCH160_PREPARE_RECEIPT` 为绝对路径，再执行 `PrepareOttomanWorker156.PrepareDutchMerchant`。

把 `CaptureDutchMerchant160.cs` 放入审查工程的 PlayMode 测试目录，接入前后分别运行 `Frontier.Tests.CaptureDutchMerchant160.CaptureActualWorkerActions`。用 `FRONTIER_DUTCH160_OUTPUT` 指向各自输出目录，候选版另设置 `FRONTIER_DUTCH160_VERIFY_ASSET=1`。对照两份 `scene.json`、动作画面及候选版头像。验收后关闭主工程 Unity Editor，再运行 156 目录下的 `install_local.py <审查工程绝对路径> <prepare.json 绝对路径>`，安装新资产和对应目录。
