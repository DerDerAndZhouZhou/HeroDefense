# 跃动小子录播观察记录

## 2026-07-13 全宽攻击解释纠正
- 先前“固定 17 列、从公共区起覆盖 -0.8~0.8”的方案属于错误扩展，不能继续作为玩法依据。
- 用户要求以原始守桥版本为准：攻击覆盖与桥面分岔结构绑定，而不是与整个屏幕宽度绑定；具体弹道生成和分岔命中模型须以原版画面证据及用户最终确认后的规格为准。
- 在分岔覆盖规则确定前，不继续修改战斗美术构图，避免错误功能再次反向污染效果图。

## 2026-07-13 人数 Buff 与全宽弹幕结论
- 人数 Buff 的可验证语义固定为：`1 -> 2`，人数上限为 2；每人基础射速 4.8，因此双人总射速为 9.6。重复取得人数 Buff 不继续叠人，也不改变单发伤害。
- 左右操作只控制角色横向站位，不能参与瞄准；攻击生成位置固定为覆盖全桥的 17 个横向列，保证玩家位于任一侧时仍能攻击左右两路全部怪物。
- 高射速全宽弹幕会快速消耗池容量；先推进并回收旧弹、再生成新弹，同时移除已失活引用，可避免回收对象被同帧重复登记。
- 美术效果图必须保持原玩法骨架不变：开局飞行、人数 Buff 后双人飞行，落地双人步行，全宽弹幕；风格变化仅影响材质、造型、配色与背景表达。

## 2026-07-13 可玩闭环抢救结论
- 用户在 Unity 中看不到攻击与 Buff 变化的直接原因不是 Core 缺失，而是 `ShanhaijingGamePresenter` 没有消费已经存在的 `ProjectilePool`、`AutoFireController`、`CombatHitResolver`、`ObstacleQueueController` 与 `BuffGateController`；原表现层仍用 15 个静态方块假装弹道，并每 0.45 秒直接扣怪物血。
- `SampleScene` 保存的是 Unity AssetDatabase 当前使用的十六进制脚本 GUID，但两个脚本 `.meta` 写成了非标准 Base64 字符串；当前 Library 缓存能运行，干净重载可能丢脚本。已把 `ShanhaijingGamePresenter.cs.meta` 和 `BridgeDefenseGame.cs.meta` 修正为场景实际 GUID。
- 开局 Buff 过去只收集字符串 ID，进入战斗又把临时攻击加成归零；现已从基础攻击 18 开始按 `攻击x2` / `攻击+2` 顺序结算，HUD 实时显示，进入战斗后真实改变子弹伤害。
- 战斗 Buff 以同材质滚落宝石呈现，子弹命中固定 `+1` 并被吸收，角色经过右路后才应用；左路经过显示未获得。怪物事件改为每批连续生成 4 排、每排 8 只，批次清完后再在怪物批与 Buff 之间随机穿插。
- 当前 Unity 运行画面仍是程序化占位表现，不作为最终美术验收；四画风效果图继续留在 `art_review`，未导入工程。

## 2026-07-11 风格重定约束
- V4 画面只保留空间规则，不再作为风格目标：下半屏公共宽路、中段后 Y 型分岔、桥宽约 84%、左支路独占障碍/道具、右支路普通怪两排且每排 4 只、玩家固定向上射击。
- 风格候选必须是可量产的完整视觉系统，而不只是单张概念画：同一方向要能覆盖场景、角色、怪物、障碍、Buff 门、HUD、按钮、特效和结算页。
- 微信/抖音竖屏小游戏的选择标准优先级为：小屏即时可读 > 战斗信息层级 > 量产一致性 > 性能/包体 > 差异化 > 单张概念图精细度。
- 当前美术探索与正式玩法底座并行；所有草案都留在 `art_review/style_exploration/`，在用户选择前不进入 `engine/Assets`。
- 当前 Unity 包含 `com.unity.test-framework 1.1.33`，可以直接建立独立 EditMode 测试程序集；工程尚无自定义 asmdef 或测试目录。
- 正式底座应新增到 `Assets/Game/Runtime/Core`，而不是继续扩写 1216 行的 `Assets/Scripts/BridgeDefenseGame.cs`；首批纯逻辑代码不引用 UnityEngine，旧原型场景因此可继续运行且便于逐步切换。
- 第一批可独立验收的边界为：`PlayerProgress` 最近 5 局滚动、`DifficultyDirector` 公式边界、相同种子的 `RunGenerator` 复现、`BridgePath` 在分流线前后选择路径；门、投射物和场景控制器留到后续独立测试任务。

