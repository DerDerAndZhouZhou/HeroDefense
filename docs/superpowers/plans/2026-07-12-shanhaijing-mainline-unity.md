# 《守桥大战》山海经主线与 Unity 表现层实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 将已确认的山海经主线真正接入 Unity Play，并在后台产出清爽国漫、低模手办、朱砂木刻、纸雕机关四种画风的开局/战斗共 8 张效果图。

**Architecture:** 继续保留 `GuardBridge.Core` 为无 UnityEngine 依赖的唯一玩法真相源；新增 `GuardBridge.Runtime` 表现程序集，使用 `ShanhaijingGamePresenter` 消费核心状态并接管 `SampleScene`。旧 `BridgeDefenseGame` 保留但在检测到正式 Presenter 时停止初始化。效果图与 Unity 占位表现并行生产，效果图在用户选定画风前只保存在 `art_review`。

**Tech Stack:** Tuanjie/Unity 2022.3.62t6、C#、URP 2D、uGUI、Unity Test Framework 1.1.33、NUnit EditMode/PlayMode、内置 imagegen。

## Global Constraints

- 正式世界观仅为原创山海经幻想；海岸与军阵草案不进入实现。
- 开局角色必须背对镜头飞向下方山谷；角色、Buff 宝石、云层和山谷共享远小近大的连续纵深。
- 纵深尺度使用 `lerp(0.38, 1.00, easeOutCubic(depth))`；山谷云雾在进度 55% 开始消散，90% 完全露出。
- 开局仍是三组左右二选一，临时显示 `攻击x2` 与 `攻击+2`。
- 公共区域总宽等于左右两条分岔道合计宽度；分岔约在画面高度 55%，总可战斗宽约占画布 84%。
- 左侧分岔入口显示 2 颗滚落宝石，后方山坡显示 3 颗可破坏石头；石头数值从 `300000 / 165000 / 150000 / 98892` 中单次抽 3 个且不重复。
- 右侧普通怪每排严格 8 只，每排混合 3～4 种原创异兽，屏幕同时最多 2 排；Boss 为单体且显示数值血量。
- 怪物波次和滚落 Buff 宝石受约束随机出现；Buff 事件暂停新增怪物但不强制清场，存活怪自然击杀后才出现宝石。
- 玩家左右移动不改变朝向；自动攻击只发射竖直平行、离散短弹丸，不追踪、不斜射。
- 四种画风各生成开局/战斗 2 张，共 8 张 1080×1920；构图、数量、角色和数值完全一致，只改变画风。
- 效果图批准前不得拆件或导入 Unity；Unity 首轮只使用程序化占位表现验证功能。
- `H:\ydxz` 不是 Git 仓库，不执行提交、不初始化仓库；以失败测试、通过测试、Console、场景组件与截图为检查点。

---

## File Structure

### Core logic

- `engine/Assets/Game/Runtime/Core/Approach/ApproachDepthModel.cs`：远近缩放、云雾揭示和云层视差的纯数据模型。
- `engine/Assets/Game/Runtime/Core/Combat/EnemyFormationController.cs`：从固定 4 只改为可配置行宽，正式主线配置为 8。
- `engine/Assets/Game/Runtime/Core/Combat/EnemySpawnSpec.cs`：增加原创异兽类型 ID，保留旧构造调用兼容性。
- `engine/Assets/Game/Runtime/Core/Combat/ShanhaijingWaveFactory.cs`：生成恰好 8 只、3～4 类型混编的横排。
- `engine/Assets/Game/Runtime/Core/Generation/BridgeEventScheduler.cs`：受约束随机选择怪物波、滚落宝石和终局 Boss。
- `engine/Assets/Game/Runtime/Core/Generation/RewardValuePool.cs`：从四个参考数值中不重复抽取三个。

### Unity runtime

