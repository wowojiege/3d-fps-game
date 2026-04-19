using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// 逻辑地图：FPS游戏的核心协调系统
// 为什么需要这个脚本？游戏需要中央协调器来管理状态、分数和对象生命周期。
// 核心问题：如何协调玩家、目标、UI和游戏规则之间的交互？
// 工程解决方案：单例模式的中介者，作为所有游戏子系统的通信枢纽。
// 设计模式：中介者模式(Mediator) + 单例模式(Singleton) + 观察者模式(Observer)。
public class GameManager : MonoBehaviour
{
    // 单例属性：全局访问点的现代C#实现
    // 设计选择：使用属性而不是公共静态字段，提供更好的封装
    // { get; private set; }：外部只读，内部可写
    // 线程安全：Unity单线程环境，不需要双重检查锁
    public static GameManager Instance { get; private set; }

    [Header("游戏平衡参数")]
    // 游戏设计：目标数量与玩家注意力的平衡

    // 靶子数量：为什么是4个而不是2个或6个？
    // 注意力分配：4个方向（前、后、左、右）对应人类的基本方向感
    // 游戏节奏：4个目标提供连续但不压倒性的挑战
    // 性能考虑：4个Rigidbody物理计算在可接受范围内
    public int targetCount = 4;

    [Header("空间布局配置")]
    // 几何设计：目标在游戏世界中的对称分布

    // 固定位置数组：为什么选择这些具体坐标？
    // 对称美学：四个方向形成十字对称，视觉上平衡
    // 距离设计：10单位距离（约10米）提供中等挑战距离
    // 高度考虑：y=1确保靶子在地面以上，避免与地面碰撞
    // 坐标轴选择：使用XZ平面（水平面），Y为垂直方向
    public Vector3[] fixedSpawnPositions = new Vector3[]
    {
        new Vector3(10, 1, 0),   // 东：正X方向，基本方向之一
        new Vector3(-10, 1, 0),  // 西：负X方向，对称布局
        new Vector3(0, 1, 10),   // 北：正Z方向（Unity中Z是前方）
        new Vector3(0, 1, -10)   // 南：负Z方向，完成十字布局
    };

    [Header("系统依赖引用")]
    // 资源与组件连接：将逻辑与具体游戏对象关联

    // 预制体引用：为什么需要预制体而不是在代码中构建Target？
    // 设计模式：原型模式(Prototype) - 预制体作为可克隆的原型
    // 编辑器优势：在编辑器中可视化配置Target的完整结构
    public GameObject targetPrefab;

    // UI组件引用：为什么手动连接而不是动态查找？
    // 性能：直接引用比Find或GetComponent高效
    // 稳定性：编译时连接，避免运行时查找失败
    // 注意：AutoSetupReferences提供了回退的动态查找
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI gameStateText;

    // ===== 游戏状态数据 =====
    // 游戏核心状态：分数、对象引用、游戏流程

    // 分数计数器：为什么用int而不是float或uint？
    // 游戏设计：分数通常是整数，便于显示和理解
    // 范围：int可存储约20亿分，远超游戏需求
    private int _score;

    // 对象池数组：管理所有活跃的Target实例
    // 数组选择：固定大小数组，因为targetCount是固定的
    // 替代方案：List<GameObject>更灵活但稍慢
    private GameObject[] _targets;

    // 游戏状态标志：简单的布尔状态机
    // 状态：true=游戏进行中，false=游戏结束/未开始
    private bool _gameStarted;

    // ===== 输入系统 =====
    // 重启控制：允许玩家随时重置游戏

    private PlayerInput _playerInput;
    private InputAction _restartAction;

    // 单例初始化：Awake()中的竞争条件处理
    // Unity场景加载：可能有多个场景包含GameManager，需要处理重复
    void Awake()
    {
        // 空值检查：第一个GameManager的Awake()将Instance设置为this
        if (Instance == null)
        {
            Instance = this;
            // 注意：这里没有DontDestroyOnLoad，GameManager是场景特定的
            // 设计选择：每个场景可以有独立的GameManager实例
        }
        else
        {
            // 重复实例处理：销毁新实例，保留原有实例
            // 设计原则：确保整个游戏运行时只有一个活动实例
            Destroy(gameObject);
            // 早期返回：避免重复初始化
            return;
        }
    }