## 2026-07-11 首轮风格草案视觉复核
- `朱砂木刻/国潮` 首稿实际更接近明亮国漫赛璐璐与国风绘本：朱红栏杆、靛青山体、云纹和角色轮廓在小屏上清楚；公共路、Y 型分岔、左侧 4 个障碍、右侧 2×4 小怪、三列直线弹道均正确。下一轮若继续木刻方向，应只加强刻线、套色错版和纸纤维，不改变当前高可读构图。
- `低多边形玩具 3D` 首稿的模块化手办、深蓝环境和金橙 UI 对比优秀，4 只横排辨识最稳；公共路/分岔/左障碍/2×4 小怪也正确。但只生成了两列弹道而不是三列，且底部双方向盘容易被误解为自由摇杆，二轮必须改为单纯左右点击区并补回三列垂直弹道。
- 两张图都未出现 Boss、商标或可读伪文字，能够进入风格盲评；它们仍只是完整场景草案，不得拆件或导入 Unity。
- `朱砂木刻` 二轮已经形成真正独立语言：粗细不齐刻线、五色套印、宣纸纤维和低频刀痕都明显；4 个左障碍、2×4 小怪和 3 列直线弹道完整，品牌辨识度最高。风险是缩到 360×640 后背景山纹/云纹可能抢注意力，正式版要把外围纹理对比再降一级。
- `纸雕机关` 首稿的纸边、压痕、统一阴影和纸立牌单位一致性好；公共路/中段分岔、4 个左障碍、2×4 小怪、3 列弹道都正确，材质记忆点强。风险是多层阴影若逐件拆分会扩大图集，正式资产应烘焙大部分 AO，并给左侧障碍补回更明确的 HP 条层。
- `低模手办` 二轮已修复首轮硬错误：恢复严格 3 列分离弹丸、底部改为左右单箭头点击区，4 个左障碍都有 HP/道具，右侧仍为 2×4；画风现在可用于选型。生成模型仍把分岔点放得偏上，选定方向后的正式构图必须回到 V4 的约 55% 高度基准。
- `纸雕机关` 二轮已补齐 4 条障碍 HP、4 个绑定道具、放大 2×4 小怪，并把连续光束改为 3 列分离金箔弹丸；同样仍有分岔偏上的问题。该轮用于判断纸雕视觉系统，不授权直接作为最终场景母版。

## 2026-07-11 正式玩法底座实现结论
- 公式边界测试复核发现：`clearCount=100` 时 `BaseScale=1.8`，最终难度约 `2.124`，尚未触及 `2.20` 上限；上限测试应使用 `challengeCount=clearCount=400`。测试和实施计划已同步修正，生产公式保持原规格不变。
- Unity/Tuanjie 能正确编译 `noEngineReferences=true` 的纯 C# 核心程序集；外部创建 asmdef/脚本后必须使用强制全量 AssetDatabase refresh，单纯 `scope=scripts` 可能显示假性的 0 tests。
- 相同 `saveId + challengeCount + buildVersion` 已由 FNV-1a 产生稳定种子，配方摘要在重复生成中一致；不同挑战次数会改变种子。
- 默认池会按挑战/通关阈值排除锁定条目、限制同事件三连、约束威胁/奖励预算和 Boss 20%～25% 占比；无法合法生成时返回固定安全配方。
- `BridgePath` 明确采用进度 0=玩家、1=远端：投射物在 `progress < splitProgress` 时仍属公共路，越过分流线后才按 x 进入左右支路；右路怪物越过分流线进入公共路后才追踪玩家 x；弹道方向恒为 `(0,1)`。

## 2026-07-11 第二批战斗核心边界
- 现有 `GuardBridge.Core` 已是 `noEngineReferences=true` 的纯 C# 程序集，真实子弹和 Buff 门状态机应继续留在该程序集；Unity 表现层只同步位置、播放命中/回收/过门动画。
- `Projectile` 只需要稳定的 `id/x/progress/speed/damage/active` 数据，按 `progress += speed × deltaTime` 沿 `(0,1)` 前进；分流和目标侧由现有 `BridgePath.ResolveProjectileSegment` 决定，不能写自动瞄准或旋转。
- Buff 门必须把“事件排程”和“实体充能”分开：`GatePending` 只暂停刷怪并等待 `aliveEnemyCount==0`；门生成后每个有效子弹 ID 只能计数一次、固定 `+1`、达到上限仍阻挡子弹；到达 CrossingLine 后根据玩家是否处于右路决定 Applied/Missed。
- 本批先实现可回放的纯逻辑与测试，不接入旧 `BridgeDefenseGame.cs`，避免在门/投射物规则未稳定前继续扩大单体脚本。
- 实现后验证子弹对象可以在池内复用，但每次激活都会获得新的单调 ID；这使门的“每个有效子弹只计数一次”去重可稳定工作，同时 x 在整个生命周期不发生改变。
- 门在达到硬上限后仍会吸收并失活后续子弹，数值保持上限；玩家在左支路经过时 `Missed/AppliedValue=0`，右支路时 `Applied/AppliedValue=CurrentValue`，完成结算后才恢复 `CanSpawnEnemies=true`。

## 2026-07-11 三套世界观团队讨论结论
- 海岸主题推荐“潮汐玩具海防”：双绳换成双车道沙滩巡防车；战斗公共段是海岸，55% 后分成左补给水道/右敌群水道，海怪越过泡沫线后上岸追玩家。该映射最能保留原玩法而不像普通海岛跑酷。
- 军队主题推荐“东方幻想甲胄·机关军阵”，明确淘汰现代军队和欧洲中世纪主方案；原因是现实国别/枪械风险和西式暗黑同质化。敌方用原创札甲、青铜面甲和机关兵器，不出现真实旗帜、制服或历史阵营。
- 山海经主题推荐“矿彩岩刻国漫”：开局以原创云翎驮兽从背后抓住背包肩带、展开羽鳍翼托降；两股风脉保留左右切换与三组 Buff。战斗洞口在玩家身后，禁止符箓、八卦、神像、古画和文物复刻。
- 六张效果图采用统一高可读赛璐璐基底与一致镜头/HUD，只让水体、甲胄和矿彩材质变化，避免用户同时比较题材和完全不同的渲染质量。

