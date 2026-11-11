# 149 劳动与自卫原生审查

`BuildCoureurWork149.Build` 在已有 warm 工程创建单独的审查场景和应用，克隆现有 `SkinnedUnits` 目录，只覆盖法国 `coureur` 的 I–V 时代。来源目录在创建场景和构建后核对 SHA；打开场景后重新加载资产引用。

- 输入资产：`Assets/Review149/CoureurWorker149.asset`
- 普通场景默认：`Assets/Frontier/Scenes/FrontierSkirmish.unity`
- 输出环境变量：`FRONTIER_COUREUR149_APP`，指向 `Builds/AssetResearch149/Native/CoureurWork149.app`
- 可选场景变量：`FRONTIER_COUREUR149_SCENE`
- 运行参数：`-screen-width 1280 -screen-height 720 -screen-fullscreen 0 -reviewOutput <绝对路径/Builds/AssetResearch149/Native/Encounter> -frontierDataDirectory <独立149目录> -logFile <独立149日志>`
- 原生运行不用 `-batchmode`；输出目录中的 `frames` 必须为空

固定 54 秒、30 fps、1,620 帧，正常 `MatchSimulation` 推进 540 步。七名法国工人分别木材/矿/食物采集、单人付费建造 25 秒住宅、修复遭真实敌军破坏的另一住宅，以及远射、近战和伤亡。初始工人、资源点、完整待损住宅、敌军、II 时代和资金都是明示的夹具，记录初始世界；运行中只下达合法命令，不改 HP、施工或资源。

所有指定攻击只在目标对下令玩家实际可见后发出；远处敌军先执行移动。采集、施工、修理和作战分镜展示，输出 8 张截图。选择栏展示当前工人，劳动样本记录真实工作目标、动作变体与每件装备可见性；选中人物才要求逐帧状态同步，以遵守普通 WorldView 的离屏降频。

`receipt.json` 保存命令、资源余额、支出、施工/修理逐步状态、动作和镜头记录；`events.jsonl`、`initial-world.json`、`final-world.json` 保留实际模拟证据。验收包括三个指定工人的真实采集收入与资源消耗、资金全账核对、住宅支付和完工、修理付款与 HP 增长、战斗实际伤害及死亡、模型/工具无回退、移动距离和正常/近距离镜头。

实际运行记录位于 `Builds/AssetResearch149/Native/Encounter2`。第一次录制因 macOS 失焦暂停中断，审查脚本随后在这种情况下调用游戏的恢复操作。第二次完整推进 540 步并正常退出。完整录像经全帧解码和抽样检查后，清理逐帧 PNG，保留录像、截图和原始账本。
