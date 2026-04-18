using UnityEngine;

// 游戏初始化脚本 - 负责自动创建游戏所需的管理器
public class GameSetup : MonoBehaviour
{
    // 游戏启动时调用
    void Awake()
    {
        // 设置游戏管理器
        SetupGameManager();
        // 设置UI管理器
        SetupUIManager();
    }

    // 设置游戏管理器
    void SetupGameManager()
    {
        // 检查场景中是否已有GameManager
        if (FindAnyObjectByType<GameManager>() == null)
        {
            // 创建新的GameObject作为GameManager的载体
            GameObject gameManagerObj = new GameObject("GameManager");
            // 给GameObject添加GameManager脚本
            gameManagerObj.AddComponent<GameManager>();
        }
    }

    // 设置UI管理器
    void SetupUIManager()
    {
        // 检查场景中是否已有UIManager
        if (FindAnyObjectByType<UIManager>() == null)
        {
            // 创建新的GameObject作为UIManager的载体
            GameObject uiManagerObj = new GameObject("UIManager");
            // 给GameObject添加UIManager脚本
            uiManagerObj.AddComponent<UIManager>();
        }
    }
}
