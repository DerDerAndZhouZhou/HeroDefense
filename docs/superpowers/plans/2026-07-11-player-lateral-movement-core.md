# 《守桥大战》桥面左右移动核心实施计划

**Goal:** 实现桥面点击选边后的平滑横向移动，同时从数据层锁死角色朝向和射击方向。

**Architecture:** `PlayerLateralController` 只维护当前 x、目标 x 与移动速度；输入层将屏幕左/右点击转换为 `SelectSide`。控制器不旋转角色、不计算瞄准点，固定正前方方向复用 `Direction2(0,1)`。

**Tech Stack:** 纯 C# `GuardBridge.Core`、Unity Test Framework、NUnit EditMode tests。

## Constraints

- 左右点击只修改横向目标，不瞬移。
- 每帧最多移动 `moveSpeed * deltaTime`，不能越过目标或桥面边界。
- 角色朝向和射击方向恒为 `(0,1)`。
- 自动开火使用移动后的当前 x；已生成子弹不受后续移动影响。

### Task 1: 平滑横移与固定朝向

- [x] 写左右目标、平滑移动、不过冲和固定方向失败测试。
- [x] 编译确认缺少类型。
- [x] 实现 `PlayerLateralConfig` 与 `PlayerLateralController`。
- [x] 跑全部 EditMode 测试并检查 Console。
