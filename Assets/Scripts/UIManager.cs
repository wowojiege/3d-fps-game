using UnityEngine;
using TMPro;
using UnityEngine.UI;

// 逻辑地图：Unity游戏UI系统的动态构建器
// 为什么需要这个脚本？传统的UI制作方式是在编辑器中拖拽预制体到Canvas。
// 核心问题：当游戏需要跨场景持久化UI（如分数显示）时，静态UI对象会被场景加载销毁。
// 工程解决方案：采用"动态UI生成"模式，在运行时以编程方式创建所有UI元素。
// 设计权衡：牺牲了编辑器可视化便利性，换来了完全的代码控制和跨场景稳定性。
// 架构模式：单例(Singleton) + 工厂方法(Factory Method)的组合。
public class UIManager : MonoBehaviour
{
    // 单例设计模式实现：为什么需要单例？
    // 1. 全局访问点：游戏中的任何脚本都可以通过UIManager.Instance访问UI
    // 2. 唯一性保证：确保整个游戏只有一个UI管理器，避免UI元素重复创建
    // 3. 生命周期控制：可以跨场景持久化（通过DontDestroyOnLoad）
    // 对比方案：依赖注入(DI)或服务定位器(Service Locator)，但在小型项目中单例更简单
    public static UIManager Instance { get; private set; }

    [Header("UI视觉参数")]
    // 颜色工程学：为什么选择Color.white作为默认？
    // 1. 可见性：白色在大多数游戏背景下都有良好的对比度（天空、墙壁、地面）
    // 2. 着色灵活性：白色作为基色，可以通过材质或后期效果轻松着色
    // 3. 性能考虑：UI使用叠加渲染，白色纹理通常有更好的GPU缓存效率
    public Color textColor = Color.white;

    // 字体大小的人机工程学：48px的工程依据
    // 测试标准：在1920x1080分辨率下，48px字体在2米观看距离下清晰可读
    // 黄金比例：字体大小与屏幕高度的比例约为1:22.5（1080/48）
    // 跨平台考虑：移动设备可能需要动态调整，但PC版本固定值足够
    public int fontSize = 48;

    private Canvas _canvas;                 // 画布组件
    private TextMeshProUGUI _scoreText;     // 分数文本
    private TextMeshProUGUI _gameStateText; // 游戏状态文本

    // 单例初始化的生命周期选择：为什么在Awake()而不是Start()？
    // Unity执行顺序：Awake()在场景中所有Start()之前调用
    // 关键需求：确保在其他脚本的Start()中可以通过UIManager.Instance访问UI
    // 工程风险：如果在Start()中初始化，依赖UIManager的脚本可能在Start()中遇到空引用
    void Awake()
    {
        // 单例竞争条件处理：为什么需要检查Instance == null？
        // 多场景加载场景：如果两个场景都有UIManager，第二个的Awake()可能在第一个之前执行
        // 双重检查锁模式变体：虽然不是线程安全（Unity主线程），但处理场景加载竞争
        if (Instance == null)
        {
            // 第一重检查通过，建立单例引用
            Instance = this;

            // 持久化策略：DontDestroyOnLoad的工程含义
            // 问题：场景切换时，Unity默认销毁所有场景内的GameObject
            // 解决方案：将UI管理器移至特殊场景"DontDestroyOnLoad"，使其跨越场景生命周期
            // 注意：这可能导致"场景污染" - 多个场景的UI重叠。这里假设UI是全局的。
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            // 重复实例处理：为什么销毁而不是禁用？
            // 设计原则：确保单例的唯一性，销毁多余的实例
            // 对比方案：可以禁用GameObject，但销毁更彻底，避免隐藏的组件继续运行
            Destroy(gameObject);
            // 早期返回：销毁后不再执行后续代码
            return;
        }

        // UI构建管道：为什么按此顺序创建？
        // 依赖关系：Canvas → Text组件
        // 层次结构必须自顶向下构建：先创建父容器，再创建子元素
        // 性能考虑：集中创建减少批处理中断，比分散在多个帧创建更高效
        CreateCanvas();          // 阶段1：创建渲染容器
        CreateScoreText();       // 阶段2：创建静态UI（分数显示）
        CreateGameStateText();   // 阶段3：创建动态UI（状态消息）
    }

