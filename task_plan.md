# 守桥大战项目计划

## Goal
在 `H:\ydxz\engine` Unity 工程中完成原创竖屏小游戏《守桥大战》，目标平台为微信小游戏与抖音小游戏；当前先完成正式玩法、数值和工程架构设计，再进入模块化重构。

## Phases

| Phase | Status | Notes |
| --- | --- | --- |
| 1. 建立工作记录 | complete | 已创建计划、发现、进度文件 |
| 2. 视频基础信息 | complete | 已获取时长、分辨率、帧率、总帧数 |
| 3. 关键帧抽样 | complete | 已抽取总览帧和场景变化帧 |
| 4. 玩法与界面拆解 | complete | 已记录核心循环、战斗/移动/成长/UI/商业化线索 |
| 5. 复刻方案 | complete | 已给出 MVP、技术路线、资源清单、开发阶段和风险 |
| 6. V1 规格与计划 | complete | 已写入设计文档和实施计划 |
| 7. Unity 实现 | complete | 已创建程序化原创美术、入口页、竖屏桥面、拖动队伍、数值门、敌阵、Boss、结算 |
| 8. Unity 验证 | complete | Unity Console 0 错误；已截图验证入口/玩法/结算；直接模拟完整链路通过 |
| 9. V2 对局美术资源返工 | complete | 已生成并接入工程内原创资源包，优化桥面、单位、敌人、Boss、门、特效和 HUD |
| 10. 正确玩法重构与参考美术复刻 | complete | 已改为下方军团拖动瞄准、持续攻击桥面来敌；生成 V3 原创近似参考美术资源；最终版完整局约 79 秒并已截图复盘 |
| 11. V4 正式版美术制作 | pending | 用户暂停继续制作，先按原片重新审计 UI 与美术资源 |
| 12. 原片 UI/美术证据审计 | complete | 已列出资源清单，提取 15 张 UI 对照图并生成总览接触表 |
| 13. 挑战按钮点击修复 | complete | 运行时补齐唯一 EventSystem 与 StandaloneInputModule；四条指针点击链路通过，Console 0 错误 |
| 14. 《守桥大战》玩法与跨平台架构重定 | complete | 用户已书面确认单一玩法、动态随机池、阻挡型 Buff 门、终局 Boss 与美术审批流程 |
| 15. 8 张完整场景效果图 | superseded | V4 仅保留为已核准几何/编队参考；用户否决当前美术风格，停止按 V4 风格延展其余 7 张 |
| 16. 美术风格探索与交叉评审 | complete | 已完成六方向联网调研、4 套候选、两轮针对性出图和三方交叉评审；四套可供选风格，未导入 Unity |
| 17. 正式玩法模块化底座 | complete | 已建立独立纯 C# 程序集；进度、难度、受约束随机配方和 SharedApproach→双支路路径共 14 个 EditMode 测试通过，Console 0 错误 |
| 18. 三套世界观玩法映射讨论 | complete | 三份主题简报与合并规格已完成；用户确认军队采用东方幻想甲胄·机关军阵 |
| 19. 三套开局/战斗效果图 | complete | 历史三主题草案已归档；山海经正式主线另完成四画风共 8 张，不导入 Unity |
| 20. 真实子弹与 Buff 门核心 | complete | 已实现纯 C# 子弹池、固定前向推进和完整门状态机；全套 22 个 EditMode 测试通过，Console 0 错误/警告 |
| 21. 左路障碍队列与右路敌群推进核心 | complete | 已实现队首受击、奖励飞行到账、四怪成排、分岔后追击和接触失败；29/29 EditMode 通过 |
| 22. 自动开火与命中分流核心 | complete | 已串联玩家当前位置开火、固定直弹道、最近阻挡目标、左障碍/右敌人/Buff门命中；34/34 EditMode 通过 |
| 23. 双通道开局与 Buff 继承核心 | complete | 已实现主题无关的双通道切换、3组二选一、挑战计数和落地转桥面；37/37 EditMode 通过 |
| 24. 桥面左右移动核心 | complete | 已实现点击选边、平滑横移、边界限制与固定朝前；40/40 EditMode 通过 |
| 25. 山海经正式主线与 Unity 表现层接入 | in_progress | 规格已书面确认；9 任务实施计划已完成并自检，等待选择 Subagent-Driven 或 Inline Execution 后开始代码与 8 图并行生产 |
| 26. 可玩闭环抢救与功能真实性修复 | complete | Presenter 已接入真实子弹/命中、左障碍队列、开局与战斗 Buff、4排×8怪批次；场景脚本 GUID 修正；EditMode 54/54、PlayMode 6/6 |