- `engine/Assets/Game/Runtime/Presentation/GuardBridge.Runtime.asmdef`：引用 `GuardBridge.Core` 的 Unity 表现程序集。
- `engine/Assets/Game/Runtime/Presentation/ShanhaijingPhase.cs`：Entry、OpeningApproach、Landing、BridgeCombat、FinaleBoss、ResultWin、ResultFail。
- `engine/Assets/Game/Runtime/Presentation/GuardBridgeArtCatalog.cs`：集中颜色、占位 Sprite 和后续正式资源引用。
- `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`：入口、阶段编排、输入、HUD、暂停和结果页。
- `engine/Assets/Game/Runtime/Presentation/ApproachDepthPresenter.cs`：背身飞行、三组 Buff、远小近大、三层云和山谷揭示。
- `engine/Assets/Game/Runtime/Presentation/BridgeCombatPresenter.cs`：等宽公共区/分岔、左侧宝石/石头、右侧异兽、子弹和 Boss 表现。
- `engine/Assets/Game/Runtime/Presentation/PresenterDebugSnapshot.cs`：PlayMode 测试和人工复盘的只读状态。
- `engine/Assets/Scripts/BridgeDefenseGame.cs`：检测正式 Presenter 后停用旧 V3 初始化。
- `engine/Assets/Scenes/SampleScene.scene`：在 `BridgeDefenseRoot` 上挂载 `ShanhaijingGamePresenter`，保留旧组件但禁用。

### Tests

- `engine/Assets/Game/Tests/EditMode/ApproachDepthModelTests.cs`
- `engine/Assets/Game/Tests/EditMode/ShanhaijingWaveFactoryTests.cs`
- `engine/Assets/Game/Tests/EditMode/BridgeEventSchedulerTests.cs`
- `engine/Assets/Game/Tests/EditMode/RewardValuePoolTests.cs`
- `engine/Assets/Game/Tests/PlayMode/GuardBridge.Runtime.PlayModeTests.asmdef`
- `engine/Assets/Game/Tests/PlayMode/ShanhaijingPresenterPlayModeTests.cs`

### Art review

- `art_review/shanhaijing_mainline/v1/prompts.md`
- `art_review/shanhaijing_mainline/v1/01_cel_opening_v1.png`
- `art_review/shanhaijing_mainline/v1/02_cel_combat_v1.png`
- `art_review/shanhaijing_mainline/v1/03_lowpoly_opening_v1.png`
- `art_review/shanhaijing_mainline/v1/04_lowpoly_combat_v1.png`
- `art_review/shanhaijing_mainline/v1/05_woodcut_opening_v1.png`
- `art_review/shanhaijing_mainline/v1/06_woodcut_combat_v1.png`
- `art_review/shanhaijing_mainline/v1/07_papercraft_opening_v1.png`
- `art_review/shanhaijing_mainline/v1/08_papercraft_combat_v1.png`
- `art_review/shanhaijing_mainline/v1/shanhaijing_four_styles_contact_sheet_v1.png`
- `art_review/shanhaijing_mainline/v1/shanhaijing_four_styles_manifest_v1.md`

---

### Task 1: 纵深缩放与云雾揭示纯模型

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Approach/ApproachDepthModel.cs`
- Create: `engine/Assets/Game/Tests/EditMode/ApproachDepthModelTests.cs`

**Interfaces:**
- Consumes: `double depth`、`double elapsedSeconds`、`CloudDepthLayer`。
- Produces: `ApproachDepthModel.GetVisualScale(double)`、`GetValleyFogAlpha(double)`、`GetCloudOffset(CloudDepthLayer,double)`。

- [ ] **Step 1: 写缩放、雾透明度和三层云速度失败测试**

```csharp
[TestCase(0d, 0.38d)]
[TestCase(1d, 1d)]
public void VisualScale_HasApprovedEndpoints(double depth, double expected)
{
    Assert.That(ApproachDepthModel.GetVisualScale(depth),
        Is.EqualTo(expected).Within(0.000001d));
}

[Test]
public void ValleyFog_RevealsOnlyBetweenFiftyFiveAndNinetyPercent()
{
    Assert.That(ApproachDepthModel.GetValleyFogAlpha(0.54d), Is.EqualTo(1d));
    Assert.That(ApproachDepthModel.GetValleyFogAlpha(0.55d), Is.EqualTo(1d));
    Assert.That(ApproachDepthModel.GetValleyFogAlpha(0.90d), Is.EqualTo(0d));
    Assert.That(ApproachDepthModel.GetValleyFogAlpha(1d), Is.EqualTo(0d));
}

