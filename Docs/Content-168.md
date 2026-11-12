# 168 奥斯曼常规兵种

II 时代开始，兵营、马厩和铸炮厂各有一种奥斯曼专属选择。奥斯曼马厩用 Deli 替代通用骠骑兵，法国等原有文明保留各自的骠骑兵。 [《帝国时代 III》奥斯曼兵种更新](https://www.ageofempires.com/news/ageiii_de-update-13-27885/)

| 兵种 | 招募 | 战场用途 |
| --- | --- | --- |
| Azap | 兵营，60 食物 + 40 木材，1 人口 | 14 射程短弓对轻骑兵为 3.5 倍，切换长戟后对骑兵为 4 倍 |
| Deli | 马厩，110 食物 + 90 钱币，2 人口 | 6.8 移速和 1.2 秒挥刀间隔，可快速接近炮兵与散兵。每名骑手有 315 生命 |
| Humbaracı | 铸炮厂，110 食物 + 80 钱币，2 人口 | 榴弹对火炮为 2 倍，对骑兵为 0.25 倍，邻近单位按各自克制关系计算溅射。对建筑的单发攻城伤害为 50 |

三种兵可付费研究 III–V 时代升级。Azap 的短弓逐阶增加 1、1、2 射程。Deli 和 Humbaracı 的 IV 时代升级分别叫 Rumeliots 和 Ulufelis。军事牌组含三种 II 时代增援，科技牌组可发送 Cebeci，为 Abus Gunner 和 Humbaracı 增加 20% 基础生命。AI 根据可见骑兵、散兵、火炮与建筑调整三种兵的招募优先级。 [Cebeci 与 Azap 升级](https://www.ageofempires.com/news/age-of-empires-iii-de-update-13-58326/) · [Humbaracı 平衡更新](https://www.ageofempires.com/news/age-of-empires-iii-definitive-edition-update-19-18309/)

新兵采用项目内自制模型部件和现有动作系统。Azap 的短弓与长戟随攻击模式切换，Deli 配羽饰、马具和军刀，Humbaracı 配缠头帽和榴弹投掷动作。本轮实现常规招募、晋阶和部分母城支援。原版额外姿态、专属卡牌和个别晋阶附带效果仍可继续补齐。

## 验收与下载

59 项 EditMode 和 37 项 PlayMode 定向检查通过。生产指令实际扣除资源并预约人口，七名 Azap 从母城到达。测试通过定向攻击让 Azap 分别以短弓攻击轻骑兵、以长戟攻击重骑兵，让 Deli 接近指定火炮，并让 Humbaracı 攻击火炮、骑兵和建筑。溅射测试核对了第二目标的独立倍率。界面测试检查短弓与长戟的显隐、骑马关节和榴弹投掷动作。

普通 macOS 客户端以奥斯曼对法国在河图推进 305.01 秒，进入 II 时代并正常退出。ZIP 的归档内容和签名已核对，文件在 `Builds/Content168/Frontier-Reckoning-168-macOS.zip`。SHA-256 为 `e563cc2cd8312a826123dc82f9537eaf9bcb39e5085ced4629bd76b31b07a8e3`。

本版规则目录有更新，167 对局存档可继续用 167 客户端打开。

扩展检查中的两项旧美术用例仍失败。回到 167 源码重跑也复现了同样结果，分别涉及近卫军在蓄力期间切换兵器的预期和新版清真寺的旧网格节点名称。结果保存在 `Builds/Content168/baseline167-art.xml`。
