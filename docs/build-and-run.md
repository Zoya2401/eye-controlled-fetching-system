# 运行说明

## 1. 环境

| 项 | 版本 | 说明 |
|---|---|---|
| 引擎 | **团结引擎 Tuanjie 1.10.2**（基于 Unity 2022.3.62t14） | 用 Unity 2022.3 LTS 打开通常也可，差异主要在国产化适配层 |
| 脚本 | C#（.NET Standard 2.1） | 无第三方包管理器依赖 |
| 眼动设备 | Tobii 4C / Tobii 5 | 需安装 **Tobii Experience** 驱动 |
| 平台 | Windows 10/11 x64 | Tobii 集成 DLL 只提供 x64/x86 |

## 2. 本仓库包含 / 不包含

**包含**
- `unity/Scripts/`：本项目全部自研脚本（19 个）
- `docs/figures/`：架构图、技术路线、渲染图、爆炸图
- `hardware/omni-chassis.stp`：全向底盘 CAD

**不包含**（体积 / 授权原因）
| 资源 | 作用 | 获取方式 |
|---|---|---|
| Tobii Unity SDK | `TobiiAPI` 命名空间 | Tobii 开发者站点（需注册，遵守其 EULA） |
| Flange（`Preliy.Flange`） | 六轴机械臂逆运动学 | 开源（MIT），Unity Package |
| unity_simple_ik | 简易 IK 求解 | 开源 |
| Low Poly Interior 场景包 | 家居仿真场景 | Asset Store（付费/免费视版本） |
| TextMesh Pro | 文本渲染 | Unity 内置包 |
| 机械臂 FBX / Blend | 模型 | 未开源（毕设资产） |

## 3. 最小可运行路径（没有原工程也能跑起来）

```
1. 新建 3D 场景
2. 建 Canvas（Screen Space - Overlay）+ EventSystem
3. 在 Canvas 下建 3 个 Button，加一个空 Image 作为 gazeCursor
4. 新建空物体 "GazeSystem"，挂两个脚本：
   - GazeMouseController
       gazeCursor           ← 拖入空 Image
       cursorSize = 20
       smoothTime = 0.1
       sensitivity = 1.0
   - GazeClickController
       progressIndicator    ← 拖入一个 Image（Image Type = Filled, Fill Method = Radial 360）
       longPressButtons     ← 可选，拖入需要长按的按钮
       dwellTimeForClick = 2.0
5. 运行：注视按钮 → 高亮 → 进度环填充 → 触发 onClick
```

> `GazeClickController` 会自己 `FindObjectOfType<GazeMouseController>()`，两个脚本挂在同一个场景即可。

## 4. 没有眼动仪怎么办

当前版本硬依赖 `TobiiAPI`，无设备时 `IsGazeValid()` 恒为 `false`，交互不会触发。最快的替换方式是把注视点换成鼠标位置——这也是本仓库 Roadmap 里的第一项改进：

```csharp
// GazeMouseController.cs — 临时用鼠标替代眼动，便于无设备复现
Vector2 targetPosition = Input.mousePosition;   // 取代 gazePoint.Screen
// 若想更接近真实眼动，可加一点噪声模拟抖动：
targetPosition += new Vector2(
    Mathf.PerlinNoise(Time.time * 3f, 0f) - 0.5f,
    Mathf.PerlinNoise(0f, Time.time * 3f) - 0.5f) * 24f;
```

改完 `IsGazeValid()` 直接 `return true;` 即可。**注意**：这只是复现手段，真实眼动的抖动与漂移特征和噪声不同，不能用它替代人因测试结论。

## 5. 常见问题

| 现象 | 原因 | 处理 |
|---|---|---|
| 光标不动、控制台提示 "Tobii眼动仪未连接" | 设备未识别或 Tobii 服务未启动 | 打开 Tobii Experience 确认设备在线；换 USB 3.0 口 |
| 光标移动但按钮不响应 | `EventSystem` 缺失，或按钮未挂 `Button` / `IPointerClickHandler` | 场景里必须有 EventSystem；命中判定只认这两类组件 |
| 进度环不动 | `progressIndicator` 未赋值，或 `Image Type` 不是 Filled | 设为 Filled + Radial 360，`fillAmount` 才会生效 |
| 长按按钮一点就触发 | 该按钮没加入 `longPressButtons` 数组 | 加入后会走"预长按 0.5 s → 长按"分支 |
| 屏幕边缘点不中 | 眼动精度在边缘下降 | 属预期行为，设计上靠"热区重排 + 目标加大"缓解 |

## 6. 目录约定

- 脚本文件名基本保留原工程命名（如 `tobiiGazeInteractionController.cs` 内的类名是 `GazeClickController`），以便与原 Unity 工程逐文件对照；类名与文件名的差异见 [`system-architecture.md`](system-architecture.md) 的模块清单。唯一的例外是原文件 `gripp control.cs`（文件名含空格，无法作为 Unity 类文件使用），已重命名为 `GripperController.cs`。
- 所有 `.cs` 已统一转为 UTF-8 编码（原工程部分文件为 GBK，直接上传会在 GitHub 显示乱码）。
