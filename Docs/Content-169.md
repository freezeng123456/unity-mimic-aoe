# 169 城镇征召与奥斯曼 Yörük

城镇中心新增紧急征召。奥斯曼集结 Bashibozuk，英国、法国、荷兰等欧洲文明集结 Militiaman。每次征召由选中的城镇中心发兵，同一种征召每方可完成一次。排队时支付资源并预约全部人口，取消按实付退回。 [《帝国时代 III》奥斯曼民兵与 City Defense](https://www.ageofempires.com/news/ageiii_de-update-13-27885/)

| 城镇中心指令 | 花费 | 到达 |
| --- | --- | --- |
| Levy | 150 食物 + 150 钱币 | 5 秒后集结 6 名 |
| City Defense | 400 食物 + 400 钱币 | 奥斯曼送达同名 I 时代母城卡后，可另集结 12 名 Bashibozuk |
| Conscription | 400 食物 + 400 钱币 | 其他适用欧洲文明送达 I 时代 Town Militia 后，可另集结 15 名 Militiaman |

City Defense 和 Town Militia 也使城镇中心的驻防射击伤害提高 50%。有一名村民驻防时，单发伤害从 9 升到 13.5。Bashibozuk 对重步兵远射有 1.25 倍伤害，对佣兵和攻城步兵有 1.5 倍伤害。两种守军分别以每秒 1.75% 和 2% 的最大生命值衰减，最低保留 1 HP，登船时暂停衰减。AI 在本土遭遇可见敌军且守兵不足时会支付费用征召。 [最新重步兵倍率](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-update-19-18309/)

奥斯曼开局、免费招募和母城支援统一交付 Yörük。每座完工城镇中心每 48 秒免费招募一名，升时代时继续计时。清真寺三项速度研究把间隔依次缩短至 44、38、30 秒。另一条研究线将上限从 25 扩到 45、70、99。Yörük 建城镇中心的贡献为常规工人的一半，其他建筑的施工速度保持原值。 [清真寺到达间隔](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-update-14-3853/) · [Yörük 城镇施工](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-update-15-30007/)

Yörük 继续使用项目已安装的免费劳动者骨骼、服装与动作。Bashibozuk 用现有免费近卫军骨骼和动作制作低帽冠、棕红外衣变体，Militiaman 使用项目自制低多边形模型。 [村民素材](../SourceAssets/CharacterImportReview/156/README.md) · [近卫军素材](../SourceAssets/CharacterImportReview/147/README.md)

## 验收与下载

84 项 EditMode 与 49 项 PlayMode 定向测试通过。测试中由玩家点击城镇中心征召、从母城发送 City Defense、完成第二次征召，并核对付费、退款和进场人数。存档恢复后仍由下单的城镇中心出兵，其他城镇无法重复下单。其余检查覆盖守军衰减、AI 应对袭击、驻防伤害、升时代期间免费招募、付费缩短间隔和建城速度。广泛回归中的旧采集日志夹具仍失败，168 源码重跑同样复现。证据位于 `Builds/Content169/`。

普通 macOS 客户端运行奥斯曼对法国开局，推进 300.91 秒后正常退出。ZIP 通过签名、CRC 与应用文件校验。归档位于 `Builds/Content169/Frontier-Reckoning-169-macOS.zip`，SHA-256 为 `bb5b773dc5a1d5c8101ccaf5519c51f51599fd8d76f64f282f0b17fe56863871`。168 对局存档可继续使用 168 客户端打开。
