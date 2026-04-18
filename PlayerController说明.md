# PlayerController 代码说明

## 整体架构
代码采用模块化设计，每帧 Update() 按顺序执行 5 个步骤：

```
Update() 
  ↓
HandleInput() - 读取输入
  ↓
HandleGroundedCheck() - 检查是否在地面
  ↓
HandleJump() - 处理跳跃
  ↓
HandleMovement() - 处理移动
  ↓
HandleRotation() - 处理视角
```

---

## 参数说明

### 移动设置
- **walkSpeed** - 走路速度（默认 5）
- **sprintSpeed** - 跑步速度（默认 8），按住 Left Shift 触发
- **acceleration** - 加速度，越大启动越快
- **deceleration** - 减速度，越大停下越快
- **airControl** - 空中控制（0-1），越大空中越容易改变方向

### 跳跃设置
- **jumpHeight** - 跳跃高度
- **gravity** - 重力（负数），绝对值越大下落越快
- **jumpBufferTime** - 跳跃缓冲时间（秒），提前按跳跃键落地会自动跳
- **coyoteTime** - 土狼时间（秒），跳下平台后短暂时间还能跳

### 视角设置
- **playerCamera** - 拖入摄像机对象
- **mouseSensitivity** - 鼠标灵敏度
- **upDownRange** - 上下视角限制角度
- **cameraSmoothing** - 视角平滑度，0-1 之间，越大越平滑

---

## 核心逻辑

### 1. HandleInput() - 输入处理
读取键盘（WASD）和鼠标输入，支持 New Input System 和传统方式两种输入。

### 2. HandleGroundedCheck() - 地面检测
- 检查是否在地面
- 更新土狼时间（coyoteTimer）
- 更新跳跃缓冲时间（jumpBuffer）

### 3. HandleJump() - 跳跃逻辑
- 只要在地面或土狼时间内，且跳跃缓冲时间没到，就可以跳
- 物理公式计算跳跃初速度

### 4. HandleMovement() - 移动逻辑
- 根据是否按 Shift 选择走路/跑步速度
- 根据输入计算移动方向
- 用加速度/减速度平滑过渡速度
- 应用重力

### 5. HandleRotation() - 视角逻辑
- 鼠标左右移动 → 玩家身体左右转
- 鼠标上下移动 → 摄像机上下转（有限制）

---

## 学习建议

1. **先玩起来** - 在 Unity 里测试，感受不同参数的影响
2. **改参数** - 试着改改 walkSpeed、gravity 这些，看看效果
3. **读函数** - 一次只看一个函数，搞懂它做了什么
4. **不求甚解** - 复杂的 API（比如 Mathf.Lerp）先用着，以后再深究

谢谢喵1
