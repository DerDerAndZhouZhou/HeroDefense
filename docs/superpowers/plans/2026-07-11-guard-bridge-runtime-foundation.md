# 《守桥大战》正式玩法逻辑底座实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在不改动旧原型场景和未确认美术的前提下，建立可由 Unity EditMode 自动验证的挑战记录、动态难度、确定性随机配方和单路到双支路路径模型。

**Architecture:** 新代码放入独立的 `GuardBridge.Core` 程序集，只依赖 .NET 标准库，不引用 `UnityEngine`。旧的 `BridgeDefenseGame.cs` 暂时保留为可回退原型；后续表现层只消费本计划产出的纯数据与路径判定，不在 MonoBehaviour 内重新计算随机难度。

**Tech Stack:** Tuanjie/Unity 2022.3.62t6（Tuanjie 1.8.4）、C#、Unity Test Framework 1.1.33、NUnit EditMode tests。

## Global Constraints

- 不新增关卡、章节、固定波次编号或局内动态作弊调参。
- `challengeCount` 在正式进入双绳阶段时增加；`clearCount` 只在终局 Boss 胜利后增加；最近结果最多保存 5 条。
- 难度公式必须逐项照抄已确认规格，并夹在 `[0.85, 2.20]`。
- 同一 `saveId + challengeCount + buildVersion` 必须生成同一种子和同一 `RunRecipe` 摘要。
- 配方目标时长只能在 70～90 秒；终局 Boss 威胁占总预算 20%～25%；生成最多尝试 32 次后使用安全配方。
- 分流线之前是 `SharedApproach`；分流线之后才根据子弹横坐标进入左/右支路。攻击方向永远是 `(0, 1)`。
- 本计划不改场景、不导入美术、不删除旧代码、不安装平台 SDK，也不初始化 Git 仓库。
- `H:\ydxz` 当前不是 Git 仓库，因此每个任务以 Unity 测试结果、Console 和文件清单作检查点，不执行提交命令。

---

## File Structure

- `engine/Assets/Game/Runtime/Core/GuardBridge.Core.asmdef`：纯逻辑程序集边界。
- `engine/Assets/Game/Runtime/Core/Progress/RunOutcome.cs`：胜负枚举。
- `engine/Assets/Game/Runtime/Core/Progress/PlayerProgress.cs`：挑战/通关计数和最近 5 局滚动窗口。
- `engine/Assets/Game/Runtime/Core/Difficulty/DifficultyDirector.cs`：已确认难度公式的唯一实现。
- `engine/Assets/Game/Runtime/Core/Generation/DeterministicSeed.cs`：跨运行时稳定 FNV-1a 种子。
- `engine/Assets/Game/Runtime/Core/Generation/DeterministicRandom.cs`：稳定 xorshift32 随机源。
- `engine/Assets/Game/Runtime/Core/Generation/ContentPoolEntry.cs`：池条目和事件类型。
- `engine/Assets/Game/Runtime/Core/Generation/ContentPoolCatalog.cs`：首版安全池配置。
- `engine/Assets/Game/Runtime/Core/Generation/RunRecipe.cs`：绳索选择、桥面事件、Boss 和可复现摘要。
- `engine/Assets/Game/Runtime/Core/Generation/RunGenerator.cs`：预算、约束、32 次生成和保底逻辑。
- `engine/Assets/Game/Runtime/Core/Pathing/BridgePath.cs`：公共路、分流线和左右支路判定。
- `engine/Assets/Game/Tests/EditMode/GuardBridge.Core.EditModeTests.asmdef`：测试程序集。
- `engine/Assets/Game/Tests/EditMode/ProgressAndDifficultyTests.cs`：进度和公式边界。
- `engine/Assets/Game/Tests/EditMode/RunGeneratorTests.cs`：种子复现、预算、重复和保底。
- `engine/Assets/Game/Tests/EditMode/BridgePathTests.cs`：分流和固定前向弹道。

