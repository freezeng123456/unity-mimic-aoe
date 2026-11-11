# 奥斯曼近卫军免费资源研究 144

本轮没有找到满足“正常人脸、原彩色纹理、合适近卫军帽服、可用于游戏”的新增完整免费人物。新增可用线索只有 **icould 的近卫军帽模型**，适合后续服饰制作；不把它写成已经取得的整个人物。Barbarossa 继续按军官/探险者审查，不替代 Janissary。

2026-11-11 的本检索分支读取了公开作者页、官方 Sketchfab API 和开源项目目录。Barbarossa 的实际下载及 Blender 原包检查另见[原包审查](OTTOMAN-AUDIT144.md)。141 的退化 UV、142 的原包/转换包 403 均未重试。

## 唯一值得取得原包的新来源

[Janissary Helmet / icould](https://sketchfab.com/3d-models/janissary-helmet-ec44541da0154e9ab3291e9810d40a96)（[官方 API](https://api.sketchfab.com/v3/models/ec44541da0154e9ab3291e9810d40a96)）由作者明确描述为 *yeniçeri börkü*，预览为白色高帽、后垂布和正面竖饰。官方记录为 **CC BY 4.0、可下载、30,851 三角、15,843 顶点、1 材质、0 纹理、0 动画**。

这是独立帽饰，适合从作者原包开始检查厚度、内侧、UV，再减面和制作布料/金属材质。帽子可以固定到现有角色头骨，不需要整套人体蒙皮；原包未取，不能宣称已有可用 UV。它没有脸、躯干、衣服或火枪，也不能直接解决整个人物问题。

## 新路线的实际排除结果

- [Lion Warrior / arifgs32](https://api.sketchfab.com/v3/models/56ac5bb9f9f448cbbff798ff1a4f02ff)：295,318 三角、4 纹理。预览戴封闭金属面具、黑色肩甲，未提供正常可见人脸；是 Free Standard 许可，不列为本项目人物候选。
- [Warlord of the Iron Skull / PIXERWAR](https://api.sketchfab.com/v3/models/fd5cb512ec9b4b0290966b75b086834a)：751,054 三角、4 纹理、CC BY 4.0。作者明确为奥斯曼朋克幻想，预览有刺甲、骷髅帽饰、纹身和弓箭，排除。
- [Remeshy 的 Ottoman Janissary Figurine](https://remeshy.com/model/ottoman-janissary-figurine-8083ad43)只给出免费 STL/GLB 与匿名创作者；公开页面没有明确游戏再分发许可或原纹理/蒙皮信息。“Download & View”进入通用创作页，本轮不将其推荐为已能合法免费取得的彩色游戏人物。
- [Oniversalis: Age of Exploration](https://www.moddb.com/mods/oniversalis-age-of-exploration/downloads)虽计划包括奥斯曼，官方文件页实际为 0 个文件。[同讨论链接的 XVageofconflict](https://github.com/wltonlopes/XVageofconflict/tree/4d5c3bd736ae86dd0366f99f62ab74055caae103)有 2,851 项目录记录；按 Janissary/Ottoman/Turk 等名称筛选只命中动物火鸡。没有找到该仓库可供本次取得的近卫军人物，不能把“开源历史游戏”当作存在对应模型的证据。
- [Tali_ 的 Ottoman Janissary Soldier](https://www.turbosquid.com/3d-models/ottoman-soldier-model-1930228)官方价格为 US$159；检索里的 Free 指格式转换，不是免费模型，排除。

Sketchfab 官方公开检索还覆盖 janissary、janissaries、yeniceri、yenicheri、janitschar、janissaire、ottoman soldier、osmanli；既有 141–143 候选没有被重新包装为新发现。

## 下一步

Barbarossa 的军官用途审查已完成：原脸、纹理和 UV 可用，但左手扶刀处连着衣服，修复后才能绑定。制作真正近卫军时，优先取得上述独立 börk 帽原包，以已验证的人体/人脸为基础另做符合近卫军形制的衣服与装备，完整展现原纹理和动作后再接入。该路线需要实际服装建模与贴图制作，不能用英国兵换色或给平民加帽代替。当前不再扩大相同关键词的模型检索。

小型证据位于 `Builds/AssetResearch144/OttomanResearch/`：八份官方搜索 JSON、三个新模型详情与作者预览、开源目录筛选记录和 SHA-256 清单；总量低于 10 MB。
