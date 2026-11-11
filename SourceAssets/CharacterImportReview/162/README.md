# 162 英国长弓兵

英国 II–V 时代长弓兵使用尖顶开面盔、护胸、赭色袖和队色肩布。腰侧携带箭袋。左手持弓，搭箭、拉弓和放箭使用对应的骨骼动作。拉弓时弓臂弯曲，弦与箭尾跟随拉弦手，飞行箭从弓上的发射点进入原有对局轨迹。服装轮廓参考原版单位图标。 [原版英国单位](https://www.forgottenempires.net/age-of-empires-iii-definitive-edition/civilizations/british)

人物保留 Andy Woodhead 的免费 CC BY 4.0 骨架、头、手和眼。新盔甲、弓、箭和箭袋由项目制作。战斗姿态来自 Quaternius 的 CC0 1.0 动作，由 KinemIQ 重采样为 GLB。取 `bow_notch.glb` 的搭箭、拉弓片段与 `bow_shoot.glb` 的放箭片段，在 Blender 转到现有骨架，在 Unity 按对局射击阶段播放。 [搭箭动作](https://kinemiq.app/animations/bow-nock-an-arrow/) · [放箭动作](https://kinemiq.app/animations/bow-shoot/) · [素材许可](../../../Docs/Asset-Licenses.md)

## 验收

Frontier 地图种子 42，英国对奥斯曼。受控开局资金通过正常指令升入 II 时代、付费建兵营和训练长弓兵。训练消耗 60 食物和 45 木材，长弓兵行军后指定奥斯曼近卫军，两次射击均由对局触发。两版付费、行军、射击距离与首箭伤害的记录逐字节一致。候选版还验证了握弓手在肩高、拉弓方向朝向目标，以及放箭时飞行箭使用弓上的发射点。26 项定向 PlayMode 检查通过。

普通 macOS 客户端在空数据目录启动河图的英国对奥斯曼，推进 303.91 秒后正常退出。应用签名、301 个应用成员和 ZIP 中 622 个文件的 CRC 均通过校验。

- [验收数据](RESULTS.json)
- 新旧对照图在 `Builds/AssetResearch162/longbow-comparison.jpg`
- macOS 包在 `Builds/AssetResearch162/Frontier-Reckoning-162-macOS.zip`

## 复跑

把 CC0 的 [搭箭 GLB](https://kinemiq.app/wp-content/kinemiq-app/library/clips/bow_notch.glb) 和 [放箭 GLB](https://kinemiq.app/wp-content/kinemiq-app/library/clips/bow_shoot.glb) 放入本地 `Builds/AssetResearch162/Motions/`。验收数据保留两份源动作的 SHA-256。


```sh
blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/156/build_ottoman_clothing.py -- \
    --style longbow --source Builds/AssetResearch149/Clothing/CoureurClothed149-seams.blend \
    --output Builds/AssetResearch162/Clothing/LongbowClothed162.blend

blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/149/export_character149.py -- \
    --source Builds/AssetResearch162/Clothing/LongbowClothed162.blend \
    --output Builds/AssetResearch162/Character --family Longbow162 \
    --team-mask-material Longbow162_ShoulderCloth

blender -b --python-exit-code 1 --python SourceAssets/CharacterImportReview/162/retarget_longbow.py -- \
    --body Builds/AssetResearch162/Clothing/LongbowClothed162.blend \
    --motions Builds/AssetResearch162/Motions --output Builds/AssetResearch162/Retargeted
```

审查工程使用 161 的完整本地目录。将模型、贴图、重定向后的三个 FBX 分别放入 `Assets/LocalArt/British/Review162`、`Textures` 和 `Motion`。把两个准备脚本放在审查工程的 Editor 目录，设置 `FRONTIER_LONGBOW162_PREPARE_RECEIPT` 后执行 `PrepareLongbow162.Run`。把 `CaptureLongbow162.cs` 放入 PlayMode 测试目录，通过 `FRONTIER_LONGBOW162_OUTPUT` 指定两次输出目录，候选版另设 `FRONTIER_LONGBOW162_VERIFY=1`。最后比对场景数据并用 156 的 `install_local.py` 安装。
