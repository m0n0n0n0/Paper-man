# Day 2 实现记录

## 1. 纸人跟随镜头与切换表现

### 脚本：`PaperCameraController.cs`

**位置：** `Assets/PaperScene/Dev/Scripts/PaperCameraController.cs`

**功能：**
- 检测 `PaperPlaneMover.InputEnabled` 变化来感知 Tab 切换（不修改 DualWorldControl）
- 使用 `LateUpdate` 确保在 DualWorldControl 之后执行
- 切换至纸人时：玩家视角旋转对准纸人 → 逐渐放大靠近 → 过渡结束
- 纸人模式下：镜头以固定偏移跟随纸人移动
- 切换回艺术家时：同步 `cameraPitch`（通过反射）避免镜头跳变，重新启用 FPS 控制器

**Inspector 参数：**
| 参数 | 默认值 | 说明 |
|------|--------|------|
| Target Camera | 自动找 Main Camera | 目标相机 |
| Paper Person | 自动找 PaperPlaneMover | 纸人 Transform |
| Paper Mover | 自动找 | PaperPlaneMover 引用 |
| FPS Controller | 自动找 | FirstPersonController3D 引用 |
| Transition Duration | 0.8s | 过渡动画时长 |
| Follow Distance | 2.5 | 纸人模式下镜头与纸人的距离 |
| Follow Smooth Speed | 5 | 跟随时平滑度 |

**待挂载：** 挂到 test 场景中任意 GameObject（如 Systems），所有引用自动查找。

---

## 2. 纸人位置重置

### 脚本：`PaperPersonReset.cs`

**位置：** `Assets/PaperScene/Dev/Scripts/PaperPersonReset.cs`

**功能：**
- 与 WorldLineDrawer 共用 R 键
- 按 R 时：纸人回到初始父节点和初始局部位置
- 如果挂载了 PaperLineResource，同时恢复线条资源

**Inspector 参数：**
| 参数 | 默认值 | 说明 |
|------|--------|------|
| Paper Person | 自动找 | 纸人 Transform |
| Line Resource | 可选 | 线条资源（暂无则不填） |

**待挂载：** 挂到 test 场景中任意 GameObject。

---

## 3. 需要在 Unity 中手动操作

1. 打开 test 场景
2. 将 `PaperCameraController.cs` 挂到 Systems 或新建空 GameObject
3. 将 `PaperPersonReset.cs` 挂到 Systems 或新建空 GameObject
4. 按 Play 测试：
   - Tab 切换到纸人，观察镜头是否旋转并对准纸人、逐渐放大
   - 纸人移动时镜头是否跟随
   - Tab 切回艺术家，镜头是否正常恢复
   - R 键是否重置纸人位置