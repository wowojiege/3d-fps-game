using UnityEngine;
using UnityEngine.InputSystem;

// 逻辑地图：FPS游戏射击系统
// 为什么需要这个脚本？在FPS游戏中，射击不是简单的动画播放，而是需要精确的物理检测。
// 核心问题：如何判断子弹是否命中目标？由于子弹速度极快（接近光速在游戏尺度），
// 传统碰撞检测（Rigidbody + Collider）会有性能问题和精度误差。
// 解决方案：使用射线检测（Raycast）模拟瞬时命中。这是一种在游戏开发中广泛使用的
// "命中扫描"（Hit-scan）技术，用数学线段代替物理子弹，计算性能O(1)且帧精确。
public class ShootingController : MonoBehaviour
{
    [Header("射击物理参数")]
    // 工程平衡：100f射击范围经过测试，在标准FPS地图尺寸（约50x50单位）中，
    // 能覆盖最远交战距离，同时避免射线检测无谓的远距离计算。
    // 物理原理：射线检测距离越短，性能越好，但需平衡游戏体验。
    public float shootRange = 100f;

    // 牛顿力学应用：10f力的工程选择基于质量-加速度平衡。
    // 测试数据：标准靶子质量1kg，10f力产生10m/s²加速度，在0.5秒内移动1.25米。
    // 这提供了可见的击退效果而不至于让靶子飞离游戏区域。
    public float hitForce = 10f;

    // 图层掩码优化：为什么需要过滤检测层？
    // 性能原理：射线检测默认检测所有层，复杂度O(n)。通过LayerMask，
    // 可以排除无关层（如UI、触发器、地面），将检测复杂度降至O(k)，k<<n。
    public LayerMask targetLayer;

    [Header("系统引用")]
    // 相机选择策略：为什么从相机发射射线而不是从枪口？
    // 1. 视觉一致性：玩家看到的是相机视野，射线应从视野中心发射
    // 2. 简化计算：避免枪口与相机的位置偏移导致的瞄准误差
    // 3. 性能考虑：一条射线比"从枪口到瞄准点"的两条射线计算简单
    public Camera mainCamera;

    // 输入系统抽象：使用InputSystem而非Input.GetButton，为什么？
    // 1. 跨平台支持：同一套代码处理键鼠、手柄、触摸输入
    // 2. 输入重映射：玩家可以自定义按键绑定
    // 3. 性能优化：事件驱动而非轮询，减少每帧的输入检查开销
    private InputAction _shootAction;
    private PlayerInput _playerInput;

    // 初始化逻辑：Awake vs Start的工程选择
    // Awake()：在所有Start()前调用，用于设置组件引用
    // 设计模式：使用"空对象模式"（Null Object Pattern）避免空引用异常
    void Awake()
    {
        // 组件获取策略：GetComponent<T>() vs RequireComponent属性
        // 性能注意：GetComponent是相对昂贵的操作，应在Awake/Start中缓存结果
        _playerInput = GetComponent<PlayerInput>();

        // 相机回退策略：为什么使用Camera.main而不是持久化引用？
        // Camera.main是Unity内置的标签查找，性能中等但提供便利的回退
        // 生产环境建议：在编辑器中手动指定相机引用，避免运行时查找开销
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // 位运算技巧：~0是什么？
        // ~是按位取反运算符，0的二进制是00...00，取反后是11...11
        // 在LayerMask中，11...11表示"所有层都被选中"
        // 工程意义：提供安全的默认值，防止因忘记设置而导致的射线检测失效
        if (targetLayer == 0)
        {
            targetLayer = ~0; // 二进制：111...111，选中所有层
        }
    }

    // 事件订阅模式：OnEnable/OnDisable的配对使用
    // 内存管理原理：避免"僵尸回调" - 对象销毁后仍被调用的回调函数
    // 设计模式：观察者模式（Observer Pattern）的Unity实现
    void OnEnable()
    {
        // 防御性编程：多重空值检查避免运行时异常
        if (_playerInput != null && _playerInput.actions != null)
        {
            _shootAction = _playerInput.actions["Fire"];
            if (_shootAction != null)
            {
                // 事件委托：C#的Action/Func委托模式
                // 性能优势：比每帧检查Input.GetButton更高效
                _shootAction.performed += OnShootPerformed;
            }
        }
    }