[Test]
public void NearCloudMovesFasterThanMiddleAndFarClouds()
{
    var far = Math.Abs(ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Far, 2d));
    var middle = Math.Abs(ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Middle, 2d));
    var near = Math.Abs(ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Near, 2d));
    Assert.That(near, Is.GreaterThan(middle));
    Assert.That(middle, Is.GreaterThan(far));
}
```

- [ ] **Step 2: 强制刷新 Unity，确认测试因缺少 `ApproachDepthModel` 失败**

Run: Unity MCP `refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)`，读取 error Console。  
Expected: `ApproachDepthModel` / `CloudDepthLayer` missing。

- [ ] **Step 3: 实现批准曲线**

```csharp
public enum CloudDepthLayer { Far, Middle, Near }

public static class ApproachDepthModel
{
    public static double GetVisualScale(double depth)
    {
        Validate01(depth);
        var inverse = 1d - depth;
        var eased = 1d - inverse * inverse * inverse;
        return 0.38d + (1d - 0.38d) * eased;
    }

    public static double GetValleyFogAlpha(double depth)
    {
        Validate01(depth);
        if (depth <= 0.55d) return 1d;
        if (depth >= 0.90d) return 0d;
        return 1d - ((depth - 0.55d) / 0.35d);
    }

    public static double GetCloudOffset(CloudDepthLayer layer, double elapsedSeconds)
    {
        var speed = layer == CloudDepthLayer.Far ? 0.04d :
                    layer == CloudDepthLayer.Middle ? 0.09d : 0.17d;
        return elapsedSeconds * speed;
    }
}
```

- [ ] **Step 4: 重跑 `ApproachDepthModelTests`**

Expected: 新测试全部通过，Console 0 error。

### Task 2: 每排 8 只与 3～4 类型混编

**Files:**
- Modify: `engine/Assets/Game/Runtime/Core/Combat/EnemyFormationController.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Combat/EnemySpawnSpec.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/ShanhaijingWaveFactory.cs`
- Create: `engine/Assets/Game/Tests/EditMode/ShanhaijingWaveFactoryTests.cs`
- Modify: `engine/Assets/Game/Tests/EditMode/EnemyFormationControllerTests.cs`

**Interfaces:**
- Consumes: `EnemyFormationController(double splitProgress, int normalRowSize)`、稳定随机源、行 ID。
- Produces: `NormalRowSize`、`EnemySpawnSpec.ArchetypeId`、`ShanhaijingWaveFactory.CreateRow(...)`。

- [ ] **Step 1: 写 8 只、3～4 类型和旧四怪构造兼容测试**

```csharp
[Test]
public void ShanhaijingRow_HasEightEnemiesAndThreeOrFourArchetypes()
{
    var row = ShanhaijingWaveFactory.CreateRow("row-1", 0.92d, 120, 12345);
    Assert.That(row.Count, Is.EqualTo(8));
    Assert.That(row.Select(item => item.ArchetypeId).Distinct().Count(),
        Is.InRange(3, 4));
}

[Test]
public void Formation_UsesConfiguredRowSize()
{
    var formation = new EnemyFormationController(0.55d, 8);
    Assert.Throws<ArgumentException>(() => formation.SpawnNormalRow(
        ShanhaijingWaveFactory.CreateRow("wrong", 0.92d, 120, 1).Take(7).ToArray()));
    formation.SpawnNormalRow(
        ShanhaijingWaveFactory.CreateRow("valid", 0.92d, 120, 2));
    Assert.That(formation.AliveEnemyCount, Is.EqualTo(8));
}
```

- [ ] **Step 2: 编译确认构造器、工厂或 `ArchetypeId` 缺失**

Expected: 新测试编译失败；原有 40 测试文件保持未删。

- [ ] **Step 3: 保留旧构造器并增加正式 8 怪配置**

```csharp
public EnemyFormationController(double splitProgress)
    : this(splitProgress, 4) { }

