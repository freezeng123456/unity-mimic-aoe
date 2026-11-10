# 奥斯曼近卫军候选 141

本轮不接入这个 GLB：17,767 个顶点的 UV 全部为 `(0,0)`，完整颜色图集无法映射到角色；文件也没有骨骼、蒙皮权重或动画。保留下载原件和检查结果，继续以法国作者模型作为本轮角色主线。

| 项目 | 实际文件记录 |
| --- | --- |
| 官方模型 | [Realistic PBR textures for Ottoman Janissary un](https://sketchfab.com/3d-models/realistic-pbr-textures-for-ottoman-janissary-un-60e796f61b674186a8a3606f8044afc6) |
| 作者 | [RYL-Extreme](https://sketchfab.com/RYL-Extreme) |
| 许可 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)，允许修改和商用，须署名、保留许可链接并标明修改 |
| 取得方式 | 已登录 Sketchfab 官方下载面板的免费 1K GLB；2026-11-11 下载正常完成后复制，未处理临时下载文件 |
| 文件名 | `realistic_pbr_textures_for_ottoman_janissary_un.glb` |
| 文件大小 | 3,144,660 bytes |
| SHA-256 | `c7b4885c0f2b8ba444fa36062ff6de829b3ca8d130b6ad63aa786279b8f6f51e` |
| 实体结构 | 5 个层级节点、1 个 mesh、1 个 primitive、1 个材质；17,767 顶点、35,530 三角面 |
| 动画结构 | `skins` 与 `animations` 均为空；顶点属性没有 `JOINTS_*`、`WEIGHTS_*`；Blender 导入确认 0 armature、0 vertex group、0 action |
| 真实贴图 | 3 张内嵌 1024×1024 PNG，分别绑定 baseColor、metallicRoughness、normal；颜色图集可见酒红上衣、蓝裤、白帽与肤色 |

二进制检查中，`TEXCOORD_0`、`TEXCOORD_1`、`TEXCOORD_2` 全部引用 accessor 2。读取其 bufferView 后，17,767 组坐标的 min/max 都是 `[0,0]`，非零分量数为 0，唯一坐标数为 1。这不是缺少图片或预览关闭材质；原始材质确实引用了三张图片，但全部 UV 退化。

Blender 5.2.1 原样导入并渲染正面、背面、两侧及双手近景，几何、UV 和材质均未修改。五张图都呈灰白色，与上述采样结果一致。双前臂和躯干之间有可见间隙；腰部高度的局部连通检查也将左右前臂分开，因此不能用“整体只有一个连通体”推断双臂粘在躯干上。帽、衣服、手、腰刀与刀鞘整体属于一个连接网格，武器没有独立 mesh/node，不能直接当作可拔出或替换的武器部件。

公开[模型 API](https://api.sketchfab.com/v3/models/60e796f61b674186a8a3606f8044afc6) 给出 `textureCount=4`、`materialCount=1`、`animationCount=0`、`pbrType=metalness`，没有 UV 层、访问器、骨骼或材质贴图关联字段。API 的贴图数不能替代具体下载包检查；本次 GLB 实际为 3 张。官方缩略图的灰模外观已是视觉预警，二进制坐标与原样渲染才确定了 UV 问题。

服饰原型采用高帽、长衣、宽裤、靴和腰挂弯刀，未附火枪。作者没有指定世纪；已保存的 [Met 约 1577–80 年近卫军原画](https://www.metmuseum.org/art/collection/search/339261) 可作高帽、前饰与持枪服饰的历史对照，不能据此把该模型标成已考证的十八世纪制服。

原件、贴图和大图全部留在忽略的本地研究目录，不加入生产 `Assets` 或 Git：

- `Builds/AssetResearch141/Ottoman/source/source-receipt.json`：下载文件名、大小、来源与复制哈希
- `Builds/AssetResearch141/Ottoman/package-audit/glb-audit.json`：网格、UV、材质、贴图与骨骼检查
- `Builds/AssetResearch141/Ottoman/package-audit/gltf-structure.json`：原 GLB JSON 结构
- `Builds/AssetResearch141/Ottoman/package-audit/renders/`：原样五视图及 Blender 导入回执

不通过自动重展 UV 硬贴现有图集。若未来重新评估，先要求有效的作者源文件或完整重做 UV/贴图，再处理装备拆分和骨骼动画；当前包不进入角色适配或 Unity 验收。