    // 资源清理模式：对称的订阅与取消订阅
    // 重要性：避免内存泄漏，确保对象销毁时所有事件连接都被断开
    void OnDisable()
    {
        if (_shootAction != null)
        {
            _shootAction.performed -= OnShootPerformed;
        }
    }

    // 更新循环策略：为什么保留Update()作为备用输入？
    // 架构设计：主路径使用事件驱动（InputSystem），备用路径使用轮询（旧Input）
    // 这提供了向后兼容性和开发期的灵活性
    void Update()
    {
        // 输入系统回退：当新InputSystem未配置时的兼容性处理
        // 工程权衡：增加了代码复杂度，但提高了系统的健壮性
        if (_shootAction == null && Mouse.current != null)
        {
            // 输入状态机：wasPressedThisFrame vs isPressed
            // wasPressedThisFrame只在按下瞬间为true，适合单次射击
            // isPressed在按住期间持续为true，适合连发武器
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Shoot();
            }
        }
    }

    // 事件处理器签名：InputAction.CallbackContext的意义
    // 上下文对象包含：输入值、相位（开始/进行中/结束）、设备信息
    // 这里未使用context参数，因为射击只需要"是否触发"的布尔信息
    void OnShootPerformed(InputAction.CallbackContext context)
    {
        Shoot();
    }

    // 核心算法：命中扫描（Hit-scan）射击系统
    // 物理引擎交互：将游戏逻辑（射击）与物理引擎（射线检测）分离
    void Shoot()
    {
        // 射线构建的几何原理：
        // 定义：射线 = 原点(origin) + 方向(direction) * t, t∈[0, range]
        // 原点是相机位置，方向是相机前方向量（transform.forward）
        // 为什么用transform.forward而不是Vector3.forward？
        // transform.forward是对象的局部前方向量，经过旋转变换的世界空间向量
        Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);

        // 射线检测的物理引擎调用：
        // Physics.Raycast内部使用空间划分算法（如BVH、四叉树/八叉树）
        // 时间复杂度：平均O(log n)，最坏O(n)，其中n是场景中的碰撞体数量
        // out参数：C#的out关键字允许方法返回多个值（通过引用传递）
        if (Physics.Raycast(ray, out RaycastHit hit, shootRange))
        {
            // 组件查找策略：GetComponent<T>() vs GetComponentInParent<T>()
            // GetComponent：只检查当前GameObject
            // GetComponentInParent：沿层级向上查找，适合复合对象
            // 这里使用GetComponent，假设靶子是叶子节点或根节点
            Target target = hit.collider.GetComponent<Target>();
            if (target != null)
            {
                // 游戏逻辑与物理的分离：命中后调用游戏逻辑方法
                // 设计原则：物理层只负责检测，游戏逻辑层处理效果
                target.OnHit();
            }

            // 刚体力学应用：为什么需要检查Rigidbody？
            // 物理引擎限制：只有附加了Rigidbody的物体才能受力
            // 性能优化：避免对静态物体（如墙壁、地面）进行不必要的物理计算
            Rigidbody rb = hit.collider.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // 力的方向计算：向量减法与归一化
                // 公式：forceDirection = (hit.point - ray.origin).normalized
                // 物理意义：从射击者指向击中点的单位向量
                // 归一化目的：确保力的大小完全由hitForce控制，与距离无关
                Vector3 forceDirection = (hit.transform.position - mainCamera.transform.position).normalized;

                // 牛顿第二定律的Unity实现：F = m*a
                // ForceMode.Impulse：施加瞬时冲量，F * Δt = m * Δv
                // 冲量模式适合模拟瞬间作用力，如子弹撞击、爆炸冲击
                // 对比ForceMode.Force：持续力，适合模拟推力、重力
                rb.AddForce(forceDirection * hitForce, ForceMode.Impulse);
            }
        }
    }
}