## Source
- Video: `F:\守住桥头6月22号播\6月23日跃动小子15分钟.mp4`
- Workspace: `E:\ydxz`

## Video Metadata
- 分辨率：2160 x 3840，竖屏 9:16。
- 帧率：30fps。
- 总帧数：25706。
- 时长：856.87 秒，约 14 分 17 秒。
- 原始文件约 1.54GB。

## Visual Findings
- 顶部常驻广告/引导文案为“主线升级 -> 副本玩法 -> 守桥”，带强装饰字效。
- 主场景为吊桥/木桥纵向跑道，左右链条和粉紫色背景提供纵深感。
- 玩家单位在屏幕底部，地图向下滚动制造前进感；操作上更像左右拖动躲门/吃门。
- 左侧有一列宝箱/装备阶梯，显示装备图标和巨大数值，用来制造成长压力和奖励感。
- 后期会换到石板路/道士皮肤/符咒道具，说明录播不是单一关卡，包含切段或换皮关。

## Gameplay Findings
- 开局教学给出左右拖动手势，并展示二选一门：“攻击x2”和“攻击+5”。
- 路径上有蓝色正收益门、红色负收益门；观察到“人数+2”“人数-24”“攻击-60”等。
- 过门后有横向半透明结算条，显示即时属性变化，如“攻击+5 / 人数-14”。
- 玩家小队从木桶人逐步升级为持盾兵、长矛兵、红甲/金甲/白甲等，单位数量会快速堆叠。
- 战斗表现为自动投射/近战伤害，敌方僵尸阵列或 Boss 头上浮出大量红色伤害数字。
- 后期数值极度膨胀，攻击、血量、装备门槛进入百万、千万、十亿量级，偏广告爽感而非精确平衡。

## UI / Economy Findings
- 右上角有暂停按钮。
- 右下角有红色圆角返回/重开按钮。
- 顶部广告语遮挡游戏 HUD，像直播录播或投流素材叠层。
- 左侧装备/宝箱阶梯可能对应主线养成收益：武器、防具、手套、法器等图标随数值提升。
- 返回时有“是否确认离开”弹窗，按钮为“取消 / 确认”，底部提示“点击任意位置关闭”。
- 结尾出现玩法入口页：标题“守住桥头”，有章节预览、左右切换、首通奖励、日常奖励、剩余日常奖励次数、倒计时和“挑战”按钮。
- 入口页底部能看到玩法标签：保卫主公、勇士征途、背包英雄、守住桥头、碎块防...；底部主导航包含副本、玩法、试炼、角斗场、联盟。

## Replication Notes
- 第一版复刻应做“原创素材同类玩法”，不要直接复制名称、角色、字体、图标、广告语和具体美术。
- 核心体验重点是：左右拖动、属性门选择、单位堆叠、自动战斗、数值爆炸、Boss 结算。
- 录播更像“副本玩法投流素材 + 实际入口界面”，不是完整展示所有系统。方案需要把广告演出和真实可玩系统分开。

## Corrected Gameplay Reading 2026-07-09
- 用户指出此前理解错误；重新查看 `captures/scene_change_contact_sheet.jpg` 后确认：对局主循环不是“队伍跑桥吃门撞敌人”，而是“下方军团/火力列攻击桥面上方来敌与桥面目标”。
- 开局木桶手势和 `攻击x2 / 攻击+5` 是教程/强化选择，不代表整局都是跑酷门。后续蓝/红门更多像战斗过程中的局部增益/损益节点。
- 玩家核心操作是横向拖动队伍/火力列，使密集小兵流和投射/近战输出覆盖左侧奖励塔、红色敌阵、绿色僵尸阵、桥面 Boss 等目标。
- 视觉结构应改为：竖向木桥主战场、顶部/中上部敌阵和桥面目标、底部玩家军团、黄色高亮输出流、左侧装备/奖励塔、右上暂停和右下返回。
- 下一版需要推翻现有 V1/V2 的“路上遇敌停下战斗”结构，改成守桥/塔防式持续战斗：敌人从桥面上方出现并向下压，玩家拖动底部军团横向瞄准，自动发射或形成军团冲击流。
- 美术复刻口径：不能直接把原游戏画面抠图当成最终资产；应按参考图的构图、比例、色彩、轮廓、层级、特效密度制作原创近似资源，再替换工程资源。

## V3 Implementation Findings 2026-07-09
- 第一版正确玩法落地后，核心战斗应以“火力列是否覆盖目标”为手感中心；强化选项只是开局/中段节点，不能喧宾夺主。
- 自动复盘中合理节奏为约 60-90 秒一局：第一波约 10 秒，中段红伞阵和白兵火柱各停留数秒，Boss 需持续十几秒以上，避免广告爽感变成瞬清。
- 高人数视觉需要宽火柱和密集底部军阵同时出现；单条窄光束会弱于参考图，需要随 `count` 扩宽火柱散布。
- Unity `TextMesh` 对中文字体回退不稳定，强化圆圈这类关键文字更适合直接烘进 PNG sprite。
- 自动化同帧重开时，Unity `Destroy()` 帧末销毁会导致截图残影；回合清场需先隐藏对象再销毁。

