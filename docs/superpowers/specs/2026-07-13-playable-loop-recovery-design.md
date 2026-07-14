# 《守桥大战》可玩闭环抢救设计

## 目标

在不改变已确认玩法的前提下，把现有山海经 Presenter 从静态演示修成可操作、可观察、可验证的完整链路：双索开局收集 Buff，落地后横向移动并自动向正前方发射真实子弹，左路破坏障碍获得奖励，右路对抗 4 排×8 只异兽批次，批次之间穿插可射击充能的 Buff 宝石，最终进入 Boss。

## 约束

- 公共移动区总宽与左右分路合计等宽；玩家只横移，朝向固定向前。
- 子弹出生 x 取玩家当前位置，之后 x 不再变化，不追踪、不斜射。
- 开局仍是两条并行索道/风脉，三组 Buff 二选一；山谷、云雾、远小近大只属于换皮表现。
- 开局和战斗 Buff 使用相同宝石材质；数值标签可以不同。
- 每个怪物批次为 4 排，每排 8 只、3～4 种异兽混编；Buff 只在当前批次自然清空后进入，不强制清怪。
- 战斗 Buff 被子弹命中时每发固定 `+1` 并吸收子弹；角色经过右路时才应用数值。
- 左路障碍按队首受击、破坏、奖励飞行、后续前移的顺序运行。

## 架构

`ShanhaijingGamePresenter` 只负责阶段与 Unity 表现同步；战斗状态继续复用纯 C# Core 的 `ProjectilePool`、`AutoFireController`、`CombatHitResolver`、`ObstacleQueueController`、`EnemyFormationController` 和 `BuffGateController`。`BridgeCombatPresenter` 以对象 ID 建立子弹、敌人、障碍视觉映射，不再用静态弹道或后台直接扣血伪造攻击。

## 验收

- 点击真实 ChallengeButton 进入开局。
- 开局收集 Buff 后攻击值从 18 按顺序变化。
- 战斗中能看到移动子弹，子弹命中后敌人/障碍 HP 变化。
- 调试快照可验证 4 排已生成、真实子弹存活、Buff 数值被射击增加。
- EditMode 与 PlayMode 全绿，Console 无错误。