| 27. 飞行/步行、人数 Buff 与全宽攻击 | superseded | 飞行/步行与人数 Buff 保留；“17 列从公共区开始铺满全屏”被用户否决，攻击覆盖应按原始守桥玩法的分岔区域重新定义 |
| 28. 原始守桥玩法取证与完整功能重构 | complete | Tasks 1-8 全部完成并独立复审通过；最终 EditMode 114/114、PlayMode 26/26、Console 0，复审 C0/I0/M0。功能基线完成，美术效果图阶段已解锁；微信/抖音 SDK 适配保留为后续专项 |
| 29. 山海经运行时对齐效果图 V3 | paused | 用户验收发现正式子弹与奖励球闭环仍不成立；现有 8 图保留但暂停继续评审/拆件/导入 |
| 30. 独立子弹与奖励球正式闭环 | in_progress | 已完成现状审计与原片抽帧复核；按真实碰撞伤害、同排 8 怪同步承伤、开局/战斗球一次性拾取、Buff 后真实弹幕变化实施 |

## Decisions
- 2026-07-11 用户授权在后台美术风格探索期间继续功能修改；主线可开始正式玩法模块化重构，但未获批准的美术草案不得导入 Unity。
- 复刻目标默认理解为“做一个玩法和体验相似、素材原创的同类小游戏”，避免直接复制受版权保护的素材与商标。
- 2026-07-09 用户确认开始第一版，要求美术参考悦动小子原版观感产出。
- 第一版采用程序化原创 2D 美术，参考录播的整体气质，不复用原素材。
- V1 已接入 `Assets/Scenes/SampleScene.scene` 的 `BridgeDefenseRoot`，核心逻辑在 `Assets/Scripts/BridgeDefenseGame.cs`。
- 2026-07-09 用户要求 V2 先做工程内原创美术资源包；若验收后仍不合格，再继续 AI 位图精修方案。
- 2026-07-09 用户指出玩法理解错误：正确玩法是下方队伍攻击桥面来的敌人与目标，不是队伍跑桥吃门撞敌人。
- 参考美术可按构图、比例、色彩、轮廓和表现密度原创复刻，但不能直接抠取原游戏受保护素材作为最终工程资源。
- V3 最终版采用 `BridgeDefenseV3` 资源包和重写后的 `BridgeDefenseGame`：底部军团横向瞄准、黄色火柱攻击、奖励塔/僵尸阵/红伞阵/Boss 波次、强化二选一、完整结算。
- V4 正式版美术按 A 方案执行：手工程序化正式资源为主，保持玩法/数值不变，资源新建到 `BridgeDefenseV4`，便于和 V3 对比/回退。
- 2026-07-11 用户要求暂停继续产出 UI/美术，先完整列出原片资源并提供对照截图，等待用户指定下一步。
- 挑战按钮无响应已诊断为缺少 Unity `EventSystem/InputModule`；本轮只记录，不改代码。
- 2026-07-11 用户批准 A 方案后已实施：`BridgeDefenseGame` 初始化时确保唯一的 `EventSystem + StandaloneInputModule`，挑战/暂停/继续/确认返回均通过事件链验证。
- 2026-07-11 用户正式命名项目为《守桥大战》，目标为微信/抖音小游戏；现有 V1-V4 仅作为原型和资源参考，后续玩法以“绳索滑行阶段→桥面双通道阶段”为准。
- 2026-07-11 用户取消关卡与固定波次概念：游戏只有一个玩法入口，每次挑战从随机池生成内容；持久化挑战次数和通关次数，并据此动态调整后续挑战的难度与内容池。
- Buff 门修正为阻挡型实体：子弹命中门后被门吸收并增加门上数值，不能穿门继续攻击；角色最终经过门时才应用该数值。
- 美术流程改为“每个对应场景的竖屏整体效果图 → 用户选定/修改 → 按选定画面拆分单个 UI、角色、场景和特效资源 → 再导入 Unity”，停止先做孤立 UI 板的顺序。
- 动态难度采用方案 A（上一轮讨论中的推荐混合方案）：除公开的挑战次数、通关次数外，隐藏保存最近 5 局结果；最近结果只修正下一局随机预算，不在局内实时改数值。
- 单局胜利条件采用终局 Boss：每次挑战先由随机池生成约 70~90 秒的对局配方，预算消耗完成后生成终局 Boss；击杀 Boss 才计一次通关，任意怪物接触角色立即失败。
- Buff 门采用命中计数：每发有效子弹命中后被门阻挡并回收，门上最终 Buff 数值固定 `+1`，不按子弹伤害换算；初值、增量和上限由门配置控制。
- Buff 门事件采用自然清场门槛：事件开始后先暂停新增怪物，不强制清除现存怪物；仅当右路存活怪物全部被玩家正常击杀时才生成门，角色经过门并完成结算后恢复刷怪。
- 8 张场景效果图形式采用完整游戏截图：场景、美术角色、特效、HUD 和 UI 构图同时呈现；中文文字后期准确叠加，批准效果图后才拆单件。
- 桥面空间修正：玩家所在近景为一条公共宽路，到画面中段后才分为左障碍支路和右怪物支路；玩家横向移动但始终朝正前方，子弹永远垂直向前且不追踪、不斜射。
- 桥面编队修正：桥体加宽到约占画布 84%；左侧全部障碍/道具只出现在分岔后的左支路；右侧普通小怪固定每排 4 只，终局 Boss 固定每排 1 只。
- V4 桥面图从“待延展风格母版”降级为“几何与编队基准图”：保留公共宽路、Y 型分岔、左侧资源区、右侧 4×2 小怪编队和垂直弹道，不继承其画风。
- 风格探索必须先给完整 9:16 场景，不提前拆资源；候选方向按小屏可读性、UI 一致性、资源拆分/量产成本、小游戏性能与包体、原创差异化和风险统一评分。
- 2026-07-11 用户提出三套新世界观候选：海岸守卫（双绳改为驾车抵达海岸，海洋动物经水道上岸）、军队守桥（保留双绳与桥面，敌人改为军队）、山海经守石洞（跳崖后由神话动物从背后抓住下降，落地守洞）。每套先讨论玩法映射，再生成开局与战斗效果图。
- 2026-07-11 用户确认三套世界观规格，并确认军队主题采用“东方幻想甲胄·机关军阵”；六张效果图在后台生成，主线同时继续功能实现。
- 2026-07-11 用户最终选择山海经为正式背景主线；开局改为角色背对镜头飞向下方山谷，云雾先遮挡目的地、靠近后消散，角色、Buff 宝石、云层和山谷统一具有由远到近由小到大的纵深感。
- 山海经战斗空间改为公共区域总宽与两条分岔道合计宽度一致；左侧为山坡奖励线（分岔处 2 个滚落宝石、后方山坡 3 颗石头及奖励/血量数值），右侧为每排 8 只、3～4 种异兽混编的波次线；怪物波次与滚落 Buff 宝石事件随机刷新，Boss 显示数值血量。

