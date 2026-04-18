using UnityEngine;
using UnityEngine.InputSystem;

// 射击控制器 - 负责玩家的射击功能
// 核心逻辑：使用射线检测实现瞄准和击中效果，应用物理力实现击退效果
public class ShootingController : MonoBehaviour
{
    [Header("射击设置")]
    public float shootRange = 100f;   // 射击范围：100f覆盖常见游戏场景的合理距离
    public float hitForce = 10f;      // 击中力：10f提供明显的击退效果，同时不会过于夸张
    public LayerMask targetLayer;      // 目标层：用于过滤射线检测的对象

    [Header("引用")]
    public Camera mainCamera;          // 主相机：用于发射射线

    private InputAction _shootAction;  // 射击动作：新Input系统的射击输入
    private PlayerInput _playerInput;  // 输入系统：处理玩家输入

    // 游戏启动时调用
    void Awake()
    {
        // 获取或添加PlayerInput组件
        _playerInput = GetComponent<PlayerInput>();

        // 如果没有设置相机，使用主相机
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // 如果没有设置目标层，使用所有层
        if (targetLayer == 0)
        {
            targetLayer = ~0; // ~0表示所有层
        }
    }

    // 脚本启用时调用
    void OnEnable()
    {
        // 绑定射击动作
        if (_playerInput != null && _playerInput.actions != null)
        {
            _shootAction = _playerInput.actions["Fire"];
            if (_shootAction != null)
            {
                _shootAction.performed += OnShootPerformed;
            }
        }
    }

    // 脚本禁用时调用
    void OnDisable()
    {
        // 移除射击动作回调
        if (_shootAction != null)
        {
            _shootAction.performed -= OnShootPerformed;
        }
    }

    // 每帧调用
    void Update()
    {
        // 备用射击输入（旧Input系统）
        if (_shootAction == null && Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Shoot();
            }
        }
    }

    // 射击动作回调
    void OnShootPerformed(InputAction.CallbackContext context)
    {
        Shoot();
    }

    // 射击方法
    void Shoot()
    {
        // 创建射线：从相机位置向相机前方发射
        // 射线是一条无限长的线，用于检测与物体的交点
        Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);

        // 射线检测：检测射线与物体的碰撞
        // 参数：射线、碰撞信息、最大距离、检测层
        if (Physics.Raycast(ray, out RaycastHit hit, shootRange))
        {
            // 检查是否击中靶子
            // GetComponentInParent<T>会向上查找父对象，确保即使击中子对象也能找到靶子
            Target target = hit.collider.GetComponent<Target>();
            if (target != null)
            {
                // 调用靶子的被击中方法
                target.OnHit();
            }

            // 检查是否有刚体
            // Rigidbody是Unity中处理物理的组件，用于应用力
            Rigidbody rb = hit.collider.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // 计算力的方向：从相机指向击中点的单位向量
                // 单位向量确保力的方向正确，大小由hitForce控制
                Vector3 forceDirection = (hit.transform.position - mainCamera.transform.position).normalized;
                // 应用力：使用Impulse模式，瞬间施加力
                // Impulse模式适合模拟爆炸、撞击等瞬间力的效果
                rb.AddForce(forceDirection * hitForce, ForceMode.Impulse);
            }
        }
    }
}