### Task 1: 建立程序集和进度模型（完成）

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/GuardBridge.Core.asmdef`
- Create: `engine/Assets/Game/Runtime/Core/Progress/RunOutcome.cs`
- Create: `engine/Assets/Game/Runtime/Core/Progress/PlayerProgress.cs`
- Create: `engine/Assets/Game/Tests/EditMode/GuardBridge.Core.EditModeTests.asmdef`
- Create: `engine/Assets/Game/Tests/EditMode/ProgressAndDifficultyTests.cs`

**Interfaces:**
- Produces: `PlayerProgress.BeginChallenge()`, `PlayerProgress.RecordResult(RunOutcome)`, `PlayerProgress.RecentWinCount`, `PlayerProgress.RecentResults`。

- [x] **Step 1: 写最近结果和计数的失败测试**

```csharp
[Test]
public void PlayerProgress_KeepsOnlyLatestFiveResults()
{
    var progress = new PlayerProgress();
    for (var i = 0; i < 6; i++) progress.BeginChallenge();
    progress.RecordResult(RunOutcome.Win);
    progress.RecordResult(RunOutcome.Fail);
    progress.RecordResult(RunOutcome.Fail);
    progress.RecordResult(RunOutcome.Win);
    progress.RecordResult(RunOutcome.Fail);
    progress.RecordResult(RunOutcome.Win);

    CollectionAssert.AreEqual(
        new[] { RunOutcome.Fail, RunOutcome.Fail, RunOutcome.Win, RunOutcome.Fail, RunOutcome.Win },
        progress.RecentResults);
    Assert.That(progress.ChallengeCount, Is.EqualTo(6));
    Assert.That(progress.ClearCount, Is.EqualTo(3));
    Assert.That(progress.RecentWinCount, Is.EqualTo(2));
}
```

- [x] **Step 2: 运行 EditMode 测试并确认因类型不存在而失败**

Run with Unity MCP: `run_tests(mode="EditMode", test_names=["GuardBridge.Core.Tests.ProgressAndDifficultyTests.PlayerProgress_KeepsOnlyLatestFiveResults"])`  
Expected: compile/test failure mentioning `PlayerProgress` or `RunOutcome` is missing.

- [x] **Step 3: 实现最小进度模型**

`RunOutcome` 固定为 `Fail = 0, Win = 1`。`PlayerProgress` 构造函数接收 `challengeCount`、`clearCount`、可选历史和 `saveVersion`，拒绝负数、`clearCount > challengeCount`、无效枚举或非正版本；历史只保留输入末尾 5 条。`BeginChallenge()` 使用 `checked` 增加挑战数；`RecordResult()` 在 Win 时使用 `checked` 增加通关数，再追加结果并删除队首直到剩 5 条。暴露只读属性，不把内部 `List` 返回给调用者。

```csharp
public void RecordResult(RunOutcome outcome)
{
    if (outcome != RunOutcome.Fail && outcome != RunOutcome.Win)
        throw new ArgumentOutOfRangeException(nameof(outcome));
    if (outcome == RunOutcome.Win)
    {
        if (ClearCount >= ChallengeCount)
            throw new InvalidOperationException("A win requires an unfinished challenge.");
        ClearCount = checked(ClearCount + 1);
    }
    _recentResults.Add(outcome);
    while (_recentResults.Count > RecentCapacity) _recentResults.RemoveAt(0);
}
```

- [x] **Step 4: 重跑进度测试**

Expected: all `PlayerProgress` tests pass; Console has no compilation errors.

### Task 2: 锁定动态难度公式（完成）

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Difficulty/DifficultyDirector.cs`
- Modify: `engine/Assets/Game/Tests/EditMode/ProgressAndDifficultyTests.cs`

**Interfaces:**
- Consumes: `PlayerProgress.ChallengeCount`, `ClearCount`, `RecentResults`。
- Produces: `double DifficultyDirector.Calculate(PlayerProgress progress)`。

- [x] **Step 1: 写三组公式边界失败测试**

```csharp
[TestCase(0, 0, "", 0.98d)]
[TestCase(20, 0, "FFFFF", 0.85d)]
[TestCase(400, 400, "WWWWW", 2.20d)]
public void DifficultyDirector_MatchesApprovedFormula(
    int attempts, int clears, string recent, double expected)
{
    var outcomes = recent.Select(c => c == 'W' ? RunOutcome.Win : RunOutcome.Fail);
    var progress = new PlayerProgress(attempts, clears, outcomes);
    Assert.That(DifficultyDirector.Calculate(progress), Is.EqualTo(expected).Within(0.000001d));
}
```

- [x] **Step 2: 运行测试并确认 `DifficultyDirector` 缺失**

- [x] **Step 3: 实现公式唯一入口**