public EnemyFormationController(double splitProgress, int normalRowSize)
{
    if (splitProgress <= 0d || splitProgress >= 1d)
        throw new ArgumentOutOfRangeException(nameof(splitProgress));
    if (normalRowSize <= 0)
        throw new ArgumentOutOfRangeException(nameof(normalRowSize));
    _splitProgress = splitProgress;
    NormalRowSize = normalRowSize;
}
```

`EnemySpawnSpec` 在现有末尾参数后增加可选参数 `string archetypeId = "default"`，校验非空；`SpawnNormalRow` 将硬编码 `4` 改为 `NormalRowSize`。`ShanhaijingWaveFactory` 固定使用石壳团兽、羽耳跳兽、苔角爬兽、风纹獠兽四种 ID，并以确定性种子打散位置，保证每行至少 3 种、至多 4 种。

- [ ] **Step 4: 跑所有 EditMode 测试**

Expected: 旧四怪兼容测试与新八怪测试同时通过。

### Task 3: 随机事件调度与奖励数值池

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Generation/BridgeEventScheduler.cs`
- Create: `engine/Assets/Game/Runtime/Core/Generation/RewardValuePool.cs`
- Create: `engine/Assets/Game/Tests/EditMode/BridgeEventSchedulerTests.cs`
- Create: `engine/Assets/Game/Tests/EditMode/RewardValuePoolTests.cs`

**Interfaces:**
- Consumes: 确定性 `seed`、当前存活数、是否终局到期。
- Produces: `BridgeEventDecision ChooseNext(int aliveEnemyCount, bool finaleDue)`、`RewardValuePool.DrawThree(int seed)`。

- [ ] **Step 1: 写事件不三连、16 怪保护和终局 Boss 测试**

```csharp
[Test]
public void Scheduler_NeverEmitsThreeIdenticalEvents()
{
    var scheduler = new BridgeEventScheduler(77);
    var kinds = Enumerable.Range(0, 30)
        .Select(_ => scheduler.ChooseNext(0, false).Kind).ToArray();
    for (var i = 2; i < kinds.Length; i++)
        Assert.That(kinds[i] == kinds[i - 1] && kinds[i] == kinds[i - 2], Is.False);
}

[Test]
public void SixteenLivingEnemiesForceWaitForNaturalClear()
{
    var scheduler = new BridgeEventScheduler(2);
    var decision = scheduler.ChooseNext(16, false);
    Assert.That(decision.Kind, Is.EqualTo(BridgeEventKind.RollingGemBuff));
    Assert.That(decision.CanSpawnNow, Is.False);
}

[Test]
public void FinaleBossWaitsForZeroLivingEnemies()
{
    var scheduler = new BridgeEventScheduler(3);
    Assert.That(scheduler.ChooseNext(1, true).CanSpawnNow, Is.False);
    Assert.That(scheduler.ChooseNext(0, true).Kind, Is.EqualTo(BridgeEventKind.FinaleBoss));
}
```

- [ ] **Step 2: 写四值抽三且不重复测试**

```csharp
[Test]
public void RewardPool_DrawsThreeUniqueApprovedValues()
{
    var values = RewardValuePool.DrawThree(123);
    Assert.That(values.Count, Is.EqualTo(3));
    Assert.That(values.Distinct().Count(), Is.EqualTo(3));
    Assert.That(values, Has.All.MemberOf(new[] { 300000, 165000, 150000, 98892 }));
}
```

- [ ] **Step 3: 实现事件决策与数值池**

`BridgeEventKind` 固定为 `EnemyWave`、`RollingGemBuff`、`FinaleBoss`；`BridgeEventDecision` 固定暴露 `Kind` 与 `CanSpawnNow`。`ChooseNext` 先处理终局，再处理 `aliveEnemyCount >= 16`，其余使用 `DeterministicRandom` 选择且在产生二连后强制切换。`RewardValuePool` 使用 Fisher-Yates 对四值数组确定性洗牌并返回前三项副本。

- [ ] **Step 4: 跑全部 EditMode 测试**

Expected: 所有旧测试和 Tasks 1～3 新测试通过，Console 0 error/warning。

### Task 4: 建立正式 Unity 表现程序集与阶段入口

