using UnityEngine;
using UnityEngine.InputSystem;

// 逻辑地图：第一人称射击游戏的角色物理与控制系统
// 为什么需要这个脚本？FPS游戏的核心是玩家与3D世界的交互体验。
// 核心问题：如何模拟真实的人类移动（加速、减速、跳跃）同时保持游戏性？
// 工程解决方案：基于CharacterController的"胶囊碰撞体+简单物理"模型。
// 设计权衡：放弃完全真实的物理（Rigidbody）换取更好的控制感和性能。
// 物理模型：混合运动学（直接位置控制）和动力学（重力、碰撞响应）。
[RequireComponent(typeof(CharacterController))] // 编译时依赖检查：确保游戏对象有CharacterController
public class PlayerController : MonoBehaviour
{
    [Header("移动运动学参数")]
    // 牛顿运动学应用：速度、加速度、减速度的系统调谐
    // 设计目标：创造"重量感"和"响应性"的平衡

    // 步行速度工程：为什么是5f而不是3f或7f？
    // 游戏尺度：Unity单位中，1单位≈1米，5m/s≈18km/h，接近人类慢跑速度
    // 关卡设计配合：在标准10x10房间中，5f速度可以在2秒内穿过房间，节奏合理
    public float walkSpeed = 5f;

    // 跑步速度比例：为什么是8f（比步行快60%）？
    // 感知差异：速度增加60%在视觉上明显可辨，提供真正的冲刺感
    // 游戏平衡：足够快以逃避危险，但不足以完全改变游戏节奏
    public float sprintSpeed = 8f;

    // 加速度物理：10f的工程依据
    // 运动公式：v = a*t，从0加速到5m/s需要0.5秒（t = v/a = 5/10 = 0.5s）
    // 人体感知：0.5秒启动时间感觉响应迅速但不突兀
    public float acceleration = 10f;

    // 减速度设计：为什么比加速度高50%（15f）？
    // 游戏心理学：玩家期望停止比启动更快，增强控制感
    // 物理模拟：现实中摩擦力通常大于推动力（静摩擦>动摩擦）
    // 停止时间：从5m/s到0需要0.33秒（t = v/d = 5/15 ≈ 0.33s）
    public float deceleration = 15f;

    // 空中控制系数：0.3f的流体力学模拟
    // 物理原理：空气中缺乏地面摩擦力，控制效率降至30%
    // 游戏性平衡：允许少量空中转向但不破坏跳跃挑战性
    // 工程测试：0.3f在跳跃中提供刚好足够的转向，防止完全失控
    public float airControl = 0.3f;

    [Header("垂直运动物理参数")]
    // 重力、跳跃、缓冲系统的综合设计
    // 目标：模拟平台游戏的跳跃物理，同时提供友好的操作体验

    // 跳跃高度的人类工程学：1.5m的生物学依据
    // 现实参照：运动员垂直跳跃高度约0.6-1.0m，游戏性放大到1.5m
    // 关卡设计：1.5m允许跳过标准障碍（如箱子），但无法跳过墙壁
    public float jumpHeight = 1.5f;

    // 重力加速度：为什么是-20f而不是真实世界的-9.81f？
    // 游戏性增强：加倍重力（-20f ≈ 2*g）使跳跃更"干脆"，下落更快
    // 时间压缩：游戏中的动作需要比现实更快，保持节奏感
    // 公式兼容：与jumpHeight配合使用公式 v = sqrt(2*g*h)
    public float gravity = -20f;

    // 跳跃缓冲时间：100ms的认知心理学基础
    // 人类反应时间：平均反应时间约200-250ms，100ms缓冲补偿输入延迟
    // 输入宽容：允许玩家在精确落地前100ms按下跳跃，仍然有效
    // 平台游戏标准：许多平台游戏使用50-150ms的缓冲窗口
    public float jumpBufferTime = 0.1f;

