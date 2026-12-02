# 179 免费人物头部

新头部使用 MakeHuman Community 的 CC0 基础网格、宏观目标数据、眼球网格和皮肤贴图。资产许可允许修改和再分发，见 [官方许可说明](https://www.makehumancommunity.org/about/license.html)、[系统资产清单](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html)与随附 [LICENSE.ASSETS.md](LICENSE.ASSETS.md)。原始数据中的作者包括 Manuel Bastioni、Data Collection AB、Joel Palmius 和 Jonas Hauquier，具体记录见 [sources.json](sources.json)。

本仓库只复用资产数据，没有复制 MakeHuman 的应用程序代码。MakeHuman 应用代码的许可与资产许可不同。

`derive_heads.py` 从基础网格截取头部和颈部，应用原有成年男性目标数据，通过原眼球代理的顶点映射生成配套眼球。结果保留原 UV、平滑法线及皮肤和眼睛两个表面。原皮肤贴图直接复制，没有重新绘制。

```sh
python3 SourceAssets/Characters/HumanHeads179/derive_heads.py /absolute/path/to/source-root Assets/Frontier/Art/People179
```

输入目录需包含 `makehuman/data/3dobjs/base.obj`、`eyes/high-poly` 和清单中的 `targets/macrodetails` 数据文件。原始 URL 与 SHA-256 在 `sources.json`。输出的三套头型数据及四张原始贴图保存在 `Assets/Frontier/Art/People179/`，纳入源码。

Unity 导入器根据原模型的眼部位置适配头部，保留颈部与头部骨骼连接，校正部分帽沿。合并在头部中的旧眼球通过原 UV 对应的巩膜区域定位。已替换的头部不会被二次套用。原模型的蒙皮剔除边界继续使用。

派生蒙皮网格、材质及完整人物 prefab 生成到本地 `Assets/LocalArt/SkinnedTroops/Faces179/`。生成外观、各国村民与火枪兵变体，以及原有完整动画角色均使用新头部。原角色的身体、军服、武器和动作继续沿用此前来源与许可。

`SkinnedFaces179` 只替换它记录的原始资源引用，不覆盖用户指定的其他人物资产；时代区间、动作、尺寸和枪口路径保留。更多范围与限制见 [179 说明](../../../Docs/Content-179.md)。