```csharp
public static double Calculate(PlayerProgress progress)
{
    if (progress == null) throw new ArgumentNullException(nameof(progress));
    var a = progress.ChallengeCount;
    var c = progress.ClearCount;
    var n = progress.RecentResults.Count;
    var r = progress.RecentWinCount;
    var baseScale = Math.Min(2.0d, 1.0d + 0.08d * Math.Sqrt(c));
    var historyRate = (c + 2.0d) / (a + 4.0d);
    var historyAdj = Clamp((historyRate - 0.55d) * 0.40d, -0.10d, 0.10d);
    var recentRate = (r + 1.0d) / (n + 2.0d);
    var recentAdj = n == 0 ? 0.0d : Clamp((recentRate - 0.55d) * 0.35d, -0.12d, 0.08d);
    return Clamp(baseScale * (1.0d + historyAdj + recentAdj), 0.85d, 2.20d);
}
```

- [x] **Step 4: 运行整个 `ProgressAndDifficultyTests`**

Expected: new, all-fail and all-win formula cases pass exactly within tolerance.

### Task 3: 建立稳定种子和可复现配方生成（完成）

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Generation/DeterministicSeed.cs`
- Create: `engine/Assets/Game/Runtime/Core/Generation/DeterministicRandom.cs`
- Create: `engine/Assets/Game/Runtime/Core/Generation/ContentPoolEntry.cs`
- Create: `engine/Assets/Game/Runtime/Core/Generation/ContentPoolCatalog.cs`
- Create: `engine/Assets/Game/Runtime/Core/Generation/RunRecipe.cs`
- Create: `engine/Assets/Game/Runtime/Core/Generation/RunGenerator.cs`
- Create: `engine/Assets/Game/Tests/EditMode/RunGeneratorTests.cs`

**Interfaces:**
- Consumes: `PlayerProgress`, `DifficultyDirector.Calculate`。
- Produces: `RunGenerator.Generate(string saveId, string buildVersion, PlayerProgress progress)` and `RunRecipe.ToDeterministicSummary()`。

- [x] **Step 1: 写复现、预算和约束失败测试**

```csharp
[Test]
public void Generate_SameIdentityProducesSameSummary()
{
    var progress = new PlayerProgress(7, 3, new[] { RunOutcome.Fail, RunOutcome.Win });
    var generator = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault());
    var a = generator.Generate("local-player", "foundation-1", progress);
    var b = generator.Generate("local-player", "foundation-1", progress);
    Assert.That(a.ToDeterministicSummary(), Is.EqualTo(b.ToDeterministicSummary()));
    Assert.That(a.TargetDurationSeconds, Is.InRange(70, 90));
    Assert.That(a.RopeChoices.Count, Is.EqualTo(3));
    Assert.That(a.Finale.Kind, Is.EqualTo(RunEventKind.FinaleBoss));
    Assert.That(a.ConsumedThreat, Is.LessThanOrEqualTo(a.TotalThreatBudget));
    Assert.That(a.Finale.ThreatCost / (double)a.TotalThreatBudget, Is.InRange(0.20d, 0.25d));
}

[Test]
public void Generate_NeverRepeatsSameBridgeEventThreeTimes()
{
    var recipe = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault())
        .Generate("repeat-check", "foundation-1", new PlayerProgress(12, 6));
    for (var i = 2; i < recipe.BridgeEvents.Count; i++)
        Assert.That(recipe.BridgeEvents[i].ContentId == recipe.BridgeEvents[i - 1].ContentId &&
                    recipe.BridgeEvents[i - 1].ContentId == recipe.BridgeEvents[i - 2].ContentId,
                    Is.False);
}
```

- [x] **Step 2: 运行测试并确认生成类型缺失**

- [x] **Step 3: 实现稳定随机源**

`DeterministicSeed.From` 对 UTF-8 字节串 `saveId|challengeCount|buildVersion` 使用 32 位 FNV-1a；空 `saveId/buildVersion` 和负次数抛异常。`DeterministicRandom` 使用 xorshift32，零种子替换为 `0x6D2B79F5`，提供半开区间 `NextInt(minInclusive, maxExclusive)` 和 `[0,1)` 的 `NextUnit()`。

- [x] **Step 4: 实现数据池和配方结构**

`ContentPoolEntry` 字段固定为 `Id/Kind/Weight/ThreatCost/RewardValue/DurationSeconds/MinimumChallengeCount/MinimumClearCount/MaxPerRun`。默认池包含 6 个 RopeBuff、基础/精英/复合怪物、基础/稀有障碍、3 种安全 Buff 门和 2 个 Boss；挑战次数阈值只解锁，不强制抽取。

- [x] **Step 5: 实现最多 32 次生成和安全保底**

每次生成固定 3 组左右不同的 Rope Buff；目标时长由 `[70,91)` 抽取；总威胁为 `round(80 × Difficulty)`；Boss 比例由 `[0.20,0.25]` 抽取并四舍五入，桥面事件只能消耗剩余预算。候选条目必须已解锁、未超过 `MaxPerRun`、不会造成同 ID 三连。任一候选无法组成至少 4 个桥面事件时重抽；32 次后返回由基础怪/基础障碍/安全门交替组成的 76 秒保底配方。`ToDeterministicSummary()` 使用 `InvariantCulture` 串联所有 ID、成本和时长。

- [x] **Step 6: 运行 `RunGeneratorTests` 两次**

Expected: 两次均通过且同一用例的摘要不漂移；Console 0 errors.

### Task 4: 建立公共路到双支路路径模型（完成）

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Pathing/BridgePath.cs`
- Create: `engine/Assets/Game/Tests/EditMode/BridgePathTests.cs`

