# 148 法国早期步兵前装燧发枪

已冻结首版 **FrenchMusket148**：1.59 m、3,040 三角、1,596 顶点、3 网格/材质。连续弯曲木托、细长钢管、法式侧燧发锁、普通扳机护圈与木通条组成完整长枪，适用于法国 1740–1750 年步兵外观及既有前装动作。枪托与锁具为独立新建几何。

唯一可编辑 Blender 成品在 `Builds/AssetResearch148/Musket/FrenchMusket148.blend`；同目录 `FrenchMusket148.fbx` 为交付导出。`build_french_musket148.py` 是可重现建模脚本，重建会覆盖该成品。灯光、相机只保留在 Blend，FBX 只含根、3 网格与4个定位点。

## 造型与来源

实际查看 [法国陆军博物馆 1717 型步兵燧发枪 M 996.541 官方图解 PDF](https://www.musee-armee.fr/fileadmin/user_upload/Documents/Support-Visite-Fiches-Objets/Fiches-Louis-XIV-Napo-Bonaparte/MA_fusil-1717.pdf) 第一页整枪照片：全长1.59m、长护木、下垂宽枪托、侧锁与护圈是主要依据。馆藏件的击锤为1728型替换件，木通条为复制件；本资产对应馆藏所见形态，不宣称复原出厂时全部附件。

木托采用23段/16点圆截面连续放样，后段形成宽枪托与弯曲窄腰，前段有浅枪管槽；深色木纹和克制钢铁表面为程序原创。枪口包含内壁。法式锁板、天鹅颈击锤、夹口/燧石、药池与抬起的火镰独立成形；主簧不外露，普通扳机被护圈包围。没有新添刺刀，近战接触使用枪托 `Butt`。

`reference-manifest.json` 保留官方来源、实际看图日期和本地参考SHA-256。参考图只留 `Builds/AssetResearch148/References/` 本地研究，未用作游戏纹理，也未打包进成品。只复用146脚本的网格/UV/导出工具函数，没有导入146的几何或法国后膛枪部件。本次未下载新第三方模型、NoAI素材或付费资产。

## 产物

全部二进制与验收文件在 `Builds/AssetResearch148/Musket/`：

- `FrenchMusket148.blend`、`FrenchMusket148.fbx`
- `FrenchMusket148Albedo.png`、`FrenchMusket148Normal.png`、`FrenchMusket148MetalSmooth.png`，均1024²
- `side.png`、`three-quarter.png`、`lock-detail.png`，已实际查看整枪和侧锁
- `asset-audit.json`、`fbx-readback.json`、`attachment-markers.json`、`material-bindings.json`
- `build.log`、`readback.log`

## 挂接与材质

根对象 `FrenchMusket148` 可挂接67骨架的 `hand_r`。Blender局部 +Y 指枪口、+Z 指枪顶、+X 为侧锁；FBX使用 `forward=-Z/up=Y`、米制、缩放1。整合端按定位点统一到Unity +Z枪口/+Y枪顶，不靠拉伸模型迎合旧枪长。

| 定位对象 | Blender (x,y,z)，m | Canonical Unity (x,y,z)，m |
| --- | --- | --- |
| GripRight | (0,0,0) | (0,0,0) |
| SupportLeft | (0,.280,.010) | (0,.010,.280) |
| Muzzle | (0,1.240,.055) | (0,.055,1.240) |
| Butt | (0,-.350,-.069) | (0,-.069,-.350) |

GripRight 为窄腰握持中心；SupportLeft 落在该截面木托下缘；Muzzle 位于真实枪口内孔中心；Butt 位于后托铁片中心。装填应使用实际枪口，整合端继续检查手掌接触。锁具为静态造型。

| 网格 | 三角数 | 材质 |
| --- | ---: | --- |
| FrenchMusket148_Stock | 848 | FrenchMusket148_DarkWood |
| FrenchMusket148_Iron | 2,136 | FrenchMusket148_Iron |
| FrenchMusket148_Flint | 56 | FrenchMusket148_Flint |

三材质共用图集。Albedo 为sRGB；Normal为OpenGL +Y切线法线，以NormalMap导入；MetalSmooth为线性，**R=Metallic、A=Smoothness**。按 `material-bindings.json` 配置URP Lit `_BaseMap/_BumpMap/_MetallicGlossMap`，表面不透明。

## 已完成检查

Blender源文件打开与FBX重新导入通过：总长1.590000033 m，源/读回顶点最大偏差2.01e-7 m；3,040三角、3网格、单材质槽，UV无退化，几何三角面积为正，法线/切线有限且归一，4个定位点与轴向往返一致。侧面、三分之四和锁细节已查看，已修正木通条UV区域和护圈前端/通条托圈贴合。Unity及人物动作验收由整合流程完成。

重建与读回（各2线程）：

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python SourceAssets/CharacterImportReview/148/weapon/build_french_musket148.py
/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python SourceAssets/CharacterImportReview/148/weapon/verify_french_musket148.py
```
