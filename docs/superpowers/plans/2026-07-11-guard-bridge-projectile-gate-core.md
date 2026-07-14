# 《守桥大战》真实子弹与 Buff 门核心实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在 `GuardBridge.Core` 中实现可池化的固定前向子弹，以及严格遵循自然清场、每弹 `+1`、经过才生效的 Buff 门状态机。

**Architecture:** 子弹和门继续作为无 `UnityEngine` 依赖的纯 C# 逻辑对象。`ProjectilePool` 负责有限容量、复用、固定 x 与纵向 progress；`BuffGateController` 只接收敌人存活数、子弹命中和玩家过门事件，不直接删除敌人、不控制 Sprite，也不调用平台 SDK。

**Tech Stack:** Tuanjie/Unity 2022.3.62t6、C#、Unity Test Framework 1.1.33、NUnit EditMode tests。

## Global Constraints

- 子弹方向恒为 `(0,1)`，更新时只增加 `progress`，不得改变 x、追踪、旋转或斜射。
- 子弹、怪物、命中特效和飞行道具最终均需对象池；本计划先实现可独立验证的子弹池。
- Buff 门事件顺序固定为 `EnemyActive → GatePending → GateApproaching → GateCharging → CrossingLine → GateResolved → EnemyActive`。
- `GatePending` 立即暂停新增怪物，但不得删除、隐藏或秒杀当前怪物；仅当外部报告 `aliveEnemyCount == 0` 时生成门。
- 每个有效子弹 ID 命中门后立刻失活且固定 `+1`；达到硬上限后仍阻挡/回收子弹，但数值不再增加。
- 玩家在右路经过门才应用数值；玩家在左路则 Missed，应用值为 0。
- 本计划不改 `BridgeDefenseGame.cs`、场景或美术，不把后台世界观草案导入 Unity。
- 工作区不是 Git 仓库，不执行提交；以失败测试、通过测试、Console 和文件清单作为检查点。

---

## File Structure

- `engine/Assets/Game/Runtime/Core/Combat/ProjectileState.cs`：单发子弹的稳定 ID、位置、速度、伤害和激活状态。
- `engine/Assets/Game/Runtime/Core/Combat/ProjectilePool.cs`：固定容量生成、推进、越界回收和对象复用。
- `engine/Assets/Game/Runtime/Core/Combat/BuffGateConfig.cs`：门初值、硬上限和固定增量校验。
- `engine/Assets/Game/Runtime/Core/Combat/BuffGateController.cs`：自然清场、充能、经过/错过和恢复刷怪状态机。
- `engine/Assets/Game/Tests/EditMode/ProjectilePoolTests.cs`：固定直线、容量、越界和复用测试。
- `engine/Assets/Game/Tests/EditMode/BuffGateControllerTests.cs`：状态迁移、自然清场、每弹 +1、上限和过门结算测试。

### Task 1: 固定前向子弹池（完成）

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Combat/ProjectileState.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/ProjectilePool.cs`
- Create: `engine/Assets/Game/Tests/EditMode/ProjectilePoolTests.cs`

**Interfaces:**
- Consumes: 横向位置 `x`、纵向起点 `progress`、正速度 `speed`、正伤害 `damage`。
- Produces: `ProjectilePool.Spawn(...)`、`StepAll(deltaTime, maximumProgress)`、`Release(projectile)`、`ActiveCount`；`ProjectileState.Id/X/Progress/Speed/Damage/IsActive`。

- [x] **Step 1: 写固定 x、纵向推进和复用的失败测试**

```csharp
[Test]
public void StepAll_MovesOnlyForwardAndReusesReleasedObjectWithNewId()
{
    var pool = new ProjectilePool(2);
    var first = pool.Spawn(-0.25d, 0.10d, 0.40d, 12);
    pool.StepAll(0.50d, 1.0d);
    Assert.That(first.X, Is.EqualTo(-0.25d));
    Assert.That(first.Progress, Is.EqualTo(0.30d).Within(0.000001d));
    var firstId = first.Id;
    pool.Release(first);
    var reused = pool.Spawn(0.25d, 0.0d, 0.50d, 8);
    Assert.That(reused, Is.SameAs(first));
    Assert.That(reused.Id, Is.Not.EqualTo(firstId));
}

[Test]
public void Pool_EnforcesCapacityAndAutomaticallyReleasesExpiredProjectiles()
{
    var pool = new ProjectilePool(1);
    var projectile = pool.Spawn(0d, 0.9d, 0.5d, 10);
    Assert.That(pool.Spawn(0d, 0d, 0.5d, 10), Is.Null);
    pool.StepAll(0.3d, 1.0d);
    Assert.That(projectile.IsActive, Is.False);
    Assert.That(pool.ActiveCount, Is.EqualTo(0));
}
```

- [x] **Step 2: 强制刷新 Unity 并确认测试因类型缺失而编译失败**

Run: Unity MCP `refresh_unity(mode="force", scope="all", compile="request")`，然后读取 Console。  
Expected: `GuardBridge.Core.Combat`、`ProjectilePool` 或 `ProjectileState` missing。

- [x] **Step 3: 实现最小子弹状态和池**

`ProjectileState` 由池内部调用 `Activate(long id, ...)`，每次复用重写全部字段；`Advance(deltaTime)` 只执行 `Progress += Speed * deltaTime`；`Deactivate()` 只改变 `IsActive`。`ProjectilePool` 预创建 `capacity` 个状态，`Spawn` 返回第一个未激活对象并用单调 `long` ID 激活，满池返回 `null`；`StepAll` 推进全部激活对象，`Progress >= maximumProgress` 时回收；`Release` 拒绝不属于该池的对象。

- [x] **Step 4: 重跑 `ProjectilePoolTests`**

Expected: 子弹测试全部通过，Console 0 errors。

### Task 2: 自然清场 Buff 门状态机（完成）

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Combat/BuffGateConfig.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/BuffGateController.cs`
- Create: `engine/Assets/Game/Tests/EditMode/BuffGateControllerTests.cs`

