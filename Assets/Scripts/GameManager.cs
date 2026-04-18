using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// 游戏管理器 - 负责游戏状态管理、分数系统和靶子生成
// 核心逻辑：管理游戏状态，控制靶子生成和重生，处理分数系统
public class GameManager : MonoBehaviour
{
    // 单例实例：全局访问点，确保整个游戏只有一个GameManager
    public static GameManager Instance { get; private set; }

    [Header("游戏设置")]
    public int targetCount = 4;  // 靶子数量：4个靶子分别位于四个方向，提供均衡的游戏体验

    [Header("固定生成位置")]
    public Vector3[] fixedSpawnPositions = new Vector3[]
    {
        new Vector3(10, 1, 0),   // 右侧：X轴正方向10单位
        new Vector3(-10, 1, 0),  // 左侧：X轴负方向10单位
        new Vector3(0, 1, 10),   // 前方：Z轴正方向10单位
        new Vector3(0, 1, -10)   // 后方：Z轴负方向10单位
    };

    [Header("引用")]
    public GameObject targetPrefab;  // 靶子预制体：用于生成新靶子
    public TextMeshProUGUI scoreText;           // 分数文本：显示当前分数
    public TextMeshProUGUI gameStateText;       // 游戏状态文本：显示游戏状态信息

    private int _score;              // 分数：存储当前游戏分数
    private GameObject[] _targets;   // 靶子数组：存储所有生成的靶子
    private bool _gameStarted;       // 游戏是否开始：标记游戏状态

    private PlayerInput _playerInput;     // 输入系统：处理玩家输入
    private InputAction _restartAction;   // 重新开始动作：处理重新开始游戏的输入

    // 游戏启动时调用
    void Awake()
    {
        // 单例模式实现：确保只有一个GameManager实例
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            // 如果已有实例，销毁当前对象
            Destroy(gameObject);
        }
    }

    // 游戏开始时调用
    void Start()
    {
        // 初始化靶子数组
        _targets = new GameObject[targetCount];
        // 重置分数
        _score = 0;
        // 设置游戏状态
        _gameStarted = true;
        
        // 设置输入
        SetupInput();
        // 自动设置引用
        AutoSetupReferences();
        // 更新分数UI
        UpdateScoreUI();
        // 更新游戏状态UI
        UpdateGameStateUI("游戏开始!");
        // 生成所有靶子
        SpawnAllTargets();
    }

    // 设置输入
    void SetupInput()
    {
        // 获取或添加PlayerInput组件
        _playerInput = GetComponent<PlayerInput>();
        if (_playerInput == null)
        {
            _playerInput = gameObject.AddComponent<PlayerInput>();
        }
        
        // 绑定重新开始动作
        if (_playerInput.actions != null)
        {
            _restartAction = _playerInput.actions["Restart"];
            if (_restartAction != null)
            {
                _restartAction.performed += OnRestartPerformed;
            }
        }
    }

    // 重新开始动作回调
    void OnRestartPerformed(InputAction.CallbackContext context)
    {
        // 调用重新开始游戏方法
        RestartGame();
    }

    // 脚本禁用时调用
    void OnDisable()
    {
        // 移除重新开始动作回调
        if (_restartAction != null)
        {
            _restartAction.performed -= OnRestartPerformed;
        }
    }
    
    // 自动设置引用
    void AutoSetupReferences()
    {
        // 自动查找靶子预制体
        if (targetPrefab == null)
        {
            Target target = FindAnyObjectByType<Target>();
            if (target != null)
            {
                targetPrefab = target.gameObject;
            }
        }
        
        // 自动查找UI管理器
        if (scoreText == null || gameStateText == null)
        {
            UIManager uiManager = FindAnyObjectByType<UIManager>();
            if (uiManager != null)
            {
                if (scoreText == null)
                    scoreText = uiManager.GetScoreText();
                if (gameStateText == null)
                    gameStateText = uiManager.GetGameStateText();
            }
        }
    }

    // 生成所有靶子
    void SpawnAllTargets()
    {
        // 检查靶子预制体是否设置
        if (targetPrefab == null)
        {
            Debug.LogError("Target Prefab未设置!");
            return;
        }

        // 方向名称数组：用于给靶子命名，方便识别
        string[] directionNames = new string[] { "右", "左", "前", "后" };

        // 生成靶子
        for (int i = 0; i < targetCount && i < fixedSpawnPositions.Length; i++)
        {
            // 获取生成位置
            Vector3 spawnPos = fixedSpawnPositions[i];

            // 实例化靶子
            GameObject target = Instantiate(targetPrefab, spawnPos, Quaternion.identity);
            target.name = "Target_" + directionNames[i];
            
            // 设置靶子的生成索引
            Target targetScript = target.GetComponent<Target>();
            if (targetScript != null)
            {
                targetScript.spawnIndex = i;
            }

            // 存储靶子
            _targets[i] = target;
        }
    }

    // 重生靶子
    public void RespawnTarget(int index)
    {
        // 检查游戏是否开始和预制体是否设置
        if (!_gameStarted || targetPrefab == null)
            return;

        // 检查索引是否有效
        if (index < 0 || index >= _targets.Length || index >= fixedSpawnPositions.Length)
            return;

        // 销毁旧靶子
        if (_targets[index] != null)
        {
            Destroy(_targets[index]);
        }

        // 方向名称数组
        string[] directionNames = new string[] { "右", "左", "前", "后" };

        // 获取生成位置
        Vector3 spawnPos = fixedSpawnPositions[index];

        // 实例化新靶子
        GameObject target = Instantiate(targetPrefab, spawnPos, Quaternion.identity);
        target.name = "Target_" + directionNames[index];
        
        // 设置靶子的生成索引
        Target targetScript = target.GetComponent<Target>();
        if (targetScript != null)
        {
            targetScript.spawnIndex = index;
        }

        // 存储新靶子
        _targets[index] = target;
    }

    // 增加分数
    public void AddScore(int points)
    {
        // 增加分数
        _score += points;
        // 更新分数UI
        UpdateScoreUI();
    }

    // 更新分数UI
    void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "分数: " + _score;
        }
    }

    // 更新游戏状态UI
    void UpdateGameStateUI(string message)
    {
        if (gameStateText != null)
        {
            gameStateText.text = message;
            // 2秒后清除消息
            Invoke(nameof(ClearGameStateUI), 2f);
        }
    }

    // 清除游戏状态UI
    void ClearGameStateUI()
    {
        if (gameStateText != null)
        {
            gameStateText.text = "";
        }
    }

    // 重新开始游戏
    public void RestartGame()
    {
        // 清除所有靶子
        ClearAllTargets();
        
        // 重置分数
        _score = 0;
        // 设置游戏状态
        _gameStarted = true;
        
        // 更新分数UI
        UpdateScoreUI();
        // 更新游戏状态UI
        UpdateGameStateUI("游戏重新开始!");
        
        // 重新生成所有靶子
        SpawnAllTargets();
    }

    // 清除所有靶子
    void ClearAllTargets()
    {
        if (_targets == null)
            return;
            
        // 销毁所有靶子
        for (int i = 0; i < _targets.Length; i++)
        {
            if (_targets[i] != null)
            {
                Destroy(_targets[i]);
                _targets[i] = null;
            }
        }
    }

    // 获取游戏是否开始
    public bool IsGameStarted()
    {
        return _gameStarted;
    }
}