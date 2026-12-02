# 193 四个文明的港区

四个文明的码头采用不同的仓库和装卸结构。相同的栈桥连接船只泊位，陆侧门槛接入此前生成的村路。

![四个文明的码头近景，左上法国、右上奥斯曼、左下英国、右下荷兰](Showcase/quay193-four-civilizations.jpg)

- **法国**使用浅色石仓、蓝灰四坡板岩顶和侧面老虎窗。石拱装卸门朝水，独立木吊机伸向栈桥。[路易斯堡历史码头](https://www.parks.canada.ca/lhn-nhs/ns/louisbourg/decouvrir-discover/visite-tour/est-est_quay)
- **奥斯曼**使用砖石相间的三道拱廊、两座低铅顶和青绿饰带。吊架置于侧面，货物可以经过正面敞廊。[Archnet 货仓拱廊档案](https://www.archnet.org/sites/2017?media_content_id=97393)
- **英国**使用横向木板仓与红瓦顶。仓前另伸出一座敞开的木构修船棚，能从侧面看到檩条与支撑。[Historic England 泰晤士河船坞档案](https://historicengland.org.uk/images-books/publications/greater-thames-estuary-historic-environment-research-framework-2010/gt-research-framework-2010-pt1.pdf#page=91)
- **荷兰**使用红砖阶梯山墙和上下两层装卸窗。吊梁从山墙直接伸到货位上方，接入荷兰聚落的砖路。[阿姆斯特丹运河区建筑档案](https://whc.unesco.org/en/urban-heritage-atlas/amsterdam/)

![荷兰货栈的同机位近景，左为 192，右为 193](Showcase/quay193-dutch-comparison.jpg)

## 验证

42 项定向 PlayMode 检查通过。使用各文明自己的工人和实际建造命令，四种码头均扣除费用、完成建造并把渔船送到泊位外的可航水域。几何测试读取旋转后的真实网格，检查四段施工、装卸通道、码头边界和桥岸上的原有点选操作。

对照图使用相同种子、地点与镜头。四个文明在改造前后的世界状态文件分别逐字节相同。四种码头均使用 4 个渲染器，网格为 8,908 至 10,002 个顶点。

普通 macOS 客户端加载四文明港区演练，把四种码头放到同一场对局。法国炮艇收到攻击指令后，持续攻击指定的奥斯曼码头。全段对该目标有 9 次开火和 8 次伤害记录，游戏内 24.7 秒后正常退出。照片右侧是靠近镜头边缘的两座远岸码头。193 ZIP 已核对 187 个应用成员和签名。[193 验收记录](Evidence/193/acceptance.json)

![193 普通客户端中的四文明港区演练](Showcase/quay193-native.jpg)
