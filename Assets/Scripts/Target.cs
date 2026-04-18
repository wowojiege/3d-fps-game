using UnityEngine;

// 靶子脚本 - 负责靶子的行为和状态
// 核心逻辑：处理被击中效果、掉落检测和自动重生
public class Target : MonoBehaviour
{
    [Header("效果设置")]
    public Color hitColor = Color.red;     // 被击中时的颜色：红色提供明显的视觉反馈
    public float flashDuration = 0.2f;     // 闪烁持续时间：0.2f是短暂且明显的视觉效果

    [Header("重生设置")]
    public float fallThreshold = -5f;      // 掉落阈值：-5f确保靶子在明显掉落时才触发重生
    public float respawnHeight = 3f;       // 重生高度：3f确保新生成的靶子从空中落下，增加游戏趣味性

    [Header("分数设置")]
    public int scoreOnHit = 10;            // 击中得分：10分是合理的奖励值，鼓励玩家射击

    [HideInInspector]
    public int spawnIndex;                 // 生成索引：用于GameManager识别需要重生的靶子

    private Renderer _renderer;            // 渲染器：用于修改靶子的颜色
    private Color _originalColor;          // 原始颜色：用于恢复靶子的初始颜色
    private float _flashTimer;             // 闪烁计时器：控制颜色恢复的时间
    private bool _isFlashing;              // 是否正在闪烁：标记靶子是否处于被击中状态

    private Rigidbody _rb;                 // 刚体：用于处理物理效果
    private Vector3 _initialPosition;      // 初始位置：用于本地重生时的位置参考

    // 游戏启动时调用
    void Awake()
    {
        // 获取渲染器和刚体
        _renderer = GetComponent<Renderer>();
        _rb = GetComponent<Rigidbody>();

        // 记录原始颜色
        if (_renderer != null)
        {
            _originalColor = _renderer.material.color;
        }
    }

    // 游戏开始时调用
    void Start()
    {
        // 记录初始位置
        _initialPosition = transform.position;
    }

    // 每帧调用
    void Update()
    {
        // 处理闪烁效果
        if (_isFlashing)
        {
            // 减少闪烁计时器
            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0)
            {
                // 闪烁结束，恢复原始颜色
                _isFlashing = false;
                if (_renderer != null)
                {
                    _renderer.material.color = _originalColor;
                }
            }
        }

        // 检查是否掉落
        CheckFallOff();
    }

    // 被击中时调用
    public void OnHit()
    {
        // 开始闪烁
        _isFlashing = true;
        _flashTimer = flashDuration;

        // 改变颜色
        if (_renderer != null)
        {
            _renderer.material.color = hitColor;
        }

        // 增加分数
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scoreOnHit);
        }
    }

    // 检查是否掉落
    void CheckFallOff()
    {
        // 当靶子位置低于掉落阈值时触发重生
        if (transform.position.y < fallThreshold)
        {
            RespawnImmediately();
        }
    }

    // 立即重生
    void RespawnImmediately()
    {
        // 如果有GameManager，调用其重生方法
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RespawnTarget(spawnIndex);
        }
        else
        {
            // 否则使用本地重生
            // 从初始位置上方重生，模拟掉落效果
            transform.position = new Vector3(_initialPosition.x, _initialPosition.y + respawnHeight, _initialPosition.z);

            // 重置速度：确保新生成的靶子没有初始速度
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }
    }
}