**Interfaces:**
- Consumes: `RequestGateEvent(int aliveEnemyCount)`、`ReportAliveEnemyCount(int)`、`BeginCharging()`、`TryAbsorb(ProjectileState)`、`ReachCrossingLine(BridgeSegment playerSegment)`、`CompleteResolution()`。
- Produces: `BuffGateState State`、`bool CanSpawnEnemies`、`int AliveEnemyCount`、`int CurrentValue`、`GateResolution Resolution`、`int AppliedValue`。

- [x] **Step 1: 写自然清场与禁止强制清怪的失败测试**

```csharp
[Test]
public void GatePending_PausesSpawningAndWaitsForNaturalClear()
{
    var gate = new BuffGateController(new BuffGateConfig(2, 5));
    gate.RequestGateEvent(3);
    Assert.That(gate.State, Is.EqualTo(BuffGateState.GatePending));
    Assert.That(gate.CanSpawnEnemies, Is.False);
    Assert.That(gate.AliveEnemyCount, Is.EqualTo(3));
    gate.ReportAliveEnemyCount(1);
    Assert.That(gate.State, Is.EqualTo(BuffGateState.GatePending));
    gate.ReportAliveEnemyCount(0);
    Assert.That(gate.State, Is.EqualTo(BuffGateState.GateApproaching));
}
```

- [x] **Step 2: 写每弹 +1、上限仍阻挡和经过才生效的失败测试**

```csharp
[Test]
public void Charging_AbsorbsEveryProjectileButClampsValueAndAppliesOnlyOnRight()
{
    var gate = new BuffGateController(new BuffGateConfig(2, 4));
    gate.RequestGateEvent(0);
    gate.BeginCharging();
    var pool = new ProjectilePool(3);
    for (var i = 0; i < 3; i++)
        Assert.That(gate.TryAbsorb(pool.Spawn(0.5d, 0.6d, 1d, 99)), Is.True);
    Assert.That(gate.CurrentValue, Is.EqualTo(4));
    Assert.That(pool.ActiveCount, Is.EqualTo(0));
    gate.ReachCrossingLine(BridgeSegment.RightBranch);
    Assert.That(gate.Resolution, Is.EqualTo(GateResolution.Applied));
    Assert.That(gate.AppliedValue, Is.EqualTo(4));
}

[Test]
public void CrossingOnLeft_MissesGateAndAppliesZero()
{
    var gate = new BuffGateController(new BuffGateConfig(1, 9));
    gate.RequestGateEvent(0);
    gate.BeginCharging();
    gate.ReachCrossingLine(BridgeSegment.LeftBranch);
    Assert.That(gate.Resolution, Is.EqualTo(GateResolution.Missed));
    Assert.That(gate.AppliedValue, Is.EqualTo(0));
}
```

- [x] **Step 3: 实现配置和状态机**

`BuffGateConfig(initialValue, maximumValue)` 校验 `initialValue >= 0`、`maximumValue >= initialValue`，公开只读 `HitIncrement = 1`。`RequestGateEvent` 只允许从 `EnemyActive` 进入 `GatePending`；若初始存活数为 0，立即进入 `GateApproaching`。`ReportAliveEnemyCount` 只更新计数，且只在 Pending 且变为 0 时推进。`BeginCharging` 只允许从 Approaching。`TryAbsorb` 只在 Charging 接受激活子弹，按唯一 ID 去重，始终使子弹失活，数值用 `Math.Min(max, current + 1)`。`ReachCrossingLine` 只接受 LeftBranch/RightBranch，内部经过 CrossingLine 后落到 GateResolved；Right 为 Applied，Left 为 Missed。`CompleteResolution` 重置到 EnemyActive 并恢复刷怪。

- [x] **Step 4: 增加非法迁移测试并重跑整个测试程序集**

补充断言：Charging 前吸收返回 false；Pending 前报告敌人数抛 `InvalidOperationException`；SharedApproach 不能作为过门结果；Resolved 前不能 Complete。  
Run: Unity MCP `run_tests(mode="EditMode")`。  
Expected: 原 14 个测试和本计划新增测试全部通过；Console 0 errors / 0 warnings。

## Self-Review

- Spec coverage: 覆盖真实直线子弹、对象复用、GatePending 自然清场、暂停刷怪、每弹 +1、硬上限、子弹阻挡、经过/错过和恢复刷怪。怪物移动、左侧障碍队列、门视觉移动和 Unity Prefab 属于后续表现/控制器计划。
- Placeholder scan: 所有文件、接口、迁移、测试输入、异常与预期结果均已确定，无待定项。
- Type consistency: `BuffGateController.TryAbsorb` 使用本计划定义的 `ProjectileState`；过门位置复用现有 `BridgeSegment`；所有新代码归属 `GuardBridge.Core.Combat`。
