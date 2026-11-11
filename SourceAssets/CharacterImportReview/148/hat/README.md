# FrenchTricorn148

法国约 1750 年步兵低冠黑毡三角帽，按 Flandre 图版原创制作；独立帽檐由同一曲面连续向上翻折三次，保留薄毡厚度、低圆帽冠、深色内衬与窄浅金色织边。成品供法国 II–III 时代人物接入。

## 交付与接入

- 独立可编辑资产：`Builds/AssetResearch148/Hat/FrenchTricorn148.blend`
- 独立交换模型：`Builds/AssetResearch148/Hat/FrenchTricorn148.fbx`
- 对象名：`FrenchTricorn148`；单一网格、单一材质 `FrenchTricorn148_FeltAndBinding`
- UV：`HatUV148`，0–1 单图集
- 形状为 3,888 三角；帽檐、帽冠和内衬为连续闭合壳体，织边为同一网格内的独立闭合部分
- 世界坐标单位为米，X 向右、-Y 向前、Z 向上；对象变换为 identity，已按 `JanissaryBase145.blend` 的真实头部世界坐标佩戴
- 从干净 Blend append `FrenchTricorn148` 后，保留世界变换；添加 `head` 顶点组并给全部顶点权重 1，再指定现有 67 骨架的 Armature modifier。若以骨骼父级挂接，同样保留当前世界矩阵
- 原骨架 `root` 带 0.01 缩放，不要把带缩放的骨骼矩阵直接赋给帽对象。`authoring-audit.json` 给出 `root/head` 完整世界矩阵、帽范围与源哈希

## 贴图

贴图位于 `Builds/AssetResearch148/Hat/textures/`；主图均为 2048 × 2048 PNG，另提供带 `_1K` 后缀的 1024 × 1024 备选。

| 文件 | 颜色空间 | 接法 |
| --- | --- | --- |
| `FrenchTricorn148_BaseColor.png` | sRGB | Base Color |
| `FrenchTricorn148_Normal.png` | Non-Color | 切线空间 +Y 法线，使用 `HatUV148` |
| `FrenchTricorn148_MetallicSmoothness.png` | Non-Color | R = metallic；A = smoothness；G/B = 0；Blender roughness = 1 − A |

Blender 材质已连接全部三张图。黑毡使用低镜面反射、高粗糙度和细微纤维法线；浅金边为织物包边。FBX 标准材质保存 BaseColor、Normal 与粗糙度回退值，通道打包贴图按上述接口重新连接。

原始馆藏图仅用于观察造型；所有网格及三张图集均由本目录脚本原创生成，没有把原始参考图作为游戏贴图。

## 检查与复现

- `FrenchTricorn148_front.png`、`_side.png`、`_back.png`：同一真实头部上的正、侧、背渲染
- `FrenchTricorn148_OnHeadReview.blend`：本地佩戴检查场景，含原有参考头部；游戏帽资产使用独立 `FrenchTricorn148.blend`
- `verification.json`：空场景重新导入 FBX 后的网格数、三角数、世界尺寸、UV、材质、贴图路径与原始源哈希检查
- `authoring-audit.json`：造型结构、坐标、源文件读前/读后哈希与材质接口

在项目根目录执行：

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --python SourceAssets/CharacterImportReview/148/hat/build_hat148.py
/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --python SourceAssets/CharacterImportReview/148/hat/verify_hat148.py
```

脚本只写入 `Builds/AssetResearch148/Hat/`。本轮暂不增加辫尾；原头部几何、UV、材质和骨架均保留。

## 参考

- 主造型：[NYPL，Flandre — Fusilier en 1750，1236028](https://digitalcollections.nypl.org/items/510d47df-b067-a3d9-e040-e00a18064a99)
- 后侧空间：[NYPL，Touraine — Soldat en 1750，1236029](https://images.nypl.org/index.php?id=1236029&t=w)
- 已在本轮实际查看两张本地研究图；未取用第三方角色/帽子模型，未购买或注册账号
