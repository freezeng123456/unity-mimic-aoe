# 177 骑射手与奥斯曼弓骑战术

奥斯曼和俄国在第三时代可从马厩招募 Cavalry Archer，替代两国的龙骑兵入口。骑射手使用蒙皮人物、骑乘动作、短弓、箭袋和近战弯刀，奥斯曼使用裹布头巾，俄国使用毛皮帽。

| 项目 | 本项目数值 |
| --- | --- |
| 招募 | 第三时代，100 食物、60 钱币，36 秒，2 人口 |
| 生存与机动 | 265 生命，速度 7，近战抗性 30% |
| 远射 | 13 伤害，12 射程，1.5 秒间隔，对重骑兵 3 倍、火炮 2 倍、村民 0.5 倍 |
| 近战 | 6.5 伤害，对重骑兵 4.5 倍、火炮 2 倍，切换为弯刀 |
| 攻城 | 8 伤害，6 射程，3 秒间隔 |
| 升级 | 第四时代近卫增加 30% 基础生命和伤害，第五时代帝国再增加 50% |

基础单位数值参考原版 100.19.18309 的游戏数据提取记录。放箭前摇按本项目节奏设为 0.9 秒，Flight Archery 生效后为 0.2 秒。近卫研究沿用项目普通兵种的 300 食物、300 钱币和 55 秒，帝国研究为 600 食物、600 钱币和 70 秒；这些费用与时长是本项目配置。两国本轮共用普通近卫及帝国升级，俄国专属 Dvoryane 与 Sovnya 继续列入内容差距。 [原版骑射手数据](https://aoe3database.com/units/cavalry-archer)

两国各有第三时代五人和第四时代八人的母城船运。奥斯曼另有两张战术卡，送达后生效。

| 卡牌 | 时代 | 效果 |
| --- | --- | --- |
| Akincis | III | 骑射手训练时间减少 15%，即 30.6 秒。轻骑兵对村民的远射倍率增加 1.0，骑射手从 0.5 倍变成 1.5 倍 |
| Flight Archery | IV | Azap 与骑射手增加 15% 基础伤害并更快放箭，Azap 的远射间隔从 1.75 秒降至 1.5 秒 |

原版 13.58326 把 Flight Archery 的训练加成改为伤害加成，并把骑射手训练加成交给 Akincis。15.30007 另将 Flight Archery 升级后的 Azap 远射间隔设为 1.5 秒。 [原版卡牌调整](https://www.ageofempires.com/news/age-of-empires-iii-de-update-13-58326/) · [Azap 射速调整](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-patch-for-build-15-30007/) · [Akincis 的村民倍率](https://aoe3database.com/cards/akincis)

AI 会根据已见重骑兵选择骑射手，并按现有弓骑数量评估战术卡。共享的升级、付费队列、人口、船运、保存恢复与局域网世界投影沿用现有流程。模型继续使用已安装免费部件和 176 的军服，来源与署名见素材说明。 [素材来源](Asset-Licenses.md#177-骑射手)

65 项 EditMode 与 36 项 PlayMode 定向检查通过。前者覆盖两国付费训练、人口、晋阶、卡组与船运送达、逐类伤害、放箭前摇、Azap 射速、磁盘冷恢复、局域网投影及 AI 付费选兵；后者用真实鼠标点击招募，验证骑手到达指定位置、马腿步态、向指定骠骑兵放箭并造成伤害，以及切换弯刀后的实际近战。全名册检查现覆盖 124 个有可见人物的单位定义。测试结果保存在本地 `Builds/Content177/edit.xml` 与 `play.xml`。此前五项水战回归失败继续记录在 [175 说明](Content-175.md)，本轮没有把它们计入通过范围。

场景截图原件保存在 `Builds/Content177/Images/`，640 像素 JPEG 预览在 `Previews/`，每张约 30 KB。截图来自实际 WorldView 的付费招募与定向战斗检查。人物复用免费身体与军服，脸型、下肢与马匹仍有共用；本轮不能视为全名册美术已经达到原版水平。

最终普通客户端以奥斯曼对法国、蜿蜒河谷、Autoplay ×8 冷启动，推进 1288.53 个游戏秒，双方自然进入第四时代。AI 实际付费训练了 2 名骑射手，并记录 21 次射击；本局尚未完成终局。客户端通过正常 Quit 退出，退出码 0，没有异常日志，build GUID 为 `836a0316b659489da2afc41621dc7bb7`。记录在 `Builds/Content177/NormalSmokeConfirmed/smoke.json`，总验收见 `Builds/Content177/acceptance.json`。×8 观察时 HUD 出现 “Simulation is catching up”，这轮不作为性能验收。

此前 `NormalSmokeFinal` 的采集器在正常退出请求后等待 20 秒，未捕获最终退出码，其 `REVIEW_REQUIRED` 原始记录保留。补验延长退出观察至最多 120 秒，实际退出码已捕获为 0；没有强制结束进程，也没有据此修改游戏代码。

普通 macOS 客户端构建与签名校验通过。压缩包 `Builds/Content177/Frontier-Reckoning-177-macOS.zip` 为 218078976 字节，SHA-256 为 `7d19a8e10f61ece98a945bb88ca9bb7506640f858b2c7b368fe5ea5c84ee6c2f`。301 个应用文件或链接逐项匹配，全部 ZIP 成员通过 CRC 检查，打包前后应用签名均通过。验收记录在 `Builds/Content177/client-package.json`。

175 的展开客户端已在从 ZIP 恢复并比对 301 个应用成员及签名后移除，清理该应用的磁盘占用约 543 MiB。保留版本号为 176、177 的展开应用以及旧版 ZIP，记录在 `Builds/StorageCleanup177/app-175-removal-report.json`。源码改动与本地成果保留在当前开发分支，本轮未推送 GitHub。
