# 近卫军高帽配件 145

已取得并处理 icould 的免费近卫军 börk 原件，生成 4,935 三角面的配件、独立 UV、毡布贴图和额饰材质。原轮廓包含高帽、后垂布、帽口内侧和正面勺形饰件。它供后续近卫军整身制作使用，本轮没有替换游戏中的人物。

来源：[Janissary Helmet / icould](https://sketchfab.com/3d-models/janissary-helmet-ec44541da0154e9ab3291e9810d40a96)，[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)。本次修改为减面、单位与安装原点调整、重新展开 UV、制作毡布与黄铜色表面、烘焙贴图；使用时保留作者、来源、许可和修改说明。原作者包没有彩色贴图，派生贴图为本项目制作。

原 ZIP 为 1,362,786 字节，CRC 检查通过；内含 `source/turenian börk2.fbx`，SHA-256 为 `1bed23b8ab63e5e1374d5d07fbdb4d3926d48f8a168c3dade2e378cb28709211`。原件共有 30,851 三角面、一个有效网格和两个空网格，空网格不进入成品。

派生配件为 4,935 三角面、2,658 顶点、两个材质槽。暂按约 0.546 米总高准备，最终尺寸以真实角色帽口贴合为准；原点设在帽口附近，后垂布保留向下长度。减面后的原顶点到低模表面距离最大 1.07 毫米、95 分位 0.47 毫米，低模顶点到原表面最大 1.47 毫米；这些是顶点采样距离，正侧背轮廓另经实际渲染检查。

白色毡布使用 1024² 颜色、1024² 切线法线、512² 粗糙度贴图；颜色按 sRGB 导入，另外两张按线性数据导入。小面积黄铜饰件使用独立常量材质（线性基色 `0.42/0.25/0.07`、金属度 `0.8`、粗糙度 `0.38`），不引用布料图集，避免细小 UV 岛的颜色和法线污染。源网格的衣料接缝与折褶保留，新 UV 没有退化三角。

`verify_hat145.py` 在全新 Blender 场景中读回导出的 FBX，校验三角面、材质、有限 UV/顶点及三张贴图尺寸，再用实际烘焙贴图渲染正面。该图与编辑源的正侧背图已检查。没有执行 Unity 构建或动画测试，角色安装与头骨绑定将在整身服装制作时进行。

本地成果位于 `Builds/AssetResearch145/JanissaryHat/Prepared/`：`JanissaryBork145.blend`、`JanissaryBork145.fbx`、三张 `Bork145*.png`、`prepared-review.json` 和 `fbx-readback.json`。作者下载页与原包清单位于上一级。原件及一份可编辑派生文件保留，重复 Downloads 包在 SHA 核对后清理。

[原项目私有云盘中的 145 预览](https://drive.google.com/drive/folders/1SZshVA75uqwc1v6YMwqKHEKsx8ezjTeU)展示独立配件。整兵造型按[约 1720 年的馆藏参考](JANISSARY-ART-BRIEF145.md)制作；高帽不能替代长衣、腰带、裤鞋与完整动作。

复现工具：`inspect_hat145.py` 读取原包并渲染，`prepare_hat145.py` 制作派生配件，`verify_hat145.py` 独立读回。均使用 Blender 5.2.1、`--disable-autoexec` 和 CPU 两线程。生成材质的噪声来自 Blender 节点；没有改造原作者贴图。