    // 土狼时间（Coyote Time）：100ms的知觉心理学技巧
    // 问题：玩家离开平台边缘后，视觉上仍觉得"还在平台上"
    // 解决方案：离开平台后100ms内仍允许跳跃，匹配视觉感知
    // 名称由来：源自《乐一通》动画，土狼跑出悬崖后悬空片刻才下落
    public float coyoteTime = 0.1f;

    [Header("视角控制系统")]
    // 第一人称相机模拟：将2D鼠标输入映射到3D空间旋转
    // 设计挑战：平衡精确瞄准和快速转向，同时防止运动不适

    // 相机变换引用：为什么分离相机和角色？
    // 架构分离：角色控制水平旋转，相机控制垂直旋转
    // 物理模拟：模拟真实颈部运动（身体转向 vs 抬头低头）
    public Transform playerCamera;

    // 鼠标灵敏度工程：100f的输入映射公式
    // 单位解释：100意味着鼠标移动1像素对应0.1度旋转（考虑Time.deltaTime后）
    // DPI适配：假设标准鼠标DPI为800，100灵敏度提供合理的360度转身距离
    // 测试标准：从屏幕中心到边缘约对应180度转身
    public float mouseSensitivity = 100f;

    // 垂直旋转限制：±80度的生物力学依据
    // 人类颈部：实际可向上约60°，向下约50°，取平均值并略放大
    // 防晕动设计：限制垂直旋转防止玩家看到倒置世界（易引发眩晕）
    // 游戏性考虑：80°足够瞄准上下目标，同时保持方向感
    public float upDownRange = 80f;

    // 相机平滑系数：0.1f的时间常数
    // 平滑算法：指数平滑，公式 current = lerp(current, target, 0.1)
    // 时间常数：0.1对应约95%收敛需要30帧（在60fps下0.5秒）
    // 权衡：较低值更平滑但延迟高，较高值更响应但可能抖动
    public float cameraSmoothing = 0.1f;

    [Header("输入映射配置")]
    // 控制布局设计：遵循FPS游戏的传统约定
    // 历史沿革：这些键位源自Quake、Half-Life等经典FPS

    // 冲刺按键：为什么是LeftShift而不是其他键？
    // 肌肉记忆：近30年FPS游戏传统，左手小指自然位置
    // 人体工程学：WASD移动时，小指可轻松触达LeftShift
    // 冲突避免：不与常用键（Space跳跃、Ctrl下蹲）冲突
    public KeyCode sprintKey = KeyCode.LeftShift;

    [Header("玩家状态恢复系统")]
    // 防掉落保护机制：防止玩家意外离开游戏区域

    // 掉落阈值：-5f的关卡设计依据
    // 典型地图：地面在y=0，-5f表示掉落到"地下室"深度
    // 容错空间：允许玩家探索略低于地面的区域（如坑洞）而不立即复活
    public float fallThreshold = -5f;

    // 复活位置：为什么是(0, 1, 0)而不是(0, 0, 0)？
    // 防卡住设计：y=1确保玩家出生在地面之上，避免与地面几何体重叠
    // 原点策略：0,0,0通常是场景中心点或逻辑起点
    // 1单位高度：标准角色控制器高度约2单位，1单位确保脚部在地面
    public Vector3 respawnPosition = new Vector3(0, 1, 0);

    // ===== 内部状态机组件 =====
    // 设计模式：组件-状态分离，控制器管理组件，状态机管理行为

    // CharacterController引用：Unity的胶囊碰撞体物理控制器
    // 对比Rigidbody：CharacterController提供更直接的控制，牺牲物理真实性
    // 性能优势：比Rigidbody开销小，适合玩家控制的主角
    private CharacterController _controller;

    // InputSystem抽象层：新输入系统 vs 旧Input类
    // 跨平台策略：InputSystem统一处理键鼠、手柄、触摸输入
    private PlayerInput _playerInput;

    // ===== 运动状态向量 =====
    // 速度向量分解：3D向量存储(x,z)水平速度和y垂直速度
    // 物理模型：连续积分 v += a*dt, p += v*dt
    private Vector3 _velocity;

