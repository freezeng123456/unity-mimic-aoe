# 146 奥斯曼 miquelet 长火枪

已交付 1.50 m、1,948 三角的原创游戏模型：连续弯曲木枪托／握把／前托、八角至圆形过渡长管、具有内壁的枪口、下置通条、外露侧锁及球形扳机。3 个网格、1,022 顶点、3 材质，共用 3 张 1024² 原创图。模型和图像均由脚本生成，没有沿用法国 Chassepot 的网格或后膛部件。

主参考为 [V&A M.49-1946 / O67588](https://collections.vam.ac.uk/item/O67588/gun-unknown/)，[官方数据](https://api.vam.ac.uk/v2/museumobject/O67588)记载土耳其 17 世纪枪体及 1703–1730 年银饰改装，原长 146 cm。已实际查看官方整枪与侧锁照片，借鉴长托、长管、外露簧片、击锤夹口和药池盖的轮廓。成品为约 1720 年角色使用的朴素 1.50 m 游戏变体，省去实物象牙、银金与珍珠母镶嵌。实物为球形扳机、无护圈，本模型沿用这一形式。馆藏照片仅留本地研究，没有进入纹理。

产物位于 [Miquelet](/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/Builds/AssetResearch146/Miquelet/)：

- `Miquelet146.blend`、`Miquelet146.fbx`：模型；FBX 仅导出模型根、3 个网格与 4 个定位 Empty，预览灯光和相机留在 Blend 中
- `MiqueletAlbedo.png`、`MiqueletNormal.png`、`MiqueletMetallicSmoothness.png`：原创新 UV 图集；木纹、铁表面和燧石分区，不包含烘焙光照
- `side.png`、`three-quarter.png`、`lock-detail.png`：侧面、可见枪口的斜视、侧锁近景
- `asset-audit.json`、`fbx-readback.json`、`material-bindings.json`：几何、读回及 URP 材质绑定

## 装配方向与定位

Blender 局部 **+Y 指向枪口，+Z 指向枪顶，+X 为侧锁面**；右手握把中心就是模型原点。FBX 使用 `axis_forward=-Z`、`axis_up=Y`、米制和缩放 1。Unity 预期为 **+Z 枪口、+Y 枪顶、+X 侧锁**；导入时以同名定位对象核对。

| 定位对象 | Blender (x, y, z)，m | Unity 预期 (x, y, z)，m |
| --- | --- | --- |
| `GripRight` | (0, 0, 0) | (0, 0, 0) |
| `SupportLeft` | (0, 0.280, 0.012) | (0, 0.012, 0.280) |
| `Muzzle` | (0, 1.180, 0.055) | (0, 0.055, 1.180) |
| `Butt` | (0, -0.320, -0.075) | (0, -0.075, -0.320) |

左右手沿枪轴初始间距为 0.28 m，供既有英国前装火枪动作适配。定位是模型几何参照，人物实际手掌旋转与贴合由装配时验证；不使用法国后膛枪装填曲线。侧锁当前为静态可见部件，没有内置动作或武器规则。

## 材质与检查

3 个网格分别为 `Miquelet146_Stock`（268 tri）、`Miquelet146_Iron`（1,664 tri）、`Miquelet146_Flint`（16 tri），材质名对应 Walnut / Iron / Flint。三材质共用图集：Albedo 为 sRGB；Normal 为 OpenGL +Y 切线法线，以 NormalMap 导入；第三张为线性贴图，R=metallic、A=smoothness。按 `material-bindings.json` 设置 URP Lit 的 `_BaseMap`、`_BumpMap`、`_MetallicGlossMap`；表面为不透明，无 alpha clip。

实际 FBX 再导入检查通过：1,948 三角、3 网格／单材质槽，UV 无退化，顶点／法线／切线有限，几何正面积；总长 1.49999997 m，源模型与读回顶点最大距离 1.94e-7 m，4 个定位点一致。侧面与斜视已查看，修正了锁钉悬空和尾帽共面问题。Unity 与人物动作验收由主代理继续。

重现命令（各用 2 线程）：

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python /Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/SourceAssets/CharacterImportReview/146/weapon/build_miquelet146.py
/Applications/Blender.app/Contents/MacOS/Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python /Users/Apple_501/Documents/Codex/work/frontier-reckoning/project/SourceAssets/CharacterImportReview/146/weapon/verify_miquelet146.py
```