## UI / Art Evidence Audit 2026-07-11
- 当前 `ChallengeButton` 自身已绑定 `StartChallenge()`，Canvas 也有 `GraphicRaycaster`，但场景和代码均未创建 `EventSystem` 或输入模块；这是按钮可见但点击无响应的直接原因。
- 该问题已修复：`Initialize()` 在 `CreateUi()` 前调用 `EnsureEventSystem()`；运行时检测为 `count=1; EventSystem:legacy=True:active=True`。
- Unity `ExecuteEvents.pointerClickHandler` 验证通过：挑战后 `entry=False/hud=True`，暂停后 `pausePanel=True`，继续后 `pausePanel=False`，确认后 `entry=True/hud=False`。
- 原片 UI 应拆成五组独立资源：入口页、对局常驻 HUD、教程/强化选择、数值反馈、离开确认弹窗。
- 原片美术应拆成五组独立资源：场景背景、玩家单位、敌人/目标、装备奖励图标、战斗特效。
- 程序化面板与简单 Sprite 无法达到对标画质；正式制作前必须先基于原片截图确定每个 UI 的层级、比例、材质、描边和状态变体。
- 已提取 15 张 UI 对照截图并生成 `captures/reference_ui/reference_ui_contact_sheet.jpg`；完整索引见 `docs/reference_ui_inventory.md`。
- 原录播旧路径目前失效，现有证据来自保留的 24 张总览关键帧和 24 张场景变化关键帧。
- Windows Graphics Capture 在当前机器返回 `SetIsBorderRequired failed (0x80004002)`，因此没有使用失效截图坐标盲点；物理鼠标点击留给用户最终复验。

## 守桥大战正式玩法口径 2026-07-11

### 阶段一：双绳滑行
- 开局角色沿绳索向下滑向桥面，两条绳索并行。
- 玩家点击左右侧屏幕切换角色所在绳索，不做自由拖动。
- 两条绳索都会布置 Buff；角色穿过所在绳索的 Buff 即时获取。
- 抵达桥面后无缝切换到桥面战斗阶段，滑行阶段结果成为本局初始攻击、射速、弹道或其他属性。

### 阶段二：桥面双通道战斗
- 桥面逻辑分为左、右两条功能通道，角色点击左右半屏切换位置并持续自动攻击。
- 子弹从角色当前坐标沿桥面向前飞行；角色切道只改变后续子弹起点与目标通道。
- 左通道是静态障碍/奖励队列：障碍不主动移动、有独立 HP；最前障碍被破坏后，后续队列向前补位；每个障碍绑定一个道具，破坏后道具从障碍位置飞向角色并生效。
- 右通道是怪物压力线：怪物从远端持续前进，走完桥面通道后转向角色；任意怪物碰到角色立即失败；怪物有独立 HP，可被自动射击消灭。
- 右通道还会出现 Buff 门；子弹命中会累积或增强门的最终效果，角色通过/门到达结算线后获得强化。

### 工程审计初见
- 当前全部运行时玩法、UI、资源加载、对象生成、输入、战斗、数值和结算集中在 `Assets/Scripts/BridgeDefenseGame.cs`，共 1216 行，不适合作为微信/抖音小游戏正式架构继续扩写。
- 当前工程只有一个正式脚本与一个 `SampleScene`，Build Settings 也只有该场景；尚无玩法模块、配置数据层、对象池、平台适配层或自动化测试分层。
- `ProjectSettings.asset` 已包含 `WeixinMiniGame` 平台字段，但 `Packages/manifest.json` 未发现微信或抖音小游戏 SDK/转换插件；目前只是编辑器具备平台字段，不等于已经具备可发布链路。
- 项目名称仍为 `engine`、公司名仍为 `DefaultCompany`，默认分辨率仍是 1920×1080 横屏；这些均与 1080×1920 竖屏小游戏目标不一致。
- 旧输入系统 `activeInputHandler: 0` 与现有 uGUI/鼠标触控逻辑兼容，但正式方案应抽象为点击左右半屏的输入意图，不让玩法层直接依赖 `Input` API。

### 美术并行产出
- 子 Agent 已完成 Batch A UI 总览 V1：`art_review/ui_batch_a/ui_batch_a_overview_v1.png`，1536×1024，未导入 Unity。

## 外部资料核验 2026-07-11

### 微信/抖音发布链路（官方资料）
- 团结引擎的微信小游戏目标并不是“勾选平台即可发布”：官方文档要求微信小游戏转换 SDK，并提示部分版本还需同时安装 WebGL 平台。来源：https://docs.unity.cn/cn/tuanjiemanual/Manual/WechatSDK.html
- 团结引擎针对微信小游戏提供 wasm/IL2CPP 裁剪和运行内存优化能力；这意味着正式架构应避免反射依赖、无控制的 Resources 常驻以及高频实例化。来源：https://docs.unity.cn/cn/tuanjiemanual/1.1/Manual/intro.html
- 抖音官方 Unity 方案采用 Unity WebGL 构建产物，再由 StarkSDK Unity Tool 转换和接入 C# 平台 SDK；核心玩法无需重写，但必须建立独立的平台适配层。来源：https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/game-engine/rd-to-SCgame/open-capacity/sc_webgl_overall
- 抖音 Unity WebGL 官方限制包括不支持 `System.Threading`，并通过 IL2CPP/Emscripten 生成 wasm；因此核心玩法应保持单线程、确定性 Update/FixedUpdate，不引入线程任务。来源：https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/game-engine/rd-to-SCgame/open-capacity/overview-and-compatibility/sc_webgl_overview
- 抖音 IDE 支持导入 Unity WebGL zip 产物并模拟不同设备、竖屏和分屏直播场景；项目需要把安全区、不同屏高和竖屏适配作为第一等约束。来源：https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/dev-tools/development-assistance/unity-webgl-simulator
- 抖音小游戏 `game.json` 的 `deviceOrientation` 默认是 `landscape`，正式包必须明确设为 `portrait`；普通代码包上限公开为 20MB，超出应规划分包/远端资源。来源：https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/framework/mini-game-configuration 与 https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/dev-guide/bytedance-mini-game

