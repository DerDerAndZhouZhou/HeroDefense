# 挑战按钮点击修复设计

## 目标

修复进入 Play 后“挑战”按钮可见但点击无反应的问题，同时保证暂停、返回和确认弹窗按钮可以正常接收点击。

## 已确认根因

- `ChallengeButton` 已通过 `button.onClick.AddListener(StartChallenge)` 绑定回调。
- Canvas 已挂载 `GraphicRaycaster`。
- `SampleScene` 与 `BridgeDefenseGame` 均未创建 `EventSystem` 或输入模块。
- 因此 UI 能渲染，但鼠标和触摸事件没有事件系统负责分发。

## 实施方案

在 `BridgeDefenseGame` 初始化 UI 之前增加 `EnsureEventSystem()`：

1. 先查找现有 `EventSystem`，存在则直接复用，避免重复实例。
2. 不存在时创建名为 `EventSystem` 的运行时对象。
3. 添加 `EventSystem` 与 `StandaloneInputModule` 组件。
4. 不改变现有 Canvas、按钮布局、玩法、数值或美术资源。

选择运行时保障而不是只修改 `SampleScene`，确保后续更换场景或从其他入口启动时点击仍然有效。

## 验证

1. Unity 编译结束且 Console 无错误。
2. Play 后点击“挑战”，入口页隐藏并进入对局。
3. 点击“暂停”，弹出离开确认面板。
4. 点击“继续”，恢复对局。
5. 再次暂停并点击“确认”，返回入口页。
6. 运行期间仅存在一个 EventSystem。

## 失败处理

- 如果项目启用了新 Input System 并导致 `StandaloneInputModule` 不兼容，则停止，不混装两套输入模块，再单独评估 `InputSystemUIInputModule`。
- 如果按钮仍无响应，则检查是否有全屏 Image/CanvasGroup 拦截射线；不通过扩大修改范围来掩盖问题。
