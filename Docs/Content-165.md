# 165 英国 Rangers 船运

英国 IV 时代可从母城发送一次 Rangers，消耗一次船运机会，35 秒送达。现有长弓兵换装为近卫游骑兵，保留对象编号、受伤比例和正在执行的指令。兵营改用 60 食物和 60 钱币招募游骑兵。已付费的长弓训练在原进度结束时产出相同数量的游骑兵，母城长弓增援也在到货时按相同数量换装。卡牌授予老练和近卫两级，若同级研究仍在排队，则返还已支付的费用。原版的 IV 时代卡覆盖战场、兵营和母城，后续补丁加入近卫升级。 [原版转换规则](https://www.ageofempires.com/news/age_of_empires_iii_de_update_13_690/) · [原版近卫升级](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-data-patch-for-build-15-59076/)

游骑兵基础射程为 18，远程抗性 35%，基础射击伤害为 19，对重步兵乘以 2。卡位 Yeomen 改为 Baker Rifles，提供 4 射程和对重步兵 +0.25 倍率。Siege Archery 改为 Ranger Combat，提供 15% 基础生命与攻击。两张卡已生效时换装会继承对应效果。转换前射出的火箭和已经开始的灼烧继续结算。保留长弓路线可以继续使用 26 射程的火箭攻城。 [原版 Ranger Combat](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-update-13-12327/) · [原版 Baker Rifles 射程更新](https://www.ageofempires.com/news/age-of-empires-iii-de-update-13-58326/)

本地客户端沿用已安装的免费英国火器兵蒙皮、贴图和动作，用深绿色军服区分游骑兵，袖口保留队色。公开源码支持原生绿色军服模型回退。 [英国资产来源](../SourceAssets/CharacterImportReview/BRITISH-ATTRIBUTION.md)

## 对局验收

英国对奥斯曼的受控对局通过正常指令升至 IV 时代、付费训练和发送船运。长弓兵在火箭离弦后换装并继续移动。磁盘恢复后旧火箭命中并点燃住宅。局域网客户端收到换装，已付费训练的队列编号保持一致。两种新旧训练订单和一份已接受的 6 人母城增援都实际到货。游骑兵对指定奥斯曼近卫军的首枪造成 70.54 点伤害。

鼠标操作验证了 III 时代锁定、IV 时代发送、船运送达后母城卡位改名，以及后续点击 Ranger Combat 提升现有部队生命上限。战场和选中面板同步切换，画面存于本地 `Builds/Content165/Images/`。46 项 EditMode 与 38 项 PlayMode 检查通过。

普通 macOS 客户端从空数据目录启动英国对奥斯曼，在河图推进 323.51 秒后正常退出。归档内 301 个应用成员的 SHA-256、622 个文件的 CRC 和应用签名均通过检查。本地包为 `Builds/Content165/Frontier-Reckoning-165-macOS.zip`。164 对局存档请使用 164 客户端打开。
