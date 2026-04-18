using UnityEngine;
using UnityEngine.InputSystem;

// 玩家控制器 - 负责玩家的移动、跳跃和视角控制
// 核心逻辑：基于CharacterController的物理模拟，实现平滑的移动和跳跃
[RequireComponent(typeof(CharacterController))] // 要求组件：CharacterController
public class PlayerController : MonoBehaviour
{
    [Header("移动设置")]
    public float walkSpeed = 5f;     // 步行速度：5f是平衡移动流畅度和游戏节奏的经验值
    public float sprintSpeed = 8f;   // 跑步速度：比步行速度高60%，提供明显的速度差异
    public float acceleration = 10f; // 加速度：10f确保从静止到最大速度的过渡时间约为0.5秒，符合人体反应速度
    public float deceleration = 15f; // 减速度：比加速度高50%，使停止更迅速，增强控制感
    public float airControl = 0.3f;  // 空中控制系数：0.3f模拟空中摩擦力，使空中移动更真实

    [Header("跳跃设置")]
    public float jumpHeight = 1.5f;      // 跳跃高度：1.5f是模拟真实人类跳跃能力的合理值
    public float gravity = -20f;         // 重力：-20f提供足够的下落速度，使跳跃感觉更真实
    public float jumpBufferTime = 0.1f;  // 跳跃缓冲时间：0.1f允许玩家在离开地面前提前输入跳跃，增强操作手感
    public float coyoteTime = 0.1f;      // Coyote时间：0.1f允许玩家在离开地面后短暂时间内仍可跳跃，模拟真实跳跃的容错

    [Header("视角设置")]
    public Transform playerCamera;      // 玩家相机：用于视角旋转
    public float mouseSensitivity = 100f; // 鼠标灵敏度：100f是兼顾精准度和操作速度的平衡值
    public float upDownRange = 80f;      // 视角上下范围：80度防止视角过度翻转，避免晕动症
    public float cameraSmoothing = 0.1f; // 相机平滑度：0.1f提供平滑的视角过渡，减少画面抖动

    [Header("跑步设置")]
    public KeyCode sprintKey = KeyCode.LeftShift; // 跑步键：使用左Shift符合玩家习惯
    
    [Header("复活设置")]
    public float fallThreshold = -5f;              // 掉落阈值：-5f确保玩家在明显掉落时才触发复活
    public Vector3 respawnPosition = new Vector3(0, 1, 0); // 复活位置：默认在原点上方1单位，避免与地面重叠

    private CharacterController _controller; // 角色控制器：Unity内置的物理控制器，处理碰撞和移动
    private PlayerInput _playerInput;       // 输入系统：处理玩家输入
    
    private Vector3 _velocity;            // 速度向量：存储当前移动速度
    private Vector3 _moveInput;           // 移动输入：存储玩家输入的移动方向
    private bool _isGrounded;             // 是否接地：用于跳跃检测
    private float _verticalRotation;      // 垂直旋转：存储相机的垂直旋转角度
    private float _currentSpeed;          // 当前速度：用于平滑加速和减速
    private float _jumpBuffer;            // 跳跃缓冲：存储跳跃输入的缓冲时间
    private float _coyoteTimer;           // Coyote计时器：存储离开地面后的剩余跳跃时间
    private Vector2 _currentMouseDelta;   // 当前鼠标移动：用于平滑鼠标输入
    private Vector2 _targetMouseDelta;    // 目标鼠标移动：存储原始鼠标输入

    private InputAction _moveAction;    // 移动动作：新Input系统的移动输入
    private InputAction _lookAction;    // 视角动作：新Input系统的视角输入
    private InputAction _jumpAction;    // 跳跃动作：新Input系统的跳跃输入
    private InputAction _sprintAction;  // 跑步动作：新Input系统的跑步输入

    // 游戏启动时调用
    void Awake()
    {
        // 获取CharacterController组件
        _controller = GetComponent<CharacterController>();
        // 获取或添加PlayerInput组件
        _playerInput = GetComponent<PlayerInput>();
        
        if (_playerInput == null)
        {
            _playerInput = gameObject.AddComponent<PlayerInput>();
        }
    }

    // 脚本启用时调用
    void OnEnable()
    {
        // 绑定输入动作
        if (_playerInput.actions != null)
        {
            _moveAction = _playerInput.actions["Move"];
            _lookAction = _playerInput.actions["Look"];
            _jumpAction = _playerInput.actions["Jump"];
            _sprintAction = _playerInput.actions["Sprint"];

            // 绑定跳跃动作回调
            _jumpAction.performed += OnJumpPerformed;
        }
    }

    // 脚本禁用时调用
    void OnDisable()
    {
        // 移除跳跃动作回调
        if (_jumpAction != null)
        {
            _jumpAction.performed -= OnJumpPerformed;
        }
    }

    // 游戏开始时调用
    void Start()
    {
        // 锁定鼠标
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // 记录初始位置作为复活点
        respawnPosition = transform.position;
    }

    // 每帧调用
    void Update()
    {
        // 处理输入
        HandleInput();
        // 检查是否接地
        HandleGroundedCheck();
        // 处理跳跃
        HandleJump();
        // 处理移动
        HandleMovement();
        // 处理视角旋转
        HandleRotation();
        // 检查是否掉落
        CheckFallOff();
    }

    // 处理输入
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

    // 检查是否接地
    void HandleGroundedCheck()
    {
        // 获取CharacterController的接地状态
        _isGrounded = _controller.isGrounded;

        if (_isGrounded)
        {
            // 重置coyote计时器：当接地时，允许玩家在离开地面后仍有短暂时间跳跃
            _coyoteTimer = coyoteTime;
            // 重置垂直速度：设置为-2f而不是0，以保持角色对地面的轻微压力，确保isGrounded检测更稳定
            if (_velocity.y < 0)
            {
                _velocity.y = -2f;
            }
        }
        else
        {
            // 减少coyote计时器：离开地面后，倒计时直到无法跳跃
            _coyoteTimer -= Time.deltaTime;
        }

        // 减少跳跃缓冲：倒计时直到跳跃输入失效
        _jumpBuffer -= Time.deltaTime;
    }

    // 跳跃动作回调
    void OnJumpPerformed(InputAction.CallbackContext context)
    {
        // 记录跳跃输入，开始缓冲计时
        _jumpBuffer = jumpBufferTime;
    }

    // 处理跳跃
    void HandleJump()
    {
        // 备用跳跃输入（旧Input系统）
        if (_jumpAction == null && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            _jumpBuffer = jumpBufferTime;
        }

        // 跳跃逻辑：当有跳跃缓冲且（接地或在coyote时间内）时执行跳跃
        if (_jumpBuffer > 0f && (_isGrounded || _coyoteTimer > 0f))
        {
            // 计算跳跃速度：使用物理公式 v = sqrt(2 * g * h)，其中g是重力的绝对值，h是跳跃高度
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            // 重置缓冲和计时器：防止连续跳跃
            _jumpBuffer = 0f;
            _coyoteTimer = 0f;
        }
    }

    // 处理移动
    void HandleMovement()
    {
        // 检查是否跑步
        bool isSprinting = false;
        if (_sprintAction != null)
        {
            isSprinting = _sprintAction.IsPressed();
        }
        else if (Keyboard.current != null)
        {
            isSprinting = Keyboard.current.leftShiftKey.isPressed;
        }

        // 计算目标速度：根据是否跑步选择不同的速度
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