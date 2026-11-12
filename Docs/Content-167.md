# 167 奥斯曼 Palace Intrigue

II 时代的 Palace Intrigue 船运消耗一次机会，35 秒送达。完成后，清真寺可用普通研究队列办理三项付费改革，每项耗时 15 秒。III 时代的 Mosque Construction 使普通清真寺研究减价 50%，改革减价 30%。已经支付的订单保留原扣款，取消时按实付返还。 [原版清真寺折扣](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-update-19-18309/)

| 清真寺研究 | 时代与原价 | 生效结果 |
| --- | --- | --- |
| New Order Infantry | III，2200 木材 | 集结 20 名新军步兵。普通近卫军船运改送新军步兵，原近卫军及兵营招募保留。IV 时代新增新军步兵招募 |
| Kapikulu Corps | IV，2500 食物 | 集结 5 名 Spahi，现役和后续 Spahi 获得 10 个百分点近战抗性 |
| Topçu Corps | IV，2000 钱币 | 集结 3 门巨型射石炮，现役与后续重炮的人口占用由 7 降至 6 |

新军步兵每名花费 60 食物和 70 钱币，训练需 50 秒。现役和已预约训练共同计入 20 名上限。III 时代可从独立船运先获得 6 名。研究集结按空位发兵，超出上限的部分等待下一次有空位。 [原版新军招募](https://www.ageofempires.com/news/ageiii_de-update-13-27885/) · [20 名上限](https://www.ageofempires.com/news/age-of-empires-iii-update-13-38085/) · [三项清真寺改革](https://www.ageofempires.com/news/age-of-empires-iii-de-update-13-58326/)

新军步兵可在齐射、散射与防御三种射击姿态间切换。齐射对重步兵为 2 倍，散射对火炮为 2 倍，防御射击对骑兵为 2.5 倍。坚守射程为 18，近战对骑兵为 3 倍。Sürat Assault 使全体己方新军步兵以刺刀作战并加速 8 秒，共用 90 秒冷却。III、IV、V 时代自动提高生命和攻击。当前散射改变射击克制，使用项目现有队形调度。 [原版 Sürat Assault](https://www.ageofempires.com/news/aoe3de-update-5208/) · [原版坚守射程与骑兵护甲](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-data-patch-for-build-15-59076/)

本地客户端以现有免费奥斯曼蒙皮和动作制作深蓝制服与较矮帽冠的新军变体。原始近卫军造型保留。 [原始免费素材来源](../SourceAssets/CharacterImportReview/147/README.md)

## 对局验收

奥斯曼对英国的受控对局付费建清真寺，从 I 时代正常升至 IV，并通过正常指令发送船运和支付改革。先用独立船运获得 6 名新军步兵，新军改革到账 14 名，余下 6 名在存档和局域网客户端保留，空出名额后按原数到齐。后续母城四人船运实际交付新军步兵，旧近卫军仍在。IV 时代实际支付 60 食物和 70 钱币招出补员。

验证折扣在研究排队期间送达时，已付订单保留 2200 木材，读档后取消按实付返还。重新排队支付 1540 木材。骑兵改革后实际受击少损失 10 点，重炮改革在现役、母城到货、工厂生产和磁盘恢复中均按 6 人口结算。定向对局检查了三种姿态对指定目标的伤害、18 射程原地坚守，以及刺刀冲锋的冷却恢复。

鼠标验收通过母城发送、清真寺付费研究、牌组实时换成新军增援，以及战场姿态和冲锋按钮。48 项 EditMode 与 43 项 PlayMode 检查通过。对照画面和结果存于本地 `Builds/Content167/`。

普通 macOS 客户端从空数据目录启动奥斯曼对英国，在河图推进 289.21 秒后正常退出。归档内 301 个应用成员的 SHA-256、622 个文件的 CRC 和应用签名均通过检查。客户端包为 `Builds/Content167/Frontier-Reckoning-167-macOS.zip`。166 对局存档使用 166 客户端打开。
