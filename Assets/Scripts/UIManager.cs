using UnityEngine;
using TMPro;
using UnityEngine.UI;
// UI管理器 - 负责创建和管理游戏界面元素
public class UIManager : MonoBehaviour
{
    // 单例实例
    public static UIManager Instance { get; private set; }

    [Header("UI设置")]
    public Color textColor = Color.white;   // 文本颜色
    public int fontSize = 48;               // 字体大小

    private Canvas _canvas;                 // 画布组件
    private TextMeshProUGUI _scoreText;     // 分数文本
    private TextMeshProUGUI _gameStateText; // 游戏状态文本

    // 游戏启动时调用
    void Awake()
    {
        // 单例模式实现
        if (Instance == null)
        {
            Instance = this;
            // 场景切换时不销毁
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            // 如果已经存在实例，销毁当前对象
            Destroy(gameObject);
        }
        
        // 创建UI元素
        CreateCanvas();
        CreateScoreText();
        CreateGameStateText();
    }

    // 创建画布
    void CreateCanvas()
    {
        // 创建画布游戏对象
        GameObject canvasObj = new GameObject("GameCanvas");
        canvasObj.transform.SetParent(transform);
        
        // 添加Canvas组件
        _canvas = canvasObj.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        
        // 添加CanvasScaler组件
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        
        // 添加GraphicRaycaster组件
        UnityEngine.UI.GraphicRaycaster raycaster = canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
    }

    // 创建分数文本
    void CreateScoreText()
    {
        // 创建文本游戏对象
        GameObject textObj = new GameObject("ScoreText");
        textObj.transform.SetParent(_canvas.transform, false);
        
        // 添加RectTransform组件
        RectTransform rectTransform = textObj.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 1f);
        rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);
        rectTransform.anchoredPosition = new Vector2(0, -40);
        rectTransform.sizeDelta = new Vector2(600, 100);
        
        // 添加TextMeshProUGUI组件
        _scoreText = textObj.AddComponent<TextMeshProUGUI>();
        _scoreText.fontSize = fontSize;
        _scoreText.color = textColor;
        _scoreText.alignment = TextAlignmentOptions.Center;
        _scoreText.text = "分数: 0";
    }

    // 创建游戏状态文本
    void CreateGameStateText()
    {
        // 创建文本游戏对象
        GameObject textObj = new GameObject("GameStateText");
        textObj.transform.SetParent(_canvas.transform, false);
        
        // 添加RectTransform组件
        RectTransform rectTransform = textObj.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = new Vector2(0, 200);
        rectTransform.sizeDelta = new Vector2(800, 120);
        
        // 添加TextMeshProUGUI组件
        _gameStateText = textObj.AddComponent<TextMeshProUGUI>();
        _gameStateText.fontSize = fontSize + 16;
        _gameStateText.color = textColor;
        _gameStateText.alignment = TextAlignmentOptions.Center;
        _gameStateText.text = "";
    }

    // 获取分数文本组件
    public TextMeshProUGUI GetScoreText()
    {
        return _scoreText;
    }

    // 获取游戏状态文本组件
    public TextMeshProUGUI GetGameStateText()
    {
        return _gameStateText;
    }
}