### 《向僵尸开炮》可验证数值结构
- 公开攻略给出的初始枪械伤害模型以攻击力为基础，并使用 `0.24` 枪械基础伤害系数，再乘皮肤/研发与增伤乘区；该数值来自社区拆解，适合借鉴“基础值 × 多乘区”的结构，不应视为官方配置。来源：https://www.xinhuaedu.cn/gl/2583oeay.html
- TapTap 长篇实测资料给出局内“子弹伤害 +60%”最多可选 3 次、穿透 `+1` 与伤害惩罚/补偿、齐射 `+1` 与伤害惩罚/补偿等机制。其价值在于说明 Buff 不应只有线性加攻，还应包含弹道数、穿透和射速等改变打法的维度。来源：https://www.taptap.cn/moment/526722767991603950
- App Store 版本更新说明可见大量技能按攻击力百分比结算，例如 `300%–500%` 调整到 `1200%–2000%`，以及每秒按最大生命百分比造成伤害；这是发行方公开更新文本，可证明其正式数值以“攻击力百分比/最大生命百分比”为主要表达，而不是固定伤害。来源：https://apps.apple.com/cn/app/id6474293468
- 未找到公开、可靠且可复核的《向僵尸开炮》普通怪逐关 HP、移动速度和出生间隔完整表；这些不得假装成“抄到的原值”，《守桥大战》需要自己建立可回放的压力预算模型。

### 原录播直接可见值
- 强化选项：`攻击 x2`、`攻击 +5`。
- 路径节点：`人数 +2`、`人数 -24`、`攻击 -60`。
- 结算横幅：`攻击 +5 / 人数 -14`。
- 后期装备/目标门槛进入十万、百万、千万、亿级，属于广告式指数膨胀；正式首版不应直接照搬到核心计算层，可在显示层使用缩写与阶段倍率营造爽感。

### 当前单体脚本可复用与必须替换的边界
- `BridgeDefenseGame.HandleInput()` 目前把鼠标/触摸世界坐标直接映射为连续 `laneX`，属于自由拖动；《守桥大战》正式输入必须改为离散的左/右半屏意图，并由阶段控制器决定绳索换位或桥面换道。
- `UpdateWaveSpawner()` 将波次、目标血量与奖励全部硬编码在脚本中，数值从数千一路跳到十亿；正式版本必须迁移到 `StageConfig`、`EnemyConfig`、`ObstacleConfig`、`BuffConfig` 等数据配置，显示层再单独负责大数缩写。
- `UpdateCombat()` 当前每 `0.065s` 直接对目标扣除 `attack × count × 0.42 × laneFactor`，屏幕上的火力只是装饰粒子，并不存在可命中 Buff 门、障碍物和怪物的真实子弹；正式玩法需要对象池化的 `Projectile`、命中判定和分通道目标筛选。
- `UpdateTargets()` 当前让所有目标主动向下移动，奖励塔也会移动，目标到底后只扣人数；这与“左侧静态障碍队列、右侧怪物接触即失败”相冲突，必须拆成互不混用的两套控制器。
- `KillTarget()` 当前奖励即时到账，红色平台直接翻倍攻击；正式版本需要 `RewardPickup` 从障碍物飞向角色，抵达后才应用道具，并提供可验证的掉落/入账事件。
- 可保留的部分仅限无业务耦合的显示辅助：数字缩写、部分 Sprite 加载兼容逻辑、已有 UI 材质/版式参考和原型资源；旧波次、旧目标、旧伤害与旧自由拖动逻辑不应继续扩写。

