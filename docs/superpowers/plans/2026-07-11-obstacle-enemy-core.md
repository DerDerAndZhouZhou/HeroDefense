# 《守桥大战》障碍队列与敌群推进核心实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在 `GuardBridge.Core` 中实现左路障碍队列、奖励飞行到账结算，以及右路普通怪四只成排、过分岔后才横向追击的纯逻辑核心。

**Architecture:** 继续保持无 `UnityEngine` 依赖。`ObstacleQueueController` 只维护障碍可攻击状态与奖励飞行进度，表现层在奖励到达后才应用数值；`EnemyFormationController` 只维护敌人纵向进度、分岔后的横向追击、受伤和接触失败锁存。场景、Sprite、动画和旧 `BridgeDefenseGame.cs` 不在本轮修改范围内。

**Tech Stack:** Tuanjie/Unity 2022.3.62t6、C#、Unity Test Framework 1.1.33、NUnit EditMode tests。

## Global Constraints

- 左路仅队首障碍可受伤；队首破坏后，下一个障碍进入 `Repositioning`，完成前不可受伤。
- 每个障碍绑定一个奖励；奖励在障碍破坏时生成，但只有飞行到玩家并被收取时才交给外部应用。
- 奖励飞行与后续障碍战斗并行，不能因为下一障碍前移而提前生效或消失。
- 普通怪每次生成必须恰好 4 只；Boss 单独生成且必须是场上唯一存活敌人。
- 敌人在右支路内只向玩家方向纵向推进；越过分岔进入公共路段后才允许横向追向玩家。
- 任意存活敌人纵向进度到达玩家线时锁存接触失败。
- 本轮不导入后台世界观效果图，不修改场景和平台 SDK。

---

## File Structure

- `engine/Assets/Game/Runtime/Core/Combat/ObstacleDefinition.cs`：障碍 ID、最大生命与奖励 ID。
- `engine/Assets/Game/Runtime/Core/Combat/ObstacleState.cs`：障碍生命和队列状态。
- `engine/Assets/Game/Runtime/Core/Combat/RewardPickupState.cs`：奖励飞行 ID、进度和到达状态。
- `engine/Assets/Game/Runtime/Core/Combat/ObstacleQueueController.cs`：队首伤害、前移和奖励收取。
- `engine/Assets/Game/Runtime/Core/Combat/EnemySpawnSpec.cs`：敌人生成参数。
- `engine/Assets/Game/Runtime/Core/Combat/EnemyState.cs`：敌人位置、生命和种类。
- `engine/Assets/Game/Runtime/Core/Combat/EnemyFormationController.cs`：四怪行、Boss、推进、追击和接触失败。
- `engine/Assets/Game/Tests/EditMode/ObstacleQueueControllerTests.cs`：障碍与奖励时序测试。
- `engine/Assets/Game/Tests/EditMode/EnemyFormationControllerTests.cs`：编队、路径和失败测试。

### Task 1: 左路障碍队列与到账奖励

**Files:**
- Create: `engine/Assets/Game/Tests/EditMode/ObstacleQueueControllerTests.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/ObstacleDefinition.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/ObstacleState.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/RewardPickupState.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/ObstacleQueueController.cs`

- [x] **Step 1: 写队首破坏、前移保护和奖励延迟生效的失败测试**
- [x] **Step 2: Unity 编译并确认测试因类型缺失失败**
- [x] **Step 3: 实现最小障碍队列与奖励飞行状态**
- [x] **Step 4: 跑 `ObstacleQueueControllerTests` 并确认通过**

### Task 2: 右路四怪行与分岔后追击

**Files:**
- Create: `engine/Assets/Game/Tests/EditMode/EnemyFormationControllerTests.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/EnemySpawnSpec.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/EnemyState.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/EnemyFormationController.cs`

- [x] **Step 1: 写四怪行、单 Boss 和非法混编的失败测试**
- [x] **Step 2: 写分岔前固定 x、分岔后追击和触线失败的失败测试**
- [x] **Step 3: 实现最小敌群状态与控制器**
- [x] **Step 4: 跑全部 EditMode 测试并确认 Console 无错误**
