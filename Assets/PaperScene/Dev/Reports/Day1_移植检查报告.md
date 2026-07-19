# Day 1 移植检查报告

## 1. 场景对比

| 场景 | GameObject 数量 | MonoBehaviour 数量 | 状态 |
|------|----------------|-------------------|------|
| `Prototype_MeetingRoom.unity` | 36 | 9 | 功能沙盒，不可直接用于正式流程 |
| `test.unity`（复制前） | 2 | 0 | 空场景 |
| `test.unity`（复制后） | 36 | 9 | **已复制 Prototype 全部内容** |
| `Level_1.unity` | 3 | 0 | 空场景 |

## 2. test 场景当前状态（复制后）

- 已从 Prototype 完整复制全部 36 个 GameObject
- 9 个 MonoBehaviour 实例全部保留
- 3 个 HingedDoor（右柜门、左柜门、出口门）
- 1 个 DualWorldControl（Systems）
- 1 个 PaperSurfaceConnection（柜门接缝）
- 1 个 PaperPlaneMover + 1 个 PaperSurfaceTransition（PaperPlayer）
- 1 个 DoorInteractor + 1 个 FirstPersonController3D（Player3d）
- 2 个缺失脚本（Camera3D、DebugLight）

## 3. 场景脚本映射

| GameObject | 脚本 | GUID | 状态 |
|------------|------|------|------|
| RightDoorPivot | HingedDoor | `e3a41b94...` | 正常 |
| LeftDoorPivot | HingedDoor | 同上 | 正常 |
| ExitDoorPivot | HingedDoor | 同上 | 正常 |
| Systems | DualWorldControl | `95d8f4e0...` | 正常 |
| Camera3D | **(缺失脚本)** | `a79441f3...` | **缺失** |
| DebugLight | **(缺失脚本)** | `474bcb49...` | **缺失** |
| PaperConnection_CabinetSeam | PaperSurfaceConnection | `e0035533...` | 正常 |
| PaperPlayer | PaperPlaneMover | `9992e662...` | 正常 |
| PaperPlayer | PaperSurfaceTransition | `f5a11d5d...` | 正常 |
| Player3d | DoorInteractor | `722216c5...` | 正常 |
| Player3d | FirstPersonController3D | `9b2de258...` | 正常 |

## 4. 缺失脚本详情

**Camera3D 缺失脚本 (GUID: `a79441f348de89743a2939f4d699eac1`)**
- 该脚本挂在 Camera3D 上（该相机有 Camera + AudioListener 组件）
- 可能是一个简单的相机控制脚本，当前代码库中无对应 .cs 文件
- 影响：Prototype 场景中该组件会显示 Missing，但 Camera 和 AudioListener 仍正常工作

**DebugLight 缺失脚本 (GUID: `474bcb49853aa07438625e644c072ee6`)**
- 该脚本挂在 DebugLight 上（该对象有 Light 组件）
- 可能是调试用光照控制脚本，当前代码库中无对应 .cs 文件
- 影响：非功能性组件，不影响游戏逻辑

## 5. 代码库中未在 Prototype 场景使用但已存在的脚本

| 脚本 | 用途 |
|------|------|
| WorldLineDrawer | 艺术家绘路（屏幕中心射线） |
| PaperLineResource | 线条资源管理 |
| PaperDrawableSurface | 可绘制表面 |
| PaperLinePlatform | 线段平台 |
| PaperLineDrawer | 纸人绘路（远程仓库新增） |
| PaperGoalUnlockDoor | 纸人目标解锁门 |
| RoomExitTrigger | 房间出口触发器 |

## 6. 结论

- **test 场景已复制 Prototype 全部内容**，36 个 GameObject、9 个脚本实例就位
- **仍有 2 个缺失脚本**（Camera3D、DebugLight），不影响核心玩法，需向主程确认
- **test 场景现在可进行独立试玩**，但需要先确认 Unity 中打开后无其他报错
- **请在 Unity 中打开 test 场景，按 Play 验证**：Tab 切换、E 互动、门开合、纸人移动