### Unity 工程只读审计补充
- 当前编辑器实际构建目标仍是 `StandaloneWindows64`；工程为团结引擎 `2022.3.62t6 / Tuanjie 1.8.4`，Build Settings 只有 `SampleScene`，场景只有 Main Camera、Global Light 2D、BridgeDefenseRoot。
- 工程没有 prefab、asmdef、自定义测试或发布构建脚本；启动方式依赖 `RuntimeInitializeOnLoadMethod + DontDestroyOnLoad` 后运行时动态创建全部世界/UI，导致场景依赖不可见且难以做 PlayMode 隔离测试。
- 当前热路径存在三类小游戏风险：Army/AttackStream/Enemy 频繁销毁重建、每个 SpriteRenderer 单独 `new Material(shader)`、同步 `Resources.Load + Sprite.Create`。正式版本必须共享材质、使用 SpriteAtlas/序列化引用并对 Projectile、Enemy、Impact、RewardPickup 做预热对象池。
- `Assets/Resources` 同时保留 V2/V3/V4 共 47 张 PNG，源文件约 0.95 MiB，但 RGBA32 理论展开约 20.2 MiB；旧版资源继续放在 Resources 会全部进入包，应迁出 Legacy，并只把验收通过的版本纳入正式图集。
- 当前中文字体依赖 Windows 的 Microsoft YaHei/SimHei，小游戏端不可依赖系统字库；正式 UI 使用随包 TMP 中文子集字体。
- 推荐核心不是 Rigidbody2D 或 ECS，而是“双通道一维逻辑模拟”：实体只持有 `LaneId + distance/progress`，Projectile 按距离前进并在同通道排序目标中做区间命中；MonoBehaviour 仅同步表现。这更易做帧率无关、回放和 WebAssembly 数值测试。
- 推荐四个主程序集边界：Core、UnityRuntime、Platform.Abstractions、平台 SDK adapters，再加 Tests；避免把每个小目录拆成一个程序集。
- 发布前阻塞项：正式产品/组织/AppID 配置、竖屏与 SafeArea、TMP 字体、低成本 URP Quality、微信转换 SDK、抖音 StarkSDK、平台生命周期/存储/广告/分享适配，以及微信/抖音模拟器与真机 smoke。

### 《守桥大战》首关数值推演 v0.1（已被 2026-07-11 新口径取代）
- 以下固定首关、固定 8 小波与“子弹穿过强化门”的方案已经失效，仅保留为历史推演证据；正式设计改为单一玩法、随机内容池、按挑战/通关记录动态调难，以及阻挡型 Buff 门。
- 公开资料只能验证《向僵尸开炮》的部分百分比系数和成长结构，无法验证其初始子弹面板、真实射击间隔、逐关怪物 HP/速度/刷新表，也没有“射击强化门”的公开阈值；以下均为《守桥大战》内部推演，不冒充原作配置。
- 首关目标总时长 `76~80s`：双绳 `11s`，桥面 8 个小波共 `56s`，清场最多 `4s`，Boss 约 `5~9s`。
- 基础战斗：伤害 `10`、射速 `4发/s`、DPS `40`、子弹速度 `20单位/s`、寿命 `1.2s`、换道 `0.18s`。同类型百分比先加法，伤害/射速/弹道数再互乘。
- 绳索在 `2.5/5.5/8.5s` 布置三排选择：伤害 `+20%`、射速 `+20%`、穿透 `+1`（第二目标 60%）或减速 20%/1.2s；典型入桥 DPS 为 `56~57.6`。
- 左侧 6 个障碍 HP 为 `70/95/135/185/255/350`，依次掉射速+15%、伤害+15%、穿透、减速、额外40%子弹、40%溅射；道具飞行 `0.45s` 后才生效，下一障碍在 `0.20s` 后用 `0.55s` 补位且补位时不可受击。
- 右侧共 8 个 7 秒小波：普通怪 HP `25/28/31/35/39/44/49/55`，刷新间隔由 `1.35s` 压至 `0.72s`，移速由 `1.55` 升至 `2.11`；第 3/6/8 波末尾以 `3.2×HP、0.85×速度` 精英替换普通怪。
- 右侧强化门在桥面 `10/28/46s` 出现、可攻击 `4s`；推荐子弹穿门不销毁，门累计非暴击名义伤害并分 0~5 级。三门分别为伤害、射速、伤害，基础 `+10%`，典型上限 `+35%/+30%/+35%`，阈值逐门升高避免正反馈失控。
- Boss HP `660`、移速 `1.15`，预期最终 DPS `100~125`、TTK `5.3~6.6s`；9 秒未击杀转为 `4.0` 速度冲锋，仍以接触角色作为唯一失败结算。
- 首轮数据验收：平均破坏 3~4 个障碍，三门平均等级 4/3/2~3，普通怪 TTK 0.35~0.8s，精英 1.3~2.3s，新玩家首局胜率 55%~65%，熟悉后 75%~85%。

## 用户规则修正 2026-07-11

### 单一玩法与随机池
- 不设计关卡、章节或固定第几关的概念；游戏只有一个“挑战”入口和同一条核心流程。
- 每次挑战的双绳 Buff、左路障碍/道具、右路怪物、Buff 门及终局目标均从受约束随机池抽取，不能继续按固定 8 波表硬编码。
- 持久化显示 `challengeCount` 与 `clearCount`；失败次数可由 `challengeCount - clearCount` 推导。动态难度必须避免“失败越多反而越难”的负反馈。
- 后续需要在三类方案中选择：纯累计次数公式、累计次数加最近结果的混合适配、或局内实时 Director；初步推荐混合适配，因为既保留长期成长又能在连续失败时及时保护玩家。
- 用户已选择混合适配：`challengeCount`、`clearCount` 持久化并可展示，另保存最近 5 局胜负作为隐藏参数。`clearCount` 控制长期基础难度，`challengeCount` 主要控制内容池解锁与历史通关率，最近结果仅对下一局预算做有限修正；禁止局内实时偷改 HP/速度。
- 连续失败后的保护通过降低下一局威胁预算、提高正向 Buff/低威胁组合权重实现；连续通关后的加压也只在下一次生成配方时发生。
- 用户确认每局采用 `70~90s 随机事件配方 → 终局 Boss` 的结束方式；Boss 是本局的终局事件而不是关卡编号。击杀 Boss 后 `clearCount +1`，进入绳索阶段时 `challengeCount +1`，怪物接触角色仍立即失败。