    // Canvas工厂方法：动态创建UI渲染表面
    // 为什么不用预制体？预制体需要在编辑器中设置，但动态创建提供完全的程序控制
    // 性能影响：动态创建有运行时开销，但只在初始化时一次，可接受
    void CreateCanvas()
    {
        // 对象命名约定："GameCanvas"遵循Unity的PascalCase命名
        // 调试价值：在Hierarchy中清晰标识对象用途
        GameObject canvasObj = new GameObject("GameCanvas");

        // 层级关系：为什么设置父对象为UIManager自身？
        // 1. 组织性：所有UI元素在Hierarchy中作为UIManager的子对象
        // 2. 生命周期：当UIManager被销毁时，所有UI元素自动清理
        // 3. 场景整洁：避免根层级对象过多
        canvasObj.transform.SetParent(transform);

        // Canvas组件：Unity的UI渲染引擎入口点
        // 渲染模式选择：为什么用ScreenSpaceOverlay而不是ScreenSpaceCamera或WorldSpace？
        // ScreenSpaceOverlay：直接绘制在屏幕最上层，不需要相机，性能最优
        // 适用场景：HUD、分数、菜单等不参与3D世界交互的UI
        // 限制：无法实现3D透视效果（如倾斜、景深）
        _canvas = canvasObj.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // CanvasScaler：UI自适应系统的核心组件
        // 缩放模式选择：ScaleWithScreenSize vs ConstantPixelSize vs ConstantPhysicalSize
        // ScaleWithScreenSize：基于参考分辨率等比缩放，保持布局比例
        // 对比ConstantPixelSize：像素固定，在高分辨率下UI会变小
        // 对比ConstantPhysicalSize：基于物理尺寸，复杂但适合跨设备
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        // 参考分辨率工程选择：1920x1080 (16:9) 为什么？
        // 1. 标准宽高比：16:9是当前PC和电视的主流比例
        // 2. 设计基准：在此分辨率下设计UI，然后缩放适配其他分辨率
        // 3. 整数缩放：1080p可以干净地缩放到720p、1440p、4K等标准分辨率
        scaler.referenceResolution = new Vector2(1920, 1080);

        // GraphicRaycaster：UI交互系统的必要组件
        // 功能：处理UI元素的射线检测，支持鼠标点击、触摸等交互
        // 为什么即使不需要交互也要添加？保持系统完整性，为未来扩展预留
        // 性能影响：如果不处理UI输入，可以移除以减少开销
        UnityEngine.UI.GraphicRaycaster raycaster = canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
    }

    // 分数文本创建：游戏HUD的核心元素
    // 设计目标：分数显示需要始终可见、不遮挡游戏内容、清晰易读
    // 位置策略：选择屏幕顶部中央，符合大多数FPS游戏的惯例
    void CreateScoreText()
    {
        // 对象命名："ScoreText"明确功能，便于调试时查找
        GameObject textObj = new GameObject("ScoreText");

        // 父子关系策略：为什么使用SetParent(..., false)？
        // 参数false表示：不保持世界位置，使用局部坐标
        // 对于UI元素，我们希望从Canvas的坐标系开始，而不是继承可能存在的变换
        textObj.transform.SetParent(_canvas.transform, false);

        // RectTransform：Unity UI的布局引擎核心
        // 锚点系统解释：anchorMin和anchorMax定义元素相对于父容器的定位点
        // 这里设置(0.5, 1)表示：水平居中(0.5)，垂直顶部(1)
        // 工程意义：当屏幕尺寸变化时，元素保持在顶部中央
        RectTransform rectTransform = textObj.AddComponent<RectTransform>();

        // 锚点设置：单点锚定 vs 拉伸锚定
        // (0.5, 1)表示一个点而不是矩形，元素大小固定，不随父容器拉伸
        rectTransform.anchorMin = new Vector2(0.5f, 1f);  // 左下锚点：水平中点，顶部
        rectTransform.anchorMax = new Vector2(0.5f, 1f);  // 右上锚点：相同点，创建点锚定

        // 枢轴点(Pivot)：元素自身的旋转和缩放中心
        // (0.5, 1)表示：水平中点，垂直顶部。文字以顶部中央为基准点
        // 这对于顶部对齐的文本是合适的：文本向下增长
        rectTransform.pivot = new Vector2(0.5f, 1f);

        // 锚定位置：相对于锚点的偏移量
        // (0, -40)表示：水平无偏移，垂直向下40像素
        // -40提供了顶部边距，避免紧贴屏幕边缘
        rectTransform.anchoredPosition = new Vector2(0, -40);

        // 尺寸增量：当使用点锚定时，直接定义元素的宽度和高度
        // 600x100像素：足够显示"分数: 999999"这样的长文本
        rectTransform.sizeDelta = new Vector2(600, 100);

        // TextMeshProUGUI：Unity的高级文本渲染系统
        // 为什么用TextMeshPro而不是旧版UI.Text？
        // 1. 字体质量：支持Signed Distance Field(SDF)字体，任意缩放不失真
        // 2. 富文本：支持多种样式、颜色、效果
        // 3. 性能：批处理优化更好
        _scoreText = textObj.AddComponent<TextMeshProUGUI>();

        // 字体大小继承：使用UIManager的统一配置
        // 设计系统一致性：所有文本使用相同字号，建立视觉层次
        _scoreText.fontSize = fontSize;

        // 颜色继承：使用配置的文本颜色
        // 可维护性：通过public变量集中控制，无需修改代码即可调整颜色
        _scoreText.color = textColor;

        // 文本对齐：居中 vs 左对齐/右对齐
        // Center提供平衡的视觉效果，适合标题式文本
        // 如果分数数字会频繁变化，居中可避免视觉跳动
        _scoreText.alignment = TextAlignmentOptions.Center;

        // 默认文本：为什么设置"分数: 0"而不是空字符串？
        // 1. 占位符：确保布局正确，避免空元素尺寸为0
        // 2. 功能验证：如果看到"分数: 0"，说明UI创建成功
        // 3. 用户体验：立即显示分数系统已就绪
        _scoreText.text = "分数: 0";
    }

