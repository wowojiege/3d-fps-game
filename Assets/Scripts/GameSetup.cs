using UnityEngine;

// 逻辑地图：Unity游戏架构的自动化初始化系统
// 为什么需要这个脚本？在游戏开发中，场景经常会从零开始创建或重置。
// 核心问题：如何确保每个场景都包含必要的管理器（GameManager, UIManager）？
// 传统方法：手动拖拽预制体到每个场景 - 容易遗漏，维护成本高。
// 工程解决方案：使用"自举"（Bootstrapping）模式，场景加载时自动检查并创建缺失的管理器。
// 设计模式：这实现了"约定优于配置"（Convention over Configuration）原则。
public class GameSetup : MonoBehaviour
{
    // 生命周期选择：为什么在Awake()而不是Start()中初始化？
    // Unity执行顺序：Awake() -> OnEnable() -> Start()
    // 关键差异：Awake()在所有Start()之前执行，确保管理器在其他脚本的Start()中可用。
    // 工程后果：如果放在Start()中，其他脚本可能在Start()中访问不存在的管理器导致空引用。
    void Awake()
    {
        // 初始化顺序策略：为什么先GameManager后UIManager？
        // 依赖关系：UIManager可能需要访问GameManager的实例（如显示分数）。
        // 创建顺序确保了依赖的可用性，避免初始化循环。
        SetupGameManager();  // 阶段1：核心游戏逻辑管理器
        SetupUIManager();    // 阶段2：用户界面管理器（可能依赖GameManager）
    }

    // 管理器创建模式：惰性初始化（Lazy Initialization）的变体
    // 设计权衡：单例模式 vs 场景查找 vs 依赖注入
    // 这里选择场景查找（FindAnyObjectByType）因为：
    // 1. 简单性：无需复杂的单例实现
    // 2. 灵活性：允许手动放置管理器（如从预制体实例化）
    // 3. 场景独立性：每个场景可以有独立的管理器实例
    void SetupGameManager()
    {
        // API选择：FindAnyObjectByType vs FindObjectOfType vs GameObject.Find
        // FindAnyObjectByType：Unity 2023.1+推荐，性能优化版本
        // FindObjectOfType：旧API，可能遍历所有对象
        // GameObject.Find：按名称查找，性能最差但最精确
        // 这里使用类型查找，因为管理器通常只有一个实例且没有特定命名要求
        if (FindAnyObjectByType<GameManager>() == null)
        {
            // GameObject创建策略：为什么新建空对象而不是挂载到现有对象？
            // 1. 关注点分离：管理器对象只包含管理器脚本，不混杂其他功能
            // 2. 场景组织：在Hierarchy中清晰可见，易于调试
            // 3. 避免副作用：不会意外继承父对象的变换（位置、旋转、缩放）
            GameObject gameManagerObj = new GameObject("GameManager");

            // 组件添加模式：AddComponent<T>()的运行时行为
            // 执行流程：创建GameObject -> 附加组件 -> 触发组件的Awake()
            // 注意：GameManager的Awake()会在AddComponent后立即执行，早于GameSetup的后续代码
            gameManagerObj.AddComponent<GameManager>();

            // 潜在问题：新建的GameManager没有标记为DontDestroyOnLoad
            // 如果需要跨场景持久化，应在GameManager脚本内自行处理
        }
    }

    // 对称设计：UIManager的初始化遵循相同模式但独立检查
    // 设计原则：每个管理器独立初始化，避免耦合
    // 如果UIManager依赖GameManager，这种设计确保依赖在需要时已存在
    void SetupUIManager()
    {
        // 空值检查的工程意义：为什么允许手动放置UIManager？
        // 使用场景：某些场景可能需要特殊的UIManager子类或定制版本
        // 这个检查提供了灵活性：可以自动创建默认版本，也可以手动提供定制版本
        if (FindAnyObjectByType<UIManager>() == null)
        {
            // 命名约定："UIManager"遵循Unity的驼峰命名法
            // 工程惯例：管理器对象通常以"Manager"结尾，清晰表明其角色
            GameObject uiManagerObj = new GameObject("UIManager");

            // 组件实例化的性能考虑：AddComponent是相对昂贵的操作
            // 但在这里可以接受，因为只会在场景加载时执行一次
            uiManagerObj.AddComponent<UIManager>();

            // 扩展点：这里可以添加UIManager的额外配置
            // 例如：uiManagerObj.transform.SetParent(canvasTransform);
            // 但目前保持简单，让UIManager自行处理其Canvas连接
        }
    }
}
