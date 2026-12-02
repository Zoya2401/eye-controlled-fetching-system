<div align="center">

<img src="docs/figures/hero.jpg" alt="Eye-controlled mobile fetching system — scene render" width="100%">

# 眼控移动取物系统

**Eye-Controlled Mobile Fetching System**

用视线完成「移动 → 抓取 → 放置」的完整闭环<br>
*A gaze-driven mobile manipulator for people with severe motor impairment*

![Unity](https://img.shields.io/badge/Unity-2022.3-000?logo=unity&logoColor=white)
![Tuanjie](https://img.shields.io/badge/Tuanjie-1.10.2-1a6ee0)
![Language](https://img.shields.io/badge/C%23-100%25-239120?logo=csharp&logoColor=white)
![Gaze](https://img.shields.io/badge/Input-Tobii%204C%20%2F%205-2f5597)
![License](https://img.shields.io/badge/Code-MIT-green)
![Docs](https://img.shields.io/badge/Docs%20%26%20Images-CC%20BY--NC%204.0-lightgrey)

[交互设计](docs/interaction-design.md) · [系统架构](docs/system-architecture.md) · [用户研究](docs/user-research.md) · [运行说明](docs/build-and-run.md)

</div>

---

## 这是什么 / What it is

对全身运动功能障碍人群（如 ALS）来说，移动和取物是两件必须求助别人的事：手不能动，摇杆按不了，语音在嘈杂环境里不可靠，而**视线是他们唯一还有带宽的通道**。

这个项目把三件事接成一个闭环：**眼动输入（Tobii）→ 全向移动底盘 → 六轴机械臂抓取**。用户只需要"看"，系统负责"走过去、抓起来、放好"。

> 本科毕业设计 · 中国农业大学 工业设计 · 2026.06 · **校级优秀毕业设计**
> 作者：陈卓雅（Chen Zhuoya）· 指导教师：柳沙

<table>
<tr><td width="22%"><b>输入</b></td><td>Tobii 4C / 5 眼动仪（注视点）+ 单键（空格）兜底</td></tr>
<tr><td><b>载具</b></td><td>三轮全向底盘（可横移、原地旋转）+ 电动升降柱</td></tr>
<tr><td><b>执行</b></td><td>六轴机械臂 + 二指夹爪，Unity 内以 IK 驱动</td></tr>
<tr><td><b>交互</b></td><td>注视悬停 → 驻留确认 → 抓取/放置/归位（协程串起的状态流）</td></tr>
<tr><td><b>验证</b></td><td>Unity 仿真环境中的任务测试与两轮交互迭代</td></tr>
</table>

## 演示 / Demo

<div align="center">
<img src="media/demo-gaze-interaction.gif" alt="Gaze interaction demo — dwell confirmation, progress ring, camera control" width="720">
</div>

上图：视线落在「重置视角」按钮上 → 按钮高亮并出现进度环 → 驻留完成即触发。右下角为使用者与设备的实拍画面。

完整演示（95 秒，含 CG 场景片与眼控操作实录）：**`TODO: 放 B 站/YouTube 链接`**

## 界面 / Interface

<div align="center">
<img src="docs/figures/gaze-highlight.png" alt="Gaze hover triggers a highlight outline on the target book" width="640">
<br><sub>视线悬浮在书本上即触发高亮描边；驻留确认后才进入抓取</sub>
</div>

## 实物原型 / Physical prototype

<div align="center">
<img src="docs/figures/physical-prototype.jpg" alt="Physical prototype — wheeled base with ultrasonic ranging, servo and control board" width="560">
<br><sub>底盘实物：轮组驱动 + 超声波测距 + 舵机 + 主控板，用于验证移动与避障逻辑</sub>
</div>

---

## 交互设计：把「看」变成「选」

视线天生是**看**的器官，不是**点**的器官——它会跳、会漂、看不清屏幕边缘。所以这个项目真正的设计问题不是"怎么用眼睛控制"，而是：

> **怎么区分「我在看」和「我要选」？**

设计落在三段式框架上（详见 [docs/interaction-design.md](docs/interaction-design.md)）：

```
感知 ── 悬停高亮（进入目标即反馈，让用户知道"眼睛被识别到了"）
  │
决策 ── 驻留确认（dwell）+ 进度环 + 颜色渐变（白 → 黄 → 红）
  │        长按类按钮：预长按 0.5s（放大 1.05×）→ 持续长按
  ▼
动作 ── 分段控制：方向（前进/后退/左/右）/ 速度 / 时间 + 相机视角模式
         关键动作二次确认；单键可随时兜底接管
```

**关键参数（可在 Inspector 调整）**

| 参数 | 默认值 | 为什么是这个值 |
|---|---|---|
| `dwellTimeForClick` | **2.0 s** | 低于此值，头部微动会造成误触发 |
| `dwellTimeBeforeLongPress` | 0.5 s | 区分"点一下"与"要按住"，给用户心理准备 |
| `preLongPressScale` | 1.05× | 预长按的放大提示，比文字提示更早被察觉 |
| `manualClickKey` | Space | 有手部残余功能的用户可接管 |
| 进度指示 | `Image.fillAmount` | 连续的环比分段跳变更能表达"还剩多久" |

> ⚠️ **待核对**：作品集与简历中曾写「驻留 800ms」，但代码默认值为 2.0 s。以哪个为准请以实际调参值为准，公开前请统一（见 [docs/interaction-design.md](docs/interaction-design.md) 末尾的 TODO）。

## 系统架构

<div align="center">
<img src="docs/figures/architecture.png" alt="System architecture" width="620">
</div>

```
Tobii SDK ──gaze point──▶ GazeMouseController ──▶ GazeClickController
                                    │                     │
                                    │        EventSystem.RaycastAll 命中 UI
                                    │                     │
                                    │            驻留计时 / 进度环 / 长按
                                    ▼                     ▼
                            CameraControlMode      InteractionManager
                                                        │
                                              ┌─────────┴──────────┐
                                              ▼                    ▼
                                     RobotGraspController     UISoundPlayer
                                     （IK 协程：抓取 / 放置 / 归位）  HoverHighlight / Outline
                                              │
                                        GripperController
```

模块职责与协程序列见 [docs/system-architecture.md](docs/system-architecture.md)，代码在 [`unity/Scripts/`](unity/Scripts/)。

## 实物与结构

<table>
<tr>
<td><img src="docs/figures/render-main.png" width="330"><br><sub>整机渲染</sub></td>
<td><img src="docs/figures/exploded-view.png" width="330"><br><sub>爆炸视图</sub></td>
<td><img src="docs/figures/render-iso.png" width="330"><br><sub>轴测</sub></td>
</tr>
<tr>
<td><img src="docs/figures/chassis-structure.png" width="330"><br><sub>三轮全向底盘</sub></td>
<td><img src="docs/figures/render-front.png" width="330"><br><sub>前视</sub></td>
<td><img src="docs/figures/render-side.png" width="330"><br><sub>侧视</sub></td>
</tr>
</table>

<img src="docs/figures/joint-modules.png" alt="Joint modules" width="100%">
<sub>关节模组：升降柱 / 肩 / 肘 / 腕 的模块化选型</sub>

底盘 CAD 见 [`hardware/omni-chassis.stp`](hardware/omni-chassis.stp)（STEP，可导入 SolidWorks / Rhino / Fusion 360），运动简图见 <img src="docs/figures/chassis-schematic.png" height="18" alt="chassis schematic"> [`docs/figures/chassis-schematic.png`](docs/figures/chassis-schematic.png)。

## 仓库结构

```
.
├── docs/
│   ├── interaction-design.md     交互设计与参数依据
│   ├── system-architecture.md    模块划分、数据流、协程序列
│   ├── user-research.md          目标人群、痛点、设计机会
│   ├── build-and-run.md          环境与第三方依赖
│   └── figures/                  架构图、技术路线、渲染、爆炸图
├── unity/Scripts/                Unity C# 脚本（19 个）
├── hardware/omni-chassis.stp     全向底盘 CAD
└── media/                        演示 GIF 与封面帧
```

## 关于第三方资源

本仓库**只开源我自己写的部分**：交互脚本、设计文档、结构渲染与底盘 CAD。
场景资源、第三方插件未包含（体积与授权原因），补齐方式见 [docs/build-and-run.md](docs/build-and-run.md)：

- **Tobii Unity SDK**（眼动数据，需自备 Tobii 设备与 SDK 授权）
- **Flange**（机械臂逆运动学，MIT）
- **unity_simple_ik**（IK 求解）
- Low Poly Interior 场景包、TextMesh Pro

## Roadmap

- [ ] 补入用户测试数据表（被试数、完成率、误触率、耗时）
- [ ] 提供不依赖 Tobii 设备的**鼠标模拟注视**模式，便于他人复现交互
- [ ] 把驻留/长按/反馈抽成可复用组件（独立于本项目的 UI）
- [ ] 录制 3 分钟技术讲解视频

## 引用 / Citation

```bibtex
@misc{chen2026gazefetch,
  title  = {Eye-Controlled Mobile Fetching System},
  author = {Chen, Zhuoya},
  year   = {2026},
  note   = {Undergraduate thesis, China Agricultural University},
  url    = {https://github.com/Zoya2401/eye-controlled-fetching-system}
}
```

## License

- 代码（`unity/Scripts/`）：[MIT](LICENSE)
- 文档与图像（`docs/`, `media/`）：[CC BY-NC 4.0](LICENSE-docs) — 可自由用于学习与教学，禁止商用

---

<div align="center"><sub>如果这个项目对你有帮助，欢迎点一个 ⭐</sub></div>
