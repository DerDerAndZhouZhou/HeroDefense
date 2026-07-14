# 《守桥大战》独立子弹与奖励球纠偏实施计划

## Task 1：独立子弹领域模型（Core，TDD）

- 扩展 `ProjectileState/ProjectilePool`：补齐 volley、emitter、branch、slot、previousProgress、penetration。
- 新建 `ProjectileSimulationSystem`：生成 8 槽子弹、固定步推进、swept 命中、同轮原子结算。
- 保留旧 API 仅用于兼容测试；正式 `RunSession` 不再调用 Volley 直接伤害入口。
- 新增 EditMode：碰撞前不扣血、碰撞 tick 扣血、左右不串伤、活动波次 4×8 同步承伤且下一批不受伤、门优先吸收、穿透、对象池复用。

## Task 2：RunSession 接入唯一子弹链（Core，TDD）

- `RunSession` 持有并推进子弹模拟；自动开火按 `PeopleCount` 创建独立发射源。
- `FireVolley` 改为只生成子弹，不能立即伤害。
- 快照增加 projectile 列表；事件增加 spawn/impact/despawn。
- 更新旧测试中“调用 FireVolley 立即掉血”的错误断言。

## Task 3：统一奖励球与战斗穿插事件（Core，TDD）

- 新建 `BuffPickupState/Controller/Snapshot`。
- 开局由阈值选择改为带 lane/progress 的一次性接触结算。
- 新增正式 Combat Buff Pickup 事件，与 EnemyEncounter 在配方中穿插。
- 保持 BuffGate 和左障碍奖励的独立状态机。
- 新增 EditMode：接触消失、只应用一次、错道不收集、越界 missed、人数/攻击/射速数值生效。

## Task 4：Presenter 一比一投影（Unity/PlayMode，TDD）

- 删除/停用固定 8 Tracer 动画，以 projectile snapshot 的 ID 建立视觉对象池。
- 弹体位置由真实 progress/branch/slot 映射；impact 只响应 Core impact 事件。
- 人数 2 显示两名步行角色和两个发射源；攻击增强改变弹体/尾迹/命中特效；射速增强自然提高在途密度。
- 开局和战斗奖励球均按 snapshot 显隐，Collected 后当帧消失。

## Task 5：完整回归与运行时证据

- 全量 EditMode、PlayMode、Console 0 error。
- 录制/截图四组证据：碰撞前后 HP、8 怪同步受击、球接触消失、Buff 前后弹量/射速/伤害对照。
- 独立代码审查必须 C0/I0；未满足前保持美术 Phase 29 暂停。