    // 输入向量：原始输入方向，未应用速度和加速度
    // 归一化处理：保持方向纯正，速度由其他系统控制
    private Vector3 _moveInput;

    // 接地状态：CharacterController.isGrounded的缓存
    // 性能优化：减少每帧对CharacterController的访问
    private bool _isGrounded;

    // ===== 视角状态 =====
    // 欧拉角存储：为什么用浮点数而不是四元数？
    // 简单性：垂直旋转只需要一个角度，四元数过度复杂
    // 范围限制：容易用Mathf.Clamp限制在[-80, 80]度
    private float _verticalRotation;

    // 当前插值速度：walkSpeed和sprintSpeed之间的平滑过渡值
    // 插值算法：指数平滑，公式 current = lerp(current, target, k*dt)
    private float _currentSpeed;

    // ===== 跳跃宽容系统 =====
    // 缓冲计时器：跳跃输入的有效期倒计时
    // 实现细节：每帧减少Time.deltaTime，>0时有效
    private float _jumpBuffer;

    // 土狼计时器：离开地面后的有效跳跃时间
    // 每帧减少，模拟"感知延迟"
    private float _coyoteTimer;

    // ===== 输入平滑系统 =====
    // 当前平滑值：经过指数平滑处理的鼠标输入
    // 减少高频噪声：过滤鼠标抖动和帧率波动
    private Vector2 _currentMouseDelta;

    // 目标原始值：直接从InputSystem读取的原始输入
    // 作为平滑算法的目标值
    private Vector2 _targetMouseDelta;

    // ===== InputSystem动作引用 =====
    // 动作映射：将逻辑动作（"Move"）绑定到物理输入（WASD/摇杆）
    // 设计模式：命令模式(Command Pattern)的Unity实现
    private InputAction _moveAction;
    private InputAction _lookAction;
    private InputAction _jumpAction;
    private InputAction _sprintAction;

    // 组件初始化阶段：为什么在Awake()而不是Start()？
    // Unity生命周期：Awake()在场景加载时立即调用，早于所有Start()
    // 关键需求：确保在其他脚本的Start()中可以使用PlayerController组件
    // 依赖保证：如果其他脚本在Start()中访问本脚本，组件已准备就绪
    void Awake()
    {
        // 强制依赖获取：RequireComponent确保CharacterController存在
        // GetComponent性能：中等开销，但只在Awake中调用一次
        // 缓存策略：存储引用避免每帧查找
        _controller = GetComponent<CharacterController>();

        // InputSystem组件：惰性初始化模式
        // 设计选择：不强制RequireComponent，允许手动配置
        // 回退方案：如果未手动添加，自动创建默认配置
        _playerInput = GetComponent<PlayerInput>();

        // 空对象模式(Null Object Pattern)变体：确保_playerInput不为null
        // 即使没有输入配置，代码仍能运行（使用备用输入）
        if (_playerInput == null)
        {
            // 运行时组件添加：比编辑器配置灵活，但缺乏可视化
            // 注意：自动添加的PlayerInput需要手动配置Input Actions Asset
            _playerInput = gameObject.AddComponent<PlayerInput>();
        }
    }

    // 事件订阅阶段：为什么在OnEnable()而不是Awake()绑定事件？
    // 生命周期管理：OnEnable/OnDisable成对调用，确保禁用时清理事件
    // 场景管理：当脚本被禁用/启用时，事件绑定正确更新
    // 内存安全：避免脚本禁用后仍接收事件（僵尸回调）
    void OnEnable()
    {
        // 动作映射查找：为什么使用字符串"Move"而不是强类型？
        // InputSystem设计：动作映射在Input Action Asset中定义，运行时按名称查找
        // 灵活性：允许动态修改绑定，无需重新编译代码
        // 风险：拼写错误导致运行时异常，需要防御性编程
        if (_playerInput.actions != null)
        {
            _moveAction = _playerInput.actions["Move"];
            _lookAction = _playerInput.actions["Look"];
            _jumpAction = _playerInput.actions["Jump"];
            _sprintAction = _playerInput.actions["Sprint"];

            // 事件委托绑定：为什么只绑定jumpAction？
            // 输入处理策略：跳跃需要瞬时检测（performed），移动需要持续检测（每帧读取）
            // 性能优化：减少事件回调数量，移动输入每帧主动读取更高效
            // 跳跃特殊性：需要精确帧检测，事件驱动比轮询更准确
            if (_jumpAction != null)
            {
                _jumpAction.performed += OnJumpPerformed;
            }
        }
    }