**Interfaces:**
- Produces: `BridgePath.ResolveProjectileSegment(double progress, double x)`, `BridgePath.ResolveEnemyTargetX(double progress, double playerX)`, `BridgePath.ForwardShotDirection`。

- [x] **Step 1: 写分流和固定方向失败测试**

```csharp
[Test]
public void ProjectilesShareRoadBeforeSplitAndBranchAfterSplit()
{
    var path = new BridgePath(0.55d, -0.5d, 0.5d);
    Assert.That(path.ResolveProjectileSegment(0.54d, -0.8d), Is.EqualTo(BridgeSegment.SharedApproach));
    Assert.That(path.ResolveProjectileSegment(0.55d, -0.01d), Is.EqualTo(BridgeSegment.LeftBranch));
    Assert.That(path.ResolveProjectileSegment(0.55d, 0.01d), Is.EqualTo(BridgeSegment.RightBranch));
}

[Test]
public void PlayerMovementNeverRotatesShotDirection()
{
    var path = new BridgePath(0.55d, -0.5d, 0.5d);
    Assert.That(path.ForwardShotDirection.X, Is.EqualTo(0d));
    Assert.That(path.ForwardShotDirection.Y, Is.EqualTo(1d));
    Assert.That(path.ResolveEnemyTargetX(0.80d, -0.75d), Is.EqualTo(0.5d));
    Assert.That(path.ResolveEnemyTargetX(0.40d, -0.75d), Is.EqualTo(-0.75d));
}
```

- [x] **Step 2: 运行测试并确认路径类型缺失**

- [x] **Step 3: 实现路径值对象**

`BridgeSegment` 固定为 `SharedApproach/LeftBranch/RightBranch`；`Direction2` 为只读 X/Y 值。构造函数要求 `splitProgress` 严格在 `(0,1)` 且 `leftBranchX < rightBranchX`。`progress < splitProgress` 返回公共路；到达分流线后 `x < 0` 为左支路，否则为右支路。右路怪物在 `progress > splitProgress` 时保持 `rightBranchX`，越过分流线后才返回 `playerX`。所有进度输入限制在 `[0,1]`。

- [x] **Step 4: 运行全部 EditMode 测试并检查 Console**

Run with Unity MCP: `run_tests(mode="EditMode")` then `read_console(types=["error", "warning"], count=50)`。  
Expected: all new tests pass, no compilation error; warnings must be reviewed and recorded.

## Self-Review

- Spec coverage: 本计划覆盖进度字段、最近 5 局、精确难度公式、确定性种子、基础随机池约束、70～90 秒、Boss 预算和公共路→分流路径。Buff 门状态机、真实 Projectile、左侧队列、四怪编队、平台存储和场景切换是独立运行时子系统，必须分别另写后续计划，未混入本底座。
- Placeholder scan: 文件、接口、测试输入、公式、随机算法、约束和失败回退均已明确；无 TBD/TODO。
- Type consistency: 所有测试使用 `GuardBridge.Core.Progress`、`Difficulty`、`Generation`、`Pathing` 下的公开类型；`RunGenerator` 只接受本计划定义的 `ContentPoolCatalog` 和 `PlayerProgress`。
