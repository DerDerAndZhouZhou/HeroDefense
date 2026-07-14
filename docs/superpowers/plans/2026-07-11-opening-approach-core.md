# 《守桥大战》双通道开局与 Buff 继承核心实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实现可被滑索、驾车或神兽坠落三种表现复用的双通道开局逻辑，准确处理挑战次数、三组 Buff 二选一和落地进入桥面。

**Architecture:** `OpeningApproachController` 使用通用 Left/Right 通道与归一化进度，不包含绳索、车辆或神兽类型。它直接消费 `RunRecipe.RopeChoices` 的三组选择；`Begin` 时调用 `PlayerProgress.BeginChallenge()` 一次，越过三个配置阈值时记录当前通道 Buff，终点只暴露 `BridgeReady`，具体过场由表现层播放。

**Tech Stack:** 纯 C# `GuardBridge.Core`、Unity Test Framework、NUnit EditMode tests。

## Global Constraints

- 三种世界观只替换表现，不分叉玩法代码。
- 必须恰好三组 Buff 选择，阈值严格递增且位于 `(0,1)`。
- 挑战次数在正式开始开局通道时只增加一次。
- 每组只收集当前通道的一个 Buff，越过后不可补选或重复收集。
- 抵达终点后才允许进入桥面；已收集 Buff 顺序保持为第 1、2、3 组。

### Task 1: 通用开局状态机

**Files:**
- Create: `engine/Assets/Game/Tests/EditMode/OpeningApproachControllerTests.cs`
- Create: `engine/Assets/Game/Runtime/Core/Approach/OpeningApproachConfig.cs`
- Create: `engine/Assets/Game/Runtime/Core/Approach/OpeningApproachController.cs`

- [x] **Step 1: 写挑战次数只增加一次和非法迁移测试**
- [x] **Step 2: 写三组左右切换与 Buff 顺序测试**
- [x] **Step 3: 编译确认缺少类型后实现最小状态机**
- [x] **Step 4: 跑全部 EditMode 测试并检查 Console**