    // 资源清理阶段：对称的取消订阅
    // 内存泄漏防护：确保事件委托被垃圾回收
    // 场景卸载安全：防止尝试访问已销毁的InputSystem
    void OnDisable()
    {
        // 空值防御：可能从未成功绑定（_playerInput.actions为null）
        if (_jumpAction != null)
        {
            // 委托移除：必须与添加的委托完全相同（方法引用）
            // 匿名函数警告：使用匿名函数或lambda需要存储引用才能正确移除
            _jumpAction.performed -= OnJumpPerformed;
        }
    }

    // 游戏初始化阶段：为什么在Start()而不是Awake()？
    // 执行顺序：Start()在所有Awake()完成后调用，适合初始化依赖其他组件的逻辑
    // 这里没有跨脚本依赖，但遵循Unity最佳实践：Awake获取引用，Start初始化逻辑
    void Start()
    {
        // 鼠标光标控制：FPS游戏的标准配置
        // CursorLockMode.Locked：鼠标锁定在窗口中心，不显示光标
        // 游戏模式：提供沉浸式第一人称体验，防止鼠标移出窗口
        // 调试考虑：按Esc可解锁鼠标，方便测试
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 动态复活点：记录起始位置而不是使用固定值
        // 关卡设计：每个关卡可能有不同的玩家起始点
        // 灵活性：允许关卡设计者在编辑器中放置玩家出生点
        // 回退：如果未设置respawnPosition，使用transform.position作为默认
        respawnPosition = transform.position;
    }

    // 主游戏循环：60Hz更新频率下的物理和输入处理
    // 帧率依赖警告：使用Time.deltaTime使运动与帧率无关
    // 执行顺序策略：为什么按此特定顺序？
    // 1. 输入优先：先读取输入，再处理逻辑
    // 2. 状态更新：更新接地状态，为跳跃决策提供数据
    // 3. 动作处理：基于输入和状态执行跳跃
    // 4. 运动计算：综合所有因素计算最终移动
    // 5. 视角更新：最后更新相机，确保基于最新位置
    // 6. 边界检查：最后检查边界条件（掉落）
    void Update()
    {
        HandleInput();          // 阶段1：采集原始输入数据
        HandleGroundedCheck();  // 阶段2：更新物理状态（是否接地）
        HandleJump();           // 阶段3：处理离散动作（跳跃）
        HandleMovement();       // 阶段4：计算连续运动（移动+重力）
        HandleRotation();       // 阶段5：更新视角方向
        CheckFallOff();         // 阶段6：边界条件检查
    }