## Errors Encountered
| Error | Attempt | Resolution |
| --- | --- | --- |
| PATH 中没有 `ffmpeg/ffprobe` | 用 ffprobe 读取视频元信息 | 改用 Python/OpenCV 读取元信息和抽帧 |
| 按秒随机 seek 做场景变化检测过慢 | OpenCV 逐秒 `CAP_PROP_POS_MSEC` 定位 | 停止慢任务，改用顺序解码/间隔采样 |
| MCP Play 自然时间未稳定 tick | 加速跑等待 10 秒后 `elapsed` 仍为 0 | 改用直接逻辑模拟验证完整链路；用户在 Unity Game View 正常 Play 可操作 |
| 原录播旧路径失效 | 访问 `F:\守住桥头6月22号播\6月23日跃动小子15分钟.mp4` | 改用已保留的 48 张全分辨率关键帧完成本轮证据审计；逐帧补齐需重新定位原视频 |
| 第一次生成 UI 总览图失败 | PowerShell `New-Object Bitmap(...)` 参数解析为数组 | 改用 `[System.Drawing.Bitmap]::new()` 后成功生成接触表 |
| `git diff --stat` 无法执行 | 工作区根目录不是 Git 仓库 | 仅记录现状；本轮是只读设计讨论，不以 Git diff 判断改动 |
| 首次续派美术子 Agent 参数错误 | `followup_task` 不支持 `fork_turns` 字段 | 移除该字段后按既有 Agent 上下文重新派发 |
| 首次同步桥面分流规则的组合补丁未匹配 | 美术计划中的共享提示词已采用不同原句，导致整包校验失败 | 改为先定位准确行，再按文件拆分小补丁；失败补丁未写入任何文件 |
| V3 manifest 状态补丁未匹配 | 子 Agent 写入的 V3 行使用了不同 prompt-version/备注文本 | 先读取实际 manifest 行，再只替换 QA 状态与备注；失败补丁未写入 |
| V4 收尾时子 Agent 响应流断开 | 图片、合成图和 manifest 已在断线前写入，但最终回传失败 | 主 Agent 本地复算尺寸/SHA256并核对 manifest；产物完整，无需重生成 |
| 新测试首次执行显示 0 tests | 外部文件修改后 `refresh_unity(scope=scripts)` 未触发完整 AssetDatabase 导入，测试程序集 DLL 尚未进入 `Library/ScriptAssemblies` | 改用 `refresh_unity(mode=force, scope=all, compile=request)`；发现 5 个测试后继续，最终 13/13 通过 |
| 三套战斗效果图修正版无法启动 | 三个美术 Agent 均返回 imagegen 使用额度已用尽，提示 22:17 后重试 | 首轮 6 图与接触表全部归档；逐项记录计数失败点，不导入 Unity，额度恢复后只重出战斗图 |
| 根目录 `progress.md` 顶部追加失败 | 历史文件首行编码与补丁上下文不一致，`apply_patch` 无法匹配 | 不改写历史文件；本轮状态记录到 UTF-8 的 `.superpowers/sdd/progress.md`，后续完成阶段时再以可匹配的现有行追加 |
| Windows 下 `rg` 直接接 `*.cs` 路径失败 | PowerShell 未按预期展开通配符，`rg` 收到非法路径 | 后续对目录执行 `rg` 并用 `-g '*.cs'` 过滤；本次仅查询失败，无文件改动 |
| Task 8 source audit command used Bash `|| exit 0` in PowerShell | PowerShell 5 rejected `||` as an invalid separator | Reran the two read-only `rg` scans as newline-separated PowerShell commands; no file mutation occurred |
| Task 8 Presenter excerpt command had a mismatched PowerShell quote | PowerShell reported a missing string terminator | Reran the read-only excerpt and `rg` as separate correctly quoted lines; no file mutation occurred |
| Task 8 re-review handoff arrived before `task-8-review.md` was written | First read returned FileNotFound | Waited for the reviewer artifact to appear, then read it completely before changing tests |
| Unity test call immediately after domain reload reported no instances | MCP bridge had not reconnected after refresh | Read the instances resource, confirmed `engine@7066d0eb`, then retried once successfully |
| 首次续跑检查误用 `exec_command` | 当前桌面工具只暴露 `shell_command` | 改用 `shell_command`；未修改任何项目文件 |
| `git diff --stat` 再次失败 | `H:\ydxz` 不是 Git 仓库 | 继续用文件清单、Unity 编译/测试和场景截图核验；不擅自初始化仓库 |
| 全宽弹幕首次全量 PlayMode 回归 1 项失败 | 旧测试仍断言每轮 3 发，实际规格已改为 17 列 | 将旧断言更新为 17；功能行为与新规格一致，随后重跑全量 PlayMode |
| Landing Buff 测试首次预期 36、实际 72 | 测试推进第三组时仍停在左道，再次取得 `攻击x2` | 第三组前切换右道取得重复人数 Buff，使测试只验证人数上限和跨阶段继承 |
