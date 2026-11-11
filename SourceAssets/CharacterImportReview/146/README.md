# 近卫军 146：完整角色与本地动作审查

本轮将新制长衣、现有头手眼、改型高帽和前装火枪装配成一套奥斯曼近卫步兵。角色 FBX 为 19,149 三角、67 骨架、5 个蒙皮网格，火枪另有 1,948 三角。整套 21,097 三角。所有新角色素材免费；脸、双手和眼球保持原 UV、贴图及权重。

造型沿用 [145 年代与馆藏依据](../145/JANISSARY-ART-BRIEF145.md)。新衣的几何、离线布料松弛、动作姿势修正与许可见 [服装说明](clothing/README.md)；1.50 m miquelet 火枪的实物依据、结构、贴图与握点见 [火枪说明](weapon/README.md)。帽来源为 icould 的 CC BY 4.0 资产，人体与骨架来源为 Andy Woodhead 的 CC BY 4.0 资产，完整归属与修改记录沿用 145 及服装说明。馆藏照片只作研究，不作游戏贴图。

## 已落地内容

- 长衣、蓝绿束带与宽裤、白色小腿包覆、低鞋为独立新几何；帽子按原头部比例拟合并绑定 `head`
- 走步、抬枪、装填和近战检查使用既有英国前装枪动作的实际关节样本；修复裤腿穿衣、衣服内外层权重不一致，以及厚度算法产生的腋下细刺
- 新衣合并成一个蒙皮网格与一套图集：2K 颜色、2K 法线、1K 金属度/光滑度；原脸手眼贴图继续复用，高帽和火枪保留独立材质
- Unity 导入与装配检查通过：67 骨架 rest、顶点权重、9 个材质槽、真实枪口和左右手挂点均检查；当前原客户端仍为 144，146 在隔离审查工程中

## 复现顺序

输出全部位于被 Git 忽略的 `Builds/AssetResearch146`。复用 `Builds/Tests/native-smoke-134-assets-nfm06274/project`，不另建 Unity 工程或复制 Library。

1. Blender 运行 `clothing/build_clothing146.py`，再运行 `clothing/verify_clothing146.py`
2. `attach_headwear146.py --source Builds/AssetResearch146/Clothing/JanissaryClothed146.blend --output Builds/AssetResearch146/Assembled --skip-preview`
3. `export_character146.py --source Builds/AssetResearch146/Assembled/JanissaryHeadwear146.blend` 烘焙图集并导出 FBX
4. Python 运行 `stage_review146.py`，仅复制新增的派生 FBX、贴图和 Editor 工具
5. Unity 执行 `InspectJanissary146.Run`，将 `FRONTIER_JANISSARY146_INTAKE_OUTPUT` 指向绝对路径 `Builds/AssetResearch146/UnityAudit`
6. Python 运行 `write_review_manifest146.py`，从真实导入结果生成显式材质与 marker 绑定
7. 将 `FRONTIER_JANISSARY146_MANIFEST` 指向生成的 `UnityAudit/manifest.json`，Unity 执行 `PrepareJanissary146.PrepareAndRender`；渲染需要图形设备，不使用 `-nographics`

Blender 使用 `-b -t 2 --disable-autoexec --python-exit-code 1 --python`，脚本参数放在 `--` 后；Unity 使用 `-batchmode -quit -job-worker-count 4`。输出报告为 `Clothing/readback.json`、`Character/export-report.json`、`UnityAudit/intake.json`、`prepare.json` 和 `key-poses.json`。

## 动作与验收边界

派生动作只移除旧英国服装节点的 77 条恒定绑定，保留骨骼和枪挂点。源动作、派生动作、45 相位姿态样本均留在本地忽略目录，不能随这份源码提交到公共 Git。动画使用范围继续沿用既有 Kevin 资产约束，人物的 CC BY 许可不扩大动画许可。

静态装配和运行时 9 组动作 × 5 个相位共 45 个样本已通过。最大关节位置差 9.28 微米、角度差 0.000302 度。第一轮发现 Unity 在移除绑定时重建 quaternion tangents；现已补上原动作烘焙同样的四元数连续性处理，保持原对照阈值，并同时记录运行时曲线哈希、时长与循环设置。真实地图内的连续行走、交战、死亡和正常视距审查仍是替换生产角色前的下一步。

Unity 已输出 12 张完整装备姿势图，全部通过非空和照明检查。人工查看待机、行走、瞄准、中段装填与近战后，确认枪械跟随和主要衣摆动作可见；抬臂时肘外侧仍有小片折边，正式替换前需修整并在正常地图视距复查。批量截图先完成一遍渲染读回再截图，解决首帧偶发错误图集；取景对蒙皮烘焙显式补偿导入缩放，避免将约 2 m 的人物误算成百米范围。

本轮审查图保存在原私有 Drive 的 [146 角色审查目录](https://drive.google.com/drive/folders/1ghR9dhtIF0LqcxbXl5i5faVnrZ77gGCW)，不是已安装客户端的实战画面。

并行清理本轮另释放约 5.48 GiB 项目占用，见 [空间清理记录](../../../Docs/Storage-Cleanup146.md)。
