# 奥斯曼近卫军候选 142

本轮停止搜索，不接入新奥斯曼角色。五个预览中，仅 MiniaturesWithPersonality 的 **Ottoman Janissary** 值得进一步检查原包，但已登录官方页面下载原始包和转换包均返回 403，没有产生文件。该资产保留为“许可与预览候选，站点下载受限，原包审查未发生”。

## 保留的许可与预览候选

| 项目 | 官方页面及 API 记录 |
| --- | --- |
| 模型 | [Ottoman Janissary](https://sketchfab.com/3d-models/ottoman-janissary-eaa4145af3d54bc0b807530c1b5fa81d) |
| 作者 | [Miniatures-With-Personality / MiniaturesWithPersonality](https://sketchfab.com/MiniaturesWithPersonality) |
| 作者提供的源页面 | [Ottoman Janissary on the Ramparts v2 — Meshy](https://www.meshy.ai/3d-models/Ottoman-Janissary-on-the-Ramparts-v2-019e3276-e30c-7745-89c2-ad4a45ae15c2)；Sketchfab 描述直接链接，标签含 `AI`、`createdwithai`、`meshy` |
| 许可 | 模型 API 指向 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)，允许修改和商用，须署名、附许可链接并标明修改 |
| 几何统计 | 499,742 三角面、249,817 顶点 |
| 渲染统计 | 3 个纹理、1 个材质，`pbrType=metalness` |
| 动画统计 | `animationCount=0`；API 没有骨骼、蒙皮权重或 UV 数值字段 |
| 公开下载状态 | `isDownloadable=true`；匿名官方 `/download` 返回 HTTP 401，要求登录 |
| 已登录实际结果 | 主代理在官方 **Download 3D Model** 面板点击页面标为 **96 MB 的原始 GLB**，没有产生下载文件，页面日志为 `Request failed with status code 403`；随后官方 4K 转换版同样没有产生下载文件。保留现有账号，不重试注册、不绕过限制 |

1920×1080 官方缩略图可见红布长袍、金色衣饰、宽裤、高白帽、火枪和双腿间隙，脸部五官和胡须在该角度没有明显塌陷。握枪手可见指节，另一手下垂贴近刀鞘；枪与掌心、刀鞘与手是否共享连接面必须检查原网格。模型为持枪站姿，握枪臂已经弯曲，不能直接当作 A/T pose 转移权重。作者自述十五世纪，不能标成已考证的十八至十九世纪制服。

若后续能够正常取得作者原包，再检查实际 UV 非退化、贴图引用可解析、`skins/JOINTS/WEIGHTS` 是否存在，以及脸、双手、双腋、枪与衣袖的分离；这些检查本轮均未执行。141 的 RYL 模型不重新纳入。

## 本轮五个预览的筛选结果

以下均来自各上传者的 Sketchfab 模型 API，当前标为免费可下载、CC BY 4.0。筛选依据同时包含作者说明与实际官方缩略图；不以名称或动画数量代替外观审查。

| 模型 / 上传者 | API：面数 / 纹理 / 动画 | 预览与结论 |
| --- | --- | --- |
| [Ottoman Janissary](https://sketchfab.com/3d-models/ottoman-janissary-eaa4145af3d54bc0b807530c1b5fa81d) / MiniaturesWithPersonality | 499,742 / 3 / 0 | 红袍高帽持火枪；仅保留为原包审查候选，作者自述十五世纪、Meshy 生成 |
| [Ottoman_janissary](https://sketchfab.com/3d-models/ottoman-janissary-0741dc57c6004c33ab6476598148fdc4) / teacherap123 | 499,742 / 3 / 0 | 与上一份预览的服饰、脸和姿势近乎相同，面数完全相同；后上传且描述为空，未给作者源链，不替换有明确来源的版本 |
| [Ottoman Warrior](https://sketchfab.com/3d-models/ottoman-warrior-c662e83c2f0746a699d627488f5a419d) / orhnkhvc | 44,521 / 0 / 46 | 无纹理灰白模型、尖角肩甲与全身板甲，作者称中世纪战士；不符合目标布袍与帽饰，排除 |
| [KARA MEHMED — The Cursed Janissary](https://sketchfab.com/3d-models/kara-mehmed-the-cursed-janissary-b9808e23110e49d99539b8b40e9eb17b) / Atahan3D | 51,527 / 3 / 0 | 血污板甲、角状月冠、面具与夸张弯刀；作者明确是恐怖奇幻设计，排除 |
| [Janissary-Class](https://sketchfab.com/3d-models/janissary-class-a03990783d9c4fff9c7d26ea46209edf) / agentzirdik | 23,360 / 0 / 0 | 预览实际为科幻飞船；检索同名误命中，排除 |

## 本地证据

2026-11-11 北京时间读取官方 API，并保存五份原始 JSON 与五张官方最大尺寸缩略图于忽略目录 `Builds/AssetResearch142/Ottoman/`。元数据文件采用 UID 命名，缩略图为 `<UID>-preview.jpg`；匿名下载响应见 `download-check.json`，主代理回报的已登录下载结果见 `download-attempts142.json`。研究子代理未操作共享浏览器；主代理完成上述官方面板尝试。未注册、付款或启动 Unity。

无模型原包、文件哈希或二进制检查产物。大图只留本地研究目录，本文件是本轮进入 Git 的来源记录。后续另轮优先选择能够正常取得的作者源文件。
