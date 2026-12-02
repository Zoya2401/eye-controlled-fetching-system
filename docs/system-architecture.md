# 系统架构

> 代码：[`unity/Scripts/`](../unity/Scripts/) · 架构图：[`figures/architecture.png`](figures/architecture.png) · 技术路线：[`figures/technical-roadmap.png`](figures/technical-roadmap.png)

## 1. 分层

```
┌─ 输入层 ──────────── Tobii 眼动仪（注视点）+ 键盘（单键兜底）
├─ 交互层 ──────────── 光标平滑 / 命中判定 / 驻留与长按 / 高亮与进度反馈
├─ 任务层 ──────────── 移动指令、目标确认、抓取—放置—归位的任务编排
├─ 执行层 ──────────── 底盘运动、升降柱、机械臂 IK、夹爪开合
└─ 表现层 ──────────── 相机模式、UI 动效、音效、状态提示
```

各层之间只通过少量接口通信（`GetCurrentGazePosition()`、`IsGazeValid()`、`OnFingerContact()`、协程回调 `onComplete`），这样交互层可以脱离具体机械臂替换。

## 2. 模块清单

| 层 | 脚本 | 类 | 职责 |
|---|---|---|---|
| 输入 | `tobiiGazeMouseController.cs` | `GazeMouseController` | 读取 `TobiiAPI.GetGazePoint()`；`Vector2.SmoothDamp`（0.1 s）平滑；灵敏度增益与屏幕边界钳制；自绘光标并隐藏系统指针；对外暴露 `GetCurrentGazePosition()` / `IsGazeValid()` |
| 交互 | `tobiiGazeInteractionController.cs` | `GazeClickController` | `EventSystem.RaycastAll` 命中 UI；驻留计时（`dwellTimeForClick`）；进度环 `fillAmount` 与颜色渐变；长按与预长按状态机；Space 单键兜底 |
| 交互 | `interactionmanager.cs` | `InteractionManager` | 3D 场景中的目标交互：`rayDistance` 射线、`outlineLayerName` 描边层、`confirmPanel` 二次确认、`dwellTimeToInteract` 驻留阈值 |
| 交互 | `HoverHighlight.cs` / `OutlineEffect.cs` / `buttonanim.cs` | `HoverHighlight` / `OutlineEffect` / `HoverEffect` | 悬停与选中反馈（描边、缩放、透明度动效） |
| 任务 | `robotgraspcontroll.cs` | `RobotGraspController` | 抓取 / 放置 / 归位三段协程；驱动 `liftColumn` 升降、`ikTarget` 移动、夹爪开合；`CalculateGrabPoint` 计算抓取点 |
| 执行 | `robotcontroller.cs` | `RobotController` | 底盘运动：`StartMoveForward/StopMoveForward` 等成对接口 + `moveSpeed` / `rotateSpeed` |
| 执行 | `GripperController.cs` | `GripperController` | 夹爪开合协程（`gripDuration`、`rotationAxis`、`OnFingerContact` 触发闭合） |
| 表现 | `CameraControlMode.cs` | `CameraControlMode` | 相机控制模式：`idleDelay` 空闲后 `countdownDuration` 倒计时回到默认模式，控制面板显隐 |
| 表现 | `cameratoggle.cs` | `CameraViewToggle` | 视角切换按钮：`gazeDurationToToggle` 驻留即切；边框高亮 |
| 表现 | `Startmanumanager.cs` / `textbreathe.cs` / `titleanimation.cs` / `UISoundPlayer.cs` | `StartMenuManager` / `BreathingText` / `TitleEffect` / `UISoundPlayer` | 开始菜单、呼吸动效、标题动效、UI 音效 |
| 世界对象 | `book.cs` / `table.cs` / `controlcanvas.cs` / `FingerCollisionDetector.cs` | `Book` / `Table` / `controlcanvas` / `FingerCollisionDetector` | 书本与桌面的状态（`isHeld`、`PickupByRobot()`、`PlaceBookByRobot()`）；指尖碰撞检测 |

## 3. 一次完整任务的数据流

```
用户注视 →(Tobii)→ gaze point (screen px)
        →(smooth + clamp)→ cursor 位置
        →(EventSystem.RaycastAll)→ 命中的 Button / IPointerClickHandler
        →(驻留计时 2.0s, fillAmount 递增)→ 触发 onClick
        →(InteractionManager / 控制面板)→ RobotController 或 RobotGraspController
        →(IK 协程 + 夹爪协程)→ 机械臂动作 + Book/Table 状态变更
```

## 4. 抓取与放置协程

`RobotGraspController` 用三段协程把"移动—夹取—放下"拆开，每段结束才回调下一位，避免多个输入同时改变机械臂目标：

```
GrabObject(obj, onComplete)
  ├─ MoveLift(liftUpHeight)              升降柱抬到可作业高度
  ├─ MoveIKTarget(CalculateGrabPoint)    IK 目标移动到物体上方（grabOffset 补偿）
  ├─ 下降至抓取位姿
  ├─ yield GripperController.CloseGripper()
  ├─ MoveLift(回到位姿) / 抬升离开桌面
  └─ onComplete()

PlaceObjectAt(target, onComplete)
  ├─ MoveIKTarget(target 上方)
  ├─ 下降
  ├─ yield GripperController.OpenGripper()
  ├─ Table.PlaceBookByRobot(book)        场景状态同步
  └─ onComplete()

ReturnToHomePosition(onComplete)
  └─ MoveIKTarget(homePosition, returnHomeSpeed)
```

**设计取舍**：机械臂没有用物理仿真驱动关节，而是用 IK 目标点移动 + 协程节奏控制。原因是在仿真验证阶段要保证"可重复、可复现"，物理仿真的抖动会污染交互测试数据；代价是动作的真实感依赖手工调参。

## 5. 为什么复用 Unity UI 事件系统

眼控命中不另写一套控件体系，而是把注视点当作一个"鼠标位置"喂给 `EventSystem`：

```csharp
PointerEventData pointerData = new PointerEventData(EventSystem.current);
pointerData.position = gazePosition;
EventSystem.current.RaycastAll(pointerData, results);
```

好处有三点：**①** 所有 `Button`、`Toggle`、`Slider` 直接可用；**②** 长按可以用 `ExecuteEvents.Execute(pointerDown/pointerUp)` 复用 `Button` 自身按下逻辑；**③** 换输入源（眼动 / 鼠标 / 手柄）不影响上层 UI 代码。

## 6. 已知限制

| 限制 | 说明 | 影响 |
|---|---|---|
| 强依赖 Tobii | `GazeMouseController` 直接调用 `TobiiAPI`，无设备则无输入 | 他人无法开箱复现（Roadmap 中列了鼠标模拟方案） |
| 场景资源未开源 | 家具场景为第三方资源包 | 需自备场景或使用简化替代 |
| 参数为手工调校 | 驻留时长等参数是固定值 | 不同用户/屏幕/视距下需要重新标定 |
| 无自动化测试 | 交互逻辑靠人工验证 | 改动后回归成本高 |