    // 游戏逻辑初始化：Start()中的顺序执行
    // 设计模式：模板方法模式 - 定义初始化步骤的顺序
    void Start()
    {
        // 数组分配：根据targetCount创建对象引用数组
        // 内存分配：在堆上分配数组，大小固定
        _targets = new GameObject[targetCount];

        // 游戏状态初始化：重置为初始状态
        _score = 0;          // 分数归零
        _gameStarted = true; // 游戏开始标志

        // 初始化管道：按依赖顺序执行
        SetupInput();               // 阶段1：输入系统（独立）
        AutoSetupReferences();      // 阶段2：引用查找（可能依赖其他对象）
        UpdateScoreUI();            // 阶段3：UI更新（需要分数值）
        UpdateGameStateUI("游戏开始!"); // 阶段4：状态通知（需要UI引用）
        SpawnAllTargets();          // 阶段5：对象生成（最后，依赖所有前期准备）
    }

    // 输入系统配置：重启功能的输入绑定
    // 设计理念：允许玩家随时重置游戏，提供控制感
    void SetupInput()
    {
        // PlayerInput组件：InputSystem的入口点
        // 惰性初始化：如果没有则添加，提供灵活性
        _playerInput = GetComponent<PlayerInput>();
        if (_playerInput == null)
        {
            _playerInput = gameObject.AddComponent<PlayerInput>();
            // 注意：自动添加的PlayerInput需要手动配置Input Actions Asset
        }

        // 动作绑定：为什么检查_actions不为空？
        // 防御性编程：PlayerInput可能没有分配Input Actions Asset
        if (_playerInput.actions != null)
        {
            // 动作名称："Restart"应在Input Actions Asset中定义
            _restartAction = _playerInput.actions["Restart"];

            // 事件订阅：为什么只绑定performed阶段？
            // 重启逻辑：只需要在按键按下时触发一次，不需要started/canceled
            if (_restartAction != null)
            {
                _restartAction.performed += OnRestartPerformed;
            }
        }
    }

    // 重启事件处理器：InputSystem回调
    // 设计模式：命令模式 - 将输入事件映射到游戏命令
    void OnRestartPerformed(InputAction.CallbackContext context)
    {
        // 简单委托：不处理context细节，直接调用重启
        // context参数：包含输入值、设备、时间等信息，这里不需要
        RestartGame();
    }

    // 资源清理：对称的事件取消订阅
    // 内存管理：防止脚本禁用后仍接收事件
    void OnDisable()
    {
        // 空值防御：可能从未成功绑定（_playerInput.actions为null）
        if (_restartAction != null)
        {
            _restartAction.performed -= OnRestartPerformed;
        }
    }
    
    // 自动引用解析：运行时动态查找的回退系统
    // 设计哲学：提供"自动装配"功能，减少编辑器配置负担
    void AutoSetupReferences()
    {
        // 预制体自动查找：为什么需要这个回退？
        // 使用场景：快速原型、测试场景、忘记手动配置时
        if (targetPrefab == null)
        {
            // 场景扫描：查找场景中现有的Target实例
            // 注意：这假设场景中至少有一个Target实例作为原型
            Target target = FindAnyObjectByType<Target>();
            if (target != null)
            {
                // 引用获取：使用现有实例的游戏对象作为预制体
                // 风险：如果场景中的Target有特殊配置，可能不是理想的预制体
                targetPrefab = target.gameObject;
            }
        }

        // UI引用自动查找：连接GameManager与UIManager
        // 设计模式：服务定位器(Service Locator)的简单实现
        if (scoreText == null || gameStateText == null)
        {
            // 查找UIManager单例
            UIManager uiManager = FindAnyObjectByType<UIManager>();
            if (uiManager != null)
            {
                // 条件获取：只获取缺失的引用
                // 工程优势：允许部分手动配置，部分自动配置
                if (scoreText == null)
                    scoreText = uiManager.GetScoreText();
                if (gameStateText == null)
                    gameStateText = uiManager.GetGameStateText();
            }
        }
    }

