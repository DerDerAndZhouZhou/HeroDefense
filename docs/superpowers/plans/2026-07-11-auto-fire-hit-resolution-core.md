# 《守桥大战》自动开火与命中分流核心实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 将玩家当前位置、自动射击节奏、固定直线子弹和左障碍/右敌群/Buff 门命中规则串成可独立验证的战斗链。

**Architecture:** `AutoFireController` 只按武器配置向现有 `ProjectilePool` 发射居中弹列；旧子弹的 x 永不跟随玩家。`CombatHitResolver` 依据 `BridgePath` 判定子弹进入左/右支路，并把命中转发给现有障碍队列、敌群或门控制器。表现层只消费生成子弹与命中结果。

**Tech Stack:** Tuanjie/Unity 2022.3.62t6、C#、Unity Test Framework、NUnit EditMode tests。

## Global Constraints

- 自动射击从战斗开始立即可发射，之后按射速间隔持续触发。
- 每一列子弹以当次玩家 x 为中心生成；玩家随后移动不得改变已发射子弹 x。
- 多弹列对称分布，全部使用相同固定正前方速度和伤害。
- 子弹越过分岔线前不命中左右支路实体；越过后由 x 决定左/右路。
- 同一路径有多个右路敌人时，只命中子弹正前方最近的存活敌人。
- 门处于 `GateCharging` 时吸收右路子弹并固定 `+1`；门不可被打穿。
- 本轮仍不修改旧场景和未批准美术。

### Task 1: 玩家当前位置自动开火

**Files:**
- Create: `engine/Assets/Game/Tests/EditMode/AutoFireControllerTests.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/AutoFireConfig.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/AutoFireController.cs`

- [x] **Step 1: 写立即开火、居中多列和旧弹不跟随的失败测试**
- [x] **Step 2: 写射速间隔与满池安全降级测试**
- [x] **Step 3: 编译确认缺少类型后实现最小自动开火器**
- [x] **Step 4: 跑自动开火测试**

### Task 2: 左右支路最近阻挡命中

**Files:**
- Create: `engine/Assets/Game/Tests/EditMode/CombatHitResolverTests.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/ProjectileImpact.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/CombatHitResolver.cs`

- [x] **Step 1: 写左障碍、右侧最近敌人和共享路段不误伤测试**
- [x] **Step 2: 写门吸收并固定 +1 测试**
- [x] **Step 3: 实现最小命中分流器**
- [x] **Step 4: 跑全部 EditMode 测试并检查 Console**