    // 游戏状态文本创建：临时消息显示系统
    // 设计目标：显示重要但短暂的消息（如"游戏开始"、"重新开始"）
    // 与分数文本的区别：居中、更大、临时显示后消失
    void CreateGameStateText()
    {
        // 命名约定："GameStateText"明确区分于"ScoreText"
        GameObject textObj = new GameObject("GameStateText");

        // 同样的父子关系策略：作为Canvas的直接子对象
        textObj.transform.SetParent(_canvas.transform, false);

        // RectTransform配置：屏幕中央位置
        // 锚点(0.5, 0.5)：完全中心锚定，元素位于屏幕正中央
        RectTransform rectTransform = textObj.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        // 枢轴点(0.5, 0.5)：从中心向外扩展
        // 适合居中文本：文本向四周均匀扩展
        rectTransform.pivot = new Vector2(0.5f, 0.5f);

        // 锚定位置(0, 200)：为什么垂直偏移200像素？
        // 设计选择：不完全是屏幕中心，而是稍偏上方
        // 人眼追踪研究：游戏时视线集中在屏幕中上部，下方可能有武器/HUD
        // 200像素偏移使消息更接近自然视线焦点
        rectTransform.anchoredPosition = new Vector2(0, 200);

        // 尺寸增量800x120：比分数文本更宽更高
        // 宽度800：可容纳较长的状态消息（如"游戏重新开始！"）
        // 高度120：为多行文本或大字提供空间
        rectTransform.sizeDelta = new Vector2(800, 120);

        // TextMeshProUGUI配置：强调性显示
        _gameStateText = textObj.AddComponent<TextMeshProUGUI>();

        // 字体大小策略：为什么是fontSize + 16？
        // 视觉层次：状态消息需要比分数更突出，+16提供明显的尺寸差异
        // 16像素增量：在48基数上增加33%，足够明显但不夸张
        // 黄金比例近似：64/48 ≈ 1.333，接近视觉舒适的比例
        _gameStateText.fontSize = fontSize + 16;

        // 颜色一致性：使用相同颜色系统
        // 设计系统：保持UI色彩一致，建立品牌识别
        _gameStateText.color = textColor;

        // 文本对齐：居中，与位置匹配
        // 对称美学：居中元素使用居中对齐最自然
        _gameStateText.alignment = TextAlignmentOptions.Center;

        // 初始文本：空字符串 vs 占位符
        // 设计决策：状态文本初始为空，只在需要时显示
        // 与分数文本不同，状态消息是临时的，不需要永久占位符
        _gameStateText.text = "";
    }

    // 访问器方法设计：为什么提供getter而不是直接公开字段？
    // 封装原则：保护内部字段不被外部直接修改，只允许读取
    // 未来兼容性：如果未来需要修改内部实现（如缓存、延迟初始化），外部代码不受影响
    // 设计模式：这是"只读接口"模式的简单实现
    public TextMeshProUGUI GetScoreText()
    {
        // 直接返回引用：为什么可以安全返回内部引用？
        // 信任模型：假设调用者不会恶意修改Text组件
        // 替代方案：可以返回克隆或代理，但会增加复杂性和性能开销
        // 当前设计平衡了简单性和安全性
        return _scoreText;
    }

    // 对称设计：与GetScoreText保持一致的接口
    // API一致性：相似的函数签名和返回值类型，便于记忆和使用
    public TextMeshProUGUI GetGameStateText()
    {
        // 空值安全：外部应该检查返回值是否为空
        // 这里不添加空值检查，因为：
        // 1. 性能考虑：每次调用都检查会增加微小开销
        // 2. 责任分离：调用者负责处理可能为空的情况
        // 3. 简单性：保持函数纯粹，不做额外逻辑
        return _gameStateText;
    }
}