### 阻挡型 Buff 门
- Buff 门是右通道上的实体阻挡目标，子弹命中门即终止，不能穿门继续命中后方怪物。
- 每发子弹按门的计数规则提升门上显示值；门需要明确最大值、最小值和每发/每伤害的增长方式。
- 角色移动到并经过门时才结算 Buff；只攻击门但未经过，不应提前获得属性。
- 门存在期间后方怪物需要采用排队、暂停出生或被门物理阻挡的规则，防止视觉上穿门；该行为需随最终随机事件模型一起确认。
- 用户确认门值按有效弹丸命中次数增长：每发子弹固定 `+1`，命中后子弹终止并回收，不按伤害换算。这会让射速/多弹道在门事件中具有独立价值；门配置必须有初值和硬上限，避免弹道构筑无限放大。
- 用户否决“门出现时直接清空怪物”。正确状态机是：随机配方进入 `GatePending` → 怪物生成器暂停 → 场上现存怪物继续正常移动/受击 → `AliveEnemyCount == 0` 后才生成 Buff 门 → 门阻挡子弹并计数 → 玩家经过后结算 → 门离场 → 恢复生成器。门事件因此不再按绝对秒数强行出现，而是一个依赖自然清场的事件节点。

### 美术生产顺序修正
- 旧的 `ui_batch_a_overview_v1.png` 降级为材质/组件参考，不作为正式拆件母版。
- 第一阶段先产出每个完整场景的 9:16 效果图，用于确定构图、镜头、角色比例、桥面纵深、UI 安全区、材质和特效密度。
- 建议首批场景候选：入口/挑战页、双绳滑行、桥面左路障碍、桥面右路怪物、Buff 门阻挡与增长、胜利结算、失败结算。
- 只有场景图经用户确认后，才按画面逐件生成背景、桥体、绳索、角色、怪物、障碍、道具、Buff 门、HUD、按钮和特效，并建立场景图到资源文件的一一映射。

### 桥面几何与攻击方向修正
- 用户在 `codex-clipboard-7a0959b1-9d25-4f88-aa43-ff85090d0892.png` 中用红框标明：角色到画面中段分流线之间是一条完整宽路，不能从玩家脚下开始铺设中央隔断。
- 只有红框上沿之后的远景桥面才分成两条功能支路：左支路布置障碍/奖励队列，右支路布置怪物与 Buff 门。
- 玩家仍可左右横向移动，但角色、枪口与攻击方向固定朝屏幕正上方；所有子弹从当前横坐标沿固定纵向直线飞行，不能自动朝怪物倾斜、追踪或改变方向。
- 该规则要求逻辑模型从“全程双 Lane”修正为“SharedApproach → SplitLine → LeftBranch/RightBranch”；怪物越过右支路末端进入 SharedApproach 后才追踪玩家横坐标。
- 对照用户标注图与干净源图确认：红框上沿约在画面高度 55% 处，对应 1080×1920 评审图约 `y=1050`、941×1672 源图约 `y=915`。新母版应在此位置形成清楚的中央隔断起点/合流节点，隔断不得继续向下延伸到角色。
- 图像编辑目标使用无文字、无红框的 `02_bridge_combat_source_v1.png`；用户标注图只作为区域说明，不能把红框烘进新图。HUD 中文继续由本地合成器从干净源图后加。
- V3 编辑结果经主 Agent 原尺寸复核：近景为连续宽桥，上方才出现 Y 型分流；三列弹道保持恒定 x 并垂直向上，角色朝向未改变，用户红框未进入成图。V3 可以作为新一轮用户审批候选，V2 仅保留审计。
- 用户继续修正 V3：当前左侧大障碍向下伸入了公共近景路段，正式画面必须把所有左侧障碍、道具、血条与碎片完整上移到分岔后的左支路。
- 桥面整体需要明显加宽，视觉规范由约 68% 画布宽度提高到约 84%，以保证两侧玩法和右侧横向编队可读。
- 右侧普通怪不再按纵向单只排列，必须每排显示 4 只小怪；普通战斗母版移除大型单只怪。Boss 仅在终局效果图中出现，并且每排只显示 1 只。
- V4 本地复核通过：桥体在分岔/编队区域约占画布 84%；左侧 4 个障碍及 4 条血条均完整位于分岔尖端以上；右侧严格为两排、每排 4 只小怪，总数 8，且无大型怪/Boss；三列弹道保持垂直平行。
- V4 源图为 941×1672 RGB，SHA256 `55D3D234DADF6404FCDDE93A334645387ACE2BC9596E303FE65D7800DF897073`；评审图为 1080×1920 RGB，SHA256 `5113D3DCDE0F032D3E90CED7EBB875ADAB02522BE6595F73EC58AD3A9E6FC938`。

