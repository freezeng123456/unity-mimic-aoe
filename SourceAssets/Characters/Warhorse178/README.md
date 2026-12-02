# 178 免费战马接入

来源为 [Literock Studios 的 Warhorse Lite](https://literock-studios.itch.io/warhorse-lite)，本次下载费用为零。原网格、贴图、蒙皮和动作由作者提供，项目接入与骑手随鞍逻辑由本仓库实现。作者说明基础网格和贴图使用过 Meshy，随后制作骨骼、权重与动作。署名：Warhorse by Literock Studios。

免费许可允许修改并打包在游戏成品中，限制原素材及修改版作为单独素材转发，也禁止用于机器学习训练。原包与完整许可保存在本地 `Assets/LocalArt/Horses178/`；模型、贴图和导出的 prefab 不纳入 Git。原包摘要与来源记录见 [source.json](source.json)。

在作者页面选择免费档下载 `Warhorse_Lite_v1.0.0.zip` 后，从项目根目录执行：

```sh
python3 SourceAssets/Characters/Warhorse178/install.py /absolute/path/Warhorse_Lite_v1.0.0.zip
```

脚本复制原始 FBX、README 和许可，并从同包 GLB 提取原始贴图字节，不会生成或改绘贴图。随后在 Unity 中运行 `Frontier > Prepare Installed Warhorse`，或使用既有普通客户端构建流程。它还需要本地已安装的人物模型，骑手沿用现有衣帽、武器和动作。

32 个骑乘单位定义已接入。普通马匹与亚洲骑兵的旧表面在合批前隐藏，人物和武器保留在现有 UnitRig。运行时使用原包的待机、步行和慢跑动作；扬蹄动作保存在原包中，本轮未将它设为战斗动作。马匹骨架含 `saddle_socket`，骑手和手持装备跟随该挂点；豪萨马甲与额部护具，以及俄国和埃塞俄比亚的鞍布保留并接到对应马匹骨骼。

当前马匹使用同一套深棕外观和基础马鞍，各文明毛色、鞍具与体型仍需继续细化。骆驼、象和车辆保留原有坐骑。完整规则与验收范围见 [178 说明](../../../Docs/Content-178.md)。