**Files:**
- Create: `engine/Assets/Game/Runtime/Presentation/GuardBridge.Runtime.asmdef`
- Create: `engine/Assets/Game/Runtime/Presentation/ShanhaijingPhase.cs`
- Create: `engine/Assets/Game/Runtime/Presentation/PresenterDebugSnapshot.cs`
- Create: `engine/Assets/Game/Runtime/Presentation/GuardBridgeArtCatalog.cs`
- Create: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`
- Modify: `engine/Assets/Scripts/BridgeDefenseGame.cs:138-151`

**Interfaces:**
- Consumes: `GuardBridge.Core` 全部已验证控制器。
- Produces: `StartChallenge()`、`SelectLeft()`、`SelectRight()`、`TogglePause()`、`ReturnToEntry()`、`GetDebugSnapshot()`。

- [ ] **Step 1: 创建引用 Core 的 Runtime asmdef**

```json
{
  "name": "GuardBridge.Runtime",
  "rootNamespace": "GuardBridge.Runtime",
  "references": ["GuardBridge.Core"],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

- [ ] **Step 2: 创建阶段、调试快照和统一资源目录类型**

`PresenterDebugSnapshot` 必须包含：

```csharp
public ShanhaijingPhase Phase { get; }
public double OpeningProgress { get; }
public double PlayerX { get; }
public int AliveEnemyCount { get; }
public int VisibleObstacleCount { get; }
public int VisibleRollingGemCount { get; }
public bool OldPrototypeDisabled { get; }
public bool ValleyFullyRevealed { get; }
```

- [ ] **Step 3: 创建 Presenter 骨架与唯一 EventSystem**

`Awake()` 必须：设置 1080×1920 竖屏、找到/创建 Main Camera、建立 `ShanhaijingWorld` 和 `ShanhaijingCanvas`、保证唯一 EventSystem、显示 Entry。`StartChallenge()` 必须创建 `PlayerProgress`、`RunRecipe`、`OpeningApproachController` 并进入 `OpeningApproach`，不能直接进入旧桥面战斗。

- [ ] **Step 4: 让旧原型检测 Presenter 后不初始化**

在 `BridgeDefenseGame.Awake()` 最前方加入：

```csharp
if (GetComponent("ShanhaijingGamePresenter") != null)
{
    enabled = false;
    return;
}
```

- [ ] **Step 5: 强制刷新并检查编译**

Expected: `GuardBridge.Runtime.dll` 生成，Console 0 error；场景尚未切换时旧入口仍可运行。

### Task 5: 开局背身飞行、动态云层与山谷揭示

**Files:**
- Create: `engine/Assets/Game/Runtime/Presentation/ApproachDepthPresenter.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`

**Interfaces:**
- Consumes: `OpeningApproachController.Progress/CurrentLane/CollectedBuffIds` 与 `ApproachDepthModel`。
- Produces: `Build(Transform parent)`、`Sync(double progress, ApproachLane lane, IReadOnlyList<string> buffs, float elapsed)`、`Hide()`。

- [ ] **Step 1: 构建可截图的程序化占位层级**

层级固定为：

```text
OpeningRoot
├─ ValleyBackdrop
├─ CloudFar
├─ CloudMiddle
├─ ValleyRevealFog
├─ BuffPairRoot (3 groups)
├─ PlayerBack
├─ CloudFeatherCarrier
└─ CloudNear
```

PlayerBack 使用朝下/背身轮廓；三组 Buff 文本由 Unity `Text`/`TextMesh` 叠加，严格显示 `攻击x2` 与 `攻击+2`。

- [ ] **Step 2: 同步统一纵深与云层视差**

`Sync` 对角色/驮兽和每颗 Buff 调用 `ApproachDepthModel.GetVisualScale`；三层云使用 `GetCloudOffset`；`ValleyRevealFog` alpha 使用 `GetValleyFogAlpha`。Buff 自己的 depth 根据组阈值与当前 progress 的相对距离计算，必须在远处小、接近玩家时大。

- [ ] **Step 3: 接入左右点击与落地转换**

点击左右半屏调用 `OpeningApproachController.SelectLane`；`CanEnterBridge` 后进入 0.7 秒 `Landing`，隐藏开局层并创建战斗层。

- [ ] **Step 4: Game View 人工截图复核**

用 `DebugAdvanceOpening(0.10/0.60/0.95)` 或等价公开调试入口分别截图。Expected：背身角色、远小近大、60% 部分揭示、95% 完全露出山谷。

### Task 6: 等宽山谷战斗、左奖励线与右 8 怪波次

**Files:**
- Create: `engine/Assets/Game/Runtime/Presentation/BridgeCombatPresenter.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`

**Interfaces:**
- Consumes: `PlayerLateralController`、`ProjectilePool`、`ObstacleQueueController`、`EnemyFormationController(0.55,8)`、`BridgeEventScheduler`、`BuffGateController`。
- Produces: `Build(Transform parent)`、`Sync(float dt)`、`SpawnEnemyWave()`、`BeginRollingGemEvent()`、`SpawnFinaleBoss()`。

- [ ] **Step 1: 构建等宽公共区/Y 分岔占位几何**

公共区宽度与左右支路合计宽度均使用世界单位 `8.4f`；分岔线对应 progress `0.55`。分岔前不创建中央隔断；左支路山坡、右支路岩道各宽 `4.2f`。

- [ ] **Step 2: 创建左侧 2 宝石和 3 石头队列**

两颗滚落宝石位于左支路近端；三颗石头位于更远山坡，并从 `RewardValuePool.DrawThree(recipe.Seed)` 绑定三个不重复数值。每个石头显示奖励图标和 `current/max` 数值，队首破坏后调用现有补位与奖励飞行逻辑。

- [ ] **Step 3: 创建右侧 8 怪混编波次与数值血量**

`SpawnEnemyWave()` 只接受 `ShanhaijingWaveFactory.CreateRow` 结果；横向 8 个槽等间距排布，槽间保留至少一个描边宽度。每只怪显示 `CurrentHealth/MaximumHealth`；屏幕已存在 16 只时禁止再生成怪物行。

- [ ] **Step 4: 接入随机滚落宝石与自然清场**

选择 `RollingGemBuff` 时停止新行生成；若 `AliveEnemyCount > 0`，只显示等待状态，不删除怪物；变为 0 后生成右路滚落宝石，子弹命中固定 `+1`，经过右路才应用，结算后恢复事件抽取。

- [ ] **Step 5: 接入终局 Boss 与胜负**

Boss 只在普通怪为 0 时生成一只，显示横向大血条与数值；接触玩家进入 `ResultFail`，Boss HP 归零调用 `PlayerProgress.RecordResult(Win)` 并进入 `ResultWin`。

- [ ] **Step 6: 验证攻击方向与动态显示**

左右移动后检查角色 rotation 未变化；至少三枚已发子弹 x 固定；宝石滚近、敌人和 Boss 进入公共区时尺寸连续增大。

### Task 7: 场景接管与 PlayMode 自动验证

**Files:**
- Modify: `engine/Assets/Scenes/SampleScene.scene`
- Create: `engine/Assets/Game/Tests/PlayMode/GuardBridge.Runtime.PlayModeTests.asmdef`
- Create: `engine/Assets/Game/Tests/PlayMode/ShanhaijingPresenterPlayModeTests.cs`

**Interfaces:**
- Consumes: `ShanhaijingGamePresenter.GetDebugSnapshot()` 与调试推进入口。
- Produces: 可重复的场景接管、开局、战斗和 Boss 链路验证。

- [ ] **Step 1: 编译完成后用 Unity MCP 挂载 Presenter**

在 `BridgeDefenseRoot` 添加 `ShanhaijingGamePresenter`，将旧 `BridgeDefenseGame.enabled=false`，保存 `Assets/Scenes/SampleScene.scene`。再次读取 GameObject components，Expected：两个组件都存在，只有 Presenter enabled。

- [ ] **Step 2: 创建 PlayMode 测试程序集**

```json
{
  "name": "GuardBridge.Runtime.PlayModeTests",
  "rootNamespace": "GuardBridge.Runtime.Tests",
  "references": ["GuardBridge.Core", "GuardBridge.Runtime"],
  "includePlatforms": [],
  "optionalUnityReferences": ["TestAssemblies"],
  "autoReferenced": false,
  "noEngineReferences": false
}
```

- [ ] **Step 3: 写场景接管与开局 PlayMode 测试**

```csharp
[UnityTest]
public IEnumerator ChallengeStartsOpeningAndDisablesOldPrototype()
{
    yield return SceneManager.LoadSceneAsync("SampleScene");
    var presenter = Object.FindObjectOfType<ShanhaijingGamePresenter>();
    Assert.That(presenter, Is.Not.Null);
    presenter.StartChallenge();
    yield return null;
    var snapshot = presenter.GetDebugSnapshot();
    Assert.That(snapshot.Phase, Is.EqualTo(ShanhaijingPhase.OpeningApproach));
    Assert.That(snapshot.OldPrototypeDisabled, Is.True);
}
```

- [ ] **Step 4: 写山谷揭示与 8 怪链路测试**

测试推进开局至 0.60，确认雾未完全消失；推进至 0.95，确认 `ValleyFullyRevealed=true`；进入战斗并强制一波，确认 `AliveEnemyCount=8`、`VisibleObstacleCount=3`、`VisibleRollingGemCount=2`。

- [ ] **Step 5: 跑全部 EditMode 与 PlayMode**

Expected: 原有 40 测试全部保留；新增测试全部通过；Console 0 error/warning。

- [ ] **Step 6: Play 截图验收**

保存：

- `engine/Assets/Screenshots/shanhaijing_runtime_entry.png`
- `engine/Assets/Screenshots/shanhaijing_runtime_opening_far.png`
- `engine/Assets/Screenshots/shanhaijing_runtime_opening_near.png`
- `engine/Assets/Screenshots/shanhaijing_runtime_combat_8x.png`
- `engine/Assets/Screenshots/shanhaijing_runtime_boss.png`

### Task 8: 四种画风共 8 张效果图后台生成

**Files:**
- Create: `art_review/shanhaijing_mainline/v1/prompts.md`
- Create: 8 个稳定命名 PNG。

**Interfaces:**
- Consumes: 已批准规格与用户三张标注图；标注图只解释构图，不作为要保留的红框/文字像素。
- Produces: 四种画风的开局/战斗完整效果图。

- [ ] **Step 1: 写入共享开局提示词**

```text
Use case: stylized-concept
Asset type: complete 9:16 vertical mobile game opening gameplay screenshot, 1080x1920 comparison master
Primary request: original bright Shanhaijing-inspired fantasy valley descent. The same young defender is seen strictly from behind, flying downward toward a valley below while one original friendly Cloud-Feather Carrier supports the backpack straps from behind and above. The character must face away from the viewer.
Depth: strong continuous far-to-near perspective. The defender, companion, every rolling gemstone buff, clouds and the valley grow smoothly from small in the distance to large nearby. Three cloud layers drift sideways at different speeds. The destination valley is initially hidden by dense cloud mist; near the bottom the mist parts and reveals the complete valley, cave and equal-width battle platform.
Gameplay: exactly three sequential left/right buff choice pairs, six gemstone pickups total. Use blank circular value plates reserved for exact Unity text; layout corresponds to Attack x2 and Attack +2. Bottom has only one left arrow and one right arrow. Top has two clean empty HUD frames.
Constraints: back view only, valley below, exactly six buffs in three pairs, obvious size progression, no frontal face, no bridge, no rope, no copied game assets, no readable generated text, no logo, no watermark.
```

- [ ] **Step 2: 写入共享战斗提示词**

```text
Use case: stylized-concept
Asset type: complete 9:16 vertical mobile game battle screenshot, 1080x1920 comparison master
Primary request: original Shanhaijing fantasy valley defense. The defender stands bottom center facing straight upward. A single uninterrupted common rock platform occupies the lower 55 percent. Only above that point it splits into left mountain-slope reward branch and right monster branch. The common platform width equals the combined width of both branches, total playable width about 84 percent.
Left branch: exactly two rolling gemstone rewards at the fork, then a mountain slope, then exactly three queued breakable rocks farther away. Each rock has one reward icon and a large clean numeric HP plate reserved for 300000, 165000, 150000 or 98892.
Right branch: exactly one visible row of eight small original mythic beasts, mixing three or four clearly different archetypes with individual numeric HP plates. No boss in this regular battle comparison image.
Combat: exactly three columns of separated short vertical golden bullets, never continuous beams, never diagonal. Bottom only left/right tap zones. Top two clean HUD frames. Strong far-to-near scale progression for rolling gems and units.
Constraints: exactly 2 gems, exactly 3 rocks, exactly 8 monsters in one row, 3 or 4 monster types, no boss, no copied ancient painting or commercial game asset, no generated readable text, no logo, no watermark.
```

- [ ] **Step 3: 为四种画风分别追加样式指令并逐图调用内置 imagegen**

- 清爽国漫：clean cel shading, large color blocks, deep indigo outlines, jade/ochre/mineral-gold palette, low background contrast。
- 低模手办：stylized low-poly toy diorama, baked soft AO, readable modular figures, restrained volumetric light。
- 朱砂木刻：cinnabar woodcut, uneven carved lines, five-color registration, subtle xuan paper fiber, background cuts 30% lower contrast。
- 纸雕机关：layered papercraft automata, visible paper edges and embossing, mostly baked shadows, readable paper standees。

每次只生成一个文件；opening 为全新 generate，combat 使用同画风 opening 作为 reference 保持角色/HUD 连续。生成后复制到稳定路径，不覆盖不同版本。

- [ ] **Step 4: 每张图执行原尺寸与 360×640 QA**

逐项计数：背身、三组 Buff、明显远小近大、山谷云雾；等宽公共区、2 宝石、3 石头、8 怪、3～4 类型、3 列短弹丸。任何硬计数失败只针对该张重出，不改已通过图。

### Task 9: 接触表、manifest 与最终回归

**Files:**
- Create: `art_review/shanhaijing_mainline/v1/shanhaijing_four_styles_contact_sheet_v1.png`
- Create: `art_review/shanhaijing_mainline/v1/shanhaijing_four_styles_manifest_v1.md`
- Modify: `task_plan.md`
- Modify: `findings.md`
- Modify: `progress.md`

**Interfaces:**
- Consumes: 8 张通过 QA 的图、Unity 截图与测试结果。
- Produces: 用户可直接比较的 4×2 接触表和完整交付记录。

- [ ] **Step 1: 生成 4 列×2 行接触表**

第一行依次为四种开局，第二行为对应战斗；保持相同缩放，不裁切关键单位，标签只在图外边栏绘制。

- [ ] **Step 2: 写 manifest**

每张图记录：稳定路径、SHA256、尺寸、imagegen built-in 模式、reference 图、最终提示词版本、原尺寸 QA、360×640 QA 和是否允许进入下一轮选择。

- [ ] **Step 3: 最终回归**

Run: 全部 EditMode + PlayMode；读取 Unity Console；检查 `SampleScene` 组件；打开 5 张运行截图与接触表。  
Expected: 测试全绿、Console 0 error/warning、旧原型未运行、开局/战斗/Boss 均为山海经正式占位表现、8 张效果图全部留在 `art_review`。

- [ ] **Step 4: 更新项目记录**

将 Phase 25 标为 complete，记录实际测试总数、截图路径、效果图 SHA256、未导入 Unity 的审批边界和下一步“用户选择画风后拆件”。

## Self-Review

- Spec coverage: Tasks 1/5 覆盖远小近大、动态云层与山谷揭示；Tasks 2/3/6 覆盖 8 怪混编、随机怪/Buff、左 2 宝石+3 石头、参考数值、自然清场与 Boss；Tasks 4/7 覆盖 Presenter 接管、场景、输入、PlayMode 和截图；Tasks 8/9 覆盖四风格 8 图、计数 QA、接触表和 manifest。
- Placeholder scan: 所有文件、类型、方法、测试输入、数值、阈值、输出文件和验证命令均已确定；无未决实现项。
- Type consistency: `ShanhaijingGamePresenter` 只消费计划中定义或当前已存在的 `GuardBridge.Core` 接口；新 `EnemyFormationController(split,rowSize)` 保留旧单参数构造；PlayMode 快照字段与 Task 4 定义一致。