### 正式运行时新增结论
- 左路奖励必须拆成“障碍破坏时生成”和“飞到玩家后应用”两个事件；奖励飞行期间下一障碍可以继续战斗。
- 普通怪生成 API 以 4 只为原子行，Boss API 只允许场上无存活敌人时生成 1 只，避免表现层再造非法编队。
- 自动开火只在生成瞬间读取玩家 x；子弹生成后固定 x。命中分流只在越过 `BridgePath.SplitProgress` 后发生，并优先选择同一直线最近阻挡目标。
- 开局玩法抽象为主题无关 `OpeningApproachController`；海岸驾车、军阵滑索、山海经坠落仅是表现层差异，挑战计数和三组 Buff 继承不重复实现。
- 三套战斗图首轮均保留为审计草案：海岸和山海经未通过敌人数硬计数，军阵弹道仍偏连续光束；额度恢复前不得导入 Unity。
- 桥面左右输入应映射为平滑横移目标而非瞬移或瞄准方向；移动控制器只输出当前 x，固定前向由数据层常量保证。

### 2026-07-11 山海经正式主线标注审计
- 开局标注要求角色背对玩家朝下方山谷飞行；不能再用角色正面迎向镜头的构图。动态纵深必须同时作用于角色、Buff 宝石、漂移云层和目的地，而不是只缩放道具。
- Buff/角色采用透视尺度曲线：远端小、靠近大；目的地山谷初始被前景云雾遮挡，随接近逐步降低云雾不透明度并露出完整山谷。
- 用户参考图明确要求暂时沿用《悦动小子》的可见数值：开局球示例包含 `攻击x2`、`攻击+2`；奖励梯可见值包含 `300000`、`165000`、`150000`、`98892`。只复用数值规则和文字，不复制原游戏位图、角色或 UI 素材。
- 战斗公共区域宽度应等于左右分岔合计宽度，避免 Y 形分岔后画面突然变宽；左右外侧为山壁/山坡，公共区可读边界保持稳定。
- 左侧分岔入口先放 2 个滚落宝石，之后为山坡，再向后放 3 颗可破坏石头；每颗石头同时显示奖励图标、当前/最大血量或明确数值血条。
- 右侧普通怪每排从 4 只改为 8 只，单排混合 3～4 种原创山海异兽；按波次刷新，并与滚落 Buff 宝石事件在同一随机事件池中交替出现。Boss 为单体并显示数值血量。
- 当前 `SampleScene` 编辑态只有 `Main Camera`、`Global Light 2D`、`BridgeDefenseRoot` 三个根对象；`BridgeDefenseRoot` 仍只挂载旧 `BridgeDefenseGame`。正式的 `GuardBridge.Core` 控制器没有任何 MonoBehaviour 表现层消费者，因此用户在 Unity Play 中看不到此前 40 个测试模块的变化。
- 旧 `BridgeDefenseGame` 在运行时动态创建 `BridgeDefenseWorldV3`、Canvas、EventSystem、军团与旧波次，且 `StartChallenge()` 仍初始化 `count=24`、`attack=5` 并调用 `BuildArmy/BuildAttackStream`；必须用新的正式 Presenter 接管，而不是继续把山海经逻辑塞进该 1216 行脚本。
# 2026-07-13 Task 8 implementation findings
- Task 8 approved runtime recipe for a fresh isolated Presenter repository is deterministic at Application.version 1.0: first 4x8 enemy batch at scheduled 10s, first typed left obstacle at 18s, second enemy batch at 25s, first gate at 33s, finale at 70s, predicted duration 79s.
- Legacy deletion gate is closed: approved runtime still references CombatHitResolver from LaneAttackSystem, ProjectileState from BuffGateController, and ProjectilePool from approved EditMode tests. These files must remain.
- Task 8 will avoid ShanhaijingGamePresenter.cs and BridgeCombatPresenter.cs while Task 7 Important-finding remediation is concurrent; isolated persistence can be proven by cleaning and reloading the existing guardbridge.runtime.progress PlayerPrefs prefix.
- The real-button RED was caused by two live UI trees sharing `ChallengeButton`/`PauseButton` names. Global name lookup could click the old prototype. Scoping pointer dispatch to the actual active Button under `ShanhaijingCanvas` proves the production EventSystem path without changing serialized UI or Presenter code.
- A fresh Presenter run at maximum two-person fire rate naturally clears 4x8 rows, applies the first gate, kills the Boss, and keeps all six Presentation pool created-counts stable after warm-up. Repository backup/restore isolates tests without erasing pre-existing Editor progress.
- Final enemy death plus deterministic event equivalence is not by itself proof that no logical request was dropped: later volleys can compensate deterministically. The stronger test oracle retains each VolleyIntent and asks the same LaneAttackSystem to resolve it again; only `AlreadyResolved=true` for every unique request proves RunSession entered the resolver for all requests.
- Independent review round 2 accepted the requested-intent/AlreadyResolved oracle and closed Task 8 at C0/I0/M0. New concept art must use the verified runtime geometry and state evidence rather than the superseded v2 effect-image geometry.
# 2026-07-14 Team delivery audit
- Unity collaboration should use single-writer ownership for hot scene/prefab files; multi-scene/prefab boundaries reduce conflicts, and UnityYAMLMerge is a fallback rather than a substitute for ownership.
- Separate EditMode rule tests from PlayMode runtime smoke tests; only a natural Game View run proves the playable loop.
- Current project is not a Git repository, so concurrent writers cannot safely branch or roll back. Establishing a local baseline is required before parallel code changes.
- Current critical gameplay mismatch: production projectiles still select only one branch, while the approved rule says every attack covers both split branches. Existing tests encode the wrong branch-isolated behavior.
- Freeze art, platform SDK, numerical reverse-engineering, refactors, and minor cleanup until a greybox playable checkpoint exists.
