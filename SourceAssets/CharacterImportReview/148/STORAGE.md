# 148 项目空间记录

**2026-11-11 12:08（北京时间）**，新增 148 成品后的项目现场占用为 **13.05 GiB**。本批在同一轮内从 **14.75 GiB 降至 13.05 GiB**，`du` 实测减少 **1,825,517,568 B，约 1.70 GiB**，已计入新增对象和清理记录的占用。

| 本批处理 | 验证与结果 | 减少的文件占用 |
| --- | --- | ---: |
| 旧测试字体 | 44 条路径归并为 2 份独立内容，保留相对链接 | 340.68 MiB |
| 旧 Rules 快照 | 315 条路径归并为 29 份独立历史版本，保留相对链接 | 101.55 MiB |
| 143、144 普通客户端 | 148 验收后退役，删除前核对 GUID、关键哈希和无活动句柄 | 839.04 MiB |
| 148 受控战斗播放器 | 普通客户端接替后删除 `Native/FrenchEarlyBattle148.app` | 460.12 MiB |

359 条链接均逐条跟随读取并校验 SHA-256；31 个对象按 SHA 命名、独立保存为只读文件。不同历史规则版本、`.meta` 和许可保留，未链接主源码或 Library，也未改动源文件的硬链接与权限。源码没有新增跟踪文件删除。

当前普通 **148** 与回退 **147** 保留，清理后严格签名检查通过；通用旧 App、完整 warm134 与 Library、145–148 美术源、原始免费素材、脚本、视频、截图、报告和用户数据保留。DLL/PDB 暂缓。

本轮另有 **840 张 PNG、886,355,896 B（约 0.825 GiB）**，已由主任务在完整视频解码和画面检查后删除。其收据为 `Builds/AssetResearch148/frame-cleanup.json`；这一步发生在本批 `du` 起点之前，单列记录。此前 146/147 已清理量不计入本轮。

## 恢复旧测试字体与 Rules

原相对路径仍可直接读取。要将某个旧测试目录单独复制出去，可先在项目目录恢复普通文件。以下分别恢复一份字体和一份 Rules：

```sh
python3 Builds/StorageCleanup148/cleanup148.py restore Builds/Tests/native-smoke-116-production-NEPzkn/project/Assets/Resources/Fonts/NotoSansCJKsc-Regular.otf
python3 Builds/StorageCleanup148/cleanup148.py restore Builds/Tests/native-smoke-116-production-NEPzkn/project/Assets/Resources/Rules.json
```

最后一个参数也可用旧测试目录前缀，例如 `Builds/Tests/native-smoke-116-production-NEPzkn/`。恢复时校验独立对象 SHA，保留原文件模式和修改时间，拒绝覆盖内容不同的现有文件；对象存储继续保留。字体和规则各一份从归档还原普通文件的内容检查已通过。

对象存储、清单和恢复脚本必须随项目保留：`Builds/StorageCleanup148/objects`、`candidates.json`、`cleanup148.py`。逐路径原哈希、目标和执行结果见同目录 `operations.jsonl`；构建 GUID、前后 `du` 和保护检查见 `report.json`。