    // 对象生成系统：初始化所有游戏目标
    // 设计模式：工厂方法(Factory Method) - 统一创建和管理Target实例
    void SpawnAllTargets()
    {
        // 预制体验证：防御性编程的第一步
        if (targetPrefab == null)
        {
            // 错误处理：为什么用Debug.LogError而不是抛出异常？
            // Unity工作流：错误日志在Console中可见，便于调试
            // 优雅降级：返回而不是崩溃，游戏可能以无目标状态继续
            Debug.LogError("Target Prefab未设置!");
            return;
        }

        // 方向命名数组：增强调试可读性
        // 文化本地化：使用中文方向词，适合目标用户
        string[] directionNames = new string[] { "右", "左", "前", "后" };

        // 生成循环：为什么使用两个条件(i < targetCount && i < fixedSpawnPositions.Length)？
        // 安全防护：防止数组越界，即使配置不一致也能安全运行
        for (int i = 0; i < targetCount && i < fixedSpawnPositions.Length; i++)
        {
            // 位置获取：从预定义数组读取
            Vector3 spawnPos = fixedSpawnPositions[i];

            // 实例化：Unity的对象创建原语
            // Quaternion.identity：无旋转，保持预制体原始方向
            GameObject target = Instantiate(targetPrefab, spawnPos, Quaternion.identity);

            // 对象命名：为什么给实例命名？
            // 调试价值：在Hierarchy中容易识别"Target_右" vs "Target_左"
            // 性能：命名有轻微开销，但对少数对象可接受
            target.name = "Target_" + directionNames[i];

            // 组件访问与配置：设置Target的索引标识
            Target targetScript = target.GetComponent<Target>();
            if (targetScript != null)
            {
                // 索引分配：建立Target与GameManager之间的双向引用
                // 通信协议：Target通过spawnIndex告诉GameManager"我是谁"
                targetScript.spawnIndex = i;
            }

            // 引用存储：维护所有Target的引用数组
            // 内存管理：保持引用防止垃圾回收，同时便于后续访问
            _targets[i] = target;
        }
    }

    // 单个目标重生：对象生命周期管理
    // 公开接口：被Target脚本调用（当Target掉落时）
    public void RespawnTarget(int index)
    {
        // 前置条件检查：为什么需要这些检查？
        // 1. 游戏状态：游戏未开始时不应重生目标
        // 2. 资源可用性：需要预制体才能创建新实例
        if (!_gameStarted || targetPrefab == null)
            return;

        // 索引安全性验证：三层防护
        // 1. index >= 0：防止负索引
        // 2. index < _targets.Length：防止超出数组边界
        // 3. index < fixedSpawnPositions.Length：防止超出位置数组
        if (index < 0 || index >= _targets.Length || index >= fixedSpawnPositions.Length)
            return;

        // 旧对象清理：为什么需要销毁？
        // 内存管理：销毁不再需要的GameObject，释放资源
        // 注意：Destroy不会立即移除对象，会在帧结束时处理
        if (_targets[index] != null)
        {
            Destroy(_targets[index]);
        }

        // 方向命名复用：与SpawnAllTargets保持一致
        string[] directionNames = new string[] { "右", "左", "前", "后" };

        // 位置获取：使用相同的固定位置
        Vector3 spawnPos = fixedSpawnPositions[index];

        // 新对象创建：与初始生成相同的流程
        GameObject target = Instantiate(targetPrefab, spawnPos, Quaternion.identity);
        target.name = "Target_" + directionNames[index];

        // 组件配置：重新建立索引关联
        Target targetScript = target.GetComponent<Target>();
        if (targetScript != null)
        {
            targetScript.spawnIndex = index;
        }

        // 引用更新：替换数组中的旧引用
        _targets[index] = target;
    }

    // 分数管理系统：游戏经济的核心
    // 公开接口：被Target脚本调用（当Target被击中时）
    public void AddScore(int points)
    {
        // 分数累加：简单的算术操作
        // 注意：没有上限检查，分数可以无限增长
        _score += points;

        // UI同步：为什么立即更新而不是延迟？
        // 即时反馈：玩家期望击中后立即看到分数变化
        // 帧同步：确保视觉反馈与游戏逻辑在同一帧
        UpdateScoreUI();
    }

    // UI更新逻辑：模型-视图同步
    // 设计模式：被动更新(Observer的简化版)
    void UpdateScoreUI()
    {
        // 空值防御：scoreText可能未正确连接
        if (scoreText != null)
        {
            // 字符串拼接：为什么不用字符串插值或StringBuilder？
            // 简单性：对于低频更新（每秒几次），拼接开销可忽略
            // 可读性：直接拼接在简单场景中更清晰
            scoreText.text = "分数: " + _score;
        }
    }