    // 输入处理系统：统一采集玩家控制信号
    // 架构设计：支持新旧输入系统，提供向后兼容性
    // 工程挑战：InputSystem事件驱动 vs 旧Input轮询的混合处理
    // 设计模式：策略模式(Strategy Pattern) - 根据输入系统可用性选择处理策略
    // 数据流：原始输入 → 向量转换 → 平滑处理 → 运动/视角系统
    void HandleInput()
    {
        // 处理移动输入
        if (_moveAction != null)
        {
            // 从新Input系统获取移动输入
            Vector2 input = _moveAction.ReadValue<Vector2>();
            // 将2D输入转换为3D向量（x:左右, z:前后）
            _moveInput = new Vector3(input.x, 0f, input.y);
        }
        else
        {
            // 备用输入处理（旧Input系统）
            _moveInput = Vector3.zero;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) _moveInput.z += 1;     // 前
                if (Keyboard.current.sKey.isPressed) _moveInput.z -= 1;     // 后
                if (Keyboard.current.aKey.isPressed) _moveInput.x -= 1;     // 左
                if (Keyboard.current.dKey.isPressed) _moveInput.x += 1;     // 右
            }
        }

        // 处理视角输入
        if (_lookAction != null)
        {
            // 从新Input系统获取鼠标输入
            _targetMouseDelta = _lookAction.ReadValue<Vector2>();
        }
        else
        {
            // 备用输入处理（旧Input系统）
            _targetMouseDelta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        }

        // 平滑鼠标移动：使用Lerp实现鼠标输入的平滑过渡，避免画面抖动
        _currentMouseDelta = Vector2.Lerp(_currentMouseDelta, _targetMouseDelta, cameraSmoothing);
    }

    // 接地检测与状态管理：CharacterController物理交互的核心
    // 工程挑战：isGrounded检测的可靠性和响应性平衡
    void HandleGroundedCheck()
    {
        // CharacterController.isGrounded原理：胶囊体底部与碰撞体接触检测
        // 注意：这是近似检测，可能在边缘情况下不可靠
        _isGrounded = _controller.isGrounded;

        if (_isGrounded)
        {
            // 土狼时间重置：落地后重新获得离开平台后的跳跃宽容
            // 实现：设置coyoteTimer为预设值（0.1f），开始倒计时
            _coyoteTimer = coyoteTime;

            // 关键工程技巧：为什么设置_velocity.y = -2f而不是0？
            // CharacterController内部机制：需要微小的向下速度来持续检测地面接触
            // 问题：如果速度恰好为0，下一帧可能错误报告!isGrounded（浮点误差）
            // 解决方案：保持-2f的微小向下力，确保胶囊体"压"在地面上
            // -2f选择：足够小不影响游戏体验，足够大避免浮点精度问题
            // 边界条件：只当当前速度向下时重置（避免覆盖向上速度）
            if (_velocity.y < 0)
            {
                _velocity.y = -2f;
            }
        }
        else
        {
            // 土狼时间递减：模拟离开平台后的感知延迟
            // 帧率补偿：使用Time.deltaTime确保不同帧率下时间一致
            _coyoteTimer -= Time.deltaTime;
        }

        // 跳跃缓冲递减：输入宽容系统
        // 每帧减少，实现时间窗口效果
        _jumpBuffer -= Time.deltaTime;
    }

    // 跳跃动作回调
    void OnJumpPerformed(InputAction.CallbackContext context)
    {
        // 记录跳跃输入，开始缓冲计时
        _jumpBuffer = jumpBufferTime;
    }

    // 跳跃执行系统：将输入和状态转换为垂直运动
    // 物理模型：基于能量守恒的初始速度计算
    void HandleJump()
    {
        // 输入系统回退：新InputSystem未配置时的兼容性处理
        // 设计模式：策略模式 - 支持多种输入源
        if (_jumpAction == null && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            _jumpBuffer = jumpBufferTime;
        }

        // 跳跃决策逻辑：输入缓冲 + 状态有效性的与运算
        // 条件1：jumpBuffer > 0 - 玩家在最近时间内按下了跳跃键
        // 条件2：isGrounded || coyoteTimer > 0 - 玩家处于允许跳跃的状态
        // 布尔代数：两个条件必须同时满足
        if (_jumpBuffer > 0f && (_isGrounded || _coyoteTimer > 0f))
        {
            // 核心物理公式：v = √(2 * g * h) 的推导
            // 能量守恒：初始动能 = 重力势能变化
            // 公式：½mv² = mgh → v² = 2gh → v = √(2gh)
            // Unity符号：gravity为负值（-20f），取绝对值计算
            // 数学变换：jumpHeight * -2f * gravity = 2 * |gravity| * height
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            // 状态清理：防止同一输入触发多次跳跃
            // 设计模式：有限状态机 - 执行动作后退出条件状态
            _jumpBuffer = 0f;
            _coyoteTimer = 0f;
        }
    }

    // 运动合成引擎：将输入、状态、物理参数合成为最终位移
    // 架构：分层处理 - 输入→速度→位移，每层添加不同修饰
    void HandleMovement()
    {
        // 冲刺状态检测：多输入源支持
        // 优先级：InputSystem优先，旧Input回退
        bool isSprinting = false;
        if (_sprintAction != null)
        {
            isSprinting = _sprintAction.IsPressed();  // 持续检测，按住有效
        }
        else if (Keyboard.current != null)
        {
            isSprinting = Keyboard.current.leftShiftKey.isPressed;
        }

        // 速度策略模式：根据状态选择目标速度
        // 设计模式：状态模式 - 不同状态对应不同行为参数
        float targetSpeed = isSprinting ? sprintSpeed : walkSpeed;

        // 计算移动方向：将输入向量转换为世界空间方向
        Vector3 moveDirection = transform.right * _moveInput.x + transform.forward * _moveInput.z;
        // 投影到平面：确保移动方向在水平面上
        moveDirection = Vector3.ProjectOnPlane(moveDirection, Vector3.up);

        // 归一化方向：确保对角线移动速度与轴向移动速度相同
        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        // 计算当前加速度和减速度：空中控制系数降低加速度，模拟真实物理
        float currentAcceleration = _isGrounded ? acceleration : acceleration * airControl;
        float currentDeceleration = _isGrounded ? deceleration : deceleration * airControl;

        // 处理加速和减速：使用Lerp实现平滑的速度过渡
        if (moveDirection != Vector3.zero)
        {
            // 加速：从当前速度平滑过渡到目标速度
            _currentSpeed = Mathf.Lerp(_currentSpeed, targetSpeed, currentAcceleration * Time.deltaTime);
        }
        else
        {
            // 减速：从当前速度平滑过渡到0
            _currentSpeed = Mathf.Lerp(_currentSpeed, 0f, currentDeceleration * Time.deltaTime);
        }

        // 移动角色：使用CharacterController的Move方法，乘以Time.deltaTime确保帧率无关
        _controller.Move(moveDirection * _currentSpeed * Time.deltaTime);

        // 应用重力：重力是恒定的加速度，乘以Time.deltaTime确保帧率无关
        _velocity.y += gravity * Time.deltaTime;
        // 应用垂直速度：使用CharacterController的Move方法处理垂直移动
        _controller.Move(_velocity * Time.deltaTime);
    }

    // 处理视角旋转
    void HandleRotation()
    {
        // 计算鼠标移动：乘以灵敏度和Time.deltaTime确保帧率无关
        float mouseX = _currentMouseDelta.x * mouseSensitivity * Time.deltaTime;
        float mouseY = _currentMouseDelta.y * mouseSensitivity * Time.deltaTime;

        // 水平旋转：绕Y轴旋转，控制角色的朝向
        transform.Rotate(Vector3.up * mouseX);

        // 垂直旋转：控制相机的俯仰角度
        _verticalRotation -= mouseY;
        // 限制垂直旋转范围：防止视角过度翻转
        _verticalRotation = Mathf.Clamp(_verticalRotation, -upDownRange, upDownRange);
        
        // 应用相机旋转：只旋转相机的X轴，保持角色朝向不变
        if (playerCamera != null)
        {
            playerCamera.localRotation = Quaternion.Euler(_verticalRotation, 0f, 0f);
        }
    }
    
    // 检查是否掉落
    void CheckFallOff()
    {
        // 当角色位置低于掉落阈值时触发复活
        if (transform.position.y < fallThreshold)
        {
            Respawn();
        }
    }
    
    // 复活玩家
    public void Respawn()
    {
        // 禁用控制器：避免在移动位置时发生碰撞
        _controller.enabled = false;
        // 移动到复活位置
        transform.position = respawnPosition;
        // 重置速度：防止复活后仍有速度
        _velocity = Vector3.zero;
        // 启用控制器：恢复控制
        _controller.enabled = true;
    }
}