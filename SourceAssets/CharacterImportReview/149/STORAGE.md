# 149 项目空间整理

2026-11-11 12:49（北京时间），本批清理了 **969 个旧测试编译输出**，保留一个可恢复归档后，文件分配占用净减少约 **714 MiB（0.697 GiB）**。项目现场 `du` 为 **12.56 GiB**；149 美术任务同时生成新资产，本批节省量按清理集合单独计算。

| 处理项 | 数量与结果 |
| --- | --- |
| 旧 `Frontier.*.dll/.pdb` 展开副本 | 969 个，原内容 810,698,804 B，占用 812,535,808 B |
| 压缩归档 | 63,022,164 B，逐项读回 SHA-256 全通过 |
| 恢复检查 | 恢复一组 9 个 DLL/PDB，再读回 SHA；通过后移除检查副本 |
| 保护检查 | 无 Git 跟踪文件或活动句柄进入清理；147、148 普通客户端严格签名检查通过 |
| 上轮对象存储 | 31 个对象哈希、359 条相对链接全部通过 |

只移除了旧测试的展开编译产物。源码快照、Rules、报告、媒体、原始资产、完整 warm134、当前 149 工作目录及 147/148 客户端保留。本批不重复计算 148 及更早的清理量。

## 恢复旧编译产物

归档及收据位于本地忽略目录 `Builds/StorageCleanup149`，其中 `retired-test-assemblies.tar.xz` 的 SHA-256 为 `fecafbf83723a2778bff1a305fc91a64ed1b0a4c17bd93f684e7d6e541261cca`。保留该归档、`candidates.json` 与 `cleanup149.py`，即可按原路径恢复某个旧测试目录；恢复脚本拒绝覆盖内容不同的现有文件。

```sh
python3 Builds/StorageCleanup149/cleanup149.py restore Builds/Tests/iteration-090-lwYrOjeE
```

`candidates.json` 记录删除前的路径、大小、分配占用和 SHA；`operations.jsonl` 逐项记录删除；`report.json`、`archive-verification.json`、`restore-check.json` 保存验收结果。

## 剩余占用与防复发

| 目录 | 当前占用 | 用途 |
| --- | ---: | --- |
| `Docs/Evidence` | 3.41 GiB | Git 跟踪的历史验收日志和图片，本批保留 |
| warm134 | 2.84 GiB | 当前美术整合与验证工程；其中 Library 2.31 GiB，继续复用 |
| 其他旧测试 | 1.68 GiB | 源码快照、报告、图片与对局证据 |
| `Builds/macOS` | 1.04 GiB | 当前 148、回退 147 及早期通用客户端 |
| `.git` | 0.94 GiB | 版本历史；垃圾对象为 0 |

旧的 267 个 `run.py` 都将编译 DLL 写入各自目录，其中 251 个还会复制整个播放器，例如 `Builds/Tests/native-smoke-105-nunit-stable-zZUVjI2f/run.py` 的编译与 `ditto` 步骤。当前 `Tools/test.sh` 只新建报告目录；149 的 `stage_review149.py` 固定复用 warm134，并按 SHA 只复制变化资产，没有复制 Library。

最小防复发措施是把“验收完成后的收尾”放在同一入口：保留该轮报告、截图、来源清单和当前/回退客户端；回收临时播放器与独立编译副本，需要保留精确历史二进制时压入一个已验证归档。此次只分析该入口，未改构建或测试代码。