    // 状态消息系统：临时性UI反馈
    // 设计模式：命令模式 - 显示消息然后自动清除
    void UpdateGameStateUI(string message)
    {
        if (gameStateText != null)
        {
            // 立即显示：提供即时反馈
            gameStateText.text = message;

            // 延迟清除：为什么使用Invoke而不是协程或计时器？
            // 简单性：Invoke是最简单的Unity延迟执行方法
            // 2秒选择：足够阅读短消息，不会长时间遮挡屏幕
            // nameof操作符：编译时安全，避免拼写错误
            Invoke(nameof(ClearGameStateUI), 2f);
        }
    }

    // 消息清除：状态UI的复位操作
    void ClearGameStateUI()
    {
        if (gameStateText != null)
        {
            // 清空文本：恢复默认状态
            // 替代方案：可以隐藏GameObject，但清空文本更轻量
            gameStateText.text = "";
        }
    }

    // 游戏重置系统：玩家触发重启时的完整状态恢复
    // 设计模式：命令模式(Command Pattern) - 将重启操作封装为可调用的方法
    // 工程目标：提供一致的、无副作用的游戏重置，确保每次重启后体验相同
    // 执行顺序设计：为什么按此特定顺序？
    // 1. 清理阶段：先销毁所有靶子，避免旧对象干扰新对象
    // 2. 状态重置：分数归零，游戏状态标志恢复
    // 3. UI同步：立即更新分数和状态消息，提供视觉反馈
    // 4. 对象重生：最后生成新靶子，确保环境已准备好
    // 关键原则：清理 → 重置 → 更新 → 创建，避免状态不一致
    public void RestartGame()
    {
        // 清理阶段：释放所有现有靶子资源
        ClearAllTargets();

        // 状态重置：恢复游戏初始数据
        _score = 0;              // 分数归零，重新开始计分
        _gameStarted = true;     // 确保游戏状态标志为"进行中"

        // UI同步阶段：立即反馈给玩家
        UpdateScoreUI();                         // 显示分数归零
        UpdateGameStateUI("游戏重新开始!");      // 提供明确的行动确认

        // 对象重生阶段：重建游戏环境
        SpawnAllTargets();                       // 生成全新靶子，开始新一轮挑战
    }

    // 靶子清理系统：游戏重置或结束时的资源管理
    // 设计目标：安全地销毁所有靶子对象，防止内存泄漏和残留引用
    // 工程考虑：为什么需要手动设置_targets[i] = null？
    // 1. 避免悬空引用：Destroy()不会立即执行，null标记防止后续代码误用已销毁对象
    // 2. 垃圾回收友好：明确断开引用，帮助GC识别可回收对象
    // 3. 防御性编程：防止在下一帧前意外访问正在销毁的对象
    // 性能优化：检查_targets == null提前返回，避免不必要的循环
    void ClearAllTargets()
    {
        if (_targets == null)
            return;

        // 循环销毁策略：为什么使用for而不是foreach？
        // 1. 索引访问：需要按索引设置null，foreach不提供索引
        // 2. 性能微优化：for循环在数组上略快于foreach（无枚举器开销）
        // 3. 可读性：传统数组遍历模式，清晰表达"遍历所有元素"
        for (int i = 0; i < _targets.Length; i++)
        {
            if (_targets[i] != null)
            {
                // Unity对象销毁：Destroy()的延迟执行机制
                // 内部原理：Destroy标记对象，在帧结束时统一处理
                // 为什么不是立即销毁？保证当前帧的逻辑完整性，避免破坏正在执行的代码
                Destroy(_targets[i]);
                // 手动置空：立即断开引用，防止本帧后续代码使用
                _targets[i] = null;
            }
        }
    }

    // 游戏状态查询接口：为什么需要这个公开方法？
    // 设计模式：封装原则 - 私有字段_gameStarted不应被外部直接访问
    // 使用场景：其他系统（如UI、目标生成）需要知道游戏是否进行中
    // 架构意义：提供受控的状态访问，而不是公开内部变量
    // 未来扩展：如果需要更复杂的状态机（如"暂停"、"结束"），可以在此方法中添加逻辑
    public bool IsGameStarted()
    {
        return _gameStarted;
    }
}