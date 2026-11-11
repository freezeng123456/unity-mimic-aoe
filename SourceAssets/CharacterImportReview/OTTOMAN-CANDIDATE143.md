# 奥斯曼人物候选 143

优先检查 **monomerr 的 Barbarossa** 原包，备选 **Evliya Çelebi**。两者都有完整着色人物与正常人脸预览，官方 API 标为免费可下载、CC BY 4.0；与 141 的失效 UV 灰模、142 的高帽持枪近卫军是不同人物。当前没有找到同时满足原 UV/贴图已核实、正常人脸、可直接用于近卫军的免费成品，因此本轮只确定下载优先级，不接入生产角色。

## 四个新增人物

2026-11-11 读取官方 API 并检查官方最大尺寸预览。以下均为 `isDownloadable=true`、[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)，可用于商业游戏及修改，需署名、附许可链接并说明修改。四次匿名官方 `/download` 请求均为 401，要求账号登录；本轮没有操作账号或下载模型包，不能把公开下载开关写成已取得文件。API 不提供 UV 坐标或蒙皮字段，原 UV 有效性统一在下一步原包检查中判定。

| 人物 / 作者 | 原始几何与材质 | 脸、装备与动画 | 选择 |
| --- | --- | --- | --- |
| [Barbarossa](https://sketchfab.com/3d-models/barbarossa-90c4a3527fc540f7b45bf40a21df1438) / monomerr（[API](https://api.sketchfab.com/v3/models/90c4a3527fc540f7b45bf40a21df1438)） | 677,781 三角、338,854 顶点；4 纹理、1 材质 | 预览可见正常眼鼻口、胡须、缠头、棕色衣裤与靴；腰挂弯刀，一手扶腰。0 动画；作者说明由 Meshy 生成并链接源作 | **首选原包审查**：奥斯曼战斗人物/军官方向；不是高帽近卫军。须检查扶腰手、刀与衣服能否分开，再减面和绑定 |
| [Evliya Çelebi](https://sketchfab.com/3d-models/evliya-celebi-819c8217b48b4d73af5622a4bcb5e9f3) / monomerr（[API](https://api.sketchfab.com/v3/models/819c8217b48b4d73af5622a4bcb5e9f3)） | 440,575 三角、220,280 顶点；4 纹理、1 材质 | 五官与胡须清楚，缠头、黑长衣、白宽裤，双手下垂；预览没有武器。0 动画；作者链接 Meshy 源作 | **备选人物**：脸部和服饰预览最清楚，适合平民/随军角色；改成近卫军需另做正确帽服与装备，不能仅换颜色 |
| [Ali Kuşçu](https://sketchfab.com/3d-models/ali-kuscu-4a091f0579504a349ee549740c82885d) / monomerr（[API](https://api.sketchfab.com/v3/models/4a091f0579504a349ee549740c82885d)） | 489,644 三角、244,695 顶点；4 纹理、1 材质 | 五官完整，缠头、红色毛边长衣与蓝宽裤；双臂贴身，无可见武器。0 动画；作者链接 Meshy 源作 | 保留为服饰不同的平民候选；厚长衣及贴身双臂的绑定成本高于前两项，不优先下载 |
| [Sultan 2. Abdulhamid Han](https://sketchfab.com/3d-models/sultan-2-abdulhamid-han-519ed0de0c6845348a7572fb736348bf) / goblinshitt（[API](https://api.sketchfab.com/v3/models/519ed0de0c6845348a7572fb736348bf)） | 79,493 三角、39,683 顶点；8 纹理、7 材质 | 作者明确写 Rigged，API 为 0 动画；预览为张臂人物，红色菲斯帽、蓝色外套，脸完整但明显卡通化，没有武器 | 不选作当前写实近卫军：服饰与脸部风格差异大。面数较低、作者声明有骨骼，适合另有卡通角色需求时再看 |

前三项的纹理确实参与官方预览着色，衣服、皮肤和脸部没有出现 141 的全灰现象；这只是原包审查的优先依据。骨骼存在与否不能从 `animationCount=0` 推断。建议把减面目标定为 18–22k 三角，优先保脸、手和衣摆；这是本项目加工预算，非作者已经交付的 LOD。

## 本轮排除的误导路线

- **Meshy 社区直下不是本轮免费路线**：[Red-Coated Ottoman Janissary](https://www.meshy.ai/posts/019e0acb-5c11-792c-93df-0a74489eae65) 与 [Ottoman Janissary with Musket](https://www.meshy.ai/posts/019e0b98-7440-7d14-859c-1f6f2522ef65) 页面 JSON-LD 虽写免费、CC0，但[官方分享下载说明](https://help.meshy.ai/en/articles/11854507-how-to-share-model-url)明确下载他人社区作品需要付费计划。许可免费不等于文件取得无需付费；不注册、不订阅，也不把它当作 142 的替代下载通道
- [The Janissary Warrior / kmkrtchyan70](https://api.sketchfab.com/v3/models/f2623ceeabf3483da782123e3eba982e)：499,508 三角、1 纹理、0 动画，实际预览为白色灰模，持刀、弯臂，未满足原有彩色贴图要求；[Ottoman Jannissary Spoonholder](https://api.sketchfab.com/v3/models/12ee9a87f2d84966abfb26138f797f81) 则是 494,598 三角、0 纹理的帽饰/容器，并非完整人物
- [Cengiz Coşkun As Turgut Alp](https://api.sketchfab.com/v3/models/fb8d7cd828424ae09f92831dc8289a9a) 虽有完整脸部和 151 纹理，但作者说明斧头来自别的 Sketchfab 作品而未给源链接，且明确复制演员角色，不优先用于当前游戏；[Turgut Reis](https://api.sketchfab.com/v3/models/1db72a8fc7dc4424966cdf0e8ab50499) 官方预览只有默认占位图，无法做脸部筛选

141/142 已排除的资产不重入；MiniaturesWithPersonality 的两次 403 结论沿用，本轮没有重试。检索遇到的 Free3D/TurboSquid 同名 WW1 士兵是[付费商品](https://www.turbosquid.com/3d-models/ottoman-soldier-ww1-rigged-3d-c4d/1406146)，没有因网站名称或搜索摘要含 Free 就列为免费候选。

## 下一步与留存

下一轮先用现有账号正常取得 **Barbarossa** 的作者原包，先验 UV 非退化、原纹理可解析、脸和手原样表现、刀与扶腰手的连接，再决定拆件、LOD 与绑定。若这一步失败，转看 Evliya Çelebi 的原包；若目标必须是高帽持枪近卫军，则继续保留现状，不用上述平民换色替代。

小型证据保存在 `Builds/AssetResearch143/Ottoman/`：官方模型 JSON、原始缩略图、两份 Meshy 页面结构化声明、匿名 API 状态与 SHA-256 清单。没有模型大包、付费取得、浏览器操作、Unity/Blender 运行或生产资产修改。
